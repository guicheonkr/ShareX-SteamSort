using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("SteamShotWorker")]
[assembly: AssemblyDescription("Steamworks screenshot registration helper for ShareX-SteamSort")]
[assembly: AssemblyProduct("ShareX-SteamSort")]
[assembly: AssemblyCompany("guicheonkr")]
[assembly: AssemblyCopyright("Copyright (c) 2026 guicheonkr (MIT License)")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace SteamShotWorker
{
    internal static class Program
    {
        private const int k_ESteamAPIInitResult_OK = 0;
        private const int k_iCallback_ScreenshotReady = 2301;
        private const int k_EResultOK = 1;
        private const uint INVALID_SCREENSHOT_HANDLE = 0;
        private const uint LOAD_WITH_ALTERED_SEARCH_PATH = 0x00000008;

        private static readonly string[] RequiredExports = new string[]
        {
            "SteamAPI_IsSteamRunning",
            "SteamAPI_Shutdown",
            "SteamAPI_GetHSteamPipe",
            "SteamAPI_ManualDispatch_Init",
            "SteamAPI_ManualDispatch_RunFrame",
            "SteamAPI_ManualDispatch_GetNextCallback",
            "SteamAPI_ManualDispatch_FreeLastCallback",
            "SteamAPI_SteamScreenshots_v003",
            "SteamAPI_ISteamScreenshots_AddScreenshotToLibrary"
        };

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct CallbackMsg_t
        {
            public int m_hSteamUser;
            public int m_iCallback;
            public IntPtr m_pubParam;
            public int m_cubParam;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct ScreenshotReady_t
        {
            public uint m_hLocal;
            public int m_eResult;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            public string pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public string pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool FnIsSteamRunning();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnInitFlat(byte[] pOutErrMsg);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool FnInitLegacy();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnShutdown();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnGetHSteamPipe();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnManualDispatchInit();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnManualDispatchRunFrame(int hSteamPipe);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool FnManualDispatchGetNextCallback(int hSteamPipe, out CallbackMsg_t pCallbackMsg);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnManualDispatchFreeLastCallback(int hSteamPipe);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr FnSteamScreenshotsV003();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint FnAddScreenshotToLibrary(
            IntPtr self,
            byte[] pchFilename,
            byte[] pchThumbnailFilename,
            int nWidth,
            int nHeight);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryExW(string lpLibFileName, IntPtr hFile, uint dwFlags);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false, CharSet = CharSet.Unicode)]
        private static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID, IntPtr pWVTData);

        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch { }

            try
            {
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
            }
            catch { }

            if (args.Length >= 1 && args[0].Equals("--check-dll", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length < 2 || string.IsNullOrWhiteSpace(args[1]))
                {
                    Console.Error.WriteLine("Usage: SteamShotWorker --check-dll <SteamApiDllPath>");
                    return 2;
                }

                string candidate = Path.GetFullPath(args[1]);
                string reason;
                if (ValidateSteamApiDll(candidate, out reason))
                {
                    Console.WriteLine(candidate);
                    return 0;
                }

                Console.Error.WriteLine("Invalid steam_api64.dll (" + reason + "): " + candidate);
                return 8;
            }

            if (args.Length >= 1 && args[0].Equals("--find-dll", StringComparison.OrdinalIgnoreCase))
            {
                List<string> hints = new List<string>();
                for (int i = 1; i < args.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(args[i]))
                    {
                        hints.Add(args[i]);
                    }
                }

                string found = FindValidSteamApiDll(hints);
                if (!string.IsNullOrEmpty(found))
                {
                    Console.WriteLine(found);
                    return 0;
                }

                return 8;
            }

            uint appId = 0;
            if (args.Length < 2 || !uint.TryParse(args[0], out appId) || appId == 0)
            {
                Console.Error.WriteLine("Usage: SteamShotWorker <AppId> <ImagePath> [ThumbPath] [TimeoutMs] [SteamApiDllPath]");
                return 2;
            }

            string imagePath = Path.GetFullPath(args[1]);
            string thumbPath = (args.Length >= 3 && !string.IsNullOrWhiteSpace(args[2]) && args[2] != "-")
                ? Path.GetFullPath(args[2])
                : null;
            int timeoutMs = 15000;
            int parsedTimeout = 0;
            if (args.Length >= 4 && int.TryParse(args[3], out parsedTimeout) && parsedTimeout >= 1000)
            {
                timeoutMs = parsedTimeout;
            }

            string explicitDllPath = (args.Length >= 5 && !string.IsNullOrWhiteSpace(args[4]) && args[4] != "-")
                ? Path.GetFullPath(args[4])
                : null;

            if (!File.Exists(imagePath))
            {
                Console.Error.WriteLine("Image file not found: " + imagePath);
                return 3;
            }

            if (thumbPath != null && !File.Exists(thumbPath))
            {
                Console.Error.WriteLine("Thumbnail file not found: " + thumbPath);
                return 4;
            }

            int width = 0;
            int height = 0;
            if (!TryGetImageDimensions(imagePath, out width, out height))
            {
                Console.Error.WriteLine("Unsupported or unreadable image dimensions: " + imagePath);
                return 5;
            }

            string dllPath = ResolveRuntimeDllPath(explicitDllPath);
            if (string.IsNullOrEmpty(dllPath) || !File.Exists(dllPath))
            {
                Console.Error.WriteLine("steam_api64.dll not found.");
                return 8;
            }

            IntPtr hModule = LoadLibraryExW(dllPath, IntPtr.Zero, LOAD_WITH_ALTERED_SEARCH_PATH);
            if (hModule == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                Console.Error.WriteLine("Failed to load steam_api64.dll (Win32=" + err + "): " + dllPath);
                return 8;
            }

            try
            {
                return RunSteamScreenshot(hModule, appId, imagePath, thumbPath, width, height, timeoutMs);
            }
            finally
            {
                try { FreeLibrary(hModule); } catch { }
            }
        }

        private static int RunSteamScreenshot(
            IntPtr hModule,
            uint appId,
            string imagePath,
            string thumbPath,
            int width,
            int height,
            int timeoutMs)
        {
            FnIsSteamRunning isSteamRunning;
            FnInitFlat initFlat;
            FnInitLegacy initLegacy;
            FnShutdown shutdown;
            FnGetHSteamPipe getHSteamPipe;
            FnManualDispatchInit manualDispatchInit;
            FnManualDispatchRunFrame manualDispatchRunFrame;
            FnManualDispatchGetNextCallback manualDispatchGetNextCallback;
            FnManualDispatchFreeLastCallback manualDispatchFreeLastCallback;
            FnSteamScreenshotsV003 getScreenshots;
            FnAddScreenshotToLibrary addScreenshotToLibrary;

            try
            {
                isSteamRunning = BindExport<FnIsSteamRunning>(hModule, "SteamAPI_IsSteamRunning", true);
                initFlat = BindExport<FnInitFlat>(hModule, "SteamAPI_InitFlat", false);
                initLegacy = BindExport<FnInitLegacy>(hModule, "SteamAPI_Init", false);
                shutdown = BindExport<FnShutdown>(hModule, "SteamAPI_Shutdown", true);
                getHSteamPipe = BindExport<FnGetHSteamPipe>(hModule, "SteamAPI_GetHSteamPipe", true);
                manualDispatchInit = BindExport<FnManualDispatchInit>(hModule, "SteamAPI_ManualDispatch_Init", true);
                manualDispatchRunFrame = BindExport<FnManualDispatchRunFrame>(hModule, "SteamAPI_ManualDispatch_RunFrame", true);
                manualDispatchGetNextCallback = BindExport<FnManualDispatchGetNextCallback>(hModule, "SteamAPI_ManualDispatch_GetNextCallback", true);
                manualDispatchFreeLastCallback = BindExport<FnManualDispatchFreeLastCallback>(hModule, "SteamAPI_ManualDispatch_FreeLastCallback", true);
                getScreenshots = BindExport<FnSteamScreenshotsV003>(hModule, "SteamAPI_SteamScreenshots_v003", true);
                addScreenshotToLibrary = BindExport<FnAddScreenshotToLibrary>(hModule, "SteamAPI_ISteamScreenshots_AddScreenshotToLibrary", true);

                if (initFlat == null && initLegacy == null)
                {
                    Console.Error.WriteLine("steam_api64.dll missing SteamAPI_InitFlat/SteamAPI_Init export.");
                    return 8;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("steam_api64.dll export resolution failed: " + ex.Message);
                return 8;
            }

            try
            {
                if (!isSteamRunning())
                {
                    Console.Error.WriteLine("Steam is not running.");
                    return 9;
                }

                Environment.SetEnvironmentVariable("SteamAppId", appId.ToString());
                Environment.SetEnvironmentVariable("SteamGameId", appId.ToString());

                if (initFlat != null)
                {
                    byte[] errBuf = new byte[1024];
                    int initResult = initFlat(errBuf);
                    if (initResult != k_ESteamAPIInitResult_OK)
                    {
                        string errMsg = ReadNullTerminatedUtf8(errBuf);
                        Console.Error.WriteLine("SteamAPI_InitFlat failed (" + initResult + "): " + errMsg);
                        return 10;
                    }
                }
                else if (!initLegacy())
                {
                    Console.Error.WriteLine("SteamAPI_Init failed.");
                    return 10;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SteamAPI init error: " + ex.Message);
                return 10;
            }

            try
            {
                manualDispatchInit();
                int pipe = getHSteamPipe();
                IntPtr screenshots = getScreenshots();
                if (screenshots == IntPtr.Zero)
                {
                    Console.Error.WriteLine("SteamScreenshots interface unavailable.");
                    return 11;
                }

                byte[] imagePathUtf8 = ToNullTerminatedUtf8(imagePath);
                byte[] thumbPathUtf8 = thumbPath != null ? ToNullTerminatedUtf8(thumbPath) : null;

                uint handle = addScreenshotToLibrary(
                    screenshots,
                    imagePathUtf8,
                    thumbPathUtf8,
                    width,
                    height);

                if (handle == INVALID_SCREENSHOT_HANDLE)
                {
                    Console.Error.WriteLine("AddScreenshotToLibrary returned INVALID_SCREENSHOT_HANDLE.");
                    return 12;
                }

                Stopwatch sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < timeoutMs)
                {
                    manualDispatchRunFrame(pipe);
                    CallbackMsg_t cb;
                    while (manualDispatchGetNextCallback(pipe, out cb))
                    {
                        try
                        {
                            if (cb.m_iCallback == k_iCallback_ScreenshotReady && cb.m_pubParam != IntPtr.Zero)
                            {
                                ScreenshotReady_t ready = Marshal.PtrToStructure<ScreenshotReady_t>(cb.m_pubParam);
                                if (ready.m_hLocal == handle)
                                {
                                    if (ready.m_eResult == k_EResultOK)
                                    {
                                        Console.WriteLine("OK|HANDLE=" + handle + "|MS=" + sw.ElapsedMilliseconds);
                                        return 0;
                                    }

                                    Console.Error.WriteLine("ScreenshotReady_t failed with EResult=" + ready.m_eResult);
                                    return 14;
                                }
                            }
                        }
                        finally
                        {
                            manualDispatchFreeLastCallback(pipe);
                        }
                    }

                    Thread.Sleep(20);
                }

                Console.Error.WriteLine("Timed out waiting for ScreenshotReady_t.");
                return 13;
            }
            finally
            {
                try { shutdown(); } catch { }
            }
        }

        private static TDelegate BindExport<TDelegate>(IntPtr hModule, string exportName, bool required) where TDelegate : class
        {
            IntPtr proc = GetProcAddress(hModule, exportName);
            if (proc == IntPtr.Zero)
            {
                if (required)
                {
                    throw new EntryPointNotFoundException("Missing export: " + exportName);
                }
                return null;
            }
            return (TDelegate)(object)Marshal.GetDelegateForFunctionPointer(proc, typeof(TDelegate));
        }

        private static string ResolveRuntimeDllPath(string explicitDllPath)
        {
            if (!string.IsNullOrEmpty(explicitDllPath) && File.Exists(explicitDllPath))
            {
                return explicitDllPath;
            }

            string localDll = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "steam_api64.dll");
            if (File.Exists(localDll))
            {
                return localDll;
            }

            string personalDir = ResolveShareXPersonalDir();
            if (!string.IsNullOrEmpty(personalDir))
            {
                string userDll = Path.Combine(Path.Combine(personalDir, "SteamSort"), "steam_api64.dll");
                if (File.Exists(userDll))
                {
                    return userDll;
                }
            }

            return null;
        }

        private static string ResolveShareXPersonalDir()
        {
            try
            {
                string scriptsDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
                string shareXDir = Path.GetDirectoryName(scriptsDir);
                if (!string.IsNullOrEmpty(shareXDir))
                {
                    if (File.Exists(Path.Combine(shareXDir, "Portable")))
                    {
                        return Path.Combine(shareXDir, "ShareX");
                    }
                    string parentOfShareX = Path.GetDirectoryName(shareXDir);
                    if (!string.IsNullOrEmpty(parentOfShareX) && File.Exists(Path.Combine(parentOfShareX, "Portable")))
                    {
                        return shareXDir;
                    }
                    if (File.Exists(Path.Combine(shareXDir, "ApplicationConfig.json")))
                    {
                        return shareXDir;
                    }
                }

                string defaultPersonal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ShareX");
                string regVal = ReadRegistryPersonalPath(Registry.LocalMachine) ?? ReadRegistryPersonalPath(Registry.CurrentUser);
                if (!string.IsNullOrWhiteSpace(regVal))
                {
                    return ResolveCandidatePath(regVal, shareXDir);
                }

                string[] cfgCandidates = string.IsNullOrEmpty(shareXDir)
                    ? new string[] { Path.Combine(defaultPersonal, "PersonalPath.cfg") }
                    : new string[] { Path.Combine(shareXDir, "PersonalPath.cfg"), Path.Combine(defaultPersonal, "PersonalPath.cfg") };
                foreach (string cfg in cfgCandidates)
                {
                    if (File.Exists(cfg))
                    {
                        string raw = File.ReadAllText(cfg, Encoding.UTF8).Trim();
                        if (!string.IsNullOrWhiteSpace(raw))
                        {
                            return ResolveCandidatePath(raw, Path.GetDirectoryName(cfg));
                        }
                    }
                }

                return defaultPersonal;
            }
            catch
            {
                return null;
            }
        }

        private static string ReadRegistryPersonalPath(RegistryKey root)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(@"SOFTWARE\ShareX"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("PersonalPath");
                        if (val != null)
                        {
                            string s = val.ToString();
                            if (!string.IsNullOrWhiteSpace(s)) return s;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static string ResolveCandidatePath(string rawPath, string baseDir)
        {
            string expanded = Environment.ExpandEnvironmentVariables(rawPath.Trim().Trim('"'));
            if (Path.IsPathRooted(expanded)) return expanded;
            if (!string.IsNullOrEmpty(baseDir)) return Path.GetFullPath(Path.Combine(baseDir, expanded));
            return Path.GetFullPath(expanded);
        }

        private static string FindValidSteamApiDll(List<string> hintDirs)
        {
            HashSet<string> visitedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string hint in hintDirs)
            {
                string found = SearchDirectoryForValidDll(hint, 7, visitedDirs);
                if (!string.IsNullOrEmpty(found)) return found;
            }

            List<string> libraries = GetSteamLibraryFolders();
            foreach (string lib in libraries)
            {
                string commonDir = Path.Combine(lib, @"steamapps\common");
                string found = SearchDirectoryForValidDll(commonDir, 8, visitedDirs);
                if (!string.IsNullOrEmpty(found)) return found;
            }

            return null;
        }

        private static List<string> GetSteamLibraryFolders()
        {
            List<string> libs = new List<string>();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key == null) return libs;
                    object rawPath = key.GetValue("SteamPath");
                    if (rawPath == null) return libs;

                    string steamPath = rawPath.ToString().Replace('/', '\\').Trim();
                    if (string.IsNullOrEmpty(steamPath) || !Directory.Exists(steamPath)) return libs;
                    libs.Add(steamPath);

                    string vdfPath = Path.Combine(steamPath, @"steamapps\libraryfolders.vdf");
                    if (File.Exists(vdfPath))
                    {
                        string content = File.ReadAllText(vdfPath, Encoding.UTF8);
                        foreach (Match m in Regex.Matches(content, "\"path\"\\s+\"([^\"]+)\""))
                        {
                            string libPath = m.Groups[1].Value.Replace("\\\\", "\\").Replace("/", "\\").Trim();
                            if (!string.IsNullOrEmpty(libPath) &&
                                Directory.Exists(libPath) &&
                                !ContainsIgnoreCase(libs, libPath))
                            {
                                libs.Add(libPath);
                            }
                        }
                    }
                }
            }
            catch { }
            return libs;
        }

        private static bool ContainsIgnoreCase(List<string> list, string value)
        {
            foreach (string item in list)
            {
                if (string.Equals(item, value, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string SearchDirectoryForValidDll(string rootDir, int maxDepth, HashSet<string> visitedDirs)
        {
            if (string.IsNullOrWhiteSpace(rootDir) || !Directory.Exists(rootDir)) return null;

            string fullRoot;
            try { fullRoot = Path.GetFullPath(rootDir); }
            catch { return null; }

            Stack<KeyValuePair<string, int>> stack = new Stack<KeyValuePair<string, int>>();
            stack.Push(new KeyValuePair<string, int>(fullRoot, 0));

            while (stack.Count > 0)
            {
                KeyValuePair<string, int> current = stack.Pop();
                string dir = current.Key;
                int depth = current.Value;

                if (!visitedDirs.Add(dir)) continue;

                string directCandidate = Path.Combine(dir, "steam_api64.dll");
                if (File.Exists(directCandidate))
                {
                    string reason;
                    if (ValidateSteamApiDll(directCandidate, out reason))
                    {
                        return directCandidate;
                    }
                }

                if (depth >= maxDepth) continue;

                try
                {
                    string[] subDirs = Directory.GetDirectories(dir);
                    for (int i = subDirs.Length - 1; i >= 0; i--)
                    {
                        string sub = subDirs[i];
                        try
                        {
                            FileAttributes attrs = File.GetAttributes(sub);
                            if ((attrs & FileAttributes.ReparsePoint) != 0) continue;
                        }
                        catch
                        {
                            continue;
                        }
                        stack.Push(new KeyValuePair<string, int>(sub, depth + 1));
                    }
                }
                catch { }
            }

            return null;
        }

        private static bool ValidateSteamApiDll(string dllPath, out string reason)
        {
            reason = null;
            if (!File.Exists(dllPath))
            {
                reason = "file not found";
                return false;
            }

            if (!HasRequiredPeExports(dllPath, out reason))
            {
                return false;
            }

            if (!VerifyValveAuthenticodeSignature(dllPath, out reason))
            {
                return false;
            }

            return true;
        }

        private static bool HasRequiredPeExports(string dllPath, out string reason)
        {
            reason = null;
            try
            {
                using (FileStream fs = new FileStream(dllPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    if (fs.Length < 256)
                    {
                        reason = "file too small";
                        return false;
                    }

                    if (br.ReadUInt16() != 0x5A4D) // MZ
                    {
                        reason = "not a PE file";
                        return false;
                    }

                    fs.Position = 0x3C;
                    uint peOffset = br.ReadUInt32();
                    if (peOffset + 24 >= fs.Length)
                    {
                        reason = "invalid PE header offset";
                        return false;
                    }

                    fs.Position = peOffset;
                    if (br.ReadUInt32() != 0x00004550) // PE\0\0
                    {
                        reason = "missing PE signature";
                        return false;
                    }

                    ushort machine = br.ReadUInt16();
                    if (machine != 0x8664) // IMAGE_FILE_MACHINE_AMD64
                    {
                        reason = "not 64-bit AMD64";
                        return false;
                    }

                    ushort numberOfSections = br.ReadUInt16();
                    fs.Position += 12; // TimeDateStamp, PointerToSymbolTable, NumberOfSymbols
                    ushort sizeOfOptionalHeader = br.ReadUInt16();
                    fs.Position += 2; // Characteristics

                    long optStart = fs.Position;
                    if (sizeOfOptionalHeader < 112 || optStart + sizeOfOptionalHeader > fs.Length)
                    {
                        reason = "invalid optional header";
                        return false;
                    }

                    ushort optMagic = br.ReadUInt16();
                    if (optMagic != 0x020B) // PE32+
                    {
                        reason = "not PE32+";
                        return false;
                    }

                    // Export DataDirectory is at OptionalHeader + 112 for PE32+
                    fs.Position = optStart + 112;
                    uint exportRva = br.ReadUInt32();
                    uint exportSize = br.ReadUInt32();
                    if (exportRva == 0 || exportSize == 0)
                    {
                        reason = "no export table";
                        return false;
                    }

                    fs.Position = optStart + sizeOfOptionalHeader;
                    uint[] secVAddr = new uint[numberOfSections];
                    uint[] secVSize = new uint[numberOfSections];
                    uint[] secRawSize = new uint[numberOfSections];
                    uint[] secRawPtr = new uint[numberOfSections];

                    for (int i = 0; i < numberOfSections; i++)
                    {
                        if (fs.Position + 40 > fs.Length) break;
                        fs.Position += 8; // Name
                        secVSize[i] = br.ReadUInt32();
                        secVAddr[i] = br.ReadUInt32();
                        secRawSize[i] = br.ReadUInt32();
                        secRawPtr[i] = br.ReadUInt32();
                        fs.Position += 16; // Relocs, Linenums, Counts, Characteristics
                    }

                    long exportFileOffset = RvaToFileOffset(exportRva, secVAddr, secVSize, secRawSize, secRawPtr);
                    if (exportFileOffset < 0 || exportFileOffset + 40 > fs.Length)
                    {
                        reason = "unmappable export RVA";
                        return false;
                    }

                    fs.Position = exportFileOffset + 24;
                    uint numberOfNames = br.ReadUInt32();
                    fs.Position += 4; // AddressOfFunctions
                    uint addressOfNamesRva = br.ReadUInt32();

                    long namesOffset = RvaToFileOffset(addressOfNamesRva, secVAddr, secVSize, secRawSize, secRawPtr);
                    if (namesOffset < 0 || numberOfNames == 0 || namesOffset + (long)numberOfNames * 4 > fs.Length)
                    {
                        reason = "invalid export name table";
                        return false;
                    }

                    HashSet<string> exports = new HashSet<string>(StringComparer.Ordinal);
                    for (uint i = 0; i < numberOfNames; i++)
                    {
                        fs.Position = namesOffset + (long)i * 4;
                        uint nameRva = br.ReadUInt32();
                        long nameFileOffset = RvaToFileOffset(nameRva, secVAddr, secVSize, secRawSize, secRawPtr);
                        if (nameFileOffset < 0 || nameFileOffset >= fs.Length) continue;

                        fs.Position = nameFileOffset;
                        string name = ReadAsciiZ(br, 256);
                        if (!string.IsNullOrEmpty(name))
                        {
                            exports.Add(name);
                        }
                    }

                    foreach (string req in RequiredExports)
                    {
                        if (!exports.Contains(req))
                        {
                            reason = "missing export " + req;
                            return false;
                        }
                    }

                    if (!exports.Contains("SteamAPI_InitFlat") && !exports.Contains("SteamAPI_Init"))
                    {
                        reason = "missing SteamAPI_InitFlat/SteamAPI_Init";
                        return false;
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                reason = "PE parse error: " + ex.Message;
                return false;
            }
        }

        private static long RvaToFileOffset(uint rva, uint[] secVAddr, uint[] secVSize, uint[] secRawSize, uint[] secRawPtr)
        {
            for (int i = 0; i < secVAddr.Length; i++)
            {
                uint span = Math.Max(secVSize[i], secRawSize[i]);
                if (rva >= secVAddr[i] && rva < secVAddr[i] + span)
                {
                    uint delta = rva - secVAddr[i];
                    if (delta < secRawSize[i])
                    {
                        return (long)secRawPtr[i] + delta;
                    }
                }
            }
            return -1;
        }

        private static string ReadAsciiZ(BinaryReader br, int maxLen)
        {
            byte[] buf = new byte[maxLen];
            int count = 0;
            while (count < maxLen)
            {
                int b = br.BaseStream.ReadByte();
                if (b <= 0) break;
                buf[count++] = (byte)b;
            }
            return Encoding.ASCII.GetString(buf, 0, count);
        }

        private static bool VerifyValveAuthenticodeSignature(string dllPath, out string reason)
        {
            reason = null;
            IntPtr pFile = IntPtr.Zero;
            IntPtr pData = IntPtr.Zero;

            try
            {
                WINTRUST_FILE_INFO fileInfo = new WINTRUST_FILE_INFO();
                fileInfo.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
                fileInfo.pcwszFilePath = dllPath;
                fileInfo.hFile = IntPtr.Zero;
                fileInfo.pgKnownSubject = IntPtr.Zero;

                pFile = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(WINTRUST_FILE_INFO)));
                Marshal.StructureToPtr(fileInfo, pFile, false);

                WINTRUST_DATA trustData = new WINTRUST_DATA();
                trustData.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_DATA));
                trustData.dwUIChoice = 2; // WTD_UI_NONE
                trustData.fdwRevocationChecks = 0; // WTD_REVOKE_NONE (fast offline-safe check)
                trustData.dwUnionChoice = 1; // WTD_CHOICE_FILE
                trustData.pFile = pFile;
                trustData.dwStateAction = 0; // WTD_STATEACTION_IGNORE
                trustData.dwProvFlags = 0x00000010; // WTD_CACHE_ONLY_URL_RETRIEVAL

                pData = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(WINTRUST_DATA)));
                Marshal.StructureToPtr(trustData, pData, false);

                Guid actionGenericVerifyV2 = new Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}");
                int hr = WinVerifyTrust(IntPtr.Zero, actionGenericVerifyV2, pData);
                if (hr != 0)
                {
                    reason = "invalid Authenticode signature (0x" + hr.ToString("X8") + ")";
                    return false;
                }

                X509Certificate baseCert = X509Certificate.CreateFromSignedFile(dllPath);
                X509Certificate2 cert2 = new X509Certificate2(baseCert);
                string simpleName = cert2.GetNameInfo(X509NameType.SimpleName, false);
                string subject = cert2.Subject ?? "";
                if (!simpleName.StartsWith("Valve", StringComparison.OrdinalIgnoreCase) &&
                    subject.IndexOf("O=Valve", StringComparison.OrdinalIgnoreCase) < 0 &&
                    subject.IndexOf("CN=Valve", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    reason = "unexpected signer: " + subject;
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                reason = "signature verification failed: " + ex.Message;
                return false;
            }
            finally
            {
                if (pData != IntPtr.Zero)
                {
                    try { Marshal.DestroyStructure<WINTRUST_DATA>(pData); } catch { }
                    Marshal.FreeCoTaskMem(pData);
                }
                if (pFile != IntPtr.Zero)
                {
                    try { Marshal.DestroyStructure<WINTRUST_FILE_INFO>(pFile); } catch { }
                    Marshal.FreeCoTaskMem(pFile);
                }
            }
        }

        private static byte[] ToNullTerminatedUtf8(string value)
        {
            byte[] utf8 = Encoding.UTF8.GetBytes(value);
            byte[] result = new byte[utf8.Length + 1];
            Buffer.BlockCopy(utf8, 0, result, 0, utf8.Length);
            return result;
        }

        private static string ReadNullTerminatedUtf8(byte[] buf)
        {
            int len = Array.IndexOf<byte>(buf, 0);
            if (len < 0) len = buf.Length;
            return Encoding.UTF8.GetString(buf, 0, len).Trim();
        }

        private static bool TryGetImageDimensions(string path, out int width, out int height)
        {
            width = 0;
            height = 0;

            using (FileStream fs = File.OpenRead(path))
            using (BinaryReader br = new BinaryReader(fs))
            {
                if (fs.Length < 24) return false;
                byte[] header = br.ReadBytes(8);

                // PNG
                if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                {
                    fs.Position = 16;
                    width = ReadBigEndianInt32(br);
                    height = ReadBigEndianInt32(br);
                    return width > 0 && height > 0;
                }

                // JPEG
                if (header[0] == 0xFF && header[1] == 0xD8)
                {
                    fs.Position = 2;
                    while (fs.Position + 4 < fs.Length)
                    {
                        int b = fs.ReadByte();
                        if (b != 0xFF) continue;
                        int marker;
                        do { marker = fs.ReadByte(); } while (marker == 0xFF);
                        if (marker < 0 || marker == 0xD9 || marker == 0xDA) break;

                        int segLen = (fs.ReadByte() << 8) | fs.ReadByte();
                        if (segLen < 2) break;

                        bool isSof = (marker >= 0xC0 && marker <= 0xCF) &&
                                     marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
                        if (isSof)
                        {
                            fs.ReadByte(); // precision
                            height = (fs.ReadByte() << 8) | fs.ReadByte();
                            width = (fs.ReadByte() << 8) | fs.ReadByte();
                            return width > 0 && height > 0;
                        }

                        fs.Position += segLen - 2;
                    }
                }
            }

            return false;
        }

        private static int ReadBigEndianInt32(BinaryReader br)
        {
            byte[] b = br.ReadBytes(4);
            return (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3];
        }
    }
}

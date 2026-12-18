using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

[assembly: AssemblyTitle("Setup-ShareX-SteamSort")]
[assembly: AssemblyDescription("One-shot setup utility for ShareX-SteamSort")]
[assembly: AssemblyProduct("ShareX-SteamSort")]
[assembly: AssemblyCompany("guicheonkr")]
[assembly: AssemblyCopyright("Copyright (c) 2026 guicheonkr (MIT License)")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace SetupShareXSteamSort
{
    internal static class Program
    {
        private const string ResSteamSortPs1 = "SteamSort.ps1";
        private const string ResWorkerExe = "SteamShotWorker.exe";

        private static bool _isKorean;

        private static string T(string en, string ko)
        {
            return _isKorean ? ko : en;
        }

        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                Console.InputEncoding = new UTF8Encoding(false);
            }
            catch { }

            _isKorean = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ko", StringComparison.OrdinalIgnoreCase);

            bool noPause = false;
            string mode = "Prompt";
            string testConfigDir = "";
            string overrideConfigDir = "";
            string installScriptsTarget = null;
            bool folderOnly = false;
            bool disableAutoUpdate = false;
            bool skipScriptsExtract = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a.Equals("--nopause", StringComparison.OrdinalIgnoreCase))
                {
                    noPause = true;
                }
                else if (a.Equals("--folder-only", StringComparison.OrdinalIgnoreCase))
                {
                    folderOnly = true;
                }
                else if (a.Equals("--disable-auto-update", StringComparison.OrdinalIgnoreCase))
                {
                    disableAutoUpdate = true;
                }
                else if (a.Equals("--skip-scripts-extract", StringComparison.OrdinalIgnoreCase))
                {
                    skipScriptsExtract = true;
                }
                else if (a.Equals("--mode", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    mode = args[++i];
                }
                else if (a.Equals("--test-config-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    testConfigDir = args[++i];
                }
                else if (a.Equals("--config-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    overrideConfigDir = args[++i];
                }
                else if (a.Equals("--install-scripts", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    installScriptsTarget = args[++i];
                }
                else if (a.Equals("--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    string lang = args[++i];
                    if (lang.Equals("ko", StringComparison.OrdinalIgnoreCase)) _isKorean = true;
                    else if (lang.Equals("en", StringComparison.OrdinalIgnoreCase)) _isKorean = false;
                }
            }

            // Internal elevated mode: only extract Scripts payload into protected directory (e.g. Program Files\ShareX\Scripts)
            if (!string.IsNullOrEmpty(installScriptsTarget))
            {
                try
                {
                    ExtractScriptsPayload(installScriptsTarget);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("[ERROR] " + ex.Message);
                    return 1;
                }
            }

            int exitCode = 0;
            try
            {
                exitCode = RunSetup(mode, folderOnly, testConfigDir, overrideConfigDir, disableAutoUpdate, skipScriptsExtract);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine();
                Console.WriteLine(T("[Error] ", "[오류] ") + ex.Message);
                Console.ResetColor();
                exitCode = 1;
            }

            if (!noPause)
            {
                Console.WriteLine();
                Console.Write(T("Press any key to exit...", "계속하려면 아무 키나 누르세요..."));
                try { Console.ReadKey(true); } catch { }
            }

            return exitCode;
        }

        private static int RunSetup(string mode, bool folderOnly, string testConfigDir, string overrideConfigDir, bool disableAutoUpdate, bool skipScriptsExtract)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=====================================================");
            Console.WriteLine(T(
                "  ShareX SteamSort Setup (Live API + Folder Fallback)",
                "  ShareX SteamSort Setup (실시간 등록 + 폴더 폴백)"));
            Console.WriteLine("=====================================================");
            Console.ResetColor();

            string exePath = Assembly.GetExecutingAssembly().Location;
            string shareXDir = Path.GetDirectoryName(exePath);
            string shareXExe = Path.Combine(shareXDir, "ShareX.exe");

            if (!File.Exists(shareXExe))
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(T(
                    "[Notice] ShareX.exe was not found in this folder: ",
                    "[안내] 현재 폴더에 ShareX.exe가 없습니다: ") + shareXDir);
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(T(
                    "Move this file into your ShareX folder (usually C:\\Program Files\\ShareX or your portable folder) and run it again.",
                    "이 파일을 ShareX가 설치된 폴더(보통 C:\\Program Files\\ShareX 또는 포터블 폴더)로 옮긴 뒤 다시 실행해 주세요."));
                Console.ResetColor();
                return 1;
            }

            bool isTestMode = !string.IsNullOrWhiteSpace(testConfigDir);

            if (!isTestMode)
            {
                if (!WaitUntilShareXClosed(shareXExe, Console.IsInputRedirected))
                {
                    return 1;
                }
            }

            bool keepOriginal = true;
            if (mode.Equals("Keep", StringComparison.OrdinalIgnoreCase))
            {
                keepOriginal = true;
            }
            else if (mode.Equals("Move", StringComparison.OrdinalIgnoreCase))
            {
                keepOriginal = false;
            }
            else
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(T(
                    "Choose how Steam game screenshots are managed:",
                    "스팀 게임 스크린샷 관리 방식을 선택하세요:"));
                Console.ResetColor();
                Console.WriteLine(T(
                    "  [1] Keep original (keep in both Steam & ShareX folders - default)",
                    "  [1] 원본 보존 (스팀 + ShareX 폴더 둘 다 보관 - 기본값)"));
                Console.WriteLine(T(
                    "  [2] Single copy (Steam folder only, delete ShareX original)",
                    "  [2] 단일 관리 (스팀 폴더로 이동, ShareX 폴더 원본 정리)"));
                while (true)
                {
                    Console.Write(T("Enter choice (Enter = 1): ", "번호 입력 (Enter = 1): "));
                    string choice = Console.ReadLine();
                    if (choice == null || string.IsNullOrWhiteSpace(choice) || choice.Trim() == "1")
                    {
                        keepOriginal = true;
                        break;
                    }
                    if (choice.Trim() == "2")
                    {
                        keepOriginal = false;
                        break;
                    }
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(T("Please enter 1 or 2.", "1 또는 2를 입력해 주세요."));
                    Console.ResetColor();
                }
            }

            string scriptsDir = Path.Combine(shareXDir, "Scripts");
            if (!skipScriptsExtract)
            {
                if (CanWriteDirectory(scriptsDir))
                {
                    ExtractScriptsPayload(scriptsDir);
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine(T(
                        "Requesting administrator permission to place Scripts files in the ShareX folder...",
                        "ShareX 폴더에 Scripts 파일을 배치하기 위해 관리자 권한을 요청합니다..."));
                    Console.ResetColor();

                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = exePath;
                    psi.Arguments = "--install-scripts \"" + scriptsDir + "\"";
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;

                    using (Process elev = Process.Start(psi))
                    {
                        elev.WaitForExit();
                        if (elev.ExitCode != 0)
                        {
                            throw new InvalidOperationException(T(
                                "Failed to copy files to the Scripts folder (elevation declined or error).",
                                "Scripts 폴더에 파일을 복사하지 못했습니다 (관리자 권한 거부 또는 오류)."));
                        }
                    }
                }
            }

            string dllStatus = EnsureLocalSteamApiDll(scriptsDir, shareXDir, isTestMode);

            string configResult = MergeShareXConfig(shareXDir, Path.Combine(scriptsDir, "SteamSort.ps1"), keepOriginal, folderOnly, testConfigDir, overrideConfigDir, disableAutoUpdate, _isKorean);

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(T(
                "[Done] SteamSort configuration has been applied!",
                "[완료] SteamSort 설정이 적용되었습니다!"));
            Console.ResetColor();
            Console.WriteLine(configResult.TrimEnd());
            if (!isTestMode)
            {
                Console.WriteLine(dllStatus);
            }
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(T("[Notes]", "[안내]"));
            Console.ResetColor();
            Console.WriteLine(T(
                " - This tool does not register in the Windows Registry or Start Menu; it only updates Scripts and ShareX config.",
                " - 이 도구는 레지스트리나 시작 메뉴에 등록되지 않으며, Scripts 폴더와 ShareX 설정만 갱신합니다."));
            Console.WriteLine(T(
                " - While Steam is running, screenshots register live via the Steamworks API and automatically fall back to folder mode if needed.",
                " - Steam 실행 중에는 Steamworks API로 스크린샷이 즉시 반영되며, 실패 시 기존 폴더 방식으로 자동 폴백합니다."));
            Console.WriteLine(T(
                " - Launch ShareX again to use the updated configuration.",
                " - ShareX를 다시 실행하면 변경된 설정이 바로 적용됩니다."));
            Console.WriteLine(T(
                " - Re-run this tool anytime to switch between Keep original and Single copy.",
                " - 원본 보존 / 단일 관리 방식을 바꾸려면 이 파일을 다시 실행하면 됩니다."));
            return 0;
        }

        private static bool WaitUntilShareXClosed(string shareXExe, bool nonInteractive)
        {
            while (FindShareXProcesses(shareXExe).Count > 0)
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(T("[Notice] ShareX is currently running.", "[안내] 현재 ShareX가 실행 중입니다."));
                Console.WriteLine(T(
                    "Please close ShareX first to avoid overwriting config changes. (Right-click the ShareX tray icon > Exit)",
                    "설정 파일 충돌을 방지하기 위해 ShareX를 먼저 종료해 주세요. (작업 표시줄 트레이 아이콘 우클릭 > 종료)"));
                Console.ResetColor();

                if (nonInteractive)
                {
                    return false;
                }

                Console.Write(T(
                    "Close ShareX and press Enter to continue (or enter Q to cancel): ",
                    "ShareX를 종료한 뒤 Enter를 누르세요 (취소: Q 입력 후 Enter): "));
                string input = Console.ReadLine();
                if (input != null && input.Trim().Equals("Q", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine(T("Cancelled.", "작업을 취소했습니다."));
                    return false;
                }
            }

            return true;
        }

        private static List<Process> FindShareXProcesses(string shareXExe)
        {
            List<Process> list = new List<Process>();
            foreach (Process p in Process.GetProcessesByName("ShareX"))
            {
                try
                {
                    string path = p.MainModule != null ? p.MainModule.FileName : null;
                    if (string.IsNullOrEmpty(path) || path.Equals(shareXExe, StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(p);
                    }
                }
                catch
                {
                    // If MainModule is inaccessible (e.g. elevated ShareX), conservatively treat as running
                    list.Add(p);
                }
            }
            return list;
        }

        private static bool CanWriteDirectory(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                string probe = Path.Combine(path, ".write_probe_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "1");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ExtractScriptsPayload(string scriptsDir)
        {
            if (!Directory.Exists(scriptsDir))
            {
                Directory.CreateDirectory(scriptsDir);
            }

            ExtractResource(ResSteamSortPs1, Path.Combine(scriptsDir, "SteamSort.ps1"));
            ExtractResource(ResWorkerExe, Path.Combine(scriptsDir, "SteamShotWorker.exe"));
        }

        private static string EnsureLocalSteamApiDll(string scriptsDir, string shareXDir, bool isTestMode)
        {
            if (isTestMode) return "";

            string workerExe = Path.Combine(scriptsDir, "SteamShotWorker.exe");
            if (!File.Exists(workerExe)) return "";

            string scriptsDll = Path.Combine(scriptsDir, "steam_api64.dll");
            if (File.Exists(scriptsDll) && RunWorkerCheck(workerExe, "--check-dll \"" + scriptsDll + "\"") != null)
            {
                return T(" - Steamworks DLL   : Ready (" + scriptsDll + ")", " - Steamworks DLL   : 준비 완료 (" + scriptsDll + ")");
            }

            string personalDir = ResolveShareXPersonalDirForSetup(shareXDir);
            string userSteamSortDir = string.IsNullOrEmpty(personalDir) ? null : Path.Combine(personalDir, "SteamSort");
            string userDll = string.IsNullOrEmpty(userSteamSortDir) ? null : Path.Combine(userSteamSortDir, "steam_api64.dll");

            if (!string.IsNullOrEmpty(userDll) && File.Exists(userDll) && RunWorkerCheck(workerExe, "--check-dll \"" + userDll + "\"") != null)
            {
                if (CanWriteDirectory(scriptsDir))
                {
                    try
                    {
                        File.Copy(userDll, scriptsDll, true);
                        return T(" - Steamworks DLL   : Ready (" + scriptsDll + ")", " - Steamworks DLL   : 준비 완료 (" + scriptsDll + ")");
                    }
                    catch { }
                }
                return T(" - Steamworks DLL   : Ready (" + userDll + ")", " - Steamworks DLL   : 준비 완료 (" + userDll + ")");
            }

            string foundSourceDll = RunWorkerCheck(workerExe, "--find-dll");
            if (!string.IsNullOrEmpty(foundSourceDll) && File.Exists(foundSourceDll))
            {
                if (CanWriteDirectory(scriptsDir))
                {
                    try
                    {
                        File.Copy(foundSourceDll, scriptsDll, true);
                        return T(" - Steamworks DLL   : Cached from local Steam library (" + scriptsDll + ")", " - Steamworks DLL   : PC 내 Steam 라이브러리에서 복제 완료 (" + scriptsDll + ")");
                    }
                    catch { }
                }

                if (!string.IsNullOrEmpty(userDll))
                {
                    try
                    {
                        Directory.CreateDirectory(userSteamSortDir);
                        File.Copy(foundSourceDll, userDll, true);
                        return T(" - Steamworks DLL   : Cached from local Steam library (" + userDll + ")", " - Steamworks DLL   : PC 내 Steam 라이브러리에서 복제 완료 (" + userDll + ")");
                    }
                    catch { }
                }
            }

            return T(
                " - Steamworks DLL   : Not found yet (will auto-detect on capture or use folder fallback)",
                " - Steamworks DLL   : 미발견 (캡처 시 자동 탐색하거나 폴더 폴백으로 동작)");
        }

        private static string RunWorkerCheck(string workerExe, string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = workerExe;
                psi.Arguments = arguments;
                psi.WorkingDirectory = Path.GetDirectoryName(workerExe);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;

                using (Process proc = Process.Start(psi))
                {
                    string stdout = proc.StandardOutput.ReadToEnd();
                    if (!proc.WaitForExit(15000))
                    {
                        try { proc.Kill(); } catch { }
                        return null;
                    }
                    if (proc.ExitCode == 0)
                    {
                        string trimmed = stdout.Trim();
                        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string ResolveShareXPersonalDirForSetup(string shareXDir)
        {
            try
            {
                if (File.Exists(Path.Combine(shareXDir, "Portable")))
                {
                    return Path.Combine(shareXDir, "ShareX");
                }
                string defaultPersonal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ShareX");
                foreach (Microsoft.Win32.RegistryKey root in new Microsoft.Win32.RegistryKey[] { Microsoft.Win32.Registry.LocalMachine, Microsoft.Win32.Registry.CurrentUser })
                {
                    try
                    {
                        using (Microsoft.Win32.RegistryKey k = root.OpenSubKey(@"SOFTWARE\ShareX"))
                        {
                            if (k != null)
                            {
                                object v = k.GetValue("PersonalPath");
                                if (v != null && !string.IsNullOrWhiteSpace(v.ToString()))
                                {
                                    string exp = Environment.ExpandEnvironmentVariables(v.ToString().Trim().Trim('"'));
                                    return Path.IsPathRooted(exp) ? exp : Path.GetFullPath(Path.Combine(shareXDir, exp));
                                }
                            }
                        }
                    }
                    catch { }
                }
                foreach (string cfg in new string[] { Path.Combine(shareXDir, "PersonalPath.cfg"), Path.Combine(defaultPersonal, "PersonalPath.cfg") })
                {
                    if (File.Exists(cfg))
                    {
                        string raw = File.ReadAllText(cfg, Encoding.UTF8).Trim();
                        if (!string.IsNullOrWhiteSpace(raw))
                        {
                            string exp = Environment.ExpandEnvironmentVariables(raw.Trim('"'));
                            return Path.IsPathRooted(exp) ? exp : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(cfg), exp));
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

        private static void ExtractResource(string resourceName, string destPath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null)
                {
                    throw new InvalidOperationException(T(
                        "Embedded resource not found: ",
                        "내장 리소스를 찾을 수 없습니다: ") + resourceName);
                }
                using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    s.CopyTo(fs);
                }
            }
        }

        private static string MergeShareXConfig(
            string shareXDir,
            string scriptPath,
            bool keepOriginal,
            bool folderOnly,
            string testConfigDir,
            string overrideConfigDir,
            bool disableAutoUpdate,
            bool isKorean)
        {
            string configDir;
            string modeKey;
            if (!string.IsNullOrWhiteSpace(testConfigDir))
            {
                configDir = testConfigDir;
                modeKey = "Test";
            }
            else if (!string.IsNullOrWhiteSpace(overrideConfigDir))
            {
                configDir = overrideConfigDir;
                modeKey = File.Exists(Path.Combine(shareXDir, "Portable")) ? "Portable" : "Installed";
            }
            else if (File.Exists(Path.Combine(shareXDir, "Portable")))
            {
                configDir = Path.Combine(shareXDir, "ShareX");
                modeKey = "Portable";
            }
            else
            {
                configDir = ResolveShareXPersonalDirForSetup(shareXDir);
                if (string.IsNullOrWhiteSpace(configDir))
                {
                    configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ShareX");
                }
                modeKey = "Installed";
            }

            if (!Directory.Exists(configDir))
            {
                Directory.CreateDirectory(configDir);
            }
            string configPath = Path.Combine(configDir, "ApplicationConfig.json");

            string backupPath = null;
            JsonObject root;
            if (File.Exists(configPath))
            {
                backupPath = configPath + ".bak-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                File.Copy(configPath, backupPath, true);
                string jsonText = File.ReadAllText(configPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(jsonText))
                {
                    root = new JsonObject();
                }
                else
                {
                    object parsed = JsonParser.Parse(jsonText);
                    root = parsed as JsonObject ?? new JsonObject();
                }
            }
            else
            {
                root = new JsonObject();
            }

            if (disableAutoUpdate)
            {
                root.Set("AutoCheckUpdate", false);
            }

            JsonObject dts = root.GetOrCreateObject("DefaultTaskSettings");
            string existingAfterCapture = dts.GetString("AfterCaptureJob");
            List<string> flags = new List<string>();
            if (!string.IsNullOrWhiteSpace(existingAfterCapture) && !existingAfterCapture.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string part in existingAfterCapture.Split(','))
                {
                    string t = part.Trim();
                    if (!string.IsNullOrEmpty(t) && !ContainsString(flags, t))
                    {
                        flags.Add(t);
                    }
                }
            }
            else
            {
                flags.Add("CopyImageToClipboard");
            }
            if (!ContainsString(flags, "SaveImageToFile")) flags.Add("SaveImageToFile");
            if (!ContainsString(flags, "PerformActions")) flags.Add("PerformActions");
            dts.Set("AfterCaptureJob", string.Join(", ", flags.ToArray()));

            List<object> existingActions = dts.GetArray("ExternalPrograms") ?? new List<object>();

            bool useAppDirVar = false;
            foreach (object item in existingActions)
            {
                JsonObject act = item as JsonObject;
                if (act != null && string.Equals(act.GetString("Name"), "SteamSort", StringComparison.Ordinal))
                {
                    string prevArgs = act.GetString("Args") ?? "";
                    if (prevArgs.IndexOf("%ShareXAppDir%", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        useAppDirVar = true;
                        break;
                    }
                }
            }
            if (!useAppDirVar)
            {
                string shareXDll = Path.Combine(shareXDir, "ShareX.dll");
                if (File.Exists(shareXDll))
                {
                    try
                    {
                        byte[] dllBytes = File.ReadAllBytes(shareXDll);
                        if (ContainsUnicodeAsciiToken(dllBytes, "ShareXAppDir"))
                        {
                            useAppDirVar = true;
                        }
                    }
                    catch { }
                }
            }

            string effectiveScriptPath = useAppDirVar ? @"%ShareXAppDir%\Scripts\SteamSort.ps1" : scriptPath;
            string extraFlags = "";
            if (keepOriginal) extraFlags += " -KeepOriginal";
            if (folderOnly) extraFlags += " -FolderOnly";

            string scriptArgs = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + effectiveScriptPath + "\"" + extraFlags + " \"$input\"";
            string psExePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\WindowsPowerShell\v1.0\powershell.exe");

            JsonObject actionObj = new JsonObject();
            actionObj.Set("IsActive", true);
            actionObj.Set("Name", "SteamSort");
            actionObj.Set("Path", psExePath);
            actionObj.Set("Args", scriptArgs);
            actionObj.Set("OutputExtension", "");
            actionObj.Set("Extensions", "jpg, jpeg, png, bmp, tif, tiff");
            actionObj.Set("HiddenWindow", true);
            actionObj.Set("DeleteInputFile", false);

            List<object> newActions = new List<object>();
            bool replaced = false;
            foreach (object item in existingActions)
            {
                JsonObject act = item as JsonObject;
                if (act != null && string.Equals(act.GetString("Name"), "SteamSort", StringComparison.Ordinal))
                {
                    if (!replaced)
                    {
                        newActions.Add(actionObj);
                        replaced = true;
                    }
                }
                else
                {
                    newActions.Add(item);
                }
            }
            if (!replaced)
            {
                newActions.Add(actionObj);
            }
            dts.Set("ExternalPrograms", newActions);

            string outJson = JsonWriter.Serialize(root);
            File.WriteAllText(configPath, outJson, new UTF8Encoding(false));

            string modeLabel;
            if (modeKey == "Test") modeLabel = isKorean ? "테스트 모드" : "Test mode";
            else if (modeKey == "Portable") modeLabel = isKorean ? "포터블 ShareX" : "Portable ShareX";
            else modeLabel = isKorean ? "설치판 ShareX" : "Installed ShareX";

            StringBuilder summary = new StringBuilder();
            if (isKorean)
            {
                string saveModeText = keepOriginal
                    ? "1. 원본 보존 (스팀 + ShareX 폴더 둘 다 보관, -KeepOriginal)"
                    : "2. 단일 관리 (스팀 폴더로 이동, ShareX 원본 정리)";
                summary.AppendLine(" - 환경 구분        : " + modeLabel);
                summary.AppendLine(" - 저장 방식        : " + saveModeText);
                summary.AppendLine(" - 배치된 스크립트  : " + scriptPath);
                summary.AppendLine(" - 연결된 설정 파일 : " + configPath);
                if (!string.IsNullOrEmpty(backupPath))
                {
                    summary.AppendLine(" - 기존 설정 백업   : " + backupPath);
                }
            }
            else
            {
                string saveModeText = keepOriginal
                    ? "1. Keep original (both Steam & ShareX folders, -KeepOriginal)"
                    : "2. Single copy (Steam folder only, delete ShareX original)";
                summary.AppendLine(" - Environment  : " + modeLabel);
                summary.AppendLine(" - Storage mode : " + saveModeText);
                summary.AppendLine(" - Script path  : " + scriptPath);
                summary.AppendLine(" - Config file  : " + configPath);
                if (!string.IsNullOrEmpty(backupPath))
                {
                    summary.AppendLine(" - Config backup: " + backupPath);
                }
            }
            return summary.ToString();
        }

        private static bool ContainsString(List<string> list, string target)
        {
            foreach (string s in list)
            {
                if (string.Equals(s, target, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static bool ContainsUnicodeAsciiToken(byte[] haystack, string asciiToken)
        {
            byte[] needle = Encoding.Unicode.GetBytes(asciiToken);
            if (needle.Length == 0 || haystack.Length < needle.Length) return false;
            int limit = haystack.Length - needle.Length;
            for (int i = 0; i <= limit; i++)
            {
                if (haystack[i] != needle[0]) continue;
                bool match = true;
                for (int j = 1; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return true;
            }
            return false;
        }

        private sealed class JsonObject
        {
            public readonly List<string> Keys = new List<string>();
            public readonly Dictionary<string, object> Map = new Dictionary<string, object>(StringComparer.Ordinal);

            public void Set(string key, object value)
            {
                if (!Map.ContainsKey(key))
                {
                    Keys.Add(key);
                }
                Map[key] = value;
            }

            public object Get(string key)
            {
                object val;
                return Map.TryGetValue(key, out val) ? val : null;
            }

            public string GetString(string key)
            {
                object val = Get(key);
                return val as string;
            }

            public List<object> GetArray(string key)
            {
                return Get(key) as List<object>;
            }

            public JsonObject GetOrCreateObject(string key)
            {
                JsonObject obj = Get(key) as JsonObject;
                if (obj == null)
                {
                    obj = new JsonObject();
                    Set(key, obj);
                }
                return obj;
            }
        }

        private sealed class JsonNumber
        {
            public readonly string Raw;
            public JsonNumber(string raw) { Raw = raw; }
        }

        private sealed class JsonParser
        {
            private readonly string _s;
            private int _pos;

            private JsonParser(string s)
            {
                _s = s;
            }

            public static object Parse(string json)
            {
                JsonParser p = new JsonParser(json);
                p.SkipWs();
                object val = p.ReadValue();
                p.SkipWs();
                return val;
            }

            private void SkipWs()
            {
                while (_pos < _s.Length)
                {
                    char c = _s[_pos];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n') _pos++;
                    else break;
                }
            }

            private object ReadValue()
            {
                SkipWs();
                if (_pos >= _s.Length) throw new FormatException("Unexpected end of JSON.");
                char c = _s[_pos];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == 't') { Expect("true"); return true; }
                if (c == 'f') { Expect("false"); return false; }
                if (c == 'n') { Expect("null"); return null; }
                if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                throw new FormatException("Unexpected JSON character '" + c + "' at position " + _pos);
            }

            private JsonObject ReadObject()
            {
                _pos++; // '{'
                JsonObject obj = new JsonObject();
                SkipWs();
                if (_pos < _s.Length && _s[_pos] == '}')
                {
                    _pos++;
                    return obj;
                }
                while (true)
                {
                    SkipWs();
                    if (_pos >= _s.Length || _s[_pos] != '"') throw new FormatException("Expected string key at position " + _pos);
                    string key = ReadString();
                    SkipWs();
                    if (_pos >= _s.Length || _s[_pos] != ':') throw new FormatException("Expected ':' at position " + _pos);
                    _pos++;
                    object val = ReadValue();
                    obj.Set(key, val);
                    SkipWs();
                    if (_pos >= _s.Length) throw new FormatException("Unterminated JSON object.");
                    char next = _s[_pos++];
                    if (next == '}') break;
                    if (next != ',') throw new FormatException("Expected ',' or '}' at position " + (_pos - 1));
                }
                return obj;
            }

            private List<object> ReadArray()
            {
                _pos++; // '['
                List<object> list = new List<object>();
                SkipWs();
                if (_pos < _s.Length && _s[_pos] == ']')
                {
                    _pos++;
                    return list;
                }
                while (true)
                {
                    list.Add(ReadValue());
                    SkipWs();
                    if (_pos >= _s.Length) throw new FormatException("Unterminated JSON array.");
                    char next = _s[_pos++];
                    if (next == ']') break;
                    if (next != ',') throw new FormatException("Expected ',' or ']' at position " + (_pos - 1));
                }
                return list;
            }

            private string ReadString()
            {
                _pos++; // '"'
                StringBuilder sb = new StringBuilder();
                while (_pos < _s.Length)
                {
                    char c = _s[_pos++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (_pos >= _s.Length) throw new FormatException("Unterminated string escape.");
                        char esc = _s[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_pos + 4 > _s.Length) throw new FormatException("Invalid unicode escape.");
                                int code = Convert.ToInt32(_s.Substring(_pos, 4), 16);
                                _pos += 4;
                                sb.Append((char)code);
                                break;
                            default:
                                throw new FormatException("Invalid JSON escape '\\" + esc + "'");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                throw new FormatException("Unterminated JSON string.");
            }

            private JsonNumber ReadNumber()
            {
                int start = _pos;
                if (_s[_pos] == '-') _pos++;
                while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                if (_pos < _s.Length && _s[_pos] == '.')
                {
                    _pos++;
                    while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                }
                if (_pos < _s.Length && (_s[_pos] == 'e' || _s[_pos] == 'E'))
                {
                    _pos++;
                    if (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-')) _pos++;
                    while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                }
                return new JsonNumber(_s.Substring(start, _pos - start));
            }

            private void Expect(string literal)
            {
                if (_pos + literal.Length > _s.Length || string.CompareOrdinal(_s, _pos, literal, 0, literal.Length) != 0)
                {
                    throw new FormatException("Expected '" + literal + "' at position " + _pos);
                }
                _pos += literal.Length;
            }
        }

        private static class JsonWriter
        {
            public static string Serialize(object value)
            {
                StringBuilder sb = new StringBuilder();
                WriteValue(sb, value, 0);
                return sb.ToString();
            }

            private static void WriteValue(StringBuilder sb, object value, int indent)
            {
                if (value == null)
                {
                    sb.Append("null");
                    return;
                }
                if (value is bool)
                {
                    sb.Append((bool)value ? "true" : "false");
                    return;
                }
                if (value is JsonNumber)
                {
                    sb.Append(((JsonNumber)value).Raw);
                    return;
                }
                string str = value as string;
                if (str != null)
                {
                    WriteString(sb, str);
                    return;
                }
                JsonObject obj = value as JsonObject;
                if (obj != null)
                {
                    WriteObject(sb, obj, indent);
                    return;
                }
                List<object> arr = value as List<object>;
                if (arr != null)
                {
                    WriteArray(sb, arr, indent);
                    return;
                }
                if (value is int || value is long)
                {
                    sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                    return;
                }
                if (value is double || value is float || value is decimal)
                {
                    sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                    return;
                }
                WriteString(sb, value.ToString());
            }

            private static void WriteObject(StringBuilder sb, JsonObject obj, int indent)
            {
                if (obj.Keys.Count == 0)
                {
                    sb.Append("{}");
                    return;
                }
                sb.AppendLine("{");
                for (int i = 0; i < obj.Keys.Count; i++)
                {
                    string key = obj.Keys[i];
                    AppendIndent(sb, indent + 1);
                    WriteString(sb, key);
                    sb.Append(": ");
                    WriteValue(sb, obj.Map[key], indent + 1);
                    if (i < obj.Keys.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
                AppendIndent(sb, indent);
                sb.Append("}");
            }

            private static void WriteArray(StringBuilder sb, List<object> arr, int indent)
            {
                if (arr.Count == 0)
                {
                    sb.Append("[]");
                    return;
                }
                sb.AppendLine("[");
                for (int i = 0; i < arr.Count; i++)
                {
                    AppendIndent(sb, indent + 1);
                    WriteValue(sb, arr[i], indent + 1);
                    if (i < arr.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
                AppendIndent(sb, indent);
                sb.Append("]");
            }

            private static void WriteString(StringBuilder sb, string s)
            {
                sb.Append('"');
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\b': sb.Append("\\b"); break;
                        case '\f': sb.Append("\\f"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        default:
                            if (c < ' ')
                            {
                                sb.Append("\\u");
                                sb.Append(((int)c).ToString("x4"));
                            }
                            else
                            {
                                sb.Append(c);
                            }
                            break;
                    }
                }
                sb.Append('"');
            }

            private static void AppendIndent(StringBuilder sb, int level)
            {
                for (int i = 0; i < level; i++) sb.Append("  ");
            }
        }
    }
}

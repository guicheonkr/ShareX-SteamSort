using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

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
            string installScriptsTarget = null;
            bool folderOnly = false;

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
                else if (a.Equals("--mode", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    mode = args[++i];
                }
                else if (a.Equals("--test-config-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    testConfigDir = args[++i];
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
                exitCode = RunSetup(mode, folderOnly, testConfigDir);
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

        private static int RunSetup(string mode, bool folderOnly, string testConfigDir)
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

            string dllStatus = EnsureLocalSteamApiDll(scriptsDir, shareXDir, isTestMode);

            string configResult = MergeShareXConfig(shareXDir, Path.Combine(scriptsDir, "SteamSort.ps1"), keepOriginal, folderOnly, testConfigDir, _isKorean);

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

        private static string MergeShareXConfig(string shareXDir, string scriptPath, bool keepOriginal, bool folderOnly, string testConfigDir, bool isKorean)
        {
            string psScript = @"& {
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ShareXDir     = $env:SHAREX_SS_DIR
$ScriptPath    = $env:SHAREX_SS_SCRIPT
$KeepOriginal  = [int]$env:SHAREX_SS_KEEP
$FolderOnly    = [int]$env:SHAREX_SS_FOLDERONLY
$TestConfigDir = $env:SHAREX_SS_TESTDIR

function Ensure-PropObject {
    param([psobject]$Parent, [string]$Name)
    $existing = $Parent.PSObject.Properties[$Name]
    if ($null -eq $existing -or $null -eq $existing.Value -or ($existing.Value -isnot [psobject])) {
        $obj = New-Object PSObject
        if ($null -eq $existing) { $Parent | Add-Member -NotePropertyName $Name -NotePropertyValue $obj }
        else { $existing.Value = $obj }
        return $obj
    }
    return $existing.Value
}

function Set-PropValue {
    param([psobject]$Parent, [string]$Name, $Value)
    $existing = $Parent.PSObject.Properties[$Name]
    if ($null -eq $existing) { $Parent | Add-Member -NotePropertyName $Name -NotePropertyValue $Value }
    else { $existing.Value = $Value }
}

function Resolve-CandidatePath {
    param([string]$RawPath, [string]$BaseDir)
    if ([string]::IsNullOrWhiteSpace($RawPath)) { return $null }
    $expanded = [Environment]::ExpandEnvironmentVariables($RawPath.Trim().Trim('""'))
    if ([System.IO.Path]::IsPathRooted($expanded)) { return $expanded }
    if (-not [string]::IsNullOrWhiteSpace($BaseDir)) { return [System.IO.Path]::GetFullPath((Join-Path $BaseDir $expanded)) }
    return [System.IO.Path]::GetFullPath($expanded)
}

function Resolve-InstalledConfigFolder {
    param([string]$ExeDir)
    $defaultPersonal = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'ShareX'
    foreach ($regRoot in @('HKLM:\SOFTWARE\ShareX', 'HKCU:\SOFTWARE\ShareX')) {
        try {
            $val = (Get-ItemProperty -Path $regRoot -Name 'PersonalPath' -ErrorAction SilentlyContinue).PersonalPath
            if (-not [string]::IsNullOrWhiteSpace($val)) { return (Resolve-CandidatePath -RawPath ([string]$val) -BaseDir $ExeDir) }
        } catch {}
    }
    foreach ($cfg in @((Join-Path $ExeDir 'PersonalPath.cfg'), (Join-Path $defaultPersonal 'PersonalPath.cfg'))) {
        if (Test-Path -LiteralPath $cfg) {
            $raw = ([System.IO.File]::ReadAllText($cfg, [System.Text.Encoding]::UTF8)).Trim()
            if (-not [string]::IsNullOrWhiteSpace($raw)) { return (Resolve-CandidatePath -RawPath $raw -BaseDir (Split-Path -Path $cfg -Parent)) }
        }
    }
    return $defaultPersonal
}

if (-not [string]::IsNullOrWhiteSpace($TestConfigDir)) {
    $ConfigDir = $TestConfigDir
    $ModeKey = 'Test'
} elseif (Test-Path -LiteralPath (Join-Path $ShareXDir 'Portable')) {
    $ConfigDir = Join-Path $ShareXDir 'ShareX'
    $ModeKey = 'Portable'
} else {
    $ConfigDir = Resolve-InstalledConfigFolder -ExeDir $ShareXDir
    $ModeKey = 'Installed'
}

if (-not (Test-Path -LiteralPath $ConfigDir)) {
    New-Item -Path $ConfigDir -ItemType Directory -Force | Out-Null
}
$ConfigPath = Join-Path $ConfigDir 'ApplicationConfig.json'

$BackupPath = $null
if (Test-Path -LiteralPath $ConfigPath) {
    $BackupPath = ""$ConfigPath.bak-"" + (Get-Date).ToString('yyyyMMddHHmmss')
    Copy-Item -LiteralPath $ConfigPath -Destination $BackupPath -Force
    $jsonText = [System.IO.File]::ReadAllText($ConfigPath, [System.Text.Encoding]::UTF8)
    if ([string]::IsNullOrWhiteSpace($jsonText)) { $root = New-Object PSObject }
    else { $root = ConvertFrom-Json -InputObject $jsonText }
} else {
    $root = New-Object PSObject
}

$dts = Ensure-PropObject $root 'DefaultTaskSettings'
$existingAfterCapture = [string]($dts.AfterCaptureJob)
$flags = New-Object System.Collections.Generic.List[string]
if (-not [string]::IsNullOrWhiteSpace($existingAfterCapture) -and $existingAfterCapture -ne 'None') {
    foreach ($part in $existingAfterCapture.Split(',')) {
        $t = $part.Trim()
        if ($t -and -not $flags.Contains($t)) { $flags.Add($t) }
    }
} else {
    $flags.Add('CopyImageToClipboard')
}
if (-not $flags.Contains('SaveImageToFile')) { $flags.Add('SaveImageToFile') }
if (-not $flags.Contains('PerformActions'))  { $flags.Add('PerformActions') }
Set-PropValue $dts 'AfterCaptureJob' ($flags -join ', ')

$existingActions = @()
if ($null -ne $dts.PSObject.Properties['ExternalPrograms'] -and $null -ne $dts.ExternalPrograms) {
    $existingActions = @($dts.ExternalPrograms)
}

$useAppDirVar = $false
foreach ($act in $existingActions) {
    if ([string]$act.Name -eq 'SteamSort' -and ([string]$act.Args -like '*%ShareXAppDir%*')) {
        $useAppDirVar = $true
        break
    }
}
if (-not $useAppDirVar) {
    $shareXDll = Join-Path $ShareXDir 'ShareX.dll'
    if (Test-Path -LiteralPath $shareXDll) {
        try {
            $dllBytes = [System.IO.File]::ReadAllBytes($shareXDll)
            if ([System.Text.Encoding]::Unicode.GetString($dllBytes).Contains('ShareXAppDir')) {
                $useAppDirVar = $true
            }
        } catch {}
    }
}
$effectiveScriptPath = if ($useAppDirVar) { '%ShareXAppDir%\Scripts\SteamSort.ps1' } else { $ScriptPath }

$extraFlags = ''
if ($KeepOriginal -eq 1) { $extraFlags += ' -KeepOriginal' }
if ($FolderOnly -eq 1)   { $extraFlags += ' -FolderOnly' }

$scriptArgs = ""-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `""$effectiveScriptPath`""$extraFlags `""`$input`""""

$actionObj = [PSCustomObject]@{
    IsActive        = $true
    Name            = 'SteamSort'
    Path            = ""$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe""
    Args            = $scriptArgs
    OutputExtension = ''
    Extensions      = 'jpg, jpeg, png, bmp, tif, tiff'
    HiddenWindow    = $true
    DeleteInputFile = $false
}

$newActions = New-Object System.Collections.Generic.List[object]
$replaced = $false
foreach ($act in $existingActions) {
    if ([string]$act.Name -eq 'SteamSort') {
        if (-not $replaced) { $newActions.Add($actionObj); $replaced = $true }
    } else {
        $newActions.Add($act)
    }
}
if (-not $replaced) { $newActions.Add($actionObj) }
Set-PropValue $dts 'ExternalPrograms' @($newActions.ToArray())

$outJson = $root | ConvertTo-Json -Depth 50
[System.IO.File]::WriteAllText($ConfigPath, $outJson, (New-Object System.Text.UTF8Encoding($false)))

Write-Output ('MODE=' + $ModeKey)
Write-Output ('CONFIG=' + $ConfigPath)
if ($BackupPath) { Write-Output ('BACKUP=' + $BackupPath) }
}
";

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\WindowsPowerShell\v1.0\powershell.exe");
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command -";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            psi.EnvironmentVariables["SHAREX_SS_DIR"] = shareXDir ?? "";
            psi.EnvironmentVariables["SHAREX_SS_SCRIPT"] = scriptPath ?? "";
            psi.EnvironmentVariables["SHAREX_SS_KEEP"] = keepOriginal ? "1" : "0";
            psi.EnvironmentVariables["SHAREX_SS_FOLDERONLY"] = folderOnly ? "1" : "0";
            psi.EnvironmentVariables["SHAREX_SS_TESTDIR"] = testConfigDir ?? "";

            string stdout;
            string stderr;
            int exitCode;
            using (Process proc = Process.Start(psi))
            {
                var stdoutTask = proc.StandardOutput.ReadToEndAsync();
                var stderrTask = proc.StandardError.ReadToEndAsync();

                proc.StandardInput.WriteLine(psScript);
                proc.StandardInput.WriteLine("");
                proc.StandardInput.Close();

                proc.WaitForExit();
                stdout = stdoutTask.GetAwaiter().GetResult();
                stderr = stderrTask.GetAwaiter().GetResult();
                exitCode = proc.ExitCode;
            }

            if (exitCode != 0)
            {
                throw new InvalidOperationException(
                    (isKorean ? "ShareX 설정 갱신 실패: " : "Failed to update ShareX config: ") + stderr.Trim());
            }

            string modeKey = "";
            string configPath = "";
            string backupPath = "";
            foreach (string rawLine in stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (rawLine.StartsWith("MODE=", StringComparison.Ordinal)) modeKey = rawLine.Substring(5).Trim();
                else if (rawLine.StartsWith("CONFIG=", StringComparison.Ordinal)) configPath = rawLine.Substring(7).Trim();
                else if (rawLine.StartsWith("BACKUP=", StringComparison.Ordinal)) backupPath = rawLine.Substring(7).Trim();
            }

            if (string.IsNullOrEmpty(configPath))
            {
                throw new InvalidOperationException(
                    isKorean ? "ShareX 설정 갱신 결과를 확인할 수 없습니다." : "Failed to verify updated ShareX config path.");
            }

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
    }
}

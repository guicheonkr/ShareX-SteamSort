param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$InputFile,
    [switch]$KeepOriginal,
    [switch]$FolderOnly,
    [switch]$SkipOverlayDllScan,
    [uint32]$TestTargetPid = 0
)

# ================= [사용자 설정 구역] =================
$MoveOriginal           = $true   # $true: 스팀 폴더로 이동(중복 방지) / $false: ShareX 폴더에도 원본 보관 (-KeepOriginal 스위치로도 유지 가능)
$UseSteamApi            = $true   # $true: SteamShotWorker로 실시간 등록 시도 후 실패 시 폴더 폴백 / $false: 폴더 직접 배치만 사용 (-FolderOnly 스위치로도 전환 가능)
$EnableTier4OverlayScan = $true   # $true: 1~3단계 미감지 시 4단계(gameoverlayrenderer*.dll 스캔) 사용 / $false: 모듈 스캔 비활성화 (-SkipOverlayDllScan 스위치로도 비활성화 가능)
$JpegQuality            = 95      # PNG 등 비-JPG 파일 변환 시 품질 (JPG 원본은 재압축 없이 그대로 등록/이동)
$ThumbWidth             = 200     # 폴더 폴백 시 스팀 표준 썸네일 가로 픽셀
$ThumbQuality           = 90      # 폴더 폴백 시 썸네일 JPEG 품질
$ManualAccountId        = ""      # 자동 계정 감지가 안 될 때만 숫자 ID 직접 입력 (예: "123456789")
# =====================================================

$ErrorActionPreference = "Stop"
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch {}
try { [System.Diagnostics.Process]::GetCurrentProcess().PriorityClass = [System.Diagnostics.ProcessPriorityClass]::BelowNormal } catch {}

function Resolve-CandidatePath {
    param([string]$RawPath, [string]$BaseDir)
    if ([string]::IsNullOrWhiteSpace($RawPath)) { return $null }
    $expanded = [Environment]::ExpandEnvironmentVariables($RawPath.Trim().Trim('"'))
    if ([System.IO.Path]::IsPathRooted($expanded)) { return $expanded }
    if (-not [string]::IsNullOrWhiteSpace($BaseDir)) { return [System.IO.Path]::GetFullPath((Join-Path $BaseDir $expanded)) }
    return [System.IO.Path]::GetFullPath($expanded)
}

function Resolve-ShareXPersonalDir {
    $parentDir = Split-Path -Path $PSScriptRoot -Parent
    $grandParentDir = Split-Path -Path $parentDir -Parent
    if (Test-Path -LiteralPath (Join-Path $parentDir "Portable")) {
        return (Join-Path $parentDir "ShareX")
    }
    if ((-not [string]::IsNullOrEmpty($grandParentDir)) -and (Test-Path -LiteralPath (Join-Path $grandParentDir "Portable"))) {
        return $parentDir
    }
    if (Test-Path -LiteralPath (Join-Path $parentDir "ApplicationConfig.json")) {
        return $parentDir
    }

    $defaultPersonal = Join-Path ([Environment]::GetFolderPath("MyDocuments")) "ShareX"
    foreach ($regRoot in @("HKLM:\SOFTWARE\ShareX", "HKCU:\SOFTWARE\ShareX")) {
        try {
            $val = (Get-ItemProperty -Path $regRoot -Name "PersonalPath" -ErrorAction SilentlyContinue).PersonalPath
            if (-not [string]::IsNullOrWhiteSpace($val)) {
                return (Resolve-CandidatePath -RawPath ([string]$val) -BaseDir $parentDir)
            }
        } catch {}
    }
    foreach ($cfg in @((Join-Path $parentDir "PersonalPath.cfg"), (Join-Path $defaultPersonal "PersonalPath.cfg"))) {
        if (Test-Path -LiteralPath $cfg) {
            try {
                $raw = ([System.IO.File]::ReadAllText($cfg, [System.Text.Encoding]::UTF8)).Trim()
                if (-not [string]::IsNullOrWhiteSpace($raw)) {
                    return (Resolve-CandidatePath -RawPath $raw -BaseDir (Split-Path -Path $cfg -Parent))
                }
            } catch {}
        }
    }
    return $defaultPersonal
}

$ShareXPersonalDir = Resolve-ShareXPersonalDir
$LogDir  = Join-Path $ShareXPersonalDir "Logs"
$LogFile = Join-Path $LogDir "steam_sort_error.log"
$UserSteamSortDir = Join-Path $ShareXPersonalDir "SteamSort"

function Write-ErrorLog {
    param([string]$Message)
    $ts = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    try {
        if (-not (Test-Path -LiteralPath $LogDir)) {
            New-Item -Path $LogDir -ItemType Directory -Force | Out-Null
        }
        Add-Content -Path $LogFile -Value "[$ts] $Message" -Encoding UTF8
    } catch {
        $fallbackDir = Join-Path $env:LOCALAPPDATA "ShareX\Logs"
        New-Item -Path $fallbackDir -ItemType Directory -Force | Out-Null
        Add-Content -Path (Join-Path $fallbackDir "steam_sort_error.log") -Value "[$ts] $Message" -Encoding UTF8
    }
}

function Save-Jpeg {
    param(
        [System.Drawing.Image]$Image,
        [string]$Path,
        [long]$Quality = 95
    )
    $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() |
        Where-Object { $_.MimeType -eq "image/jpeg" } |
        Select-Object -First 1
    $encParams = New-Object System.Drawing.Imaging.EncoderParameters(1)
    $encParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter(
        [System.Drawing.Imaging.Encoder]::Quality, $Quality
    )
    try {
        $Image.Save($Path, $codec, $encParams)
    } finally {
        $encParams.Dispose()
    }
}

function Convert-ToUInt32 {
    param($Value)
    if ($null -eq $Value) { return [uint32]0 }
    return [BitConverter]::ToUInt32([BitConverter]::GetBytes([int]$Value), 0)
}

function Report-ShareXOutputPath {
    param([string]$FilePath)
    Write-Output "SHAREX_OUTPUT_PATH=$FilePath"
}

function Remove-InputDeferred {
    param([string]$FilePath)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "$env:SystemRoot\System32\cmd.exe"
    $psi.Arguments = "/c ping -n 2 127.0.0.1 >nul & del /f /q `"$FilePath`""
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
    [void][System.Diagnostics.Process]::Start($psi)
}

function Complete-InputReplacement {
    param(
        [string]$OldPath,
        [string]$NewPath,
        [bool]$DeleteOld
    )
    if (-not $DeleteOld -or [string]::Equals($OldPath, $NewPath, [System.StringComparison]::OrdinalIgnoreCase)) {
        return
    }
    if ([Console]::IsOutputRedirected) {
        # 패치된 ShareX(SHAREX_OUTPUT_PATH 지원): 즉시 원본 정리 후 새 경로를 stdout으로 전달
        Remove-Item -LiteralPath $OldPath -Force
        Report-ShareXOutputPath -FilePath $NewPath
    } else {
        # 원본 ShareX-Classic / 미패치 ShareX: LoadFileStream() 완료 후 지연 삭제로 FileNotFoundException 방지
        Remove-InputDeferred -FilePath $OldPath
    }
}

function Get-ForegroundProcessHelper {
    if (-not ("SteamFgWinHelper" -as [type])) {
        Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public static class SteamFgWinHelper {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct PROCESSENTRY32W {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MODULEENTRY32W {
        public uint dwSize;
        public uint th32ModuleID;
        public uint th32ProcessID;
        public uint GlblcntUsage;
        public uint ProccntUsage;
        public IntPtr modBaseAddr;
        public uint modBaseSize;
        public IntPtr hModule;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szModule;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExePath;
    }

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool Module32FirstW(IntPtr hSnapshot, ref MODULEENTRY32W lpme);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool Module32NextW(IntPtr hSnapshot, ref MODULEENTRY32W lpme);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool CloseHandle(IntPtr hObject);

    public static uint GetForegroundPid() {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return 0;
        uint pid;
        GetWindowThreadProcessId(hwnd, out pid);
        return pid;
    }

    public static string GetExePathForPid(uint pid) {
        if (pid == 0) return null;
        IntPtr hProc = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if (hProc == IntPtr.Zero) return null;
        try {
            var sb = new StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            if (QueryFullProcessImageName(hProc, 0, sb, ref size)) {
                return sb.ToString();
            }
            return null;
        } finally {
            CloseHandle(hProc);
        }
    }

    public static List<uint> GetAncestorPids(uint pid) {
        var result = new List<uint>();
        if (pid == 0) return result;
        var parents = new Dictionary<uint, uint>();
        IntPtr snap = CreateToolhelp32Snapshot(0x00000002, 0); // TH32CS_SNAPPROCESS
        if (snap != new IntPtr(-1)) {
            try {
                var pe = new PROCESSENTRY32W();
                pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W));
                if (Process32FirstW(snap, ref pe)) {
                    do {
                        parents[pe.th32ProcessID] = pe.th32ParentProcessID;
                    } while (Process32NextW(snap, ref pe));
                }
            } finally {
                CloseHandle(snap);
            }
        }
        var seen = new Dictionary<uint, bool>();
        uint cur = pid;
        while (cur != 0 && !seen.ContainsKey(cur)) {
            seen[cur] = true;
            result.Add(cur);
            if (!parents.ContainsKey(cur)) break;
            cur = parents[cur];
        }
        return result;
    }

    public static bool HasSteamOverlayDll(uint pid) {
        if (pid == 0) return false;
        IntPtr snap = CreateToolhelp32Snapshot(0x00000018, pid); // TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32
        if (snap == new IntPtr(-1)) return false;
        try {
            var me = new MODULEENTRY32W();
            me.dwSize = (uint)Marshal.SizeOf(typeof(MODULEENTRY32W));
            if (Module32FirstW(snap, ref me)) {
                do {
                    if (!string.IsNullOrEmpty(me.szModule) &&
                        (string.Equals(me.szModule, "gameoverlayrenderer64.dll", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(me.szModule, "gameoverlayrenderer.dll", StringComparison.OrdinalIgnoreCase))) {
                        return true;
                    }
                } while (Module32NextW(snap, ref me));
            }
        } finally {
            CloseHandle(snap);
        }
        return false;
    }
}
"@
    }
}

function Get-SteamLibraryFolders {
    param([string]$SteamPath)
    $libraries = New-Object System.Collections.Generic.List[string]
    $libraries.Add($SteamPath)

    $vdfPath = Join-Path $SteamPath "steamapps\libraryfolders.vdf"
    if (Test-Path -LiteralPath $vdfPath) {
        $content = Get-Content -LiteralPath $vdfPath -Raw -ErrorAction SilentlyContinue
        foreach ($m in [regex]::Matches($content, '"path"\s+"([^"]+)"')) {
            $libPath = $m.Groups[1].Value.Replace("\\", "\").Replace("/", "\")
            if (-not $libraries.Contains($libPath)) {
                $libraries.Add($libPath)
            }
        }
    }
    return $libraries
}

function Get-SteamGameInstallDir {
    param(
        [System.Collections.Generic.List[string]]$Libraries,
        [uint32]$AppId
    )
    foreach ($lib in $Libraries) {
        $manifest = Join-Path $lib "steamapps\appmanifest_$AppId.acf"
        if (Test-Path -LiteralPath $manifest) {
            $acf = Get-Content -LiteralPath $manifest -Raw -ErrorAction SilentlyContinue
            $match = [regex]::Match($acf, '"installdir"\s+"([^"]+)"')
            if ($match.Success) {
                $installDir = Join-Path $lib ("steamapps\common\" + $match.Groups[1].Value)
                return $installDir.TrimEnd("\") + "\"
            }
        }
    }
    return $null
}

function Test-IsLauncherOrNonGameProcess {
    param([string]$ExePath)
    if ([string]::IsNullOrWhiteSpace($ExePath)) { return $false }
    $fileName = [System.IO.Path]::GetFileName($ExePath).ToLowerInvariant()
    $excludedNames = @(
        "steam.exe", "steamwebhelper.exe", "gameoverlayui.exe",
        "eadesktop.exe", "eacefsubprocess.exe", "eabackgroundservice.exe", "ealocalhostsvc.exe", "easteamlauncher.exe", "easteamauthhelper.exe", "origin.exe",
        "ubisoftconnect.exe", "ubisoftgamelauncher.exe", "upc.exe", "uplaywebcore.exe",
        "epicgameslauncher.exe", "battle.net.exe", "rockstarservice.exe", "socialclubhelper.exe",
        "explorer.exe", "applicationframehost.exe", "sharex.exe",
        "cleanup.exe", "touchup.exe", "ubisoftconnectinstaller.exe", "uplayinstaller.exe"
    )
    if ($excludedNames -contains $fileName) { return $true }
    if ($ExePath -match '\\Rockstar Games\\Launcher\\|\\Electronic Arts\\EA Desktop\\|\\Ubisoft\\Ubisoft Game Launcher\\|\\Epic Games\\Launcher\\') {
        return $true
    }
    return $false
}

function Get-RunningSteamAppCandidates {
    param([uint32]$RunningAppIdReg)

    $runningFlagIds = New-Object System.Collections.Generic.List[uint32]
    $appsRegPath = "HKCU:\Software\Valve\Steam\Apps"
    if (Test-Path -LiteralPath $appsRegPath) {
        Get-ChildItem -Path $appsRegPath -ErrorAction SilentlyContinue | ForEach-Object {
            if ($_.PSChildName -match '^\d+$') {
                $props = Get-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue
                if ($null -ne $props -and $props.Running -eq 1) {
                    $id = [uint32]$_.PSChildName
                    if ($id -gt 0 -and -not $runningFlagIds.Contains($id)) {
                        $runningFlagIds.Add($id)
                    }
                }
            }
        }
    }

    # EA App (EALink=1182480 등) 처럼 RunningAppID가 브릿지 ID를 가리킬 수 있으므로
    # 실제 Apps\*\Running=1 인 게임 ID를 우선 후보로 두고 RunningAppID는 그 다음에 둔다.
    $ordered = New-Object System.Collections.Generic.List[object]
    if ($RunningAppIdReg -gt 0 -and $runningFlagIds.Contains($RunningAppIdReg)) {
        $ordered.Add([PSCustomObject]@{ AppId = $RunningAppIdReg; HasRunningFlag = $true })
    }
    foreach ($id in $runningFlagIds) {
        if ($id -ne $RunningAppIdReg) {
            $ordered.Add([PSCustomObject]@{ AppId = $id; HasRunningFlag = $true })
        }
    }
    if ($RunningAppIdReg -gt 0 -and -not $runningFlagIds.Contains($RunningAppIdReg)) {
        $ordered.Add([PSCustomObject]@{ AppId = $RunningAppIdReg; HasRunningFlag = $false })
    }
    return $ordered
}

function Resolve-ForegroundSteamAppId {
    param(
        [string]$SteamPath,
        [uint32]$RunningAppIdReg,
        [uint32]$TargetPid = 0
    )

    Get-ForegroundProcessHelper
    $fgPid = if ($TargetPid -gt 0) { $TargetPid } else { [SteamFgWinHelper]::GetForegroundPid() }
    if ($fgPid -eq 0) { return [uint32]0 }

    $fgExe = [SteamFgWinHelper]::GetExePathForPid($fgPid)
    if ([string]::IsNullOrWhiteSpace($fgExe)) { return [uint32]0 }
    if (Test-IsLauncherOrNonGameProcess -ExePath $fgExe) { return [uint32]0 }

    $rawCandidates = @(Get-RunningSteamAppCandidates -RunningAppIdReg $RunningAppIdReg)
    if ($rawCandidates.Count -eq 0) { return [uint32]0 }

    $libraries = Get-SteamLibraryFolders -SteamPath $SteamPath
    $candidates = New-Object System.Collections.Generic.List[object]
    foreach ($c in $rawCandidates) {
        $installDir = Get-SteamGameInstallDir -Libraries $libraries -AppId $c.AppId
        $candidates.Add([PSCustomObject]@{
            AppId          = $c.AppId
            HasRunningFlag = $c.HasRunningFlag
            InstallDir     = $installDir
        })
    }

    # 1단계: 현재 포그라운드 프로세스 경로와 각 후보 게임의 installdir 직접 비교
    foreach ($c in $candidates) {
        if (-not [string]::IsNullOrWhiteSpace($c.InstallDir) -and $fgExe.StartsWith($c.InstallDir, [System.StringComparison]::OrdinalIgnoreCase)) {
            return $c.AppId
        }
    }

    # 2단계: 부모 프로세스 트리 중 installdir 내부 런처/래퍼가 있는지 확인
    $ancestors = [SteamFgWinHelper]::GetAncestorPids($fgPid)
    foreach ($apid in $ancestors) {
        if ($apid -eq $fgPid) { continue }
        $aExe = [SteamFgWinHelper]::GetExePathForPid($apid)
        if ([string]::IsNullOrWhiteSpace($aExe)) { continue }
        foreach ($c in $candidates) {
            if (-not [string]::IsNullOrWhiteSpace($c.InstallDir) -and $aExe.StartsWith($c.InstallDir, [System.StringComparison]::OrdinalIgnoreCase)) {
                return $c.AppId
            }
        }
    }

    # 3단계: EA App (steam2ea://launchgame/<AppId>) / Steam GameOverlayUI(-pid/-gameid) 인자 추적
    $overlayProcs = @(Get-CimInstance Win32_Process -Filter "Name = 'GameOverlayUI.exe'" -ErrorAction SilentlyContinue)
    foreach ($ov in $overlayProcs) {
        $cmd = [string]$ov.CommandLine
        if ($cmd -match "(?:^|\s)-pid\s+$fgPid(?:\s|$)" -and $cmd -match "(?:^|\s)-gameid\s+(\d+)(?:\s|$)") {
            return [uint32]$Matches[1]
        }
    }

    foreach ($apid in $ancestors) {
        if ($apid -eq $fgPid) { continue }
        $wp = Get-CimInstance Win32_Process -Filter "ProcessId = $apid" -ErrorAction SilentlyContinue
        if ($null -ne $wp -and -not [string]::IsNullOrWhiteSpace($wp.CommandLine)) {
            $cmd = [string]$wp.CommandLine
            if ($cmd -match 'steam2ea://launchgame/(\d+)') {
                return [uint32]$Matches[1]
            }
            if ($cmd -match '(?:^|\s)-gameid\s+(\d+)(?:\s|$)') {
                return [uint32]$Matches[1]
            }
        }
    }

    # 4단계: 게임 본체가 steamapps\common 외부(예: EA Games, Ubisoft, Rockstar 등)에 설치된 경우
    # Steam 오버레이 DLL(gameoverlayrenderer*.dll)이 실제로 로드된 게임 프로세스만 허용
    if ($EnableTier4OverlayScan -and (-not $SkipOverlayDllScan.IsPresent) -and [SteamFgWinHelper]::HasSteamOverlayDll($fgPid)) {
        $manifested = @($candidates | Where-Object { $_.HasRunningFlag -and -not [string]::IsNullOrWhiteSpace($_.InstallDir) })
        if ($manifested.Count -eq 1) {
            return $manifested[0].AppId
        }
        $regMatch = @($candidates | Where-Object { $_.AppId -eq $RunningAppIdReg -and -not [string]::IsNullOrWhiteSpace($_.InstallDir) })
        if ($regMatch.Count -eq 1) {
            return $regMatch[0].AppId
        }
    }

    return [uint32]0
}

function Get-SteamLibraryManifestSignature {
    param(
        [string]$SteamPath,
        [string]$HintDir
    )
    $parts = New-Object System.Collections.Generic.List[string]
    $libs = Get-SteamLibraryFolders -SteamPath $SteamPath
    $vdfPath = Join-Path $SteamPath "steamapps\libraryfolders.vdf"
    if (Test-Path -LiteralPath $vdfPath) {
        $parts.Add("vdf:" + (Get-Item -LiteralPath $vdfPath).LastWriteTimeUtc.Ticks)
    }
    foreach ($lib in $libs) {
        $saDir = Join-Path $lib "steamapps"
        if (Test-Path -LiteralPath $saDir) {
            $acfs = @(Get-ChildItem -LiteralPath $saDir -Filter "appmanifest_*.acf" -File -ErrorAction SilentlyContinue)
            $maxTick = 0L
            foreach ($a in $acfs) {
                if ($a.LastWriteTimeUtc.Ticks -gt $maxTick) { $maxTick = $a.LastWriteTimeUtc.Ticks }
            }
            $parts.Add("${lib}:$($acfs.Count):$maxTick")
        }
    }
    if (-not [string]::IsNullOrWhiteSpace($HintDir)) {
        $parts.Add("hint:" + $HintDir.ToLowerInvariant())
    }
    return ($parts -join ";")
}

function Ensure-SteamApiDll {
    param(
        [string]$WorkerExe,
        [string]$SteamPath,
        [string]$HintInstallDir
    )
    $scriptsDll = Join-Path $PSScriptRoot "steam_api64.dll"
    if (Test-Path -LiteralPath $scriptsDll) {
        return $scriptsDll
    }

    $userDll = Join-Path $UserSteamSortDir "steam_api64.dll"
    if (Test-Path -LiteralPath $userDll) {
        return $userDll
    }

    $scanStateFile = Join-Path $UserSteamSortDir "dll_scan_state.txt"
    $libSig = Get-SteamLibraryManifestSignature -SteamPath $SteamPath -HintDir $HintInstallDir
    if (Test-Path -LiteralPath $scanStateFile) {
        try {
            $cachedState = ([System.IO.File]::ReadAllText($scanStateFile, [System.Text.Encoding]::UTF8)).Trim()
            if ($cachedState -eq "NONE|$libSig") {
                return $null
            }
        } catch {}
    }

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $WorkerExe
    if (-not [string]::IsNullOrWhiteSpace($HintInstallDir) -and (Test-Path -LiteralPath $HintInstallDir)) {
        $psi.Arguments = "--find-dll `"$HintInstallDir`""
    } else {
        $psi.Arguments = "--find-dll"
    }
    $psi.WorkingDirectory = $PSScriptRoot
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true

    $foundDll = $null
    $proc = [System.Diagnostics.Process]::Start($psi)
    try {
        $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
        $stderrTask = $proc.StandardError.ReadToEndAsync()
        if ($proc.WaitForExit(15000)) {
            $null = $stdoutTask.Wait(1000)
            $null = $stderrTask.Wait(1000)
            if ($proc.ExitCode -eq 0 -and $stdoutTask.IsCompleted) {
                $candidate = $stdoutTask.Result.Trim()
                if (-not [string]::IsNullOrWhiteSpace($candidate) -and (Test-Path -LiteralPath $candidate)) {
                    $foundDll = $candidate
                }
            }
        } else {
            try { $proc.Kill() } catch {}
        }
    } finally {
        $proc.Dispose()
    }

    if (-not [string]::IsNullOrWhiteSpace($foundDll)) {
        try {
            Copy-Item -LiteralPath $foundDll -Destination $scriptsDll -Force
            if (Test-Path -LiteralPath $scanStateFile) { Remove-Item -LiteralPath $scanStateFile -Force -ErrorAction SilentlyContinue }
            return $scriptsDll
        } catch {
            try {
                if (-not (Test-Path -LiteralPath $UserSteamSortDir)) {
                    New-Item -Path $UserSteamSortDir -ItemType Directory -Force | Out-Null
                }
                Copy-Item -LiteralPath $foundDll -Destination $userDll -Force
                if (Test-Path -LiteralPath $scanStateFile) { Remove-Item -LiteralPath $scanStateFile -Force -ErrorAction SilentlyContinue }
                return $userDll
            } catch {
                return $foundDll
            }
        }
    }

    try {
        if (-not (Test-Path -LiteralPath $UserSteamSortDir)) {
            New-Item -Path $UserSteamSortDir -ItemType Directory -Force | Out-Null
        }
        [System.IO.File]::WriteAllText($scanStateFile, "NONE|$libSig", (New-Object System.Text.UTF8Encoding($false)))
    } catch {}
    return $null
}

function Invoke-SteamApiRegistration {
    param(
        [uint32]$AppId,
        [string]$SteamPath,
        [string]$SourceImagePath,
        [string]$ShotDir,
        [string]$ThumbDir,
        [long]$JpegQualityValue
    )

    $workerExe = Join-Path $PSScriptRoot "SteamShotWorker.exe"
    if (-not (Test-Path -LiteralPath $workerExe)) {
        return $null
    }

    if ($null -eq (Get-Process -Name "steam" -ErrorAction SilentlyContinue | Select-Object -First 1)) {
        return $null
    }

    $libraries = Get-SteamLibraryFolders -SteamPath $SteamPath
    $hintInstallDir = Get-SteamGameInstallDir -Libraries $libraries -AppId $AppId
    $steamDll = Ensure-SteamApiDll -WorkerExe $workerExe -SteamPath $SteamPath -HintInstallDir $hintInstallDir
    if ([string]::IsNullOrWhiteSpace($steamDll) -or -not (Test-Path -LiteralPath $steamDll)) {
        return $null
    }

    $tempJpg = $null
    try {
        $ext = [System.IO.Path]::GetExtension($SourceImagePath).ToLowerInvariant()
        $submitPath = $SourceImagePath
        if ($ext -ne ".jpg" -and $ext -ne ".jpeg") {
            Add-Type -AssemblyName System.Drawing
            $tempJpg = Join-Path $env:TEMP ("SteamSort_" + [Guid]::NewGuid().ToString("N") + ".jpg")
            $tmpImg = [System.Drawing.Image]::FromFile($SourceImagePath)
            try {
                Save-Jpeg -Image $tmpImg -Path $tempJpg -Quality $JpegQualityValue
            } finally {
                $tmpImg.Dispose()
            }
            $submitPath = $tempJpg
        }

        $beforeNames = @{}
        if (Test-Path -LiteralPath $ShotDir) {
            Get-ChildItem -LiteralPath $ShotDir -File -ErrorAction SilentlyContinue | ForEach-Object {
                $beforeNames[$_.Name] = $true
            }
        }

        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = $workerExe
        $psi.Arguments = "$AppId `"$submitPath`" - 15000 `"$steamDll`""
        $psi.WorkingDirectory = $PSScriptRoot
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true

        $proc = [System.Diagnostics.Process]::Start($psi)
        try {
            $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
            $stderrTask = $proc.StandardError.ReadToEndAsync()
            if (-not $proc.WaitForExit(15000)) {
                try { $proc.Kill() } catch {}
                Write-ErrorLog "[API fallback] AppId=$AppId worker timed out; using folder fallback."
                return $null
            }
            $null = $stdoutTask.Wait(1000)
            $null = $stderrTask.Wait(1000)
            if ($proc.ExitCode -ne 0) {
                $errDetail = if ($stderrTask.IsCompleted) { $stderrTask.Result.Trim() } else { "" }
                if ($proc.ExitCode -eq 8) {
                    $scriptsDll = Join-Path $PSScriptRoot "steam_api64.dll"
                    $userDll = Join-Path $UserSteamSortDir "steam_api64.dll"
                    if ($steamDll -eq $userDll -or $steamDll -eq $scriptsDll) {
                        Remove-Item -LiteralPath $steamDll -Force -ErrorAction SilentlyContinue
                    }
                }
                Write-ErrorLog "[API fallback] AppId=$AppId exit=$($proc.ExitCode) $errDetail"
                return $null
            }
        } finally {
            $proc.Dispose()
        }

        for ($attempt = 0; $attempt -lt 6; $attempt++) {
            if (Test-Path -LiteralPath $ShotDir) {
                $created = @(Get-ChildItem -LiteralPath $ShotDir -File -Filter "*.jpg" -ErrorAction SilentlyContinue |
                    Where-Object { -not $beforeNames.ContainsKey($_.Name) } |
                    Sort-Object LastWriteTimeUtc -Descending)
                if ($created.Count -gt 0) {
                    $newMain = $created[0].FullName
                    $newThumb = Join-Path $ThumbDir $created[0].Name
                    if ((Test-Path -LiteralPath $newMain) -and (Test-Path -LiteralPath $newThumb)) {
                        return $newMain
                    }
                }
            }
            Start-Sleep -Milliseconds 50
        }

        Write-ErrorLog "[API fallback] AppId=$AppId worker returned 0 but new screenshot was not detected in $ShotDir; using folder fallback."
        return $null
    } catch {
        Write-ErrorLog "[API fallback] AppId=$AppId exception: $($_.Exception.Message)"
        return $null
    } finally {
        if ($null -ne $tempJpg -and (Test-Path -LiteralPath $tempJpg)) {
            Remove-Item -LiteralPath $tempJpg -Force -ErrorAction SilentlyContinue
        }
    }
}

$mutex = $null
$hasMutex = $false

try {
    # 1. ShareX 파일 쓰기 완료 대기 (최대 2초)
    $ready = $false
    for ($i = 0; $i -lt 20; $i++) {
        if (Test-Path -LiteralPath $InputFile) {
            try {
                $fs = [System.IO.File]::Open($InputFile, "Open", "Read", "None")
                $fs.Close()
                $fs.Dispose()
                $ready = $true
                break
            } catch {
                Start-Sleep -Milliseconds 100
            }
        } else {
            Start-Sleep -Milliseconds 100
        }
    }
    if (-not $ready) {
        throw "Input file not accessible: $InputFile"
    }

    # 2. Steam 레지스트리에서 경로 및 실행 중 AppID 조회
    $steamReg  = Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue
    $activeReg = Get-ItemProperty -Path "HKCU:\Software\Valve\Steam\ActiveProcess" -ErrorAction SilentlyContinue

    $runningAppIdReg = Convert-ToUInt32 $steamReg.RunningAppID
    $steamPathRaw    = $steamReg.SteamPath

    if ([string]::IsNullOrWhiteSpace($steamPathRaw)) {
        exit 0
    }

    $steamPath = $steamPathRaw.Replace("/", "\")

    # 게임이 백그라운드에 켜져 있거나 EA Link(1182480) 등 외부 런처를 거치더라도 현재 활성 창에 맞는 실제 Steam AppID 확정
    $runningAppId = Resolve-ForegroundSteamAppId -SteamPath $steamPath -RunningAppIdReg $runningAppIdReg -TargetPid $TestTargetPid
    if ($runningAppId -eq 0) {
        if ($TestTargetPid -eq 0 -and $UseSteamApi -and (-not $FolderOnly.IsPresent)) {
            $workerExe = Join-Path $PSScriptRoot "SteamShotWorker.exe"
            if (Test-Path -LiteralPath $workerExe) {
                $null = Ensure-SteamApiDll -WorkerExe $workerExe -SteamPath $steamPath -HintInstallDir ""
            }
        }
        exit 0
    }

    if ($TestTargetPid -gt 0) {
        Write-Output "RESOLVED_APPID=$runningAppId"
        exit 0
    }

    # 연사 시 동시 실행 간 파일명 충돌 방지를 위한 네임드 뮤텍스
    $mutex = New-Object System.Threading.Mutex($false, "Local\ShareX_SteamSort_Mutex")
    try {
        $hasMutex = $mutex.WaitOne(15000)
    } catch [System.Threading.AbandonedMutexException] {
        $hasMutex = $true
    }
    if (-not $hasMutex) {
        throw "Timed out waiting for SteamSort mutex."
    }

    # 3. Steam AccountID (userdata 폴더명) 확정
    $accountId = $ManualAccountId.Trim()
    if ([string]::IsNullOrEmpty($accountId)) {
        $activeUid = Convert-ToUInt32 $activeReg.ActiveUser
        if ($activeUid -gt 0) {
            $accountId = $activeUid.ToString()
        } else {
            $userdataRoot = Join-Path $steamPath "userdata"
            $dirs = @(Get-ChildItem -Path $userdataRoot -Directory -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -match '^\d+$' -and $_.Name -ne "0" })
            if ($dirs.Count -eq 1) {
                $accountId = $dirs[0].Name
            } else {
                throw "Cannot auto-detect Steam AccountID. Set ManualAccountId in script."
            }
        }
    }

    # 4. 스팀 스크린샷 & 썸네일 경로 준비
    $shotDir  = Join-Path $steamPath "userdata\$accountId\760\remote\$runningAppId\screenshots"
    $thumbDir = Join-Path $shotDir "thumbnails"
    $shouldDeleteOriginal = $MoveOriginal -and (-not $KeepOriginal.IsPresent)

    # 4-1. 1순위: SteamShotWorker(Steamworks API) 실시간 등록 시도
    if ($UseSteamApi -and (-not $FolderOnly.IsPresent)) {
        $apiDestFile = Invoke-SteamApiRegistration -AppId $runningAppId -SteamPath $steamPath -SourceImagePath $InputFile -ShotDir $shotDir -ThumbDir $thumbDir -JpegQualityValue $JpegQuality
        if (-not [string]::IsNullOrWhiteSpace($apiDestFile)) {
            Complete-InputReplacement -OldPath $InputFile -NewPath $apiDestFile -DeleteOld $shouldDeleteOriginal
            exit 0
        }
    }

    # 4-2. 2순위(폴백): 폴더 직접 배치 + 200px 썸네일 생성
    if (-not (Test-Path -LiteralPath $thumbDir)) {
        New-Item -Path $thumbDir -ItemType Directory -Force | Out-Null
    }

    # 5. 스팀 표준 파일명 생성 (같은 1초 내 연사 시 _1, _2, _3 자동 증가)
    $stamp = (Get-Date).ToString("yyyyMMddHHmmss")
    $idx = 1
    do {
        $baseName  = "${stamp}_${idx}.jpg"
        $destFile  = Join-Path $shotDir $baseName
        $destThumb = Join-Path $thumbDir $baseName
        $idx++
    } while ((Test-Path -LiteralPath $destFile) -or (Test-Path -LiteralPath $destThumb))

    # 6. 원본 배치 (JPG는 화질 손실 없이 직복사 / 그 외 포맷은 JPEG 95 인코딩)
    Add-Type -AssemblyName System.Drawing
    $ext = [System.IO.Path]::GetExtension($InputFile).ToLowerInvariant()

    if ($ext -eq ".jpg" -or $ext -eq ".jpeg") {
        Copy-Item -LiteralPath $InputFile -Destination $destFile -Force
    } else {
        $tmpImg = [System.Drawing.Image]::FromFile($InputFile)
        try {
            Save-Jpeg -Image $tmpImg -Path $destFile -Quality $JpegQuality
        } finally {
            $tmpImg.Dispose()
        }
    }

    # 7. 가로 200px 고품질 썸네일 생성
    $srcImg = [System.Drawing.Image]::FromFile($destFile)
    try {
        $thumbH = [Math]::Max(1, [int][Math]::Round($srcImg.Height * ($ThumbWidth / [double]$srcImg.Width)))
        $thumbBmp = New-Object System.Drawing.Bitmap($ThumbWidth, $thumbH)
        try {
            $gfx = [System.Drawing.Graphics]::FromImage($thumbBmp)
            try {
                $gfx.InterpolationMode  = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $gfx.SmoothingMode      = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $gfx.PixelOffsetMode    = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $gfx.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                $gfx.DrawImage($srcImg, 0, 0, $ThumbWidth, $thumbH)
            } finally {
                $gfx.Dispose()
            }
            Save-Jpeg -Image $thumbBmp -Path $destThumb -Quality $ThumbQuality
        } finally {
            $thumbBmp.Dispose()
        }
    } finally {
        $srcImg.Dispose()
    }

    # 8. 원본+썸네일 모두 정상 생성 확인 후 ShareX 버전에 맞춰 원본 정리 및 경로 보고
    if ((Test-Path -LiteralPath $destFile) -and (Test-Path -LiteralPath $destThumb)) {
        Complete-InputReplacement -OldPath $InputFile -NewPath $destFile -DeleteOld $shouldDeleteOriginal
    }
} catch {
    Write-ErrorLog "$($_.Exception.Message)"
    exit 1
} finally {
    if ($hasMutex -and $null -ne $mutex) {
        try { $mutex.ReleaseMutex() } catch {}
    }
    if ($null -ne $mutex) {
        $mutex.Dispose()
    }
}

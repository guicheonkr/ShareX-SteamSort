$ErrorActionPreference = "Stop"
$RepoRoot = $PSScriptRoot
$DistDir = Join-Path $RepoRoot "dist"
$FwDir = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319"
$Csc = Join-Path $FwDir "csc.exe"

if (-not (Test-Path -LiteralPath $Csc)) {
    throw ".NET Framework 4.8 csc.exe not found at $Csc"
}

New-Item -Path $DistDir -ItemType Directory -Force | Out-Null

$WorkerSrc = Join-Path $RepoRoot "SteamShotWorker\Program.cs"
$WorkerExe = Join-Path $DistDir "SteamShotWorker.exe"
$SetupSrc  = Join-Path $RepoRoot "SetupTool\Program.cs"
$SetupExe  = Join-Path $DistDir "Setup-ShareX-SteamSort.exe"
$ScriptPs1 = Join-Path $RepoRoot "SteamSort.ps1"

Push-Location $DistDir
try {
    Write-Host "[1/2] Building SteamShotWorker.exe (net48 x64)..." -ForegroundColor Cyan
    & $Csc /nologo /target:exe /platform:x64 /optimize+ /nostdlib+ `
        /r:"$FwDir\mscorlib.dll" /r:"$FwDir\System.dll" `
        /out:$WorkerExe $WorkerSrc
    if ($LASTEXITCODE -ne 0) { throw "SteamShotWorker.exe compile failed." }

    Write-Host "[2/2] Building Setup-ShareX-SteamSort.exe (net48 x64, single-file)..." -ForegroundColor Cyan
    & $Csc /nologo /target:exe /platform:x64 /optimize+ /nostdlib+ `
        /r:"$FwDir\mscorlib.dll" /r:"$FwDir\System.dll" `
        /resource:"$ScriptPs1,SteamSort.ps1" `
        /resource:"$WorkerExe,SteamShotWorker.exe" `
        /out:$SetupExe $SetupSrc
    if ($LASTEXITCODE -ne 0) { throw "Setup-ShareX-SteamSort.exe compile failed." }
} finally {
    Pop-Location
}

Write-Host ""
Write-Host "Build succeeded:" -ForegroundColor Green
Get-Item $WorkerExe, $SetupExe | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize

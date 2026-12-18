# Changelog

All notable changes to **ShareX-SteamSort** are documented in this file.

## [Unreleased]

### Documentation & Repository
- Added `docs/demo.gif` preview to `README.md` and `README.ko.md`.
- Added `.github/ISSUE_TEMPLATE/config.yml` and numbered English/Korean issue templates (`01`–`04`) for general bugs/features and game detection reports.
- Added `CHANGELOG.md`.
- Published the GPL v3 modified `ShareX-HDR` source archive (`ShareX-HDR-21.0.6-Patched-source.zip`) directly as a GitHub Release asset alongside the integrated builds and updated source links accordingly.

## [v21.0.6-steamsort-r1] - 2026-12-18

### Added
- **4-tier active game detection (`SteamSort.ps1`)**: Resolves the foreground Steam AppID across native Steam games, EA App (`EALink` bridge AppID / `steam2ea://`), Ubisoft Connect, multi-game switching, and games installed outside `steamapps\common`, while ignoring non-game/launcher foreground windows.
- **Live Steamworks registration (`SteamShotWorker.exe`)**: Calls `ISteamScreenshots::AddScreenshotToLibrary` via dynamic `LoadLibraryExW` and manual callback dispatch so screenshots appear immediately in Steam without restarting.
- **Automatic local Valve DLL discovery & verification**: Discovers a genuine Valve-signed, 64-bit `steam_api64.dll` from the user's local Steam library (using PE export checks and `WinVerifyTrust` Authenticode verification) and caches it locally without bundling or redistributing Valve binaries.
- **Automatic folder fallback**: Places `yyyyMMddHHmmss_1.jpg` (`_2`, `_3`...) and 200px thumbnails directly under `userdata\<AccountID>\760\remote\<AppID>\screenshots\` when Steam is closed, the game is a non-Steam shortcut, privilege levels differ, no compatible local DLL is found, or `-FolderOnly` is set.
- **One-shot setup utility (`Setup-ShareX-SteamSort.exe`)**: Auto-detects installed vs. portable ShareX and OS language (English/Korean), extracts `Scripts\`, backs up and directly merges `ApplicationConfig.json` in C# (no PowerShell invocation or `%TEMP%` script drop), and supports `%ShareXAppDir%` detection.
- **Safety & low-overhead options**: Runs `SteamSort.ps1` and `SteamShotWorker.exe` at `BelowNormal` CPU priority and provides `-SkipOverlayDllScan` (`$EnableTier4OverlayScan`) to disable Tier 4 module enumeration.
- **Zero-dependency local build (`build.ps1`)**: Compiles `SteamShotWorker.exe` and single-file `Setup-ShareX-SteamSort.exe` using the built-in Windows `.NET Framework 4.8` `csc.exe`.
- **Patched `ShareX-HDR` integrated builds**: Packages `ShareX-HDR` (`steamsort-patched`) with 4K HDR D3D11/WinRT thread and LOH memory leak fixes, `SHAREX_OUTPUT_PATH=` tracking for single-copy mode, and `%ShareXAppDir%` portable support.

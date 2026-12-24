# Changelog

All notable changes to **ShareX-SteamSort** are documented in this file.

## [Unreleased]

## [v21.0.6-steamsort-r3] - 2026-12-24

### Patched `ShareX-HDR` Integrated Build
- **Modern Image Editor memory leak fix (`ShareX.ImageEditor`, `TaskHelpers.cs`)**:
  - Updated `EditorWindow.OnClosed()` to dispose all editor bitmaps, `EditorCore` history/annotations, `SpotlightOverlayControl` blur cache, `SKCanvasControl` backing `WriteableBitmap`, and `MainViewModel` bitmaps inside `finally` after `base.OnClosed(e)` so `AvaloniaIntegration` result/HDR overlay export handlers run first, then calls `SKGraphics.PurgeAllCaches()`.
  - Cleared static `MainViewModel.Current`, disposed replaced `PreviewImage` instances, and added `CancellationTokenSource` cancellation (`CancelNotifications()`) in `MainViewModel.Notifications.cs` so in-flight toast delays or hover-wait loops terminate immediately on window close.
  - Added `_isDisposed` and lock guards in `SKCanvasControl` and `EditorView` (`RenderCore()` and `_editorCore.ImageChanged`) to prevent post-close callbacks after destructive edits (e.g., crop) from re-allocating bitmaps, and detached all `MainViewModel`/`Window`/`ThemeManager`/selection event subscriptions on close/unload.
  - Disposed the input GDI+ `Bitmap` in `TaskHelpers.AnnotateImageModern()` immediately after converting to `SKBitmap` (matching `AnnotateImageLegacy`).
- **Upstream PR**: Submitted standalone patch via `GotoFinal/ShareX-HDR` PR `#34` (`ShareX/ShareX-Classic` does not include the Avalonia `ShareX.ImageEditor`).
- **Packaging**: Rebuilt `r3` installer, portable zip (preserving upstream `ShareX-HDR` portable layout), and GPL v3 source archive (`ShareX-HDR-21.0.6-Patched-r3-source.zip`).

### Documentation
- Updated `README.md`, `README.ko.md`, `SECURITY.md`, and `CHANGELOG.md` for `v21.0.6-steamsort-r3` and upstream PR `#34`.

## [v21.0.6-steamsort-r2] - 2026-12-19

### Patched `ShareX-HDR` Integrated Build
- **Clipboard GDI `HBITMAP` leak fix (`ClipboardHelpers.cs`)**: Wrapped WinForms `DataObject` (`copy = true`) with `NonLeakingBitmapDataObject` so intermediate `Bitmap.GetHbitmap()` DIBSECTION handles are deleted immediately after `CopyImage`, eliminating per-capture GDI/private memory leaks on 4K clipboard copies.
- **Task image & toast memory fix (`TaskManager.cs`)**: Passed an owned resized/cloned bitmap to toast notifications instead of setting `KeepImage = true`, and disposed completed `WorkerTask` images immediately.
- **Lazy thumbnail panels (`TaskManager.cs`, `TaskThumbnailView.cs`, `MainForm.cs`)**: Deferred `TaskThumbnailPanel` creation until `ThumbnailView` is active, avoiding unnecessary panel/thumbnail overhead in `ListView` mode.
- **HDR external-action handling (`WorkerTask.cs`, `ShareX-HDR-SteamSort-setup.iss`)**: Skipped the external-action HDR-to-SDR fallback dialog when `OutputMode` is `SdrOnly`, skipped redundant `LoadFileStream()` reopening after actions when `!Info.IsUploadJob`, and parameterized `ReleaseRevision` (`r2`) in the Inno Setup script.
- **Portable package parity**: Included `recorder-devices-0.12.10-setup.exe` (matching upstream `ShareX-HDR` portable layout) and updated `README-SteamSort.txt` (`-KeepOriginal` default) in `ShareX-HDR-21.0.6-Patched-SteamSort-r2-portable-x64.zip`.
- **Upstream PRs & Issues**: Submitted standalone patches via `GotoFinal/ShareX-HDR` PRs `#29`–`#33` and `ShareX/ShareX-Classic` Issues `#7`–`#10`.

### Documentation & Repository
- Added `docs/demo.gif` preview to `README.md` and `README.ko.md`.
- Added `.github/ISSUE_TEMPLATE/config.yml` and numbered English/Korean issue templates (`01`–`04`) for general bugs/features and game detection reports.
- Added `CHANGELOG.md` and `SECURITY.md` (updated for `v21.0.6-steamsort-r2`).
- Published the GPL v3 modified `ShareX-HDR` source archive (`ShareX-HDR-21.0.6-Patched-r2-source.zip`) directly as a GitHub Release asset alongside the integrated builds and updated source links accordingly.

## [v21.0.6-steamsort-r1] - 2026-12-18

### Added
- **4-tier active game detection (`SteamSort.ps1`)**: Resolves the foreground Steam AppID across native Steam games, EA App (`EALink` bridge AppID / `steam2ea://`), Ubisoft Connect, multi-game switching, and games installed outside `steamapps\common`, while ignoring non-game/launcher foreground windows.
- **Live Steamworks registration (`SteamShotWorker.exe`)**: Calls `ISteamScreenshots::AddScreenshotToLibrary` via dynamic `LoadLibraryExW` and manual callback dispatch so screenshots appear immediately in Steam without restarting.
- **Automatic local Valve DLL discovery & verification**: Discovers a genuine Valve-signed, 64-bit `steam_api64.dll` from the user's local Steam library (using PE export checks and `WinVerifyTrust` Authenticode verification) and caches it locally without bundling or redistributing Valve binaries.
- **Automatic folder fallback**: Places `yyyyMMddHHmmss_1.jpg` (`_2`, `_3`...) and 200px thumbnails directly under `userdata\<AccountID>\760\remote\<AppID>\screenshots\` when Steam is closed, the game is a non-Steam shortcut, privilege levels differ, no compatible local DLL is found, or `-FolderOnly` is set.
- **One-shot setup utility (`Setup-ShareX-SteamSort.exe`)**: Auto-detects installed vs. portable ShareX and OS language (English/Korean), extracts `Scripts\`, backs up and directly merges `ApplicationConfig.json` in C# (no PowerShell invocation or `%TEMP%` script drop), and supports `%ShareXAppDir%` detection.
- **Safety & low-overhead options**: Runs `SteamSort.ps1` and `SteamShotWorker.exe` at `BelowNormal` CPU priority and provides `-SkipOverlayDllScan` (`$EnableTier4OverlayScan`) to disable Tier 4 module enumeration.
- **Zero-dependency local build (`build.ps1`)**: Compiles `SteamShotWorker.exe` and single-file `Setup-ShareX-SteamSort.exe` using the built-in Windows `.NET Framework 4.8` `csc.exe`.
- **Patched `ShareX-HDR` integrated builds**: Packages patched `ShareX-HDR` (`v21.0.6`) with 4K HDR D3D11/WinRT thread and LOH memory leak fixes, `SHAREX_OUTPUT_PATH=` tracking for single-copy mode, and `%ShareXAppDir%` portable support.

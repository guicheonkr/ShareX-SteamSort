[English](README.md) | [한국어](README.ko.md)

# ShareX-SteamSort

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-FF5E5B?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/dracodot)

**Capture screenshots with ShareX without the Steam Overlay and save them to your Steam library in real time!**

Keep your ShareX (`ShareX-Classic` / `ShareX-HDR`) hotkeys, image formats, and editing workflows while organizing every in-game capture right inside Steam's Screenshot Manager:

- **Zero Steam Overlay needed** — Works with the Steam In-Game Overlay turned off, with **instant live library sync** (no Steam restart required; safely falls back to local folder saving if Steam is closed).
- **Games only, zero clutter** — Sends only screenshots taken inside Steam games to Steam, keeping all other captures in your regular ShareX folder.
- **HDR-ready with `ShareX-HDR`** — Pair with [`ShareX-HDR`](https://github.com/GotoFinal/ShareX-HDR) to collect clean, tone-mapped HDR screenshots without blown-out brightness *(handled by `ShareX-HDR` itself)*.
- **Safe & lightweight** — No DLL injection, no bundled Valve binaries, and low background CPU priority (`BelowNormal`).

![ShareX-SteamSort Demo](docs/demo.gif)

---

## Quick Choice (3-Second Guide)

| Your Setup | Recommended Download ([Latest Release](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)) |
| :--- | :--- |
| Already using `ShareX-Classic` or `ShareX-HDR` | **`Setup-ShareX-SteamSort.exe`** (one-shot setup tool for installed & portable ShareX) |
| Want 4K HDR / clipboard / toast / Modern Image Editor memory & thread leak fixes + single-copy main window preview | **Patched `ShareX-HDR` + SteamSort integrated build** (Installer or Portable) |

---

## Key Features

- **Steam library integration without the Steam Overlay**
  - Detects games by installation path and process tree even when the Steam Overlay is disabled, keeping your ShareX hotkeys, image formats, and workflows intact while saving screenshots to Steam's screenshot manager (ready for Steam Cloud upload as well).
  - Paired with [`ShareX-HDR`](https://github.com/GotoFinal/ShareX-HDR), tone-mapped HDR captures can be collected into your Steam library in the same way—also avoiding the washed-out / broken HDR brightness issue when capturing HDR games. *(Note: HDR capture and tone-mapping / brightness fixes are achievements of `ShareX-HDR` itself, not `ShareX-SteamSort`, and are highlighted alongside here because they are especially useful and important for HDR screenshots.)*
- **Separates game captures from non-game captures**
  - Even if a Steam game is running in the background, screenshots are only routed to Steam when the **current foreground (active) window belongs to the actual game process**.
  - Captures of the desktop, web browsers, messengers, or launcher UIs stay in your regular ShareX output folder.
- **Handles multi-launcher and multi-game edge cases**
  - Uses a 4-tier detection pipeline covering native Steam games, **EA App (`EALink` bridge AppID handling)**, **Ubisoft Connect**, switching between multiple running games, and games installed outside `steamapps\common`. *(Not every edge case on Steam has been tested—please report any new cases you encounter!)*
- **Choose between keeping both copies or single-copy management**
  - **1. Keep original (both copies)**: Registers the screenshot in Steam while keeping the original file in your ShareX folder.
  - **2. Single copy (delete ShareX original)**: Removes the temporary ShareX file so only one copy remains in Steam's screenshot folder.
  - In single-copy mode, the ShareX original is only deleted after confirming both the Steam JPEG and 200px thumbnail have been created. (On failure, an error log is written and the ShareX original is preserved.)
- **Zero bundled Valve binaries & low background overhead**
  - Does **not** bundle or redistribute `steam_api64.dll`. Instead, it automatically discovers and locally caches a genuine Valve-signed `steam_api64.dll` from your installed Steam library (at setup or first capture), and runs background conversion/registration at `BelowNormal` process priority to avoid competing with your game.
- **Preserves your existing ShareX settings**
  - Backs up `ApplicationConfig.json` before merging only the minimum fields needed to hook up the action, leaving your image format (PNG/JPG), filename pattern, and hotkeys untouched.
- **Patched `ShareX-HDR + SteamSort` integrated build**
  - Includes D3D11/WinRT thread and LOH memory leak fixes for repeated 4K HDR captures, clipboard GDI `HBITMAP` and toast/task image memory leak fixes, Modern Image Editor (`ShareX.ImageEditor`) close-time bitmap/timer/event memory leak fixes, lazy thumbnail panel creation, output path tracking (`SHAREX_OUTPUT_PATH=`) for single-copy mode and any other External Actions that rename or move files, and `%ShareXAppDir%` portable support. *(Submitted upstream to `ShareX-HDR` and `ShareX-Classic`.)*

---

## Installation

### 1. Setup tool for existing ShareX installations ([Latest Release](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest))
If you already use `ShareX-Classic` or `ShareX-HDR`, you only need **`Setup-ShareX-SteamSort.exe`** (works for both installed and portable ShareX).
*(This is a one-shot setup utility: it does not register in the Windows Registry or Start Menu, only copies `Scripts\` and updates `ApplicationConfig.json`. Built on .NET Framework 4.8 included in Windows 10/11—no extra runtime required.)*
1. Download `Setup-ShareX-SteamSort.exe` from [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest).
2. Move it into **your ShareX folder (where `ShareX.exe` lives)**:
   - Installed: usually `C:\Program Files\ShareX`
   - Portable: your extracted ShareX folder
3. Double-click `Setup-ShareX-SteamSort.exe`.
   - If ShareX is currently running, it will prompt you to close ShareX first.
   - For `Program Files`, a single UAC prompt may appear to create `Scripts\`. (Portable folders run without elevation.)
4. Choose `[1]` (Keep original — both copies) or `[2]` (Single copy — Steam folder only). *(Re-run the tool anytime to switch `1 ↔ 2`.)*
5. Afterwards, you may delete `Setup-ShareX-SteamSort.exe`; keep the `Scripts\` folder (`SteamSort.ps1`, `SteamShotWorker.exe`, and locally cached `steam_api64.dll` if discovered).

### 2. Patched `ShareX-HDR` + SteamSort integrated builds ([Latest Release](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest))
Includes 4K HDR / clipboard / toast / Modern Image Editor memory & thread leak fixes, output path tracking (`SHAREX_OUTPUT_PATH=`), and `%ShareXAppDir%` portable variable support.
- **2-1. Installer**: `ShareX-HDR-<version>-Patched-SteamSort-<rev>-setup-x64.exe`
  - Default install path: `C:\Program Files\ShareX`
  - Choose `1. Keep original screenshot in ShareX folder as well (-KeepOriginal)` or `2. Single copy in Steam folder only (delete ShareX original)` during setup
- **2-2. Portable**: `ShareX-HDR-<version>-Patched-SteamSort-<rev>-portable-x64.zip`
  - Extract and run `ShareX.exe` (default: `1. Keep original (-KeepOriginal)`; uses `%ShareXAppDir%` so moving the folder keeps working)

---

<details>
<summary><strong>Why This Exists (Background)</strong></summary>

1. **Steam's built-in screenshots require the Steam Overlay**
   - Steam's default screenshot hotkey (`F12`) only works when the **Steam In-Game Overlay** is enabled.
   - `ShareX-SteamSort` was created as an alternative to save game screenshots into your Steam library with the overlay turned off.
   - It also lets you use ShareX (`ShareX-Classic` / `ShareX-HDR`) capture and editing features while still keeping game screenshots organized inside Steam's per-game screenshot manager.
2. **Separating game screenshots from everyday captures**
   - With ShareX alone, in-game screenshots and regular desktop captures (browsers, messengers, documents) all go into the same date-based folder (`Screenshots\yyyy-MM`).
   - This automates sorting, converting, and formatting captures to match Steam's rules (`yyyyMMddHHmmss_1.jpg` + `thumbnails\`).
3. **Edge cases in naive sorting scripts**
   - Relying only on Steam's `RunningAppID` registry value can misfile Alt+Tab browser captures into a game folder, or misclassify/miss games launched through external launchers such as **EA App (`EALink`)** and **Ubisoft Connect**, as well as multiple games running simultaneously.
4. **Preserving ShareX main window previews (*Patched ShareX-HDR integrated build*)**
   - *This applies to the patched `ShareX-HDR` integrated build rather than the `SteamSort` script itself.*
   - When an external script moves the original screenshot file, unpatched ShareX cannot locate the moved file in the main window's recent capture preview. The patched integrated build uses output path tracking (`SHAREX_OUTPUT_PATH=`) so the preview continues to work after moving files.

</details>

<details>
<summary><strong>How It Works (4-Tier Detection &amp; Live API Pipeline)</strong></summary>

1. **ShareX capture**: When ShareX saves a captured image, it triggers the external action (`SteamSort.ps1`) at `BelowNormal` CPU priority. *(Does not run if `Save image to file` is turned off.)*
2. **Foreground window & game resolution (4 tiers)**:
   - Immediately exits (leaving the file in your ShareX folder) if the foreground window is a non-game or launcher process (`steam.exe`, `eadesktop.exe`, `ubisoftconnect.exe`, `epicgameslauncher.exe`, `explorer.exe`, `sharex.exe`, etc.).
   - Matches against running Steam app candidates in order: **① Foreground EXE install path → ② Parent process tree → ③ `GameOverlayUI` / `steam2ea://` command-line args → ④ Loaded Steam overlay DLL (`gameoverlayrenderer*.dll`)** *(Tier 4 can be disabled via `-SkipOverlayDllScan` or `$EnableTier4OverlayScan = $false`)*.
3. **Live Steam registration & folder fallback**:
   - Uses a named mutex to prevent filename collisions during rapid bursts. JPG/JPEG captures are passed without re-encoding; PNG and other formats are converted to JPEG (quality 95). (The original file in ShareX is never modified in place.)
   - **Local Valve DLL discovery**: Instead of bundling `steam_api64.dll`, `SetupTool` (at setup) or `SteamSort` (on first capture) locates a Valve-signed, 64-bit compatible `steam_api64.dll` already installed in your local Steam library and caches a copy under `Scripts\` (or `<ShareX Personal Folder>\SteamSort\steam_api64.dll` when `Scripts\` is read-only).
   - **Primary (Live registration)**: `Scripts\SteamShotWorker.exe` dynamically loads the local `steam_api64.dll` and calls `ISteamScreenshots::AddScreenshotToLibrary` so Steam writes the JPEG and 200px thumbnail into `userdata\<AccountID>\760\remote\<AppID>\screenshots\` and updates `screenshots.vdf` immediately.
   - **Fallback (Folder placement)**: If Steam is closed, the game is a non-Steam shortcut, privilege levels differ, no compatible `steam_api64.dll` exists on the PC, or `-FolderOnly` is enabled, files are written directly using `yyyyMMddHHmmss_1.jpg` (`_2`, `_3`...) and a 200px thumbnail in `thumbnails\`. *(Fallback screenshots appear after restarting Steam.)*
4. **Original cleanup & ShareX preview tracking**:
   - In single-copy mode, the ShareX original is deleted only after confirming both the Steam JPEG and thumbnail exist.
   - In the patched `ShareX-HDR` build, `SHAREX_OUTPUT_PATH=` reports the new path in Steam's screenshot folder, keeping the **ShareX main window preview and file list** intact even in single-copy mode.
   - In unpatched `ShareX-Classic` / `ShareX-HDR`, single-copy mode still saves to Steam properly; only the recent-item preview inside ShareX's main window is not updated with the moved path.

</details>

<details>
<summary><strong>Configuration &amp; Options (Keep Original, Folder-Only, Skip Tier 4 Scan)</strong></summary>

- **Switching between Keep Original / Single Copy (`-KeepOriginal`)**:
  - **How to change (choose one of the two methods below)**
    - **Using the setup tool**: Re-run `Setup-ShareX-SteamSort.exe` in your ShareX folder and choose `[1]` (Keep original) or `[2]` (Single copy).
    - **Directly in ShareX UI**: Go to **`Task settings > Actions > select SteamSort > Edit > Arguments`** and add or remove `-KeepOriginal`.
      - The script path uses `"<ShareX folder>\Scripts\SteamSort.ps1"`, which varies depending on where ShareX is installed (or `"%ShareXAppDir%\Scripts\SteamSort.ps1"` in the integrated build, automatically preserved/detected by `SetupTool`).
      - **Keep the existing script path intact and only add or remove `-KeepOriginal`:**
      - **1. With `-KeepOriginal` → Keep original (both copies)** (placed after the script path, before `"$input"`):
        ```text
        -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<ShareX folder>\Scripts\SteamSort.ps1" -KeepOriginal "$input"
        ```
      - **2. Without `-KeepOriginal` → Single copy (delete ShareX original)**:
        ```text
        -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<ShareX folder>\Scripts\SteamSort.ps1" "$input"
        ```
  - **Where it is stored**: `DefaultTaskSettings > ExternalPrograms > SteamSort > Args` in `ApplicationConfig.json` (Installed: `Documents\ShareX\ApplicationConfig.json`, Portable: `<ShareX folder>\ShareX\ApplicationConfig.json`).
- **Steam format & quality** (configurable at the top of [SteamSort.ps1](SteamSort.ps1)):
  - `yyyyMMddHHmmss_1.jpg` (`_2`, `_3` for same-second bursts), lossless copy for JPG inputs, JPEG quality 95 conversion for PNG/BMP/TIFF, and 200px thumbnails (`thumbnails\`, quality 90).
- **Folder-only mode (`-FolderOnly`)**:
  - Live Steamworks API registration is attempted by default when Steam is running. To force direct folder placement only without calling the API, add `-FolderOnly` to `Arguments` or set `$UseSteamApi = $false` in [SteamSort.ps1](SteamSort.ps1).
- **Disable Tier 4 module scan (`-SkipOverlayDllScan`)**:
  - To strictly avoid `CreateToolhelp32Snapshot` module enumeration on anti-cheat-sensitive games (using Tiers 1–3 only), add `-SkipOverlayDllScan` to `Arguments` or set `$EnableTier4OverlayScan = $false` in [SteamSort.ps1](SteamSort.ps1).
- **Existing settings preserved**:
  - Your image format, filename pattern, and hotkeys are left untouched. (`Setup-ShareX-SteamSort.exe` also leaves `AutoCheckUpdate` unchanged; only the patched integrated build sets `AutoCheckUpdate = false` to avoid overwriting patched binaries.)

</details>

<details>
<summary><strong>Building from Source (Zero External Dependencies)</strong></summary>

Using only the built-in `.NET Framework 4.8` compiler (`csc.exe`) included in Windows 10/11, you can build `SteamShotWorker.exe` and the single-file `Setup-ShareX-SteamSort.exe` with [build.ps1](build.ps1)—no external SDKs or NuGet packages required:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- Output binaries are written to `dist\`.

</details>

---

## Notes & Limitations

- **When screenshots appear in Steam**: For owned Steam games while Steam is running (when a compatible Valve-signed `steam_api64.dll` is present in your Steam library or `Scripts\`), screenshots appear **immediately without restarting Steam** via the Steamworks API. When folder fallback is used (Steam closed, non-Steam shortcut, privilege mismatch, no compatible local `steam_api64.dll`, or `-FolderOnly`), **restart Steam** for them to appear in the screenshot manager.
- **Recommended capture modes (`Capture fullscreen` / `Capture active window`)**: Using `Capture region` or routing screenshots through ShareX's Image Editor before saving can momentarily leave focus on `ShareX.exe` when `SteamSort.ps1` runs, causing the screenshot to stay in your regular ShareX folder. Use fullscreen or active-window captures for reliable game detection.
- **Matching privilege level (for live registration)**: Windows IPC requires `steam.exe` and `ShareX.exe` to run at the same privilege level (both standard user or both elevated); otherwise `SteamSort` automatically falls back to folder mode.
- **ShareX main window preview**: Using `[2] Single copy` on unpatched `ShareX-Classic` / `ShareX-HDR` still saves screenshots to Steam properly, but ShareX's main window cannot preview the moved path. Use `[1] Keep original` or the patched integrated build to keep main window previews.
- **Per-hotkey task overrides**: If a specific hotkey disables `Use default after capture tasks` (`Override task settings`), make sure `Perform actions` is enabled under `After capture tasks` for that hotkey.
- **Error & fallback log**: Errors and API fallback reasons are logged to ShareX's `Logs\steam_sort_error.log`.

---

## Security & Anti-Cheat FAQ

- **Can this trigger VAC or Anti-Cheat bans?**
  - **No game files, memory, or rendering pipelines are modified or hooked.** `ShareX-SteamSort` does not inject any DLLs into games.
  - Tiers 1–3 only read foreground window/process metadata (EXE path, process tree, command line) to identify the running Steam AppID. Only if Tiers 1–3 do not match does Tier 4 attempt a read-only module name check (`gameoverlayrenderer*.dll`), and if a kernel anti-cheat restricts process inspection (`Access Denied`), `SteamSort` safely skips it and returns without interfering with the game.
  - If you prefer not to attempt module enumeration at all, pass `-SkipOverlayDllScan` in ShareX Arguments (or set `$EnableTier4OverlayScan = $false` in [SteamSort.ps1](SteamSort.ps1)).
  - Live registration calls Valve's standard `ISteamScreenshots::AddScreenshotToLibrary` API from a separate helper process (`SteamShotWorker.exe`).
- **Why does Windows SmartScreen or my antivirus show a warning?**
  - Release binaries are **unsigned open-source builds**, and `SetupTool` configures ShareX to invoke PowerShell (`-ExecutionPolicy Bypass -WindowStyle Hidden`). You can verify file integrity using the **SHA-256 checksums** in [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest), inspect all source files in this repository, or compile everything yourself locally with [build.ps1](build.ps1).

---

<p align="right"><strong>Support this project: <a href="https://ko-fi.com/dracodot">Ko-fi</a></strong></p>

---

## License & Credits

- Scripts and setup tool sources in this repository (`SteamSort.ps1`, `SteamShotWorker/`, `SetupTool/`, `build.ps1`) are licensed under the [MIT License](LICENSE).
- **No Valve Corporation binaries (`steam_api64.dll`) are bundled or redistributed** in this repository or its release assets; live registration dynamically loads a local Valve-signed `steam_api64.dll` already installed in your Steam library (and falls back cleanly to folder mode if none is present).
- The patched `ShareX-HDR` application in the integrated builds is licensed under **GPL v3** and runs `ShareX-SteamSort` (MIT) strictly via external process execution (ShareX `External Action`) rather than code linking; the full modified source archive (`ShareX-HDR-<version>-Patched-<rev>-source.zip`) based on [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR) is published alongside the integrated binaries in [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest) (standalone ShareX patches are also submitted upstream via [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR) PRs [#26](https://github.com/GotoFinal/ShareX-HDR/pull/26)–[#34](https://github.com/GotoFinal/ShareX-HDR/pull/34) and [ShareX/ShareX-Classic](https://github.com/ShareX/ShareX-Classic) Issues [#5](https://github.com/ShareX/ShareX-Classic/issues/5)–[#10](https://github.com/ShareX/ShareX-Classic/issues/10)).
- Related projects: [ShareX/ShareX-Classic](https://github.com/ShareX/ShareX-Classic) · [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR)
- Disclosure: AI-assisted implementation; all changes were reviewed, built, and verified locally.

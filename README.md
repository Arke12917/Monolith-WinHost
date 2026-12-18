# Black Beacon PC Host

Native Windows x64 Unity `2021.3.29f1` host, patcher, and launcher for **Black Beacon (Cerulean Eternity)** — runs directly on Windows without any Android emulator.

> **Disclaimer:** This repository and its releases contain **zero** game assets, APK/game DLLs, or proprietary CRIWARE binaries. You must supply your own game files during installation.

---

## Prerequisites

1. **Windows 10 / 11 (x64)**
2. **Cerulean Eternity v1.0.0** — download the patched APK and game data from:
   **https://github.com/Arke12917/Cerulean-Eternity/releases/tag/v1.0.0**
3. **Windows x64 CRIWARE DLLs** *(optional — required for audio and `.usm` video)*:
   - `cri_ware_unity.dll` (`2.43.x`)
   - `cri_mana_vpx.dll`

*(No pre-installed Python, `pip`, `.NET Runtime`, or Unity Editor is required when using `BlackBeacon_PC_Setup.exe` from Releases.)*

---

## How to Install on PC

1. Download **`BlackBeacon_PC_Setup.exe`** from the **Releases** page and run it.
2. Choose an installation folder (defaults to `%LocalAppData%\BlackBeaconPC`), click **Install & Launch** (or **Update & Launch** if updating an existing install — your `Game\` folder and settings are preserved).
3. In **`BlackBeaconLauncher.exe`**, select:
   - **Patched APK:** Your Cerulean Eternity `.apk`
   - **Game Data Folder:** Your Cerulean Eternity game data folder (`.ab` bundles, `.acf`/`.acb`/`.awb`/`.usm`)
   - **CRIWARE Win64 Folder:** Folder containing `cri_ware_unity.dll` and `cri_mana_vpx.dll` *(green indicator confirms both are found)*
   - **Target Install Directory:** Where to build the playable PC client (defaults to `.\Game`)
4. Click **Install / Update** and wait for patching and AssetBundle repacking to complete.
5. Click **Launch Game** (or **Launch Debug (FPS)** to enable the `F3` telemetry overlay).

---

## PC Client Features

- **Native Windows x64 Execution:** Runs directly on Windows `2021.3.29f1` (`OpenGL ES 3`) with native Windows x64 `xlua.dll`, without an Android emulator.
- **3D View (Action Cam) & Controls:**
  - Selectable **3D View** alongside **Free View** and **Top-Down View** in **Settings → Other**.
  - Locked-cursor mouse look (`Alt` temporarily unlocks the cursor for UI interaction).
  - Left-click (`MB1`) basic attack binding with automatic HUD keycap updates and hidden mobile virtual joystick while in 3D View.
  - Independent **3D View Sensitivity X / Y** sliders in **Settings → Other**.
  - Smooth **scroll-wheel camera zoom** (`1.5` – `12.0`).
  - `Esc` key opens/closes the pause menu and stage dialogs.
- **Display Mode & Resolution Settings:**
  - Switch between **Borderless** fullscreen (with software cursor rendering) and **Windowed** mode with resolution presets in **Settings → Graphic**.
- **Native PC Audio & Cutscene Video (`CriWareImpl`):**
  - Full `CriAtom` BGM, SFX, and voice playback via Windows x64 `cri_ware_unity.dll`.
  - `.usm` VP9 video decoding (`cri_mana_vpx.dll`) and `@SFA` ADX/HCA cutscene audio playback.
- **Debug Telemetry Overlay (`-bb-debug`):**
  - Launch with **Launch Debug (FPS)** and press `F3` to toggle an on-screen HUD showing FPS, frame time (`ms`), resolution/display mode, 3D View zoom/sensitivity, and Mono memory usage.
- **Standalone Installer, Updater & Launcher:**
  - Single-file `BlackBeacon_PC_Setup.exe` with bundled Python `3.12.8` and self-contained `.NET 9` tools.
  - `BlackBeaconLauncher.exe` with live log streaming, **Check Deps**, **Export Log**, and structured install error diagnostics.

---

## How the Application Works

1. **Standalone Setup (`src/SetupExtractor/`):**
   `BlackBeacon_PC_Setup.exe` embeds the launcher, embedded Python `3.12.8` (`UnityPy`, `lz4`, `pycryptodome`), self-contained `.NET 9` patchers, and the clean Unity `2021.3.29f1` host (`runtime/`). When updating an existing folder, it preserves `Game\` and `launcher_config.json`.
2. **Patch & Repack Pipeline (`scripts/install.py`):**
   - Stages the clean `BBWinHost.exe` runtime into the target `Game\` folder.
   - Extracts `global-metadata.dat` and `libil2cpp.so` from the APK and runs `Il2CppDumper` to generate managed `DummyDll/` assemblies, plus extracts hot-update DLLs from the game's bundles.
   - Runs **`WinPatcher`** (`src/WinPatcher/`) to rewrite Android-only calls, `DOTween` compatibility overloads, and certificate handling in the managed DLLs.
   - Runs **`CriWarePatcher`** (`src/CriWarePatcher/`) to wire `CriWare.dll` into our **`CriWareImpl.dll`** (`src/CriWareImpl/`) bridge for native Windows `cri_ware_unity.dll` audio and `cri_mana_vpx.dll` `.usm` video.
   - Repacks AssetBundles from Android to `StandaloneWindows64` (`scripts/bulk_repack_win64.py`), stages media files, and migrates `TagManager` and rendering settings into `globalgamemanagers`.
3. **Runtime Host (`src/BBWinHost/Assets/HostBootstrap/BBBootstrap.cs`):**
   At launch, `HostBootstrap.dll` initializes `CriWareImpl`, mounts the staged `update_version_md5` and AssetBundles, boots `GameUpdate` / `Assembly-CSharp` and `xlua.dll`, and injects the PC camera, input, HUD, and settings integrations into the Lua runtime.

---

## Repository Layout

- `src/` — Source code for `BBWinHost` (`BBBootstrap.cs`), `CriWareImpl`, `CriWarePatcher`, `WinPatcher`, `LauncherUI`, `SetupExtractor`, `PathfindingZipShim`, and `xLua` Windows C shims
- `runtime/` — Clean Unity `2021.3.29f1` host player (`BBWinHost.exe`, `xlua.dll`, Unity engine/BCL DLLs, `HostBootstrap.dll`, `CriWareImpl.dll`)
- `scripts/` — `install.py`, `bulk_repack_win64.py`, `inject_managed.py`, `migrate_tagmanager.py`, `sync_rendering_settings.py`, `build_standalone_installer.ps1`, `audit_public.py`

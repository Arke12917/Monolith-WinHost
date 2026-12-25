# Monolith - Black Beacon PC Host
### BETA TEST PHASE - You will experience game bugs. This version is not reccomended for casual players.
Native Windows x64 Unity host, patcher, and auto-updating launcher for **Black Beacon (Cerulean Eternity)** — runs directly on Windows without any Android emulator.

> **Testing Phase:** This project is still in an active testing phase, so expect bugs and rough edges. If you run into any issues, please report them on the [GitHub Issues](https://github.com/KoDPlayz/Monolith-WinHost/issues) page (include a screenshot and your `player.log` if possible).

> **GPU Compatibility Notice:** **NVIDIA** is the reference GPU. **AMD** now works through a bundled OpenGL wrapper (`opengl32.dll` next to `BBWinHost.exe`, source in `src/GlProxy`) that works around the AMD driver's differences (a multisampled render-to-texture extension the game cannot use, missing ETC2/EAC texture reporting and sRGB back-buffer handling). It was verified on one Radeon RX 6950 XT only; AMD iGPUs are untested. The wrapper detects the GPU vendor and does nothing on non-AMD drivers, so NVIDIA behaves as before. **Intel** GPUs are untested. To force the workarounds on or off for testing, set the environment variable `BB_GL_WORKAROUNDS` to `on` or `off` before starting the game.

---

## Prerequisites

1. **Windows 10 / 11 (x64)** with an **NVIDIA** or **AMD** GPU *(AMD verified on one Radeon RX 6950 XT; Intel untested)*
2. **Cerulean Eternity v1.0.0** — download the patched APK and game data from:
   **https://github.com/Arke12917/Cerulean-Eternity/releases/tag/v1.0.0**
3. **Windows x64 CRIWARE DLLs** *(optional — required for audio and `.usm` video)*:
   - `cri_ware_unity.dll` (`2.43.x`)
   - `cri_mana_vpx.dll`

*(No pre-installed Python, `pip`, `.NET Runtime`, or Unity Editor is required when using `BlackBeacon_PC_Setup.exe` from Releases.)*

---

## How to Install on PC

1. Download **`BlackBeacon_PC_Setup.exe`** from the **Releases** page and run it.
2. Choose an installation folder (defaults to `%LocalAppData%\BlackBeaconPC`) and click **Install & Launch**.
3. In **`BlackBeaconLauncher.exe`**, open the **SETUP** tab and select:
   - **Patched APK:** Your Cerulean Eternity `.apk`
   - **Game Data Folder:** Your Cerulean Eternity game data folder (`.ab` bundles, `.acf`/`.acb`/`.awb`/`.usm`)
   - **CRIWARE Win64 Folder:** Folder containing `cri_ware_unity.dll` and `cri_mana_vpx.dll` *(green indicator confirms both are found)*
   - **Target Install Directory:** Where to build the playable PC client (defaults to `.\Game`)
4. Click **Install / Update** and wait for patching and AssetBundle repacking to complete.
5. Switch to the **HOME** tab and click **PLAY** (or enable **Debug Overlay** in **SETTINGS** for the `F3` FPS/telemetry HUD).

### Automatic Updates
After initial setup, **`BlackBeaconLauncher.exe`** automatically checks GitHub Releases on startup:
- **Runtime / Game Host Updates:** Downloads and applies `BlackBeacon_Patch.zip` directly over your `runtime/` and `Game/` folders while preserving your `StreamingAssets/`, saves, logs, and patched Unity metadata (`ScriptingAssemblies.json`, `globalgamemanagers`).
- **Launcher Updates:** Downloads `BlackBeaconLauncher.exe` with SHA-256 verification and swaps itself cleanly on restart.
- **Game File Updates (Cerulean Eternity):** when the kit was installed by the Cerulean Eternity installer, it carries `scripts/ce_update/updrun.py`. The launcher runs it with the kit's own Python at startup (`src/LauncherUI/CeUpdater.cs`): it checks a signed release index, and if any bundle in `StreamingAssets/assetbundles` is behind it shows UPDATE GAME (the game cannot be started until it is applied; an offline check does not block). The files it fetches are the same bundles the install script makes, as `pc_form` in `bulk_repack_win64.py` repacks them. A kit without that folder behaves as before.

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
  - Enable **Debug Overlay** in launcher **SETTINGS** and press `F3` in-game to toggle an on-screen HUD showing FPS, frame time (`ms`), resolution/display mode, 3D View zoom/sensitivity, and Mono memory usage.
- **Auto-Updating Launcher (`BlackBeaconLauncher.exe`):**
  - **HOME** view with Current vs. Latest version status, release notes, and one-click update/play actions.
  - **SETUP** view with live log streaming, **Check Deps**, **Export Log**, and structured install error diagnostics.
  - **SETTINGS** view with Auto-update, Close-on-launch, and Debug toggles plus **Repair** and **Open Folder** actions.

---

## How the Application Works

1. **Standalone Setup (`src/SetupExtractor/`):**
   `BlackBeacon_PC_Setup.exe` embeds the launcher, embedded Python `3.12.8` (`UnityPy`, `lz4`, `pycryptodome`), self-contained `.NET 9` patchers, and the clean Unity `2021.3.29f1` host (`runtime/`). When updating an existing folder, it preserves `Game\` and `launcher_config.json`.
2. **Patch & Repack Pipeline (`scripts/install.py`):**
   - Stages the clean `BBWinHost.exe` runtime into the target `Game\` folder.
   - Extracts `global-metadata.dat` and `libil2cpp.so` from the APK and runs `Il2CppDumper` to generate managed `DummyDll/` assemblies, plus extracts hot-update DLLs from the game's bundles.
   - Runs **`WinPatcher`** (`src/WinPatcher/`) to rewrite Android-only calls, `DOTween` compatibility overloads, and certificate handling in the managed DLLs.
   - Runs **`CriWarePatcher`** (`src/CriWarePatcher/`) to wire `CriWare.dll` into **`CriWareImpl.dll`** (`src/CriWareImpl/`) for native Windows `cri_ware_unity.dll` audio and `cri_mana_vpx.dll` `.usm` video.
   - Repacks AssetBundles from Android to `StandaloneWindows64` (`scripts/bulk_repack_win64.py`), stages media files, registers game assemblies in `ScriptingAssemblies.json` (`scripts/inject_managed.py`), and migrates `TagManager` and Linear rendering settings into `globalgamemanagers`.
3. **Runtime Host (`src/BBWinHost/Assets/HostBootstrap/BBBootstrap.cs`):**
   At launch, `HostBootstrap.dll` initializes `CriWareImpl`, mounts the staged `update_version_md5` and AssetBundles, boots `GameUpdate` / `Assembly-CSharp` and `xlua.dll`, and injects the PC camera, input, HUD, and settings integrations into the Lua runtime.
4. **Release & Auto-Updater (`src/LauncherUI/UpdateService.cs` & `scripts/build_release_patch.ps1`):**
   Fetches `manifest.json` from GitHub Releases (`releases/latest/download/manifest.json`), verifies SHA-256 hashes, applies `BlackBeacon_Patch.zip` runtime updates safely without overwriting `StreamingAssets/` or patched metadata, and self-updates `BlackBeaconLauncher.exe` when a newer launcher version is published.

---

## Repository Layout

- `src/` — Source code for `BBWinHost` (`BBBootstrap.cs`), `CriWareImpl`, `CriWarePatcher`, `WinPatcher`, `LauncherUI`, `SetupExtractor`, `PathfindingZipShim`, `InputShim` + `InputShimPatcher` (gamepad / menu-mouse support, wired into the Unity input stub), `GlProxy` (OpenGL wrapper for AMD drivers), and `xLua` Windows C shims
- `runtime/` — Clean Unity `2021.3.29f1` host player (`BBWinHost.exe`, `xlua.dll`, Unity engine/BCL DLLs, `HostBootstrap.dll`, `CriWareImpl.dll`, `InputShim.dll`, the patched `Unity.InputSystem.dll`, and the `opengl32.dll` GL wrapper). The three input / GL binaries are built from `src/InputShim`, `src/InputShimPatcher` and `src/GlProxy` and committed prebuilt, like `HostBootstrap.dll`; both the full installer and the launcher patch zip copy them from `runtime/`, so no extra build step runs on the player's machine
- `scripts/` — `install.py`, `bulk_repack_win64.py`, `inject_managed.py`, `migrate_tagmanager.py`, `sync_rendering_settings.py`, `build_standalone_installer.ps1`, `build_release_patch.ps1`, `audit_public.py`

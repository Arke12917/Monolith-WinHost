# Black Beacon PC Host (Clean Redistributable Package)

Native Windows x64 Unity `2021.3.29f1` host and patcher toolchain for **Black Beacon (Cerulean Eternity)** — no emulators, no proprietary game files, and no third-party CRIWARE binaries included.

## Prerequisites
1. **Windows 10/11 (x64)**
2. **Python 3.10+** (`UnityPy`, `lz4`, and `pycryptodome` are auto-installed via `pip` if missing)
3. **.NET 9 Desktop Runtime** (for `BlackBeaconLauncher.exe`, `WinPatcher.exe`, and `CriWarePatcher.exe`)
4. **User-supplied game files**:
   - Cerulean Eternity's patched Android `.apk` (`BlackBeacon_Global.apk`)
   - Cerulean Eternity's patched game data / CDN folder (`.ab` bundles, `CriWare.acf`, `.acb`, `.awb`, `.usm`)
   - Windows x64 `cri_ware_unity.dll` and `cri_mana_vpx.dll` (CRIWARE `2.43.x`, optional — skipping disables audio and `.usm` video)

## Quick Start
Run **`BlackBeaconLauncher.exe`**!

1. Select your patched `.apk`, patched game data folder, CRIWARE Win64 folder, and target install directory (defaults to `.\Game`).
2. Click **Install / Update** — the launcher will run `scripts\install.py`, auto-download `Il2CppDumper` if needed, extract & patch the managed DLLs, repack all AssetBundles for Win64, migrate Unity metadata, and stream live progress.
3. Click **Launch Game** or **Launch Debug (FPS)** (`-bb-debug`, press `F3` in-game to toggle the telemetry overlay).

*(A CLI fallback script is also available at `scripts\Install_BlackBeacon.bat` / `scripts\install.py`.)*

## Repository Layout
- `BlackBeaconLauncher.exe` — Native Windows GUI installer & launcher
- `src/` — Original C# shims (`LauncherUI`, `BBWinHost`, `CriWareImpl`, `CriWarePatcher`, `WinPatcher`, `PathfindingZipShim`) and `xLua` Windows C ports
- `runtime/` — Clean Unity `2021.3.29f1` host player (`BBWinHost.exe`, `xlua.dll`, clean engine/BCL DLLs, our shims)
- `tools/` — Pre-built `WinPatcher` and `CriWarePatcher`
- `scripts/` — `install.py`, `Install_BlackBeacon.bat`, `bulk_repack_win64.py`, `inject_managed.py`, `migrate_tagmanager.py`, `sync_rendering_settings.py`, `audit_public.py`

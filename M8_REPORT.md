# Milestone 8 Report — Standalone Installer, GlobalGameManagers Fix, & `.usm` (`@SFA`) Cutscene Audio

**Date:** 2026-12-16  
**Workspace:** `O:\BlackBeaconPublic\`

---

## 1. `.usm` (`@SFA`) Cutscene Audio Playback (`src\CriWareImpl\CriWareImpl.cs`)

### Inspection Findings
- **Cutscene `.usm` structure (`prologue1.usm`, `storyvideo_015.usm`, `10007_guide_1.usm`):**
  - `@SFA` chunks use CRID payload types `1` (header `@UTF`), `2` (`#HEADER END`), and `0` (audio stream data).
  - `chno` (`data[pos + 12]`) identifies the audio track index (`prologue1.usm`: `{0}`; `storyvideo_015.usm`: `{0, 1}`; `10007_guide_1.usm`: `{}`).
  - Stream payloads in `prologue1.usm` and `storyvideo_015.usm` start with standard unencrypted **ADX** headers (`80 00 01 1c 03 12 04 02 00 00 ac 44 ...`, 2 channels, 44100 Hz).
- **`cri_ware_unity.dll` exports:**
  - `criAtomExPlayer_SetFormat`, `criAtomExPlayer_SetNumChannels`, `criAtomExPlayer_SetSamplingRate`, `criAtomExPlayer_SetData`, `criAtomExPlayer_SetVolume`, `criAtomExPlayer_UpdateAll`, `criAtomExPlayer_Start`, `criAtomExPlayer_Pause`, `criAtomExPlayer_Stop`, `criAtomExPlayer_GetStatus`, `criAtomExPlayer_Destroy`.

### Implementation in `CriWareImpl.cs`
- Added `UsmVpxDecoder.ParseUsmMedia(...)` (keeping `ParseUsmFrames(...)` as a wrapper) to extract `@SFV` video frames and `@SFA` audio bytes per `chno` in a single pass.
- Added `CreateRawAudioPlayer`, `StartAudioPlayer`, `PauseAudioPlayer`, `SetAudioPlayerVolume`, `GetAudioPlayerStatus`, and `DestroyAudioPlayer` in `CriWareImpl`, auto-detecting `ADX` (`Format = 1`) and `HCA` (`Format = 3`) headers and pinning the audio byte array with `GCHandleType.Pinned`.
- Updated `CriManaImpl.ManaPlayerState` (`AudioTracks`, `AudioTrack`, `Volume`, `AudioPlayer`, `AudioPin`) and wired:
  - `SetAudioTrack(playerObj, track)` & `SetVolume(playerObj, vol)`
  - `Start` / `Stop` / `Pause` / `ReleaseNative` and loop wrap / playback-end cleanup (`StopAudio`).

### Build & Test Results
- `dotnet build src\CriWareImpl\CriWareImpl.csproj -c Release`: `0 Warning(s), 0 Error(s)`.
- Deployed `CriWareImpl.dll` to `runtime\BBWinHost_Data\Managed\CriWareImpl.dll` and `Game\BBWinHost_Data\Managed\CriWareImpl.dll`.
- **`Game\BBWinHost.exe -force-gles -bb-test-usm -bb-autoquit=10`:**
  ```text
  [CriWareImpl] Loaded cri_ware_unity.dll (alloc=0x7FF997068C84, criAtomEx_IsInitialized=True)
  [CriWareImpl] RegisterAcf(O:/BlackBeaconPublic/Game/BBWinHost_Data/StreamingAssets\assetbundles\CriWare.acf) complete
  [CriManaImpl] SetFile(10007_guide_1.usm) -> 10007_guide_1.usm (1908x1080, 170 frames, audioTracks=0)
  [CriManaImpl] Decoded frame 0: 10007_guide_1.usm (1908x1080, totalFrames=170, fps=30.00)
  [BBHost-CriManaTest] SetFile+Prepare 10007_guide_1.usm ok=True
  ```
- **Direct `prologue1.usm` `@SFA` playback verification via `cri_ware_unity.dll`:**
  - Parsed `2,134,494` `@SFA` bytes (`chno=0`, header `8000011c031204020000ac44`), `criAtomEx_IsInitialized=1`, `criAtomExPlayer_GetStatus` after `Start` = `2` (`Playing`), stopped and destroyed cleanly.

---

## 2. Standalone Installer & Updater (`dist\BlackBeacon_PC_Setup.exe`)

- **Embedded Python (`3.12.8`) & Self-Contained `.NET 9`:**
  - `scripts\build_standalone_installer.ps1` stages `python_embed\` (`UnityPy`, `lz4`, `pycryptodome`), self-contained `BlackBeaconLauncher.exe`, `WinPatcher.exe`, `CriWarePatcher.exe`, `runtime\`, `scripts\`, and `README.md`.
- **`sync_rendering_settings.py` Fix:**
  - Fixed `with open(args.win_ggm, "wb") as f: f.write(env_win.file.save())` which truncated `globalgamemanagers` to `0` bytes before `UnityPy 1.25.2` could lazily read unmodified objects (`BuildSettings`, `TagManager`, etc.) during `save()`. Serializing `out_bytes = env_win.file.save()` before `open(..., "wb")` keeps `globalgamemanagers` intact (`87,600` bytes, `scenes=['Assets/BBBootScene.unity']`, `m_GraphicsAPIs=[11, 2]`).
- **Installer & Updater (`src\SetupExtractor\Program.cs`):**
  - Auto-detects existing installs (`Install & Launch` vs `Update & Launch`), prompts to close running `BlackBeaconLauncher.exe` / `BBWinHost.exe`, cleans stale `python_embed\`, `tools\`, `scripts\`, and `runtime\` folders while preserving `Game\`, `launcher_config.json`, and `_work\`.
- **Audit & Output:**
  - `audit_public.py --root staging\`: `AUDIT PASSED: 0 forbidden assets, 0 APK/game DLLs, 0 CRIWARE DLLs, 0 hardcoded paths.`
  - Built `dist\BlackBeacon_PC_Setup.exe` (`268.72 MB`).

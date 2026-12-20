using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CriWareRuntime
{
    public static class CriWareImpl
    {
        private const string PluginName = "cri_ware_unity";

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criWareUnity_GetAllocateFunc();

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void CRIWAREF751143F(int num_loaders, int num_binders, int num_installers, int max_path, bool minimize_fd, bool enable_crc);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void CRIWARE465A9010();

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void CRIWAREAADCF40E(
            int max_virtual_voices, int max_voice_limit_groups, int max_categories,
            byte max_aisacs, byte max_bus_sends,
            int max_sequence_events_per_frame, int max_beatsync_callbacks_per_frame, int max_cuelink_callbacks_per_frame,
            int num_standard_memory_voices, int num_standard_streaming_voices,
            int num_hca_mx_memory_voices, int num_hca_mx_streaming_voices,
            int output_sampling_rate, int num_asr_output_channels, int speaker_mapping,
            bool uses_in_game_preview, float server_frequency,
            int max_parameter_blocks, int categories_per_playback,
            int max_faders, int num_buses, float max_pitch,
            int sound_renderer_type, bool enable_sonicsync, int reserved);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void CRIWARE38EEE1D5();

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void CRIWAREB59D2482(int graphics_api, bool graphics_multi_threaded, int num_decoders, int num_of_max_entries);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern bool criAtomEx_IsInitialized();

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomEx_RegisterAcfFile(IntPtr binder, string path, IntPtr work, int work_size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void CriErrCallbackDelegate(string errid, uint p1, uint p2, IntPtr parray);

        private static CriErrCallbackDelegate _errCbDelegate;

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criErr_SetCallback(CriErrCallbackDelegate cbfunc);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criErr_ConvertIdToMessage(string errid, uint p1, uint p2);

        private static void OnCriErr(string errid, uint p1, uint p2, IntPtr parray)
        {
            string msg = errid;
            try
            {
                IntPtr p = criErr_ConvertIdToMessage(errid, p1, p2);
                if (p != IntPtr.Zero) msg = Marshal.PtrToStringAnsi(p) ?? errid;
            }
            catch { }
            Debug.LogWarning($"[CriWareErr] {errid}: {msg}");
        }

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criAtomExVoicePool_AllocateStandardVoicePool(IntPtr config, IntPtr work, int work_size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criAtomExVoicePool_AllocateWaveVoicePool(IntPtr config, IntPtr work, int work_size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criAtomEx3dListener_Create(IntPtr config, IntPtr work, int work_size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criAtomEx3dSource_Create(IntPtr config, IntPtr work, int work_size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_Set3dListenerHn(IntPtr player, IntPtr listener);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_Set3dSourceHn(IntPtr player, IntPtr source);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criAtomExAcb_LoadAcbFile(IntPtr acb_binder, string acb_path, IntPtr awb_binder, string awb_path, IntPtr work, int work_size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern bool criAtomExAcb_GetCueInfoByName(IntPtr acb_hn, string name, IntPtr info);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int criAtomExPlayback_GetStatus(uint id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern long criAtomExPlayback_GetTime(uint id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern long criAtomExPlayback_GetTimeSyncedWithAudio(uint id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayback_Stop(uint id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayback_StopWithoutReleaseTime(uint id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayback_Pause(uint id, bool sw);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayback_Resume(uint id, int mode);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern bool criAtomExPlayback_IsPaused(uint id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExAcb_Release(IntPtr acb_hn);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern bool criAtomExAcb_ExistsName(IntPtr acb_hn, string name);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr criAtomExPlayer_Create(IntPtr config, IntPtr work, int work_size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_Destroy(IntPtr player);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetCueName(IntPtr player, IntPtr acb_hn, string cue_name);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetCueId(IntPtr player, IntPtr acb_hn, int cue_id);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetVolume(IntPtr player, float volume);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetPitch(IntPtr player, float pitch);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern uint criAtomExPlayer_Start(IntPtr player);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_Stop(IntPtr player);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_Pause(IntPtr player, bool sw);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int criAtomExPlayer_GetStatus(IntPtr player);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_UpdateAll(IntPtr player);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetAisacControlByName(IntPtr player, string control_name, float control_value);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetAisacControlById(IntPtr player, uint control_id, float control_value);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetBusSendLevelByName(IntPtr player, string bus_name, float level);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetBusSendLevel(IntPtr player, int bus_id, float level);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetBusSendLevelOffsetByName(IntPtr player, string bus_name, float level_offset);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetBusSendLevelOffset(IntPtr player, int bus_id, float level_offset);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayback_SetNextBlockIndex(uint id, uint index);
        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetSelectorLabel(IntPtr player, string selector, string label);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_ClearSelectorLabels(IntPtr player);
        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetData(IntPtr player, IntPtr buffer, int size);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetFormat(IntPtr player, int format);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetSamplingRate(IntPtr player, int sampling_rate);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExPlayer_SetNumChannels(IntPtr player, int num_channels);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExCategory_SetVolumeByName(string name, float volume);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExCategory_PauseByName(string name, bool sw);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExCategory_MuteByName(string name, bool sw);

        [DllImport(PluginName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void criAtomExCategory_StopByName(string name);

        private static bool _probed = false;
        private static bool _pluginLoaded = false;
        private static bool _atomInitialized = false;
        private static bool _acfRegistered = false;
        private static IntPtr _default3dListener = IntPtr.Zero;
        private static IntPtr _default3dSource = IntPtr.Zero;
        private static int _playLogCount = 0;
        private static int _csLogCount = 0;
        private static int _lenLogCount = 0;
        private static readonly Dictionary<string, IntPtr> _acbHandles = new Dictionary<string, IntPtr>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, object> _cueSheets = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, object> _acbObjs = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConditionalWeakTable<object, PlayerState> _sourcePlayers = new ConditionalWeakTable<object, PlayerState>();

        private sealed class PlayerState
        {
            public IntPtr Player;
            public object ManagedPlayer;
            public float Volume = 1.0f;
            public float Pitch = 0.0f;
            public bool Loop = false;
            public string CueSheet = "";
            public string CueName = "";
            // Playback id of the last Play on this source, used by SwitchBlock; 0xFFFFFFFF while nothing has played.
            public uint Playback = 0xFFFFFFFF;
            // Last value set through CustomSetAisacControl per control name, returned by CustomGetAisacValue (the game's recordAisacValue).
            public readonly Dictionary<string, float> RecordedAisac = new Dictionary<string, float>();
        }

        public static void ProbeAndInit()
        {
            if (_probed) return;
            _probed = true;
            try
            {
                IntPtr alloc = criWareUnity_GetAllocateFunc();
                _pluginLoaded = true;
                try { _errCbDelegate = OnCriErr; criErr_SetCallback(_errCbDelegate); } catch { }

                try { CRIWAREF751143F(32, 32, 0, 260, false, false); } catch (Exception ex) { Debug.LogWarning("[CriWareImpl] CriFs config warn: " + ex.Message); }
                try { CRIWARE465A9010(); } catch (Exception ex) { Debug.LogWarning("[CriWareImpl] CriFs init warn: " + ex.Message); }
                try
                {
                    CRIWAREAADCF40E(
                        64, 32, 128,
                        8, 8,
                        0, 0, 0,
                        32, 16,
                        0, 0,
                        96000, 2, 0,
                        false, 60.0f,
                        2048, 16,
                        32, 32, 2400.0f,
                        1, false, 0);
                }
                catch (Exception ex) { Debug.LogWarning("[CriWareImpl] CriAtom config warn: " + ex.Message); }
                try { CRIWARE38EEE1D5(); } catch (Exception ex) { Debug.LogWarning("[CriWareImpl] CriAtom init warn: " + ex.Message); }

                _atomInitialized = criAtomEx_IsInitialized();
                Debug.Log($"[CriWareImpl] Loaded cri_ware_unity.dll (alloc=0x{alloc.ToInt64():X}, criAtomEx_IsInitialized={_atomInitialized})");

                if (_atomInitialized)
                {
                    IntPtr stdVp = IntPtr.Zero;
                    IntPtr streamVp = IntPtr.Zero;
                    IntPtr wavVp = IntPtr.Zero;
                    try
                    {
                        IntPtr cfgStd = Marshal.AllocHGlobal(48);
                        for (int i = 0; i < 12; i++) Marshal.WriteInt32(cfgStd, i * 4, 0);
                        Marshal.WriteInt32(cfgStd, 0x04, 32);     // numVoices
                        Marshal.WriteInt32(cfgStd, 0x08, 2);      // maxChannels
                        Marshal.WriteInt32(cfgStd, 0x0C, 96000);  // maxSamplingRate
                        Marshal.WriteInt32(cfgStd, 0x10, 0);      // streamingFlag = false
                        Marshal.WriteInt32(cfgStd, 0x14, 1);      // soundRendererType = Asr (1)
                        Marshal.WriteInt32(cfgStd, 0x2C, 1);      // minChannels
                        stdVp = criAtomExVoicePool_AllocateStandardVoicePool(cfgStd, IntPtr.Zero, 0);
                        Marshal.FreeHGlobal(cfgStd);
                    }
                    catch { }
                    if (stdVp == IntPtr.Zero)
                    {
                        try { stdVp = criAtomExVoicePool_AllocateStandardVoicePool(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
                    }
                    try
                    {
                        IntPtr cfg = Marshal.AllocHGlobal(48);
                        for (int i = 0; i < 12; i++) Marshal.WriteInt32(cfg, i * 4, 0);
                        Marshal.WriteInt32(cfg, 0x04, 16);     // numVoices
                        Marshal.WriteInt32(cfg, 0x08, 2);      // maxChannels
                        Marshal.WriteInt32(cfg, 0x0C, 96000);  // maxSamplingRate
                        Marshal.WriteInt32(cfg, 0x10, 1);      // streamingFlag = true
                        Marshal.WriteInt32(cfg, 0x14, 1);      // soundRendererType = Asr (1)
                        Marshal.WriteInt32(cfg, 0x28, 1);      // isStreamingOnly = true
                        Marshal.WriteInt32(cfg, 0x2C, 1);      // minChannels
                        streamVp = criAtomExVoicePool_AllocateStandardVoicePool(cfg, IntPtr.Zero, 0);
                        Marshal.FreeHGlobal(cfg);
                    }
                    catch { }
                    try
                    {
                        IntPtr cfgWav = Marshal.AllocHGlobal(48);
                        for (int i = 0; i < 12; i++) Marshal.WriteInt32(cfgWav, i * 4, 0);
                        Marshal.WriteInt32(cfgWav, 0x04, 16);     // numVoices
                        Marshal.WriteInt32(cfgWav, 0x08, 2);      // maxChannels
                        Marshal.WriteInt32(cfgWav, 0x0C, 96000);  // maxSamplingRate
                        Marshal.WriteInt32(cfgWav, 0x10, 1);      // soundRendererType = Asr (1)
                        wavVp = criAtomExVoicePool_AllocateWaveVoicePool(cfgWav, IntPtr.Zero, 0);
                        Marshal.FreeHGlobal(cfgWav);
                    }
                    catch { }
                    if (wavVp == IntPtr.Zero)
                    {
                        try { wavVp = criAtomExVoicePool_AllocateWaveVoicePool(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
                    }
                    try { _default3dListener = criAtomEx3dListener_Create(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
                    try { _default3dSource = criAtomEx3dSource_Create(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
                    Debug.Log($"[CriWareImpl] VoicePools: std=0x{stdVp.ToInt64():X}, stream=0x{streamVp.ToInt64():X}, wave=0x{wavVp.ToInt64():X}, 3dL=0x{_default3dListener.ToInt64():X}, 3dS=0x{_default3dSource.ToInt64():X}");

                    string acf = ResolveMediaPath("CriWare.acf");
                    if (!string.IsNullOrEmpty(acf))
                    {
                        criAtomEx_RegisterAcfFile(IntPtr.Zero, acf, IntPtr.Zero, 0);
                        _acfRegistered = true;
                        Debug.Log($"[CriWareImpl] RegisterAcf({acf}) complete");
                    }
                }

                try { CRIWAREB59D2482((int)SystemInfo.graphicsDeviceType, false, 4, 32); }
                catch (Exception ex) { Debug.LogWarning("[CriWareImpl] CriMana init warn: " + ex.Message); }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CriWareImpl] Probe failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        public static string ResolveMediaPath(string rel)
        {
            if (string.IsNullOrEmpty(rel)) return null;
            string fn = Path.GetFileName(rel);
            string upd = Path.Combine(Application.persistentDataPath, "update", fn);
            if (File.Exists(upd)) return upd;
            string sa = Path.Combine(Application.streamingAssetsPath, "assetbundles", fn);
            if (File.Exists(sa)) return sa;
            string saDirect = Path.Combine(Application.streamingAssetsPath, rel);
            if (File.Exists(saDirect)) return saDirect;
            if (fn.EndsWith(".acb", StringComparison.OrdinalIgnoreCase))
            {
                string stem = fn.Substring(0, fn.Length - 4);
                foreach (var suf in new[] { "_en.acb", "_cn.acb", "_jp.acb" })
                {
                    string cand = Path.Combine(Application.streamingAssetsPath, "assetbundles", stem + suf);
                    if (File.Exists(cand)) return cand;
                }
            }
            return null;
        }

        public static void RegisterAcf(string acfPath)
        {
            ProbeAndInit();
            if (!_pluginLoaded || !_atomInitialized || _acfRegistered) return;
            string p = ResolveMediaPath(string.IsNullOrEmpty(acfPath) ? "CriWare.acf" : acfPath);
            if (!string.IsNullOrEmpty(p))
            {
                criAtomEx_RegisterAcfFile(IntPtr.Zero, p, IntPtr.Zero, 0);
                _acfRegistered = true;
                Debug.Log($"[CriWareImpl] RegisterAcf({p}) complete");
            }
        }

        public static IntPtr LoadAcbHandle(string sheetName, string acbFile, string awbFile)
        {
            ProbeAndInit();
            if (!string.IsNullOrEmpty(sheetName) && _acbHandles.TryGetValue(sheetName, out var existing) && existing != IntPtr.Zero)
                return existing;
            if (!_pluginLoaded || !_atomInitialized) return IntPtr.Zero;
            string acb = ResolveMediaPath(acbFile);
            if (string.IsNullOrEmpty(acb)) return IntPtr.Zero;
            acb = Path.GetFullPath(acb);
            string awb = string.IsNullOrEmpty(awbFile) ? null : ResolveMediaPath(awbFile);
            if (!string.IsNullOrEmpty(awb)) awb = Path.GetFullPath(awb);
            try
            {
                IntPtr h = criAtomExAcb_LoadAcbFile(IntPtr.Zero, acb, IntPtr.Zero, awb, IntPtr.Zero, 0);
                if (!string.IsNullOrEmpty(sheetName) && h != IntPtr.Zero)
                    _acbHandles[sheetName] = h;
                if (_csLogCount < 15)
                {
                    _csLogCount++;
                    Debug.Log($"[CriWareImpl] LoadAcbFile({sheetName}, {Path.GetFileName(acb)}, awb={(awb != null ? Path.GetFileName(awb) : "none")}) -> 0x{h.ToInt64():X}");
                }
                return h;
            }
            catch { return IntPtr.Zero; }
        }

        public static object LoadAcbObject(string acbPath, string awbPath)
        {
            string sheetName = Path.GetFileNameWithoutExtension(acbPath ?? "");
            if (!string.IsNullOrEmpty(sheetName) && _acbObjs.TryGetValue(sheetName, out var cached)) return cached;
            IntPtr h = LoadAcbHandle(sheetName, acbPath, awbPath);
            var cwAsm = typeof(CriWareImpl).Assembly;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "CriWare") { cwAsm = a; break; }
            }
            var acbType = cwAsm.GetType("CriWare.CriAtomExAcb");
            if (acbType == null) return null;
            var acbObj = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(acbType);
            acbType.GetField("handle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(acbObj, h);
            if (!string.IsNullOrEmpty(sheetName)) _acbObjs[sheetName] = acbObj;
            return acbObj;
        }

        public static object AddCueSheet(string name, string acbFile, string awbFile)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_cueSheets.TryGetValue(name, out var cached) && _acbHandles.TryGetValue(name, out var ch) && ch != IntPtr.Zero)
                return cached;
            IntPtr h = LoadAcbHandle(name, string.IsNullOrEmpty(acbFile) ? (name + ".acb") : acbFile, awbFile);

            var cwAsm = typeof(CriWareImpl).Assembly;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "CriWare") { cwAsm = a; break; }
            }
            var csType = cwAsm.GetType("CriWare.CriAtomCueSheet");
            var acbType = cwAsm.GetType("CriWare.CriAtomExAcb");
            if (csType == null) return null;

            object acbObj = null;
            if (acbType != null)
            {
                acbObj = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(acbType);
                var hField = acbType.GetField("handle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                hField?.SetValue(acbObj, h);
                if (h != IntPtr.Zero) _acbObjs[name] = acbObj;
            }
            var cs = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(csType);
            csType.GetField("name")?.SetValue(cs, name);
            csType.GetField("acbFile")?.SetValue(cs, acbFile);
            csType.GetField("awbFile")?.SetValue(cs, awbFile);
            csType.GetField("acb")?.SetValue(cs, acbObj);
            var lf = csType.GetField("loaderStatus");
            if (lf != null) lf.SetValue(cs, Enum.ToObject(lf.FieldType, 2)); // Complete
            if (h != IntPtr.Zero) _cueSheets[name] = cs;
            Debug.Log($"[CriWareImpl] AddCueSheet({name}) done -> h=0x{h.ToInt64():X}");
            return cs;
        }

        public static object GetAcb(string cueSheetName)
        {
            if (string.IsNullOrEmpty(cueSheetName)) return null;
            if (_acbObjs.TryGetValue(cueSheetName, out var acb) && _acbHandles.TryGetValue(cueSheetName, out var h) && h != IntPtr.Zero)
                return acb;
            AddCueSheet(cueSheetName, cueSheetName + ".acb", cueSheetName + ".awb");
            return _acbObjs.TryGetValue(cueSheetName, out acb) ? acb : null;
        }

        public static void RemoveCueSheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            _cueSheets.Remove(name);
            _acbObjs.Remove(name);
            if (_acbHandles.TryGetValue(name, out var h) && h != IntPtr.Zero)
            {
                try { criAtomExAcb_Release(h); } catch { }
                _acbHandles.Remove(name);
            }
        }

        public static bool AcbExists(IntPtr acbHandle, string cueName)
        {
            if (acbHandle == IntPtr.Zero || string.IsNullOrEmpty(cueName)) return false;
            try { return criAtomExAcb_ExistsName(acbHandle, cueName); } catch { return false; }
        }

        private static PlayerState GetOrCreateSourceState(object src)
        {
            if (src == null) return null;
            if (!_sourcePlayers.TryGetValue(src, out var st))
            {
                st = new PlayerState();
                ProbeAndInit();
                if (_pluginLoaded && _atomInitialized)
                {
                    try
                    {
                        st.Player = criAtomExPlayer_Create(IntPtr.Zero, IntPtr.Zero, 0);
                        if (st.Player != IntPtr.Zero)
                        {
                            if (_default3dListener != IntPtr.Zero) criAtomExPlayer_Set3dListenerHn(st.Player, _default3dListener);
                            if (_default3dSource != IntPtr.Zero) criAtomExPlayer_Set3dSourceHn(st.Player, _default3dSource);
                        }
                    }
                    catch { }
                }
                _sourcePlayers.Add(src, st);
            }
            return st;
        }

        public static string SourceGetCueSheet(object src) => GetOrCreateSourceState(src)?.CueSheet ?? "";
        public static object SourceGetPlayer(object src)
        {
            var st = GetOrCreateSourceState(src);
            if (st == null) return null;
            if (st.ManagedPlayer != null) return st.ManagedPlayer;
            var cwAsm = typeof(CriWareImpl).Assembly;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "CriWare") { cwAsm = a; break; }
            }
            var pType = cwAsm.GetType("CriWare.CriAtomExPlayer");
            if (pType == null) return null;
            var pObj = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(pType);
            pType.GetField("handle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(pObj, st.Player);
            st.ManagedPlayer = pObj;
            return pObj;
        }
        public static IntPtr PlayerGetNativeHandle(object pObj)
        {
            if (pObj == null) return IntPtr.Zero;
            var f = pObj.GetType().GetField("handle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return f != null ? (IntPtr)f.GetValue(pObj) : IntPtr.Zero;
        }
        public static void PlayerSetCue(object pObj, object acbObj, string cueName)
        {
            var h = PlayerGetNativeHandle(pObj);
            if (h == IntPtr.Zero || acbObj == null || string.IsNullOrEmpty(cueName)) return;
            var f = acbObj.GetType().GetField("handle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            IntPtr acbH = f != null ? (IntPtr)f.GetValue(acbObj) : IntPtr.Zero;
            if (acbH == IntPtr.Zero) return;
            try { criAtomExPlayer_SetCueName(h, acbH, cueName); } catch { }
        }
        public static void PlayerSetVolume(object pObj, float vol) { var h = PlayerGetNativeHandle(pObj); if (h != IntPtr.Zero) try { criAtomExPlayer_SetVolume(h, vol); criAtomExPlayer_UpdateAll(h); } catch { } }
        public static void PlayerSetPitch(object pObj, float p) { var h = PlayerGetNativeHandle(pObj); if (h != IntPtr.Zero) try { criAtomExPlayer_SetPitch(h, p); criAtomExPlayer_UpdateAll(h); } catch { } }
        public static uint PlayerStart(object pObj) { var h = PlayerGetNativeHandle(pObj); if (h == IntPtr.Zero) return 0xFFFFFFFF; try { uint id = criAtomExPlayer_Start(h); criAtomExPlayer_UpdateAll(h); return id; } catch { return 0xFFFFFFFF; } }
        public static void PlayerStop(object pObj) { var h = PlayerGetNativeHandle(pObj); if (h != IntPtr.Zero) try { criAtomExPlayer_Stop(h); } catch { } }
        public static void PlayerPause(object pObj, bool sw) { var h = PlayerGetNativeHandle(pObj); if (h != IntPtr.Zero) try { criAtomExPlayer_Pause(h, sw); } catch { } }
        public static int PlayerGetStatus(object pObj) { var h = PlayerGetNativeHandle(pObj); if (h == IntPtr.Zero) return 0; try { return criAtomExPlayer_GetStatus(h); } catch { return 0; } }
        public static void PlayerUpdateAll(object pObj) { var h = PlayerGetNativeHandle(pObj); if (h != IntPtr.Zero) try { criAtomExPlayer_UpdateAll(h); } catch { } }
        public static void SourceSetCueSheet(object src, string val) { var st = GetOrCreateSourceState(src); if (st != null) st.CueSheet = val ?? ""; }
        public static string SourceGetCueName(object src) => GetOrCreateSourceState(src)?.CueName ?? "";
        public static void SourceSetCueName(object src, string val) { var st = GetOrCreateSourceState(src); if (st != null) st.CueName = val ?? ""; }
        public static float SourceGetVolume(object src) => GetOrCreateSourceState(src)?.Volume ?? 1.0f;
        public static float SourceGetPitch(object src) => GetOrCreateSourceState(src)?.Pitch ?? 0.0f;
        public static void SourceSetPitch(object src, float p) { var st = GetOrCreateSourceState(src); if (st != null) { st.Pitch = p; if (st.Player != IntPtr.Zero) try { criAtomExPlayer_SetPitch(st.Player, p); } catch { } } }
        public static bool SourceGetLoop(object src) => GetOrCreateSourceState(src)?.Loop ?? false;
        public static void SourceSetLoop(object src, bool l) { var st = GetOrCreateSourceState(src); if (st != null) st.Loop = l; }

        public static int SourceGetStatus(object src)
        {
            var st = GetOrCreateSourceState(src);
            if (st == null || st.Player == IntPtr.Zero) return 0;
            try
            {
                int s = criAtomExPlayer_GetStatus(st.Player);
                return s == 1 ? 2 : s; // treat Prep (1) as Playing (2) so check_source_play_status doesn't abort early
            }
            catch { return 0; }
        }

        public static int PlaybackGetStatus(uint id) { if (id == 0xFFFFFFFF) return 3; try { int s = criAtomExPlayback_GetStatus(id); return s == 1 ? 2 : s; } catch { return 3; } }
        public static long PlaybackGetTime(uint id) { if (id == 0xFFFFFFFF) return 0; try { return criAtomExPlayback_GetTime(id); } catch { return 0; } }
        public static long PlaybackGetTimeSynced(uint id) { if (id == 0xFFFFFFFF) return 0; try { return criAtomExPlayback_GetTimeSyncedWithAudio(id); } catch { return 0; } }
        public static void PlaybackStop(uint id, bool ignoresReleaseTime) { if (id == 0xFFFFFFFF) return; try { if (ignoresReleaseTime) criAtomExPlayback_StopWithoutReleaseTime(id); else criAtomExPlayback_Stop(id); } catch { } }
        public static void PlaybackPause(uint id) { if (id == 0xFFFFFFFF) return; try { criAtomExPlayback_Pause(id, true); } catch { } }
        public static void PlaybackResume(uint id, int mode) { if (id == 0xFFFFFFFF) return; try { criAtomExPlayback_Resume(id, mode); } catch { } }
        public static bool PlaybackIsPaused(uint id) { if (id == 0xFFFFFFFF) return false; try { return criAtomExPlayback_IsPaused(id); } catch { return false; } }

        public static long AcbGetCueLength(IntPtr acbHandle, string cueName)
        {
            if (acbHandle == IntPtr.Zero || string.IsNullOrEmpty(cueName)) return -1;
            IntPtr buf = Marshal.AllocHGlobal(256);
            try
            {
                for (int i = 0; i < 64; i++) Marshal.WriteInt32(buf, i * 4, 0);
                if (!criAtomExAcb_GetCueInfoByName(acbHandle, cueName, buf)) return -1;
                long len = Marshal.ReadInt64(buf, 0x18);
                if (_lenLogCount < 10 || cueName.IndexOf("1-", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _lenLogCount++;
                    Debug.Log($"[CriWareImpl] GetCueLength(0x{acbHandle.ToInt64():X}, {cueName}) -> {len} ms");
                }
                return len;
            }
            catch { return -1; }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public static uint SourcePlay(object src, string cueName)
        {
            var st = GetOrCreateSourceState(src);
            if (st == null) return 0xFFFFFFFF;
            if (!string.IsNullOrEmpty(cueName)) st.CueName = cueName;
            if (st.Player == IntPtr.Zero || string.IsNullOrEmpty(st.CueName)) return 0xFFFFFFFF;
            IntPtr acb = IntPtr.Zero;
            if (!string.IsNullOrEmpty(st.CueSheet))
            {
                acb = LoadAcbHandle(st.CueSheet, st.CueSheet + ".acb", st.CueSheet + ".awb");
            }
            if (acb != IntPtr.Zero)
            {
                try
                {
                    criAtomExPlayer_SetCueName(st.Player, acb, st.CueName);
                    criAtomExPlayer_SetVolume(st.Player, st.Volume);
                    criAtomExPlayer_SetPitch(st.Player, st.Pitch);
                    uint pbId = criAtomExPlayer_Start(st.Player);
                    st.Playback = pbId;
                    criAtomExPlayer_UpdateAll(st.Player);
                    if (_playLogCount < 15 || (st.CueSheet != null && st.CueSheet.IndexOf("StoryCast", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        _playLogCount++;
                        Debug.Log($"[CriWareImpl] Play(sheet={st.CueSheet}, cue={st.CueName}, vol={st.Volume:F2}) -> id={pbId}, status={criAtomExPlayer_GetStatus(st.Player)}");
                    }
                    return pbId;
                }
                catch { }
            }
            return 0xFFFFFFFF;
        }

        public static void SourceStop(object src)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                if (st.CueSheet != null && st.CueSheet.IndexOf("StoryCast", StringComparison.OrdinalIgnoreCase) >= 0)
                    Debug.Log($"[CriWareImpl] SourceStop(sheet={st.CueSheet}, cue={st.CueName})");
                try { criAtomExPlayer_Stop(st.Player); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        public static void SourcePause(object src, bool sw)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_Pause(st.Player, sw); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // Sets a selector label on a source's player so a playing cue switches variant (the game flips its music between idle and battle this way).
        // src is the CriAtomSource, selector the CRI selector name, label the label to select. Without this the stubbed SwitchLabel does nothing and the battle variant never plays.
        public static void SourceSwitchLabel(object src, string selector, string label)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetSelectorLabel(st.Player, selector, label); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // Removes every selector label from a source's player so the cue plays its default variant again.
        // src is the CriAtomSource. Counterpart of SourceSwitchLabel.
        public static void SourceClearLabel(object src)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_ClearSelectorLabels(st.Player); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }
        // Sets an AISAC control (a runtime parameter curve such as a low-pass or ducking) by name on a source's player and applies it to what is playing.
        // src is the CriAtomSource, controlName the AISAC control name, value its 0..1 value. The game uses it to shape music (space-time change) and sound.
        public static void SourceSetAisacControlByName(object src, string controlName, float value)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetAisacControlByName(st.Player, controlName, value); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // Same as SourceSetAisacControlByName but addressed by the numeric control id.
        // src is the CriAtomSource, controlId the AISAC control id, value its 0..1 value.
        public static void SourceSetAisacControlById(object src, uint controlId, float value)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetAisacControlById(st.Player, controlId, value); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // The game's CustomSetAisacControl: sets the AISAC control and remembers the value so CustomGetAisacValue can read it back for fades.
        // src is the CriAtomSource, controlName the AISAC control name, value its 0..1 value.
        public static void SourceCustomSetAisacControl(object src, string controlName, float value)
        {
            var st = GetOrCreateSourceState(src);
            if (st == null) return;
            if (controlName != null) st.RecordedAisac[controlName] = value;
            SourceSetAisacControlByName(src, controlName, value);
        }

        // The game's CustomGetAisacValue: the last value stored by CustomSetAisacControl, or 0 when none was set.
        // src is the CriAtomSource, controlName the AISAC control name.
        public static float SourceCustomGetAisacValue(object src, string controlName)
        {
            var st = GetOrCreateSourceState(src);
            float v;
            if (st != null && controlName != null && st.RecordedAisac.TryGetValue(controlName, out v)) return v;
            return 0f;
        }

        // Sets how much of a source's sound goes to a named effect bus (the game sends sounds to its reverb buses this way) and applies it to what is playing.
        // src is the CriAtomSource, busName the bus name, level the send level 0..1.
        public static void SourceSetBusSendLevelByName(object src, string busName, float level)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetBusSendLevelByName(st.Player, busName, level); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // Same as SourceSetBusSendLevelByName but addressed by bus index.
        // src is the CriAtomSource, busId the bus index, level the send level 0..1.
        public static void SourceSetBusSendLevelById(object src, int busId, float level)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetBusSendLevel(st.Player, busId, level); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // Adds an offset to a source's send level for a named effect bus. The game does not call it today; wired so the whole CriAtomSource API behaves.
        // src is the CriAtomSource, busName the bus name, levelOffset the amount added to the send level.
        public static void SourceSetBusSendLevelOffsetByName(object src, string busName, float levelOffset)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetBusSendLevelOffsetByName(st.Player, busName, levelOffset); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // Same as SourceSetBusSendLevelOffsetByName but addressed by bus index.
        // src is the CriAtomSource, busId the bus index, levelOffset the amount added to the send level.
        public static void SourceSetBusSendLevelOffsetById(object src, int busId, float levelOffset)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetBusSendLevelOffset(st.Player, busId, levelOffset); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        // The game's SwitchBlock: moves a block-sequence cue (story/scene music made of numbered blocks) to the given block.
        // src is the CriAtomSource, cueNameParam the cue the caller already checked is playing (unused here), id the block index.
        // The original body is not available, so this is the standard CRI "next block" call on the source's last playback.
        public static void SourceSwitchBlock(object src, string cueNameParam, int id)
        {
            var st = GetOrCreateSourceState(src);
            if (st != null && st.Playback != 0xFFFFFFFF && id >= 0)
            {
                try { criAtomExPlayback_SetNextBlockIndex(st.Playback, (uint)id); } catch { }
            }
        }
        public static void SourceSetVolume(object src, float volume)
        {
            var st = GetOrCreateSourceState(src);
            if (st == null) return;
            st.Volume = volume;
            if (st.Player != IntPtr.Zero)
            {
                try { criAtomExPlayer_SetVolume(st.Player, volume); criAtomExPlayer_UpdateAll(st.Player); } catch { }
            }
        }

        public static void SetCategoryVolume(string name, float volume)
        {
            ProbeAndInit();
            if (!_pluginLoaded || !_atomInitialized || string.IsNullOrEmpty(name)) return;
            try { criAtomExCategory_SetVolumeByName(name, volume); } catch { }
        }

        public static void PauseCategory(string name, bool sw)
        {
            ProbeAndInit();
            if (!_pluginLoaded || !_atomInitialized || string.IsNullOrEmpty(name)) return;
            try { criAtomExCategory_PauseByName(name, sw); } catch { }
        }

        public static void MuteCategory(string name, bool sw)
        {
            ProbeAndInit();
            if (!_pluginLoaded || !_atomInitialized || string.IsNullOrEmpty(name)) return;
            try { criAtomExCategory_MuteByName(name, sw); } catch { }
        }

        public static void StopCategory(string name)
        {
            ProbeAndInit();
            if (!_pluginLoaded || !_atomInitialized || string.IsNullOrEmpty(name)) return;
            try { criAtomExCategory_StopByName(name); } catch { }
        }

        public static string ResolveMediaPathPublic(string path) => ResolveMediaPath(path);

        internal static IntPtr CreateRawAudioPlayer(byte[] audioData, out GCHandle pinnedHandle, float volume, out int format, out int channels, out int sampleRate)
        {
            pinnedHandle = default(GCHandle);
            format = 1; // ADX
            channels = 2;
            sampleRate = 44100;
            if (audioData == null || audioData.Length < 20) return IntPtr.Zero;

            ProbeAndInit();
            if (!_pluginLoaded || !_atomInitialized) return IntPtr.Zero;

            // Detect ADX (0x80, 0x00) vs HCA
            if (audioData[0] == 0x80 && audioData[1] == 0x00)
            {
                format = 1; // CriAtomEx.Format.ADX
                channels = audioData[7] > 0 ? audioData[7] : 2;
                int sr = (audioData[8] << 24) | (audioData[9] << 16) | (audioData[10] << 8) | audioData[11];
                if (sr > 0) sampleRate = sr;
            }
            else if ((audioData[0] & 0x7F) == 'H' && (audioData[1] & 0x7F) == 'C' && (audioData[2] & 0x7F) == 'A')
            {
                format = 3; // CriAtomEx.Format.HCA
                for (int i = 8; i + 12 < Math.Min(audioData.Length, 128); i++)
                {
                    if ((audioData[i] & 0x7F) == 'f' && (audioData[i + 1] & 0x7F) == 'm' && (audioData[i + 2] & 0x7F) == 't')
                    {
                        channels = audioData[i + 4] > 0 ? audioData[i + 4] : 2;
                        int sr = (audioData[i + 5] << 16) | (audioData[i + 6] << 8) | audioData[i + 7];
                        if (sr > 0) sampleRate = sr;
                        break;
                    }
                }
            }

            try
            {
                IntPtr player = criAtomExPlayer_Create(IntPtr.Zero, IntPtr.Zero, 0);
                if (player == IntPtr.Zero) return IntPtr.Zero;

                pinnedHandle = GCHandle.Alloc(audioData, GCHandleType.Pinned);
                IntPtr ptr = pinnedHandle.AddrOfPinnedObject();
                criAtomExPlayer_SetFormat(player, format);
                criAtomExPlayer_SetNumChannels(player, channels);
                criAtomExPlayer_SetSamplingRate(player, sampleRate);
                criAtomExPlayer_SetData(player, ptr, audioData.Length);
                criAtomExPlayer_SetVolume(player, volume);
                criAtomExPlayer_UpdateAll(player);
                return player;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CriManaImpl] CreateRawAudioPlayer failed: {ex.Message}");
                if (pinnedHandle.IsAllocated) pinnedHandle.Free();
                pinnedHandle = default(GCHandle);
                return IntPtr.Zero;
            }
        }

        internal static void StartAudioPlayer(IntPtr player)
        {
            if (player == IntPtr.Zero) return;
            try { criAtomExPlayer_Start(player); } catch { }
        }

        internal static void PauseAudioPlayer(IntPtr player, bool sw)
        {
            if (player == IntPtr.Zero) return;
            try { criAtomExPlayer_Pause(player, sw); } catch { }
        }

        internal static void SetAudioPlayerVolume(IntPtr player, float vol)
        {
            if (player == IntPtr.Zero) return;
            try
            {
                criAtomExPlayer_SetVolume(player, vol);
                criAtomExPlayer_UpdateAll(player);
            }
            catch { }
        }

        internal static int GetAudioPlayerStatus(IntPtr player)
        {
            if (player == IntPtr.Zero) return 0;
            try { return criAtomExPlayer_GetStatus(player); } catch { return 0; }
        }

        internal static void DestroyAudioPlayer(IntPtr player)
        {
            if (player == IntPtr.Zero) return;
            try { criAtomExPlayer_Stop(player); } catch { }
            try { criAtomExPlayer_Destroy(player); } catch { }
        }
    }

    internal static class UsmVpxDecoder
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryW(string lpLibFileName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr Vp9DxFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DecInitFn(IntPtr ctx, IntPtr iface, IntPtr cfg, ulong flags, int abiVer);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DecodeFn(IntPtr ctx, IntPtr data, uint dataSz, IntPtr userPriv, long deadline);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetFrameFn(IntPtr ctx, ref IntPtr iter);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DestroyFn(IntPtr ctx);

        private static bool _inited;
        private static bool _available;
        private static Vp9DxFn _vp9Dx;
        private static DecInitFn _decInit;
        private static DecodeFn _decode;
        private static GetFrameFn _getFrame;
        private static DestroyFn _destroy;

        public static bool EnsureLoaded()
        {
            if (_inited) return _available;
            _inited = true;
            try
            {
                string dllPath = Path.Combine(Application.dataPath, "Plugins", "x86_64", "cri_mana_vpx.dll");
                IntPtr hMod = LoadLibraryW(dllPath);
                if (hMod == IntPtr.Zero) hMod = LoadLibraryW("cri_mana_vpx.dll");
                if (hMod == IntPtr.Zero)
                {
                    Debug.LogWarning("[CriManaImpl] Failed to load cri_mana_vpx.dll");
                    return false;
                }
                _vp9Dx = Marshal.GetDelegateForFunctionPointer<Vp9DxFn>(IntPtr.Add(hMod, 0x3567));
                _decInit = Marshal.GetDelegateForFunctionPointer<DecInitFn>(IntPtr.Add(hMod, 0x5268));
                _decode = Marshal.GetDelegateForFunctionPointer<DecodeFn>(IntPtr.Add(hMod, 0x2C5C));
                _getFrame = Marshal.GetDelegateForFunctionPointer<GetFrameFn>(IntPtr.Add(hMod, 0x2496));
                _destroy = Marshal.GetDelegateForFunctionPointer<DestroyFn>(IntPtr.Add(hMod, 0x2711));
                _available = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CriManaImpl] UsmVpxDecoder init error: " + ex.Message);
            }
            return _available;
        }

        public static IntPtr CreateContext()
        {
            if (!EnsureLoaded()) return IntPtr.Zero;
            IntPtr ctx = Marshal.AllocHGlobal(256);
            IntPtr cfg = Marshal.AllocHGlobal(12);
            try
            {
                for (int i = 0; i < 256; i++) Marshal.WriteByte(ctx, i, 0);
                Marshal.WriteInt32(cfg, 0, 2); // threads
                Marshal.WriteInt32(cfg, 4, 0);
                Marshal.WriteInt32(cfg, 8, 0);
                int rc = _decInit(ctx, _vp9Dx(), cfg, 0, 12);
                if (rc != 0)
                {
                    Debug.LogWarning("[CriManaImpl] vpx_codec_dec_init_ver failed rc=" + rc);
                    Marshal.FreeHGlobal(ctx);
                    return IntPtr.Zero;
                }
                return ctx;
            }
            finally
            {
                Marshal.FreeHGlobal(cfg);
            }
        }

        public static void DestroyContext(IntPtr ctx)
        {
            if (ctx == IntPtr.Zero) return;
            try { if (_available) _destroy(ctx); } catch { }
            Marshal.FreeHGlobal(ctx);
        }

        public static unsafe bool DecodeFrameToRgba(IntPtr ctx, byte[] frameBytes, ref int outW, ref int outH, ref byte[] rgbaBuf)
        {
            if (!_available || ctx == IntPtr.Zero || frameBytes == null || frameBytes.Length == 0) return false;
            int rc;
            fixed (byte* pData = frameBytes)
            {
                rc = _decode(ctx, (IntPtr)pData, (uint)frameBytes.Length, IntPtr.Zero, 0);
            }
            if (rc != 0) return false;

            IntPtr iter = IntPtr.Zero;
            IntPtr img = _getFrame(ctx, ref iter);
            if (img == IntPtr.Zero) return false;

            int dw = Marshal.ReadInt32(img, 24);
            int dh = Marshal.ReadInt32(img, 28);
            if (dw <= 0 || dh <= 0) return false;

            byte* pY = (byte*)Marshal.ReadIntPtr(img, 48);
            byte* pU = (byte*)Marshal.ReadIntPtr(img, 56);
            byte* pV = (byte*)Marshal.ReadIntPtr(img, 64);
            int sY = Marshal.ReadInt32(img, 80);
            int sU = Marshal.ReadInt32(img, 84);
            int sV = Marshal.ReadInt32(img, 88);
            if (pY == null || pU == null || pV == null) return false;

            outW = dw;
            outH = dh;
            int needBytes = dw * dh * 4;
            if (rgbaBuf == null || rgbaBuf.Length != needBytes) rgbaBuf = new byte[needBytes];

            fixed (byte* pDstBase = rgbaBuf)
            {
                for (int y = 0; y < dh; y++)
                {
                    byte* rowY = pY + y * sY;
                    byte* rowU = pU + (y >> 1) * sU;
                    byte* rowV = pV + (y >> 1) * sV;
                    byte* dst = pDstBase + (dh - 1 - y) * dw * 4;

                    for (int x = 0; x < dw; x++)
                    {
                        int Y = rowY[x] - 16;
                        int U = rowU[x >> 1] - 128;
                        int V = rowV[x >> 1] - 128;
                        if (Y < 0) Y = 0;
                        int C = 298 * Y;
                        int r = (C + 409 * V + 128) >> 8;
                        int g = (C - 100 * U - 208 * V + 128) >> 8;
                        int b = (C + 516 * U + 128) >> 8;
                        if (r < 0) r = 0; else if (r > 255) r = 255;
                        if (g < 0) g = 0; else if (g > 255) g = 255;
                        if (b < 0) b = 0; else if (b > 255) b = 255;
                        dst[0] = (byte)r;
                        dst[1] = (byte)g;
                        dst[2] = (byte)b;
                        dst[3] = 255;
                        dst += 4;
                    }
                }
            }
            return true;
        }

        private static ushort ReadU16BE(byte[] b, int o) => (ushort)((b[o] << 8) | b[o + 1]);
        private static uint ReadU32BE(byte[] b, int o) => ((uint)b[o] << 24) | ((uint)b[o + 1] << 16) | ((uint)b[o + 2] << 8) | b[o + 3];
        private static ushort ReadU16LE(byte[] b, int o) => (ushort)(b[o] | (b[o + 1] << 8));
        private static uint ReadU32LE(byte[] b, int o) => (uint)b[o] | ((uint)b[o + 1] << 8) | ((uint)b[o + 2] << 16) | ((uint)b[o + 3] << 24);

        public static bool ParseUsmFrames(string usmPath, out int width, out int height, out double fps, out List<byte[]> frames)
        {
            return ParseUsmMedia(usmPath, out width, out height, out fps, out frames, out _);
        }

        public static bool ParseUsmMedia(string usmPath, out int width, out int height, out double fps, out List<byte[]> frames, out Dictionary<int, byte[]> audioTracks)
        {
            width = 0; height = 0; fps = 30.0; frames = null; audioTracks = null;
            if (string.IsNullOrEmpty(usmPath) || !File.Exists(usmPath)) return false;

            byte[] data = File.ReadAllBytes(usmPath);
            byte[] ivf;
            var trackStreams = new Dictionary<int, MemoryStream>();
            using (var ivfMs = new MemoryStream())
            {
                int pos = 0;
                while (pos + 32 <= data.Length)
                {
                    uint csz = ReadU32BE(data, pos + 4);
                    ushort doff = ReadU16BE(data, pos + 8);
                    ushort pad = ReadU16BE(data, pos + 10);
                    byte chno = data[pos + 12];
                    byte dtype = (byte)(data[pos + 15] & 0x0F);
                    int nextPos = pos + 8 + (int)csz;
                    if (nextPos > data.Length || csz < 8) break;
                    if (dtype == 0)
                    {
                        int start = pos + 8 + doff;
                        int end = nextPos - pad;
                        if (end > start && start >= pos && end <= data.Length)
                        {
                            if (data[pos] == '@' && data[pos + 1] == 'S' && data[pos + 2] == 'F' && data[pos + 3] == 'V')
                            {
                                ivfMs.Write(data, start, end - start);
                            }
                            else if (data[pos] == '@' && data[pos + 1] == 'S' && data[pos + 2] == 'F' && data[pos + 3] == 'A')
                            {
                                if (!trackStreams.TryGetValue(chno, out var ms))
                                {
                                    ms = new MemoryStream();
                                    trackStreams[chno] = ms;
                                }
                                ms.Write(data, start, end - start);
                            }
                        }
                    }
                    pos = nextPos;
                }
                ivf = ivfMs.ToArray();
            }

            if (trackStreams.Count > 0)
            {
                audioTracks = new Dictionary<int, byte[]>();
                foreach (var kv in trackStreams)
                {
                    if (kv.Value.Length > 0) audioTracks[kv.Key] = kv.Value.ToArray();
                    kv.Value.Dispose();
                }
            }

            if (ivf.Length < 32 || ivf[0] != 'D' || ivf[1] != 'K' || ivf[2] != 'I' || ivf[3] != 'F')
            {
                Debug.LogWarning($"[CriManaImpl] ParseUsmFrames: missing IVF/DKIF header in {usmPath}");
                return false;
            }
            if (ivf[8] != 'V' || ivf[9] != 'P' || ivf[10] != '9' || ivf[11] != '0')
            {
                Debug.LogWarning($"[CriManaImpl] ParseUsmFrames: unsupported codec in {usmPath}");
                return false;
            }

            width = ReadU16LE(ivf, 12);
            height = ReadU16LE(ivf, 14);
            uint rate = ReadU32LE(ivf, 16);
            uint scale = ReadU32LE(ivf, 20);
            fps = (rate > 0 && scale > 0) ? ((double)rate / scale) : 30.0;

            frames = new List<byte[]>();
            int off = 32;
            while (off + 12 <= ivf.Length)
            {
                int fsz = (int)ReadU32LE(ivf, off);
                off += 12;
                if (fsz <= 0 || off + fsz > ivf.Length) break;
                var fr = new byte[fsz];
                Buffer.BlockCopy(ivf, off, fr, 0, fsz);
                frames.Add(fr);
                off += fsz;
            }
            return frames.Count > 0;
        }
    }

    public sealed class CriManaPlayerTicker : MonoBehaviour
    {
        internal CriManaImpl.ManaPlayerState State;

        private void Update()
        {
            if (State != null) CriManaImpl.TickState(State, Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (State != null) CriManaImpl.ReleaseNative(State);
        }
    }

    public static class CriManaImpl
    {
        internal sealed class ManaPlayerState
        {
            public GameObject HostGo;
            public Texture2D Tex;
            public object Controller;
            public string SourcePath;
            public List<byte[]> Frames;
            public int Width;
            public int Height;
            public double Fps = 30.0;
            public IntPtr VpxCtx;
            public byte[] RgbaBuf;
            public int FrameIdx;
            public double AccumTime;
            public bool Loop;
            public bool Playing;
            public bool Paused;
            public bool Prepared;
            public bool PlayEnded;
            public bool Disposed;
            public Dictionary<int, byte[]> AudioTracks;
            public int AudioTrack;
            public float Volume = 1.0f;
            public IntPtr AudioPlayer;
            public GCHandle AudioPin;
            public bool TargetBound;
            public bool MaterialDiagLogged;
            public bool NoTargetDiagLogged;
        }

        private static readonly ConditionalWeakTable<object, ManaPlayerState> _states = new ConditionalWeakTable<object, ManaPlayerState>();
        private static int _nextId = 1;

        private static ManaPlayerState GetOrCreateState(object playerObj)
        {
            if (playerObj == null) return null;
            return _states.GetOrCreateValue(playerObj);
        }

        public static void BindController(object ctrlObj, object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            if (st != null && ctrlObj != null)
            {
                st.Controller = ctrlObj;
                BindTargetTexture(st);
            }
        }

        private static System.Reflection.FieldInfo FindFieldRecursive(Type t, string name)
        {
            while (t != null)
            {
                var f = t.GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);
                if (f != null) return f;
                t = t.BaseType;
            }
            return null;
        }

        private static System.Reflection.PropertyInfo FindPropertyRecursive(Type t, string name)
        {
            while (t != null)
            {
                var p = t.GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);
                if (p != null) return p;
                t = t.BaseType;
            }
            return null;
        }

        private static string GetGoPath(Transform tr)
        {
            if (tr == null) return "null";
            var sb = new System.Text.StringBuilder(tr.name);
            var cur = tr.parent;
            while (cur != null)
            {
                sb.Insert(0, cur.name + "/");
                cur = cur.parent;
            }
            return sb.ToString();
        }

        private static void BindTargetTexture(ManaPlayerState st)
        {
            if (st == null || st.Controller == null || st.Tex == null) return;
            try
            {
                var t = st.Controller.GetType();
                var comp = st.Controller as Component;

                Graphic targetGraphic = null;
                Renderer targetRend = null;
                foreach (var name in new[] { "target", "_target", "Target" })
                {
                    var tf = FindFieldRecursive(t, name);
                    if (tf != null)
                    {
                        object tv = tf.GetValue(st.Controller);
                        if (targetGraphic == null) targetGraphic = tv as Graphic;
                        if (targetRend == null) targetRend = tv as Renderer;
                    }
                    var tp = FindPropertyRecursive(t, name);
                    if (tp != null && tp.GetIndexParameters().Length == 0)
                    {
                        object tv = tp.GetValue(st.Controller, null);
                        if (targetGraphic == null) targetGraphic = tv as Graphic;
                        if (targetRend == null) targetRend = tv as Renderer;
                    }
                }
                if (targetGraphic == null && comp != null)
                    targetGraphic = comp.GetComponent<RawImage>()
                                 ?? comp.GetComponentInChildren<RawImage>(true)
                                 ?? comp.GetComponent<Graphic>()
                                 ?? comp.GetComponentInChildren<Graphic>(true);
                if (targetRend == null && comp != null)
                    targetRend = comp.GetComponent<Renderer>()
                              ?? comp.GetComponentInChildren<Renderer>(true);

                // Bind CriManaMovieMaterial / CriManaMovieMaterialBase material & Renderer
                var matField = FindFieldRecursive(t, "_material");
                var matProp = FindPropertyRecursive(t, "material");
                Material mat = (matField != null ? matField.GetValue(st.Controller) as Material : null)
                            ?? (matProp != null ? matProp.GetValue(st.Controller, null) as Material : null);
                if (mat == null)
                {
                    var origMatField = FindFieldRecursive(t, "originalMaterial");
                    if (origMatField != null) mat = origMatField.GetValue(st.Controller) as Material;
                }
                if (mat == null && targetRend != null)
                    mat = targetRend.material;

                bool uiMode = targetGraphic != null;
                var uiModeField = FindFieldRecursive(t, "_uiRenderMode");
                if (uiModeField != null && uiModeField.GetValue(st.Controller) is bool bUi && bUi) uiMode = true;

                if (mat == null && (matField != null || matProp != null || targetGraphic != null || targetRend != null))
                {
                    Shader sh = (uiMode ? Shader.Find("UI/Default") : Shader.Find("Unlit/Texture"))
                             ?? Shader.Find("UI/Default")
                             ?? Shader.Find("Sprites/Default");
                    if (sh != null)
                    {
                        mat = new Material(sh) { name = "BB_ManaMovieMat" };
                        if (matField != null) matField.SetValue(st.Controller, mat);
                        if (matProp != null && matProp.CanWrite) matProp.SetValue(st.Controller, mat, null);
                    }
                }

                string origShader = "none";
                string finalShader = "none";
                if (mat != null)
                {
                    origShader = mat.shader != null ? mat.shader.name : "null";
                    bool isYuvShader = origShader.IndexOf("CriMana", StringComparison.OrdinalIgnoreCase) >= 0
                                    || origShader.IndexOf("Sofdec", StringComparison.OrdinalIgnoreCase) >= 0
                                    || origShader.IndexOf("Yuv", StringComparison.OrdinalIgnoreCase) >= 0
                                    || (mat.HasProperty("_TextureY") && !mat.HasProperty("_MainTex"));
                    if (isYuvShader || mat.shader == null)
                    {
                        Shader repl = (uiMode ? Shader.Find("UI/Default") : Shader.Find("Unlit/Texture"))
                                   ?? Shader.Find("UI/Default")
                                   ?? Shader.Find("Sprites/Default");
                        if (repl != null) mat.shader = repl;
                    }
                    finalShader = mat.shader != null ? mat.shader.name : "null";
                    mat.mainTexture = st.Tex;
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", st.Tex);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                    mat.mainTextureScale = Vector2.one;
                    mat.mainTextureOffset = Vector2.zero;
                }

                if (targetGraphic is RawImage raw)
                {
                    raw.texture = st.Tex;
                    raw.uvRect = new Rect(0, 0, 1, 1);
                    raw.enabled = true;
                    raw.color = Color.white;
                    if (mat != null) raw.material = mat;
                    if (!raw.gameObject.activeSelf) raw.gameObject.SetActive(true);
                }
                else if (targetGraphic != null)
                {
                    if (mat != null) targetGraphic.material = mat;
                    targetGraphic.color = Color.white;
                    targetGraphic.enabled = true;
                    targetGraphic.SetMaterialDirty();
                    if (!targetGraphic.gameObject.activeSelf) targetGraphic.gameObject.SetActive(true);
                }

                var availField = FindFieldRecursive(t, "<isMaterialAvailable>k__BackingField");
                if (availField != null && mat != null) availField.SetValue(st.Controller, true);

                if (targetRend != null && mat != null)
                {
                    targetRend.material = mat;
                    targetRend.enabled = true;
                    if (!targetRend.gameObject.activeSelf) targetRend.gameObject.SetActive(true);
                }

                st.TargetBound = (targetGraphic != null || targetRend != null);

                if (st.TargetBound && !st.MaterialDiagLogged)
                {
                    st.MaterialDiagLogged = true;
                    Debug.Log($"[CriManaImpl] Bound target ctrl={t.Name} mat={(mat != null ? mat.name : "null")} shader={origShader}->{finalShader} graphic={(targetGraphic != null ? targetGraphic.GetType().Name + ":" + targetGraphic.name : "none")} rend={(targetRend != null ? targetRend.name : "none")} act={(comp != null ? comp.gameObject.activeInHierarchy.ToString() : "n/a")}");
                }
                else if (!st.TargetBound && !st.NoTargetDiagLogged && st.Playing)
                {
                    st.NoTargetDiagLogged = true;
                    string goPath = comp != null ? GetGoPath(comp.transform) : "n/a";
                    string actSelf = comp != null ? comp.gameObject.activeSelf.ToString() : "n/a";
                    var comps = comp != null ? string.Join(",", Array.ConvertAll(comp.GetComponents<Component>(), c => c != null ? c.GetType().Name : "null")) : "none";
                    var childGfx = comp != null ? string.Join(",", Array.ConvertAll(comp.GetComponentsInChildren<Graphic>(true), g => g != null ? g.GetType().Name + ":" + g.name : "null")) : "none";
                    var parentGfx = (comp != null && comp.transform.parent != null) ? string.Join(",", Array.ConvertAll(comp.transform.parent.GetComponentsInChildren<Graphic>(true), g => g != null ? g.GetType().Name + ":" + g.name : "null")) : "none";
                    Debug.Log($"[CriManaImpl] No target yet ctrl={t.Name} go={goPath} act={actSelf} comps=[{comps}] childGfx=[{childGfx}] parentGfx=[{parentGfx}]");
                }
            }
            catch { }
        }

        private static void EnsureTicker(ManaPlayerState st)
        {
            if (st.HostGo != null) return;
            int id = _nextId++;
            st.HostGo = new GameObject("BB_ManaVideoPlayer_" + id);
            UnityEngine.Object.DontDestroyOnLoad(st.HostGo);
            var ticker = st.HostGo.AddComponent<CriManaPlayerTicker>();
            ticker.State = st;
        }

        internal static void ReleaseNative(ManaPlayerState st)
        {
            if (st.VpxCtx != IntPtr.Zero)
            {
                UsmVpxDecoder.DestroyContext(st.VpxCtx);
                st.VpxCtx = IntPtr.Zero;
            }
            StopAudio(st);
        }

        private static void StopAudio(ManaPlayerState st)
        {
            if (st.AudioPlayer != IntPtr.Zero)
            {
                CriWareImpl.DestroyAudioPlayer(st.AudioPlayer);
                st.AudioPlayer = IntPtr.Zero;
            }
            if (st.AudioPin.IsAllocated)
            {
                st.AudioPin.Free();
                st.AudioPin = default(GCHandle);
            }
        }

        private static void StartAudio(ManaPlayerState st)
        {
            StopAudio(st);
            if (st.AudioTracks == null || st.AudioTracks.Count == 0) return;

            int track = st.AudioTrack;
            byte[] audioBytes = null;
            if (!st.AudioTracks.TryGetValue(track, out audioBytes))
            {
                if (!st.AudioTracks.TryGetValue(0, out audioBytes))
                {
                    foreach (var kv in st.AudioTracks) { track = kv.Key; audioBytes = kv.Value; break; }
                }
                else
                {
                    track = 0;
                }
            }
            if (audioBytes == null || audioBytes.Length < 20) return;

            st.AudioPlayer = CriWareImpl.CreateRawAudioPlayer(audioBytes, out st.AudioPin, st.Volume, out int fmt, out int ch, out int sr);
            if (st.AudioPlayer != IntPtr.Zero)
            {
                CriWareImpl.StartAudioPlayer(st.AudioPlayer);
                int status = CriWareImpl.GetAudioPlayerStatus(st.AudioPlayer);
                Debug.Log($"[CriManaImpl] Audio started: {Path.GetFileName(st.SourcePath)} track={track} fmt={fmt} ch={ch} sr={sr} bytes={audioBytes.Length} status={status}");
            }
        }

        private static bool DecodeNextFrame(ManaPlayerState st)
        {
            if (st.Frames == null || st.Frames.Count == 0) return false;
            if (st.VpxCtx == IntPtr.Zero)
            {
                st.VpxCtx = UsmVpxDecoder.CreateContext();
                if (st.VpxCtx == IntPtr.Zero) return false;
            }
            if (st.FrameIdx >= st.Frames.Count)
            {
                if (!st.Loop)
                {
                    st.Playing = false;
                    st.PlayEnded = true;
                    StopAudio(st);
                    return false;
                }
                st.FrameIdx = 0;
                // Re-create context on loop wrap to cleanly reset VP9 reference frames
                UsmVpxDecoder.DestroyContext(st.VpxCtx);
                st.VpxCtx = UsmVpxDecoder.CreateContext();
                if (st.VpxCtx == IntPtr.Zero) return false;
                StartAudio(st);
            }

            int w = st.Width, h = st.Height;
            bool ok = UsmVpxDecoder.DecodeFrameToRgba(st.VpxCtx, st.Frames[st.FrameIdx], ref w, ref h, ref st.RgbaBuf);
            st.FrameIdx++;
            if (ok && w > 0 && h > 0)
            {
                if (st.Tex == null || st.Tex.width != w || st.Tex.height != h)
                {
                    if (st.Tex != null) UnityEngine.Object.Destroy(st.Tex);
                    st.Tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    st.Tex.wrapMode = TextureWrapMode.Clamp;
                }
                st.Tex.LoadRawTextureData(st.RgbaBuf);
                st.Tex.Apply(false, false);
                BindTargetTexture(st);
                if (!st.Prepared)
                {
                    st.Prepared = true;
                    Debug.Log($"[CriManaImpl] Decoded frame 0: {Path.GetFileName(st.SourcePath)} ({w}x{h}, totalFrames={st.Frames.Count}, fps={st.Fps:F2})");
                }
            }
            return ok;
        }

        internal static void TickState(ManaPlayerState st, float dt)
        {
            if (!st.Playing || st.Paused || st.Disposed || st.Frames == null) return;
            if (!st.TargetBound && st.Tex != null && st.Controller != null)
                BindTargetTexture(st);
            double frameDur = 1.0 / (st.Fps > 1.0 ? st.Fps : 30.0);
            st.AccumTime += dt;
            if (st.AccumTime >= frameDur)
            {
                st.AccumTime -= frameDur;
                if (st.AccumTime > frameDur * 2.0) st.AccumTime = 0;
                DecodeNextFrame(st);
            }
        }

        public static bool SetFile(object playerObj, object binder, string moviePath, int setMode)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null || string.IsNullOrEmpty(moviePath)) return false;
            string resolved = CriWareImpl.ResolveMediaPathPublic(moviePath);
            if (string.IsNullOrEmpty(resolved) && !moviePath.EndsWith(".usm", StringComparison.OrdinalIgnoreCase))
                resolved = CriWareImpl.ResolveMediaPathPublic(moviePath + ".usm");
            if (string.IsNullOrEmpty(resolved))
            {
                Debug.LogWarning($"[CriManaImpl] SetFile: could not resolve {moviePath}");
                return false;
            }
            if (!UsmVpxDecoder.ParseUsmMedia(resolved, out int w, out int h, out double fps, out var frames, out var audioTracks))
                return false;

            ReleaseNative(st);
            EnsureTicker(st);
            st.Disposed = false;
            st.Prepared = false;
            st.PlayEnded = false;
            st.FrameIdx = 0;
            st.AccumTime = 0;
            st.SourcePath = resolved;
            st.Width = w;
            st.Height = h;
            st.Fps = fps;
            st.Frames = frames;
            st.AudioTracks = audioTracks;
            int trackCount = audioTracks != null ? audioTracks.Count : 0;
            Debug.Log($"[CriManaImpl] SetFile({moviePath}) -> {Path.GetFileName(resolved)} ({w}x{h}, {frames.Count} frames, audioTracks={trackCount})");
            return true;
        }

        public static void Prepare(object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null || st.Frames == null) return;
            if (!st.Prepared) DecodeNextFrame(st);
        }

        public static void Start(object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null || st.Frames == null) return;
            st.Paused = false;
            st.PlayEnded = false;
            st.Playing = true;
            if (!st.Prepared) DecodeNextFrame(st);
            else BindTargetTexture(st);
            StartAudio(st);
        }

        public static void Stop(object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null) return;
            st.Playing = false;
            st.Paused = false;
            st.FrameIdx = 0;
            st.AccumTime = 0;
            ReleaseNative(st);
        }

        public static void Pause(object playerObj, bool sw)
        {
            var st = GetOrCreateState(playerObj);
            if (st != null)
            {
                st.Paused = sw;
                CriWareImpl.PauseAudioPlayer(st.AudioPlayer, sw);
            }
        }

        public static bool IsPaused(object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            return st != null && st.Paused;
        }

        public static void Loop(object playerObj, bool sw)
        {
            var st = GetOrCreateState(playerObj);
            if (st != null) st.Loop = sw;
        }

        public static int GetStatus(object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null || st.Disposed) return 0; // Stop
            if (st.PlayEnded) return 6; // PlayEnd
            if (st.Playing) return 5; // Playing
            if (st.Prepared) return 4; // Ready
            return 0; // Stop
        }

        public static void SetAudioTrack(object playerObj, int track)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null) return;
            st.AudioTrack = track >= 0 ? track : 0;
        }
        public static void SetSubAudioTrack(object playerObj, int track) { }
        public static void SetVolume(object playerObj, float vol)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null) return;
            st.Volume = vol < 0f ? 0f : vol;
            if (st.AudioPlayer != IntPtr.Zero)
                CriWareImpl.SetAudioPlayerVolume(st.AudioPlayer, st.Volume);
        }

        public static void Dispose(object playerObj)
        {
            var st = GetOrCreateState(playerObj);
            if (st == null) return;
            st.Disposed = true;
            st.Playing = false;
            ReleaseNative(st);
            if (st.HostGo != null) { UnityEngine.Object.Destroy(st.HostGo); st.HostGo = null; }
            if (st.Tex != null) { UnityEngine.Object.Destroy(st.Tex); st.Tex = null; }
        }

        private static object GetPlayerFromController(object ctrlObj)
        {
            if (ctrlObj == null) return null;
            var prop = ctrlObj.GetType().GetProperty("player", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            return prop?.GetValue(ctrlObj);
        }

        public static void UiPlay(object ctrlObj)
        {
            if (ctrlObj == null) return;
            var p = GetPlayerFromController(ctrlObj);
            if (p == null) return;
            var st = GetOrCreateState(p);
            st.Controller = ctrlObj;
            if (st.Frames == null)
            {
                var mpProp = ctrlObj.GetType().GetProperty("moviePath", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                string mp = mpProp?.GetValue(ctrlObj) as string;
                if (!string.IsNullOrEmpty(mp)) SetFile(p, null, mp, 0);
            }
            var lpProp = ctrlObj.GetType().GetProperty("loop", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (lpProp != null && lpProp.GetValue(ctrlObj) is bool lp) Loop(p, lp);
            Start(p);
        }

        public static void UiStop(object ctrlObj)
        {
            var p = GetPlayerFromController(ctrlObj);
            if (p != null) Stop(p);
        }

        public static void UiPause(object ctrlObj, bool sw)
        {
            var p = GetPlayerFromController(ctrlObj);
            if (p != null) Pause(p, sw);
        }

        public static void UiSetLoop(object ctrlObj, bool sw)
        {
            var f = ctrlObj?.GetType().GetField("_loop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f?.SetValue(ctrlObj, sw);
            var p = GetPlayerFromController(ctrlObj);
            if (p != null) Loop(p, sw);
        }

        public static bool UiGetLoop(object ctrlObj)
        {
            var f = ctrlObj?.GetType().GetField("_loop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null && f.GetValue(ctrlObj) is bool b) return b;
            return false;
        }

        public static void UiOnDestroy(object ctrlObj)
        {
            var p = GetPlayerFromController(ctrlObj);
            if (p != null) Dispose(p);
        }
    }
}

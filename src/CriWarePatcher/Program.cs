using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CriWarePatcher
{
    internal static class Program
    {
        private static HashSet<string> GetPeExports(string dllPath)
        {
            byte[] data = File.ReadAllBytes(dllPath);
            int peOff = BitConverter.ToInt32(data, 0x3C);
            ushort numSec = BitConverter.ToUInt16(data, peOff + 6);
            ushort optSz = BitConverter.ToUInt16(data, peOff + 20);
            int optOff = peOff + 24;
            ushort magic = BitConverter.ToUInt16(data, optOff);
            int expRva = BitConverter.ToInt32(data, optOff + (magic == 0x20b ? 112 : 96));
            int secOff = optOff + optSz;
            var secs = new List<(uint va, uint sz, uint ptr)>();
            for (int i = 0; i < numSec; i++)
            {
                uint vsz = BitConverter.ToUInt32(data, secOff + i * 40 + 8);
                uint va = BitConverter.ToUInt32(data, secOff + i * 40 + 12);
                uint rsz = BitConverter.ToUInt32(data, secOff + i * 40 + 16);
                uint ptr = BitConverter.ToUInt32(data, secOff + i * 40 + 20);
                secs.Add((va, Math.Max(vsz, rsz), ptr));
            }
            int RvaToOff(uint rva)
            {
                foreach (var s in secs)
                    if (rva >= s.va && rva < s.va + s.sz)
                        return (int)(s.ptr + (rva - s.va));
                return -1;
            }
            int eo = RvaToOff((uint)expRva);
            int numNames = BitConverter.ToInt32(data, eo + 24);
            uint namesRva = BitConverter.ToUInt32(data, eo + 32);
            int no = RvaToOff(namesRva);
            var exports = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < numNames; i++)
            {
                uint nrva = BitConverter.ToUInt32(data, no + i * 4);
                int noff = RvaToOff(nrva);
                if (noff < 0) continue;
                int end = Array.IndexOf(data, (byte)0, noff);
                if (end > noff)
                    exports.Add(Encoding.ASCII.GetString(data, noff, end - noff));
            }
            return exports;
        }

        private static void EmitDefaultReturn(MethodDefinition m)
        {
            m.IsPInvokeImpl = false;
            m.PInvokeInfo = null;
            m.IsPreserveSig = false;
            m.ImplAttributes &= ~MethodImplAttributes.PreserveSig;
            m.Body = new MethodBody(m);
            var il = m.Body.GetILProcessor();
            var rt = m.ReturnType;
            if (rt.FullName == "System.Void")
            {
                il.Emit(OpCodes.Ret);
            }
            else if (rt.FullName == "System.Boolean" || rt.FullName == "System.Int32" || rt.FullName == "System.UInt32" ||
                     rt.FullName == "System.Int16" || rt.FullName == "System.UInt16" || rt.FullName == "System.Byte" ||
                     rt.FullName == "System.SByte" || rt.Resolve()?.IsEnum == true)
            {
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Ret);
            }
            else if (rt.FullName == "System.Int64" || rt.FullName == "System.UInt64")
            {
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Conv_I8);
                il.Emit(OpCodes.Ret);
            }
            else if (rt.FullName == "System.Single")
            {
                il.Emit(OpCodes.Ldc_R4, 0f);
                il.Emit(OpCodes.Ret);
            }
            else if (rt.FullName == "System.Double")
            {
                il.Emit(OpCodes.Ldc_R8, 0.0);
                il.Emit(OpCodes.Ret);
            }
            else if (rt.FullName == "System.IntPtr")
            {
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Conv_I);
                il.Emit(OpCodes.Ret);
            }
            else if (rt.IsValueType)
            {
                var v = new VariableDefinition(rt);
                m.Body.Variables.Add(v);
                m.Body.InitLocals = true;
                il.Emit(OpCodes.Ldloca_S, v);
                il.Emit(OpCodes.Initobj, rt);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ret);
            }
            else
            {
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Ret);
            }
        }

        public static int Main(string[] args)
        {
            if (args.Length < 4)
            {
                Console.WriteLine("Usage: CriWarePatcher <dummyCriWare.dll> <nativeCriWare.dll> <criWareImpl.dll> <outCriWare.dll>");
                return 1;
            }
            string dummyPath = args[0];
            string nativePath = args[1];
            string implPath = args[2];
            string outPath = args[3];

            var exports = GetPeExports(nativePath);
            Console.WriteLine($"[CriWarePatcher] Native exports: {exports.Count}");

            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(outPath)!);
            resolver.AddSearchDirectory(Path.GetDirectoryName(dummyPath)!);

            var asm = AssemblyDefinition.ReadAssembly(dummyPath, new ReaderParameters { AssemblyResolver = resolver });
            var implAsm = AssemblyDefinition.ReadAssembly(implPath, new ReaderParameters { AssemblyResolver = resolver });
            var implType = implAsm.MainModule.Types.First(t => t.FullName == "CriWareRuntime.CriWareImpl");
            var manaImplType = implAsm.MainModule.Types.First(t => t.FullName == "CriWareRuntime.CriManaImpl");

            int keptPInvokes = 0;
            int stubbedPInvokes = 0;

            foreach (var type in asm.MainModule.GetTypes())
            {
                foreach (var m in type.Methods)
                {
                    if (m.HasPInvokeInfo && m.PInvokeInfo != null)
                    {
                        string ep = m.PInvokeInfo.EntryPoint ?? m.Name;
                        if (exports.Contains(ep))
                        {
                            keptPInvokes++;
                        }
                        else
                        {
                            EmitDefaultReturn(m);
                            stubbedPInvokes++;
                        }
                    }
                }
            }

            // Wire CriAtomPlugin.InitializeLibrary -> CriWareImpl.ProbeAndInit()
            var probeRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "ProbeAndInit"));
            var regAcfRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "RegisterAcf"));
            var addCsRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "AddCueSheet"));
            var loadAcbObjRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "LoadAcbObject"));
            var getAcbRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "GetAcb"));
            var remCsRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "RemoveCueSheet"));
            var acbExistsRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "AcbExists"));
            var srcPlayRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourcePlay"));
            var srcStopRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceStop"));
            var srcPauseRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourcePause"));
            var srcVolRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetVolume"));
            var srcGetVolRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetVolume"));
            var srcGetSheetRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetCueSheet"));
            var srcSetSheetRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetCueSheet"));
            var srcGetCueRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetCueName"));
            var srcSetCueRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetCueName"));
            var srcGetPitchRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetPitch"));
            var srcSetPitchRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetPitch"));
            var srcGetLoopRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetLoop"));
            var srcSetLoopRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetLoop"));
            var srcGetStatusRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetStatus"));
            var srcGetPlayerRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceGetPlayer"));
            var srcSwitchLabelRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSwitchLabel"));
            var srcClearLabelRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceClearLabel"));
            var refSourceSetAisacControlByName = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetAisacControlByName"));
            var refSourceSetAisacControlById = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetAisacControlById"));
            var refSourceCustomSetAisacControl = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceCustomSetAisacControl"));
            var refSourceCustomGetAisacValue = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceCustomGetAisacValue"));
            var refSourceSetBusSendLevelByName = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetBusSendLevelByName"));
            var refSourceSetBusSendLevelById = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetBusSendLevelById"));
            var refSourceSetBusSendLevelOffsetByName = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetBusSendLevelOffsetByName"));
            var refSourceSetBusSendLevelOffsetById = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSetBusSendLevelOffsetById"));
            var refSourceSwitchBlock = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SourceSwitchBlock"));
            var plSetVolRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerSetVolume"));
            var plSetPitchRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerSetPitch"));
            var plStartRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerStart"));
            var plStopRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerStop"));
            var plPauseRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerPause"));
            var plGetStatusRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerGetStatus"));
            var plUpdateAllRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerUpdateAll"));
            var plSetCueRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlayerSetCue"));
            var catVolRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "SetCategoryVolume"));
            var catPauseRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PauseCategory"));
            var catMuteRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "MuteCategory"));
            var catStopRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "StopCategory"));
            var pbGetStatusRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackGetStatus"));
            var pbGetTimeRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackGetTime"));
            var pbGetTimeSyncRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackGetTimeSynced"));
            var pbStopRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackStop"));
            var pbPauseRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackPause"));
            var pbResumeRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackResume"));
            var pbIsPausedRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "PlaybackIsPaused"));
            var acbGetLenRef = asm.MainModule.ImportReference(implType.Methods.First(x => x.Name == "AcbGetCueLength"));

            var atomPlugin = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriAtomPlugin");
            var initLib = atomPlugin?.Methods.FirstOrDefault(m => m.Name == "InitializeLibrary");
            if (initLib != null && initLib.HasBody)
            {
                var il = initLib.Body.GetILProcessor();
                initLib.Body.Instructions.Clear();
                il.Emit(OpCodes.Call, probeRef);
                il.Emit(OpCodes.Ret);
            }

            // Wire CriAtom (AddCueSheet, AddCueSheetAsync, GetAcb, RemoveCueSheet, RegisterAcf)
            var criAtom = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriAtom");
            var csType = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriAtomCueSheet");
            var acbType = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriAtomExAcb");
            if (criAtom != null && csType != null && acbType != null)
            {
                foreach (var m in criAtom.Methods.Where(x => (x.Name == "AddCueSheet" || x.Name == "AddCueSheetAsync") && x.Parameters.Count >= 3 && x.Parameters[0].ParameterType.FullName == "System.String" && x.Parameters[1].ParameterType.FullName == "System.String"))
                {
                    var il = m.Body.GetILProcessor();
                    m.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Call, addCsRef);
                    il.Emit(OpCodes.Castclass, csType);
                    il.Emit(OpCodes.Ret);
                }
                var getAcb = criAtom.Methods.FirstOrDefault(x => x.Name == "GetAcb" && x.Parameters.Count == 1);
                if (getAcb != null)
                {
                    var il = getAcb.Body.GetILProcessor();
                    getAcb.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, getAcbRef);
                    il.Emit(OpCodes.Castclass, acbType);
                    il.Emit(OpCodes.Ret);
                }
                var remCs = criAtom.Methods.FirstOrDefault(x => x.Name == "RemoveCueSheet" && x.Parameters.Count == 1);
                if (remCs != null)
                {
                    var il = remCs.Body.GetILProcessor();
                    remCs.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, remCsRef);
                    il.Emit(OpCodes.Ret);
                }
                foreach (var m in criAtom.Methods.Where(x => x.Name == "RegisterAcf" && x.Parameters.Count >= 1 && x.Parameters[0].ParameterType.FullName == "System.String"))
                {
                    var il = m.Body.GetILProcessor();
                    m.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, regAcfRef);
                    il.Emit(OpCodes.Ret);
                }
            }

            // Wire CriAtomExAcb (nativeHandle, isAvailable, Exists)
            if (acbType != null)
            {
                var hField = acbType.Fields.FirstOrDefault(f => f.Name == "handle");
                var getNat = acbType.Methods.FirstOrDefault(m => m.Name == "get_nativeHandle");
                var getAvail = acbType.Methods.FirstOrDefault(m => m.Name == "get_isAvailable");
                var existsStr = acbType.Methods.FirstOrDefault(m => m.Name == "Exists" && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "System.String");
                var loadFile = acbType.Methods.FirstOrDefault(m => m.Name == "LoadAcbFile" && m.Parameters.Count == 3);
                if (loadFile != null && loadFile.HasBody)
                {
                    var il = loadFile.Body.GetILProcessor();
                    loadFile.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Call, loadAcbObjRef);
                    il.Emit(OpCodes.Castclass, acbType);
                    il.Emit(OpCodes.Ret);
                }
                if (hField != null && getNat != null)
                {
                    var il = getNat.Body.GetILProcessor();
                    getNat.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, hField);
                    il.Emit(OpCodes.Ret);
                }
                if (hField != null && getAvail != null)
                {
                    var il = getAvail.Body.GetILProcessor();
                    getAvail.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, hField);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Conv_I);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.Ret);
                }
                if (hField != null && existsStr != null)
                {
                    var il = existsStr.Body.GetILProcessor();
                    existsStr.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, hField);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Call, acbExistsRef);
                    il.Emit(OpCodes.Ret);
                }
                var getCueInfoStr = acbType.Methods.FirstOrDefault(m => m.Name == "GetCueInfo" && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.FullName == "System.String" && m.HasBody);
                var exType = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriAtomEx");
                var cueInfoType = exType?.NestedTypes.FirstOrDefault(t => t.Name == "CueInfo");
                var cueLenField = cueInfoType?.Fields.FirstOrDefault(f => f.Name == "length");
                if (hField != null && getCueInfoStr != null && cueInfoType != null && cueLenField != null)
                {
                    var body = getCueInfoStr.Body;
                    body.Instructions.Clear();
                    body.Variables.Clear();
                    body.Variables.Add(new VariableDefinition(asm.MainModule.TypeSystem.Int64));
                    body.InitLocals = true;
                    var il = body.GetILProcessor();
                    var okLbl = il.Create(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Initobj, cueInfoType);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, hField);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Call, acbGetLenRef);
                    il.Emit(OpCodes.Stloc_0);
                    il.Emit(OpCodes.Ldloc_0);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Conv_I8);
                    il.Emit(OpCodes.Bge_S, okLbl);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ret);
                    il.Append(okLbl);
                    il.Emit(OpCodes.Ldloc_0);
                    il.Emit(OpCodes.Stfld, cueLenField);
                    il.Emit(OpCodes.Ldc_I4_1);
                    il.Emit(OpCodes.Ret);
                    Console.WriteLine("[CriWarePatcher] Wired CriAtomExAcb.GetCueInfo(string, out CueInfo)");
                }
            }

            // Wire CriAtomSource / CriAtomSourceBase (Play, Stop, Pause, set_volume)
            var pbType = asm.MainModule.Types.FirstOrDefault(t => t.Name == "CriAtomExPlayback");
            var pbIdField = pbType?.Fields.FirstOrDefault(f => f.Name.Contains("id"));
            if (pbIdField != null) { pbIdField.IsPrivate = false; pbIdField.IsPublic = true; }
            foreach (var srcType in asm.MainModule.Types.Where(t => t.Name == "CriAtomSourceBase" || t.Name == "CriAtomSource"))
            {
                var play0 = srcType.Methods.FirstOrDefault(m => m.Name == "Play" && m.Parameters.Count == 0 && m.HasBody);
                var playCommon = srcType.Methods.FirstOrDefault(m => m.Name == "PlayByCommon" && m.Parameters.Count == 0 && m.HasBody);
                var playStr = srcType.Methods.FirstOrDefault(m => m.Name == "Play" && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "System.String" && m.HasBody);
                void WirePlay0(MethodDefinition? pm)
                {
                    if (pm == null || pbType == null || pbIdField == null) return;
                    var il = pm.Body.GetILProcessor();
                    pm.Body.Instructions.Clear();
                    pm.Body.Variables.Clear();
                    var v = new VariableDefinition(pbType);
                    pm.Body.Variables.Add(v);
                    pm.Body.InitLocals = true;
                    il.Emit(OpCodes.Ldloca_S, v);
                    il.Emit(OpCodes.Initobj, pbType);
                    il.Emit(OpCodes.Ldloca_S, v);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldnull);
                    il.Emit(OpCodes.Call, srcPlayRef);
                    il.Emit(OpCodes.Stfld, pbIdField);
                    il.Emit(OpCodes.Ldloc_0);
                    il.Emit(OpCodes.Ret);
                }
                WirePlay0(play0);
                WirePlay0(playCommon);
                if (playStr != null && pbType != null && pbIdField != null)
                {
                    var il = playStr.Body.GetILProcessor();
                    playStr.Body.Instructions.Clear();
                    playStr.Body.Variables.Clear();
                    var v = new VariableDefinition(pbType);
                    playStr.Body.Variables.Add(v);
                    playStr.Body.InitLocals = true;
                    il.Emit(OpCodes.Ldloca_S, v);
                    il.Emit(OpCodes.Initobj, pbType);
                    il.Emit(OpCodes.Ldloca_S, v);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Call, srcPlayRef);
                    il.Emit(OpCodes.Stfld, pbIdField);
                    il.Emit(OpCodes.Ldloc_0);
                    il.Emit(OpCodes.Ret);
                }
                var stopM = srcType.Methods.FirstOrDefault(m => m.Name == "Stop" && m.Parameters.Count == 0 && m.HasBody);
                if (stopM != null)
                {
                    var il = stopM.Body.GetILProcessor();
                    stopM.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, srcStopRef);
                    il.Emit(OpCodes.Ret);
                }
                var pauseM = srcType.Methods.FirstOrDefault(m => m.Name == "Pause" && m.Parameters.Count == 1 && m.HasBody);
                if (pauseM != null)
                {
                    var il = pauseM.Body.GetILProcessor();
                    pauseM.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Call, srcPauseRef);
                    il.Emit(OpCodes.Ret);
                }
                var setVol = srcType.Methods.FirstOrDefault(m => m.Name == "set_volume" && m.Parameters.Count == 1 && m.HasBody);
                if (setVol != null)
                {
                    var il = setVol.Body.GetILProcessor();
                    setVol.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Call, srcVolRef);
                    il.Emit(OpCodes.Ret);
                }
                // SwitchLabel(selector, label) / ClearLabel() are empty stubs in the reconstructed CriWare.dll; route them to the real selector-label calls (idle -> battle music).
                var switchLabelM = srcType.Methods.FirstOrDefault(m => m.Name == "SwitchLabel" && m.Parameters.Count == 2 && m.HasBody);
                if (switchLabelM != null)
                {
                    var il = switchLabelM.Body.GetILProcessor();
                    switchLabelM.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Call, srcSwitchLabelRef);
                    il.Emit(OpCodes.Ret);
                }
                var clearLabelM = srcType.Methods.FirstOrDefault(m => m.Name == "ClearLabel" && m.Parameters.Count == 0 && m.HasBody);
                if (clearLabelM != null)
                {
                    var il = clearLabelM.Body.GetILProcessor();
                    clearLabelM.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, srcClearLabelRef);
                    il.Emit(OpCodes.Ret);
                }
                // The rest of the empty CriAtomSource stubs: AISAC controls, effect-bus send levels and block switching. Each forwards its arguments to the matching CriWareImpl method.
                // ptype selects the overload by its first parameter type (null = any), count is the parameter count.
                void WireStub(string mname, int count, string ptype, MethodReference target)
                {
                    var sm = srcType.Methods.FirstOrDefault(m => m.Name == mname && m.Parameters.Count == count && m.HasBody
                        && (ptype == null || m.Parameters[0].ParameterType.FullName == ptype));
                    if (sm == null) return;
                    var il = sm.Body.GetILProcessor();
                    sm.Body.Instructions.Clear();
                    for (int i = 0; i <= count; i++) il.Emit(OpCodes.Ldarg, i == 0 ? sm.Body.ThisParameter : sm.Parameters[i - 1]);
                    il.Emit(OpCodes.Call, target);
                    il.Emit(OpCodes.Ret);
                }
                WireStub("SetAisacControl", 2, "System.String", refSourceSetAisacControlByName);
                WireStub("SetAisacControl", 2, "System.UInt32", refSourceSetAisacControlById);
                WireStub("CustomSetAisacControl", 2, null, refSourceCustomSetAisacControl);
                WireStub("CustomGetAisacValue", 1, null, refSourceCustomGetAisacValue);
                WireStub("SetBusSendLevel", 2, "System.String", refSourceSetBusSendLevelByName);
                WireStub("SetBusSendLevel", 2, "System.Int32", refSourceSetBusSendLevelById);
                WireStub("SetBusSendLevelOffset", 2, "System.String", refSourceSetBusSendLevelOffsetByName);
                WireStub("SetBusSendLevelOffset", 2, "System.Int32", refSourceSetBusSendLevelOffsetById);
                WireStub("SwitchBlock", 2, null, refSourceSwitchBlock);
                void WireGet(string mname, MethodReference target)
                {
                    var gm = srcType.Methods.FirstOrDefault(m => m.Name == mname && m.Parameters.Count == 0 && m.HasBody);
                    if (gm != null)
                    {
                        var il = gm.Body.GetILProcessor();
                        gm.Body.Instructions.Clear();
                        il.Emit(OpCodes.Ldarg_0);
                        il.Emit(OpCodes.Call, target);
                        il.Emit(OpCodes.Ret);
                    }
                }
                void WireSet(string mname, MethodReference target)
                {
                    var sm = srcType.Methods.FirstOrDefault(m => m.Name == mname && m.Parameters.Count == 1 && m.HasBody);
                    if (sm != null)
                    {
                        var il = sm.Body.GetILProcessor();
                        sm.Body.Instructions.Clear();
                        il.Emit(OpCodes.Ldarg_0);
                        il.Emit(OpCodes.Ldarg_1);
                        il.Emit(OpCodes.Call, target);
                        il.Emit(OpCodes.Ret);
                    }
                }
                WireGet("get_cueSheet", srcGetSheetRef);
                WireSet("set_cueSheet", srcSetSheetRef);
                WireGet("get_cueName", srcGetCueRef);
                WireSet("set_cueName", srcSetCueRef);
                WireGet("get_volume", srcGetVolRef);
                WireGet("get_pitch", srcGetPitchRef);
                WireSet("set_pitch", srcSetPitchRef);
                WireGet("get_loop", srcGetLoopRef);
                WireSet("set_loop", srcSetLoopRef);
                WireGet("get_status", srcGetStatusRef);
                var getPl = srcType.Methods.FirstOrDefault(m => m.Name == "get_player" && m.Parameters.Count == 0 && m.HasBody);
                var exPlayerType = asm.MainModule.Types.FirstOrDefault(t => t.Name == "CriAtomExPlayer");
                if (getPl != null && exPlayerType != null)
                {
                    var il = getPl.Body.GetILProcessor();
                    getPl.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, srcGetPlayerRef);
                    il.Emit(OpCodes.Castclass, exPlayerType);
                    il.Emit(OpCodes.Ret);
                }
            }

            // Wire CriAtomExPlayer instance methods
            var atomExPlayer = asm.MainModule.Types.FirstOrDefault(t => t.Name == "CriAtomExPlayer");
            if (atomExPlayer != null)
            {
                void WirePl(string mname, int pcount, MethodReference target)
                {
                    var m = atomExPlayer.Methods.FirstOrDefault(x => x.Name == mname && x.Parameters.Count == pcount && x.HasBody);
                    if (m != null)
                    {
                        var il = m.Body.GetILProcessor();
                        m.Body.Instructions.Clear();
                        for (int i = 0; i <= pcount; i++) il.Emit(OpCodes.Ldarg, i);
                        il.Emit(OpCodes.Call, target);
                        il.Emit(OpCodes.Ret);
                    }
                }
                WirePl("SetVolume", 1, plSetVolRef);
                WirePl("SetPitch", 1, plSetPitchRef);
                WirePl("Stop", 0, plStopRef);
                WirePl("Pause", 1, plPauseRef);
                WirePl("GetStatus", 0, plGetStatusRef);
                WirePl("UpdateAll", 0, plUpdateAllRef);
                var setCueStr = atomExPlayer.Methods.FirstOrDefault(x => x.Name == "SetCue" && x.Parameters.Count == 2 && x.Parameters[1].ParameterType.FullName == "System.String" && x.HasBody);
                if (setCueStr != null)
                {
                    var il = setCueStr.Body.GetILProcessor();
                    setCueStr.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Call, plSetCueRef);
                    il.Emit(OpCodes.Ret);
                }
                var startM = atomExPlayer.Methods.FirstOrDefault(x => x.Name == "Start" && x.Parameters.Count == 0 && x.HasBody);
                if (startM != null && pbType != null && pbIdField != null)
                {
                    var il = startM.Body.GetILProcessor();
                    startM.Body.Instructions.Clear();
                    startM.Body.Variables.Clear();
                    var v = new VariableDefinition(pbType);
                    startM.Body.Variables.Add(v);
                    startM.Body.InitLocals = true;
                    il.Emit(OpCodes.Ldloca_S, v);
                    il.Emit(OpCodes.Initobj, pbType);
                    il.Emit(OpCodes.Ldloca_S, v);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, plStartRef);
                    il.Emit(OpCodes.Stfld, pbIdField);
                    il.Emit(OpCodes.Ldloc_0);
                    il.Emit(OpCodes.Ret);
                }
            }

            // Wire CriAtomExPlayback methods (id, status, time, Stop, Pause, Resume, IsPaused)
            if (pbType != null && pbIdField != null)
            {
                void WirePb0(string mname, MethodReference target)
                {
                    var m = pbType.Methods.FirstOrDefault(x => x.Name == mname && x.Parameters.Count == 0 && x.HasBody);
                    if (m != null)
                    {
                        var il = m.Body.GetILProcessor();
                        m.Body.Instructions.Clear();
                        il.Emit(OpCodes.Ldarg_0);
                        il.Emit(OpCodes.Ldfld, pbIdField);
                        il.Emit(OpCodes.Call, target);
                        il.Emit(OpCodes.Ret);
                    }
                }
                void WirePb1(string mname, MethodReference target)
                {
                    var m = pbType.Methods.FirstOrDefault(x => x.Name == mname && x.Parameters.Count == 1 && x.HasBody);
                    if (m != null)
                    {
                        var il = m.Body.GetILProcessor();
                        m.Body.Instructions.Clear();
                        il.Emit(OpCodes.Ldarg_0);
                        il.Emit(OpCodes.Ldfld, pbIdField);
                        il.Emit(OpCodes.Ldarg_1);
                        il.Emit(OpCodes.Call, target);
                        il.Emit(OpCodes.Ret);
                    }
                }
                var pbCtor = pbType.Methods.FirstOrDefault(x => x.Name == ".ctor" && x.Parameters.Count == 1 && x.HasBody);
                if (pbCtor != null)
                {
                    var il = pbCtor.Body.GetILProcessor();
                    pbCtor.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Stfld, pbIdField);
                    il.Emit(OpCodes.Ret);
                }
                var getId = pbType.Methods.FirstOrDefault(x => x.Name == "get_id" && x.Parameters.Count == 0 && x.HasBody);
                if (getId != null)
                {
                    var il = getId.Body.GetILProcessor();
                    getId.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, pbIdField);
                    il.Emit(OpCodes.Ret);
                }
                WirePb0("get_status", pbGetStatusRef);
                WirePb0("GetStatus", pbGetStatusRef);
                WirePb0("get_time", pbGetTimeRef);
                WirePb0("GetTime", pbGetTimeRef);
                WirePb0("get_timeSyncedWithAudio", pbGetTimeSyncRef);
                WirePb1("Stop", pbStopRef);
                WirePb0("Pause", pbPauseRef);
                WirePb1("Resume", pbResumeRef);
                WirePb0("IsPaused", pbIsPausedRef);
            }

            // Wire CriAtomExCategory name-based methods
            var catType = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriAtomExCategory");
            if (catType != null)
            {
                void HookCat(string name, int paramCount, MethodReference target)
                {
                    var m = catType.Methods.FirstOrDefault(x => x.Name == name && x.Parameters.Count == paramCount && x.Parameters[0].ParameterType.FullName == "System.String");
                    if (m != null && m.HasBody)
                    {
                        var il = m.Body.GetILProcessor();
                        m.Body.Instructions.Clear();
                        for (int i = 0; i < paramCount; i++) il.Emit(OpCodes.Ldarg, i);
                        il.Emit(OpCodes.Call, target);
                        il.Emit(OpCodes.Ret);
                    }
                }
                HookCat("SetVolume", 2, catVolRef);
                HookCat("Pause", 2, catPauseRef);
                HookCat("Mute", 2, catMuteRef);
                HookCat("Stop", 1, catStopRef);
            }

            // Wire CriManaMovieMaterialBase, CriManaMovieMaterial, and CriMana.Player -> CriManaImpl
            var manaUi = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriManaMovieControllerForUI");
            var manaMat = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriManaMovieMaterial");
            var manaBase = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriManaMovieMaterialBase");
            var playerType = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "CriWare.CriMana.Player");

            var manaBindCtrlRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "BindController"));
            var manaSetFileRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "SetFile"));
            var manaPrepareRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "Prepare"));
            var manaStartRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "Start"));
            var manaStopRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "Stop"));
            var manaPauseRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "Pause"));
            var manaIsPausedRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "IsPaused"));
            var manaLoopRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "Loop"));
            var manaGetStatusRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "GetStatus"));
            var manaSetAudioTrackRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "SetAudioTrack"));
            var manaSetSubAudioTrackRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "SetSubAudioTrack"));
            var manaSetVolumeRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "SetVolume"));
            var manaDisposeRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "Dispose"));
            var manaUiPlayRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "UiPlay"));
            var manaUiStopRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "UiStop"));
            var manaUiPauseRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "UiPause"));
            var manaUiSetLoopRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "UiSetLoop"));
            var manaUiGetLoopRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "UiGetLoop"));
            var manaUiOnDestroyRef = asm.MainModule.ImportReference(manaImplType.Methods.First(x => x.Name == "UiOnDestroy"));

            void HookManaInstance(TypeDefinition td, string name, int paramCount, MethodReference target)
            {
                if (td == null) return;
                foreach (var m in td.Methods.Where(x => x.Name == name && x.Parameters.Count == paramCount && x.HasBody))
                {
                    var il = m.Body.GetILProcessor();
                    m.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    for (int i = 1; i <= paramCount; i++) il.Emit(OpCodes.Ldarg, i);
                    il.Emit(OpCodes.Call, target);
                    il.Emit(OpCodes.Ret);
                }
            }

            if (manaBase != null && playerType != null)
            {
                var getPlayer = manaBase.Methods.FirstOrDefault(m => m.Name == "get_player");
                var playerCtor = playerType.Methods.FirstOrDefault(m => m.IsConstructor && m.Parameters.Count == 0);
                var playerField = manaBase.Fields.FirstOrDefault(f => f.FieldType.FullName == "CriWare.CriMana.Player");
                if (getPlayer != null && getPlayer.HasBody && playerCtor != null && playerField != null)
                {
                    var il = getPlayer.Body.GetILProcessor();
                    getPlayer.Body.Instructions.Clear();
                    var lblRet = il.Create(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, playerField);
                    il.Emit(OpCodes.Brtrue_S, lblRet);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Newobj, playerCtor);
                    il.Emit(OpCodes.Stfld, playerField);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, playerField);
                    il.Emit(OpCodes.Call, manaBindCtrlRef);
                    il.Append(lblRet);
                    il.Emit(OpCodes.Ldfld, playerField);
                    il.Emit(OpCodes.Ret);
                    Console.WriteLine("[CriWarePatcher] Wired CriManaMovieMaterialBase.get_player() lazy init + BindController");
                }
                HookManaInstance(manaBase, "Play", 0, manaUiPlayRef);
                HookManaInstance(manaBase, "Stop", 0, manaUiStopRef);
                HookManaInstance(manaBase, "Pause", 1, manaUiPauseRef);
                HookManaInstance(manaBase, "OnDestroy", 0, manaUiOnDestroyRef);
            }
            if (manaMat != null)
            {
                HookManaInstance(manaMat, "set_loop", 1, manaUiSetLoopRef);
                HookManaInstance(manaMat, "get_loop", 0, manaUiGetLoopRef);
            }
            if (playerType != null)
            {
                HookManaInstance(playerType, "SetFile", 3, manaSetFileRef);
                HookManaInstance(playerType, "Prepare", 0, manaPrepareRef);
                HookManaInstance(playerType, "Start", 0, manaStartRef);
                HookManaInstance(playerType, "Stop", 0, manaStopRef);
                HookManaInstance(playerType, "Pause", 1, manaPauseRef);
                HookManaInstance(playerType, "IsPaused", 0, manaIsPausedRef);
                HookManaInstance(playerType, "Loop", 1, manaLoopRef);
                HookManaInstance(playerType, "get_status", 0, manaGetStatusRef);
                HookManaInstance(playerType, "get_nativeStatus", 0, manaGetStatusRef);
                HookManaInstance(playerType, "SetAudioTrack", 1, manaSetAudioTrackRef);
                HookManaInstance(playerType, "SetSubAudioTrack", 1, manaSetSubAudioTrackRef);
                HookManaInstance(playerType, "SetVolume", 1, manaSetVolumeRef);
                HookManaInstance(playerType, "Dispose", 0, manaDisposeRef);
                var dispBool = playerType.Methods.FirstOrDefault(x => x.Name == "Dispose" && x.Parameters.Count == 1 && x.HasBody);
                if (dispBool != null)
                {
                    var il = dispBool.Body.GetILProcessor();
                    dispBool.Body.Instructions.Clear();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Call, manaDisposeRef);
                    il.Emit(OpCodes.Ret);
                }
                Console.WriteLine("[CriWarePatcher] Wired CriMana.Player -> CriManaImpl");
            }

            string tmp = outPath + ".tmp";
            asm.Write(tmp);
            asm.Dispose();
            implAsm.Dispose();
            File.Copy(tmp, outPath, true);
            File.Delete(tmp);

            Console.WriteLine($"[CriWarePatcher] Kept P/Invokes: {keptPInvokes}, Stubbed missing P/Invokes: {stubbedPInvokes}");
            Console.WriteLine($"[CriWarePatcher] Wrote {outPath}");
            return 0;
        }
    }
}

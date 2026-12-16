using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Program
{
    static readonly HashSet<string> TargetTypeNames = new(StringComparer.Ordinal)
    {
        "Game.HiveSDKManager",
        "EmulatorUtils",
        "Game.EmulatorUtils",
        "MouseLockUtils",
        "Game.MouseLockUtils",
        "PowerStats",
        "Game.PowerStats",
        "SDKInterfaceAndroid",
        "Game.SDKInterfaceAndroid",
        "TSISDKAndroid",
        "Game.TSISDKAndroid"
    };

    static bool UsesAndroidJni(MethodDefinition m)
    {
        if (!m.HasBody) return false;
        foreach (var instr in m.Body.Instructions)
        {
            if (instr.Operand is MemberReference mr)
            {
                var dt = mr.DeclaringType?.FullName ?? "";
                if (dt.Contains("AndroidJavaObject") || dt.Contains("AndroidJavaClass"))
                    return true;
            }
            else if (instr.Operand is TypeReference tr)
            {
                if (tr.FullName.Contains("AndroidJavaObject") || tr.FullName.Contains("AndroidJavaClass"))
                    return true;
            }
        }
        return false;
    }

    static void StubMethod(MethodDefinition m)
    {
        var body = m.Body;
        body.Instructions.Clear();
        body.ExceptionHandlers.Clear();
        body.Variables.Clear();
        body.InitLocals = false;

        var il = body.GetILProcessor();
        string ret = m.ReturnType.FullName;
        if (ret == "System.Void")
        {
            il.Emit(OpCodes.Ret);
        }
        else if (ret == "System.Boolean" || ret == "System.Int32" || ret == "System.UInt32" ||
                 ret == "System.Int16" || ret == "System.Byte" || ret == "System.SByte")
        {
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ret);
        }
        else if (ret == "System.Int64" || ret == "System.UInt64")
        {
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Conv_I8);
            il.Emit(OpCodes.Ret);
        }
        else if (ret == "System.Single")
        {
            il.Emit(OpCodes.Ldc_R4, 0f);
            il.Emit(OpCodes.Ret);
        }
        else if (ret == "System.Double")
        {
            il.Emit(OpCodes.Ldc_R8, 0.0);
            il.Emit(OpCodes.Ret);
        }
        else if (ret == "System.String")
        {
            il.Emit(OpCodes.Ldstr, "");
            il.Emit(OpCodes.Ret);
        }
        else if (!m.ReturnType.IsValueType)
        {
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
        }
        else
        {
            // Fallback for structs: initobj
            var v = new VariableDefinition(m.ReturnType);
            body.Variables.Add(v);
            body.InitLocals = true;
            il.Emit(OpCodes.Ldloca_S, v);
            il.Emit(OpCodes.Initobj, m.ReturnType);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ret);
        }
    }

    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: WinPatcher <path-to-Assembly-CSharp.dll>");
            return 1;
        }
        string dllPath = Path.GetFullPath(args[0]);
        string managedDir = Path.GetDirectoryName(dllPath)!;

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(managedDir);

        var readerParams = new ReaderParameters { AssemblyResolver = resolver, ReadWrite = false };
        var asm = AssemblyDefinition.ReadAssembly(dllPath, readerParams);

        string fn = Path.GetFileName(dllPath);
        if (fn.Equals("DOTween.dll", StringComparison.OrdinalIgnoreCase) ||
            fn.Equals("DOTween.Modules.dll", StringComparison.OrdinalIgnoreCase))
        {
            int dtPatched = PatchDOTween(asm);
            string dtTmp = dllPath + ".tmp";
            asm.Write(dtTmp);
            asm.Dispose();
            File.Copy(dtTmp, dllPath, overwrite: true);
            File.Delete(dtTmp);
            Console.WriteLine($"[WinPatcher] Total patched methods: {dtPatched} in {dllPath}");
            return 0;
        }

        if (Path.GetFileName(dllPath).Equals("UnityEngine.UnityWebRequestModule.dll", StringComparison.OrdinalIgnoreCase))
        {
            int uwrPatched = PatchUnityWebRequest(asm);
            string uwrTmp = dllPath + ".tmp";
            asm.Write(uwrTmp);
            asm.Dispose();
            File.Copy(uwrTmp, dllPath, overwrite: true);
            File.Delete(uwrTmp);
            Console.WriteLine($"[WinPatcher] Total patched methods: {uwrPatched} in {dllPath}");
            return 0;
        }

        if (Path.GetFileName(dllPath).Equals("GameUpdate.dll", StringComparison.OrdinalIgnoreCase))
        {
            int guPatched = PatchGameUpdate(asm);
            string guTmp = dllPath + ".tmp";
            asm.Write(guTmp);
            asm.Dispose();
            File.Copy(guTmp, dllPath, overwrite: true);
            File.Delete(guTmp);
            Console.WriteLine($"[WinPatcher] Total patched methods: {guPatched} in {dllPath}");
            return 0;
        }

        int patched = 0;
        foreach (var t in asm.MainModule.Types)
        {
            bool isTargetType = TargetTypeNames.Contains(t.FullName) || TargetTypeNames.Contains(t.Name);
            foreach (var m in t.Methods)
            {
                if (!m.HasBody) continue;
                if (t.FullName.Contains("CSHelper")) continue;

                if ((isTargetType && UsesAndroidJni(m)) || UsesAndroidJni(m))
                {
                    StubMethod(m);
                    patched++;
                    Console.WriteLine($"  [WinPatcher] Patched {t.FullName}::{m.Name}() -> {m.ReturnType.Name}");
                }
            }
        }

        // Patch hiveAuthV4ProfileInfoWrap::_g_get_playerId to push playerId.ToString() as Lua string
        var profWrap = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "XLua.CSObjectWrap.hiveAuthV4ProfileInfoWrap");
        var getPid = profWrap?.Methods.FirstOrDefault(m => m.Name == "_g_get_playerId");
        var luaType = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "XLua.LuaDLL.Lua");
        var pushStr = luaType?.Methods.FirstOrDefault(m => m.Name == "lua_pushstring" && m.Parameters.Count == 2 && m.Parameters[1].ParameterType.FullName == "System.String");
        if (getPid != null && getPid.HasBody && pushStr != null)
        {
            var pushInt64Instr = getPid.Body.Instructions.FirstOrDefault(i =>
                i.OpCode == OpCodes.Call && i.Operand is MethodReference mr && mr.Name == "lua_pushint64");
            if (pushInt64Instr != null)
            {
                var int64Var = new VariableDefinition(asm.MainModule.TypeSystem.Int64);
                getPid.Body.Variables.Add(int64Var);
                getPid.Body.InitLocals = true;
                var mscPath2 = Path.Combine(Path.GetDirectoryName(asm.MainModule.FileName)!, "mscorlib.dll");
                var mscAsm = AssemblyDefinition.ReadAssembly(mscPath2);
                var mscInt64 = mscAsm.MainModule.Types.First(t => t.FullName == "System.Int64");
                var toStrDef = mscInt64.Methods.First(m => m.Name == "ToString" && m.Parameters.Count == 0);
                var toStrRef = asm.MainModule.ImportReference(toStrDef);
                var il = getPid.Body.GetILProcessor();
                il.InsertBefore(pushInt64Instr, il.Create(OpCodes.Stloc, int64Var));
                il.InsertBefore(pushInt64Instr, il.Create(OpCodes.Ldloca, int64Var));
                il.InsertBefore(pushInt64Instr, il.Create(OpCodes.Call, toStrRef));
                pushInt64Instr.Operand = pushStr;
                patched++;
                Console.WriteLine("  [WinPatcher] Patched hiveAuthV4ProfileInfoWrap::_g_get_playerId() -> lua_pushstring(playerId.ToString())");
            }
        }

        // Patch Game.LuaService::Start() to also set UNITY_STANDALONE_WIN = true (for mouse drag / PC input)
        var luaSvc = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "Game.LuaService");
        var lsStart = luaSvc?.Methods.FirstOrDefault(m => m.Name == "Start");
        if (lsStart != null && lsStart.HasBody)
        {
            bool already = lsStart.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (i.Operand as string) == "UNITY_STANDALONE_WIN");
            if (!already)
            {
                var uaInstr = lsStart.Body.Instructions.FirstOrDefault(i => i.OpCode == OpCodes.Ldstr && (i.Operand as string) == "UNITY_ANDROID");
                if (uaInstr != null && uaInstr.Previous?.OpCode == OpCodes.Callvirt && uaInstr.Previous.Previous?.OpCode == OpCodes.Ldfld && uaInstr.Next?.Next?.OpCode == OpCodes.Callvirt)
                {
                    var getGlobal = (MethodReference)uaInstr.Previous.Operand;
                    var luaEnvFld = (FieldReference)uaInstr.Previous.Previous.Operand;
                    var setBool = (MethodReference)uaInstr.Next.Next.Operand;
                    var afterInstr = uaInstr.Next.Next;
                    var il = lsStart.Body.GetILProcessor();
                    il.InsertAfter(afterInstr, il.Create(OpCodes.Callvirt, setBool));
                    il.InsertAfter(afterInstr, il.Create(OpCodes.Ldc_I4_1));
                    il.InsertAfter(afterInstr, il.Create(OpCodes.Ldstr, "UNITY_STANDALONE_WIN"));
                    il.InsertAfter(afterInstr, il.Create(OpCodes.Callvirt, getGlobal));
                    il.InsertAfter(afterInstr, il.Create(OpCodes.Ldfld, luaEnvFld));
                    il.InsertAfter(afterInstr, il.Create(OpCodes.Ldarg_0));
                    patched++;
                    Console.WriteLine("  [WinPatcher] Patched Game.LuaService::Start() -> UNITY_STANDALONE_WIN = true");
                }
            }
        }

        // Patch GameCameraCollisionWrap::_m_GetClosestCollidedDistance BEFORE try/catch to also accept 9 scalars (x,y,z, dx,dy,dz, dist, bool, bool)
        var camColWrap = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "XLua.CSObjectWrap.GameCameraCollisionWrap");
        var getDistWrap = camColWrap?.Methods.FirstOrDefault(m => m.Name == "_m_GetClosestCollidedDistance");
        var luaGetTop = luaType?.Methods.FirstOrDefault(m => m.Name == "lua_gettop" && m.Parameters.Count == 1);
        if (getDistWrap != null && getDistWrap.HasBody && luaGetTop != null)
        {
            bool alreadyPatched = getDistWrap.Body.Instructions.Any(i => i.Operand is MethodReference mr && mr.Name == "lua_gettop");
            if (!alreadyPatched)
            {
                var instrs = getDistWrap.Body.Instructions;
                var getPoolInstCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "get_Instance");
                var findPoolCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "Find");
                var fastGetCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "FastGetCSObj");
                var toNumCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "lua_tonumber");
                var toBoolCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "lua_toboolean");
                var pushNumCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "lua_pushnumber");
                var ccCall = instrs.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "GetClosestCollidedDistance");
                if (getPoolInstCall != null && findPoolCall != null && fastGetCall != null && toNumCall != null && toBoolCall != null && pushNumCall != null && ccCall != null)
                {
                    var vec3Type = ((MethodReference)ccCall.Operand).Parameters[0].ParameterType;
                    var vec3Def = vec3Type.Resolve();
                    var vec3Ctor = vec3Def?.Methods.FirstOrDefault(m => m.IsConstructor && m.Parameters.Count == 3);
                    var camColType = ((MethodReference)ccCall.Operand).DeclaringType;
                    if (vec3Ctor != null)
                    {
                        var vec3CtorRef = asm.MainModule.ImportReference(vec3Ctor);
                        var resVar = new VariableDefinition(asm.MainModule.TypeSystem.Single);
                        getDistWrap.Body.Variables.Add(resVar);
                        getDistWrap.Body.InitLocals = true;

                        var il = getDistWrap.Body.GetILProcessor();
                        var origFirst = instrs[0]; // TryStart stays on origFirst!
                        var seq = new List<Instruction>
                        {
                            il.Create(OpCodes.Ldarg_0),
                            il.Create(OpCodes.Call, luaGetTop),
                            il.Create(OpCodes.Ldc_I4, 10),
                            il.Create(OpCodes.Bne_Un, origFirst),

                            // ((CameraCollision)ObjectTranslatorPool.Instance.Find(L).FastGetCSObj(L, 1))
                            il.Create(OpCodes.Call, (MethodReference)getPoolInstCall.Operand),
                            il.Create(OpCodes.Ldarg_0),
                            il.Create(OpCodes.Callvirt, (MethodReference)findPoolCall.Operand),
                            il.Create(OpCodes.Ldarg_0),
                            il.Create(OpCodes.Ldc_I4_1),
                            il.Create(OpCodes.Callvirt, (MethodReference)fastGetCall.Operand),
                            il.Create(OpCodes.Castclass, camColType),

                            // Vector3(x,y,z)
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_2), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_3), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_4), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Newobj, vec3CtorRef),

                            // Vector3(dx,dy,dz)
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_5), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_6), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_7), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Newobj, vec3CtorRef),

                            // distance, bool, bool
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_8), il.Create(OpCodes.Call, (MethodReference)toNumCall.Operand), il.Create(OpCodes.Conv_R4),
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4, 9), il.Create(OpCodes.Call, (MethodReference)toBoolCall.Operand),
                            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4, 10), il.Create(OpCodes.Call, (MethodReference)toBoolCall.Operand),
                            il.Create(OpCodes.Callvirt, (MethodReference)ccCall.Operand),
                            il.Create(OpCodes.Stloc, resVar),

                            il.Create(OpCodes.Ldarg_0),
                            il.Create(OpCodes.Ldloc, resVar),
                            il.Create(OpCodes.Conv_R8),
                            il.Create(OpCodes.Call, (MethodReference)pushNumCall.Operand),
                            il.Create(OpCodes.Ldc_I4_1),
                            il.Create(OpCodes.Ret),
                        };
                        foreach (var ins in seq)
                            il.InsertBefore(origFirst, ins);
                        patched++;
                        Console.WriteLine("  [WinPatcher] Patched GameCameraCollisionWrap::_m_GetClosestCollidedDistance (pre-try) -> supports 9-scalar & 2-Vector3 calls");
                    }
                }
            }
        }

        // Patch Game.WindowsResolutionChangger::SetDefaultResolution & SetResolution to no-op
        // so BBHostBehaviour is the sole authority for Borderless / Windowed resolution.
        var wrc = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "Game.WindowsResolutionChangger");
        if (wrc != null)
        {
            foreach (var m in wrc.Methods.Where(m => (m.Name == "SetDefaultResolution" || m.Name == "SetResolution") && m.HasBody))
            {
                var body = m.Body;
                body.Instructions.Clear();
                body.ExceptionHandlers.Clear();
                body.Variables.Clear();
                body.InitLocals = false;
                var il = body.GetILProcessor();
                il.Emit(OpCodes.Ret);
                patched++;
                Console.WriteLine($"  [WinPatcher] Patched Game.WindowsResolutionChangger::{m.Name}() -> no-op");
            }
        }

        // Patch Game.CSHelper::IsFileExist(string) so relative paths like "assetbundles/bgm_main.acb"
        // also resolve against Application.streamingAssetsPath on Windows.
        var csHelper = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "Game.CSHelper");
        var isFileExist = csHelper?.Methods.FirstOrDefault(m => m.Name == "IsFileExist" && m.Parameters.Count == 1 && m.HasBody);
        if (isFileExist != null)
        {
            var mscorlibAsm = asm.MainModule.AssemblyResolver.Resolve(AssemblyNameReference.Parse("mscorlib"));
            var coreAsm = asm.MainModule.AssemblyResolver.Resolve(AssemblyNameReference.Parse("UnityEngine.CoreModule"));
            var fileType = mscorlibAsm.MainModule.Types.First(t => t.FullName == "System.IO.File");
            var pathType = mscorlibAsm.MainModule.Types.First(t => t.FullName == "System.IO.Path");
            var strType = mscorlibAsm.MainModule.Types.First(t => t.FullName == "System.String");
            var appType = coreAsm.MainModule.Types.First(t => t.FullName == "UnityEngine.Application");

            var fileExistsRef = asm.MainModule.ImportReference(fileType.Methods.First(m => m.Name == "Exists" && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "System.String"));
            var isNullOrEmptyRef = asm.MainModule.ImportReference(strType.Methods.First(m => m.Name == "IsNullOrEmpty" && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "System.String"));
            var isRootedRef = asm.MainModule.ImportReference(pathType.Methods.First(m => m.Name == "IsPathRooted" && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "System.String"));
            var combineRef = asm.MainModule.ImportReference(pathType.Methods.First(m => m.Name == "Combine" && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.FullName == "System.String" && m.Parameters[1].ParameterType.FullName == "System.String"));
            var getSaRef = asm.MainModule.ImportReference(appType.Methods.First(m => m.Name == "get_streamingAssetsPath"));

            var body = isFileExist.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            body.InitLocals = false;
            var il = body.GetILProcessor();

            var checkSa = il.Create(OpCodes.Ldarg_0);
            var retFalse = il.Create(OpCodes.Ldc_I4_0);

            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, fileExistsRef);
            il.Emit(OpCodes.Brfalse_S, checkSa);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);

            il.Append(checkSa);
            il.Emit(OpCodes.Call, isNullOrEmptyRef);
            il.Emit(OpCodes.Brtrue_S, retFalse);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, isRootedRef);
            il.Emit(OpCodes.Brtrue_S, retFalse);
            il.Emit(OpCodes.Call, getSaRef);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, combineRef);
            il.Emit(OpCodes.Call, fileExistsRef);
            il.Emit(OpCodes.Ret);

            il.Append(retFalse);
            il.Emit(OpCodes.Ret);
            patched++;
            Console.WriteLine("  [WinPatcher] Patched Game.CSHelper::IsFileExist() -> StreamingAssets fallback");
        }

        string tmpPath = dllPath + ".tmp";
        asm.Write(tmpPath);
        asm.Dispose();
        File.Copy(tmpPath, dllPath, overwrite: true);
        File.Delete(tmpPath);
        Console.WriteLine($"[WinPatcher] Total patched methods: {patched} in {dllPath}");
        return 0;
    }

    static int PatchGameUpdate(AssemblyDefinition asm)
    {
        int patched = 0;
        var cu = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "GameToLua.CheckUpdate");
        if (cu == null) return 0;

        var isFinishField = cu.Fields.FirstOrDefault(f => f.Name == "s_IsFinish");
        var cbField = cu.Fields.FirstOrDefault(f => f.Name == "s_CustomCheckCb");
        var cbInvoke = cbField?.FieldType.Resolve()?.Methods.FirstOrDefault(m => m.Name == "Invoke");

        var doCheck = cu.Methods.FirstOrDefault(m => m.Name == "DoCheckUpdate");
        if (doCheck != null && doCheck.HasBody)
        {
            var body = doCheck.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            body.InitLocals = false;
            var il = body.GetILProcessor();

            var lblSkipCb = il.Create(OpCodes.Nop);
            var lblRet = il.Create(OpCodes.Ret);

            // if (isCustomCheck && s_CustomCheckCb != null) s_CustomCheckCb.Invoke(false);
            if (doCheck.Parameters.Count == 1 && cbField != null && cbInvoke != null)
            {
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Brfalse_S, lblSkipCb);
                il.Emit(OpCodes.Ldsfld, cbField);
                il.Emit(OpCodes.Brfalse_S, lblSkipCb);
                il.Emit(OpCodes.Ldsfld, cbField);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Callvirt, asm.MainModule.ImportReference(cbInvoke));
            }
            il.Append(lblSkipCb);
            if (isFinishField != null)
            {
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stsfld, isFinishField);
            }
            il.Append(lblRet);
            patched++;
            Console.WriteLine("  [WinPatcher] Patched GameToLua.CheckUpdate::DoCheckUpdate(bool) -> offline bypass");
        }

        var checkMd5 = cu.Methods.FirstOrDefault(m => m.Name == "CheckUpdateMd5");
        if (checkMd5 != null && checkMd5.HasBody)
        {
            var body = checkMd5.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            body.InitLocals = false;
            var il = body.GetILProcessor();
            if (isFinishField != null)
            {
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stsfld, isFinishField);
            }
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);
            patched++;
            Console.WriteLine("  [WinPatcher] Patched GameToLua.CheckUpdate::CheckUpdateMd5() -> true");
        }

        var getResUpd = cu.Methods.FirstOrDefault(m => m.Name == "GetIsHaveResUpdate");
        if (getResUpd != null && getResUpd.HasBody && getResUpd.Parameters.Count == 1)
        {
            var actionInvoke = getResUpd.Parameters[0].ParameterType.Resolve()?.Methods.FirstOrDefault(m => m.Name == "Invoke");
            if (actionInvoke != null)
            {
                var body = getResUpd.Body;
                body.Instructions.Clear();
                body.ExceptionHandlers.Clear();
                body.Variables.Clear();
                body.InitLocals = false;
                var il = body.GetILProcessor();
                var lblRet = il.Create(OpCodes.Ret);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Brfalse_S, lblRet);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Callvirt, asm.MainModule.ImportReference(actionInvoke));
                il.Append(lblRet);
                patched++;
                Console.WriteLine("  [WinPatcher] Patched GameToLua.CheckUpdate::GetIsHaveResUpdate(Action<bool>) -> invoke(false)");
            }
        }

        var hcr = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "Game.HttpClientRequest");
        var getUrl = hcr?.Methods.FirstOrDefault(m => m.Name == "GetUrl");
        if (getUrl != null && getUrl.HasBody)
        {
            var body = getUrl.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            body.InitLocals = false;
            var il = body.GetILProcessor();
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
            patched++;
            Console.WriteLine("  [WinPatcher] Patched Game.HttpClientRequest::GetUrl(string) -> null");
        }

        var checkStaging = cu.Methods.FirstOrDefault(m => m.Name == "CheckIsStaging");
        if (checkStaging != null && checkStaging.HasBody)
        {
            var body = checkStaging.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            body.InitLocals = false;
            var il = body.GetILProcessor();
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);
            patched++;
            Console.WriteLine("  [WinPatcher] Patched GameToLua.CheckUpdate::CheckIsStaging() -> true");
        }

        var showLogo = cu.Methods.FirstOrDefault(m => m.Name == "ShowLogo");
        if (showLogo != null && showLogo.HasBody)
        {
            var body = showLogo.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            body.InitLocals = false;
            var il = body.GetILProcessor();
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);
            patched++;
            Console.WriteLine("  [WinPatcher] Patched GameToLua.CheckUpdate::ShowLogo() -> true");
        }

        // Patch Game.HttpClientDownloadMgr::.cctor() to set ServerCertificateCustomValidationCallback => true
        var hdm = asm.MainModule.Types.FirstOrDefault(t => t.FullName == "Game.HttpClientDownloadMgr");
        var hdmCctor = hdm?.Methods.FirstOrDefault(m => m.Name == ".cctor");
        if (hdm != null && hdmCctor != null && hdmCctor.HasBody)
        {
            var mod = asm.MainModule;
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(asm.MainModule.FileName));
            var snhPath = Path.Combine(Path.GetDirectoryName(asm.MainModule.FileName), "System.Net.Http.dll");
            var sysPath = Path.Combine(Path.GetDirectoryName(asm.MainModule.FileName), "System.dll");
            var mscPath = Path.Combine(Path.GetDirectoryName(asm.MainModule.FileName), "mscorlib.dll");
            if (File.Exists(snhPath) && File.Exists(sysPath) && File.Exists(mscPath))
            {
                var snh = AssemblyDefinition.ReadAssembly(snhPath);
                var sys = AssemblyDefinition.ReadAssembly(sysPath);
                var msc = AssemblyDefinition.ReadAssembly(mscPath);
                var hchType = snh.MainModule.Types.First(t => t.FullName == "System.Net.Http.HttpClientHandler");
                var setCb = hchType.Methods.First(m => m.Name == "set_ServerCertificateCustomValidationCallback");
                var reqMsgType = snh.MainModule.Types.First(t => t.FullName == "System.Net.Http.HttpRequestMessage");
                var x509Type = sys.MainModule.Types.First(t => t.FullName == "System.Security.Cryptography.X509Certificates.X509Certificate2");
                var chainType = sys.MainModule.Types.First(t => t.FullName == "System.Security.Cryptography.X509Certificates.X509Chain");
                var sslErrType = sys.MainModule.Types.First(t => t.FullName == "System.Net.Security.SslPolicyErrors");
                var func5Def = msc.MainModule.Types.First(t => t.FullName == "System.Func`5");
                var func5Ctor = func5Def.Methods.First(m => m.IsConstructor);

                var alwaysTrue = new MethodDefinition(
                    "__AlwaysValidCert",
                    MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig,
                    mod.TypeSystem.Boolean);
                alwaysTrue.Parameters.Add(new ParameterDefinition("r", ParameterAttributes.None, mod.ImportReference(reqMsgType)));
                alwaysTrue.Parameters.Add(new ParameterDefinition("c", ParameterAttributes.None, mod.ImportReference(x509Type)));
                alwaysTrue.Parameters.Add(new ParameterDefinition("ch", ParameterAttributes.None, mod.ImportReference(chainType)));
                alwaysTrue.Parameters.Add(new ParameterDefinition("e", ParameterAttributes.None, mod.ImportReference(sslErrType)));
                var ail = alwaysTrue.Body.GetILProcessor();
                ail.Emit(OpCodes.Ldc_I4_1);
                ail.Emit(OpCodes.Ret);
                hdm.Methods.Add(alwaysTrue);

                var giFunc = new GenericInstanceType(mod.ImportReference(func5Def));
                giFunc.GenericArguments.Add(mod.ImportReference(reqMsgType));
                giFunc.GenericArguments.Add(mod.ImportReference(x509Type));
                giFunc.GenericArguments.Add(mod.ImportReference(chainType));
                giFunc.GenericArguments.Add(mod.ImportReference(sslErrType));
                giFunc.GenericArguments.Add(mod.TypeSystem.Boolean);

                var funcCtorRef = new MethodReference(".ctor", mod.TypeSystem.Void, giFunc)
                {
                    HasThis = true,
                    ExplicitThis = false,
                    CallingConvention = MethodCallingConvention.Default
                };
                funcCtorRef.Parameters.Add(new ParameterDefinition(mod.TypeSystem.Object));
                funcCtorRef.Parameters.Add(new ParameterDefinition(mod.TypeSystem.IntPtr));

                var il = hdmCctor.Body.GetILProcessor();
                var targetInstr = hdmCctor.Body.Instructions.FirstOrDefault(i =>
                    i.OpCode == OpCodes.Newobj && i.Operand is MethodReference mr && mr.DeclaringType.Name == "HttpClient");
                if (targetInstr != null)
                {
                    il.InsertBefore(targetInstr, il.Create(OpCodes.Dup));
                    il.InsertBefore(targetInstr, il.Create(OpCodes.Ldnull));
                    il.InsertBefore(targetInstr, il.Create(OpCodes.Ldftn, alwaysTrue));
                    il.InsertBefore(targetInstr, il.Create(OpCodes.Newobj, funcCtorRef));
                    il.InsertBefore(targetInstr, il.Create(OpCodes.Callvirt, mod.ImportReference(setCb)));
                    patched++;
                    Console.WriteLine("  [WinPatcher] Patched Game.HttpClientDownloadMgr::.cctor() -> ServerCertificateCustomValidationCallback => true");
                }
            }
        }
        return patched;
    }

    static int PatchUnityWebRequest(AssemblyDefinition asm)
    {
        var mod = asm.MainModule;
        var certHandlerType = mod.Types.FirstOrDefault(t => t.FullName == "UnityEngine.Networking.CertificateHandler");
        var uwrType = mod.Types.FirstOrDefault(t => t.FullName == "UnityEngine.Networking.UnityWebRequest");
        if (certHandlerType == null || uwrType == null) return 0;

        var baseCtor = certHandlerType.Methods.FirstOrDefault(m => m.IsConstructor && !m.IsStatic && m.Parameters.Count == 0);
        var sendReq = uwrType.Methods.FirstOrDefault(m => m.Name == "SendWebRequest");
        var getCh = uwrType.Methods.FirstOrDefault(m => m.Name == "get_certificateHandler");
        var setCh = uwrType.Methods.FirstOrDefault(m => m.Name == "set_certificateHandler");
        if (baseCtor == null || sendReq == null || getCh == null || setCh == null || !sendReq.HasBody) return 0;

        var permType = mod.Types.FirstOrDefault(t => t.FullName == "UnityEngine.Networking.PermissiveCertHandler");
        MethodDefinition permCtor;
        if (permType == null)
        {
            permType = new TypeDefinition(
                "UnityEngine.Networking",
                "PermissiveCertHandler",
                TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.BeforeFieldInit,
                certHandlerType);

            permCtor = new MethodDefinition(
                ".ctor",
                MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
                mod.TypeSystem.Void);
            var cil = permCtor.Body.GetILProcessor();
            cil.Emit(OpCodes.Ldarg_0);
            cil.Emit(OpCodes.Call, baseCtor);
            cil.Emit(OpCodes.Ret);
            permType.Methods.Add(permCtor);

            var valMethod = new MethodDefinition(
                "ValidateCertificate",
                MethodAttributes.Family | MethodAttributes.HideBySig | MethodAttributes.Virtual,
                mod.TypeSystem.Boolean);
            valMethod.Parameters.Add(new ParameterDefinition("certificateData", ParameterAttributes.None, new ArrayType(mod.TypeSystem.Byte)));
            var vil = valMethod.Body.GetILProcessor();
            vil.Emit(OpCodes.Ldc_I4_1);
            vil.Emit(OpCodes.Ret);
            permType.Methods.Add(valMethod);

            mod.Types.Add(permType);
        }
        else
        {
            permCtor = permType.Methods.First(m => m.IsConstructor);
        }

        // Prepend to SendWebRequest(): if (this.get_certificateHandler() == null) this.set_certificateHandler(new PermissiveCertHandler());
        var il = sendReq.Body.GetILProcessor();
        var first = sendReq.Body.Instructions[0];
        il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, il.Create(OpCodes.Call, getCh));
        il.InsertBefore(first, il.Create(OpCodes.Brtrue_S, first));
        il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, il.Create(OpCodes.Newobj, permCtor));
        il.InsertBefore(first, il.Create(OpCodes.Call, setCh));

        Console.WriteLine("  [WinPatcher] Patched UnityWebRequest::SendWebRequest() -> auto-attach PermissiveCertHandler");
        return 1;
    }

    static int PatchDOTween(AssemblyDefinition asm)
    {
        int added = 0;
        foreach (var t in asm.MainModule.Types)
        {
            if (t.Namespace != "DG.Tweening") continue;
            var candidates = t.Methods.Where(m =>
                m.IsStatic && m.IsPublic && m.Parameters.Count >= 2 &&
                m.Parameters[^1].ParameterType.FullName == "DG.Tweening.ShakeRandomnessMode").ToList();

            foreach (var orig in candidates)
            {
                int n = orig.Parameters.Count - 1;
                bool exists = t.Methods.Any(m =>
                    m.Name == orig.Name && m.Parameters.Count == n &&
                    Enumerable.Range(0, n).All(i => m.Parameters[i].ParameterType.FullName == orig.Parameters[i].ParameterType.FullName));
                if (exists) continue;

                var compat = new MethodDefinition(orig.Name, orig.Attributes, orig.ReturnType);
                for (int i = 0; i < n; i++)
                {
                    var p = orig.Parameters[i];
                    var attrs = p.Attributes & ~ParameterAttributes.HasDefault & ~ParameterAttributes.Optional;
                    compat.Parameters.Add(new ParameterDefinition(p.Name, attrs, p.ParameterType));
                }
                var il = compat.Body.GetILProcessor();
                for (int i = 0; i < n; i++)
                {
                    il.Emit(OpCodes.Ldarg, i);
                }
                il.Emit(OpCodes.Ldc_I4_0); // ShakeRandomnessMode.Full
                il.Emit(OpCodes.Call, orig);
                il.Emit(OpCodes.Ret);
                t.Methods.Add(compat);
                added++;
                Console.WriteLine($"  [WinPatcher] Added DOTween compat overload: {compat.FullName}");
            }
        }
        return added;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace InputShimPatcher
{
    // Wires the type-shape stub Unity.InputSystem.dll of the PC build to InputShim.dll so the game's gamepad code gets real XInput values.
    // Usage: InputShimPatcher <stub Unity.InputSystem.dll> <InputShim.dll> <output Unity.InputSystem.dll> [extra assembly search folder ...]
    // The extra folders let the original stub be read from a backup location while its Unity references are still found in the game's Managed folder.
    // Why a patcher: the stub's Gamepad / control / ReadValue members all have empty bodies, so Gamepad.current is null. Rewriting those bodies lets the CE gamepad
    // Lua (client patches 65-68) run unchanged on PC.
    internal static class Program
    {
        // Gamepad properties that return a control; each getter is rewritten to InputShim.GetControl(this, "<property name>").
        private static readonly string[] GamepadControlGetters =
        {
            "buttonSouth", "buttonEast", "buttonWest", "buttonNorth",
            "aButton", "bButton", "xButton", "yButton",
            "crossButton", "circleButton", "squareButton", "triangleButton",
            "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger",
            "leftStickButton", "rightStickButton", "startButton", "selectButton",
            "dpad", "leftStick", "rightStick"
        };

        // DpadControl direction properties; each getter returns the pad's "dpad.<direction>" button.
        private static readonly string[] DpadDirections = { "up", "down", "left", "right" };

        // Finds a type by full name in a module. Returns null if absent.
        // module is the module to search, fullName the type's full name (generic types use the backtick form, for example InputControl`1).
        private static TypeDefinition FindType(ModuleDefinition module, string fullName)
        {
            return module.GetTypes().FirstOrDefault(t => t.FullName == fullName);
        }

        // Replaces a method body with a fresh one built by the caller.
        // method is the method to rewrite, emit adds the new instructions through the processor it is given.
        private static void Rewrite(MethodDefinition method, Action<ILProcessor> emit)
        {
            method.Body.Instructions.Clear();
            method.Body.Variables.Clear();
            method.Body.ExceptionHandlers.Clear();
            emit(method.Body.GetILProcessor());
        }

        public static int Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.Error.WriteLine("Usage: InputShimPatcher <stub Unity.InputSystem.dll> <InputShim.dll> <output Unity.InputSystem.dll> [extra assembly search folder ...]");
                return 1;
            }
            string stubPath = args[0], shimPath = args[1], outPath = args[2];

            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(stubPath))!);
            resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(shimPath))!);
            foreach (string extra in args.Skip(3)) resolver.AddSearchDirectory(Path.GetFullPath(extra));
            var asm = AssemblyDefinition.ReadAssembly(stubPath, new ReaderParameters { AssemblyResolver = resolver });
            var shim = AssemblyDefinition.ReadAssembly(shimPath, new ReaderParameters { AssemblyResolver = resolver });
            var shimType = shim.MainModule.Types.First(t => t.Name == "InputShim");
            MethodReference Shim(string name) => asm.MainModule.ImportReference(shimType.Methods.First(m => m.Name == name));
            var getGamepad = Shim("GetGamepad");
            var getControl = Shim("GetControl");
            var isPressed = Shim("IsPressed");
            var readValueDef = shimType.Methods.First(m => m.Name == "ReadValue");

            int patched = 0;

            // Gamepad.current -> InputShim.GetGamepad()
            var gamepad = FindType(asm.MainModule, "UnityEngine.InputSystem.Gamepad") ?? throw new InvalidOperationException("Gamepad type not found");
            var current = gamepad.Methods.First(m => m.Name == "get_current" && m.IsStatic);
            Rewrite(current, il =>
            {
                il.Emit(OpCodes.Call, getGamepad);
                il.Emit(OpCodes.Castclass, current.ReturnType);
                il.Emit(OpCodes.Ret);
            });
            patched++;

            // New static method Gamepad.BBSetMenuMouse(bool) -> InputShim.SetMenuMouse(on).
            // Why on Gamepad: the game's Lua reaches Unity types through xLua, which resolves Gamepad (the game's own pad code uses it) but could not find the shim's own
            // type by name, so the host Lua switches the gamepad-driven virtual mouse through this method instead.
            var setMouse = new MethodDefinition("BBSetMenuMouse", MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig, asm.MainModule.TypeSystem.Void);
            setMouse.Parameters.Add(new ParameterDefinition("on", ParameterAttributes.None, asm.MainModule.TypeSystem.Boolean));
            var setMouseIl = setMouse.Body.GetILProcessor();
            setMouseIl.Emit(OpCodes.Ldarg_0);
            setMouseIl.Emit(OpCodes.Call, Shim("SetMenuMouse"));
            setMouseIl.Emit(OpCodes.Ret);
            gamepad.Methods.Add(setMouse);
            patched++;
            // Gamepad control getters -> InputShim.GetControl(this, "<name>")
            foreach (string name in GamepadControlGetters)
            {
                var getter = gamepad.Methods.FirstOrDefault(m => m.Name == "get_" + name && m.Parameters.Count == 0);
                if (getter == null) { Console.WriteLine("  missing Gamepad." + name); continue; }
                Rewrite(getter, il =>
                {
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldstr, name);
                    il.Emit(OpCodes.Call, getControl);
                    il.Emit(OpCodes.Castclass, getter.ReturnType);
                    il.Emit(OpCodes.Ret);
                });
                patched++;
            }

            // DpadControl.up / down / left / right -> InputShim.GetControl(this, "dpad.<direction>")
            var dpad = FindType(asm.MainModule, "UnityEngine.InputSystem.Controls.DpadControl") ?? throw new InvalidOperationException("DpadControl type not found");
            foreach (string dir in DpadDirections)
            {
                var getter = dpad.Methods.FirstOrDefault(m => m.Name == "get_" + dir && m.Parameters.Count == 0);
                if (getter == null) { Console.WriteLine("  missing DpadControl." + dir); continue; }
                Rewrite(getter, il =>
                {
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldstr, "dpad." + dir);
                    il.Emit(OpCodes.Call, getControl);
                    il.Emit(OpCodes.Castclass, getter.ReturnType);
                    il.Emit(OpCodes.Ret);
                });
                patched++;
            }

            // ButtonControl.isPressed -> InputShim.IsPressed(this)
            var button = FindType(asm.MainModule, "UnityEngine.InputSystem.Controls.ButtonControl") ?? throw new InvalidOperationException("ButtonControl type not found");
            var pressed = button.Methods.First(m => m.Name == "get_isPressed" && m.Parameters.Count == 0);
            Rewrite(pressed, il =>
            {
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call, isPressed);
                il.Emit(OpCodes.Ret);
            });
            patched++;

            // InputControl<TValue>.ReadValue() -> InputShim.ReadValue<TValue>(this)
            var control = FindType(asm.MainModule, "UnityEngine.InputSystem.InputControl`1") ?? throw new InvalidOperationException("InputControl`1 type not found");
            var read = control.Methods.First(m => m.Name == "ReadValue" && m.Parameters.Count == 0);
            var readRef = new GenericInstanceMethod(asm.MainModule.ImportReference(readValueDef));
            readRef.GenericArguments.Add(control.GenericParameters[0]);
            Rewrite(read, il =>
            {
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call, readRef);
                il.Emit(OpCodes.Ret);
            });
            patched++;

            Console.WriteLine("patched " + patched + " members");
            string tmp = outPath + ".tmp";
            asm.Write(tmp);
            File.Copy(tmp, outPath, true);
            File.Delete(tmp);
            return 0;
        }
    }
}

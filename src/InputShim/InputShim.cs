using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using UnityEngine;

namespace InputShimRuntime
{
    // State of one pad in the layout of XInput's XINPUT_GAMEPAD, which is the common form both pad sources (XInput and the HID reader) are converted to.
    // Why a common form: the shim exposes one Gamepad to the game, whichever source the pad came from.
    internal struct PadState
    {
        // Pressed buttons as XInput button bits (see the button constants in InputShim).
        public ushort Buttons;

        // Analog trigger positions, 0-255.
        public byte LeftTrigger;
        public byte RightTrigger;

        // Thumbstick axes, -32768..32767, positive Y is up (XInput convention).
        public short LeftX;
        public short LeftY;
        public short RightX;
        public short RightY;

        // Counter that changes whenever the pad state changes; used to tell which pad was used last.
        public uint Packet;
    }

    // Windows gamepad support for the PC build, standing in for Unity's Input System.
    // Why: the Unity.InputSystem.dll shipped with the PC build is a type-shape stub (every method is an empty body), so Gamepad.current is always null and the
    // game's gamepad Lua (CE client patches 65-68, which read Gamepad.current and its controls) never sees a pad. InputShimPatcher rewrites the stub Gamepad,
    // control and ReadValue members to call the methods below.
    // Two sources feed the same Gamepad: Windows XInput (Xbox pads, wired or Bluetooth, and any pad exposed as XInput by Steam Input or DS4Windows) and a direct
    // HID reader for Sony DualSense pads (HidPad), which Windows does not present as XInput. Other HID-only pads (Switch, generic) are not covered.
    public static class InputShim
    {
        // XInput API of Windows 8 and later; the fallback below covers older systems.
        private const string XInputDll = "xinput1_4.dll";

        // XInput API of Windows Vista and 7, used when xinput1_4.dll is missing.
        private const string XInputDllFallback = "xinput9_1_0.dll";

        // Number of controller slots XInput exposes (user indexes 0-3).
        private const int XInputSlotCount = 4;

        // Index of the extra slot that holds the HID (DualSense) pad, after the four XInput slots.
        private const int HidSlotIndex = 4;

        // XInputGetState result for a connected pad (ERROR_SUCCESS).
        private const uint ErrorSuccess = 0;

        // XInputGetState result for an empty slot (ERROR_DEVICE_NOT_CONNECTED).
        private const uint ErrorDeviceNotConnected = 1167;

        // How long (ms) to wait before probing an empty XInput slot again. XInputGetState is slow on empty slots in older XInput versions, so they are not polled every frame.
        private const long EmptySlotProbeMs = 1000;

        // Button bits of XINPUT_GAMEPAD.wButtons (from xinput.h); HidPad produces the same bits.
        internal const ushort DpadUp = 0x0001;
        internal const ushort DpadDown = 0x0002;
        internal const ushort DpadLeft = 0x0004;
        internal const ushort DpadRight = 0x0008;
        internal const ushort StartButton = 0x0010;
        internal const ushort BackButton = 0x0020;
        internal const ushort LeftThumb = 0x0040;
        internal const ushort RightThumb = 0x0080;
        internal const ushort LeftShoulder = 0x0100;
        internal const ushort RightShoulder = 0x0200;
        internal const ushort ButtonA = 0x1000;
        internal const ushort ButtonB = 0x2000;
        internal const ushort ButtonX = 0x4000;
        internal const ushort ButtonY = 0x8000;

        // Longest age (ms) of the published pad snapshot that MenuMouse still trusts; older means the game stopped polling the pad (loading screen, minimised window).
        private const long SnapshotMaxAgeMs = 250;

        // Press point of an analog trigger read as a button. 0.5 is the Input System's default button press point.
        private const float TriggerPressPoint = 0.5f;

        // Inner and outer radial stick deadzones. 0.125 and 0.925 are the Input System's default stick deadzone values, kept so stick values match the mobile build.
        private const float StickDeadzoneMin = 0.125f;
        private const float StickDeadzoneMax = 0.925f;

        // Full-scale value of the signed 16-bit thumbstick axes (maps to 1.0).
        private const float ThumbMax = 32767f;

        // Full-scale value of the 8-bit trigger axes (maps to 1.0).
        private const float TriggerMax = 255f;

        // XINPUT_GAMEPAD from xinput.h: the raw pad state.
        [StructLayout(LayoutKind.Sequential)]
        private struct XInputGamepad
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        // XINPUT_STATE from xinput.h: packet number (changes whenever the pad state changes) plus the pad state.
        [StructLayout(LayoutKind.Sequential)]
        private struct XInputState
        {
            public uint dwPacketNumber;
            public XInputGamepad Gamepad;
        }

        [DllImport(XInputDll, EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState14(uint userIndex, out XInputState state);

        [DllImport(XInputDllFallback, EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState91(uint userIndex, out XInputState state);

        // Last known state of one pad slot (an XInput slot or the HID slot).
        private sealed class Slot
        {
            public bool Connected;
            public PadState State;
            public uint LastPacket;
            public long LastChangeMs;
            public long NextProbeMs;
        }

        // The four XInput slots followed by the HID slot.
        private static readonly Slot[] Slots = { new Slot(), new Slot(), new Slot(), new Slot(), new Slot() };

        // Time (ms) of the last poll. Polls closer together than 1 ms reuse the cached state: the game's Lua reads about twenty controls per frame.
        private static long _lastPollMs = long.MinValue;

        // Slot of the pad used most recently (the one whose state changed last), or -1 when no pad is connected. This is what Gamepad.current means in the Input System.
        private static int _currentSlot = -1;

        // True once xinput1_4.dll failed to load and the fallback library is used instead.
        private static bool _useFallback;

        // True once neither XInput library could be loaded; the XInput source then reports no pads.
        private static bool _unavailable;

        // The single Gamepad object handed to the game, created on first use.
        private static object _gamepad;

        // Control objects handed to the game, by control key (for example "buttonSouth", "dpad.up", "leftStick").
        private static readonly Dictionary<string, object> Controls = new Dictionary<string, object>();

        // Reverse lookup from a control object back to its key, so isPressed / ReadValue know which control was asked about.
        private static readonly ConditionalWeakTable<object, string> ControlKeys = new ConditionalWeakTable<object, string>();

        // Alias names Gamepad exposes for the four face buttons, mapped to the control they share (Xbox and PlayStation naming).
        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            { "aButton", "buttonSouth" }, { "bButton", "buttonEast" }, { "xButton", "buttonWest" }, { "yButton", "buttonNorth" },
            { "crossButton", "buttonSouth" }, { "circleButton", "buttonEast" }, { "squareButton", "buttonWest" }, { "triangleButton", "buttonNorth" }
        };

        // Calls XInputGetState on the available library; falls back to the older library once if the newer one is missing.
        // userIndex is the slot 0-3, state receives the pad state. Returns the XInput result code (0 = connected).
        private static uint GetState(uint userIndex, out XInputState state)
        {
            state = default(XInputState);
            if (_unavailable) return ErrorDeviceNotConnected;
            try
            {
                return _useFallback ? XInputGetState91(userIndex, out state) : XInputGetState14(userIndex, out state);
            }
            catch (DllNotFoundException)
            {
                if (_useFallback) { _unavailable = true; return ErrorDeviceNotConnected; }
                _useFallback = true;
                return GetState(userIndex, out state);
            }
            catch (EntryPointNotFoundException)
            {
                _unavailable = true;
                return ErrorDeviceNotConnected;
            }
        }

        // Converts the raw XInput state into the shared pad state.
        // x is the state XInputGetState returned. Returns the equivalent PadState.
        private static PadState FromXInput(XInputState x)
        {
            return new PadState
            {
                Buttons = x.Gamepad.wButtons,
                LeftTrigger = x.Gamepad.bLeftTrigger,
                RightTrigger = x.Gamepad.bRightTrigger,
                LeftX = x.Gamepad.sThumbLX,
                LeftY = x.Gamepad.sThumbLY,
                RightX = x.Gamepad.sThumbRX,
                RightY = x.Gamepad.sThumbRY,
                Packet = x.dwPacketNumber
            };
        }

        // Records a fresh state for a slot: marks it connected, and stamps the time when its packet number changed (that is how "last used" is tracked).
        // s is the slot, state its new state, now the current time in ms.
        private static void Update(Slot s, PadState state, long now)
        {
            if (!s.Connected) { s.Connected = true; s.LastPacket = state.Packet; s.LastChangeMs = now; }
            else if (state.Packet != s.LastPacket) { s.LastPacket = state.Packet; s.LastChangeMs = now; }
            s.State = state;
        }

        // Refreshes the cached state of every slot (at most once per millisecond) and picks the current pad.
        // Called before every read so the game always sees fresh values without polling XInput twenty times a frame.
        private static void Poll()
        {
            long now = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
            if (now == _lastPollMs) return;
            _lastPollMs = now;
            for (int i = 0; i < XInputSlotCount; i++)
            {
                Slot s = Slots[i];
                if (!s.Connected && now < s.NextProbeMs) continue;
                XInputState st;
                if (GetState((uint)i, out st) == ErrorSuccess)
                {
                    Update(s, FromXInput(st), now);
                }
                else
                {
                    s.Connected = false;
                    s.NextProbeMs = now + EmptySlotProbeMs;
                }
            }
            PadState hid;
            if (HidPad.TryGet(now, out hid)) Update(Slots[HidSlotIndex], hid, now);
            else Slots[HidSlotIndex].Connected = false;
            int best = -1;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (!Slots[i].Connected) continue;
                if (best < 0 || Slots[i].LastChangeMs > Slots[best].LastChangeMs) best = i;
            }
            _currentSlot = best;
            lock (SnapLock)
            {
                _snapConnected = best >= 0;
                _snapState = best >= 0 ? Slots[best].State : default(PadState);
                _snapMs = now;
            }
        }

        // Latest state of the current pad, published at the end of every Poll for MenuMouse's thread (Poll itself only runs on the game thread).
        private static readonly object SnapLock = new object();
        private static PadState _snapState;
        private static bool _snapConnected;
        private static long _snapMs;

        // Copies the latest published pad state for the menu-mouse thread.
        // state receives the pad state, nowMs is the caller's current time in ms. Returns false when no pad is connected or the snapshot is older than MenuMouse allows.
        internal static bool TrySnapshot(out PadState state, long nowMs)
        {
            lock (SnapLock)
            {
                state = _snapState;
                return _snapConnected && nowMs - _snapMs < SnapshotMaxAgeMs;
            }
        }

        // Turns the gamepad-driven virtual mouse on or off (see MenuMouse). Called from the game's Lua: on outside combat, off in combat.
        // on is true to enable it.
        public static void SetMenuMouse(bool on)
        {
            MenuMouse.SetEnabled(on);
        }
        // Creates an instance of a stub Input System type without running its constructor (the stub constructors are empty and the types have no state of their own).
        // typeName is the full type name inside Unity.InputSystem. Returns null if the type is missing.
        private static object CreateStub(string typeName)
        {
            Type t = Type.GetType(typeName + ", Unity.InputSystem");
            return t == null ? null : FormatterServices.GetUninitializedObject(t);
        }

        // Returns the Input System type name that implements a control key: stick, dpad or button.
        // key is the control key (for example "leftStick", "dpad", "buttonSouth").
        private static string ControlTypeName(string key)
        {
            if (key == "leftStick" || key == "rightStick") return "UnityEngine.InputSystem.Controls.StickControl";
            if (key == "dpad") return "UnityEngine.InputSystem.Controls.DpadControl";
            return "UnityEngine.InputSystem.Controls.ButtonControl";
        }

        // Replaces Gamepad.current: the Gamepad object while a pad is connected, null otherwise.
        // Returns the shared Gamepad stub object (typed object so the patched IL casts it back to Gamepad).
        public static object GetGamepad()
        {
            Poll();
            if (_currentSlot < 0) return null;
            if (_gamepad == null) _gamepad = CreateStub("UnityEngine.InputSystem.Gamepad");
            return _gamepad;
        }

        // Replaces every Gamepad control getter (buttonSouth, leftStick, dpad, ...) and the DpadControl direction getters.
        // owner is the object the getter ran on (unused: there is one pad), name is the property name or "dpad.up" style key. Returns the cached control object.
        public static object GetControl(object owner, string name)
        {
            string key;
            if (!Aliases.TryGetValue(name, out key)) key = name;
            object control;
            if (!Controls.TryGetValue(key, out control))
            {
                control = CreateStub(ControlTypeName(key));
                Controls[key] = control;
                if (control != null) ControlKeys.Add(control, key);
            }
            return control;
        }

        // Applies the radial deadzone Unity's stick controls use: values inside the inner radius read zero, the rest is rescaled so the outer radius reads 1.
        // x and y are the raw stick axes in -1..1. Returns the processed vector.
        internal static Vector2 ApplyDeadzone(float x, float y)
        {
            float mag = (float)Math.Sqrt(x * x + y * y);
            if (mag < StickDeadzoneMin) return Vector2.zero;
            float scaled = Mathf.Clamp01((mag - StickDeadzoneMin) / (StickDeadzoneMax - StickDeadzoneMin));
            return new Vector2(x / mag * scaled, y / mag * scaled);
        }

        // Reads one control of the current pad as an object: float for buttons and triggers, Vector2 for sticks and the dpad.
        // key is the control key. Returns 0 / zero vector when no pad is connected.
        private static object ReadKey(string key)
        {
            Poll();
            if (_currentSlot < 0) return key == "leftStick" || key == "rightStick" || key == "dpad" ? (object)Vector2.zero : 0f;
            PadState g = Slots[_currentSlot].State;
            switch (key)
            {
                case "leftStick": return ApplyDeadzone(g.LeftX / ThumbMax, g.LeftY / ThumbMax);
                case "rightStick": return ApplyDeadzone(g.RightX / ThumbMax, g.RightY / ThumbMax);
                case "dpad":
                    return new Vector2(((g.Buttons & DpadRight) != 0 ? 1f : 0f) - ((g.Buttons & DpadLeft) != 0 ? 1f : 0f),
                                       ((g.Buttons & DpadUp) != 0 ? 1f : 0f) - ((g.Buttons & DpadDown) != 0 ? 1f : 0f));
                case "leftTrigger": return g.LeftTrigger / TriggerMax;
                case "rightTrigger": return g.RightTrigger / TriggerMax;
                case "buttonSouth": return (g.Buttons & ButtonA) != 0 ? 1f : 0f;
                case "buttonEast": return (g.Buttons & ButtonB) != 0 ? 1f : 0f;
                case "buttonWest": return (g.Buttons & ButtonX) != 0 ? 1f : 0f;
                case "buttonNorth": return (g.Buttons & ButtonY) != 0 ? 1f : 0f;
                case "leftShoulder": return (g.Buttons & LeftShoulder) != 0 ? 1f : 0f;
                case "rightShoulder": return (g.Buttons & RightShoulder) != 0 ? 1f : 0f;
                case "startButton": return (g.Buttons & StartButton) != 0 ? 1f : 0f;
                case "selectButton": return (g.Buttons & BackButton) != 0 ? 1f : 0f;
                case "leftStickButton": return (g.Buttons & LeftThumb) != 0 ? 1f : 0f;
                case "rightStickButton": return (g.Buttons & RightThumb) != 0 ? 1f : 0f;
                case "dpad.up": return (g.Buttons & DpadUp) != 0 ? 1f : 0f;
                case "dpad.down": return (g.Buttons & DpadDown) != 0 ? 1f : 0f;
                case "dpad.left": return (g.Buttons & DpadLeft) != 0 ? 1f : 0f;
                case "dpad.right": return (g.Buttons & DpadRight) != 0 ? 1f : 0f;
                default: return 0f;
            }
        }

        // Replaces InputControl<TValue>.ReadValue(): the current value of a control, as float or Vector2 to match TValue.
        // control is the control object the game called ReadValue on. Returns the default value when the control is unknown or TValue does not match.
        public static T ReadValue<T>(object control)
        {
            string key;
            if (control == null || !ControlKeys.TryGetValue(control, out key)) return default(T);
            object v = ReadKey(key);
            return v is T ? (T)v : default(T);
        }

        // Replaces ButtonControl.isPressed: whether a button is down, or a trigger is past its press point.
        // control is the ButtonControl the game asked about. Returns false for unknown controls or when no pad is connected.
        public static bool IsPressed(object control)
        {
            string key;
            if (control == null || !ControlKeys.TryGetValue(control, out key)) return false;
            object v = ReadKey(key);
            if (!(v is float)) return false;
            float f = (float)v;
            return (key == "leftTrigger" || key == "rightTrigger") ? f >= TriggerPressPoint : f > 0f;
        }
    }
}

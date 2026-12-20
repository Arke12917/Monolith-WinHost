using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace InputShimRuntime
{
    // Virtual mouse driven by the gamepad, for menus.
    // Why: the PC build has no touch screen and the game's controller support (CE client patches 65-68) covers combat only, so with just a pad nothing outside a fight
    // could be operated or rebound. While enabled, the left stick moves the Windows cursor, South (A / Cross) is the left mouse button, East (B / Circle) is Escape and the
    // right stick scrolls. The host Lua enables it outside combat and disables it in combat (InputShim.SetMenuMouse).
    // It sends real Windows mouse and keyboard events, so every menu behaves exactly as with a physical mouse, and it only acts while the game window is the foreground
    // window, so it can never move the cursor of whatever else the user is doing.
    internal static class MenuMouse
    {
        // How often (ms) the worker thread acts while enabled; 8 ms is about 125 Hz, smooth cursor motion independent of the game's frame rate.
        private const int TickMs = 8;

        // How often (ms) the worker thread wakes while disabled, only to notice it was enabled.
        private const int IdleMs = 40;

        // Cursor speed at full stick deflection, in window heights per second (1.0 crosses the window in about a second); the speed grows with the square of the deflection
        // so small pushes give fine control.
        private const float CursorWindowHeightsPerSecond = 1.0f;

        // Scroll speed at full right-stick deflection, in mouse wheel notches per second.
        private const float ScrollNotchesPerSecond = 8f;

        // Wheel movement of one notch, the value Windows defines (WHEEL_DELTA).
        private const int WheelDelta = 120;

        // Pad button that acts as the left mouse button, and the one that acts as Escape (XInput bits shared with HidPad).
        private const ushort ClickButton = InputShim.ButtonA;
        private const ushort BackButton = InputShim.ButtonB;

        // Full-scale value of the signed 16-bit thumbstick axes (maps to 1.0).
        private const float ThumbMax = 32767f;

        // SendInput record types.
        private const uint InputMouse = 0;
        private const uint InputKeyboard = 1;

        // Mouse event flags of MOUSEINPUT.dwFlags.
        private const uint MouseMove = 0x0001;
        private const uint MouseLeftDown = 0x0002;
        private const uint MouseLeftUp = 0x0004;
        private const uint MouseWheel = 0x0800;
        private const uint MouseVirtualDesk = 0x4000;
        private const uint MouseAbsolute = 0x8000;

        // Keyboard event flag of KEYBDINPUT.dwFlags for a key release, and the Escape key's virtual-key code and scan code.
        private const uint KeyUp = 0x0002;
        private const ushort VkEscape = 0x1B;
        private const ushort ScanEscape = 0x01;

        // GetSystemMetrics indices of the virtual desktop (all monitors together).
        private const int SmXVirtualScreen = 76;
        private const int SmYVirtualScreen = 77;
        private const int SmCxVirtualScreen = 78;
        private const int SmCyVirtualScreen = 79;

        // Range of the normalised absolute coordinates SendInput takes (0 to 65535 across the virtual desktop).
        private const int AbsoluteRange = 65535;

        // MOUSEINPUT from winuser.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        // KEYBDINPUT from winuser.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct KeybdInput
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        // The union inside INPUT: mouse and keyboard records overlap.
        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MouseInput mi;
            [FieldOffset(0)] public KeybdInput ki;
        }

        // INPUT from winuser.h: a record type plus the matching union member.
        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public uint type;
            public InputUnion u;
        }

        // POINT from windef.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int x;
            public int y;
        }

        // RECT from windef.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref Point point);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();

        // True while the virtual mouse should act; written by the game thread, read by the worker thread.
        private static volatile bool _enabled;

        // The worker thread, created the first time the virtual mouse is enabled.
        private static Thread _thread;

        // Guards creation of the worker thread.
        private static readonly object Gate = new object();

        // Turns the virtual mouse on or off. Called from the game's Lua through InputShim.SetMenuMouse.
        // on is true to enable it (menus), false to disable it (combat). Disabling releases anything the virtual mouse is holding down.
        public static void SetEnabled(bool on)
        {
            _enabled = on;
            if (!on) return;
            lock (Gate)
            {
                if (_thread != null) return;
                _thread = new Thread(Loop) { IsBackground = true, Name = "InputShim.MenuMouse" };
                _thread.Start();
            }
        }

        // Worker thread body: moves the cursor, clicks, scrolls and presses Escape from the current pad state until the process ends.
        private static void Loop()
        {
            bool clickDown = false;
            bool backDown = false;
            float accX = 0f, accY = 0f, accScroll = 0f;
            long last = Stopwatch.GetTimestamp();
            while (true)
            {
                Thread.Sleep(_enabled ? TickMs : IdleMs);
                long nowTicks = Stopwatch.GetTimestamp();
                float dt = (float)(nowTicks - last) / Stopwatch.Frequency;
                last = nowTicks;
                PadState s;
                Rect client;
                long nowMs = nowTicks * 1000 / Stopwatch.Frequency;
                if (!_enabled || !InputShim.TrySnapshot(out s, nowMs) || !GameIsForeground(out client))
                {
                    Release(ref clickDown, ref backDown);
                    accX = accY = accScroll = 0f;
                    continue;
                }
                try
                {
                    Vector2 ls = InputShim.ApplyDeadzone(s.LeftX / ThumbMax, s.LeftY / ThumbMax);
                    float mag = ls.magnitude;
                    if (mag > 0f)
                    {
                        float speed = (client.bottom - client.top) * CursorWindowHeightsPerSecond * mag;
                        accX += ls.x * speed * dt;
                        accY -= ls.y * speed * dt;
                        int ix = (int)accX, iy = (int)accY;
                        accX -= ix;
                        accY -= iy;
                        if (ix != 0 || iy != 0) MoveCursorBy(ix, iy, client);
                    }
                    Vector2 rs = InputShim.ApplyDeadzone(s.RightX / ThumbMax, s.RightY / ThumbMax);
                    accScroll += rs.y * ScrollNotchesPerSecond * dt;
                    int notches = (int)accScroll;
                    if (notches != 0)
                    {
                        accScroll -= notches;
                        SendMouse(MouseWheel, 0, 0, (uint)(notches * WheelDelta));
                    }
                    bool wantClick = (s.Buttons & ClickButton) != 0;
                    if (wantClick != clickDown)
                    {
                        SendMouse(wantClick ? MouseLeftDown : MouseLeftUp, 0, 0, 0);
                        clickDown = wantClick;
                    }
                    bool wantBack = (s.Buttons & BackButton) != 0;
                    if (wantBack != backDown)
                    {
                        SendEscape(wantBack);
                        backDown = wantBack;
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        // Releases the mouse button and Escape if the virtual mouse is holding them, so nothing stays pressed when it is switched off or the window loses focus.
        // clickDown and backDown are the held flags, cleared here.
        private static void Release(ref bool clickDown, ref bool backDown)
        {
            if (clickDown) { SendMouse(MouseLeftUp, 0, 0, 0); clickDown = false; }
            if (backDown) { SendEscape(false); backDown = false; }
        }

        // Checks that the game window is the foreground window and returns its client area in screen coordinates.
        // client receives the client rectangle. Returns false when another window has focus or the size is unknown.
        private static bool GameIsForeground(out Rect client)
        {
            client = default(Rect);
            IntPtr window = GetForegroundWindow();
            if (window == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(window, out pid);
            if (pid != GetCurrentProcessId()) return false;
            Rect r;
            if (!GetClientRect(window, out r) || r.right <= 0 || r.bottom <= 0) return false;
            var origin = new Point { x = 0, y = 0 };
            ClientToScreen(window, ref origin);
            client = new Rect { left = origin.x, top = origin.y, right = origin.x + r.right, bottom = origin.y + r.bottom };
            return true;
        }

        // Moves the cursor by a whole number of pixels, kept inside the game window.
        // dx and dy are the pixel offsets, client the window's client area in screen coordinates.
        private static void MoveCursorBy(int dx, int dy, Rect client)
        {
            Point p;
            if (!GetCursorPos(out p)) return;
            int x = Math.Max(client.left, Math.Min(client.right - 1, p.x + dx));
            int y = Math.Max(client.top, Math.Min(client.bottom - 1, p.y + dy));
            int vx = GetSystemMetrics(SmXVirtualScreen), vy = GetSystemMetrics(SmYVirtualScreen);
            int vw = GetSystemMetrics(SmCxVirtualScreen), vh = GetSystemMetrics(SmCyVirtualScreen);
            if (vw < 2 || vh < 2) return;
            int nx = (int)((long)(x - vx) * AbsoluteRange / (vw - 1));
            int ny = (int)((long)(y - vy) * AbsoluteRange / (vh - 1));
            SendMouse(MouseMove | MouseAbsolute | MouseVirtualDesk, nx, ny, 0);
        }

        // Sends one mouse event.
        // flags are the MOUSEEVENTF_ flags, dx and dy the position (absolute moves only), data the wheel amount (wheel events only).
        private static void SendMouse(uint flags, int dx, int dy, uint data)
        {
            var input = new Input { type = InputMouse };
            input.u.mi = new MouseInput { dx = dx, dy = dy, mouseData = data, dwFlags = flags };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(Input)));
        }

        // Sends an Escape key press or release.
        // down is true for the press, false for the release.
        private static void SendEscape(bool down)
        {
            var input = new Input { type = InputKeyboard };
            input.u.ki = new KeybdInput { wVk = VkEscape, wScan = ScanEscape, dwFlags = down ? 0u : KeyUp };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(Input)));
        }
    }
}

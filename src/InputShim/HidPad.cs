using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace InputShimRuntime
{
    // Direct HID reader for Sony DualSense pads (DualSense and DualSense Edge).
    // Why: Windows exposes these pads as plain HID devices, not XInput, so the XInput source never sees them. This opens the pad's HID interface, reads its input reports
    // on a background thread and converts them to the shared PadState (XInput button layout), which InputShim presents as a Gamepad.
    // Only reads: nothing is ever written to the pad (no lightbar, rumble or mode switch), so other programs using the pad are not disturbed.
    internal static class HidPad
    {
        // Sony's USB vendor id.
        private const ushort SonyVendorId = 0x054C;

        // USB product ids of the supported pads: DualSense and DualSense Edge.
        private const ushort DualSensePid = 0x0CE6;
        private const ushort DualSenseEdgePid = 0x0DF2;

        // HID usage page and usage of a gamepad (Generic Desktop / Game Pad), used to pick the right interface among the pad's several HID collections.
        private const ushort GenericDesktopPage = 0x01;
        private const ushort GamepadUsage = 0x05;

        // How long (ms) to wait between searches for a pad while none is open.
        private const long RescanMs = 1000;

        // Report id of the standard input report (USB, and Bluetooth before the pad is switched to its full report).
        private const byte ReportStandard = 0x01;

        // Report id of the full Bluetooth input report.
        private const byte ReportBluetoothFull = 0x31;

        // Input report length (bytes, including the report id) of the USB interface. The Bluetooth interface reports a longer one (78), which is how the two are told apart.
        private const int UsbInputLength = 64;

        // Upper bound accepted for an input report length, so a bad descriptor cannot cause a huge allocation.
        private const int MaxInputLength = 4096;

        // DualSense dpad is a hat switch in the low nibble of the first button byte: 0 = up, 1 = up-right, ... 7 = up-left, 8 = released.
        private const byte HatMask = 0x0F;

        // Face buttons in the first button byte (high nibble).
        private const byte FaceSquare = 0x10;
        private const byte FaceCross = 0x20;
        private const byte FaceCircle = 0x40;
        private const byte FaceTriangle = 0x80;

        // Buttons in the second button byte.
        private const byte BtnL1 = 0x01;
        private const byte BtnR1 = 0x02;
        private const byte BtnCreate = 0x10;
        private const byte BtnOptions = 0x20;
        private const byte BtnL3 = 0x40;
        private const byte BtnR3 = 0x80;

        // Centre value of an 8-bit stick axis and the range either side of it.
        private const int StickCentre = 128;
        private const int StickRange = 127;

        // Full-scale value of a signed 16-bit axis, the form PadState uses.
        private const int ThumbMax = 32767;

        // SetupAPI flags: only devices that are present, and interfaces rather than device nodes.
        private const int DigcfPresentDeviceInterface = 0x12;

        // CreateFile access and share flags.
        private const uint GenericRead = 0x80000000;
        private const uint ShareReadWrite = 3;
        private const uint OpenExisting = 3;

        // SP_DEVICE_INTERFACE_DATA from setupapi.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInterfaceData
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        // HIDD_ATTRIBUTES from hidsdi.h.
        [StructLayout(LayoutKind.Sequential)]
        private struct HiddAttributes
        {
            public int Size;
            public ushort VendorId;
            public ushort ProductId;
            public ushort VersionNumber;
        }

        // HIDP_CAPS from hidpi.h (only the leading fields are used; the rest is padding to the real size).
        [StructLayout(LayoutKind.Sequential)]
        private struct HidpCaps
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")] private static extern void HidD_GetHidGuid(out Guid hidGuid);
        [DllImport("hid.dll")] private static extern bool HidD_GetAttributes(SafeFileHandle handle, ref HiddAttributes attributes);
        [DllImport("hid.dll")] private static extern bool HidD_GetPreparsedData(SafeFileHandle handle, out IntPtr preparsedData);
        [DllImport("hid.dll")] private static extern bool HidD_FreePreparsedData(IntPtr preparsedData);
        [DllImport("hid.dll")] private static extern int HidP_GetCaps(IntPtr preparsedData, out HidpCaps capabilities);
        [DllImport("setupapi.dll")] private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll")] private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr deviceInfo, ref Guid interfaceClass, int index, ref DeviceInterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref DeviceInterfaceData data, IntPtr detail, int size, out int required, IntPtr deviceInfo);
        [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool ReadFile(SafeFileHandle handle, byte[] buffer, int count, out int read, IntPtr overlapped);

        // Guards the shared state below, which the reader thread writes and the game thread reads.
        private static readonly object Gate = new object();

        // Latest parsed pad state; valid while _connected is true.
        private static PadState _state;

        // True while a pad is open and delivering reports.
        private static bool _connected;

        // True while the reader thread is alive (a pad is open); prevents opening a second reader.
        private static bool _running;

        // Time (ms) before which the next search for a pad should not start.
        private static long _nextScanMs;

        // Change counter stamped into _state.Packet, increased whenever the parsed state differs from the previous report.
        private static uint _packet;

        // Returns the current state of the DualSense pad if one is connected, starting a search for one at most once per second while none is.
        // nowMs is the current time in ms, state receives the pad state. Returns true while a pad is connected.
        public static bool TryGet(long nowMs, out PadState state)
        {
            bool start;
            lock (Gate)
            {
                if (_connected) { state = _state; return true; }
                start = !_running && nowMs >= _nextScanMs;
                if (start) _nextScanMs = nowMs + RescanMs;
            }
            if (start) TryOpen();
            lock (Gate) { state = _state; return _connected; }
        }

        // Looks for a supported pad and, if one opens, starts the thread that reads its reports.
        private static void TryOpen()
        {
            try
            {
                int inputLength;
                SafeFileHandle handle = FindPad(out inputLength);
                if (handle == null) return;
                lock (Gate) { _running = true; }
                var thread = new Thread(() => ReadLoop(handle, inputLength)) { IsBackground = true, Name = "InputShim.HidPad" };
                thread.Start();
            }
            catch (Exception)
            {
                lock (Gate) { _running = false; }
            }
        }

        // Enumerates HID interfaces and opens the first supported DualSense gamepad interface for reading.
        // inputLength receives that interface's input report length. Returns the open handle, or null if no supported pad is present.
        private static SafeFileHandle FindPad(out int inputLength)
        {
            inputLength = 0;
            Guid hidGuid;
            HidD_GetHidGuid(out hidGuid);
            IntPtr set = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DigcfPresentDeviceInterface);
            if (set == IntPtr.Zero || set == new IntPtr(-1)) return null;
            try
            {
                for (int i = 0; ; i++)
                {
                    var data = new DeviceInterfaceData { cbSize = Marshal.SizeOf(typeof(DeviceInterfaceData)) };
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hidGuid, i, ref data)) break;
                    string path = GetPath(set, ref data);
                    if (path == null) continue;
                    int length;
                    if (!IsSupportedPad(path, out length)) continue;
                    SafeFileHandle read = CreateFile(path, GenericRead, ShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
                    if (read.IsInvalid) { read.Dispose(); continue; }
                    inputLength = length;
                    return read;
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }
            return null;
        }

        // Reads the device path of one enumerated HID interface.
        // set and data identify the interface. Returns its path, or null on failure.
        private static string GetPath(IntPtr set, ref DeviceInterfaceData data)
        {
            int required;
            SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out required, IntPtr.Zero);
            if (required <= 0) return null;
            IntPtr buffer = Marshal.AllocHGlobal(required);
            try
            {
                // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W is 8 in a 64-bit process and 6 in a 32-bit one; the device path starts 4 bytes in.
                Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
                if (!SetupDiGetDeviceInterfaceDetail(set, ref data, buffer, required, out required, IntPtr.Zero)) return null;
                return Marshal.PtrToStringUni(new IntPtr(buffer.ToInt64() + 4));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        // Checks whether a HID interface is the gamepad interface of a supported Sony pad.
        // path is the interface path, inputLength receives its input report length. Returns true for a DualSense / DualSense Edge gamepad collection.
        private static bool IsSupportedPad(string path, out int inputLength)
        {
            inputLength = 0;
            using (SafeFileHandle query = CreateFile(path, 0, ShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero))
            {
                if (query.IsInvalid) return false;
                var attributes = new HiddAttributes { Size = Marshal.SizeOf(typeof(HiddAttributes)) };
                if (!HidD_GetAttributes(query, ref attributes)) return false;
                if (attributes.VendorId != SonyVendorId) return false;
                if (attributes.ProductId != DualSensePid && attributes.ProductId != DualSenseEdgePid) return false;
                IntPtr preparsed;
                if (!HidD_GetPreparsedData(query, out preparsed)) return false;
                try
                {
                    HidpCaps caps;
                    HidP_GetCaps(preparsed, out caps);
                    if (caps.UsagePage != GenericDesktopPage || caps.Usage != GamepadUsage) return false;
                    if (caps.InputReportByteLength == 0 || caps.InputReportByteLength > MaxInputLength) return false;
                    inputLength = caps.InputReportByteLength;
                    return true;
                }
                finally
                {
                    HidD_FreePreparsedData(preparsed);
                }
            }
        }

        // Reader thread body: reads input reports until the pad disappears, then marks the pad disconnected.
        // handle is the open HID interface, inputLength its input report length (the read buffer size).
        private static void ReadLoop(SafeFileHandle handle, int inputLength)
        {
            try
            {
                var buffer = new byte[inputLength];
                while (true)
                {
                    int read;
                    if (!ReadFile(handle, buffer, buffer.Length, out read, IntPtr.Zero) || read <= 0) break;
                    Parse(buffer, read, inputLength);
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                handle.Dispose();
                lock (Gate) { _connected = false; _running = false; }
            }
        }

        // Converts one 8-bit stick axis (0-255, centre 128) to the signed 16-bit form PadState uses.
        // value is the raw axis byte, invert flips the direction (HID reports Y with down positive, PadState uses up positive).
        private static short Axis(byte value, bool invert)
        {
            int v = (value - StickCentre) * ThumbMax / StickRange;
            if (v > ThumbMax) v = ThumbMax;
            if (v < -ThumbMax) v = -ThumbMax;
            return (short)(invert ? -v : v);
        }

        // Converts the dpad hat nibble to XInput dpad button bits.
        // hat is the 4-bit hat value (0-7 clockwise from up, 8 or more = released). Returns the matching DpadUp/Down/Left/Right bits.
        private static ushort HatToButtons(int hat)
        {
            switch (hat)
            {
                case 0: return InputShim.DpadUp;
                case 1: return (ushort)(InputShim.DpadUp | InputShim.DpadRight);
                case 2: return InputShim.DpadRight;
                case 3: return (ushort)(InputShim.DpadDown | InputShim.DpadRight);
                case 4: return InputShim.DpadDown;
                case 5: return (ushort)(InputShim.DpadDown | InputShim.DpadLeft);
                case 6: return InputShim.DpadLeft;
                case 7: return (ushort)(InputShim.DpadUp | InputShim.DpadLeft);
                default: return 0;
            }
        }

        // Parses one input report into the shared state.
        // report is the raw report (report id first), length the bytes actually read, inputLength the interface's report length (64 = USB).
        // Three layouts are handled: the 64-byte USB report, the full Bluetooth report (id 0x31, same fields one byte later) and the short Bluetooth report (id 0x01).
        // Offsets follow Sony's DualSense report layout as documented by the Linux hid-playstation driver and were checked against this pad's USB reports.
        private static void Parse(byte[] report, int length, int inputLength)
        {
            byte id = report[0];
            int lx, ly, rx, ry, l2, r2, b0, b1;
            if (id == ReportStandard && inputLength == UsbInputLength && length >= 10)
            {
                lx = report[1]; ly = report[2]; rx = report[3]; ry = report[4]; l2 = report[5]; r2 = report[6]; b0 = report[8]; b1 = report[9];
            }
            else if (id == ReportBluetoothFull && length >= 11)
            {
                lx = report[2]; ly = report[3]; rx = report[4]; ry = report[5]; l2 = report[6]; r2 = report[7]; b0 = report[9]; b1 = report[10];
            }
            else if (id == ReportStandard && length >= 10)
            {
                lx = report[1]; ly = report[2]; rx = report[3]; ry = report[4]; b0 = report[5]; b1 = report[6]; l2 = report[8]; r2 = report[9];
            }
            else
            {
                return;
            }
            ushort buttons = HatToButtons(b0 & HatMask);
            if ((b0 & FaceSquare) != 0) buttons |= InputShim.ButtonX;
            if ((b0 & FaceCross) != 0) buttons |= InputShim.ButtonA;
            if ((b0 & FaceCircle) != 0) buttons |= InputShim.ButtonB;
            if ((b0 & FaceTriangle) != 0) buttons |= InputShim.ButtonY;
            if ((b1 & BtnL1) != 0) buttons |= InputShim.LeftShoulder;
            if ((b1 & BtnR1) != 0) buttons |= InputShim.RightShoulder;
            if ((b1 & BtnCreate) != 0) buttons |= InputShim.BackButton;
            if ((b1 & BtnOptions) != 0) buttons |= InputShim.StartButton;
            if ((b1 & BtnL3) != 0) buttons |= InputShim.LeftThumb;
            if ((b1 & BtnR3) != 0) buttons |= InputShim.RightThumb;
            var next = new PadState
            {
                Buttons = buttons,
                LeftTrigger = (byte)l2,
                RightTrigger = (byte)r2,
                LeftX = Axis((byte)lx, false),
                LeftY = Axis((byte)ly, true),
                RightX = Axis((byte)rx, false),
                RightY = Axis((byte)ry, true)
            };
            lock (Gate)
            {
                PadState old = _state;
                bool changed = !_connected || old.Buttons != next.Buttons || old.LeftTrigger != next.LeftTrigger || old.RightTrigger != next.RightTrigger
                    || old.LeftX != next.LeftX || old.LeftY != next.LeftY || old.RightX != next.RightX || old.RightY != next.RightY;
                if (changed) _packet++;
                next.Packet = _packet;
                _state = next;
                _connected = true;
            }
        }
    }
}

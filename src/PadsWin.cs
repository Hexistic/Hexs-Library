// Asks Windows which controllers are connected. The Linux side of this is linux/Pads.cs.
#if !LINUX
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace HexsLibrary
{
    public static class PadOs
    {
        [StructLayout(LayoutKind.Sequential)] struct Face { public int size; public Guid kind; public int flags; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct Ids { public int size; public ushort vid, pid, version; }
        [StructLayout(LayoutKind.Sequential)] struct Caps { public ushort usage, page, input, output, feature; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] rest; }
        [StructLayout(LayoutKind.Sequential)] struct Cell { public byte type, level; }

        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Ids a);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, out Caps c);
        [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] text, int size);
        [DllImport("hid.dll")] static extern bool HidD_GetManufacturerString(SafeFileHandle h, byte[] text, int size);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, string name, IntPtr window, int flags);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid g, int i, ref Face f);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref Face f, IntPtr detail, int size, out int needed, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string name, uint access, int share, IntPtr security, int how, int flags, IntPtr template);
        [DllImport("xinput1_4.dll")] static extern int XInputGetBatteryInformation(int user, byte what, out Cell c);

        static IEnumerable<string> Paths()
        {
            Guid g; HidD_GetHidGuid(out g);
            IntPtr set = SetupDiGetClassDevs(ref g, null, IntPtr.Zero, 0x12); // connected ones only
            if (set == new IntPtr(-1)) yield break;
            try
            {
                var f = new Face { size = Marshal.SizeOf(typeof(Face)) };
                for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref f); i++)
                {
                    int need; SetupDiGetDeviceInterfaceDetail(set, ref f, IntPtr.Zero, 0, out need, IntPtr.Zero);
                    if (need < 8) continue;
                    IntPtr m = Marshal.AllocHGlobal(need); string path = null;
                    try { Marshal.WriteInt32(m, IntPtr.Size == 8 ? 8 : 6); if (SetupDiGetDeviceInterfaceDetail(set, ref f, m, need, out need, IntPtr.Zero)) path = Marshal.PtrToStringUni(new IntPtr(m.ToInt64() + 4)); }
                    finally { Marshal.FreeHGlobal(m); }
                    if (path != null) yield return path;
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }

        static string Words(byte[] b) { string s = Encoding.Unicode.GetString(b); int i = s.IndexOf('\0'); return i < 0 ? s : s.Substring(0, i); }

        /// How it is connected, from the name Windows gives it: Bluetooth devices carry the number of the Bluetooth service there.
        public static string LinkOf(string path)
        {
            path = path.ToLowerInvariant();
            return path.Contains("{00001124-0000-1000-8000-00805f9b34fb}") || path.Contains("{00001812-0000-1000-8000-00805f9b34fb}") ? "bluetooth" : path.Contains("#vid_") ? "usb" : "";
        }

        public static List<Pad> Read()
        {
            var l = new List<Pad>();
            foreach (var path in Paths())
                using (var h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) // without asking to read or write, so nothing is held up
                {
                    if (h.IsInvalid) continue;
                    var ids = new Ids { size = Marshal.SizeOf(typeof(Ids)) };
                    IntPtr data; Caps c;
                    if (!HidD_GetAttributes(h, ref ids) || !HidD_GetPreparsedData(h, out data)) continue;
                    try { if (HidP_GetCaps(data, out c) != 0x110000) continue; } finally { HidD_FreePreparsedData(data); }
                    if (c.page != 1 || c.usage != 4 && c.usage != 5) continue; // joysticks and gamepads
                    var name = new byte[254]; var maker = new byte[254];
                    HidD_GetProductString(h, name, name.Length); HidD_GetManufacturerString(h, maker, maker.Length);
                    var p = Pad.Of(ids.vid, ids.pid, Words(name), Words(maker));
                    p.path = path; p.link = LinkOf(path);
                    if (p.kind == "dualsense" || p.kind == "edge") { p.fx = p.link == "usb" && c.output == DualSense.Size; Ask(p, c.input); }
                    l.Add(p);
                }
            Boxes(l.Where(p => p.kind == "xbox").ToList());
            return l;
        }

        static readonly Dictionary<string, KeyValuePair<DateTime, int>> asked = new Dictionary<string, KeyValuePair<DateTime, int>>(); // percent, and 1000 more while charging
        /// Listens to one of its reports, which it sends all the time. Nothing is sent to it.
        static void Ask(Pad p, int size)
        {
            KeyValuePair<DateTime, int> was;
            if (!asked.TryGetValue(p.path, out was) || (DateTime.UtcNow - was.Key).TotalSeconds > 45)
            {
                int percent = -1; bool charging = false;
                using (var h = CreateFile(p.path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
                    if (!h.IsInvalid && size > 0)
                        try
                        {
                            using (var s = new FileStream(h, FileAccess.Read, size, true))
                            {
                                var b = new byte[size]; var r = s.BeginRead(b, 0, size, null, null);
                                if (r.AsyncWaitHandle.WaitOne(300)) DualSense.Battery(b, s.EndRead(r), out percent, out charging);
                            }
                        }
                        catch (IOException) { } // it was just unplugged
                        catch (OperationCanceledException) { }
                asked[p.path] = was = new KeyValuePair<DateTime, int>(DateTime.UtcNow, percent < 0 ? -1 : percent + (charging ? 1000 : 0));
            }
            if (was.Value >= 0) { p.battery = was.Value % 1000; p.charging = was.Value >= 1000; }
        }

        /// Xbox controllers tell their battery through XInput, which counts them its own way. With more than one, that is only used when all of them say the same.
        static void Boxes(List<Pad> l)
        {
            if (l.Count == 0) return;
            var cells = new List<Cell>();
            try { for (int i = 0; i < 4; i++) { Cell c; if (XInputGetBatteryInformation(i, 0, out c) == 0) cells.Add(c); } }
            catch (DllNotFoundException) { return; }
            catch (EntryPointNotFoundException) { return; }
            if (cells.Count != l.Count || cells.Select(c => c.type * 256 + c.level).Distinct().Count() != 1) { foreach (var p in l.Where(p => p.link == "usb")) p.link = ""; return; }
            foreach (var p in l)
            {
                if (cells[0].type == 2 || cells[0].type == 3) { if (p.link == "usb") p.link = "wireless"; p.level = new[] { "empty", "low", "medium", "full" }[Math.Min(3, (int)cells[0].level)]; } // batteries, so its cable isn't what connects it
                else if (cells[0].type != 1 && p.link == "usb") p.link = "";
            }
        }

        public static bool Send(Pad p, byte[] message)
        {
            if (!p.fx) return false;
            using (var h = CreateFile(p.path, 0x40000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
            {
                if (h.IsInvalid) return false;
                try
                {
                    using (var s = new FileStream(h, FileAccess.Write, message.Length, true))
                    {
                        var r = s.BeginWrite(message, 0, message.Length, null, null);
                        if (!r.AsyncWaitHandle.WaitOne(300)) return false;
                        s.EndWrite(r); return true;
                    }
                }
                catch (IOException) { return false; }
                catch (OperationCanceledException) { return false; }
            }
        }

        public static void Bluetooth() { Process.Start("ms-settings:bluetooth"); }

        // ---------- back to the library after a game ----------

        delegate bool Each(IntPtr w, IntPtr x);
        [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr x);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr w, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr w, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr w, int how);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);

        static string Said(Func<IntPtr, StringBuilder, int, int> f, IntPtr w) { var s = new StringBuilder(300); f(w, s, 300); return s.ToString(); }
        /// Puts the library's window in front again, but only when nothing else has taken that place: the desktop, or what is left of the game.
        public static bool ComeBack(int game)
        {
            for (int i = 0; i < 8; i++)
            {
                IntPtr mine = IntPtr.Zero, now = GetForegroundWindow();
                EnumWindows((w, x) => { if (IsWindowVisible(w) && Said(GetClassName, w).StartsWith("Chrome_WidgetWin") && Said(GetWindowText, w).EndsWith("- Hex's Library")) { mine = w; return false; } return true; }, IntPtr.Zero);
                if (mine == IntPtr.Zero || mine == now) return mine != IntPtr.Zero;
                int pid = 0; if (now != IntPtr.Zero) GetWindowThreadProcessId(now, out pid);
                string kind = now == IntPtr.Zero ? "" : Said(GetClassName, now);
                if (now != IntPtr.Zero && pid != game && !new[] { "Progman", "WorkerW", "Shell_TrayWnd" }.Contains(kind)) return false;
                if (IsIconic(mine)) ShowWindow(mine, 9);
                SetForegroundWindow(mine);
                Thread.Sleep(250);
            }
            return false;
        }
    }
}
#endif

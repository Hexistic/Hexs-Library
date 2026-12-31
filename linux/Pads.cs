// Asks Linux which controllers are connected. The Windows side of this is src/PadsWin.cs. Only what the kernel shows to everybody is read.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    public static class PadOs
    {
        public static List<Pad> Read() { return File.Exists("/proc/bus/input/devices") ? From(File.ReadAllText("/proc/bus/input/devices"), "/sys/class/power_supply") : new List<Pad>(); }

        /// The list has a block for every device: numbers on the line with I, the name on N, what it can be read through on H, its own address on U.
        public static List<Pad> From(string text, string power)
        {
            var l = new List<Pad>();
            foreach (var block in Regex.Split(text, @"\n\s*\n"))
            {
                var ids = Regex.Match(block, @"^I: Bus=([0-9a-f]{4}) Vendor=([0-9a-f]{4}) Product=([0-9a-f]{4})", RegexOptions.Multiline);
                if (!ids.Success || !Regex.IsMatch(block, @"^H: Handlers=.*\bjs\d", RegexOptions.Multiline)) continue;
                string name = Regex.Match(block, "^N: Name=\"(.*)\"", RegexOptions.Multiline).Groups[1].Value, own = Regex.Match(block, @"^U: Uniq=([0-9a-fA-F:]+)", RegexOptions.Multiline).Groups[1].Value.ToLowerInvariant();
                if (Regex.IsMatch(name, "Motion Sensors|Touchpad|Headset")) continue;
                var p = Pad.Of(Convert.ToInt32(ids.Groups[2].Value, 16), Convert.ToInt32(ids.Groups[3].Value, 16), name, "");
                p.link = ids.Groups[1].Value == "0005" ? "bluetooth" : ids.Groups[1].Value == "0003" ? "usb" : "";
                if (own != "" && Directory.Exists(power)) try { Battery(p, Directory.GetDirectories(power).FirstOrDefault(d => Path.GetFileName(d).ToLowerInvariant().Contains(own))); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                l.Add(p);
            }
            return l;
        }
        static void Battery(Pad p, string dir)
        {
            if (dir == null) return;
            int n;
            string full = Path.Combine(dir, "capacity"), level = Path.Combine(dir, "capacity_level"), how = Path.Combine(dir, "status");
            if (File.Exists(full) && int.TryParse(File.ReadAllText(full).Trim(), out n) && n >= 0 && n <= 100) p.battery = n;
            else if (File.Exists(level)) switch (File.ReadAllText(level).Trim()) { case "Critical": p.level = "empty"; break; case "Low": p.level = "low"; break; case "Normal": p.level = "medium"; break; case "High": case "Full": p.level = "full"; break; }
            p.charging = File.Exists(how) && File.ReadAllText(how).Trim() == "Charging";
        }

        public static bool Send(Pad p, byte[] message) { return false; }  // lights and triggers belong to the system here
        public static void Bluetooth() { }
        public static bool ComeBack(int game) { return false; }           // the desktop decides which window comes next
    }
}

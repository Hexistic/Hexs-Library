// Controllers and Big Screen Mode: what a profile chose for them, and what the system can tell about the controllers that are connected.
// The buttons themselves are read by the window (ui/pads.js). This side only knows what a browser doesn't: how a controller is connected,
// who made it and how full it is, and the light and triggers of a DualSense.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace HexsLibrary
{
    public class PadMap { public string id = "", name = ""; public Dictionary<string, int> map = new Dictionary<string, int>(); } // only the buttons that aren't the usual ones

    /// What a profile chose for controllers.
    public class PadSet
    {
        public bool auto = true, taken;                  // listen to any controller; the buttons chosen before there were layouts were taken over
        public string pref = "", prefName = "";          // the one to listen to, as "054c:0ce6"
        public string sens = "", speed = "", light = "", trig = ""; // "" is the usual one everywhere
        public int buzz;                                 // 0 none, 1 light, 2 strong
        public List<string> skip = new List<string>();   // controllers that aren't listened to
        public List<PadMap> maps = new List<PadMap>();   // button layouts of one's own
        public Dictionary<string, string> use = new Dictionary<string, string>(); // which layout each make of controller has

        public static readonly string[] Makes = { "ps", "xbox", "nin" };
        public static bool Key(string s) { return Regex.IsMatch(s ?? "", @"^[0-9a-f]{4}:[0-9a-f]{4}\z"); }
        public static Dictionary<string, int> Buttons(IEnumerable<KeyValuePair<string, int>> m)
        {
            var taken = new HashSet<int>(); var r = new Dictionary<string, int>();
            foreach (var p in m) if (Hand.Does.Contains(p.Key) && p.Value >= 0 && p.Value < 32 && taken.Add(p.Value)) r[p.Key] = p.Value;
            return r;
        }
        public static PadSet Clean(PadSet s, Hand h)
        {
            s = s ?? new PadSet();
            s.pref = Key(s.pref) ? s.pref : ""; s.prefName = s.prefName ?? ""; s.sens = s.sens ?? ""; s.speed = s.speed ?? ""; s.light = s.light ?? ""; s.trig = s.trig ?? "";
            s.buzz = Math.Max(0, Math.Min(2, s.buzz));
            s.skip = (s.skip ?? new List<string>()).Where(Key).Distinct().ToList();
            s.maps = (s.maps ?? new List<PadMap>()).Where(m => m != null && !string.IsNullOrEmpty(m.id) && !string.IsNullOrEmpty(m.name)).GroupBy(m => m.id).Select(g => g.First()).ToList();
            foreach (var m in s.maps) m.map = Buttons(m.map ?? new Dictionary<string, int>());
            if (!s.taken)
            {
                s.taken = true;
                if (h.map.Count > 0 && s.maps.Count == 0) { s.maps.Add(new PadMap { id = "mine", name = "My buttons", map = Buttons(h.map) }); foreach (var k in Makes) (s.use = s.use ?? new Dictionary<string, string>())[k] = "mine"; }
            }
            s.use = (s.use ?? new Dictionary<string, string>()).Where(p => Makes.Contains(p.Key) && s.maps.Any(m => m.id == p.Value)).ToDictionary(p => p.Key, p => p.Value);
            return s;
        }
    }

    /// What a profile chose for Big Screen Mode. The mode itself lives in the window (ui/big.js).
    public class Big
    {
        public bool start, full = true;          // open in it; fill the screen
        public int scale = 100, text = 100, edge = 3; // sizes in percent; how much is kept free at the edges of the screen
        public string move = "", back = "";      // "", "less" or "off"; "" for the game's own picture, "scene" for the usual background, "plain"
        public static Big Clean(Big b)
        {
            b = b ?? new Big();
            b.scale = Math.Max(80, Math.Min(130, b.scale)); b.text = Math.Max(90, Math.Min(140, b.text)); b.edge = Math.Max(0, Math.Min(8, b.edge));
            b.move = b.move ?? ""; b.back = b.back ?? "";
            return b;
        }
    }

    /// One controller, as the system sees it.
    public class Pad
    {
        public string key = "", name = "", maker = "", kind = "other", link = "", level = ""; // link: usb, bluetooth, wireless or "" when that can't be told
        public int battery = -1;                 // in percent, when it says so; level is for those that only know full, medium or low
        public bool charging, fx;                // fx: its light, triggers and motors can be set from here
        internal string path = "";

        public static string KindOf(int vid, int pid, string name)
        {
            if (vid == 0x054c) return pid == 0x0ce6 ? "dualsense" : pid == 0x0df2 ? "edge" : pid == 0x05c4 || pid == 0x09cc || pid == 0x0ba0 ? "dualshock" : "playstation";
            if (vid == 0x045e || Regex.IsMatch(name, @"\bx-?box\b", RegexOptions.IgnoreCase)) return "xbox";
            return vid == 0x057e ? "nintendo" : "other";
        }
        static readonly Dictionary<string, string> Known = new Dictionary<string, string> { { "dualsense", "DualSense Wireless Controller" }, { "edge", "DualSense Edge Wireless Controller" }, { "dualshock", "DualShock 4" } };
        static readonly Dictionary<int, string> Makers = new Dictionary<int, string> { { 0x054c, "Sony Interactive Entertainment" }, { 0x045e, "Microsoft" }, { 0x057e, "Nintendo" }, { 0x2dc8, "8BitDo" }, { 0x28de, "Valve" }, { 0x046d, "Logitech" }, { 0x0f0d, "Hori" }, { 0x1532, "Razer" }, { 0x0e6f, "PDP" }, { 0x20d6, "PowerA" } };
        public static Pad Of(int vid, int pid, string name, string maker)
        {
            name = Regex.Replace(name ?? "", @"[\x00-\x1f]", "").Trim(); maker = Regex.Replace(maker ?? "", @"[\x00-\x1f]", "").Trim();
            var p = new Pad { key = vid.ToString("x4") + ":" + pid.ToString("x4"), kind = KindOf(vid, pid, name) };
            string v;
            p.name = Known.TryGetValue(p.kind, out v) ? v : p.kind == "xbox" && (name == "" || Regex.IsMatch(name, "HID-compliant|^Controller", RegexOptions.IgnoreCase)) ? "Xbox Wireless Controller" : name != "" ? name : "Game controller";
            p.maker = Makers.TryGetValue(vid, out v) ? v : maker;
            return p;
        }
    }

    /// The messages a DualSense understands over a cable. The layout is the one in Linux's hid-playstation driver and in SDL.
    /// Over Bluetooth they would switch the controller to a mode that browsers and many games can't read until it is turned off, so there it is left alone.
    public static class DualSense
    {
        public const int Size = 48;
        /// light: red, green, blue, or null to leave it. trig: 0 to 8, how much the triggers push back, or -1 to leave them.
        public static byte[] Message(byte[] light, int trig, int strong, int weak)
        {
            var b = new byte[Size]; b[0] = 0x02;
            const int c = 1; // where the shared part begins
            if (strong >= 0) { b[c] |= 0x03; b[c + 2] = (byte)Math.Min(255, weak); b[c + 3] = (byte)Math.Min(255, strong); }
            if (trig >= 0) { b[c] |= 0x04 | 0x08; Push(b, c + 10, trig); Push(b, c + 21, trig); }
            if (light != null) { b[c + 1] |= 0x04; Array.Copy(light, 0, b, c + 44, 3); }
            return b;
        }
        /// Resistance from the second of ten zones on, the same all the way. 0 lets the trigger go.
        static void Push(byte[] b, int at, int force)
        {
            if (force == 0) { b[at] = 0x05; return; }
            int zones = 0; uint forces = 0;
            for (int i = 2; i < 10; i++) { zones |= 1 << i; forces |= (uint)(Math.Min(8, force) - 1) << (3 * i); }
            b[at] = 0x21; b[at + 1] = (byte)zones; b[at + 2] = (byte)(zones >> 8);
            for (int i = 0; i < 4; i++) b[at + 3 + i] = (byte)(forces >> (8 * i));
        }
        /// How full it is, from a report it sent. False when the report doesn't say.
        public static bool Battery(byte[] r, int length, out int percent, out bool charging)
        {
            percent = -1; charging = false;
            int at = length >= 64 && r[0] == 0x01 && length < 78 ? 53 : length >= 78 && r[0] == 0x31 ? 54 : -1;
            if (at < 0) return false;
            int how = r[at] >> 4, level = r[at] & 15;
            if (how > 2) return false; // too hot, too cold or not sure
            charging = how > 0; percent = how == 2 ? 100 : Math.Min(100, level * 10 + 5);
            return true;
        }
    }

    public static partial class App
    {
        static readonly object padGate = new object();
        static List<Pad> padsNow = new List<Pad>();
        static DateTime padsAt;
        static bool pushed; // the triggers were given resistance

        static List<Pad> PadList()
        {
            lock (padGate)
            {
                if ((DateTime.UtcNow - padsAt).TotalSeconds < 1) return padsNow;
                try { padsNow = PadOs.Read(); } catch (Exception e) { Log(e); padsNow = new List<Pad>(); }
                padsAt = DateTime.UtcNow;
                return padsNow;
            }
        }
        /// Sends the same to every DualSense that takes it, and leaves out those the profile doesn't want.
        static bool PadSend(byte[] message)
        {
            List<string> skip; lock (Gate) skip = Data.pads.skip.ToList();
            bool any = false;
            foreach (var p in PadList().Where(p => p.fx && !skip.Contains(p.key))) try { any |= PadOs.Send(p, message); } catch (Exception e) { Log(e); }
            return any;
        }
        static byte[] Rgb(string hex) { return Enumerable.Range(0, 3).Select(i => Convert.ToByte(hex.Substring(1 + i * 2, 2), 16)).ToArray(); }
        /// Lets go of the triggers, before a game starts and when the library closes.
        public static void PadRest() { lock (padGate) if (!pushed) return; else pushed = false; PadSend(DualSense.Message(null, 0, -1, 0)); }

        public static void ComeBack(int game) { if (!quiet) try { PadOs.ComeBack(game); } catch (Exception e) { Log(e); } }

        static object PadApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "padlist": return new { list = PadList() };
                case "padfx":
                    {
                        string light, trig, accent; lock (Gate) { light = Data.pads.light; trig = Data.pads.trig; accent = Data.accent; }
                        int force = trig == "light" ? 2 : trig == "firm" ? 5 : 0;
                        if (Str(a, "on") != "True" || Play.Running > 0) { PadRest(); return Ok; }
                        bool was; lock (padGate) { was = pushed; pushed = force > 0; }
                        if (light == "" && force == 0 && !was) return Ok;
                        return new { ok = PadSend(DualSense.Message(light == "accent" ? Rgb(accent) : light == "off" ? new byte[3] : null, force > 0 || was ? force : -1, -1, 0)) };
                    }
                case "padbuzz":
                    {
                        int much = Num(a, "much", 1, 2), ms = Num(a, "ms", 10, 600);
                        if (Play.Running > 0 || !PadSend(DualSense.Message(null, -1, much == 2 ? 170 : 60, much == 2 ? 170 : 90))) return new { ok = false };
                        Thread.Sleep(ms);
                        PadSend(DualSense.Message(null, -1, 0, 0));
                        return Ok;
                    }
                case "padblue": if (!quiet) PadOs.Bluetooth(); return Ok;
                case "gamefront": if (!quiet) Play.Front(Str(a, "id")); return Ok;
                case "padsave": return PadSave(a);
                case "bigsave": return BigSave(a);
            }
            return null;
        }

        static string OneOf(Dictionary<string, object> a, string k, params string[] fine)
        {
            string v = Str(a, k);
            if (a.ContainsKey(k) && !fine.Contains(v)) throw new UserError("Unknown request.");
            return v;
        }

        static object PadSave(Dictionary<string, object> a)
        {
            string sens = OneOf(a, "sens", "", "low", "high"), speed = OneOf(a, "speed", "", "slow", "fast"), light = OneOf(a, "light", "", "accent", "off"), trig = OneOf(a, "trig", "", "light", "firm"), pref = Str(a, "pref"), skip = Str(a, "skip");
            if (!string.IsNullOrEmpty(pref) && !PadSet.Key(pref) || skip != null && !PadSet.Key(skip)) throw new UserError("Unknown request.");
            int buzz = a.ContainsKey("buzz") ? Num(a, "buzz", 0, 2) : -1;
            string id = Str(a, "map"), drop = Str(a, "dropmap"), make = Str(a, "make"); object m;
            if (make != null && !PadSet.Makes.Contains(make)) throw new UserError("Unknown request.");
            lock (Gate)
            {
                var s = Data.pads;
                if (id != null)
                {
                    string title = Cut(Str(a, "name"), 30); var old = s.maps.FirstOrDefault(x => x.id == id);
                    if (old == null && id != "") throw new UserError("That layout no longer exists.");
                    if (old == null && s.maps.Count >= 20) throw new UserError("Twenty layouts is the most there can be. Delete one first.");
                    if (old == null || a.ContainsKey("name"))
                    {
                        if (title == "") throw new UserError("Give the layout a name.");
                        if (s.maps.Any(x => x != old && x.name.Equals(title, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("You already have a layout called " + title + ".");
                    }
                    Dictionary<string, int> buttons = null;
                    if (a.TryGetValue("buttons", out m) && m is Dictionary<string, object>)
                    {
                        var l = new List<KeyValuePair<string, int>>();
                        foreach (var p in (Dictionary<string, object>)m) { int n; if (p.Value != null && int.TryParse(p.Value.ToString(), out n)) l.Add(new KeyValuePair<string, int>(p.Key, n)); }
                        buttons = PadSet.Buttons(l);
                        if (buttons.Count != l.Count) throw new UserError("One button can only do one thing.");
                    }
                    if (old == null) { s.maps.Add(old = new PadMap { id = Guid.NewGuid().ToString("N").Substring(0, 12) }); if (make != null) s.use[make] = old.id; }
                    if (title != "") old.name = title;
                    if (buttons != null) old.map = buttons;
                }
                else if (drop != null) { s.maps.RemoveAll(x => x.id == drop); foreach (var k in s.use.Where(x => x.Value == drop).Select(x => x.Key).ToList()) s.use.Remove(k); }
                else if (make != null) { string to = Str(a, "use") ?? ""; if (to == "") s.use.Remove(make); else if (s.maps.Any(x => x.id == to)) s.use[make] = to; else throw new UserError("That layout no longer exists."); }
                if (a.ContainsKey("auto")) s.auto = Str(a, "auto") == "True";
                if (pref != null) { s.pref = pref; s.prefName = Cut(Str(a, "prefName"), 80); }
                if (skip != null) { if (Str(a, "on") == "True") { if (!s.skip.Contains(skip)) s.skip.Add(skip); if (s.pref == skip) s.pref = s.prefName = ""; } else s.skip.Remove(skip); }
                if (sens != null) s.sens = sens;
                if (speed != null) s.speed = speed;
                if (light != null) s.light = light;
                if (trig != null) s.trig = trig;
                if (buzz >= 0) s.buzz = buzz;
            }
            Save();
            return State();
        }

        static object BigSave(Dictionary<string, object> a)
        {
            string move = OneOf(a, "move", "", "less", "off"), back = OneOf(a, "back", "", "scene", "plain");
            lock (Gate)
            {
                var b = Data.big;
                if (a.ContainsKey("start")) { b.start = Str(a, "start") == "True"; if (b.start) Data.hand.start = false; } // it can only open in one of them
                if (a.ContainsKey("full")) b.full = Str(a, "full") == "True";
                if (a.ContainsKey("scale")) b.scale = Num(a, "scale", 80, 130);
                if (a.ContainsKey("text")) b.text = Num(a, "text", 90, 140);
                if (a.ContainsKey("edge")) b.edge = Num(a, "edge", 0, 8);
                if (move != null) b.move = move;
                if (back != null) b.back = back;
            }
            Save();
            return State();
        }
    }
}

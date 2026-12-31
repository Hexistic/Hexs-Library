// Moving backgrounds. The built-in ones are drawn by the window itself (ui/scenes.js); this keeps what was chosen, and the person's own GIF and WebM files.
// A file of theirs is copied first, checked by its contents, and only kept after the adult-content check in the window has seen it. The original is only read.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    /// The background of a profile. The picture and color that were there before stay as they are, and show when kind is "".
    public class Scene
    {
        public string kind = "";                              // "", one of the built-in ones, or "mine:" and the id of a file
        public int speed = 100, opacity = 100, blur, x = 50, y = 50;
        public string motion = "";                            // "": as the system asks; "on": always move; "off": hold still
        public bool calm;                                     // less movement in the whole program
        public Dictionary<string, string> bySys = new Dictionary<string, string>(); // a console's own; "none" for the plain color
        public List<Moving> files = new List<Moving>();
    }
    public class Moving { public string id = "", name = "", type = "", at = ""; public int w, h; public long size; } // type: gif or webm

    public static class Scenes
    {
        public const long MaxBytes = 80L << 20; public const int MaxFiles = 24;
        public static string PathOf(string id, string end) { return Path.Combine(App.DataDir, "look", "move-" + id + "." + end); }

        public static Scene Clean(Scene s)
        {
            s = s ?? new Scene();
            s.kind = s.kind ?? ""; s.motion = s.motion ?? "";
            s.files = (s.files ?? new List<Moving>()).Where(f => f != null && Regex.IsMatch(f.id ?? "", @"^[0-9a-f]{12}\z")).ToList();
            s.bySys = (s.bySys ?? new Dictionary<string, string>()).Where(p => !string.IsNullOrEmpty(p.Value)).ToDictionary(p => p.Key, p => p.Value);
            return s;
        }
        public static void Delete(Moving f) { foreach (var end in new[] { "gif", "webm", "jpg" }) try { File.Delete(PathOf(f.id, end)); } catch (IOException) { } }

        /// What a file is by its first bytes, whatever its name says. Null when it isn't something that can move here.
        public static string TypeOf(byte[] b)
        {
            if (b.Length < 32) return null;
            string s = Encoding.ASCII.GetString(b);
            if (s.StartsWith("GIF87a") || s.StartsWith("GIF89a")) return "gif";
            if (b[0] == 0x1A && b[1] == 0x45 && b[2] == 0xDF && b[3] == 0xA3) { int i = s.IndexOf("webm", StringComparison.Ordinal); if (i > 4 && i < 64 && b[i - 3] == 0x42 && b[i - 2] == 0x82) return "webm"; } // the document type field, 42 82
            return null;
        }
    }

    public static partial class App
    {
        static string movingId = "", movingType = "", movingName = "";
        static string MovingDraft { get { return Path.Combine(DataDir, "look", "move-draft.tmp"); } }

        /// Whether a background of this name can be chosen in the profile in use.
        static bool IsScene(string k) { return k == "" || Regex.IsMatch(k, @"^[a-z]{2,14}\z") || k.StartsWith("mine:") && Data.scene.files.Any(f => "mine:" + f.id == k); }

        static object SceneApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "scenesave":
                    lock (Gate)
                    {
                        var s = Data.scene;
                        string kind = Str(a, "kind"), motion = Str(a, "motion");
                        object by; var map = new Dictionary<string, string>();
                        if (a.TryGetValue("bySys", out by) && by is Dictionary<string, object>)
                            foreach (var p in (Dictionary<string, object>)by)
                                if (p.Value is string && (string)p.Value != "" && (p.Key == "other" || Systems.Get(p.Key) != null))
                                { if (!IsScene((string)p.Value)) throw new UserError("That background isn't there any more. Choose another."); map[p.Key] = (string)p.Value; }
                        if (kind != null && !IsScene(kind)) throw new UserError("That background isn't there any more. Choose another.");
                        if (motion != null && motion != "" && motion != "on" && motion != "off") throw new UserError("Unknown request.");
                        if (kind != null) s.kind = kind;
                        if (motion != null) s.motion = motion;
                        if (by != null) s.bySys = map;
                        if (a.ContainsKey("speed")) s.speed = Num(a, "speed", 10, 300);
                        if (a.ContainsKey("opacity")) s.opacity = Num(a, "opacity", 10, 100);
                        if (a.ContainsKey("blur")) s.blur = Num(a, "blur", 0, 40);
                        if (a.ContainsKey("x")) s.x = Num(a, "x", 0, 100);
                        if (a.ContainsKey("y")) s.y = Num(a, "y", 0, 100);
                        if (a.ContainsKey("calm")) s.calm = Str(a, "calm") == "True";
                        if (a.ContainsKey("bgOn")) Data.bgOn = Str(a, "bgOn") == "True" && Data.bgV > 0;
                    }
                    Save();
                    return State();
                case "movingpick":
                    {
                        string f = Str(a, "path") ?? PickFile("Choose a moving background", "Moving pictures|*.gif;*.webm", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
                        if (f == null) return new { pending = "" };
                        if (!File.Exists(f)) throw new UserError("That file has been moved or deleted.");
                        lock (Gate) if (Data.scene.files.Count >= Scenes.MaxFiles) throw new UserError("That's " + Scenes.MaxFiles + " backgrounds of your own. Remove one first.");
                        if (new FileInfo(f).Length > Scenes.MaxBytes) throw new UserError("That file is over " + (Scenes.MaxBytes >> 20) + " MB, which is a lot to keep moving behind everything. Try a shorter or smaller one.");
                        Directory.CreateDirectory(Path.Combine(DataDir, "look"));
                        lock (Gate) { movingId = ""; }
                        File.Copy(f, MovingDraft, true); File.SetAttributes(MovingDraft, FileAttributes.Normal); // what is checked is this copy, so it can't change in between
                        var head = new byte[128]; int n; using (var s = File.OpenRead(MovingDraft)) n = s.Read(head, 0, head.Length);
                        string type = Scenes.TypeOf(head.Take(n).ToArray());
                        if (type == null) { File.Delete(MovingDraft); throw new UserError("That file isn't a GIF or a WebM video, whatever its name says. For a still picture, use Customize."); }
                        if (type == "gif") try { Guard.Check(File.ReadAllBytes(MovingDraft)); } catch (UserError) { File.Delete(MovingDraft); throw; }
                        lock (Gate) { movingId = Guid.NewGuid().ToString("N"); movingType = type; movingName = Cut(Path.GetFileNameWithoutExtension(f), 60); return new { pending = movingId, type = type }; }
                    }
                case "movingdrop":
                    lock (Gate) { movingId = ""; }
                    File.Delete(MovingDraft);
                    return Ok;
                case "movinguse": // the page has looked at it, and hands over a still picture of it
                    {
                        int w = Num(a, "w", 1, 8192), h = Num(a, "h", 1, 8192); byte[] still;
                        try { still = Convert.FromBase64String(Str(a, "still") ?? ""); } catch (FormatException) { throw new UserError("That file couldn't be read."); }
                        Guard.CheckResult(still);
                        lock (Gate)
                        {
                            if (movingId == "" || Str(a, "id") != movingId || !File.Exists(MovingDraft)) throw new UserError("Choose the file again.");
                            var m = new Moving { id = Guid.NewGuid().ToString("N").Substring(0, 12), name = movingName, type = movingType, w = w, h = h, at = DateTime.UtcNow.ToString("o"), size = new FileInfo(MovingDraft).Length };
                            Art.SaveLook(still, Scenes.PathOf(m.id, "jpg"));
                            File.Move(MovingDraft, Scenes.PathOf(m.id, m.type));
                            movingId = ""; Data.scene.files.Add(m);
                            Save();
                            return new { id = m.id, state = State() };
                        }
                    }
                case "movingremove":
                    lock (Gate)
                    {
                        var m = Data.scene.files.FirstOrDefault(f => f.id == Str(a, "id")); if (m == null) return State();
                        string k = "mine:" + m.id;
                        Data.scene.files.Remove(m); if (Data.scene.kind == k) Data.scene.kind = "";
                        foreach (var key in Data.scene.bySys.Where(p => p.Value == k).Select(p => p.Key).ToList()) Data.scene.bySys.Remove(key);
                        Scenes.Delete(m); // only the library's copy
                    }
                    Save();
                    return State();
            }
            return null;
        }

        /// Hands out a moving background, its still picture, or the one being checked. False when there is none.
        static bool ServeScene(HttpListenerContext c, string what)
        {
            string path = null, type = null;
            lock (Gate)
            {
                if (what.StartsWith("pending/")) { if (movingId != "" && what.Substring(8) == movingId) { path = MovingDraft; type = movingType; } }
                else
                {
                    var p = Regex.Match(what, @"^([0-9a-f]{12})(/still)?\z"); var m = Data.scene.files.FirstOrDefault(f => p.Success && f.id == p.Groups[1].Value);
                    if (m != null) { type = p.Groups[2].Success ? "jpg" : m.type; path = Scenes.PathOf(m.id, type); }
                }
            }
            return path != null && File.Exists(path) && Music.Send(c, path, type == "webm" ? "video/webm" : type == "gif" ? "image/gif" : "image/jpeg");
        }
    }
}

// What the game pages are dressed with: the background, extra screenshots, trailers, and the order of the sections.
// Trailers are never downloaded. They play in YouTube's own player, and only their still picture is kept.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    public class Clip { public string id = "", title = "", by = "", url = "", at = ""; public bool official; } // by and url: the channel
    /// One section of the game pages, in the order they appear.
    public class Part { public string id = ""; public bool on = true, side; }

    public static class Media
    {
        public static readonly string[] Parts = { "about", "gallery", "trailers", "cast", "secrets", "like", "aims", "review", "stuck", "sessions", "progress", "notes", "music", "wish", "details", "fitting", "file" };
        public static List<Part> Clean(List<Part> l) { return (l ?? new List<Part>()).Where(p => p != null && Parts.Contains(p.id)).GroupBy(p => p.id).Select(g => g.First()).ToList(); }
        public static List<Clip> Clean(List<Clip> l) { return (l ?? new List<Clip>()).Where(c => c != null && Regex.IsMatch(c.id ?? "", @"^[\w-]{11}\z")).ToList(); }

        static readonly Dictionary<string, object> locks = new Dictionary<string, object>();
        static object LockFor(string key) { lock (locks) { object o; if (!locks.TryGetValue(key, out o)) locks[key] = o = new object(); return o; } }

        // ---------- more screenshots of the same game ----------

        /// Every screenshot ("s") or title screen ("t") the libretro collection has for a console, with a fingerprint of the file. Kept for 30 days.
        static List<string[]> Shots(Sys sys, string kind)
        {
            string file = Path.Combine(App.DataDir, "names", sys.Id + (kind == "s" ? "-snaps.txt" : "-titles.txt")), folder = kind == "s" ? "Named_Snaps" : "Named_Titles";
            lock (LockFor("list " + file))
            {
                if (!File.Exists(file) || File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-30))
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        string text = Encoding.UTF8.GetString(Scanner.Get("https://api.github.com/repos/libretro-thumbnails/" + sys.Libretro.Replace(' ', '_') + "/git/trees/master:" + folder, Info.Agent));
                        var got = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, object>>(text);
                        int size;
                        var names = Info.Items(Info.Dig(got, "tree")).Where(t => Info.Text(t, "path").EndsWith(".png") && Info.Text(t, "mode") != "120000" && int.TryParse(Info.Text(t, "size"), out size) && size > 300)
                            .Select(t => Info.Text(t, "sha") + "\t" + Info.Text(t, "path").Substring(0, Info.Text(t, "path").Length - 4)).ToList();
                        if (names.Count > 0) File.WriteAllLines(file, names, Encoding.UTF8);
                    }
                    catch (WebException) { if (!File.Exists(file)) throw; }
                    catch (ArgumentException) { }
                return File.Exists(file) ? File.ReadAllLines(file, Encoding.UTF8).Select(l => l.Split('\t')).Where(p => p.Length == 2).ToList() : new List<string[]>();
            }
        }
        static string Key(string kind, string name) { return App.Hash("snap:" + kind + ":" + name); }

        /// Pictures of this very game: the same title on the same console, each picture once even when several regions share it.
        public static object[] Snaps(Game g, Sys sys)
        {
            var res = new List<object>();
            var titles = new[] { g.artFrom, Path.GetFileNameWithoutExtension(Game.Disk(g.path)), g.title, g.official }.Where(t => !string.IsNullOrEmpty(t) && !t.StartsWith("*")).Distinct().ToList();
            foreach (var kind in new[] { "t", "s" })
            {
                var all = Shots(sys, kind);
                var list = new NameList(all.Select(p => p[1]), true);
                var sha = all.GroupBy(p => p[1]).ToDictionary(p => p.Key, p => p.First()[0]);
                var hit = titles.Select(t => Covers.Same(list, t, "", g.region)).FirstOrDefault(l => l.Count > 0);
                if (hit == null) continue;
                foreach (var n in hit.GroupBy(n => sha[n]).Select(x => x.First()).Take(6)) res.Add(new { id = sys.Id + "/" + Key(kind, n), kind, name = n });
            }
            return res.ToArray();
        }

        /// One of them, fetched once. Only names on our own lists can be asked for.
        public static byte[] Snap(Sys sys, string id)
        {
            string file = App.CoverPath("snap-" + id);
            lock (LockFor("snap " + id))
            {
                if (File.Exists(file)) return File.ReadAllBytes(file);
                try
                {
                    foreach (var kind in new[] { "s", "t" })
                    {
                        var name = Shots(sys, kind).Select(p => p[1]).FirstOrDefault(n => Key(kind, n) == id);
                        if (name == null) continue;
                        byte[] img = Scanner.First(Covers.Repo(sys) + (kind == "s" ? "Named_Snaps/" : "Named_Titles/"), new List<string> { name }, 1);
                        if (img == null) return null;
                        Art.SaveBox(img, "snap-" + id);
                        return File.ReadAllBytes(file);
                    }
                }
                catch (WebException) { }
                catch (ArgumentException) { }
                return null;
            }
        }

        // ---------- trailers ----------

        static ILookup<string, Clip> clips; // by article
        static HashSet<string> channels;    // of the companies that make and publish games
        static void Load()
        {
            lock (LockFor("clips"))
            {
                if (clips != null) return;
                List<string[]> rows;
                using (var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("trailers.tsv"), Encoding.UTF8)) rows = s.ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r').Split('\t')).ToList();
                channels = new HashSet<string>(rows.Where(p => p[0] == "O" && p.Length > 1).Select(p => p[1]), StringComparer.OrdinalIgnoreCase);
                clips = rows.Where(p => p[0] == "T" && p.Length > 5).ToLookup(p => p[1], p => new Clip { id = p[2], title = p[3], by = p[4], url = "https://www.youtube.com/" + p[5], official = true }, StringComparer.OrdinalIgnoreCase);
            }
        }
        static bool Official(string url) { Load(); return channels.Contains(Regex.Replace(url ?? "", @"^https?://(www\.)?youtube\.com/", "")); }

        static readonly Dictionary<string, KeyValuePair<DateTime, string>> state = new Dictionary<string, KeyValuePair<DateTime, string>>();

        /// Asks YouTube about a video: "ok", "alone" (only plays on YouTube itself), "gone", or "unknown" while offline.
        static string Ask(string id, out Clip c)
        {
            c = null;
            try
            {
                var j = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(Scanner.Get("https://www.youtube.com/oembed?format=json&url=" + Uri.EscapeDataString("https://www.youtube.com/watch?v=" + id), Info.Agent)));
                c = new Clip { id = id, title = Info.Text(j, "title"), by = Info.Text(j, "author_name"), url = Info.Text(j, "author_url") };
                c.official = Official(c.url);
                return "ok";
            }
            catch (WebException e)
            {
                var r = e.Response as HttpWebResponse;
                int n = r == null ? 0 : (int)r.StatusCode;
                return n == 401 || n == 403 ? "alone" : n == 400 || n == 404 ? "gone" : "unknown";
            }
            catch (ArgumentException) { return "unknown"; }
        }
        static string StateOf(string id)
        {
            KeyValuePair<DateTime, string> k;
            lock (state) if (state.TryGetValue(id, out k) && k.Key > DateTime.UtcNow.AddHours(-6)) return k.Value;
            Clip c; string s = Ask(id, out c);
            if (s != "unknown") lock (state) state[id] = new KeyValuePair<DateTime, string>(DateTime.UtcNow, s);
            return s;
        }

        /// The trailers of a game: the checked ones that come with the program, then the person's own.
        public static object[] Clips(Game g, string article)
        {
            Load();
            List<Clip> mine; List<string> off;
            lock (App.Gate) { mine = g.clips.ToList(); off = g.clipsOff.ToList(); }
            return clips[article].Where(c => !off.Contains(c.id) && mine.All(m => m.id != c.id)).Select(c => new { c, own = false }).Concat(mine.Select(c => new { c, own = true }))
                .Select(x => (object)new { x.c.id, x.c.title, x.c.by, x.c.url, x.c.official, x.own, state = StateOf(x.c.id) }).ToArray();
        }

        public static Clip Added(string url)
        {
            var m = Regex.Match((url ?? "").Trim(), @"^(?:https?://)?(?:www\.|m\.)?(?:youtube\.com/(?:watch\?(?:[^#\s]*&)?v=|embed/|shorts/|live/)|youtube-nocookie\.com/embed/|youtu\.be/)([\w-]{11})(?![\w-])", RegexOptions.IgnoreCase);
            if (!m.Success) throw new UserError("Paste the address of a YouTube video, like https://www.youtube.com/watch?v=...");
            Clip c; string s = Ask(m.Groups[1].Value, out c);
            if (s == "gone") throw new UserError("YouTube doesn't have a video at that address.");
            if (s == "alone") throw new UserError("That video is private, or its owner doesn't let it play anywhere but on YouTube.");
            if (c == null) throw new UserError("Couldn't reach YouTube to check that address. Try again when you're online.");
            c.at = DateTime.UtcNow.ToString("o");
            return c;
        }

        /// The still picture of a trailer on one of the game pages.
        public static byte[] Still(string id)
        {
            Load();
            string file = Path.Combine(App.DataDir, "museum", "clip-" + id + ".jpg");
            lock (LockFor("still " + id))
            {
                if (File.Exists(file)) return File.ReadAllBytes(file);
                bool may; lock (App.Gate) may = App.Data.autoArt && (clips.Any(l => l.Any(c => c.id == id)) || App.Data.games.Any(g => g.clips.Any(c => c.id == id)));
                if (!may) return null;
                foreach (var size in new[] { "maxresdefault", "hqdefault" })
                    try
                    {
                        byte[] b = Scanner.Get("https://i.ytimg.com/vi/" + id + "/" + size + ".jpg", Info.Agent);
                        Guard.Check(b);
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        File.WriteAllBytes(file, b);
                        return b;
                    }
                    catch (WebException) { }
                    catch (UserError) { return null; }
                return null;
            }
        }
    }

    public static partial class App
    {
        /// Requests from the game pages. Returns null for anything else.
        static object MediaApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "gamesnaps":
                    {
                        var g = Find(Str(a, "id"));
                        var sys = Systems.Get(g.sys);
                        bool may; lock (Gate) may = Data.autoArt;
                        if (sys == null || string.IsNullOrEmpty(sys.Libretro) || !may) return new { state = "none", list = new object[0] };
                        try { return new { state = "ok", list = Media.Snaps(g, sys) }; }
                        catch (WebException) { return new { state = "offline", list = new object[0] }; }
                    }
                case "gameclips":
                    return new { list = Media.Clips(Find(Str(a, "id")), Cut(Str(a, "article"), 250)) };
                case "clipadd":
                    {
                        var g = Find(Str(a, "id"));
                        var c = Media.Added(Str(a, "url"));
                        lock (Gate)
                        {
                            if (g.clips.Any(x => x.id == c.id)) throw new UserError("That trailer is already here.");
                            if (g.clips.Count >= 20) throw new UserError("That's 20 trailers for one game. Remove one first.");
                            g.clipsOff.Remove(c.id); g.clips.Add(c);
                        }
                        break;
                    }
                case "clipdrop":
                    {
                        var g = Find(Str(a, "id")); string id = Str(a, "clip") ?? "";
                        if (!Regex.IsMatch(id, @"^[\w-]{11}\z")) throw new UserError("Unknown trailer.");
                        lock (Gate) { if (g.clips.RemoveAll(c => c.id == id) == 0 && !g.clipsOff.Contains(id)) g.clipsOff.Add(id); if (g.backdrop == "clip:" + id) g.backdrop = ""; }
                        break;
                    }
                case "clipsback":
                    { var g = Find(Str(a, "id")); lock (Gate) g.clipsOff.Clear(); break; }
                case "backdrop":
                    {
                        var g = Find(Str(a, "id")); string b = Str(a, "back") ?? "";
                        if (!Regex.IsMatch(b, @"^(|none|shot|title|cover|pic:[0-9a-f]{32}|img:[0-9a-f]{16}|snap:[a-z0-9]{2,8}/[0-9a-f]{16}|clip:[\w-]{11})\z")) throw new UserError("That picture couldn't be used.");
                        lock (Gate) { if (b.StartsWith("pic:") && g.pics.All(p => "pic:" + p.id != b)) throw new UserError("That picture is no longer here."); g.backdrop = b; }
                        break;
                    }
                case "pagelayout":
                    {
                        var l = Info.Items(a.ContainsKey("parts") ? a["parts"] : null).Select(p => new Part { id = Info.Text(p, "id"), on = Info.Text(p, "on") == "True", side = Info.Text(p, "side") == "True" }).ToList();
                        lock (Gate) Data.page = Media.Clean(l);
                        break;
                    }
                default: return null;
            }
            Save();
            return State();
        }
    }
}

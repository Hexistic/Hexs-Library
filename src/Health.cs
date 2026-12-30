// The Library Health Checker. Scanning only looks: nothing in the library changes until a repair is asked for,
// no repair deletes a game file, and a picture somebody chose themselves is only replaced when they say so.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    /// Something that isn't right. Level: 3 stops a game from being played, 2 something doesn't work as it should, 1 something is missing.
    public class Issue
    {
        public string id = "", cat = "", kind = "", title = "", text = "", hint = "", game = "", key = "", path = "", link = "";
        public int level;
        public bool own;                                    // it is about something the person chose themselves
        public List<string> games = new List<string>();     // when it is about several
        public List<string> fixes = new List<string>();     // what can be done about it here, best first
    }

    public class HealthReport
    {
        public Dictionary<string, string> at = new Dictionary<string, string>(), notes = new Dictionary<string, string>(); // by category
        public Dictionary<string, int> looked = new Dictionary<string, int>();
        public List<Issue> list = new List<Issue>();
        public List<string> quiet = new List<string>();     // issues the person doesn't want to hear about
    }

    public static class Health
    {
        public static readonly string[] Cats = { "files", "details", "art", "emus", "store" };

        static readonly object gate = new object();         // guards everything below; never held while looking or asking
        static HealthReport report;
        static bool running; static volatile bool stop;
        static string cat = "", what = "", said = "";
        static int done, total, v = 1, saidNo;
        static readonly object mending = new object();      // one repair at a time

        static string File_ { get { return Path.Combine(App.DataDir, "health.json"); } }
        static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; }

        static HealthReport Now()
        {
            lock (gate)
            {
                if (report != null) return report;
                try { if (File.Exists(File_)) report = Json().Deserialize<HealthReport>(File.ReadAllText(File_, Encoding.UTF8)); } catch (Exception) { }
                report = report ?? new HealthReport();
                report.list = (report.list ?? new List<Issue>()).Where(i => i != null && i.id != null && Cats.Contains(i.cat)).ToList();
                report.quiet = report.quiet ?? new List<string>(); report.at = report.at ?? new Dictionary<string, string>(); report.notes = report.notes ?? new Dictionary<string, string>(); report.looked = report.looked ?? new Dictionary<string, int>();
                return report;
            }
        }

        static void Keep()
        {
            lock (gate)
                try { File.WriteAllText(File_ + ".tmp", Json().Serialize(Now()), Encoding.UTF8); if (File.Exists(File_)) File.Replace(File_ + ".tmp", File_, null); else File.Move(File_ + ".tmp", File_); }
                catch (IOException) { } catch (UnauthorizedAccessException) { } // the report still shows, it just isn't there next time
        }

        public static object Show()
        {
            bool busy = App.Busy != "";
            lock (gate)
            {
                var r = Now();
                return new { v, running, cat, what, done, total, busy, said, saidNo, r.at, r.notes, r.looked, r.quiet, list = r.list.OrderByDescending(i => i.level).ToArray() };
            }
        }

        static void Say(string s) { lock (gate) { said = s; saidNo++; v++; } }

        // ---------- scanning ----------

        public static void Scan(List<string> cats)
        {
            cats = Cats.Where(c => cats.Count == 0 || cats.Contains(c)).ToList();
            if (cats.Count == 0) throw new UserError("Choose what to check.");
            lock (gate)
            {
                if (running) throw new UserError("A scan is already going.");
                running = true; stop = false; cat = cats[0]; what = "Getting started"; done = total = 0; v++;
            }
            new Thread(() =>
            {
                try
                {
                    foreach (var c in cats)
                    {
                        if (stop) break;
                        lock (gate) { cat = c; what = ""; done = total = 0; v++; }
                        var l = new List<Issue>(); string note = ""; int n = 0;
                        try { n = One(c, l, null, ref note); }
                        catch (Exception e) { App.Log(e); note = "This check couldn't be finished."; }
                        if (stop) break; // half a check says nothing, so the earlier result stays
                        lock (gate)
                        {
                            var r = Now();
                            r.list.RemoveAll(i => i.cat == c); r.list.AddRange(l);
                            r.at[c] = DateTime.UtcNow.ToString("o"); r.looked[c] = n; r.notes[c] = note; v++;
                        }
                    }
                }
                finally { lock (gate) { running = false; what = ""; v++; } Keep(); }
            }) { IsBackground = true }.Start();
        }
        public static void Stop() { stop = true; }

        /// Runs one category, for every game or only for some. Returns how many things were looked at.
        static int One(string c, List<Issue> l, ICollection<string> only, ref string note)
        {
            switch (c)
            {
                case "files": return Files(l, only);
                case "details": return Details(l, only);
                case "art": return Pictures(l, only, ref note);
                case "emus": return Emus(l, only, ref note);
                default: return Links(l, only, ref note);
            }
        }

        /// Looks again at what was just repaired, and replaces what the report said about it.
        static void Again(string c, ICollection<string> games)
        {
            var l = new List<Issue>(); string note = "";
            One(c, l, games, ref note);
            lock (gate)
            {
                var r = Now();
                if (games == null) r.list.RemoveAll(i => i.cat == c);
                else r.list.RemoveAll(i => i.cat == c && (games.Contains(i.game) || i.games.Any(games.Contains)));
                foreach (var i in l.Where(i => !r.list.Any(x => x.id == i.id))) r.list.Add(i);
                v++;
            }
            Keep();
        }

        static void At(string title, int n, int of) { lock (gate) { what = title; done = n; total = of; } }
        static Issue Add(List<Issue> l, string cat, string kind, int level, string key, string title, string text, string hint, params string[] fixes)
        {
            var i = new Issue { id = App.Hash(kind + "|" + key), cat = cat, kind = kind, level = level, key = key, title = title, text = text, hint = hint, fixes = fixes.ToList() };
            if (!l.Any(x => x.id == i.id)) l.Add(i);
            return i;
        }
        static List<Game> Shelf(ICollection<string> only) { lock (App.Gate) return App.Data.games.Where(g => only == null || only.Contains(g.id)).ToList(); }
        static string Disk(Game g) { return Game.Disk(g.path); }
        static string Named(Game g) { return g.title + (g.sysName == "" ? "" : ", " + g.sysName); }

        // ---------- game files ----------

        static int Files(List<Issue> l, ICollection<string> only)
        {
            var games = Shelf(only);
            List<string> folders; List<Game> past;
            lock (App.Gate) { folders = App.Data.folders.ToList(); past = App.Data.past.Where(g => !g.hidden && (only == null || only.Contains(g.id))).ToList(); }
            var away = folders.Where(f => !Directory.Exists(f)).ToList();
            Func<Game, string> root = g => away.FirstOrDefault(f => g.path.StartsWith(f.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
            if (only == null)
                foreach (var f in away)
                {
                    var there = games.Where(g => root(g) == f).ToList();
                    var i = Add(l, "files", "folder", 3, f, f, "This game folder can't be reached" + (there.Count > 0 ? ", so " + Count(there.Count, "game") + " in it can't be played right now." : "."),
                        "If it is on a drive that is unplugged, plug it in and look again. If it has moved, choose where it is now.", "folder", "again", "dropfolder");
                    i.path = f; i.games = there.Select(g => g.id).ToList();
                }
            int n = 0, of = games.Count + past.Count;
            foreach (var g in games)
            {
                if (stop) return n;
                At(g.title, n++, of);
                if (root(g) != null) continue; // its folder is reported once, not each game in it
                string f = Disk(g), bad;
                Issue i = null;
                if (!File.Exists(f)) i = Add(l, "files", "missing", 3, g.id, Named(g), "Its file is no longer where it was.", "I can look for it in the usual places, or you can show me where it is. Its play time, rating and notes are safe.", "look", "pick");
                else if ((bad = Broken(g, f)) != null) i = Add(l, "files", "damaged", 3, g.id, Named(g), bad, g.from != "" ? "Move the damaged file somewhere else, then download the game again from its Game Store page." : "Replace the file with a good copy of your own. I leave the damaged one where it is.", "reveal");
                if (i != null) { i.game = g.id; i.path = f; i.link = g.from != "" ? "storegame/" + Uri.EscapeDataString(g.from) : ""; }
            }
            foreach (var g in past)
            {
                if (stop) return n;
                At(g.title, n++, of);
                if (root(g) != null || File.Exists(Disk(g))) continue;
                var i = Add(l, "files", "missing", 2, g.id, Named(g), "Its file is gone, so it is off the shelf. What you had for it is remembered in case it comes back.", "I can look for it in the usual places, or you can show me where it is.", "look", "pick");
                i.game = g.id; i.path = Disk(g);
            }
            if (only == null || only.Count > 0)
            {
                At("Comparing files to find copies", n, of);
                List<string[]> same, alike; Duplicates.Pairs(out same, out alike);
                Func<string, Game> find = id => { lock (App.Gate) return App.Data.games.FirstOrDefault(x => x.id == id); };
                foreach (var pair in new[] { same, alike })
                    foreach (var ids in pair)
                    {
                        var twins = ids.Select(find).Where(x => x != null).ToList();
                        if (twins.Count < 2 || only != null && !ids.Any(only.Contains)) continue;
                        bool equal = pair == same;
                        var i = Add(l, "files", equal ? "copy" : "alike", 1, string.Join(",", ids.OrderBy(x => x)), Named(twins[0]), equal ? "The same file is on your shelf " + (twins.Count == 2 ? "twice." : twins.Count + " times.") : "There are " + twins.Count + " versions of this game on your shelf.",
                            equal ? "Take the extra ones off the shelf. The files stay where they are." : "Keep them if you want both, or take one off the shelf.", "hide");
                        i.games = twins.Select(x => x.id).ToList();
                    }
            }
            return n + (only == null ? folders.Count : 0);
        }
        static string Count(int n, string one) { return n.ToString("N0") + " " + one + (n == 1 ? "" : "s"); }

        /// What is wrong with a game's file, as far as that can be told for certain; null when nothing is.
        static string Broken(Game g, string path)
        {
            try
            {
                var f = new FileInfo(path);
                if (f.Extension.Equals(".scummvm", StringComparison.OrdinalIgnoreCase)) return f.Directory.EnumerateFileSystemInfos().Any(x => !x.Name.Equals(f.Name, StringComparison.OrdinalIgnoreCase)) ? null : "The rest of the game's files are missing from its folder.";
                if (f.Length == 0) return "Its file is empty.";
                if (((int)f.Attributes & 0x401000) != 0) return null; // only in the cloud right now: opening it would start a download
                string ext = f.Extension.TrimStart('.').ToLowerInvariant();
                if (ext == "cue" || ext == "m3u" || ext == "gdi") return Parts(f, ext);
                using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long all = s.Length;
                    var h = Bit(s, 0, 0x210);
                    // Reading it is the only way to find out that a drive can't give a file back. A large one is sampled.
                    var buffer = new byte[1 << 20]; s.Position = 0; bool any = false; int r = 0;
                    Action look = () => { for (int k = 0; !any && k < r; k++) any = buffer[k] != 0; };
                    if (all <= 48L << 20) while ((r = s.Read(buffer, 0, buffer.Length)) > 0) look();
                    else for (int k = 0; k < 24; k++) { s.Position = (all - buffer.Length) / 23 * k; r = s.Read(buffer, 0, buffer.Length); look(); }
                    if (!any) return "There is nothing but zeros in its file, so it isn't a working game.";
                    long want = Wanted(ext, h, all);
                    if (want > all) return "Its file is cut short: it says it holds " + Size(want) + ", but only " + Size(all) + " are there.";
                    if (ext == "nes" && !Has(h, 0, "NES\x1a") || ext == "chd" && !Has(h, 0, "MComprHD") || ext == "rvz" && !Has(h, 0, "RVZ\x01") || ext == "wbfs" && !Has(h, 0, "WBFS") || ext == "cso" && !Has(h, 0, "CISO") || (ext == "3ds" || ext == "cci") && !Has(h, 0x100, "NCSD") || ext == "3dsx" && !Has(h, 0, "3DSX"))
                        return "Its contents aren't what a ." + ext + " file should have, so it is damaged or something else.";
                }
                if (ext == "zip") return Zip(f);
                if (ext == "7z") using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var h = Bit(s, 0, 32);
                    if (h[0] != 0x37 || h[1] != 0x7A || h[2] != 0xBC || h[3] != 0xAF) return "It isn't a working .7z file.";
                    if (32 + BitConverter.ToInt64(h, 12) + BitConverter.ToInt64(h, 20) > f.Length) return "Its .7z file is cut short, so the game can't be unpacked.";
                }
                return null;
            }
            catch (UnauthorizedAccessException) { return "Windows won't let me read its file. Check who may open it, in its properties."; }
            catch (IOException e) { return "Its file can't be read: " + e.Message; }
        }
        static string Size(long b) { return b >= 1 << 20 ? (b / 1048576.0).ToString("0.#") + " MB" : Math.Max(1, b / 1024) + " KB"; }
        static bool Has(byte[] h, int at, string word) { return h.Length >= at + word.Length && !word.Where((c, i) => h[at + i] != (byte)c).Any(); }
        static byte[] Bit(Stream s, long at, int len)
        {
            var b = new byte[len]; if (at < 0 || at >= s.Length) return b;
            s.Position = at; int n = 0, r; while (n < len && (r = s.Read(b, n, len - n)) > 0) n += r;
            return b;
        }
        /// The least a file must hold, going by what it says about itself. 0 when it doesn't say.
        static long Wanted(string ext, byte[] h, long all)
        {
            if (ext == "nes" && Has(h, 0, "NES\x1a") && (h[7] & 0x0C) == 0) return 16 + ((h[6] & 4) != 0 ? 512 : 0) + h[4] * 16384L + h[5] * 8192L - 1024; // a few homebrew games round up
            if ((ext == "gb" || ext == "gbc") && h[0x104] == 0xCE && h[0x105] == 0xED && h[0x148] <= 8) return all < 32768 ? 0 : 32768L << h[0x148];
            if ((ext == "nds" || ext == "dsi") && all > 0x4000) { long used = BitConverter.ToUInt32(h, 0x80); return used < 1L << 30 ? used : 0; }
            return 0;
        }

        /// A disc description that names files which aren't there.
        static string Parts(FileInfo f, string ext)
        {
            if (f.Length > 1 << 20) return null;
            var names = new List<string>();
            foreach (var line in File.ReadAllLines(f.FullName))
            {
                string x = line.Trim();
                if (ext == "m3u") { if (x != "" && !x.StartsWith("#")) names.Add(x.Split('|')[0]); }
                else if (ext == "cue") { var m = Regex.Match(x, "^FILE\\s+(?:\"([^\"]+)\"|(\\S+))\\s+\\w+$", RegexOptions.IgnoreCase); if (m.Success) names.Add(m.Groups[1].Value + m.Groups[2].Value); }
                else { var m = Regex.Match(x, "^\\d+\\s+\\d+\\s+\\d+\\s+\\d+\\s+(?:\"([^\"]+)\"|(\\S+))\\s+\\d+$"); if (m.Success) names.Add(m.Groups[1].Value + m.Groups[2].Value); }
            }
            var gone = names.Where(n => n.IndexOfAny(Path.GetInvalidPathChars()) < 0 && !File.Exists(Path.Combine(f.DirectoryName, n))).ToList();
            return gone.Count == 0 ? null : "It needs " + (gone.Count == 1 ? "the file “" + gone[0] + "”" : gone.Count + " files, such as “" + gone[0] + "”,") + " beside it, and " + (gone.Count == 1 ? "that isn't there." : "they aren't there.");
        }

        /// Opens a zip and compares what is inside with the checksums it carries.
        static string Zip(FileInfo f)
        {
            try
            {
                var sums = Sums(f);
                using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var z = new ZipArchive(s, ZipArchiveMode.Read))
                {
                    if (z.Entries.Count == 0) return "Its .zip file has nothing in it.";
                    long read = 0;
                    foreach (var e in z.Entries.Where(e => e.Length > 0 && e.Length < 64 << 20))
                    {
                        if (stop || (read += e.Length) > 200L << 20) break;
                        using (var m = new MemoryStream()) using (var x = e.Open())
                        {
                            x.CopyTo(m); string sum;
                            if (m.Length != e.Length || sums.TryGetValue(e.FullName, out sum) && sum != Downloads.Crc32(m.ToArray())) return "“" + e.Name + "” inside its .zip file is damaged.";
                        }
                    }
                }
                return null;
            }
            catch (InvalidDataException) { return "Its .zip file is damaged and can't be opened."; }
        }
        /// The checksums in a zip's own list of contents. .NET leaves them unchecked.
        static Dictionary<string, string> Sums(FileInfo f)
        {
            var d = new Dictionary<string, string>();
            using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                int len = (int)Math.Min(65557, s.Length); var end = Bit(s, s.Length - len, len); int at = -1;
                for (int i = len - 22; i >= 0; i--) if (end[i] == 0x50 && end[i + 1] == 0x4B && end[i + 2] == 5 && end[i + 3] == 6) { at = i; break; }
                if (at < 0) return d;
                uint size = BitConverter.ToUInt32(end, at + 12), start = BitConverter.ToUInt32(end, at + 16);
                if (size > 16 << 20 || start == uint.MaxValue) return d;
                var b = Bit(s, start, (int)size);
                for (int p = 0; p + 46 <= b.Length && b[p] == 0x50 && b[p + 1] == 0x4B && b[p + 2] == 1; )
                {
                    int n = BitConverter.ToUInt16(b, p + 28), x = BitConverter.ToUInt16(b, p + 30), c = BitConverter.ToUInt16(b, p + 32);
                    if (p + 46 + n > b.Length) break;
                    bool utf = (b[p + 9] & 8) != 0, plain = b.Skip(p + 46).Take(n).All(y => y < 128);
                    if (utf || plain) d[Encoding.UTF8.GetString(b, p + 46, n)] = BitConverter.ToUInt32(b, p + 16).ToString("x8");
                    p += 46 + n + x + c;
                }
            }
            return d;
        }

        // ---------- details ----------

        static int Details(List<Issue> l, ICollection<string> only)
        {
            var games = Shelf(only); int n = 0;
            foreach (var g in games)
            {
                if (stop) return n;
                At(g.title, n++, games.Count);
                var gone = new[] { new[] { "developer", g.dev }, new[] { "genre", g.genre }, new[] { "release date", g.date }, new[] { "description", g.desc } }.Where(x => string.IsNullOrEmpty(x[1])).Select(x => x[0]).ToList();
                if (gone.Count == 0) continue;
                var i = Add(l, "details", "details", 1, g.id, Named(g), "No " + (gone.Count == 1 ? gone[0] : string.Join(", ", gone.Take(gone.Count - 1)) + " or " + gone.Last()) + " yet.",
                    g.infoAt == "" ? "It hasn't been looked up yet." : "It was looked up before without finding this. You can write it yourself with Edit details on its page.", "info");
                i.game = g.id;
            }
            return n;
        }

        // ---------- pictures ----------

        static bool Opens(string file)
        {
            try { using (var s = new MemoryStream(File.ReadAllBytes(file))) using (var i = Image.FromStream(s)) return i.Width > 0; }
            catch (ArgumentException) { return false; } catch (OutOfMemoryException) { return false; } catch (IOException) { return true; } // in use, so there is something there
        }

        static int Pictures(List<Issue> l, ICollection<string> only, ref string note)
        {
            var games = Shelf(only); int n = 0, unsure = 0;
            foreach (var g in games)
            {
                if (stop) return n;
                At(g.title, n++, games.Count);
                var sys = Systems.Get(g.sys);
                string f = App.CoverPath(g.id);
                bool there = File.Exists(f), fine = there && Opens(f);
                Issue i = null;
                if (g.art == "box" && !fine)
                {
                    i = Add(l, "art", "brokencover", 2, g.id, Named(g), there ? "Its cover is damaged and can't be shown." : "The picture of its cover is gone.", g.customArt ? "You chose this cover yourself. Choose it again, or let me fetch the one from the collection instead." : "I can fetch it again.", g.customArt ? new[] { "page", "cover" } : new[] { "cover", "page" });
                    i.own = g.customArt;
                }
                else if (g.art != "box" && !g.customArt)
                    i = Add(l, "art", "nocover", 1, g.id, Named(g), "It has no cover.", g.artFrom == "*none" ? "The collection had none that is certainly this game's. You can choose one yourself." : "I can look for one in the collection. It is only used when it is certainly this game's.", "cover", "page");
                else if (g.art == "box" && !g.customArt && !g.artFrom.StartsWith("*") && sys != null)
                    try
                    {
                        var right = Covers.Find(g, sys, false);
                        if (g.artFrom == "") i = Add(l, "art", "unchecked", 1, g.id, Named(g), "It hasn't been checked yet that this cover is the right one.", "I can compare it with the collection now.", "cover", "page");
                        else if (right.Count > 0 && !right.Any(x => x.Equals(g.artFrom, StringComparison.OrdinalIgnoreCase)))
                            i = Add(l, "art", "wrongcover", 2, g.id, Named(g), "Its cover is from “" + g.artFrom + "”, which is a different game or name.", "The collection has one under this game's own name.", "cover", "page");
                    }
                    catch (WebException) { unsure++; }
                if (i != null) { i.game = g.id; continue; }
                foreach (var p in new[] { new[] { "-shot", "screenshot", g.shot > 0 ? "1" : "" }, new[] { "-title", "title screen", g.titleShot > 0 ? "1" : "" } })
                    if (p[2] != "" && !File.Exists(App.CoverPath(g.id + p[0])))
                    { i = Add(l, "art", "shot", 1, g.id + p[0], Named(g), "Its picture of the " + (p[0] == "-shot" ? "game being played" : p[1]) + " is gone.", "I can fetch it again.", "shot"); i.game = g.id; }
                foreach (var p in g.pics.ToList())
                    if (!File.Exists(Museum.MinePath(p.id)))
                    { i = Add(l, "art", "ownpic", 1, g.id + p.id, Named(g), "A picture you added to its museum page is gone" + (p.caption == "" ? "." : ": “" + p.caption + "”."), "Add it again on the museum page, or take the empty frame down.", "picdrop"); i.game = g.id; i.path = p.id; i.link = "exhibit/" + g.id; i.own = true; }
            }
            // Two games under one cover: at least one of them is wrong.
            List<Game> all; lock (App.Gate) all = App.Data.games.Where(g => g.art == "box" && !g.customArt && g.artFrom != "" && !g.artFrom.StartsWith("*")).ToList();
            foreach (var same in all.GroupBy(g => g.sys + "|" + g.artFrom).Where(x => x.Select(g => Wishes.Key(g.title)).Distinct().Count() > 1 && (only == null || x.Any(g => only.Contains(g.id)))))
            {
                var two = same.ToList();
                var i = Add(l, "art", "samecover", 1, string.Join(",", two.Select(g => g.id).OrderBy(x => x)), two[0].title + " and " + two[1].title, "They show the same cover, “" + two[0].artFrom + "”, but have different names.", "If one of them is wrong, open its page and change the cover.", "none");
                i.games = two.Select(g => g.id).ToList();
            }
            if (only != null) return n;

            List<Wish> wishes; lock (App.Gate) wishes = App.Data.wishes.Where(w => w.art == "box").ToList();
            foreach (var w in wishes.Where(w => !File.Exists(App.CoverPath(w.id))))
            {
                var i = Add(l, "art", "wishcover", 1, w.id, w.title + ", on your wishlist", "The picture of its cover is gone.", w.customArt ? "You chose this cover yourself. I can fetch the one from the collection instead." : "I can fetch it again.", "wish");
                i.own = w.customArt; i.link = "wish/" + w.id;
            }
            string[][] people;
            lock (App.Gate) people = App.Data.people.SelectMany(p =>
            {
                bool me = p.id == App.Data.me; string name = me ? App.Data.name : p.name;
                return new[] { new[] { p.id, "me", name, (me ? App.Data.meV : p.meV) > 0 ? "1" : "", me ? "1" : "" }, new[] { p.id, "bg", name, (me ? App.Data.bgV : p.bgV) > 0 ? "1" : "", me ? "1" : "" } };
            }).ToArray();
            foreach (var p in people.Where(p => p[3] != ""))
            {
                n++;
                string f = App.FaceOf(p[0], p[1]); if (File.Exists(f) && Opens(f)) continue;
                string whose = p[2] == "" ? "Your profile" : p[2];
                var i = Add(l, "art", p[1] == "me" ? "face" : "background", 2, p[0] + p[1], whose, p[1] == "me" ? "The profile picture is gone or damaged." : "The background picture is gone or damaged.", p[4] != "" ? "Choose another under Customize on your profile, or go on without one." : "Switch to that profile to choose another, or go on without one.", "clearlook");
                i.path = p[1]; i.link = p[4] != "" ? "profile" : ""; i.own = true;
            }
            if (unsure > 0) note = "Covers of " + Count(unsure, "game") + " couldn't be compared, because the collection isn't answering right now.";
            return n;
        }

        // ---------- emulators ----------

        static int Emus(List<Issue> l, ICollection<string> only, ref string note)
        {
            Emulators.Forget();
            var setups = Emulators.Setups(); var games = Shelf(null);
            Dictionary<string, string> chosen; List<Install> ours;
            lock (App.Gate) { chosen = new Dictionary<string, string>(App.Data.sysEmu); ours = App.Data.installs.ToList(); }
            int n = 0, of = setups.Count + games.Count; bool offline = false;
            foreach (var s in setups)
            {
                if (stop) return n;
                At(s.name, n++, of);
                var e = Emulators.Get(s.kind); string page = e == null || s.id != s.kind ? "emulators" : "emulator/" + e.Id;
                if (!File.Exists(s.path))
                {
                    var fixes = e != null && s.id == s.kind ? new[] { "emufind", "emupick", "emudrop" } : new[] { "emupick", "emudrop" };
                    var i = Add(l, "emus", "emugone", 3, s.id, s.name, "Its program isn't at " + s.path + " any more.", "If it moved, I can look for it or you can show me where it is. It can also be installed again from the Emulator Center.", fixes);
                    i.path = s.path; i.link = page; continue;
                }
                if (e != null && !Alike(e, s.path))
                { var i = Add(l, "emus", "notit", 2, s.id, s.name, "The program connected as " + e.Name + " is “" + Path.GetFileName(s.path) + "”, which doesn't look like it.", "Show me the right program if this is a mistake.", "emupick"); i.path = s.path; i.link = page; }
                if (s.core != "" && !File.Exists(s.core)) { var i = Add(l, "emus", "coregone", 2, s.id, s.name, "Its core “" + Path.GetFileName(s.core) + "” is gone.", "I can go back to choosing the core by console.", "core"); i.path = s.core; i.link = "emulators"; }
                if (e == null || offline || s.id != s.kind) continue;
                try
                {
                    var mine = ours.FirstOrDefault(x => x.id == e.Id && x.exe.Equals(s.path, StringComparison.OrdinalIgnoreCase));
                    string have = mine != null ? mine.version : Center.VersionOf(s.path);
                    if (have == "") continue;
                    var last = Center.Latest(e, 24);
                    // Versions somebody else put there are only compared when both are plainly numbered the same way.
                    bool plain = Regex.IsMatch(have, @"^v?\d{1,3}(\.\d+){1,3}$") && Regex.IsMatch(last.version, @"^v?\d{1,3}(\.\d+){1,3}$");
                    if ((mine != null || plain) && Center.Newer(have, last.version))
                    { var i = Add(l, "emus", "old", 1, s.id, s.name, "Version " + last.version + " is out, and you have " + have + ".", mine != null ? "Update it on its page. Your settings and saves are kept." : "It wasn't installed from here, so update it the way you got it.", "none"); i.link = page; }
                }
                catch (WebException x) { if (x.Response == null) offline = true; note = "Some versions couldn't be checked, because an official site isn't answering right now."; }
                catch (UserError) { }
            }
            foreach (var c in chosen)
            {
                var s = setups.FirstOrDefault(x => x.id == c.Value); var sys = Systems.Get(c.Key);
                if (sys == null || s != null && Emulators.Covers(s).Contains(c.Key)) continue;
                var i = Add(l, "emus", "consolepick", 2, c.Key, sys.Name, s == null ? "The emulator chosen for this console isn't connected any more." : s.name + " is chosen for this console, but doesn't play it.", "I can go back to choosing the emulator automatically.", "default"); i.link = "emulators";
            }
            var stuck = new Dictionary<string, List<Game>>(); var says = new Dictionary<string, string[]>();
            foreach (var g in games)
            {
                if (stop) return n;
                At(g.title, n++, of);
                if (g.hidden) continue;
                var can = Emulators.CanPlay(g, setups);
                Issue i = null;
                if (g.emu != "" && !can.Contains(g.emu)) { i = Add(l, "emus", "gamepick", 2, g.id, Named(g), "The emulator chosen for this game can't open it any more.", "I can go back to the console's own choice.", "default"); i.game = g.id; }
                if (can.Length == 0)
                {
                    var plays = setups.Where(s => File.Exists(s.path) && Emulators.Covers(s).Contains(g.sys)).Select(s => s.name).ToList();
                    string end = Emulators.Ending(g), key; string[] need;
                    if (plays.Count > 0) { key = "format|" + g.sys + "|" + end; need = new[] { g.sysName, string.Join(" and ", plays) + (plays.Count == 1 ? " plays" : " play") + " this console, but not from ." + end + " files", "emulators" }; }
                    else { var w = Emulators.Need(g, can, setups); key = "need|" + g.sys + "|" + w[0]; need = new[] { g.sysName, w[1], w[2] }; }
                    if (!stuck.ContainsKey(key)) { stuck[key] = new List<Game>(); says[key] = need; }
                    stuck[key].Add(g); continue;
                }
                string id = Emulators.Pick(g, can, setups), how; var with = setups.First(s => s.id == id);
                if (!File.Exists(with.path)) continue; // said above
                if (Shop.Fails(g, with.kind)) i = Add(l, "emus", "fails", 2, g.id, Named(g), "It is known to stop working in " + with.name + ".", "Another emulator runs it. Its page says which.", "none");
                else if (!Emulators.Reads(with, g) && !Game.Packed(g.path)) i = Add(l, "emus", "format", 2, g.id, Named(g), with.name + " may not open ." + Emulators.Ending(g) + " files.", "Choose another emulator on the game's page, or keep an unpacked copy.", "none");
                else if (g.ran.TryGetValue(with.id, out how) && how == "closed") i = Add(l, "emus", "closed", 2, g.id, Named(g), with.name + " closed straight away the last time you opened it.", "Try it again. If it keeps happening, open it in " + with.name + " itself to see what it says: a missing BIOS or a damaged file are the usual reasons.", "none");
                if (i != null) { i.game = g.id; if (i.link == "") i.link = "game/" + g.id; }
            }
            foreach (var k in stuck)
            {
                bool format = k.Key.StartsWith("format|"); var w = says[k.Key];
                var i = Add(l, "emus", format ? "format" : "noemu", 3, k.Key, w[0], Count(k.Value.Count, "game") + " can't be played. " + w[1] + (format ? "." : ""), format ? "Unpack or convert the files, or connect an emulator that opens them." : "", "none");
                i.games = k.Value.Select(g => g.id).ToList(); i.link = w[2];
            }
            return n;
        }
        /// Whether a program's name has anything to do with the emulator it is connected as.
        static bool Alike(Emu e, string path)
        {
            Func<string, string> bare = s => Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", "");
            string f = bare(Path.GetFileNameWithoutExtension(path)), a = bare(e.Id), b = bare(Path.GetFileNameWithoutExtension(e.Exe));
            return f.Contains(a.Substring(0, Math.Min(4, a.Length))) || b.StartsWith(f) || f.StartsWith(b.Substring(0, Math.Min(4, b.Length)));
        }

        // ---------- the game store ----------

        static int Links(List<Issue> l, ICollection<string> only, ref string note)
        {
            var games = Shelf(only).Where(g => g.from != "").ToList();
            int n = 0, unsure = 0;
            var found = new List<Issue>(); // filled by several at once
            Parallel.ForEach(games, new ParallelOptions { MaxDegreeOfParallelism = 4 }, g =>
            {
                if (stop) return;
                At(g.title, Interlocked.Increment(ref n), games.Count);
                bool known; var item = Shop.Find(g.from, out known);
                if (item == null)
                {
                    if (!known) { Interlocked.Increment(ref unsure); return; } // its source hasn't been read, which proves nothing
                    lock (found) { var i = Add(found, "store", "unlisted", 1, g.id, Named(g), "Its Game Store page is gone: the source doesn't list it any more.", "The game itself is fine. I can take the link off its page.", "unlink"); i.game = g.id; }
                    return;
                }
                if (item.page == "") return;
                int is_ = Answers(item.page);
                if (is_ == 0) Interlocked.Increment(ref unsure);
                if (is_ >= 0) return;
                lock (found) { var i = Add(found, "store", "deadpage", 1, g.id, Named(g), "Its page at " + new Uri(item.page).Host + " doesn't exist any more.", "The game itself is fine. Updating the source in the Game Store may bring a newer address.", "source"); i.game = g.id; i.path = item.src; i.link = "storegame/" + Uri.EscapeDataString(g.from); }
            });
            l.AddRange(found);
            if (unsure > 0) note = "The pages of " + Count(unsure, "game") + " couldn't be checked, because their sources aren't answering right now.";
            return n;
        }
        /// 1 when a page is there, -1 when its site says it isn't, 0 when that can't be told.
        static int Answers(string url)
        {
            Uri u; if (!Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https" && u.Scheme != "http") return 0;
            for (int go = 0; go < 2; go++)
                try
                {
                    var r = (HttpWebRequest)WebRequest.Create(u);
                    r.Method = go == 0 ? "HEAD" : "GET"; r.UserAgent = Info.Agent; r.Timeout = r.ReadWriteTimeout = 12000;
                    using (r.GetResponse()) return 1;
                }
                catch (WebException e)
                {
                    var r = e.Response as HttpWebResponse; if (r == null) return 0;
                    int code = (int)r.StatusCode; r.Close();
                    if (code != 404 && code != 410 && code != 405) return 0; // it only won't talk to a program
                }
            return -1; // both ways of asking say so
        }

        // ---------- repairs ----------

        static Issue Find(string id) { lock (gate) { var i = Now().list.FirstOrDefault(x => x.id == id); if (i == null) throw new UserError("That has been taken care of already."); return i; } }
        static Game Of(Issue i) { lock (App.Gate) { var g = App.Data.games.Concat(App.Data.past).FirstOrDefault(x => x.id == i.game); if (g == null) throw new UserError("That game is no longer in the library."); return g; } }

        public static void Quiet(string id, bool on) { lock (gate) { var q = Now().quiet; q.Remove(id); if (on) q.Add(id); v++; } Keep(); }

        /// Mends one thing. The window has already asked where asking is due; "yes" says so for pictures the person chose.
        public static object Fix(string id, string how, string path, bool yes, List<string> ids)
        {
            lock (gate) if (running) throw new UserError("Wait for the scan to finish first.");
            if (!Monitor.TryEnter(mending)) throw new UserError("One thing at a time: I'm still busy with the last repair.");
            try
            {
                if (how == "info" || how == "covers") { Many(how, ids); return new { ok = true }; }
                var i = Find(id);
                if (!i.fixes.Contains(how) && how != "use") throw new UserError("Unknown request.");
                switch (how)
                {
                    case "look":
                        {
                            string at = Look(Of(i));
                            if (at == null) throw new UserError("It isn't in your game folders, Downloads, Desktop or Documents. If you know where it is, choose the file yourself.");
                            return new { found = at };
                        }
                    case "pick": case "use": return Relink(i, path);
                    case "folder": return Moved(i, path);
                    case "again": App.Background("Checking your shelves", () => { Scanner.Refresh(); Again("files", null); }); return new { ok = true };
                    case "dropfolder": lock (App.Gate) App.Data.folders.RemoveAll(f => f == i.path); App.Save(); App.Background("Tidying the shelves", () => { Scanner.Refresh(); Again("files", null); }); return new { ok = true };
                    case "hide":
                        foreach (var g in Shelf(ids.Where(i.games.Contains).ToList())) lock (App.Gate) g.hidden = true;
                        App.Save(); Again("files", i.games); return new { say = "Taken off the shelf. The files are still where they were." };
                    case "cover": case "shot":
                        {
                            var g = Of(i);
                            if (g.customArt && how == "cover" && !yes) throw new UserError("You chose that cover yourself, so I won't replace it without asking.");
                            string s = how == "cover" ? Cover(g) : Shots(g);
                            App.Save(); Again("art", new[] { g.id }); return new { say = s };
                        }
                    case "picdrop": { var g = Of(i); lock (App.Gate) g.pics.RemoveAll(p => p.id == i.path && !File.Exists(Museum.MinePath(p.id))); App.Save(); Again("art", new[] { g.id }); return new { say = "The empty frame is gone." }; }
                    case "wish":
                        lock (App.Gate) { var w = App.Data.wishes.FirstOrDefault(x => x.id == i.key); if (w != null) { if (w.customArt && !yes) throw new UserError("You chose that cover yourself, so I won't replace it without asking."); w.art = w.artFrom = w.infoAt = ""; w.customArt = false; w.artV++; Wishes.Asked.Add(w.id); } }
                        App.Background("Looking up your wishlist", () => { Wishes.Fill(); Again("art", null); }); return new { ok = true };
                    case "clearlook":
                        lock (App.Gate)
                        {
                            string who = i.key.Substring(0, i.key.Length - 2); bool face = i.path == "me";
                            var p = App.Data.people.FirstOrDefault(x => x.id == who);
                            if (who == App.Data.me) { if (face) App.Data.meV = 0; else { App.Data.bgV = 0; App.Data.bgOn = false; } } else if (p != null) { if (face) p.meV = 0; else { p.bgV = 0; p.bgOn = false; } }
                        }
                        App.Save(); Again("art", null); return new { say = "Done. The profile goes on without it." };
                    case "emufind":
                        {
                            string at; if (!Emulators.Detect().TryGetValue(i.key, out at)) throw new UserError(i.title + " isn't in the usual places. Show me where it is, or install it again from the Emulator Center.");
                            return Connect(i, at);
                        }
                    case "emupick": return path == null ? new { cancelled = true } : Connect(i, path);
                    case "emudrop":
                        lock (App.Gate)
                        {
                            if (App.Data.setups.RemoveAll(s => s.id == i.key) == 0) App.Data.emus.Remove(i.key);
                            foreach (var k in App.Data.sysEmu.Where(x => x.Value == i.key).Select(x => x.Key).ToList()) App.Data.sysEmu.Remove(k);
                        }
                        App.Save(); Again("emus", null); return new { say = "Disconnected." };
                    case "core": lock (App.Gate) foreach (var s in App.Data.setups.Where(s => s.id == i.key)) s.core = ""; App.Save(); Again("emus", null); return new { say = "The core is chosen by console again." };
                    case "default": if (i.game != "") { var g = Of(i); lock (App.Gate) g.emu = ""; } else lock (App.Gate) App.Data.sysEmu.Remove(i.key); App.Save(); Again("emus", null); return new { say = "Back to the automatic choice." };
                    case "unlink": { var g = Of(i); lock (App.Gate) g.from = ""; App.Save(); Again("store", new[] { g.id }); return new { say = "The link is gone. The game is still here." }; }
                    case "source": Sources.Freshen(i.path); return new { say = "The source is being read again. Check the Game Store category once it is done." };
                }
                throw new UserError("Unknown request.");
            }
            finally { Monitor.Exit(mending); }
        }

        /// Looks up details or covers for several games in the background, then looks at them again.
        static void Many(string how, List<string> ids)
        {
            if (ids.Count == 0) throw new UserError("There is nothing to look up.");
            if (how == "info")
                App.Background("Looking up game details", () =>
                {
                    int before = Gaps(ids);
                    foreach (var g in Shelf(ids).Where(g => g.from != "")) Shop.Fill(g);
                    Info.Fetch(ids); App.Save(); Again("details", ids);
                    int got = before - Gaps(ids); Say(App.InfoNote != "" ? App.InfoNote : got > 0 ? "Found " + Count(got, "missing detail") + "." : "Nothing new turned up.");
                });
            else
                App.Background("Finding pictures", () =>
                {
                    int got = 0, n = 0; var l = Shelf(ids).Where(g => !g.customArt).ToList(); // covers chosen by hand are never part of this
                    foreach (var g in l)
                    {
                        App.Busy = "Finding pictures, " + ++n + " of " + l.Count;
                        try { int was = g.artV; Cover(g); if (g.art == "box" && g.artV != was) got++; } catch (UserError e) { Say(e.Message); break; }
                    }
                    App.Save(); Again("art", ids); Say(got > 0 ? "Found " + Count(got, "cover") + "." : "The collection has no cover that is certainly right for these.");
                });
        }
        static int Gaps(List<string> ids) { return Shelf(ids).Sum(g => new[] { g.dev, g.genre, g.date, g.desc }.Count(string.IsNullOrEmpty)); }

        /// Fetches the cover that certainly belongs to a game. The one it has stays until the new one is here.
        static string Cover(Game g)
        {
            var sys = Systems.Get(g.sys); bool ask; lock (App.Gate) ask = App.Data.autoInfo;
            if (g.from != "")
            {
                bool known; var item = Shop.Find(g.from, out known);
                byte[] b = item == null || item.pics.Count == 0 ? null : Shop.Picture(App.Hash(item.pics[0]));
                if (b != null) { lock (App.Gate) { Art.SaveBox(b, g.id); g.art = "box"; g.customArt = false; g.artV++; g.artFrom = "*store"; } return "The cover is back."; }
            }
            if (sys == null) throw new UserError("There is no collection of covers for this console. You can use your own picture on the game's page.");
            var try_ = new Game { id = g.id, title = g.title, official = g.official, path = g.path, region = g.region, sys = g.sys, sysName = g.sysName, wiki = g.wiki, size = g.size, mtime = g.mtime };
            byte[] img; string name;
            try { Scanner.Settle(try_, sys, ask, out img, out name); }
            catch (WebException e) { throw new UserError(e.Response == null ? "Couldn't get online to look for the cover. Nothing was changed." : "The collection of covers isn't answering right now. Nothing was changed."); }
            string f = App.CoverPath(g.id); bool fine = File.Exists(f) && Opens(f);
            lock (App.Gate)
            {
                if (img != null) { Art.SaveBox(img, g.id); g.art = "box"; g.customArt = false; g.artFrom = name; g.artV++; return "The cover is from “" + name + "” now."; }
                if (g.art == "box" && fine) { g.artFrom = g.artFrom == "" ? "*local" : g.artFrom; return "The collection has nothing better, so the cover stays."; }
                if (g.art == "box") { g.art = ""; g.customArt = false; g.artV++; }
                g.artFrom = "*none";
            }
            return "The collection has no cover that is certainly this game's, so it shows a plain card. You can use your own picture on its page.";
        }
        static string Shots(Game g)
        {
            lock (App.Gate) { if (g.shot > 0 && !File.Exists(App.CoverPath(g.id + "-shot"))) g.shot = 0; if (g.titleShot > 0 && !File.Exists(App.CoverPath(g.id + "-title"))) g.titleShot = 0; }
            if (g.from != "") Shop.Fill(g); else App.Background("Finding pictures", () => Scanner.FetchArt(false));
            return g.from != "" && (g.shot > 0 || g.titleShot > 0) ? "The picture is back." : "Looking for it in the collection.";
        }

        // ---------- files that went missing ----------

        /// Searches the likely places for a file with the same name and size.
        static string Look(Game g)
        {
            string was = Disk(g), name = Path.GetFileName(was); var clock = Stopwatch.StartNew();
            List<string> folders; lock (App.Gate) folders = App.Data.folders.ToList();
            Func<string, bool> fits = f => { try { return new FileInfo(f).Length == g.size && !f.Equals(was, StringComparison.OrdinalIgnoreCase); } catch (IOException) { return false; } };
            if (was.Length > 3 && was[1] == ':') // a drive that has another letter now
                foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady)) { string f = d.RootDirectory.FullName + was.Substring(3); if (File.Exists(f) && fits(f)) return f; }
            Func<Environment.SpecialFolder, string> sf = Environment.GetFolderPath; string home = sf(Environment.SpecialFolder.UserProfile);
            var roots = folders.Concat(folders.Select(Path.GetDirectoryName)).Concat(new[] { Path.GetDirectoryName(was), Center.Place("games"), Path.Combine(home, "Downloads"), sf(Environment.SpecialFolder.Desktop), sf(Environment.SpecialFolder.MyDocuments) }).Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string other = null;
            var queue = new Queue<KeyValuePair<string, int>>(roots.Select(r => new KeyValuePair<string, int>(r, 0)));
            while (queue.Count > 0 && clock.Elapsed.TotalSeconds < 20)
            {
                var at = queue.Dequeue(); if (!seen.Add(at.Key)) continue;
                string f = Path.Combine(at.Key, name);
                if (File.Exists(f) && fits(f)) return f;
                if (other == null && g.size > 1024) // renamed, but still the only file of exactly this size and kind
                    try { other = Directory.GetFiles(at.Key, "*" + Path.GetExtension(name)).FirstOrDefault(x => fits(x) && Unclaimed(x)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (at.Value < 5) foreach (var sub in Scanner.SubFolders(at.Key)) queue.Enqueue(new KeyValuePair<string, int>(sub, at.Value + 1));
            }
            return other;
        }
        /// Nothing in the library with a history of its own uses this file.
        static bool Unclaimed(string f) { string id = App.Hash(f.ToLowerInvariant()); lock (App.Gate) return !App.Data.games.Any(x => x.id == id && App.Data.Worth(x)); }

        /// Gives a game's play time, rating, notes and pictures to the file it is in now.
        static object Relink(Issue i, string file)
        {
            if (string.IsNullOrEmpty(file)) return new { cancelled = true };
            var was = Of(i); file = Path.GetFullPath(file);
            if (!File.Exists(file)) throw new UserError("That file isn't there any more.");
            if (File.Exists(Disk(was))) throw new UserError("Its own file is back, so there is nothing to mend. Rescan the library.");
            if (!Unclaimed(file)) throw new UserError("That file is already in your library with play time or notes of its own. Choose another.");
            string dir = Path.GetDirectoryName(file); bool added = false;
            lock (App.Gate) if (!App.Data.folders.Any(f => (dir + "\\").StartsWith(f.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))) added = true;
            if (added) App.AddFolder(dir);
            Scanner.Scan();
            string id = App.Hash(file.ToLowerInvariant()); Game now;
            lock (App.Gate) now = App.Data.games.FirstOrDefault(g => g.id == id);
            if (now == null || now.sys != was.sys)
            {
                if (added) { lock (App.Gate) App.Data.folders.RemoveAll(f => f.Equals(dir.Length > 3 ? dir.TrimEnd('\\') : dir, StringComparison.OrdinalIgnoreCase)); Scanner.Scan(); }
                App.Save();
                throw new UserError(now == null ? "That file isn't a game I know how to play, so nothing was changed." : "That file is a " + now.sysName + " game, and " + was.title + " is for " + was.sysName + ". Nothing was changed.");
            }
            lock (App.Gate)
                if (App.Data.past.Remove(was)) Scanner.Inherit(was, now); // otherwise the scan already recognised it
            App.Save(); Again("files", new[] { was.id, id });
            App.Background("Checking your shelves", Scanner.Refresh);
            return new { say = now.title + " is back, with everything you had for it." };
        }

        /// A whole game folder that is somewhere else now.
        static object Moved(Issue i, string to)
        {
            if (string.IsNullOrEmpty(to)) return new { cancelled = true };
            if (!Directory.Exists(to)) throw new UserError("That folder doesn't exist.");
            List<Game> were; lock (App.Gate) were = App.Data.games.Where(g => i.games.Contains(g.id)).ToList();
            lock (App.Gate) App.Data.folders.RemoveAll(f => f == i.path);
            App.AddFolder(to); Scanner.Scan(); App.Save();
            int back; lock (App.Gate) back = were.Count(w => App.Data.games.Any(g => g.size == w.size && Path.GetFileName(g.path).Equals(Path.GetFileName(w.path), StringComparison.OrdinalIgnoreCase)));
            Again("files", null);
            App.Background("Checking your shelves", Scanner.Refresh);
            return new { say = were.Count == 0 ? "The folder is connected again." : back == 1 && were.Count == 1 ? "Its game was found, with its play time and notes." : back == were.Count ? "All " + Count(back, "game") + " found, with their play time and notes." : back + " of " + Count(were.Count, "game") + " found there. The others are remembered in case they turn up." };
        }

        static object Connect(Issue i, string exe)
        {
            if (!File.Exists(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) throw new UserError("That isn't a program file.");
            exe = Path.GetFullPath(exe);
            lock (App.Gate) { var s = App.Data.setups.FirstOrDefault(x => x.id == i.key); if (s != null) s.path = exe; else App.Data.emus[i.key] = exe; }
            Emulators.Forget(); App.Save(); Again("emus", null);
            return new { say = i.title + " is connected again, at " + exe + "." };
        }
    }

    public static partial class App
    {
        static object HealthApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "health": return Health.Show();
                case "healthscan": Health.Scan(Strings(a, "cats")); return Health.Show();
                case "healthstop": Health.Stop(); return Health.Show();
                case "healthquiet": Health.Quiet(Str(a, "id") ?? "", Str(a, "on") == "True"); return Health.Show();
                case "healthfix":
                    {
                        string how = Str(a, "how") ?? "", path = Str(a, "path");
                        if (path == null && how == "pick") path = PickFile("Find the game's file", "Any file|*.*");
                        if (path == null && how == "folder") path = PickFolder("Choose where these games are now");
                        if (path == null && how == "emupick") path = PickFile("Show me the emulator's program", "Programs|*.exe");
                        return Health.Fix(Str(a, "id") ?? "", how, path, Str(a, "yes") == "True", Strings(a, "ids"));
                    }
            }
            return null;
        }
    }
}

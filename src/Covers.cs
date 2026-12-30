// Finds the right cover for a game. A cover is used only when it is known to belong to that game on that console:
// the file is a known one, the title is the same, or Wikipedia says both titles are one game. Otherwise there is no cover,
// and the window draws a plain card. A missing cover is better than somebody else's.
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
    /// A list of full names, such as "Tetris (World)", that can be looked up by title.
    public class NameList
    {
        public readonly List<string> all;
        public readonly ILookup<string, string> byKey;
        public readonly HashSet<string> set;
        public readonly bool sure; // every name here is known to have a cover
        public DateTime from;
        List<KeyValuePair<string[], string>> words;

        public NameList(IEnumerable<string> names, bool sure)
        {
            all = names.Where(n => n != "").ToList();
            byKey = all.ToLookup(n => string.Concat(Wishes.Tokens(Regex.Replace(n, @"^(Classic NES Series|Famicom Mini( Series)?( \d+)?) - ", "")))); // the same games, sold again
            set = new HashSet<string>(all, StringComparer.OrdinalIgnoreCase);
            this.sure = sure;
        }
        /// One entry per title, for looking at titles that are longer or shorter than the one asked for.
        public List<KeyValuePair<string[], string>> Words
        {
            get { return words ?? (words = byKey.Where(k => k.Key != "").Select(k => new KeyValuePair<string[], string>(Wishes.Tokens(k.First()), k.First())).ToList()); }
        }
    }

    public static class Covers
    {
        static readonly Dictionary<string, object> locks = new Dictionary<string, object>();
        static object LockFor(string key) { lock (locks) { object o; if (!locks.TryGetValue(key, out o)) locks[key] = o = new object(); return o; } }
        static readonly Dictionary<string, NameList> lists = new Dictionary<string, NameList>();
        static readonly Regex NotIt = new Regex(@"\[(T[-+]|h\d*\b|p\d*\b|[^\]]*\bhack)|\((Hack|Pirate|Bootleg)\b|\bbootleg\b|Museum Archives|Namcot Collection|Evercade|Wii U Virtual Console", RegexOptions.IgnoreCase); // fan-made changes, copies and collections have covers of their own
        static readonly Regex Unlicensed = new Regex(@"\((Unl|Aftermarket)\b", RegexOptions.IgnoreCase); // real games too, but only when nothing official has the title

        /// Files in the collection that show another game than their name says. Found by looking at them.
        static readonly HashSet<string> Mislabelled = new HashSet<string> { "box wii|Metroid Prime (Japan)", "box nds|TMNT (USA) (En,Fr,De,Es,It)" };

        public static string Repo(Sys sys) { return "https://raw.githubusercontent.com/libretro-thumbnails/" + sys.Libretro.Replace(' ', '_') + "/master/"; }
        /// The characters a file name can't have are underscores in the collection.
        public static string FileName(string n) { return Regex.Replace(n, @"[&*/:`<>?\\|""]", "_"); }

        /// Every cover the collection has for a console. Kept for 30 days.
        public static NameList Boxes(Sys sys)
        {
            string file = Path.Combine(App.DataDir, "names", sys.Id + "-box.txt");
            lock (LockFor("box " + sys.Id))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                if (!File.Exists(file) || File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-30))
                    try
                    {
                        string text = Encoding.UTF8.GetString(Scanner.Get("https://api.github.com/repos/libretro-thumbnails/" + sys.Libretro.Replace(' ', '_') + "/git/trees/master:Named_Boxarts", Info.Agent));
                        var got = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, object>>(text);
                        int size;
                        var names = Info.Items(Info.Dig(got, "tree")).Where(t => Info.Text(t, "path").EndsWith(".png") && (Info.Text(t, "mode") == "120000" || int.TryParse(Info.Text(t, "size"), out size) && size > 1500))
                            .Select(t => Info.Text(t, "path")).Select(p => p.Substring(0, p.Length - 4)).ToList();
                        if (names.Count == 0) throw new WebException("The list of covers came back empty.");
                        File.WriteAllLines(file, names, Encoding.UTF8);
                    }
                    catch (WebException)
                    {
                        // The older list still works. Without one, the list of known games does: its names are the same, only some have no cover.
                        if (!File.Exists(file)) return Scanner.Catalog(sys);
                    }
                    catch (ArgumentException) { if (!File.Exists(file)) return Scanner.Catalog(sys); }
                return Load("box " + sys.Id, file, true);
            }
        }

        /// Reads a list once and keeps it until the file changes.
        public static NameList Load(string key, string file, bool sure)
        {
            var at = File.GetLastWriteTimeUtc(file);
            lock (LockFor("list " + key))
            {
                NameList l;
                lock (lists) if (lists.TryGetValue(key, out l) && l.from == at) return l;
                l = new NameList(File.ReadAllLines(file, Encoding.UTF8).Where(n => !Mislabelled.Contains(key + "|" + n)), sure) { from = at };
                lock (lists) lists[key] = l;
                return l;
            }
        }

        // ---------- covers that were checked beforehand ----------

        static Dictionary<string, string> table; // console, then article or title, to the cover's name
        static void Table()
        {
            lock (LockFor("table"))
            {
                if (table != null) return;
                var t = new Dictionary<string, string>();
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("covers.tsv"))
                    if (s != null)
                        foreach (var p in new StreamReader(s, Encoding.UTF8).ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r').Split('\t')).Where(p => p.Length >= 4))
                        {
                            t["a|" + p[0] + "|" + p[1]] = p[3];
                            t["t|" + p[0] + "|" + Wishes.Key(p[2])] = p[3];
                        }
                table = t;
            }
        }
        /// The cover of a well-known game on one console, or "" when it has none there.
        public static string Known(string sys, string article) { Table(); string n; return table.TryGetValue("a|" + sys + "|" + article, out n) ? n : ""; }
        static string KnownTitle(string sys, string title) { Table(); string n; return title != null && table.TryGetValue("t|" + sys + "|" + Wishes.Key(title), out n) ? n : ""; }

        // ---------- finding ----------

        static readonly HashSet<string> Other = new HashSet<string> { "collection", "trilogy", "anthology", "compilation", "pack", "movie", "demo", "soundtrack", "music", "jr", "junior", "plus", "sampler" };

        /// The names of this game's covers, best first; empty when none is certain. Throws a WebException when it couldn't be settled for lack of an answer.
        public static List<string> Find(Game g, Sys sys, bool mayAsk)
        {
            var list = Boxes(sys);
            string stem = Path.GetFileNameWithoutExtension(Game.Disk(g.path));
            // 1. a file named exactly like a cover
            string whole = FileName(stem);
            bool precise = list.set.Contains(whole) && Regex.IsMatch(stem, @"\(|\[");
            // 2. the file itself, whatever it is called
            string real = precise ? "" : Prints.NameOf(g, sys);
            // 3. the same title; what the file is known to be counts most, then its name, then the title shown
            var titles = new[] { precise ? stem : "", real, stem, g.title, g.official }.Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
            foreach (var t in titles)
            {
                var hit = Same(list, t, precise ? stem : real, g.region);
                if (hit.Count == 0 && KnownTitle(sys.Id, t) != "") hit = Same(list, KnownTitle(sys.Id, t), "", g.region);
                if (hit.Count > 0) return hit;
            }
            // 4. a longer or shorter title, when it is shown to be the same game
            if (!mayAsk) return new List<string>();
            foreach (var t in titles)
            {
                var near = Near(list, t);
                if (near.Count == 0) continue;
                string yes = Info.SameGame(Scanner.CleanTitle(t), g.sysName, Museum.ArticleOf(g.wiki), near);
                if (yes != "") return Same(list, yes, "", g.region);
            }
            return new List<string>();
        }

        /// Covers with this very title, the right region first.
        public static List<string> Same(NameList list, string title, string exact, string region)
        {
            string key = string.Concat(Wishes.Tokens(title)), file = FileName(exact ?? "");
            if (key == "") return new List<string>();
            var hits = list.byKey[key].Where(n => !NotIt.IsMatch(n) || n.Equals(file, StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
            if (hits.Any(n => !Unlicensed.IsMatch(n))) hits.RemoveAll(n => Unlicensed.IsMatch(n) && !n.Equals(file, StringComparison.OrdinalIgnoreCase));
            return hits.OrderBy(n => n.Equals(file, StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(n => Scanner.Rank(n, region ?? "")).ToList();
        }

        /// Titles that begin with the whole of this one, or the other way round. Only candidates: "Pac-Man World" is not "Pac-Man".
        public static List<string> Near(NameList list, string title)
        {
            var want = Wishes.Tokens(title);
            if (want.Length == 0 || string.Concat(want).Length < 4) return new List<string>();
            return list.Words.Where(k =>
            {
                var have = k.Key;
                if (have.Length == want.Length || NotIt.IsMatch(k.Value)) return false;
                var shorter = have.Length < want.Length ? have : want; var longer = have.Length < want.Length ? want : have;
                for (int i = 0; i < shorter.Length; i++) if (shorter[i] != longer[i]) return false;
                return string.Concat(shorter).Length >= 4 && !longer.Skip(shorter.Length).Any(w => Other.Contains(w) || Regex.IsMatch(w, @"^\d+$") || w == "x");
            }).OrderBy(k => Math.Abs(k.Key.Length - want.Length)).Select(k => k.Value).Take(8).ToList();
        }

        // ---------- choosing by hand ----------

        public static string Id(string name) { return App.Hash("box:" + name); }

        /// Covers to choose from: this game's own first, then whatever the words turn up.
        public static List<string> Choices(Game g, Sys sys, string q)
        {
            var list = Boxes(sys);
            var own = q == "" ? new[] { g.artFrom, g.title, g.official, KnownTitle(sys.Id, g.title), Path.GetFileNameWithoutExtension(Game.Disk(g.path)) }.Where(t => !string.IsNullOrEmpty(t) && !t.StartsWith("*")).SelectMany(t => Same(list, t, "", g.region)).Distinct().ToList() : new List<string>();
            var ask = Wishes.Tokens(q == "" ? g.title : q);
            if (ask.Length == 0) return own;
            var more = list.Words.Where(k => ask.All(w => k.Key.Any(h => h.StartsWith(w, StringComparison.Ordinal))) && !NotIt.IsMatch(k.Value)).OrderBy(k => k.Key.Length).Take(30)
                .SelectMany(k => list.byKey[string.Concat(k.Key)].Where(n => !NotIt.IsMatch(n)).OrderBy(n => Scanner.Rank(n, g.region ?? "")).Take(q == "" ? 1 : 4));
            return own.Take(18).Concat(more).Distinct().Take(30).ToList();
        }

        public static string FileOf(string id) { return App.CoverPath("box-" + id); }

        /// One cover from the collection, fetched once. Only names on our own list can be asked for.
        public static byte[] Picture(Sys sys, string id)
        {
            string file = FileOf(id);
            lock (LockFor("pic " + id))
            {
                if (File.Exists(file)) return File.ReadAllBytes(file);
                string name = Boxes(sys).all.FirstOrDefault(n => Id(n) == id);
                if (name == null) return null;
                try
                {
                    byte[] img = Scanner.First(Repo(sys) + "Named_Boxarts/", new List<string> { name }, 1);
                    if (img == null) return null;
                    Art.SaveBox(img, "box-" + id);
                    return File.ReadAllBytes(file);
                }
                catch (WebException) { return null; }
                catch (ArgumentException) { return null; }
            }
        }
    }

    /// Recognises a cartridge file by its contents, so a file with an odd name still gets its own cover.
    public static class Prints
    {
        const long Most = 64L * 1024 * 1024;
        static readonly HashSet<string> Carts = new HashSet<string> { "gb", "gbc", "gba", "nds", "nes", "snes", "n64", "md", "sms", "gg", "pce", "a26" };
        static readonly object one = new object(); // one big file in memory at a time
        static readonly uint[] table = Enumerable.Range(0, 256).Select(i => { uint c = (uint)i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; }).ToArray();

        public static bool Use(Sys sys) { return Carts.Contains(sys.Id); }
        static string Crc(byte[] b, int from) { uint c = 0xFFFFFFFF; for (int i = from; i < b.Length; i++) c = table[(c ^ b[i]) & 0xFF] ^ (c >> 8); return (c ^ 0xFFFFFFFF).ToString("X8"); }

        static readonly Dictionary<string, KeyValuePair<DateTime, Dictionary<string, string>>> kept = new Dictionary<string, KeyValuePair<DateTime, Dictionary<string, string>>>();
        static Dictionary<string, string> Table(Sys sys)
        {
            string file = Path.Combine(App.DataDir, "names", sys.Id + "-files.txt");
            if (!File.Exists(file)) return null;
            var at = File.GetLastWriteTimeUtc(file);
            lock (kept)
            {
                KeyValuePair<DateTime, Dictionary<string, string>> k;
                if (kept.TryGetValue(sys.Id, out k) && k.Key == at) return k.Value;
                var d = new Dictionary<string, string>();
                foreach (var l in File.ReadAllLines(file, Encoding.UTF8)) if (l.Length > 9) d[l.Substring(0, 8)] = l.Substring(9);
                kept[sys.Id] = new KeyValuePair<DateTime, Dictionary<string, string>>(at, d);
                return d;
            }
        }

        /// The official name of the game in this file, or "" when the file isn't a known one.
        public static string NameOf(Game g, Sys sys)
        {
            if (!Use(sys) || Game.Packed(g.path) || !Path.IsPathRooted(g.path) || g.size <= 0 || g.size > Most) return "";
            Scanner.Catalog(sys); // makes sure the list of files is there
            var known = Table(sys);
            if (known == null || known.Count == 0) return "";
            lock (one)
                try
                {
                    byte[] b = File.ReadAllBytes(g.path);
                    if (sys.Id == "n64" && b.Length > 4 && b[0] == 0x37) for (int i = 0; i + 1 < b.Length; i += 2) { byte t = b[i]; b[i] = b[i + 1]; b[i + 1] = t; }
                    else if (sys.Id == "n64" && b.Length > 4 && b[0] == 0x40) for (int i = 0; i + 3 < b.Length; i += 4) Array.Reverse(b, i, 4);
                    string name;
                    if (known.TryGetValue(Crc(b, 0), out name)) return name;
                    int extra = sys.Id == "nes" && b.Length > 16 && b[0] == 'N' && b[1] == 'E' && b[2] == 'S' ? 16 : (sys.Id == "snes" || sys.Id == "pce") && b.Length % 1024 == 512 ? 512 : 0; // a header added by old copying tools
                    return extra > 0 && known.TryGetValue(Crc(b, extra), out name) ? name : "";
                }
                catch (IOException) { return ""; }
                catch (UnauthorizedAccessException) { return ""; }
        }
    }
}
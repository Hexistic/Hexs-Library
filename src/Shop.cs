// The Game Store: free games that their makers allow to be shared, and putting them in the library.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    /// One game in the store.
    public class Item
    {
        public string id, title, sys = "", dev = "", pub = "", genre = "", date = "", desc = "", license = "";
        // "open", "public", "free" or "permit" when it can be downloaded here, "page" when it has to be fetched from its own page, "info" when it may not be handed out
        public string kind = "info";
        public string why = "";           // why there is no download
        public string url = "", file = "", page = "", site = "", code = "", source = "", repo = "", asset = "", version = "", added = "", good = "", bad = "";
        public string src = "";           // which source it came from (since 2.7)
        public string hash = "";          // the checksum the source publishes, with its kind in front
        public string needs = "";         // what has to be set up by hand before it runs
        public string agree = "";         // what the person has to agree to before downloading
        public long size;
        public long pop;                  // how often it was downloaded, for sources that say so (since 3.0)
        public bool demo, shut;           // shut: no licence can make it downloadable
        public List<string> pics = new List<string>();
    }

    public static class Shop
    {
        static readonly object gate = new object();
        static Shelf shelf;

        /// Everything on offer from the sources that are switched on, with games that several of them have put together.
        class Shelf
        {
            public int v;
            public List<Item> list = new List<Item>();
            public Dictionary<string, Item> any = new Dictionary<string, Item>();           // every listing, those that aren't shown included
            public Dictionary<string, List<Item>> also = new Dictionary<string, List<Item>>(); // the same game at other sources
            public Dictionary<string, string> pics = new Dictionary<string, string>();      // short name of a picture, and where it is
        }

        static string Folder { get { return Path.Combine(App.DataDir, "store"); } }

        // ---------- the catalogue ----------

        static Shelf Now()
        {
            int v = Sources.V;
            lock (gate) if (shelf != null && shelf.v == v) return shelf;
            var lists = Sources.Lists();
            var s = new Shelf { v = v };
            var on = new List<Item>();
            foreach (var src in Sources.All)
            {
                List<Item> l; if (!lists.TryGetValue(src.Id, out l)) continue;
                bool show = Sources.On(src.Id);
                foreach (var i in l.Where(i => i != null && i.id != null && Systems.Get(i.sys) != null))
                {
                    Settled(i);
                    if (s.any.ContainsKey(i.id)) continue;
                    s.any[i.id] = i;
                    foreach (var p in i.pics) s.pics[App.Hash(p)] = p;
                    if (show) on.Add(i);
                }
            }
            foreach (var g in on.GroupBy(i => (i.sys == "gbc" ? "gb" : i.sys) + "|" + Plain(i.title)))
            {
                // The same title on the same console is the same game, unless the makers plainly differ: there are many a Snake.
                var heaps = new List<List<Item>>();
                foreach (var i in g.OrderBy(Rank))
                {
                    var h = g.Key.EndsWith("|") ? null : heaps.FirstOrDefault(x => x.Any(y => y.src != i.src) && !x.Any(y => y.src == i.src) && x.Any(y => Kin(y.dev, i.dev)));
                    if (h == null) heaps.Add(new List<Item> { i }); else h.Add(i);
                }
                foreach (var h in heaps) { s.list.Add(h[0]); if (h.Count > 1) s.also[h[0].id] = h.Skip(1).ToList(); }
            }
            lock (gate) return shelf = s;
        }

        /// Downloads that can be had here come first, then games on their own page, then information.
        static int Rank(Item i) { return Gettable(i) ? 0 : i.kind == "page" ? 1 : 2; }
        public static bool Gettable(Item i) { return i.kind != "info" && i.kind != "page"; }

        // The same games, named differently by their sources.
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string> { { "mojontwinsgransabiduria31in1realgame", "31in1realgame" }, { "sirababolremasterededition", "sirababolremastered" }, { "siradabolremastered", "sirababolremastered" }, { "jetpacohyperspecialspaceagent", "jetpaco" }, { "jetpacospaceagent", "jetpaco" }, { "\u6211\u60F3\u5C3F\u5C3F", "woxiangniaoniao" } };
        static string Plain(string t)
        {
            t = Regex.Replace(t, @"\([^)]*\)|\[[^\]]*\]", " ").Normalize(NormalizationForm.FormD).ToLowerInvariant().Replace("&", " and ").Replace("+", " plus ");
            t = Regex.Replace(t, @"^(the|a|an) |\bv\d+(\.\d+)*\b", " ");
            string s = Regex.Replace(t, @"\b(for (the )?)?(nes|snes|gba|gbc|gb|psp|3ds|nds|ds|md|smd|sms|n64|dreamcast|wii ?u|wii|mega ?drive|genesis|nintendo ds|game ?boy( color| advance)?)\b", " ");
            s = new string(s.Where(char.IsLetterOrDigit).ToArray());
            if (s == "") s = new string(t.Where(char.IsLetterOrDigit).ToArray());
            string other; return Alias.TryGetValue(s, out other) ? other : s;
        }
        /// Whether two makers can be the same. Unknown fits with anyone.
        static bool Kin(string a, string b)
        {
            Func<string, List<string>> words = s => Regex.Matches(s.Normalize(NormalizationForm.FormD).ToLowerInvariant(), @"[^\W_]{3,}").Cast<Match>().Select(m => m.Value).Where(w => w != "the" && w != "and" && w != "games" && w != "studio" && w != "team").ToList();
            var x = words(a); var y = words(b);
            string p = string.Join("", x), q = string.Join("", y);
            return x.Count == 0 || y.Count == 0 || x.Intersect(y).Any() || p.Contains(q) || q.Contains(p);
        }

        /// Applies what was found out by hand: a licence on the makers' own page, and what can't simply be started.
        public static Item Settled(Item i)
        {
            string[] p;
            if (Sources.HeldBack(i) && i.kind != "page") { if (Gettable(i)) i.why = "Its licence covers the code, but the game rests on someone else's, so its makers may not be the only ones with a say."; i.kind = "info"; i.shut = true; }
            if (i.kind == "info" && !i.shut && i.url != "" && Sources.Permits.TryGetValue(i.id, out p)) { i.license = p[0]; i.kind = Kind(p[0]); i.code = "https://github.com/" + p[1]; i.why = ""; }
            if (i.needs != "" && Gettable(i)) i.kind = "page";
            if (i.kind == "page" && i.needs != "") i.why = i.needs;
            return i;
        }

        /// A listing by its id, or null. Known says whether its source has been read, so that "not there" means something.
        public static Item Find(string id, out bool known)
        {
            var s = Now(); Item i;
            known = s.any.TryGetValue(id, out i) || Sources.Told(id);
            return i;
        }
        static Item One(string id) { Item i; if (!Now().any.TryGetValue(id, out i)) throw new UserError("That game is no longer in the store."); return i; }

        // What was found by trying the hand-picked games: "good" and "bad" emulators for each.
        static readonly Dictionary<string, string[]> trials = Sources.Picked().Where(i => i.good != "" || i.bad != "").Select(i => new[] { i.id, i.good, i.bad }).Concat(new[] { new[] { "osc-SnakeWii", "", "dolphin" } }).ToDictionary(i => i[0], i => new[] { i[1], i[2] });
        /// True when this game is known not to run in this kind of emulator.
        public static bool Fails(Game g, string kind) { string[] t; return g.from != "" && trials.TryGetValue(g.from, out t) && t[1] == kind; }
        /// The emulator this game is known to run in, or "".
        public static string Runs(Game g) { string[] t; return g.from != "" && trials.TryGetValue(g.from, out t) ? t[0] : ""; }

        static readonly Dictionary<string, string> cores = Sources.Table("arcade.tsv").Where(c => c.Length > 7 && c[7] != "").ToDictionary(c => "mame-" + c[0], c => c[7]);
        /// The only RetroArch core this game runs in, or "" when the usual one does.
        public static string Core(Game g) { string c; return g.from != "" && cores.TryGetValue(g.from, out c) ? c : ""; }

        /// What a licence allows. Only licences that plainly permit passing the game on count.
        public static string Kind(string license)
        {
            var bits = Regex.Replace(license, @"\([^)]*\)", "").Split('/').Select(b => b.Trim()).ToList();
            if (license.Trim() == "" || bits.Any(b => !Regex.IsMatch(b, @"^(MIT|(L|A)?GPL-\d(\.\d)?(-only|-or-later|\+)?|Zlib|BSD-\d-Clause|MPL-\d(\.\d)?|Apache-\d(\.\d)?|0BSD|ISC|FSFAP|WTFPL(-\d\.\d)?|Unlicense|CC0(-1\.0)?|CC[- ]BY(-NC)?(-SA|-ND)?([- ]\d\.\d)?)$", RegexOptions.IgnoreCase))) return "info";
            return bits.Any(b => Regex.IsMatch(b, "^CC[- ]", RegexOptions.IgnoreCase)) ? "free" : bits.All(b => Regex.IsMatch(b, "^(Unlicense|CC0)", RegexOptions.IgnoreCase)) ? "public" : "open";
        }

        // ---------- what the pages show ----------

        static string Pic(Item i, int n) { return i.pics.Count > n ? App.Hash(i.pics[n]) : ""; }

        public static object List()
        {
            Sources.Freshen(null);
            var s = Now();
            return new
            {
                s.v, busy = Sources.Busy().Length,
                sources = Sources.All.Where(x => Sources.On(x.Id)).Select(x => new { id = x.Id, name = x.Name }).ToArray(),
                list = s.list.Select(i =>
                {
                    List<Item> also; s.also.TryGetValue(i.id, out also);
                    string pic = Pic(i, 0); if (pic == "" && also != null) pic = also.Select(x => Pic(x, 0)).FirstOrDefault(x => x != "") ?? "";
                    return new { i.id, i.title, i.sys, i.dev, genre = First(i, also, x => x.genre), date = First(i, also, x => x.date), i.kind, i.demo, i.added, i.src, pop = Math.Max(i.pop, also == null ? 0 : also.Max(x => x.pop)), pic, same = also == null ? null : also.Select(x => x.id).ToArray(), at = also == null ? null : also.Select(x => x.src).ToArray() };
                }).ToArray()
            };
        }
        /// What a listing says or, when it says nothing, what another source says about the same game.
        static string First(Item i, List<Item> also, Func<Item, string> what) { string s = what(i); return s != "" || also == null ? s : also.Select(what).FirstOrDefault(x => x != "") ?? ""; }

        static readonly Dictionary<string, KeyValuePair<DateTime, Release>> files = new Dictionary<string, KeyValuePair<DateTime, Release>>();
        /// The exact file behind a game, with its size and, where its makers publish one, its checksum.
        static Release FileOf(Item i, bool again)
        {
            KeyValuePair<DateTime, Release> k;
            lock (files) if (!again && files.TryGetValue(i.id, out k) && (DateTime.UtcNow - k.Key).TotalHours < 1) return k.Value;
            Release r;
            if (i.repo != "") try { r = Center.GitHub(i.repo, i.asset, null, 1); } catch (UserError) { throw new UserError("Its makers have no file for it in their newest releases. Have a look at its page."); }
            else r = new Release { url = i.url, file = i.file, size = i.size > 0 ? i.size : Measure(i), page = i.page, version = i.version, hash = i.hash };
            lock (files) files[i.id] = new KeyValuePair<DateTime, Release>(DateTime.UtcNow, r);
            return r;
        }
        public static Release Renew(string id) { var i = One(id); return Gettable(i) ? FileOf(i, true) : null; }

        static string Why(WebException e) { return e.Response == null ? "Couldn't reach the source to look at the file. Check that you're online and try again." : Center.Paused(e) ? "GitHub has had enough questions from this connection for now. Try again in an hour." : "The source doesn't have the file right now."; }

        public static object Show(string id)
        {
            var i = One(id);
            List<Item> also; Now().also.TryGetValue(id, out also);
            Release r = null; string trouble = "";
            if (Gettable(i))
                try { r = FileOf(i, false); }
                catch (WebException e) { trouble = Why(e); }
                catch (UserError e) { trouble = e.Message; }
            var sys = Systems.Get(i.sys);
            return new
            {
                i.id, i.title, i.sys, sysName = sys.Name, dev = First(i, also, x => x.dev), pub = First(i, also, x => x.pub), genre = First(i, also, x => x.genre), date = First(i, also, x => x.date), desc = First(i, also, x => x.desc), i.license, i.kind, i.why, i.demo, pop = Math.Max(i.pop, also == null ? 0 : also.Max(x => x.pop)), i.page, site = First(i, also, x => x.site), code = First(i, also, x => x.code), i.source, i.src, i.good, i.bad, i.agree, core = cores.ContainsKey(i.id) ? cores[i.id] : "", trouble,
                also = also == null ? null : also.Select(x => new { x.id, x.source, x.page, x.kind }).ToArray(), same = also == null ? null : also.Select(x => x.id).ToArray(),
                link = Gettable(i) ? FileLink(i, r) : "",
                pics = (i.pics.Count > 0 || also == null ? i.pics : also.Select(x => x.pics).FirstOrDefault(p => p.Count > 0) ?? i.pics).Select(p => App.Hash(p)).ToArray(), to = Path.Combine(Center.Place("games"), FolderOf(sys)),
                file = r == null ? null : new { r.file, r.size, r.version, r.at, proof = r.hash != "", host = new Uri(r.url).Host }
            };
        }

        /// How big a file is. A source that is only slow doesn't stop a download: that is tried again, and checked against its checksum.
        static long Measure(Item i)
        {
            try { return Downloads.SizeOf(i.url); }
            catch (WebException e) { if (e.Response == null && e.Status == WebExceptionStatus.Timeout && i.hash != "") return 0; throw; }
        }
        static string FileLink(Item i, Release r) { return r != null ? r.url : i.url; }

        public static void Get(string id, bool agreed)
        {
            var i = One(id);
            if (i.kind == "page") throw new UserError("This game has to be fetched from its own page.");
            if (i.agree != "" && !agreed) throw new UserError("To get this game, tick the box to agree first.");
            if (i.kind == "info") throw new UserError("This game can't be downloaded from here. " + i.why);
            lock (App.Gate) { var g = App.Data.games.FirstOrDefault(x => x.from == id && File.Exists(Game.Disk(x.path))); if (g != null) throw new UserError(g.title + " is already in your library."); }
            Release r;
            try { r = FileOf(i, false); } catch (WebException e) { throw new UserError(Why(e)); }
            Downloads.Add(new Job { kind = "game", what = id, title = i.title, url = r.url, file = r.file, page = i.page, hash = r.hash, size = r.size, version = r.version, released = r.at, sys = i.sys, license = i.license, to = Center.Place("games") });
        }

        /// A picture from the store, fetched once, redrawn small and kept.
        public static byte[] Picture(string key)
        {
            string f = Path.Combine(Folder, "pics", key + ".img"), url;
            if (File.Exists(f)) return File.ReadAllBytes(f);
            if (!Now().pics.TryGetValue(key, out url)) return null;
            try
            {
                byte[] b = Small(Downloads.Read(url, 12 << 20));
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                string tmp = f + Guid.NewGuid().ToString("N");
                File.WriteAllBytes(tmp, b);
                try { File.Move(tmp, f); } catch (IOException) { File.Delete(tmp); } // someone else was quicker
                return b;
            }
            catch (WebException) { return null; }
            catch (UserError) { return null; }
            catch (ArgumentException) { return null; } // not a picture after all
            catch (System.Runtime.InteropServices.ExternalException) { return null; }
        }
        static byte[] Small(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            using (var src = Image.FromStream(ms))
            using (var to = new MemoryStream())
            {
                bool pixels = Math.Max(src.Width, src.Height) <= 400;
                double k = pixels ? 1 : Math.Min(1, 900.0 / Math.Max(src.Width, src.Height));
                using (var b = new Bitmap(Math.Max(1, (int)(src.Width * k)), Math.Max(1, (int)(src.Height * k))))
                {
                    using (var g = Graphics.FromImage(b)) { if (!pixels) g.Clear(Color.White); g.InterpolationMode = pixels ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(src, 0, 0, b.Width, b.Height); }
                    if (pixels) b.Save(to, ImageFormat.Png);
                    else using (var q = new EncoderParameters(1)) { q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 86L); b.Save(to, ImageCodecInfo.GetImageEncoders().First(e => e.MimeType == "image/jpeg"), q); }
                }
                return to.ToArray();
            }
        }

        // ---------- into the library ----------

        static string FolderOf(Sys s) { return s.Name.Split('/')[0].Trim(); }

        static bool Has(byte[] h, int at, params byte[] want) { return h.Length >= at + want.Length && want.Select((b, n) => h[at + n] == b).All(x => x); }

        static byte[] Bit(string path, long at, int len)
        {
            using (var s = File.OpenRead(path))
            {
                var b = new byte[len];
                if (at < 0) at += s.Length;
                if (at < 0 || at + len > s.Length) return b;
                s.Position = at; int n = 0, r;
                while (n < len && (r = s.Read(b, n, len - n)) > 0) n += r;
                return b;
            }
        }
        /// Whether a DS game's header matches the checksum at its end.
        static bool HeadSum(byte[] h)
        {
            int c = 0xFFFF;
            for (int i = 0; i < 0x15E; i++) { c ^= h[i]; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xA001 : c >> 1; }
            return h[0x15] == 0 && h.Any(b => b != 0) && c == (h[0x15E] | h[0x15F] << 8);
        }
        static string Ascii(byte[] b) { return Encoding.ASCII.GetString(b); }

        /// What a downloaded game may be called for each console, when that isn't settled by its ending alone.
        static string[] Endings(string sys)
        {
            switch (sys)
            {
                case "md": return new[] { "md", "gen", "smd", "bin" };
                case "a26": return new[] { "a26", "bin" };
                case "gba": return new[] { "gba", "agb", "bin" };
                case "gc": case "wii": return new[] { "dol" };
                case "ps1": return new[] { "exe", "psexe", "iso" };
                case "ps2": return new[] { "elf" };
                case "psp": return new[] { "pbp" };
                case "3ds": return new[] { "3dsx" };
                case "cpc": return new[] { "dsk", "cdt" };
                case "c64": return new[] { "d64", "t64", "tap", "prg", "crt" };
                case "msx": return new[] { "rom", "dsk", "mx1", "mx2" };
                case "arduboy": return new[] { "hex", "arduboy" };
                case "wasm4": return new[] { "wasm" };
                default: return Systems.Get(sys).Ext;
            }
        }

        /// Whether a file really is a game for this console, going by what is in it. Returns the ending it should have, or null.
        static string Proper(string sys, string path, string ext, bool proven)
        {
            byte[] logo = { 0x24, 0xFF, 0xAE, 0x51 }, h = Downloads.Head(path);
            long size = new FileInfo(path).Length;
            string kind = Downloads.Kind(h);
            if (kind == "exe" || kind != "" && sys != "arcade" || h.Length > 0 && h[0] == '<' && h.Length > 1 && (h[1] == '!' || h[1] == 'h' || h[1] == '?')) return null; // a program for Windows, an archive or a web page
            switch (sys)
            {
                case "gb": case "gbc":
                    if (!Has(h, 0x104, 0xCE, 0xED, 0x66, 0x66) || h.Length < 0x150) return null;
                    // The game says itself whether it needs a Color, or only makes use of one.
                    return h[0x143] == 0xC0 || h[0x143] == 0x80 && (sys == "gbc" || ext == "gbc" || ext == "cgb") ? "gbc" : "gb";
                case "gba": return Has(h, 4, logo) || h.Length > 0xB2 && h[0xB2] == 0x96 || proven && h.Length > 3 && h[3] == 0xEA ? "gba" : null;
                case "nes": return Has(h, 0, (byte)'N', (byte)'E', (byte)'S', 0x1A) ? "nes" : null;
                case "nds": return Has(h, 0xC0, logo) || HeadSum(Bit(path, 0, 0x160)) ? "nds" : null; // some leave the logo out, but the header still has to add up
                case "n64": return Has(h, 0, 0x80, 0x37, 0x12, 0x40) ? "z64" : Has(h, 0, 0x37, 0x80, 0x40, 0x12) ? "v64" : Has(h, 0, 0x40, 0x12, 0x37, 0x80) ? "n64" : null;
                case "md": return h.Length >= 0x110 && Encoding.ASCII.GetString(h, 0x100, 16).Contains("SEGA") ? "md" : proven && ext == "smd" ? "smd" : proven && size % 512 == 0 ? "md" : null;
                case "a26": return size >= 2048 && size <= 512 << 10 && size % 1024 == 0 ? "a26" : null;
                case "snes":
                    int copier = size % 1024 == 512 ? 512 : 0;
                    foreach (int at in new[] { 0x7FDC, 0xFFDC, 0x40FFDC }) { var b = Bit(path, copier + at, 4); if ((b[0] | b[1] << 8) + (b[2] | b[3] << 8) == 0xFFFF) return "sfc"; } // the checksum and its mirror image
                    return proven && size >= 32 << 10 ? "sfc" : null;
                case "sms": case "gg": return new[] { 0x1FF0, 0x3FF0, 0x7FF0 }.Any(at => Ascii(Bit(path, at, 8)) == "TMR SEGA") || proven && size <= 4 << 20 ? sys : null;
                case "ws": var end = Bit(path, -16, 16); return size % 0x10000 == 0 && end[0] == 0xEA ? (end[7] == 1 ? "wsc" : "ws") : null;
                case "3ds": return Has(h, 0, (byte)'3', (byte)'D', (byte)'S', (byte)'X') ? "3dsx" : null;
                case "wiiu": return Has(h, 0, (byte)'W', (byte)'U', (byte)'H', (byte)'B') ? "wuhb" : Has(h, 0, 0x7F, (byte)'E', (byte)'L', (byte)'F') && Has(h, 7, 0xCA, 0xFE) ? "rpx" : null;
                // A program for the GameCube or Wii begins with a table: where its first part is, always right after the table, and where it goes in memory.
                case "gc": case "wii": return h.Length > 0xE4 && Has(h, 0, 0, 0, 1, 0) && (h[0x48] & 0xFE) == 0x80 && (h[0xE0] & 0xFE) == 0x80 ? "dol" : null;
                case "dc": var tail = Bit(path, -8, 8); return tail[3] == 0x80 && tail[1] == 0 && tail[2] == 0 && tail[0] >= 4 && tail[0] <= 6 ? "cdi" : null;
                case "ps1": return Ascii(h).StartsWith("PS-X EXE") ? "psexe" : ext == "iso" && Ascii(Bit(path, 0x8008, 11)) == "PLAYSTATION" ? "iso" : null;
                case "ps2": return Has(h, 0, 0x7F, (byte)'E', (byte)'L', (byte)'F', 1, 1) && Has(h, 0x12, 8, 0) ? "elf" : null;
                case "psp": return Has(h, 0, 0, (byte)'P', (byte)'B', (byte)'P') ? "pbp" : null;
                case "arcade": return kind == "zip" && size > 1024 ? "zip" : null;
                case "zx": return Ascii(h).StartsWith("ZXTape!") ? "tzx" : ext == "tap" && Has(h, 0, 19, 0, 0) ? "tap" : ext == "sna" && (size == 49179 || size == 131103) ? "sna" : ext == "z80" && size > 30 && size <= 200 << 10 ? "z80" : null;
                case "cpc": return Ascii(h).StartsWith("MV - CPC") || Ascii(h).StartsWith("EXTENDED") ? "dsk" : Ascii(h).StartsWith("ZXTape!") ? "cdt" : null;
                case "c64": return Ascii(h).StartsWith("C64-TAPE-RAW") ? "tap" : Ascii(h).StartsWith("C64 CARTRIDGE") ? "crt" : Ascii(h).StartsWith("C64") && ext == "t64" ? "t64" : size == 174848 || size == 175531 || size == 196608 || size == 197376 ? "d64" : null;
                case "sg1000": return proven && ext == "sg" && size >= 8 << 10 && size <= 128 << 10 ? "sg" : null;
                case "arduboy": return ext == "hex" && Regex.IsMatch(Ascii(h), @"^:10[0-9A-Fa-f]{40}\r?\n:") ? "hex" : null;
                case "wasm4": return Has(h, 0, 0, (byte)'a', (byte)'s', (byte)'m', 1, 0, 0, 0) ? "wasm" : null;
            }
            return null;
        }

        /// PSP games are a folder: the program, and the pictures and sounds it looks for beside it.
        static string PspFolder(string from, string dir, string name)
        {
            string to = Path.Combine(dir, name), top = Path.GetDirectoryName(from);
            for (int n = 2; Directory.Exists(to); n++) to = Path.Combine(dir, name + " [" + n + "]");
            string part = to + ".part";
            if (Directory.Exists(part)) Directory.Delete(part, true); // only ever left by an earlier try of ours
            foreach (var f in Directory.GetFiles(top, "*", SearchOption.AllDirectories))
            {
                if (f != from && (Downloads.Kind(Downloads.Head(f, 8)) == "exe" || Regex.IsMatch(f, @"\.(exe|dll|bat|cmd|ps1|vbs|js|lnk|scr|msi|com|url)$", RegexOptions.IgnoreCase))) continue; // nothing Windows could run
                string at = Path.Combine(part, f == from ? "EBOOT.PBP" : f.Substring(top.Length + 1));
                Directory.CreateDirectory(Downloads.Long(Path.GetDirectoryName(at)));
                File.Copy(Downloads.Long(f), Downloads.Long(at), true);
            }
            Directory.Move(part, to);
            return Path.Combine(to, "EBOOT.PBP");
        }

        /// An adventure game for ScummVM is a folder too. A small file with its short name marks it, and is what the library lists.
        static string Adventure(string staging, string dir, string name, string mark)
        {
            string top = staging;
            while (Directory.GetFiles(top).Length == 0 && Directory.GetDirectories(top).Length == 1) top = Directory.GetDirectories(top)[0];
            var files = Directory.GetFiles(top, "*", SearchOption.AllDirectories);
            if (files.Length == 0) throw new BadFile("The download is empty, so nothing was added.");
            string to = Path.Combine(dir, name);
            for (int n = 2; Directory.Exists(to); n++) to = Path.Combine(dir, name + " [" + n + "]");
            string part = to + ".part";
            if (Directory.Exists(part)) Directory.Delete(part, true); // only ever left by an earlier try of ours
            foreach (var f in files)
            {
                if (Downloads.Kind(Downloads.Head(f, 8)) == "exe" || Regex.IsMatch(f, @"\.(exe|dll|bat|cmd|ps1|vbs|js|lnk|scr|msi|com|url)$", RegexOptions.IgnoreCase)) continue; // nothing Windows could run
                string at = Path.Combine(part, f.Substring(top.Length + 1));
                Directory.CreateDirectory(Downloads.Long(Path.GetDirectoryName(at)));
                File.Copy(Downloads.Long(f), Downloads.Long(at), true);
            }
            File.WriteAllText(Path.Combine(part, name + ".scummvm"), mark);
            Directory.Move(part, to);
            return Path.Combine(to, name + ".scummvm");
        }

        public static void Finish(Job j, string file, string staging)
        {
            var i = One(j.what);
            string ext = j.file.Substring(j.file.LastIndexOf('.') + 1).ToLowerInvariant(), kind = Downloads.Kind(Downloads.Head(file)), from = file, more = "";
            var ends = Endings(i.sys);
            bool story = i.sys == "scummvm";
            if (story) { if (kind != "zip") throw new BadFile("What arrived isn't the game's archive, so it was thrown away. Press Retry to get it again."); Downloads.Unpack(file, staging); }
            else if ((kind == "zip" || kind == "7z") && i.sys != "arcade")
            {
                Downloads.Unpack(file, staging);
                var fit = Directory.GetFiles(staging, "*", SearchOption.AllDirectories).Where(f => ends.Contains(Path.GetExtension(f).TrimStart('.').ToLowerInvariant()) && Downloads.Kind(Downloads.Head(f, 8)) != "exe" && !f.Contains("__MACOSX")).ToList();
                from = i.sys == "psp" ? fit.OrderByDescending(f => Path.GetFileName(f).Equals("EBOOT.PBP", StringComparison.OrdinalIgnoreCase)).ThenBy(f => f.Contains("%") ? 1 : 0).ThenByDescending(f => new FileInfo(f).Length).FirstOrDefault()
                    : fit.OrderByDescending(f => new FileInfo(f).Length).Take(20).FirstOrDefault(f => Proper(i.sys, f, Path.GetExtension(f).TrimStart('.').ToLowerInvariant(), false) != null) ?? fit.OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault(); // some archives hold the game twice, once for special hardware
                if (from == null) throw new BadFile("There is no " + Systems.Get(i.sys).Name + " game in this download, so nothing was added.");
                ext = Path.GetExtension(from).TrimStart('.').ToLowerInvariant();
                if (i.sys == "3ds" && Directory.GetFiles(staging, "*", SearchOption.AllDirectories).Count(f => !Regex.IsMatch(f, @"\.(3dsx|cia|smdh|txt|md|pdf|png|jpg|html?|xml|3ds)$|LICEN|README|COPYING", RegexOptions.IgnoreCase)) > 0) more = "Its download also has files meant for the console's SD card. If it doesn't start, look at its page.";
            }
            var info = new FileInfo(from);
            string proper = story ? "scummvm" : Proper(i.sys, from, ext, j.proven == 1);
            if (proper == null) throw new BadFile("What arrived isn't a working game file for " + Systems.Get(i.sys).Name.Split('/')[0].Trim() + ", so it was thrown away. Press Retry to get it again.");
            var sys = Systems.All.FirstOrDefault(s => s.Ext.Contains(proper) && proper != "tap") ?? Systems.Get(i.sys);

            // The very same file may be on the shelf already.
            List<Game> same; lock (App.Gate) same = App.Data.games.Where(g => g.size == info.Length && !Game.Packed(g.path)).ToList();
            string print = Print(from);
            var twin = same.FirstOrDefault(g => File.Exists(g.path) && Print(g.path) == print);
            if (twin != null) { lock (App.Gate) if (twin.from == "") twin.from = i.id; App.Save(); j.game = twin.id; j.where = twin.path; j.note = "You already had this game, so it wasn't added again"; return; }

            string place = Path.GetFullPath(j.to), dir = Path.Combine(place, FolderOf(sys)), name = Center.Clean(i.title.Replace(": ", " - "));
            var tv = Regex.Match(j.file, @"_(NTSC|PAL60|PAL|SECAM)\b"); // Stella reads the television standard from the name
            if (tv.Success) name += " (" + tv.Groups[1].Value + ")";
            if (i.sys == "arcade") name = Path.GetFileNameWithoutExtension(j.file); // arcade emulators know a game by its file's name
            if (name == "") name = i.id;
            if (name.Length > 100) name = name.Substring(0, 100).Trim();
            Directory.CreateDirectory(dir);
            string to;
            if (story) to = Adventure(staging, dir, name, i.id.Substring(i.id.IndexOf('-') + 1));
            else if (i.sys == "psp") to = PspFolder(from, dir, name);
            else
            {
                to = Path.Combine(dir, name + "." + proper); string part = to + ".part";
                if (i.sys == "arcade" && File.Exists(to)) throw new UserError("There is already a different " + name + ".zip in " + dir + ". Arcade games have to keep that exact name, so move the other one first.");
                for (int n = 2; File.Exists(to); n++) to = Path.Combine(dir, name + " [" + n + "]." + proper); // never over another file
                File.Copy(from, part, true);
                File.Move(part, to);
            }
            bool under; lock (App.Gate) under = App.Data.folders.Any(f => (to + "\\").StartsWith(f.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
            if (!under) App.AddFolder(place);
            j.where = to;
            Scanner.Scan();
            Game now; string id = App.Hash(to.ToLowerInvariant());
            lock (App.Gate) { now = App.Data.games.FirstOrDefault(g => g.id == id); if (now != null) now.from = i.id; }
            if (now == null) throw new UserError("The game was saved, but it isn't showing up. Press Rescan library.");
            Fill(now);
            j.game = now.id; j.sys = now.sys; if (more != "") j.note = more;
            App.Save();
            App.Background("Checking your shelves", Scanner.Refresh); // also starts watching a folder that is new
        }

        static string Print(string path) { try { using (var sha = SHA256.Create()) using (var s = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(s)); } catch (IOException) { return Guid.NewGuid().ToString(); } }

        /// Gives a game what the store knows about it. Anything already there, or changed by hand, is left as it is.
        public static void Fill(Game g)
        {
            Item i;
            try { i = One(g.from); } catch (UserError) { return; }
            lock (App.Gate)
            {
                Action<string, string, string, Action<string>> put = (k, was, v, set) => { if (was == "" && v != "" && !g.edited.Contains(k)) set(v); };
                if (!g.customTitle) g.title = i.title; List<Item> also; Now().also.TryGetValue(i.id, out also);
                put("dev", g.dev, First(i, also, x => x.dev), v => g.dev = v); put("pub", g.pub, First(i, also, x => x.pub), v => g.pub = v); put("genre", g.genre, First(i, also, x => x.genre), v => g.genre = v); put("date", g.date, First(i, also, x => x.date), v => g.date = v); put("desc", g.desc, First(i, also, x => x.desc), v => g.desc = v);
                g.infoAt = DateTime.UtcNow.ToString("o");
            }
            for (int n = 0; n < Math.Min(3, i.pics.Count); n++)
            {
                if (n == 0 ? g.customArt || g.art == "box" : n == 1 ? g.shot > 0 : g.titleShot > 0) continue;
                byte[] b = Picture(App.Hash(i.pics[n]));
                if (b == null) continue;
                try { Art.SaveBox(b, g.id + (n == 0 ? "" : n == 1 ? "-shot" : "-title")); } catch (ArgumentException) { continue; }
                lock (App.Gate) if (n == 0) { g.art = "box"; g.artV++; g.artFrom = "*store"; g.artAt = DateTime.UtcNow.ToString("o"); } else if (n == 1) g.shot = 1; else g.titleShot = 1;
            }
        }
    }

    public static partial class App
    {
        static object ShopApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "store": return Shop.List();
                case "storegame": return Shop.Show(Str(a, "id"));
                case "storeget": Shop.Get(Str(a, "id"), Str(a, "agree") == "True"); return State();
                case "sources": return Sources.Show();
                case "sourceset": Sources.Set(Str(a, "id"), Str(a, "on") == "True"); return Sources.Show();
                case "sourceread": if (Str(a, "id") == "*") foreach (var one in Sources.All.Where(x => Sources.On(x.Id))) Sources.Freshen(one.Id); else Sources.Freshen(Str(a, "id") == "" ? null : Str(a, "id")); return Sources.Show();
            }
            return null;
        }
    }
}

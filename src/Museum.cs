// The Gaming Museum's back room: fetches a game's article once, keeps it, and hands it to the window,
// which picks the exhibits out of it (see ui/museum.js). Nothing here writes or rewords history.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    /// Something the person wrote on a museum page. Kept apart from sourced history.
    public class Memo { public string id = "", kind = "note", text = "", src = "", url = "", at = ""; }
    /// A picture the person added. The file is data/museum/mine/<id>.jpg.
    public class Pic { public string id = "", kind = "screenshot", caption = "", at = ""; }
    /// A museum page that was opened: a game's id, or "w:" and an article title for games not in the library.
    public class Visit { public string key = "", title = "", sys = "", at = ""; }

    public static class Museum
    {
        public static readonly string[] MemoKinds = { "memory", "discovery", "note", "fact" };
        public static readonly string[] PicKinds = { "screenshot", "front", "back", "media", "manual", "promo", "other" };
        const int KeepDays = 90;
        const string Wiki = "https://en.wikipedia.org/w/api.php?format=json&formatversion=2&", Commons = "https://commons.wikimedia.org/w/api.php?format=json&formatversion=2&";

        static string Dir(string sub) { string d = Path.Combine(App.DataDir, "museum", sub); Directory.CreateDirectory(d); return d; }
        public static string MinePath(string id) { return Path.Combine(Dir("mine"), id + ".jpg"); }

        static readonly Dictionary<string, object> locks = new Dictionary<string, object>();
        static object LockFor(string key) { lock (locks) { object o; if (!locks.TryGetValue(key, out o)) locks[key] = o = new object(); return o; } }

        // ---------- the list that comes with the app ----------
        // Facts from Wikidata (public domain): consoles, their best-known games, and notable release dates.

        static List<string[]> rows;
        public static List<string[]> Rows(string kind)
        {
            lock (LockFor("rows"))
            {
                if (rows == null)
                    using (var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("museum.tsv"), Encoding.UTF8))
                        rows = s.ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r').Split('\t')).Where(p => p.Length > 1).ToList();
                return rows.Where(r => r[0] == kind).ToList();
            }
        }

        /// The address of a game's cover on one console, or "" when it is known to have none there.
        public static string CoverKey(string sys, string article) { string n = Covers.Known(sys, article); return n == "" ? "" : App.Hash("cover:" + sys + ":" + n); }
        /// The addresses versions before 2.3 used, whose pictures may belong to another game.
        static string[] OldKeys(string sys, string article) { return new[] { App.Hash("exhibit:" + sys + ":" + article), App.Hash("exhibit2:" + sys + ":" + article) }; }

        /// Clears away covers and "nothing found" marks kept by older versions; right ones are fetched again when they are looked at.
        static void Tidy()
        {
            string done = Path.Combine(Dir("img"), "covers-3.done");
            if (File.Exists(done)) return;
            foreach (var r in Rows("G")) foreach (var s in Split(r[5])) foreach (var k in OldKeys(s, r[2])) foreach (var part in new[] { "", "-shot", "-title" })
            {
                File.Delete(App.CoverPath(k + part));
                File.Delete(Path.Combine(Dir("img"), k + part + ".none"));
            }
            File.WriteAllText(done, "");
        }

        /// Every known game for a console; two pages asking at once download the list only once.
        public static List<KeyValuePair<string, string>> Names(Sys sys) { lock (LockFor("names " + sys.Id)) return Scanner.Known(sys); }

        static bool filling;

        /// Collects the console photos in the background the first time the museum is opened, so they are there when someone scrolls to them.
        static void Fill()
        {
            lock (turn) { if (filling) return; filling = true; }
            var t = new System.Threading.Thread(() =>
            {
                try
                {
                    try { Tidy(); } catch (IOException) { } // next time, then
                    var until = DateTime.UtcNow.AddMinutes(10);
                    foreach (var r in Rows("C").Where(r => r[6] != ""))
                    {
                        string key = Register(Thumb(r[6]));
                        bool later = true;
                        while (later && DateTime.UtcNow < until) { Picture(key, out later); if (later) System.Threading.Thread.Sleep(3000); }
                    }
                }
                catch (Exception) { } // they are asked for again when looked at
                lock (turn) filling = false;
            });
            t.IsBackground = true;
            t.Start();
        }

        public static object Hall()
        {
            Fill();
            return new
            {
                consoles = Rows("C").Select(r => new { sys = r[1], article = r[2], gen = int.Parse(r[3]), launch = r[4], maker = r[5], img = Register(r[6] == "" ? "" : Thumb(r[6])), file = r[6], credit = r[7] }).ToArray(),
                games = Rows("G").Select(r => new { title = r[1], article = r[2], date = r[3], rank = int.Parse(r[4]), sys = Split(r[5]), dev = r[6], pub = r[7], known = Split(r[8]), covers = Split(r[5]).Select(s => CoverKey(s, r[2])).ToArray() }).ToArray(),
                events = Rows("E").Select(r => new { date = r[1], kind = r[2], title = r[3], article = r[4], place = r[5] }).ToArray(),
                releases = Rows("R").Select(r => new[] { r[1], r[2], r[3], r[4] }).ToArray() // article, date, regions, systems
            };
        }

        /// Where Commons keeps a 960 pixel copy of a file.
        static string Thumb(string file)
        {
            string f = file.Replace(' ', '_'), h;
            using (var md5 = System.Security.Cryptography.MD5.Create()) h = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(f))).Replace("-", "").ToLowerInvariant();
            f = Uri.EscapeDataString(f);
            return "https://upload.wikimedia.org/wikipedia/commons/thumb/" + h[0] + "/" + h.Substring(0, 2) + "/" + f + "/960px-" + f;
        }

        static string[] Split(string s) { return s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); }

        // Which cover an address stands for: its console, and its name in the collection.
        static Dictionary<string, string[]> covers;
        static string[] CoverRow(string key)
        {
            lock (LockFor("coverrows"))
            {
                if (covers == null) { covers = new Dictionary<string, string[]>(); foreach (var r in Rows("G")) foreach (var s in Split(r[5])) { string k = CoverKey(s, r[2]); if (k != "") covers[k] = new[] { s, Covers.Known(s, r[2]) }; } }
                string[] row; return covers.TryGetValue(key, out row) ? row : null;
            }
        }

        /// Box art for a well-known game that isn't in the library, from the same collection as the library's own covers.
        public static byte[] Cover(string key, string part)
        {
            var row = CoverRow(key);
            if (row == null) return null;
            string name = key + part, file = App.CoverPath(name), none = Path.Combine(Dir("img"), name + ".none");
            lock (LockFor("cover " + key))
            {
                if (File.Exists(file)) return File.ReadAllBytes(file);
                bool may; lock (App.Gate) may = App.Data.autoArt;
                if (!may || File.Exists(none) && File.GetLastWriteTimeUtc(none) > DateTime.UtcNow.AddDays(-30)) return null;
                try
                {
                    byte[] img;
                    img = Scanner.First(Covers.Repo(Systems.Get(row[0])) + (part == "-shot" ? "Named_Snaps/" : part == "-title" ? "Named_Titles/" : "Named_Boxarts/"), new List<string> { row[1] }, 1);
                    if (img != null) { Art.SaveBox(img, name); return File.ReadAllBytes(file); }
                    File.WriteAllText(none, "");
                }
                catch (WebException) { }      // offline: the page shows a plain case instead
                catch (ArgumentException) { } // not a readable picture
                return null;
            }
        }

        // ---------- articles ----------

        public static string ArticleOf(string address)
        {
            var m = Regex.Match(address ?? "", @"^https?://en\.(?:m\.)?wikipedia\.org/wiki/([^?#]+)", RegexOptions.IgnoreCase);
            return m.Success ? Uri.UnescapeDataString(m.Groups[1].Value).Replace('_', ' ').Trim() : "";
        }

        static string ArticleFile(string title) { return Path.Combine(Dir("articles"), App.Hash(title) + ".gz"); }

        static Dictionary<string, object> Kept(string title)
        {
            string f = ArticleFile(title);
            if (!File.Exists(f)) return null;
            try
            {
                using (var z = new GZipStream(File.OpenRead(f), CompressionMode.Decompress))
                using (var r = new StreamReader(z, Encoding.UTF8))
                    return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, object>>(r.ReadToEnd());
            }
            catch (Exception) { return null; } // a half-written or damaged copy is simply fetched again
        }

        static void Keep(string title, object page)
        {
            string f = ArticleFile(title), tmp = f + ".tmp";
            using (var z = new GZipStream(File.Create(tmp), CompressionMode.Compress))
            {
                byte[] b = Encoding.UTF8.GetBytes(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(page));
                z.Write(b, 0, b.Length);
            }
            File.Delete(f);
            File.Move(tmp, f);
        }

        /// The article, from the kept copy when there is a recent one. Null means it hasn't been fetched and we were not allowed to ask.
        public static Dictionary<string, object> Read(string title, bool again, bool mayAsk)
        {
            lock (LockFor("article " + title))
            {
                var kept = Kept(title);
                // a copy whose pictures or dates couldn't be fetched is completed soon after, not kept for months
                bool fresh = kept != null && File.GetLastWriteTimeUtc(ArticleFile(title)) > (kept.ContainsKey("partial") ? DateTime.UtcNow.AddMinutes(-5) : DateTime.UtcNow.AddDays(-KeepDays));
                if (fresh && !again || !mayAsk) return kept;
                try
                {
                    var page = Fetch(title);
                    Keep(title, page);
                    return page;
                }
                catch (WebException)
                {
                    if (kept == null) throw;
                    kept["old"] = true;
                    return kept;
                }
            }
        }

        static Dictionary<string, object> Fetch(string title)
        {
            var got = Info.Json(Wiki + "action=parse&prop=text%7Crevid%7Cproperties&redirects=1&disableeditsection=1&disabletoc=1&page=" + Uri.EscapeDataString(title));
            string html = Info.Text(got, "parse", "text"), name = Info.Text(got, "parse", "title"), item = Info.Text(got, "parse", "properties", "wikibase_item");
            var page = new Dictionary<string, object> { { "title", name }, { "rev", Info.Text(got, "parse", "revid") }, { "at", DateTime.UtcNow.ToString("o") } };
            if (html == "")
            {
                string why = Info.Text(got, "error", "code");
                if (why != "missingtitle" && why != "invalidtitle" && why != "pagecannotexist") throw new WebException("The article came back empty."); // a hiccup, not an answer
                page["missing"] = true; page["title"] = title; return page;
            }
            html = Regex.Replace(html, "<style.*?</style>|<!--.*?-->|<link[^>]*>", "", RegexOptions.Singleline);
            var end = Regex.Match(html, "<div role=\"navigation\"|<div class=\"navbox"); // link boxes at the bottom, not part of the story
            if (end.Success && end.Index > 2000) html = html.Substring(0, end.Index);
            page["html"] = html;
            page["dates"] = new object[0];
            page["awards"] = new object[0];
            page["images"] = new object[0];
            string shelf = "";
            try { if (item != "") shelf = Facts(item, page); } catch (WebException) { page["partial"] = true; } // the article alone is still worth showing
            try { page["images"] = Images(html, shelf); } catch (WebException) { page["partial"] = true; }
            return page;
        }

        /// Release dates with places and platforms, and awards, from Wikidata. Returns the game's category on Wikimedia Commons.
        static string Facts(string item, Dictionary<string, object> page)
        {
            const string api = "https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&";
            var claims = Info.Dig(Info.Json(api + "props=claims&ids=" + item), "entities", item, "claims");
            Func<object, string, List<string>> also = (c, p) => Info.Items(Info.Dig(c, "qualifiers", p)).Select(q => Info.Text(q, "datavalue", "value", "id")).Where(i => i != "").ToList();
            Func<object, string> time = v =>
            {
                var m = Regex.Match(Info.Text(v, "datavalue", "value", "time"), @"^\+(\d{4})-(\d\d)-(\d\d)T");
                string p = Info.Text(v, "datavalue", "value", "precision");
                return !m.Success ? "" : m.Groups[1].Value + (p == "11" || p == "10" ? "-" + m.Groups[2].Value : "") + (p == "11" ? "-" + m.Groups[3].Value : "");
            };
            var dates = Info.Items(Info.Dig(claims, "P577")).Where(c => Info.Text(c, "rank") != "deprecated").Select(c => new { date = time(Info.Dig(c, "mainsnak")), places = also(c, "P291"), on = also(c, "P400") }).Where(d => d.date != "").ToList();
            var awards = Info.Items(Info.Dig(claims, "P166")).Select(c => new { id = Info.Text(c, "mainsnak", "datavalue", "value", "id"), year = Info.Items(Info.Dig(c, "qualifiers", "P585")).Select(time).FirstOrDefault() ?? "" }).Where(a => a.id != "").ToList();
            var ids = dates.SelectMany(d => d.places.Concat(d.on)).Concat(awards.Select(a => a.id)).Distinct().Take(50).ToList();
            var names = new Dictionary<string, string>();
            if (ids.Count > 0)
            {
                var ents = Info.Dig(Info.Json(api + "props=labels&languages=en&ids=" + string.Join("%7C", ids)), "entities");
                foreach (var i in ids) names[i] = Info.Text(ents, i, "labels", "en", "value");
            }
            Func<List<string>, string> say = l => string.Join(", ", l.Where(names.ContainsKey).Select(i => names[i]).Where(n => n != ""));
            page["dates"] = dates.Select(d => new Dictionary<string, object> { { "date", d.date }, { "place", say(d.places) }, { "on", say(d.on) } }).ToArray();
            page["awards"] = awards.Where(a => names.ContainsKey(a.id) && names[a.id] != "").Select(a => new Dictionary<string, object> { { "name", names[a.id] }, { "year", a.year == "" ? "" : a.year.Substring(0, 4) } }).ToArray();
            page["item"] = item;
            return Info.Items(Info.Dig(claims, "P373")).Select(c => Info.Text(c, "mainsnak", "datavalue", "value")).FirstOrDefault() ?? "";
        }

        /// Freely licensed pictures only: those the article borrows from Wikimedia Commons, and the game's own category there.
        /// Pictures Wikipedia itself hosts under fair use are left where they are.
        static object[] Images(string html, string shelf)
        {
            var files = new List<string>();
            foreach (Match m in Regex.Matches(html, "<img[^>]*?src=\"//(?:upload|thumb)\\.wikimedia\\.org/wikipedia/commons/(?:thumb/)?\\w/\\w\\w/([^/\"?]+)[^>]*?>"))
            {
                var w = Regex.Match(m.Value, " width=\"(\\d+)\"");
                if (w.Success && int.Parse(w.Groups[1].Value) >= 70) files.Add(Uri.UnescapeDataString(m.Groups[1].Value).Replace('_', ' '));
            }
            const string info = "prop=imageinfo&iiprop=url%7Cextmetadata%7Csize%7Cmime&iiurlwidth=1280&iiextmetadatafilter=LicenseShortName%7CArtist%7CImageDescription%7CLicenseUrl";
            var pages = new List<object>();
            var want = files.Where(Usable).Distinct().Take(20).ToList();
            if (want.Count > 0) pages.AddRange(Info.Items(Info.Dig(Info.Json(Commons + "action=query&" + info + "&titles=" + Uri.EscapeDataString(string.Join("|", want.Select(f => "File:" + f)))), "query", "pages")).OrderBy(p => want.IndexOf(Info.Text(p, "title").Substring(5))));
            if (shelf != "") pages.AddRange(Info.Items(Info.Dig(Info.Json(Commons + "action=query&" + info + "&generator=categorymembers&gcmtype=file&gcmlimit=30&gcmtitle=" + Uri.EscapeDataString("Category:" + shelf)), "query", "pages")).Where(p => Usable(Info.Text(p, "title"))).Take(12));
            Func<object, string, string> meta = (i, k) => { string t = WebUtility.HtmlDecode(Regex.Replace(Info.Text(i, "extmetadata", k, "value"), "<[^>]+>", " ")); t = Regex.Replace(t, @"\s+", " ").Trim(); return t.Length > 220 ? t.Substring(0, 217) + "..." : t; };
            return pages.GroupBy(p => Info.Text(p, "title")).Select(g => new { name = g.Key, i = Info.Items(Info.Dig(g.First(), "imageinfo")).FirstOrDefault() })
                .Where(x => x.i != null && Regex.IsMatch(Info.Text(x.i, "mime"), "^image/(jpeg|png|webp)$") && Size(x.i, "width") >= 160 && Size(x.i, "height") >= 120)
                .Select(x => (object)new Dictionary<string, object>
                {
                    { "file", Path.GetFileNameWithoutExtension(x.name.Substring(5).Replace(':', ' ').Replace('/', ' ').Replace('"', ' ')) },
                    { "raw", x.name.Substring(5) },
                    { "img", Register(Info.Text(x.i, "thumburl") != "" ? Info.Text(x.i, "thumburl") : Info.Text(x.i, "url")) },
                    { "about", meta(x.i, "ImageDescription") }, { "by", meta(x.i, "Artist") }, { "license", meta(x.i, "LicenseShortName") },
                    { "page", Info.Text(x.i, "descriptionurl") }, { "w", Size(x.i, "width") }, { "h", Size(x.i, "height") }
                }).ToArray();
        }
        static int Size(object o, string k) { int n; int.TryParse(Info.Text(o, k), out n); return n; }
        static bool Usable(string f)
        {
            return Regex.IsMatch(f, @"\.(jpe?g|png|webp)$", RegexOptions.IgnoreCase) && !Regex.IsMatch(f, @"cosplay|costume|tattoo|graffiti|signature|\bflag\b|\bmap\b|qr code|sound-?icon|crystal|\bicon\b", RegexOptions.IgnoreCase);
        }

        // ---------- pictures from Wikimedia Commons, fetched when first looked at ----------

        /// Notes an address we found ourselves and returns its key. Only these addresses can ever be fetched for a picture.
        public static string Register(string url)
        {
            if (!Regex.IsMatch(url, @"^https://((upload|thumb|commons)\.wikimedia\.org/|en\.wikipedia\.org/wiki/Special:FilePath/)")) return "";
            string key = App.Hash(url), f = Path.Combine(Dir("img"), key + ".url");
            lock (LockFor("img " + key)) if (!File.Exists(f)) File.WriteAllText(f, url);
            return key;
        }

        static readonly object turn = new object();
        static DateTime last, rest; // when the last picture was asked for, and until when the site wants to be left alone

        public static byte[] Picture(string key, out bool later)
        {
            later = false;
            string f = Path.Combine(Dir("img"), key + ".img"), from = Path.Combine(Dir("img"), key + ".url");
            lock (LockFor("img " + key))
            {
                if (File.Exists(f)) return File.ReadAllBytes(f);
                if (!File.Exists(from)) return null;
                bool may; lock (App.Gate) may = App.Data.autoArt;
                if (!may) return null;
                    try
                    {
                        byte[] b;
                        lock (turn) // one at a time with a pause between, as Wikimedia asks
                        {
                            if (DateTime.UtcNow < rest) { later = true; return null; }
                            int wait = 900 - (int)(DateTime.UtcNow - last).TotalMilliseconds;
                            if (wait > 0) System.Threading.Thread.Sleep(Math.Min(wait, 900));
                            try { b = Scanner.Get(File.ReadAllText(from), Info.Agent); }
                            catch (WebException e)
                            {
                                var r = e.Response as HttpWebResponse;
                                double s;
                                later = r != null && ((int)r.StatusCode == 429 || (int)r.StatusCode >= 500);
                                if (later) rest = DateTime.UtcNow.AddSeconds(double.TryParse(r.Headers["Retry-After"], out s) ? Math.Max(4, Math.Min(60, s)) : 8);
                                return null;
                            }
                            finally { last = DateTime.UtcNow; }
                        }
                        Guard.Check(b);
                        File.WriteAllBytes(f, b);
                        return b;
                    }
                    catch (UserError) { return null; }
                    catch (IOException) { return null; }
            }
        }

        public static string TypeOf(byte[] b) { return b[0] == 0xFF ? "image/jpeg" : b[0] == 0x89 ? "image/png" : b[0] == 'R' ? "image/webp" : "application/octet-stream"; }

        // ---------- visits ----------

        public static void Visited(string key, string title, string sys)
        {
            lock (App.Gate)
            {
                App.Data.visits.RemoveAll(v => v.key == key);
                App.Data.visits.Insert(0, new Visit { key = key, title = title, sys = sys, at = DateTime.UtcNow.ToString("o") });
                if (App.Data.visits.Count > 24) App.Data.visits.RemoveRange(24, App.Data.visits.Count - 24);
            }
            App.Save();
        }
    }

    public static partial class App
    {
        /// Requests from the museum pages. Returns null for anything else.
        static object MuseumApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "museumhall": return Museum.Hall();
                case "museumvisit":
                    Museum.Visited(Cut(Str(a, "key"), 220), Cut(Str(a, "title"), 200), Cut(Str(a, "sys"), 12));
                    return State();
                case "museum":
                    {
                        string id = Str(a, "id"), title = Cut(Str(a, "title"), 200);
                        bool go = Str(a, "go") == "True", again = Str(a, "again") == "True", may;
                        Game g = id == null ? null : Find(id);
                        lock (Gate) may = go || again || Data.autoInfo;
                        try
                        {
                            if (g != null)
                            {
                                if (g.wiki == "" && may && (go || again || g.infoAt == "")) Info.One(g);
                                title = Museum.ArticleOf(g.wiki);
                            }
                            if (title == "") return new { state = g != null && g.infoAt == "" && !may ? "off" : "none" };
                            var page = Museum.Read(title, again, may);
                            if (page == null) return new { state = "off" };
                            if (page.ContainsKey("missing")) return new { state = "none" };
                            return new { state = "ok", page };
                        }
                        catch (WebException e)
                        {
                            var r = e.Response as HttpWebResponse;
                            return new { state = r != null && ((int)r.StatusCode == 429 || (int)r.StatusCode >= 500) ? "busy" : "offline" };
                        }
                    }
                case "museumpage": // the person knows better which article a game belongs to
                    {
                        var g = Find(Str(a, "id"));
                        string url = Str(a, "url") ?? "", title = Museum.ArticleOf(url);
                        if (url.Trim() != "" && title == "") throw new UserError("Paste the address of an English Wikipedia article, like https://en.wikipedia.org/wiki/Tetris.");
                        lock (Gate)
                        {
                            g.edited.Remove("wiki");
                            if (title == "") { g.wiki = ""; g.infoAt = ""; }
                            else { g.wiki = "https://en.wikipedia.org/wiki/" + Uri.EscapeDataString(title.Replace(' ', '_')); g.edited.Add("wiki"); }
                        }
                        Save();
                        return State();
                    }
                case "savememo":
                    {
                        var g = Find(Str(a, "id"));
                        string memo = Str(a, "memo") ?? "", text = Cut(Str(a, "text"), 3000), kind = Str(a, "kind") ?? "note";
                        if (text == "") throw new UserError("Write something first.");
                        if (!Museum.MemoKinds.Contains(kind)) throw new UserError("Unknown kind of note.");
                        string from = string.IsNullOrEmpty(Str(a, "url")) ? "" : WebAddress(Str(a, "url")); // checked before anything is stored
                        lock (Gate)
                        {
                            var m = g.memos.FirstOrDefault(x => x.id == memo);
                            if (m == null)
                            {
                                if (g.memos.Count >= 200) throw new UserError("That's 200 notes on one game. Remove one first.");
                                if (kind == "fact" && g.memos.Any(x => x.kind == "fact" && x.text == text)) throw new UserError("You already saved that fact.");
                                g.memos.Insert(0, m = new Memo { id = Guid.NewGuid().ToString("N").Substring(0, 12), at = DateTime.UtcNow.ToString("o") });
                            }
                            m.kind = kind; m.text = text;
                            if (kind == "fact" && a.ContainsKey("src")) { m.src = Cut(Str(a, "src"), 400); m.url = from; }
                        }
                        Save();
                        return State();
                    }
                case "dropmemo":
                    {
                        var g = Find(Str(a, "id"));
                        lock (Gate) g.memos.RemoveAll(m => m.id == Str(a, "memo"));
                        Save();
                        return State();
                    }
                case "editpic":
                    {
                        var g = Find(Str(a, "id"));
                        lock (Gate)
                        {
                            var p = g.pics.FirstOrDefault(x => x.id == Str(a, "pic"));
                            if (p == null) throw new UserError("That picture is no longer here.");
                            p.caption = Cut(Str(a, "caption"), 200);
                            if (Museum.PicKinds.Contains(Str(a, "kind"))) p.kind = Str(a, "kind");
                        }
                        Save();
                        return State();
                    }
                case "droppic":
                    {
                        var g = Find(Str(a, "id"));
                        string pic = Str(a, "pic") ?? "";
                        bool had;
                        lock (Gate) { had = g.pics.RemoveAll(p => p.id == pic) > 0; if (g.backdrop == "pic:" + pic) g.backdrop = ""; }
                        Save();
                        if (had) File.Delete(Museum.MinePath(pic)); // our copy only; the original file was never touched
                        return State();
                    }
            }
            return null;
        }
    }
}

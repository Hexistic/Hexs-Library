// Gaming news from the feeds that publishers offer for reading elsewhere, matched with the games in the library here on this PC.
// Whole feeds are fetched, so no site learns which games someone has. Nothing is written or filled in: what a feed leaves out stays empty.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml;

namespace HexsLibrary
{
    public class Article
    {
        public string id = "", url = "", title = "", text = "", source = "", at = "";
        public bool official;
        public List<string> tags = new List<string>();
    }
    public class NewsStore { public string at = ""; public List<string> failed = new List<string>(); public List<Article> list = new List<Article>(); }

    public static class News
    {
        class Source { public string name, url; public bool official; }
        static Source S(string name, string url, bool official = false) { return new Source { name = name, url = url, official = official }; }

        // Official means the company behind the console says it itself. Everything else is journalism, also when it reports an announcement.
        static readonly Source[] Sources =
        {
            S("PlayStation Blog", "https://blog.playstation.com/feed/", true),
            S("Xbox Wire", "https://news.xbox.com/en-us/feed/", true),
            S("Time Extension", "https://www.timeextension.com/feeds/latest"),
            S("Nintendo Life", "https://www.nintendolife.com/feeds/latest"),
            S("Push Square", "https://www.pushsquare.com/feeds/latest"),
            S("Pure Xbox", "https://www.purexbox.com/feeds/latest"),
            S("IGN", "https://feeds.feedburner.com/ign/games-all"),
            S("GameSpot", "https://www.gamespot.com/feeds/game-news"),
            S("Eurogamer", "https://www.eurogamer.net/feed"),
            S("Video Games Chronicle", "https://www.videogameschronicle.com/feed/"),
            S("Nintendo Everything", "https://nintendoeverything.com/feed/"),
            S("My Nintendo News", "https://mynintendonews.com/feed/"),
            S("GoNintendo", "https://gonintendo.com/feeds/all.xml"),
            S("Gematsu", "https://www.gematsu.com/feed"),
            S("Siliconera", "https://www.siliconera.com/feed/"),
            S("RPG Site", "https://www.rpgsite.net/feed"),
            S("RPGFan", "https://www.rpgfan.com/feed/"),
            S("Hardcore Gaming 101", "https://hardcoregaming101.net/feed/"),
            S("Retro Dodo", "https://retrododo.com/feed/"),
        };

        static readonly object gate = new object(); // one refresh at a time; whoever waits gets the same result
        static NewsStore store;
        static string FileName { get { return Path.Combine(App.DataDir, "news.json"); } }
        static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; }

        public static object Read(bool again)
        {
            lock (gate)
            {
                if (store == null)
                {
                    try { store = File.Exists(FileName) ? Json().Deserialize<NewsStore>(File.ReadAllText(FileName, Encoding.UTF8)) : null; } catch (Exception) { } // it can all be fetched again
                    store = store ?? new NewsStore();
                }
                // Pages ask freely; the sites are asked at most every half hour, or every two minutes when the person insists.
                if (string.CompareOrdinal(store.at, DateTime.UtcNow.AddMinutes(again ? -2 : -30).ToString("o")) < 0) Fetch();
                return Show();
            }
        }

        // ---------- fetching ----------

        static void Fetch()
        {
            var got = new List<Article>();
            var failed = new List<string>();
            Parallel.ForEach(Sources, new ParallelOptions { MaxDegreeOfParallelism = 8 }, s =>
            {
                try { var l = Parse(Download(s.url), s); lock (got) got.AddRange(l); }
                catch (Exception e) { if (!(e is WebException || e is XmlException || e is IOException)) throw; lock (failed) failed.Add(s.name); }
            });
            store.failed = failed.OrderBy(f => f).ToList();
            if (failed.Count == Sources.Length) return; // nothing answered: keep what there is, and try again next time
            store.at = DateTime.UtcNow.ToString("o");
            // Feeds only hold the latest few articles, so older ones are kept for half a year.
            string old = DateTime.UtcNow.AddDays(-180).ToString("o");
            store.list = Unique(got.Concat(store.list)).Where(a => a.at == "" || string.CompareOrdinal(a.at, old) > 0).OrderByDescending(a => a.at, StringComparer.Ordinal).Take(4000).ToList();
            string tmp = FileName + ".tmp";
            File.WriteAllText(tmp, Json().Serialize(store), Encoding.UTF8);
            if (File.Exists(FileName)) File.Replace(tmp, FileName, null); else File.Move(tmp, FileName);
        }

        /// The same address, or the same headline on two sites, is one article. The official one wins, then the one that came first.
        static IEnumerable<Article> Unique(IEnumerable<Article> l)
        {
            var seen = new HashSet<string>();
            foreach (var a in l.OrderByDescending(a => a.official).ThenBy(a => a.at == "" ? "9" : a.at, StringComparer.Ordinal))
            {
                string head = "t:" + Regex.Replace(a.title.ToLowerInvariant(), @"[^\p{L}\p{N}]+", "");
                if (seen.Contains("u:" + a.id) || head.Length > 14 && seen.Contains(head)) continue;
                seen.Add("u:" + a.id); seen.Add(head);
                yield return a;
            }
        }

        static byte[] Download(string url)
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = Info.Agent; r.Timeout = 12000; r.ReadWriteTimeout = 12000;
            r.Accept = "application/rss+xml, application/atom+xml, application/xml, text/xml";
            r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var res = r.GetResponse())
            using (var s = res.GetResponseStream())
            using (var m = new MemoryStream())
            {
                var b = new byte[65536];
                int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 8 << 20) throw new IOException("too large"); }
                return m.ToArray();
            }
        }

        static string Child(XmlNode x, params string[] names)
        {
            foreach (var n in names) foreach (XmlNode c in x.ChildNodes) if (c.LocalName == n && c.InnerText.Trim() != "") return c.InnerText.Trim();
            return "";
        }

        /// Reads RSS and Atom alike.
        static List<Article> Parse(byte[] feed, Source s)
        {
            var doc = new XmlDocument { XmlResolver = null };
            using (var m = new MemoryStream(feed))
            using (var r = XmlReader.Create(m, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, CheckCharacters = false })) doc.Load(r);
            var res = new List<Article>();
            foreach (XmlNode x in doc.SelectNodes("//*[local-name()='item' or local-name()='entry']"))
            {
                string url = Child(x, "link");
                if (url == "") foreach (XmlNode c in x.ChildNodes) if (c.LocalName == "link" && c.Attributes["href"] != null && (c.Attributes["rel"] == null || c.Attributes["rel"].Value == "alternate")) { url = c.Attributes["href"].Value; break; }
                url = Clean(url);
                string title = Plain(Child(x, "title"));
                if (url == "" || title == "") continue;
                var tags = new List<string>();
                foreach (XmlNode c in x.ChildNodes) if (c.LocalName == "category") tags.Add(Plain(c.InnerText != "" ? c.InnerText : c.Attributes["term"] == null ? "" : c.Attributes["term"].Value));
                res.Add(new Article { id = App.Hash(Regex.Replace(url, "^https?://(www\\.)?", "").TrimEnd('/')), url = url, title = Short(title, 300), text = Short(Summary(Child(x, "description", "summary")), 260), source = s.name, official = s.official, at = Date(Child(x, "pubDate", "published", "date", "updated")), tags = tags.Where(t => t != "" && t.Length < 80).Take(40).ToList() });
            }
            return res;
        }

        /// Only web addresses, and without the parts that follow readers around.
        static string Clean(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out u) || u.Scheme != "http" && u.Scheme != "https") return "";
            string q = string.Join("&", u.Query.TrimStart('?').Split('&').Where(p => p != "" && !Regex.IsMatch(p, "^(utm_|fbclid|gclid|ref=|cmp=|ftag=)", RegexOptions.IgnoreCase)));
            return u.GetLeftPart(UriPartial.Path) + (q == "" ? "" : "?" + q);
        }

        static string Plain(string html)
        {
            string s = Regex.Replace(html, @"<(script|style|figure)\b.*?</\1>", " ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            s = Regex.Replace(s, @"<[^>]*>", " ");
            s = WebUtility.HtmlDecode(WebUtility.HtmlDecode(s)); // some feeds do it twice
            return Regex.Replace(Regex.Replace(s, @"<[^>]*>", " "), @"\s+", " ").Trim();
        }
        static string Summary(string html)
        {
            string s = Plain(Regex.Replace(html, @"</(p|h\d|li)>", ". ", RegexOptions.IgnoreCase));
            s = Regex.Replace(s, @"\s+([.,!?;:])", "$1");
            s = Regex.Replace(s, @"([.!?:;,])(\s*\.)+", "$1");
            s = Regex.Replace(s, @"\s*(The post .{5,300} appeared first on .{2,80}\.?|Read the full article( on .{2,60})?|Read more\.?|\[(\.\.\.|\u2026)\]|Continue reading.*)\s*$", "", RegexOptions.IgnoreCase);
            return s.Trim(' ', '.') == "" ? "" : s.Trim();
        }
        static string Short(string s, int max)
        {
            if (s.Length <= max) return s;
            int cut = s.LastIndexOf(' ', max - 3);
            return s.Substring(0, cut > max / 2 ? cut : max - 3).TrimEnd(' ', ',', '.', ';', ':') + "...";
        }

        /// "" when the feed gives no date that can be read. It is never made up.
        static string Date(string s)
        {
            s = Regex.Replace(s, @"\b(UT|UTC|GMT|Z)$", "+0000").Trim();
            s = Regex.Replace(s, @"\bEDT$", "-0400"); s = Regex.Replace(s, @"\b(EST|CDT)$", "-0500"); s = Regex.Replace(s, @"\b(CST|MDT)$", "-0600"); s = Regex.Replace(s, @"\b(MST|PDT)$", "-0700"); s = Regex.Replace(s, @"\bPST$", "-0800");
            s = Regex.Replace(s, @"([+-]\d\d)(\d\d)$", "$1:$2");
            DateTimeOffset d;
            if (!DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out d)) return "";
            return d > DateTimeOffset.UtcNow.AddDays(1) ? "" : d.UtcDateTime.ToString("o");
        }

        // ---------- which games is it about? ----------

        class Name { public string[] words; public string raw; public List<string> games = new List<string>(); public Dictionary<string, int> years = new Dictionary<string, int>(); }

        static object Show()
        {
            var names = new Dictionary<string, List<Name>>(); // by first word
            lock (App.Gate)
                foreach (var g in App.Data.games.Where(g => !g.hidden))
                    foreach (var t in new[] { g.title, g.official }.Where(t => t != "").Distinct())
                    {
                        var w = Wishes.Tokens(t);
                        if (w.Length == 0 || w.Length == 1 && (w[0].Length < 3 || Regex.IsMatch(w[0], @"^\d+$"))) continue;
                        List<Name> l;
                        if (!names.TryGetValue(w[0], out l)) names[w[0]] = l = new List<Name>();
                        var n = l.FirstOrDefault(x => x.words.SequenceEqual(w));
                        if (n == null) l.Add(n = new Name { words = w, raw = Scanner.CleanTitle(t) });
                        if (!n.games.Contains(g.id)) n.games.Add(g.id);
                        int y; if (g.date.Length >= 4 && int.TryParse(g.date.Substring(0, 4), out y)) n.years[g.id] = y;
                    }
            int plain = 0;
            var res = new List<object>();
            foreach (var a in store.list)
            {
                var hit = About(a, names);
                if (hit.Count == 0 && ++plain > 400) continue; // the rest of the news doesn't need to go back forever
                res.Add(new { a.id, a.url, a.title, a.text, a.source, a.official, a.at, games = hit });
            }
            return new { store.at, store.failed, sources = Sources.Select(s => new { s.name, s.official }).ToArray(), list = res };
        }

        static List<string> About(Article a, Dictionary<string, List<Name>> names)
        {
            var hit = new List<string>(); var other = new HashSet<string>(); // other: a different game of the same name
            if (names.Count == 0) return hit;
            // Films and shows named after a game aren't news about the game.
            bool screen = Regex.IsMatch(a.title, @"\b(movies?|films?|live-action|box office|tv|television|anime|cartoon|netflix|paramount\+?)\b", RegexOptions.IgnoreCase);
            foreach (var part in new[] { a.title, a.text }.Concat(a.tags))
            {
                var w = Wishes.Tokens(part);
                for (int i = 0; i < w.Length; i++)
                {
                    List<Name> l;
                    if (!names.TryGetValue(w[i], out l)) continue;
                    // The longest title that fits is the one meant: "Mega Man 2" is not news about "Mega Man".
                    var n = l.Where(x => i + x.words.Length <= w.Length && x.words.Select((t, k) => w[i + k] == t).All(ok => ok)).OrderByDescending(x => x.words.Length).FirstOrDefault();
                    if (n == null) continue;
                    string next = i + n.words.Length < w.Length ? w[i + n.words.Length] : "";
                    if (Regex.IsMatch(next, @"^(\d+|x|xi+|xiv|xv|xvi)$") && !Regex.IsMatch(next, @"^(19|20)\d\d$")) continue; // another game in the series
                    if (screen && !Regex.IsMatch(n.raw, @"\b(movie|film|tv|anime)\b", RegexOptions.IgnoreCase) || n.words.Length == 1 && !Sure(a, n.raw, part)) continue;
                    // A year right after the name tells apart games that share it.
                    var stated = Regex.Match(part, Regex.Escape(n.raw) + @"\s*\(?((19|20)\d\d)\b", RegexOptions.IgnoreCase); int year = stated.Success ? int.Parse(stated.Groups[1].Value) : 0;
                    foreach (var g in n.games)
                    {
                        if (year != 0 && n.years.ContainsKey(g) && Math.Abs(n.years[g] - year) > 1) other.Add(g);
                        else if (!hit.Contains(g)) hit.Add(g);
                    }
                    i += n.words.Length - 1;
                }
            }
            return hit.Where(g => !other.Contains(g)).ToList();
        }

        /// A title of one word, like "Journey", is also just a word. It counts as a tag, in quotes, or as a name in the middle of a sentence.
        static bool Sure(Article a, string raw, string part)
        {
            string r = Regex.Escape(raw);
            return a.tags.Any(t => t.Equals(raw, StringComparison.OrdinalIgnoreCase)) || Regex.IsMatch(a.title + " " + a.text, "[\"'\u2018\u201c]" + r + "[\"'\u2019\u201d]")
                || Regex.IsMatch(a.text, @"\b[a-z]{2,},? " + r + @"\b(?! [A-Z])") || Regex.IsMatch(a.title, "^" + r + @"\s*[:\u2013]");
        }
    }
}

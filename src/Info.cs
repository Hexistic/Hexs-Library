// Looks up what a game is: developer, publisher, genre and date from the libretro database and Wikidata,
// and a description from Wikipedia. Details the person has edited are never touched.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    public static class Info
    {
        class Facts { public string dev = "", pub = "", genre = "", year = "", month = ""; public bool usa; }
        class Page { public string title, text, about, item; }
        class Claims { public List<string> dev = new List<string>(), pub = new List<string>(), genre = new List<string>(), dates = new List<string>(); }

        /// Fills in details for games that have not been looked up lately, or just the ones asked for.
        public static void Fetch(ICollection<string> only)
        {
            string stale = DateTime.UtcNow.AddDays(-30).ToString("o");
            List<Game> need;
            lock (App.Gate)
                need = App.Data.games.Where(g => g.from == "" && (only != null ? only.Contains(g.id) : string.CompareOrdinal(g.infoAt, stale) < 0
                    && (g.desc == "" || g.dev == "" || g.pub == "" || g.genre == "" || g.date == ""))).ToList(); // games from the store brought their own details
            App.InfoNote = "";
            int done = 0;
            bool down = false; // Wikipedia has stopped answering: what libretro knows is still filled in, the rest is tried again shortly
            foreach (var group in need.GroupBy(g => g.sys))
            {
                var sys = Systems.Get(group.Key);
                var names = new Dictionary<string, List<string>>();
                Dictionary<string, Facts> facts = null;
                if (sys != null)
                    try
                    {
                        facts = Load(sys);
                        foreach (var g in group) names[g.id] = Scanner.Matches(g, Scanner.Catalog(sys));
                    }
                    catch (WebException) { App.InfoNote = "Some game details couldn't be downloaded. They will be tried again next time."; }

                for (int at = 0; at < group.Count(); at += 5)
                {
                    if (only == null && App.Waiting) return; // let the next job go first; the rest is picked up after it
                    App.Busy = "Looking up game details, " + Math.Min(done + 5, need.Count) + " of " + need.Count;
                    var few = group.Skip(at).Take(5).ToList();
                    try { if (down) Known(few, names, facts); else Look(few, sys, names, facts); }
                    catch (WebException e)
                    {
                        App.InfoNote = e.Response == null ? "Couldn't get online to look up game details. They will be tried again next time." : "Wikipedia isn't answering right now. Game details will be tried again next time.";
                        down = true;
                        Known(few, names, facts);
                        if (e.Response == null) { App.Save(); App.InfoLater(); return; }
                    }
                    done += few.Count;
                    if (done % 25 < 5) App.Save();
                }
            }
            if (down) { App.Save(); App.InfoLater(); }
        }

        /// Fills the gaps with what libretro knows. The games still count as not looked up, so Wikipedia is asked again later.
        static void Known(List<Game> few, Dictionary<string, List<string>> names, Dictionary<string, Facts> facts)
        {
            lock (App.Gate)
                foreach (var g in few)
                {
                    var f = Merge(g, names, facts);
                    if (g.dev == "") Put(g, "dev", f.dev);
                    if (g.pub == "") Put(g, "pub", f.pub);
                    if (g.genre == "") Put(g, "genre", Genre(f.genre));
                    if (g.date == "") Put(g, "date", Date(f));
                }
        }

        /// What libretro says about a game under any of its names.
        static Facts Merge(Game g, Dictionary<string, List<string>> names, Dictionary<string, Facts> facts)
        {
            var f = new Facts();
            List<string> hit;
            if (facts == null || !names.TryGetValue(g.id, out hit)) return f;
            foreach (var key in hit.Select(n => Scanner.Words(n).Replace(" ", "")).Distinct())
            {
                Facts x;
                if (!facts.TryGetValue(key, out x)) continue;
                if (f.dev == "") f.dev = x.dev;
                if (f.pub == "") f.pub = x.pub;
                if (f.genre == "") f.genre = x.genre;
                if (f.year == "") { f.year = x.year; f.month = x.month; }
            }
            return f;
        }
        /// libretro writes "Sega ???" when it knows the company but not the team.
        static string Known(string name) { return Regex.Replace(name, @"\s*\?{2,}", "").Trim(); }
        static string Date(Facts f) { return f.year == "" ? "" : f.year + (f.month == "" ? "" : "-" + f.month.PadLeft(2, '0')); }

        /// Finds the article for one game straight away. The usual lookup still happens later and fills in the rest.
        public static void One(Game g)
        {
            string was = g.infoAt;
            Look(new List<Game> { g }, Systems.Get(g.sys), new Dictionary<string, List<string>>(), null);
            lock (App.Gate) if (g.wiki != "") g.infoAt = was;
            App.Save();
        }

        /// Everything that can be found about one game that isn't in the library.
        public static void Alone(Game g)
        {
            var sys = Systems.Get(g.sys);
            var names = new Dictionary<string, List<string>>();
            Dictionary<string, Facts> facts = null;
            if (sys != null)
            {
                facts = Load(sys);
                names[g.id] = Scanner.Matches(g, Scanner.Catalog(sys));
            }
            Look(new List<Game> { g }, sys, names, facts);
        }

        static void Look(List<Game> few, Sys sys, Dictionary<string, List<string>> names, Dictionary<string, Facts> facts)
        {
            var asks = new Dictionary<string, List<string>>();
            foreach (var g in few)
            {
                var titles = new List<string> { g.title };
                List<string> hit;
                if (names.TryGetValue(g.id, out hit) && hit.Count > 0) titles.Add(Scanner.CleanTitle(hit[0]));
                var ask = new List<string>();
                foreach (var t in titles.Select(t => Regex.Replace(t, @"[|#<>\[\]{}]", " ").Trim()).Where(t => t != "" && t.Length < 120).Distinct())
                {
                    if (ask.Count == 0) ask.Add(t + " (" + g.sysName.Split('/')[0].Trim() + " video game)");
                    ask.Add(t + " (video game)");
                    ask.Add(t);
                }
                asks[g.id] = ask;
            }
            var pages = Ask(asks.Values.SelectMany(a => a).Distinct().ToList());
            var found = new Dictionary<string, Page>();
            foreach (var g in few)
            {
                var p = asks[g.id].Where(pages.ContainsKey).Select(t => pages[t]).FirstOrDefault(IsGame) ?? Search(g);
                if (p != null) found[g.id] = p;
            }
            var claims = Wikidata(found.Values.Select(p => p.item).Where(i => i != "").Distinct().ToList());

            foreach (var g in few)
            {
                Page p; Claims c; List<string> hit;
                found.TryGetValue(g.id, out p);
                if (p == null || !claims.TryGetValue(p.item, out c)) c = new Claims();
                names.TryGetValue(g.id, out hit);
                var f = Merge(g, names, facts);
                string date = Date(f);
                // libretro knows this console's own release; Wikidata can add the day, or stand in when libretro has nothing.
                date = c.dates.FirstOrDefault(d => date != "" && d.StartsWith(date + "-")) ?? (date != "" ? date : c.dates.FirstOrDefault() ?? "");
                string official = p != null && Same(p.title, g.title) ? Bare(p.title) : hit != null && hit.Count > 0 ? Scanner.CleanTitle(hit[0]) : "";
                lock (App.Gate)
                {
                    Put(g, "dev", f.dev != "" ? f.dev : string.Join(", ", c.dev.Take(2)));
                    Put(g, "pub", f.pub != "" ? f.pub : string.Join(", ", c.pub.Take(2)));
                    Put(g, "genre", Genre(f.genre != "" ? f.genre : c.genre.FirstOrDefault() ?? ""));
                    Put(g, "date", date);
                    if (p != null) { Put(g, "desc", Shorten(p.text)); if (!g.edited.Contains("wiki")) g.wiki = "https://en.wikipedia.org/wiki/" + Uri.EscapeDataString(p.title.Replace(' ', '_')); }
                    if (official != "") g.official = official;
                    Name(g);
                    g.infoAt = DateTime.UtcNow.ToString("o");
                }
            }
        }

        static void Put(Game g, string what, string value)
        {
            if (value == "" || g.edited.Contains(what)) return;
            if (what == "dev") g.dev = value; else if (what == "pub") g.pub = value; else if (what == "genre") g.genre = value; else if (what == "date") g.date = value; else g.desc = value;
        }

        /// Uses the official spelling when it is plainly the same title, such as "Pokemon" becoming "Pokémon".
        public static void Name(Game g)
        {
            if (!g.customTitle && g.official != "" && Same(g.official, g.title)) g.title = g.official;
        }

        public static string Bare(string t) { return Regex.Replace(t, @"\s*\([^)]*\)$", ""); }
        static bool Same(string a, string b) { return Scanner.Words(a).Replace(" ", "") == Scanner.Words(b).Replace(" ", ""); }

        static bool IsGame(Page p)
        {
            return p.text != "" && Regex.IsMatch(p.about, @"\bgames?\b|\bshooter\b|\bplatformer\b", RegexOptions.IgnoreCase)
                && !Regex.IsMatch(p.about, @"series|franchise|character|console|company|developer|publisher|board game|card game|soundtrack|film|list of|topics|genre|season|sport\b|magazine", RegexOptions.IgnoreCase);
        }

        static string Shorten(string s)
        {
            s = Regex.Replace(s, @"\s*\n+\s*", "\n\n").Trim();
            s = Regex.Replace(s, @"\s*\(\s*[,;]?\s*\)", "");
            if (s.Length <= 1100) return s;
            int end = s.LastIndexOf(". ", 1100, StringComparison.Ordinal), para = s.LastIndexOf(".\n", 1100, StringComparison.Ordinal);
            end = Math.Max(end, para);
            return s.Substring(0, end > 200 ? end + 1 : 1100);
        }

        static string Genre(string g)
        {
            g = Regex.Replace(g, @"\s*\(.*?\)", "");
            g = Regex.Replace(g, @"\s*(video )?games?$", "", RegexOptions.IgnoreCase).Trim();
            if (g == "") return "";
            switch (g.ToLowerInvariant())
            {
                case "role-playing": case "japanese role-playing": case "action role-playing": case "tactical role-playing": return "Role-Playing";
                case "platformer": case "2d platform": case "3d platform": case "side-scrolling": return "Platform";
                case "first-person shooter": case "third-person shooter": return "Shooter";
                case "kart racing": case "racing": return "Racing";
                case "music / dancing": case "rhythm": return "Music";
                case "beat'em up": return "Beat 'em Up";
                case "shoot'em up": case "shoot 'em up": return "Shoot 'em Up";
            }
            return Regex.Replace(g, @"(^|[\s\-/])([a-z])", m => m.Groups[1].Value + m.Groups[2].Value.ToUpperInvariant());
        }

        // ---------- libretro database ----------

        /// Developer, publisher, genre and date for every known game on a console. Kept for 60 days.
        static Dictionary<string, Facts> Load(Sys sys)
        {
            string file = Path.Combine(App.DataDir, "names", sys.Id + "-info.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (!File.Exists(file) || File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-60))
            {
                var all = new Dictionary<string, Facts>();
                foreach (var kind in new[] { "developer", "publisher", "genre", "releaseyear", "releasemonth" })
                {
                    string text;
                    try { text = Encoding.UTF8.GetString(Scanner.Download("https://raw.githubusercontent.com/libretro/libretro-database/master/metadat/" + kind + "/" + Uri.EscapeDataString(sys.Libretro) + ".dat")); }
                    catch (WebException e)
                    {
                        var r = e.Response as HttpWebResponse;
                        if (r != null && r.StatusCode == HttpStatusCode.NotFound) continue;
                        if (File.Exists(file)) { all.Clear(); break; }
                        throw;
                    }
                    foreach (Match m in Regex.Matches(text, "comment \"([^\"\\r\\n]+)\"\\s+" + kind + " \"([^\"\\r\\n]+)\""))
                    {
                        string key = Scanner.Words(m.Groups[1].Value).Replace(" ", ""), v = m.Groups[2].Value.Replace('\t', ' ').Trim();
                        if (key == "") continue;
                        Facts f;
                        if (!all.TryGetValue(key, out f)) all[key] = f = new Facts();
                        bool usa = m.Groups[1].Value.Contains("USA") && !m.Groups[1].Value.Contains("Virtual Console");
                        if (kind == "developer") { if (f.dev == "" || usa) f.dev = v; }
                        else if (kind == "publisher") { if (f.pub == "" || usa) f.pub = v; }
                        else if (kind == "genre") { if (f.genre == "" || usa) f.genre = v; }
                        else if (kind == "releaseyear") { if (f.year == "" || usa) { f.year = v; f.usa = usa; } }
                        else if (f.month == "" && !f.usa || usa) f.month = v;
                    }
                }
                if (all.Count > 0 || !File.Exists(file))
                    File.WriteAllLines(file, all.Select(k => string.Join("\t", k.Key, k.Value.dev, k.Value.pub, k.Value.genre, k.Value.year, k.Value.month)), Encoding.UTF8);
            }
            var res = new Dictionary<string, Facts>();
            foreach (var p in File.ReadAllLines(file, Encoding.UTF8).Select(l => l.Split('\t')).Where(p => p.Length == 6))
                res[p[0]] = new Facts { dev = Known(p[1]), pub = Known(p[2]), genre = p[3], year = Regex.IsMatch(p[4], @"^\d{4}$") ? p[4] : "", month = Regex.IsMatch(p[5], "^(1[0-2]|0?[1-9])$") ? p[5] : "" };
            return res;
        }

        // ---------- Wikipedia and Wikidata ----------

        public const string Agent = "HexsLibrary/2.5 (desktop game library)";

        static readonly object pace = new object();
        static DateTime slot;

        /// Keeps requests a little apart, and everything waiting while a site has asked for a pause.
        static void Pace()
        {
            TimeSpan wait;
            lock (pace)
            {
                var now = DateTime.UtcNow;
                if (slot < now) slot = now;
                wait = slot - now;
                slot = slot.AddMilliseconds(250);
            }
            if (wait > TimeSpan.Zero) Thread.Sleep(wait);
        }

        static void Pause(WebException e, int attempt)
        {
            var r = e.Response as HttpWebResponse;
            double s = 1.5 * (attempt + 1), asked;
            if (r != null && (int)r.StatusCode == 429) s = Math.Max(3, Math.Min(12, double.TryParse(r.Headers["Retry-After"], out asked) ? asked : 4));
            lock (pace) { var until = DateTime.UtcNow.AddSeconds(s); if (slot < until) slot = until; }
        }

        public static Dictionary<string, object> Json(string url)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    Pace();
                    string s = Encoding.UTF8.GetString(Scanner.Get(url, Agent));
                    return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, object>>(s) ?? new Dictionary<string, object>();
                }
                catch (ArgumentException) { return new Dictionary<string, object>(); }
                catch (WebException e) { if (attempt == 2) throw; Pause(e, attempt); }
            }
        }

        public static object Dig(object o, params string[] path)
        {
            foreach (var k in path)
            {
                var d = o as Dictionary<string, object>;
                if (d == null || !d.TryGetValue(k, out o)) return null;
            }
            return o;
        }
        public static string Text(object o, params string[] path) { return (Dig(o, path) ?? "").ToString(); }
        public static IEnumerable<object> Items(object o) { var l = o as ArrayList; return l == null ? new object[0] : l.Cast<object>(); }

        const string Wiki = "https://en.wikipedia.org/w/api.php?action=query&format=json&formatversion=2&prop=extracts%7Cpageprops&ppprop=wikibase-shortdesc%7Cwikibase_item&exintro=1&explaintext=1&exlimit=max&redirects=1&";

        static Page Read(object p)
        {
            return new Page { title = Text(p, "title"), text = Text(p, "extract").Trim(), about = Text(p, "pageprops", "wikibase-shortdesc"), item = Text(p, "pageprops", "wikibase_item") };
        }

        /// Pages for these exact titles, keyed by the title that was asked for.
        static Dictionary<string, Page> Ask(List<string> titles)
        {
            var res = new Dictionary<string, Page>();
            for (int at = 0; at < titles.Count; at += 20)
            {
                var some = titles.Skip(at).Take(20).ToList();
                var q = Dig(Json(Wiki + "titles=" + Uri.EscapeDataString(string.Join("|", some))), "query");
                var moved = new Dictionary<string, string>();
                foreach (var kind in new[] { "normalized", "redirects" })
                    foreach (var m in Items(Dig(q, kind))) moved[Text(m, "from")] = Text(m, "to");
                var pages = Items(Dig(q, "pages")).Where(p => Dig(p, "missing") == null).Select(Read).GroupBy(p => p.title).ToDictionary(p => p.Key, p => p.First());
                foreach (var t in some)
                {
                    string to = t, next;
                    for (int hop = 0; hop < 4 && moved.TryGetValue(to, out next); hop++) to = next;
                    Page page;
                    if (pages.TryGetValue(to, out page)) res[t] = page;
                }
            }
            return res;
        }

        /// The opening words of these articles, by the title asked for.
        public static Dictionary<string, string> Intros(List<string> titles) { return Ask(titles).ToDictionary(p => p.Key, p => p.Value.text); }

        /// Which of these titles is the same game, going by where Wikipedia sends them. "" when none is, or nothing says so.
        public static string SameGame(string title, string sysName, string article, List<string> names)
        {
            title = Regex.Replace(title, @"[|#<>\[\]{}]", " ").Trim();
            var own = article != "" ? new List<string> { article } : new List<string> { title + " (" + sysName.Split('/')[0].Trim() + " video game)", title + " (video game)", title };
            Func<string, string[]> ways = n =>
            {
                string t = Regex.Replace(Scanner.CleanTitle(n), @"[|#<>\[\]{}]", " ").Trim();
                return new[] { t, t.Replace(":", ""), Regex.Replace(t, @"^(.*?): (.*?): ", "$1 $2: ") }.Distinct().ToArray();
            };
            var pages = Ask(own.Concat(names.SelectMany(ways)).Where(t => t.Length > 0 && t.Length < 200).Distinct().ToList());
            var me = own.Where(pages.ContainsKey).Select(t => pages[t]).FirstOrDefault(p => article != "" || IsGame(p));
            if (me == null) return "";
            return names.FirstOrDefault(n => ways(n).Any(t => pages.ContainsKey(t) && pages[t].title == me.title)) ?? "";
        }

        /// A search for titles Wikipedia spells differently. Only a clear match counts; a wrong description is worse than none.
        static Page Search(Game g)
        {
            var want = Scanner.Words(g.title).Split(' ').Where(w => w != "").ToList();
            if (want.Count == 0) return null;
            var q = Dig(Json(Wiki + "generator=search&gsrlimit=5&gsrsearch=" + Uri.EscapeDataString(g.title + " " + g.sysName.Split('/')[0].Trim() + " video game")), "query");
            Func<IEnumerable<string>, string> numbers = l => string.Join(" ", l.Where(w => Regex.IsMatch(w, @"^(\d+|[ivx]+)$")));
            foreach (var p in Items(Dig(q, "pages")).OrderBy(p => Dig(p, "index")).Select(Read).Where(IsGame))
            {
                var have = Scanner.Words(Bare(p.title)).Split(' ').ToList();
                if (have.SequenceEqual(want)) return p;
                if (want.Count >= 2 && have.Count >= 2 && numbers(want) == numbers(have) && (want.All(have.Contains) && have.Count - want.Count <= 3 || have.All(want.Contains) && want.Count - have.Count <= 1)) return p;
            }
            return null;
        }

        static Dictionary<string, Claims> Wikidata(List<string> items)
        {
            var res = new Dictionary<string, Claims>();
            if (items.Count == 0) return res;
            var ents = Dig(Json("https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&props=claims&ids=" + string.Join("%7C", items)), "entities");
            foreach (var id in items)
            {
                var c = new Claims();
                Func<string, List<string>> ids = p => Items(Dig(ents, id, "claims", p)).Select(x => Text(x, "mainsnak", "datavalue", "value", "id")).Where(x => x != "").ToList();
                c.dev = ids("P178"); c.pub = ids("P123"); c.genre = ids("P136");
                foreach (var x in Items(Dig(ents, id, "claims", "P577")))
                {
                    var m = Regex.Match(Text(x, "mainsnak", "datavalue", "value", "time"), @"^\+(\d{4})-(\d\d)-(\d\d)T");
                    string precision = Text(x, "mainsnak", "datavalue", "value", "precision");
                    if (m.Success) c.dates.Add(precision == "11" ? m.Groups[1].Value + "-" + m.Groups[2].Value + "-" + m.Groups[3].Value : precision == "10" ? m.Groups[1].Value + "-" + m.Groups[2].Value : m.Groups[1].Value);
                }
                c.dates.Sort(StringComparer.Ordinal);
                res[id] = c;
            }
            var need = res.Values.SelectMany(c => c.dev.Take(2).Concat(c.pub.Take(2)).Concat(c.genre.Take(1))).Distinct().ToList();
            var label = new Dictionary<string, string>();
            for (int at = 0; at < need.Count; at += 50)
            {
                var some = need.Skip(at).Take(50).ToList();
                var got = Dig(Json("https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&props=labels&languages=en&ids=" + string.Join("%7C", some)), "entities");
                foreach (var id in some) label[id] = Text(got, id, "labels", "en", "value");
            }
            Func<List<string>, List<string>> named = l => l.Where(label.ContainsKey).Select(i => label[i]).Where(n => n != "").ToList();
            foreach (var c in res.Values) { c.dev = named(c.dev); c.pub = named(c.pub); c.genre = named(c.genre); }
            return res;
        }
    }
}

// The wishlist: games the person would like to have. Kept apart from the library, and compared with it
// whenever games are found. Nothing leaves the list unless the person says so.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    public class Wish
    {
        public string id = "", title = "", sys = "other", sysName = "", added = "";
        public string art = "";            // "" or "box"; the file is kept with the other covers
        public int artV, priority = 2;     // 1 low, 2 medium, 3 high
        public bool customArt;
        public string artFrom = "";        // see Game.artFrom
        public string dev = "", pub = "", genre = "", date = "", desc = "", wiki = "", infoAt = "";
        public List<string> edited = new List<string>(); // details written by hand; lookups leave these alone
        public List<string> cats = new List<string>();
        public List<string> kept = new List<string>();   // library games already offered, where the person chose to keep the wish
        public List<Memo> notes = new List<Memo>();
    }
    public class WishCat { public string id = "", name = ""; }
    /// What a library game remembers from its time on the wishlist.
    public class WishPast { public string added = "", moved = ""; public int priority; public List<string> cats = new List<string>(); public List<Memo> notes = new List<Memo>(); }

    public static class Wishes
    {
        public static readonly string[] NoteKinds = { "why", "who", "where", "version", "other" };

        // ---------- is it the same game? ----------

        static readonly Dictionary<string, string> keys = new Dictionary<string, string>();
        static readonly Dictionary<string, string> Roman = new Dictionary<string, string> { { "ii", "2" }, { "iii", "3" }, { "iv", "4" }, { "v", "5" }, { "vi", "6" }, { "vii", "7" }, { "viii", "8" }, { "ix", "9" } };

        /// A title with the differences that don't matter taken out: accents, punctuation, spacing, numerals, "Version".
        public static string Key(string title)
        {
            title = title ?? "";
            string k;
            lock (keys) if (keys.TryGetValue(title, out k)) return k;
            k = string.Concat(Tokens(title));
            if (k == "") k = Regex.Replace(title.ToLowerInvariant(), @"[\s\p{P}]+", ""); // titles in other alphabets
            lock (keys) { if (keys.Count > 20000) keys.Clear(); keys[title] = k; }
            return k;
        }

        /// The words of a title that matter, in order.
        public static string[] Tokens(string title)
        {
            var plain = new StringBuilder();
            foreach (char c in (title ?? "").Normalize(NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) plain.Append(c);
            return Scanner.Words(plain.ToString()).Split(' ').Where(w => w != "" && w != "version" && w != "the" && w != "and").Select(w => Roman.ContainsKey(w) ? Roman[w] : w).ToArray();
        }

        static string Shelf(string sys, string sysName) { return Systems.Get(sys) != null ? sys : "other:" + Key(sysName); }
        static string Digits(string s) { return Regex.Replace(s, @"\D", ""); }

        public static Wish Same(string title, string sys, string sysName, Wish but)
        {
            string key = Key(title), shelf = Shelf(sys, sysName);
            return App.Data.wishes.FirstOrDefault(w => w != but && Shelf(w.sys, w.sysName) == shelf && Key(w.title) == key);
        }

        /// Library games that match each wish, by console and title. Call while holding the gate.
        public static Dictionary<string, List<string>> Found()
        {
            var res = new Dictionary<string, List<string>>();
            if (App.Data.wishes.Count == 0) return res;
            var byTitle = new Dictionary<string, List<Game>>();
            var byWiki = new Dictionary<string, List<Game>>();
            Action<Dictionary<string, List<Game>>, string, Game> put = (d, k, g) => { List<Game> l; if (!d.TryGetValue(k, out l)) d[k] = l = new List<Game>(); if (!l.Contains(g)) l.Add(g); };
            foreach (var g in App.Data.games)
            {
                string shelf = Shelf(g.sys, g.sysName) + "|";
                put(byTitle, shelf + Key(g.title), g);
                if (g.official != "") put(byTitle, shelf + Key(g.official), g);
                if (g.wiki != "") put(byWiki, shelf + g.wiki, g);
            }
            foreach (var w in App.Data.wishes)
            {
                string shelf = Shelf(w.sys, w.sysName) + "|", key = Key(w.title);
                var hit = new List<Game>();
                List<Game> l;
                if (byTitle.TryGetValue(shelf + key, out l)) hit.AddRange(l);
                // "Zelda: Link's Awakening" is "The Legend of Zelda: Link's Awakening": the same article, and one title inside the other.
                // Sharing an article is not enough by itself, since games like Ruby and Sapphire have one between them.
                if (w.wiki != "" && byWiki.TryGetValue(shelf + w.wiki, out l))
                    hit.AddRange(l.Where(g => { string o = Key(g.title); return !hit.Contains(g) && (o.Contains(key) || key.Contains(o)) && Digits(o) == Digits(key); }));
                if (hit.Count > 0) res[w.id] = hit.Select(g => g.id).ToList();
            }
            return res;
        }

        // ---------- suggestions while typing ----------

        static List<KeyValuePair<string, string[]>> famous; // the museum's list, by matching words
        static string namesFor = "";
        static List<KeyValuePair<string, string>> names = new List<KeyValuePair<string, string>>();

        public static object Suggest(string q, string sys)
        {
            var ask = Scanner.Words(q).Split(' ').Where(w => w != "").ToList();
            if (ask.Count == 0 || q.Length < 2) return new { list = new object[0] };
            string start = string.Join(" ", ask);
            Func<string, bool> fits = k => { string s = " " + k; return ask.All(w => s.Contains(" " + w)); };
            if (famous == null) famous = Museum.Rows("G").Select(r => new KeyValuePair<string, string[]>(Scanner.Words(r[1]), r)).ToList();
            var seen = new HashSet<string>();
            var res = new List<string[]>(); // title, console, year, maker
            foreach (var r in famous.Where(f => fits(f.Key)).OrderBy(f => f.Key == start ? 0 : f.Key.StartsWith(start, StringComparison.Ordinal) ? 1 : 2).ThenByDescending(f => int.Parse(f.Value[4])).Select(f => f.Value))
                foreach (var s in r[5].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Where(s => sys == "" || s == sys))
                    if (res.Count < 10 && seen.Add(s + "|" + Key(r[1]))) res.Add(new[] { r[1], s, r[3].Length >= 4 ? r[3].Substring(0, 4) : "", r[6] });
            var console = Systems.Get(sys);
            if (console != null && start.Length >= 3 && res.Count < 10)
            {
                bool may; lock (App.Gate) may = App.Data.autoInfo || App.Data.autoArt;
                try
                {
                    lock (keys2)
                        if (namesFor != sys && (may || File.Exists(Path.Combine(App.DataDir, "names", sys + ".txt")))) { names = Museum.Names(console); namesFor = sys; }
                    if (namesFor == sys)
                        foreach (var n in names.Where(k => fits(k.Key) && !Regex.IsMatch(k.Value, @"\((Beta|Proto|Demo|Sample|Kiosk|Pirate|Unl|Test|Program|Debug)", RegexOptions.IgnoreCase)).OrderBy(k => k.Key == start ? 0 : k.Key.StartsWith(start, StringComparison.Ordinal) ? 1 : 2).ThenBy(k => k.Key.Length))
                        {
                            if (res.Count >= 10) break;
                            string t = Scanner.CleanTitle(n.Value);
                            if (seen.Add(sys + "|" + Key(t))) res.Add(new[] { t, sys, "", "" });
                        }
                }
                catch (WebException) { } // offline: the built-in list still helps
            }
            lock (App.Gate)
            {
                var own = new HashSet<string>(App.Data.games.Select(g => g.sys + "|" + Key(g.title)));
                return new { list = res.Select(r => new { title = r[0], sys = r[1], sysName = Systems.Get(r[1]).Name, year = r[2], dev = r[3], have = Same(r[0], r[1], "", null) != null ? "wish" : own.Contains(r[1] + "|" + Key(r[0])) ? "game" : "" }).ToArray() };
            }
        }
        static readonly object keys2 = new object();

        // ---------- covers and details ----------

        public static readonly HashSet<string> Asked = new HashSet<string>(); // looked up on request, even when lookups are off

        /// Finds a cover and details for wishes that haven't been looked up. What can't be reached is tried again next time.
        public static void Fill()
        {
            List<Wish> need;
            bool art, info;
            lock (App.Gate) { art = App.Data.autoArt; info = App.Data.autoInfo; need = App.Data.wishes.Where(w => w.infoAt == "" && (art || info || Asked.Contains(w.id)) || art && w.art == "box" && !w.customArt && w.artFrom == "").ToList(); }
            foreach (var w in need)
            {
                App.Busy = "Looking up your wishlist, " + (need.IndexOf(w) + 1) + " of " + need.Count;
                bool asked;
                Game g;
                lock (App.Gate) { asked = Asked.Contains(w.id); g = new Game { id = w.id, title = w.title, path = Scanner.Flat(w.title), region = "", sys = w.sys, sysName = w.sysName, wiki = w.wiki, art = w.art, artFrom = w.artFrom, customArt = w.customArt, edited = w.edited.ToList() }; }
                var sys = Systems.Get(g.sys);
                string title = g.title;
                Func<bool> still = () => App.Data.wishes.Contains(w) && w.title == title && w.sys == g.sys; // it may be edited or removed meanwhile
                try
                {
                    if ((art || asked) && sys != null && !g.customArt)
                    {
                        byte[] img;
                        string name;
                        var step = Scanner.Settle(g, sys, info || asked, out img, out name);
                        try
                        {
                            lock (App.Gate)
                                if (still() && !w.customArt && step != Scanner.Step.Keep)
                                {
                                    if (img != null) Art.SaveBox(img, w.id); else File.Delete(App.CoverPath(w.id));
                                    w.art = img != null ? "box" : ""; w.artV++; w.artFrom = name;
                                }
                                else if (still() && !w.customArt) w.artFrom = name;
                        }
                        catch (ArgumentException) { } // not a readable picture
                    }
                    if (w.infoAt != "") { App.Save(); continue; } // only its cover needed checking
                    if (info || asked) Info.Alone(g);
                }
                catch (WebException)
                {
                    App.InfoNote = "Some wishlist details couldn't be downloaded. They will be tried again next time.";
                    App.Save();
                    return;
                }
                lock (App.Gate)
                {
                    Asked.Remove(w.id);
                    if (!still()) continue;
                    Func<string, string, string, string> keep = (k, was, now) => w.edited.Contains(k) || now == "" ? was : now;
                    w.dev = keep("dev", w.dev, g.dev); w.pub = keep("pub", w.pub, g.pub); w.genre = keep("genre", w.genre, g.genre); w.date = keep("date", w.date, g.date); w.desc = keep("desc", w.desc, g.desc);
                    if (g.wiki != "") w.wiki = g.wiki;
                    if (Key(g.title) == Key(w.title)) w.title = g.title; // the official spelling
                    w.infoAt = DateTime.UtcNow.ToString("o");
                }
                App.Save();
            }
        }
    }

    public static partial class App
    {
        static Wish FindWish(string id)
        {
            lock (Gate)
            {
                var w = Data.wishes.FirstOrDefault(x => x.id == id);
                if (w == null) throw new UserError("That game is no longer on your wishlist.");
                return w;
            }
        }
        static void LookUpWishes() { Background("Looking up your wishlist", Wishes.Fill); }

        static object WishState()
        {
            var found = Wishes.Found();
            return Data.wishes.Select(w => new
            {
                w.id, w.title, w.sys, w.sysName, w.added, w.art, w.artV, w.customArt, w.priority, w.dev, w.pub, w.genre, w.date, w.desc, w.wiki, w.cats, w.notes, w.edited,
                looked = w.infoAt != "", seek = Busy != "" && Data.autoArt && w.art != "box" && !w.customArt && w.artFrom == "" && Systems.Get(w.sys) != null,
                found = found.ContainsKey(w.id) ? found[w.id] : new List<string>(),
                wait = found.ContainsKey(w.id) && found[w.id].Any(i => !w.kept.Contains(i)) // found, and not yet answered
            }).ToArray();
        }

        static string NewCat(string name)
        {
            name = Cut(name, 40);
            if (name == "") throw new UserError("Give the category a name.");
            var c = Data.wishCats.FirstOrDefault(x => x.name.Equals(name, StringComparison.CurrentCultureIgnoreCase));
            if (c == null) Data.wishCats.Add(c = new WishCat { id = Guid.NewGuid().ToString("N").Substring(0, 12), name = name });
            return c.id;
        }

        static void AddNote(Wish w, string id, string kind, string text)
        {
            text = Cut(text, 3000);
            if (text == "") throw new UserError("Write something first.");
            if (!Wishes.NoteKinds.Contains(kind)) throw new UserError("Unknown kind of note.");
            var m = w.notes.FirstOrDefault(x => x.id == id);
            if (m == null)
            {
                if (w.notes.Count >= 100) throw new UserError("That's 100 notes on one game. Remove one first.");
                w.notes.Add(m = new Memo { id = Guid.NewGuid().ToString("N").Substring(0, 12), at = DateTime.UtcNow.ToString("o") });
            }
            m.kind = kind; m.text = text;
        }

        static object WishApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "wishfind": return Wishes.Suggest(Cut(Str(a, "q"), 100), Str(a, "sys") ?? "");
                case "wishsave":
                    {
                        string id = Str(a, "id") ?? "", title = Regex.Replace(Cut(Str(a, "title"), 200), @"\s+", " "), sys = Str(a, "sys") ?? "", sysName = Cut(Str(a, "sysName"), 40);
                        if (title == "") throw new UserError("Which game is it? Write its title.");
                        var console = Systems.Get(sys);
                        if (console == null && sys != "other") throw new UserError("Choose the console it's for.");
                        if (console == null && sysName == "") throw new UserError("Write which console it's for.");
                        if (console != null) sysName = console.Name;
                        int priority = Num(a, "priority", 1, 3);
                        CheckDate(Cut(Str(a, "date"), 10));
                        string note = Cut(Str(a, "note"), 3000), kind = Str(a, "noteKind") ?? "why";
                        if (!Wishes.NoteKinds.Contains(kind)) throw new UserError("Unknown kind of note.");
                        bool look;
                        lock (Gate)
                        {
                            var w = id == "" ? null : FindWish(id);
                            var twin = Wishes.Same(title, sys, sysName, w);
                            if (twin != null) throw new UserError(twin.title + " for " + twin.sysName + " is already on your wishlist.");
                            if (w == null)
                            {
                                if (Data.wishes.Count >= 5000) throw new UserError("That's 5,000 wishes. Remove some first.");
                                w = new Wish { id = Hash(Guid.NewGuid().ToString()), added = DateTime.UtcNow.ToString("o") };
                                Data.wishes.Add(w);
                            }
                            else if (Wishes.Key(w.title) != Wishes.Key(title) || w.sys != sys || w.sysName != sysName)
                            {
                                // A different game now: what was looked up for the old one no longer applies.
                                w.infoAt = w.wiki = ""; w.kept.Clear();
                                if (!w.customArt) { w.art = ""; w.artV++; w.artFrom = ""; }
                                if (!w.edited.Contains("dev")) w.dev = ""; if (!w.edited.Contains("pub")) w.pub = ""; if (!w.edited.Contains("genre")) w.genre = "";
                                if (!w.edited.Contains("date")) w.date = ""; if (!w.edited.Contains("desc")) w.desc = "";
                            }
                            w.title = title; w.sys = sys; w.sysName = sysName; w.priority = priority;
                            Action<string, string, int, Action<string>> own = (k, was, max, set) =>
                            {
                                if (!a.ContainsKey(k)) return;
                                string now = Cut(Str(a, k), max), before = Str(a, k + "Was"); // what the form showed, in case a lookup finished meanwhile
                                if (now == was || before != null && now == before.Trim()) return;
                                set(now);
                                if (!w.edited.Contains(k)) w.edited.Add(k);
                            };
                            own("dev", w.dev, 120, v => w.dev = v); own("pub", w.pub, 120, v => w.pub = v); own("genre", w.genre, 60, v => w.genre = v);
                            own("date", w.date, 10, v => w.date = v); own("desc", w.desc, 4000, v => w.desc = v);
                            if (a.ContainsKey("cats")) w.cats = Strings(a, "cats").Where(c => Data.wishCats.Any(x => x.id == c)).Distinct().ToList();
                            if (Cut(Str(a, "newCat"), 40) != "") { string c = NewCat(Str(a, "newCat")); if (!w.cats.Contains(c)) w.cats.Add(c); }
                            if (note != "") AddNote(w, "", kind, note);
                            look = w.infoAt == "" && (Data.autoArt || Data.autoInfo);
                        }
                        Save();
                        if (look) LookUpWishes();
                        return State();
                    }
                case "wishset":
                    lock (Gate)
                    {
                        var w = FindWish(Str(a, "id"));
                        if (a.ContainsKey("priority")) w.priority = Num(a, "priority", 1, 3);
                        string cat = Str(a, "cat");
                        if (cat != null) { if (!Data.wishCats.Any(c => c.id == cat)) throw new UserError("That category no longer exists."); w.cats.Remove(cat); if (Str(a, "on") == "True") w.cats.Add(cat); }
                    }
                    Save();
                    return State();
                case "wishlook":
                    lock (Gate) { var w = FindWish(Str(a, "id")); w.infoAt = ""; Wishes.Asked.Add(w.id); }
                    LookUpWishes();
                    return State();
                case "wishnote":
                    lock (Gate) AddNote(FindWish(Str(a, "id")), Str(a, "note") ?? "", Str(a, "kind") ?? "why", Str(a, "text"));
                    Save();
                    return State();
                case "wishnotedrop":
                    lock (Gate) FindWish(Str(a, "id")).notes.RemoveAll(m => m.id == Str(a, "note"));
                    Save();
                    return State();
                case "wishuncover":
                    lock (Gate) { var w = FindWish(Str(a, "id")); w.art = ""; w.artV++; w.customArt = false; w.artFrom = ""; w.infoAt = ""; File.Delete(CoverPath(w.id)); }
                    Save();
                    LookUpWishes();
                    return State();
                case "wishdrop":
                    lock (Gate) { var w = FindWish(Str(a, "id")); Data.wishes.Remove(w); File.Delete(CoverPath(w.id)); }
                    Save();
                    return State();
                case "wishcat":
                    lock (Gate)
                    {
                        string id = Str(a, "id") ?? "", n = Cut(Str(a, "name"), 40);
                        if (Data.wishCats.Any(c => c.id != id && c.name.Equals(n, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("You already have a category called " + n + ".");
                        if (id == "") NewCat(n);
                        else
                        {
                            var c = Data.wishCats.FirstOrDefault(x => x.id == id);
                            if (c == null) throw new UserError("That category no longer exists.");
                            if (n == "") throw new UserError("Give the category a name.");
                            c.name = n;
                        }
                    }
                    Save();
                    return State();
                case "wishcatdrop":
                    lock (Gate) { string id = Str(a, "id") ?? ""; Data.wishCats.RemoveAll(c => c.id == id); foreach (var w in Data.wishes) w.cats.Remove(id); }
                    Save();
                    return State();
                case "wishkeep":
                    lock (Gate)
                    {
                        var w = FindWish(Str(a, "id"));
                        List<string> hit;
                        if (Wishes.Found().TryGetValue(w.id, out hit)) w.kept = w.kept.Union(hit).ToList();
                    }
                    Save();
                    return State();
                case "wishmove":
                    MoveWish(FindWish(Str(a, "id")), Find(Str(a, "game")));
                    Save();
                    return State();
                case "wishforget":
                    { var g = Find(Str(a, "id")); lock (Gate) g.wish = null; }
                    Save();
                    return State();
            }
            return null;
        }

        /// Hands a wish over to the game that was found. The game is already in the library, so nothing is added; it only gains what the wish knew.
        static void MoveWish(Wish w, Game g)
        {
            lock (Gate)
            {
                List<string> hit;
                if (!Wishes.Found().TryGetValue(w.id, out hit) || !hit.Contains(g.id)) throw new UserError(g.title + " in your library isn't the game on your wishlist.");
                if (w.art == "box" && !g.customArt && (w.customArt || g.art != "box") && File.Exists(CoverPath(w.id)))
                {
                    File.Copy(CoverPath(w.id), CoverPath(g.id), true);
                    g.art = "box"; g.artV++; g.customArt = w.customArt; g.artFrom = w.artFrom;
                }
                Func<string, string, string, string> give = (k, mine, his) =>
                {
                    bool byHand = w.edited.Contains(k) && his != "";
                    if (g.edited.Contains(k) || mine != "" && !byHand) return mine;
                    if (byHand) g.edited.Add(k);
                    return his;
                };
                g.dev = give("dev", g.dev, w.dev); g.pub = give("pub", g.pub, w.pub); g.genre = give("genre", g.genre, w.genre); g.date = give("date", g.date, w.date); g.desc = give("desc", g.desc, w.desc);
                if (g.wiki == "" && !g.edited.Contains("wiki")) g.wiki = w.wiki;
                var was = g.wish ?? new WishPast { added = w.added };
                was.moved = DateTime.UtcNow.ToString("o");
                was.priority = w.priority;
                was.cats = was.cats.Union(Data.wishCats.Where(c => w.cats.Contains(c.id)).Select(c => c.name)).ToList();
                was.notes.AddRange(w.notes);
                g.wish = was;
                Data.wishes.Remove(w);
                Data.wishMoved++;
            }
            File.Delete(CoverPath(w.id));
        }

        static void CheckDate(string date)
        {
            if (date != "" && !Regex.IsMatch(date, @"^\d{4}(-(0[1-9]|1[0-2])(-(0[1-9]|[12]\d|3[01]))?)?\z")) throw new UserError("Write the date as 2004, 2004-11 or 2004-11-18.");
        }
    }
}

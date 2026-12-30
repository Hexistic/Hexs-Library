// The character encyclopedia. Who appears in which game comes from Wikidata: a checked table travels with the program
// (characters.tsv) and a game can be looked up again for characters that were added since. Descriptions come from Wikipedia
// and are fetched when a character is opened. Nothing is guessed: what no source says stays unknown.
// Corrections and pictures are shared by all profiles, like game details. Favorites, collections, notes and visits are personal.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    /// What a person changed about a character, or a character they added. A text that is null was left as it came.
    public class CastFix
    {
        public string id = "", name, desc, roles, series, debut, by, face = "", at = ""; // face: a picture's id, "none", or "" for the usual one
        public bool own;                                      // added by hand
        public List<string> add = new List<string>(), drop = new List<string>(); // games: "a:" and an article, or "g:" and a game's id
        public List<Pic> pics = new List<Pic>();
    }
    /// A character, or a link to a game, that Wikidata has and the table that travels with the program doesn't.
    public class CastFound { public string id = "", name = "", desc = "", wiki = "", roles = "", img = ""; public List<string> games = new List<string>(); }
    public class CastSet { public string id = "", name = "", made = ""; public List<string> ids = new List<string>(); }
    public class CastSeen { public string id = "", at = ""; }

    public static class Cast
    {
        static readonly object gate = new object();
        static byte[] table;
        static Dictionary<string, string[]> rows; // name, article, picture
        static HashSet<string> kinds;             // the kinds of thing on Wikidata that are characters

        public static byte[] Table()
        {
            lock (gate)
            {
                if (table != null) return table;
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("characters.tsv"))
                using (var m = new MemoryStream()) { s.CopyTo(m); table = m.ToArray(); }
                rows = new Dictionary<string, string[]>(); kinds = new HashSet<string>();
                foreach (var p in Encoding.UTF8.GetString(table).Split('\n').Select(l => l.TrimEnd('\r').Split('\t')))
                    if (p[0] == "C" && p.Length > 11) rows[p[1]] = new[] { p[2], p[3] == "=" ? p[2] : p[3], p[11] };
                    else if (p[0] == "K") foreach (var k in p[1].Split(',')) kinds.Add(k);
                return table;
            }
        }

        public static bool IsId(string id) { return Regex.IsMatch(id ?? "", @"^(Q\d{1,12}|my[0-9a-f]{10})\z"); }

        /// Name, article and picture of a character that comes from Wikidata, or null.
        static string[] Row(string id)
        {
            Table();
            string[] r;
            if (rows.TryGetValue(id, out r)) return r;
            lock (App.Gate)
            {
                var f = App.Data.castFound.FirstOrDefault(x => x.id == id);
                return f == null ? null : new[] { f.name, f.wiki, f.img };
            }
        }
        public static bool Known(string id) { lock (App.Gate) return Row(id) != null || App.Data.cast.Any(x => x.own && x.id == id); }

        static string BioFile(string id) { return Path.Combine(App.DataDir, "characters", id + ".txt"); }

        /// The opening of the character's own article. State: ok, none, off or offline.
        public static object Bio(string id, bool again)
        {
            var r = Row(id);
            if (r == null || r[1] == "") return new { state = "none", text = "", wiki = "" };
            string f = BioFile(id), text = File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8) : null;
            bool may; lock (App.Gate) may = App.Data.autoInfo;
            if ((text == null && may) || again)
                try
                {
                    string got;
                    Info.Intros(new List<string> { r[1] }).TryGetValue(r[1], out got);
                    if (got != null || text == null)
                    {
                        text = got ?? "";
                        Directory.CreateDirectory(Path.GetDirectoryName(f));
                        File.WriteAllText(f, text, Encoding.UTF8);
                    }
                }
                catch (WebException) { if (text == null) return new { state = "offline", text = "", wiki = r[1] }; }
            return new { state = text == null ? "off" : text == "" ? "none" : "ok", text = text ?? "", wiki = r[1] };
        }

        /// The picture at the top of the character's article. Kept on this PC once somebody has looked at it.
        public static byte[] Face(string id, out bool later)
        {
            later = false;
            var r = Row(id);
            bool may; lock (App.Gate) may = App.Data.castArt;
            if (!may || r == null || r[2] == "") return null;
            return Museum.Picture(Museum.Register("https://en.wikipedia.org/wiki/Special:FilePath/" + Uri.EscapeDataString(r[2].Replace(' ', '_')) + "?width=500"), out later);
        }

        const string Wd = "https://www.wikidata.org/w/api.php?format=json&action=";

        /// Asks Wikidata who is in a game, and keeps what the table didn't have. Returns how many were new.
        public static int More(Game g)
        {
            string article = Museum.ArticleOf(g.wiki);
            if (article == "") throw new UserError("This game isn't matched with a Wikipedia article yet, so there is nothing to look up. You can choose its article on the museum page.");
            Table();
            try
            {
                var page = Info.Items(Info.Dig(Info.Json("https://en.wikipedia.org/w/api.php?action=query&format=json&formatversion=2&prop=pageprops&ppprop=wikibase_item&redirects=1&titles=" + Uri.EscapeDataString(article)), "query", "pages")).FirstOrDefault();
                string item = Info.Text(page, "pageprops", "wikibase_item"), title = Info.Text(page, "title");
                if (!Regex.IsMatch(item, @"^Q\d+\z")) return 0;
                var roles = new Dictionary<string, string>();
                foreach (var c in Info.Items(Info.Dig(Info.Json(Wd + "wbgetentities&props=claims&ids=" + item), "entities", item, "claims", "P674")))
                {
                    string id = Info.Text(c, "mainsnak", "datavalue", "value", "id");
                    if (id != "") roles[id] = "";
                }
                foreach (var hit in Info.Items(Info.Dig(Info.Json(Wd + "query&list=search&srlimit=200&srsearch=" + Uri.EscapeDataString("haswbstatement:P1441=" + item)), "query", "search")))
                    if (Regex.IsMatch(Info.Text(hit, "title"), @"^Q\d+\z") && !roles.ContainsKey(Info.Text(hit, "title"))) roles[Info.Text(hit, "title")] = "";
                var ids = roles.Keys.Take(250).ToList();
                var found = new List<CastFound>();
                for (int at = 0; at < ids.Count; at += 50)
                {
                    var some = ids.Skip(at).Take(50).ToList();
                    var ents = Info.Dig(Info.Json(Wd + "wbgetentities&props=labels%7Cdescriptions%7Cclaims%7Csitelinks&sitefilter=enwiki&languages=en&ids=" + string.Join("%7C", some)), "entities");
                    foreach (var id in some)
                    {
                        string name = Info.Text(ents, id, "labels", "en", "value");
                        var kind = Info.Items(Info.Dig(ents, id, "claims", "P31")).Select(x => Info.Text(x, "mainsnak", "datavalue", "value", "id")).ToList();
                        if (name == "" || !kind.Any(kinds.Contains) || kind.Contains("Q5")) continue; // without a name, a thing or place, or a real person
                        found.Add(new CastFound { id = id, name = name, desc = Info.Text(ents, id, "descriptions", "en", "value"), wiki = Info.Text(ents, id, "sitelinks", "enwiki", "title"), games = new List<string> { title } });
                    }
                }
                var pages = found.Where(x => x.wiki != "" && !rows.ContainsKey(x.id)).Take(50).ToList();
                if (pages.Count > 0)
                    foreach (var p in Info.Items(Info.Dig(Info.Json("https://en.wikipedia.org/w/api.php?action=query&format=json&formatversion=2&prop=pageimages&piprop=name&pilicense=any&pilimit=50&titles=" + Uri.EscapeDataString(string.Join("|", pages.Select(x => x.wiki)))), "query", "pages")))
                        foreach (var x in pages.Where(x => x.wiki == Info.Text(p, "title"))) x.img = Portrait(Info.Text(p, "pageimage"));
                int n = 0;
                lock (App.Gate)
                {
                    foreach (var x in found)
                    {
                        if (rows.ContainsKey(x.id) && Linked(x.id, title)) continue;
                        var had = App.Data.castFound.FirstOrDefault(y => y.id == x.id);
                        if (had == null) { App.Data.castFound.Add(x); n++; }
                        else if (!had.games.Contains(title)) { had.games.Add(title); n++; }
                    }
                }
                if (n > 0) App.Save();
                return n;
            }
            catch (WebException) { throw new UserError("Couldn't reach Wikidata. Check that you're online and try again."); }
        }

        static Dictionary<string, HashSet<string>> links;
        /// Whether the table already has this character in this game.
        static bool Linked(string id, string article)
        {
            lock (gate)
            {
                if (links == null)
                {
                    var games = new List<string>(); links = new Dictionary<string, HashSet<string>>();
                    foreach (var p in Encoding.UTF8.GetString(table).Split('\n').Select(l => l.TrimEnd('\r').Split('\t')))
                        if (p[0] == "G") games.Add(p[1]);
                        else if (p[0] == "C" && p.Length > 11) links[p[1]] = new HashSet<string>(p[10].Split(',').Select(x => games[int.Parse(Regex.Match(x, @"^\d+").Value)]));
                }
                return links.ContainsKey(id) && links[id].Contains(article);
            }
        }

        /// Logos, photos of actors and people dressed up are not portraits of the character.
        static string Portrait(string file)
        {
            return Regex.IsMatch(file, @"\.(jpe?g|png|webp)$", RegexOptions.IgnoreCase) && !Regex.IsMatch(file, @"cosplay|costume|logo|statue|plush|figurine|\bactor|voice", RegexOptions.IgnoreCase) ? file : "";
        }
    }

    public static partial class App
    {
        static string CastId(Dictionary<string, object> a)
        {
            string id = Str(a, "id") ?? "";
            if (!Cast.IsId(id) || !Cast.Known(id)) throw new UserError("That character isn't in the encyclopedia any more.");
            return id;
        }
        static CastFix FixOf(string id)
        {
            var f = Data.cast.FirstOrDefault(x => x.id == id);
            if (f == null) Data.cast.Add(f = new CastFix { id = id });
            f.at = DateTime.UtcNow.ToString("o");
            return f;
        }
        /// A correction with nothing left in it goes away again.
        static void Tidy(CastFix f)
        {
            if (!f.own && f.name == null && f.desc == null && f.roles == null && f.series == null && f.debut == null && f.by == null && f.face == "" && f.add.Count + f.drop.Count + f.pics.Count == 0) Data.cast.Remove(f);
        }
        static CastSet FindSet(string id)
        {
            var c = Data.castSets.FirstOrDefault(x => x.id == id);
            if (c == null) throw new UserError("That character collection no longer exists.");
            return c;
        }
        static string SetName(string name, CastSet self)
        {
            name = Cut(name, 40);
            if (name == "") throw new UserError("Give the collection a name.");
            if (Data.castSets.Any(c => c != self && c.name.Equals(name, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("You already have a character collection called " + name + ".");
            return name;
        }

        /// Requests from the encyclopedia. Returns null for anything else.
        static object CastApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "castbio": return Cast.Bio(Str(a, "id") ?? "", Str(a, "again") == "True");
                case "castmore":
                    {
                        int n = Cast.More(Find(Str(a, "id")));
                        return new { found = n, state = State() };
                    }
                case "castseen":
                    {
                        string id = CastId(a);
                        lock (Gate)
                        {
                            Data.castSeen.RemoveAll(x => x.id == id);
                            Data.castSeen.Insert(0, new CastSeen { id = id, at = DateTime.UtcNow.ToString("o") });
                            if (Data.castSeen.Count > 40) Data.castSeen.RemoveRange(40, Data.castSeen.Count - 40);
                        }
                        break;
                    }
                case "castfav":
                    {
                        string id = CastId(a);
                        lock (Gate) { Data.castFavs.Remove(id); if (Str(a, "on") == "True") Data.castFavs.Add(id); }
                        break;
                    }
                case "castnote":
                    {
                        string id = CastId(a), text = Cut(Str(a, "text"), 3000);
                        lock (Gate) if (text == "") Data.castNotes.Remove(id); else Data.castNotes[id] = text;
                        break;
                    }
                case "castsetnew":
                    lock (Gate)
                    {
                        if (Data.castSets.Count >= 100) throw new UserError("That's 100 collections. Remove one first.");
                        Data.castSets.Add(new CastSet { id = Guid.NewGuid().ToString("N").Substring(0, 12), name = SetName(Str(a, "name"), null), made = DateTime.UtcNow.ToString("o"), ids = Strings(a, "ids").Where(Cast.IsId).Distinct().ToList() });
                    }
                    break;
                case "castsetname":
                    lock (Gate) { var c = FindSet(Str(a, "set")); c.name = SetName(Str(a, "name"), c); }
                    break;
                case "castsetdrop":
                    lock (Gate) Data.castSets.Remove(FindSet(Str(a, "set")));
                    break;
                case "castsetput":
                    {
                        string id = CastId(a);
                        lock (Gate) { var c = FindSet(Str(a, "set")); c.ids.Remove(id); if (Str(a, "on") == "True") c.ids.Add(id); }
                        break;
                    }
                case "castnew":
                    {
                        string id = "my" + Guid.NewGuid().ToString("N").Substring(0, 10), who = Cut(Str(a, "name"), 100);
                        if (who == "") throw new UserError("Give the character a name.");
                        lock (Gate)
                        {
                            if (Data.cast.Count(x => x.own) >= 1000) throw new UserError("That's 1,000 characters of your own. Remove one first.");
                            var f = FixOf(id);
                            f.own = true; f.name = who; f.desc = Cut(Str(a, "desc"), 3000); f.series = Cut(Str(a, "series"), 100); f.debut = Cut(Str(a, "debut"), 200); f.by = Cut(Str(a, "by"), 200); f.roles = Roles(a);
                            f.add = Strings(a, "games").Where(GameRef).Distinct().Take(200).ToList();
                        }
                        Save();
                        return new { id, state = State() };
                    }
                case "castfix":
                    {
                        string id = CastId(a);
                        lock (Gate)
                        {
                            if (a.ContainsKey("name") && Str(a, "name") != null && Cut(Str(a, "name"), 100) == "") throw new UserError("A character needs a name.");
                            var f = FixOf(id);
                            if (a.ContainsKey("name") && (!f.own || Str(a, "name") != null)) f.name = Str(a, "name") == null ? null : Cut(Str(a, "name"), 100);
                            if (a.ContainsKey("desc")) f.desc = Str(a, "desc") == null ? null : Cut(Str(a, "desc"), 3000);
                            if (a.ContainsKey("series")) f.series = Str(a, "series") == null ? null : Cut(Str(a, "series"), 100);
                            if (a.ContainsKey("debut")) f.debut = Str(a, "debut") == null ? null : Cut(Str(a, "debut"), 200);
                            if (a.ContainsKey("by")) f.by = Str(a, "by") == null ? null : Cut(Str(a, "by"), 200);
                            if (a.ContainsKey("roles")) f.roles = a["roles"] == null ? null : Roles(a);
                            Tidy(f);
                        }
                        break;
                    }
                case "castlink": // the person knows a game the character is in, or one it isn't in
                    {
                        string id = CastId(a), game = Str(a, "game") ?? "";
                        if (!GameRef(game)) throw new UserError("That game couldn't be read.");
                        lock (Gate)
                        {
                            var f = FixOf(id);
                            if (Str(a, "on") == "True") { if (!f.drop.Remove(game) && !f.add.Contains(game)) f.add.Add(game); }
                            else if (!f.add.Remove(game) && !f.drop.Contains(game)) f.drop.Add(game);
                            Tidy(f);
                        }
                        break;
                    }
                case "castreset": // back to what the sources say; pictures stay
                    {
                        string id = CastId(a);
                        lock (Gate)
                        {
                            var f = FixOf(id);
                            if (f.own) throw new UserError("You added this character yourself, so there is nothing to go back to.");
                            f.name = f.desc = f.roles = f.series = f.debut = f.by = null; f.add.Clear(); f.drop.Clear();
                            Tidy(f);
                        }
                        break;
                    }
                case "castface":
                    {
                        string id = CastId(a), face = Str(a, "face") ?? "";
                        lock (Gate)
                        {
                            var f = FixOf(id);
                            if (face != "" && face != "none" && f.pics.All(p => p.id != face)) throw new UserError("That picture is no longer here.");
                            f.face = face; Tidy(f);
                        }
                        break;
                    }
                case "castpicdrop":
                    {
                        string id = CastId(a), pic = Str(a, "pic") ?? "";
                        bool had;
                        lock (Gate) { var f = FixOf(id); had = f.pics.RemoveAll(p => p.id == pic) > 0; if (f.face == pic) f.face = ""; Tidy(f); }
                        Save();
                        if (had) File.Delete(Museum.MinePath(pic)); // our copy only
                        return State();
                    }
                case "castdrop": // only characters added by hand
                    {
                        string id = CastId(a);
                        List<Pic> pics;
                        lock (Gate)
                        {
                            var f = Data.cast.FirstOrDefault(x => x.id == id && x.own);
                            if (f == null) throw new UserError("Only characters you added yourself can be removed.");
                            pics = f.pics; Data.cast.Remove(f);
                            Data.castFavs.Remove(id); Data.castNotes.Remove(id); Data.castSeen.RemoveAll(x => x.id == id); foreach (var c in Data.castSets) c.ids.Remove(id);
                            foreach (var p in Data.people) { p.castFavs.Remove(id); p.castNotes.Remove(id); p.castSeen.RemoveAll(x => x.id == id); foreach (var c in p.castSets) c.ids.Remove(id); }
                        }
                        Save();
                        foreach (var p in pics) File.Delete(Museum.MinePath(p.id));
                        return State();
                    }
                default: return null;
            }
            Save();
            return State();
        }
        static string Roles(Dictionary<string, object> a) { string r = Str(a, "roles") ?? ""; return new string("PAYSB".Where(c => r.IndexOf(c) >= 0).ToArray()); }
        static bool GameRef(string s) { return Regex.IsMatch(s ?? "", @"^(g:[0-9a-f]{16}|a:[^\r\n\t|]{1,250})\z"); }
    }
}

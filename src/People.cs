// Profiles, and the activity feed each of them keeps.
// The games on the shelf are shared. Everything personal belongs to one profile: play time, ratings, reviews, notes,
// collections, wishlist, history, activity, achievements, playlists and looks.
// The profile in use has its things in Db and Game, where the rest of the program expects them. The others wait in Db.people.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HexsLibrary
{
    /// What one profile knows about one game. Every field here has a twin of the same name in Game.
    public class Mine
    {
        public bool fav, hidden, statusSet;
        public string note = "", last = "", status = "", review = "", reviewTitle = "", reviewAt = "";
        public double seconds;
        public int plays, rating;
        public List<Memo> memos = new List<Memo>();
        public WishPast wish;
        public List<Aim> aims = new List<Aim>();

        static readonly KeyValuePair<FieldInfo, FieldInfo>[] twins = typeof(Mine).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => new KeyValuePair<FieldInfo, FieldInfo>(f, typeof(Game).GetField(f.Name))).ToArray();
        public static Mine Of(Game g) { var m = new Mine(); foreach (var t in twins) t.Key.SetValue(m, t.Value.GetValue(g)); return m; }
        public void Give(Game g) { foreach (var t in twins) t.Value.SetValue(g, t.Key.GetValue(this)); }
        public bool Worth() { return fav || hidden || statusSet || note != "" || last != "" || status != "" || review != "" || reviewTitle != "" || seconds > 0 || plays > 0 || rating > 0 || memos.Count > 0 || aims.Count > 0 || wish != null; }
    }

    /// One line of the activity feed.
    public class Act
    {
        public string id = "", at = "", kind = "", game = "", title = "", sys = "", sysName = "", text = "", link = "";
        public int n;
        public double seconds;
        public List<string> games; // the first few, when one line stands for many games
    }
    public class Won { public string id = "", at = ""; public bool seen; }
    public class Playlist { public string id = "", name = "", made = ""; public List<string> tracks = new List<string>(); }

    /// A profile. Apart from id, made and mine, every field has a twin of the same name in Db; a new personal field only has to be added to both.
    public class Person
    {
        public string id = "", made = "";
        public Dictionary<string, Mine> mine = new Dictionary<string, Mine>(); // by game
        public string name = "", theme = "hex", accent = "#f7b90f", bgColor = "#13100a";
        public int meV, bgV, bgBright = 35, bgBlur, bgOpacity = 100, wishMoved;
        public bool bgOn, feedReady;
        public List<Coll> collections = new List<Coll>();
        public List<Session> sessions = new List<Session>();
        public List<Event> events = new List<Event>();
        public List<Visit> visits = new List<Visit>();
        public Wheel wheel = new Wheel();
        public List<Spin> spins = new List<Spin>();
        public List<Wish> wishes = new List<Wish>();
        public List<WishCat> wishCats = new List<WishCat>();
        public List<Act> feed = new List<Act>();
        public List<string> feedHide = new List<string>();
        public List<Won> won = new List<Won>();
        public List<Playlist> playlists = new List<Playlist>();
        public List<Show> shows = new List<Show>();
        public List<string> passed = new List<string>();
        public List<Part> page = new List<Part>();
        public List<string> castFavs = new List<string>();
        public List<CastSet> castSets = new List<CastSet>();
        public Dictionary<string, string> castNotes = new Dictionary<string, string>();
        public List<CastSeen> castSeen = new List<CastSeen>();
        public Scene scene = new Scene();
        public Hand hand = new Hand();
        public Dictionary<string, string> secrets = new Dictionary<string, string>();
        public bool secretsOpen;
        public PadSet pads = new PadSet();
        public Big big = new Big();

        static readonly KeyValuePair<FieldInfo, FieldInfo>[] twins = typeof(Person).GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.Name != "id" && f.Name != "made" && f.Name != "mine").Select(f => new KeyValuePair<FieldInfo, FieldInfo>(f, typeof(Db).GetField(f.Name))).ToArray();

        /// Puts the things of the profile in use away with it.
        public void Park(Db d)
        {
            foreach (var t in twins) t.Key.SetValue(this, t.Value.GetValue(d));
            foreach (var g in d.games.Concat(d.past)) { var m = Mine.Of(g); if (m.Worth()) mine[g.id] = m; else mine.Remove(g.id); }
        }

        /// Brings them back out. What belongs to a game that isn't known right now stays here until it is.
        public void Take(Db d)
        {
            var bare = new Person();
            foreach (var t in twins) { t.Value.SetValue(d, t.Key.GetValue(this)); t.Key.SetValue(this, t.Key.GetValue(bare)); }
            foreach (var g in d.games.Concat(d.past)) { Mine m; if (mine.TryGetValue(g.id, out m)) mine.Remove(g.id); else m = new Mine(); m.Give(g); }
            d.me = id;
        }

        public bool Knows(string game) { return mine.ContainsKey(game) || collections.Any(c => c.games.Contains(game)) || spins.Any(s => s.game == game) || shows.Any(s => s.picks.Contains(game)); }
    }

    public static partial class App
    {
        // ---------- the feed ----------

        static readonly string[] Kinds = { "play", "done", "add", "won", "rate", "collect", "aim" };
        static string KindOf(string k) { return k == "full" ? "done" : k == "review" ? "rate" : k; }

        /// Writes a line in the feed of the profile in use. Call while holding the gate; the caller saves.
        public static Act Feed(string kind, Game g)
        {
            var x = new Act { id = Guid.NewGuid().ToString("N"), at = DateTime.UtcNow.ToString("o"), kind = kind };
            if (g != null) { x.game = g.id; x.title = g.title; x.sys = g.sys; x.sysName = g.sysName; }
            Data.feed.Add(x);
            if (Data.feed.Count > 3000) Data.feed.RemoveRange(0, Data.feed.Count - 3000);
            Data.feedV++;
            return x;
        }

        /// The latest line of a kind about a game, if it is still fresh. Clicking around in the stars makes one line, not ten.
        static Act Fresh(string kind, string game)
        {
            string hour = DateTime.UtcNow.AddHours(-1).ToString("o");
            return Data.feed.LastOrDefault(x => x.kind == kind && x.game == game && string.CompareOrdinal(x.at, hour) > 0);
        }

        static void FeedRating(Game g, int before)
        {
            var x = Fresh("rate", g.id);
            if (g.rating == 0) { if (x != null) { Data.feed.Remove(x); Data.feedV++; } return; }
            if (x == null) { x = Feed("rate", g); if (before > 0) x.text = "changed"; }
            x.n = g.rating; x.at = DateTime.UtcNow.ToString("o");
            Data.feedV++;
        }

        static void FeedReview(Game g, bool had)
        {
            var x = Fresh("review", g.id);
            if (g.review == "" && g.reviewTitle == "") { if (x != null) { Data.feed.Remove(x); Data.feedV++; } return; }
            if (x == null) { x = Feed("review", g); if (had) x.link = "changed"; }
            x.text = g.reviewTitle != "" ? g.reviewTitle : g.review.Length > 90 ? g.review.Substring(0, 88) + "..." : g.review;
            x.n = g.rating; x.at = DateTime.UtcNow.ToString("o");
            Data.feedV++;
        }

        /// A few new games get a line each; a whole shelf of them gets one together.
        public static void FeedGames(string kind, List<Game> l, string text, string link)
        {
            if (l.Count == 0) return;
            if (l.Count <= 3) { foreach (var g in l) { var x = Feed(kind, g); x.text = text; x.link = link; x.n = 1; } return; }
            var many = Feed(kind, null);
            many.n = l.Count; many.text = text; many.link = link; many.games = l.Take(6).Select(g => g.id).ToList();
        }

        // ---------- profiles ----------

        static Person FindPerson(string id)
        {
            var p = Data.people.FirstOrDefault(x => x.id == id);
            if (p == null) throw new UserError("That profile no longer exists.");
            return p;
        }

        /// The first profile keeps the file names from before there were several.
        public static string FaceOf(string person, string what) { return Path.Combine(DataDir, "look", (person == "main" ? what : what + "-" + person) + ".jpg"); }

        static string NewName(string name, string self)
        {
            name = Cut(name, 24);
            if (name == "") throw new UserError("Give the profile a name.");
            if (Data.people.Any(p => p.id != self && (p.id == Data.me ? Data.name : p.name).Equals(name, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("There is already a profile called " + name + ".");
            return name;
        }

        static void SwitchTo(string id)
        {
            lock (Scanner.Shelving) // never in the middle of a scan, which hands personal things from game to game
                lock (Gate)
                {
                    if (id == Data.me) return;
                    var to = FindPerson(id);
                    if (Play.Now().Length > 0) throw new UserError("Close the game that's running first, so its play time goes to the right profile.");
                    FindPerson(Data.me).Park(Data);
                    to.Take(Data);
                    Picked.Clear();
                    Wishes.Asked.Clear();
                    Play.NoteGame = "";
                    File.Delete(LookPath("bg-draft")); File.Delete(LookPath("me-draft"));
                    Data.histV++; Data.feedV++; Data.musicV++;
                }
            Save();
            bool look; lock (Gate) look = (Data.autoArt || Data.autoInfo) && Data.wishes.Any(w => w.infoAt == "");
            if (look) LookUpWishes();
        }

        static object PeopleApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "profilenew":
                    {
                        string id = Guid.NewGuid().ToString("N").Substring(0, 10);
                        lock (Gate)
                        {
                            if (Data.people.Count >= 12) throw new UserError("That's 12 profiles. Remove one first.");
                            if (Play.Now().Length > 0) throw new UserError("Close the game that's running first, so its play time goes to the right profile.");
                            Data.people.Add(new Person { id = id, name = NewName(Str(a, "name"), ""), made = DateTime.UtcNow.ToString("o"), feedReady = true });
                        }
                        SwitchTo(id);
                        return State();
                    }
                case "profileuse":
                    SwitchTo(Str(a, "id"));
                    return State();
                case "profiledrop":
                    lock (Gate)
                    {
                        var p = FindPerson(Str(a, "id"));
                        if (p.id == Data.me) throw new UserError("Switch to another profile first, then delete this one.");
                        Data.people.Remove(p);
                        foreach (var w in p.wishes) File.Delete(CoverPath(w.id));
                        File.Delete(FaceOf(p.id, "me")); File.Delete(FaceOf(p.id, "bg")); foreach (var f in p.scene.files) Scenes.Delete(f);
                    }
                    Save();
                    return State();
                case "feed":
                    lock (Gate) return new { hide = Data.feedHide.ToArray(), list = Data.feed.OrderByDescending(x => x.at, StringComparer.Ordinal).ToArray() };
                case "feeddrop":
                    lock (Gate) { if (Data.feed.RemoveAll(x => x.id == Str(a, "id")) > 0) Data.feedV++; }
                    Save();
                    return State();
                case "feedclear":
                    {
                        string kind = Str(a, "kind") ?? "";
                        lock (Gate) { Data.feed.RemoveAll(x => kind == "" || KindOf(x.kind) == kind); Data.feedV++; }
                        Save();
                        return State();
                    }
                case "feedhide":
                    lock (Gate) { Data.feedHide = Strings(a, "kinds").Where(k => Kinds.Contains(k)).Distinct().ToList(); Data.feedV++; }
                    Save();
                    return State();
                case "achievements":
                    lock (Gate) return new { list = Goals.Now() };
                case "wonseen":
                    {
                        var ids = Strings(a, "ids");
                        lock (Gate) foreach (var w in Data.won.Where(w => ids.Contains(w.id))) w.seen = true;
                        Save();
                        return State();
                    }
            }
            return null;
        }
    }
}

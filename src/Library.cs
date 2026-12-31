// What is saved about the library, and the timing of play sessions.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    public class Link { public string kind = "other", title = "", url = ""; }

    public class Game
    {
        /// Whether a game is a file inside an archive, written the way RetroArch does: "folder\pack.zip#game.nes". A # anywhere else is just part of a name.
        public static bool Packed(string path) { return Regex.IsMatch(path, @"\.(zip|7z|apk)#", RegexOptions.IgnoreCase); }
        /// The file on the disk that holds a game.
        public static string Disk(string path) { var m = Regex.Match(path, @"^(.+?\.(zip|7z|apk))#", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value : path; }

        public string id, path, title, region, sys, sysName, core;
        public string art = "";        // "", "icon" or "box"
        public int artV;
        public int shot;               // screenshot version, 0 when there is none
        public int titleShot;          // the same for a picture of the title screen
        public string artAt = "";      // when pictures were last looked for
        public string artFrom = "";    // the name of the cover in the collection, "*local", "*yours" or "*none"; "" means not checked yet (since 2.3)
        public bool customArt, customTitle, fromPlaylist;
        public long size, mtime;
        public bool fav, hidden;
        public string emu = "";        // the person's own choice of emulator, if any
        public string note = "";       // the person's own note
        public string guide = "";      // a guide the person saved for this game
        public string last = "";       // ISO time last played
        public string added = "";
        public double seconds;
        public int plays;
        // since 2.0
        public string status = "";     // "", "playing", "done" or "full"
        public bool statusSet;         // chosen by hand, so playing doesn't change it
        public int rating;             // 1 to 10, 0 when not rated
        public string official = "", dev = "", pub = "", genre = "", date = "", desc = "", wiki = "";
        public string infoAt = "";     // when details were last looked for
        public List<string> edited = new List<string>(); // details changed by hand; lookups leave these alone
        public List<Link> links = new List<Link>();
        public string manual = "";     // a PDF on this PC
        // since 2.1, for the museum
        public List<Memo> memos = new List<Memo>();
        public List<Pic> pics = new List<Pic>();
        public string review = "", reviewTitle = "", reviewAt = ""; // the person's own review (since 2.5)
        public WishPast wish;          // set when the game came from the wishlist (since 2.2)
        // since 2.6
        public string from = "";       // the page of the Game Store it came from
        public Dictionary<string, string> ran = new Dictionary<string, string>(); // how it went in each emulator last time: "ok" or "closed"
        public List<Aim> aims = new List<Aim>(); // the person's own goals for it (since 3.0)
        public string backdrop = "";              // the background of its page, "" for the automatic one (since 3.1)
        public List<Clip> clips = new List<Clip>(); // trailers the person added
        public List<string> clipsOff = new List<string>(); // trailers that came with the program and were taken away
        // since 3.3: how its file is doing, see Lost.cs
        public string lost = "", lostAt = "", lostWhy = "", lostOf = ""; // what is wrong, since when, in words, and the size and time of a damaged file
        public string print = "";                 // what its contents add up to, so that it is known again elsewhere
    }

    public class Session { public string id, game, title, sys, sysName, start; public double seconds; }
    public class Event { public string at, kind, game, title, sys, sysName; }
    public class Coll { public string id, name, made; public List<string> games = new List<string>(); }

    /// One way of starting games: a connected emulator, a second copy of one, or any other program.
    public class Setup
    {
        public string id, name, kind, path, args = "", core = "";
        public List<string> systems = new List<string>();
    }

    public class Db
    {
        public int v;                                // 2 since version 2.0
        public Dictionary<string, string> emus = new Dictionary<string, string>();
        public List<string> folders = new List<string>();
        public List<Game> games = new List<Game>();
        public List<Game> past = new List<Game>();   // games that went missing but have history worth keeping
        public bool fullscreen = true;
        public bool autoArt = true;
        public string name = "";           // the person's name on their profile
        public int meV;                    // profile picture version, 0 when there is none
        public string bgColor = "#13100a";
        public int bgV;                    // background picture version, 0 when there is none
        public bool bgOn;                  // show the picture rather than the colour
        public int bgDim = 65;             // only read when upgrading from 1.x
        // since 2.0
        public bool autoInfo = true;
        public string theme = "hex", accent = "#f7b90f";
        public int bgBright = 35, bgBlur, bgOpacity = 100;
        public Dictionary<string, string> emuArgs = new Dictionary<string, string>(); // extra launch options per connected emulator
        public Dictionary<string, string> sysEmu = new Dictionary<string, string>();  // the emulator to use for a console
        public List<Setup> setups = new List<Setup>();
        public List<Coll> collections = new List<Coll>();
        public List<Session> sessions = new List<Session>();
        public List<Event> events = new List<Event>();
        public List<Visit> visits = new List<Visit>(); // museum pages opened lately, newest first (since 2.1)
        public Wheel wheel = new Wheel();            // the roulette's filters and settings (since 2.2)
        public List<Spin> spins = new List<Spin>();  // what the roulette picked, oldest first (since 2.2)
        public List<Wish> wishes = new List<Wish>();             // games the person would like to have (since 2.2)
        public List<WishCat> wishCats = new List<WishCat>();
        public int wishMoved;                        // how many wishes have moved to the library
        public int histV = 1;                        // goes up whenever sessions, events or spins change
        // since 2.5
        public string me = "";                       // the profile in use; its things are in this class and in Game
        public List<Person> people = new List<Person>(); // every profile, the one in use included
        public List<Act> feed = new List<Act>();     // activity, oldest first
        public List<string> feedHide = new List<string>(); // kinds of activity not shown
        public bool feedReady;                       // the feed has been started from the history kept before 2.5
        public List<Won> won = new List<Won>();      // achievements unlocked
        public List<Playlist> playlists = new List<Playlist>();
        public List<Track> tracks = new List<Track>(); // music files, shared by all profiles like the games
        public List<string> musicFolders = new List<string>(), musicSkip = new List<string>();
        public Dictionary<string, bool> albumOk = new Dictionary<string, bool>(); // pictures in music files that have been checked
        public int feedV = 1, musicV = 1;
        // since 2.6
        public List<Install> installs = new List<Install>(); // emulators this program put on the PC
        public string emuPlace = "", gamePlace = "";         // where new ones go; empty for the usual place
        // since 2.7
        public List<string> storeOff = new List<string>();   // sources of the Game Store that are switched off
        public bool storeKnown;                              // the store's "work in progress" notice isn't wanted any more

        // since 3.0
        public List<Show> shows = new List<Show>();          // how the profile page is laid out; empty for the original layout
        public List<string> passed = new List<string>();     // suggestions that were waved away
        // since 3.1
        public List<Part> page = new List<Part>();           // how the game pages are laid out; empty for the original layout
        public List<string> castFavs = new List<string>();   // favorite characters
        public List<CastSet> castSets = new List<CastSet>();
        public Dictionary<string, string> castNotes = new Dictionary<string, string>();
        public List<CastSeen> castSeen = new List<CastSeen>(); // newest first
        public List<CastFix> cast = new List<CastFix>();     // corrections, pictures and characters added by hand; shared by all profiles
        public List<CastFound> castFound = new List<CastFound>();
        public bool castArt = true;                          // show the pictures from characters' articles

        // since 3.2: new versions of the program itself
        public bool upAuto = true;                           // look for them once a day
        public string upAt = "", upFrom = "";                // when that last worked; the version before an update that is being put in place
        public Newer newer;                                  // the newest one found, null when this is it

        // since 3.3
        public Dictionary<string, string> volumes = new Dictionary<string, string>(); // which drive each game folder was on

        public Scene scene = new Scene();                    // the moving background, see Scenes.cs
        public Hand hand = new Hand();                       // Handheld Mode, see Hand.cs
        public Dictionary<string, string> secrets = new Dictionary<string, string>(); // entries of the secrets encyclopedia, "found" or "want"
        public bool secretsOpen;                             // show spoilers without asking

        public PadSet pads = new PadSet();                   // controllers, see Pads.cs
        public Big big = new Big();                          // Big Screen Mode

        /// Anything here means the game must be remembered even if its file goes away.
        public bool Worth(Game g)
        {
            return g.plays > 0 || g.fav || g.hidden || g.customTitle || g.customArt || g.note != "" || g.guide != "" || g.rating > 0 || g.review != "" || g.reviewTitle != "" || people.Any(p => p.Knows(g.id)) || tracks.Any(t => t.linked && t.game == g.id)
                || g.status != "" || g.edited.Count > 0 || g.links.Count > 0 || g.manual != "" || g.memos.Count > 0 || g.pics.Count > 0 || g.aims.Count > 0 || g.backdrop != "" || g.clips.Count > 0 || cast.Any(c => c.add.Contains("g:" + g.id)) || g.wish != null || shows.Any(s => s.picks.Contains(g.id)) || wishes.Any(w => w.kept.Contains(g.id)) || spins.Any(s => s.game == g.id) || wheel.skip.Contains(g.id) || collections.Any(c => c.games.Contains(g.id));
        }

        /// A moved file gets a new id; everything that pointed at the old one follows it.
        public void Rename(string from, string to)
        {
            Follow(collections, sessions, events, spins, wheel, wishes, visits, feed, shows, from, to);
            foreach (var p in people)
            {
                Follow(p.collections, p.sessions, p.events, p.spins, p.wheel, p.wishes, p.visits, p.feed, p.shows, from, to);
                Mine m;
                if (p.mine.TryGetValue(from, out m)) { p.mine.Remove(from); p.mine[to] = m; }
            }
            foreach (var t in tracks) if (t.game == from) { t.game = to; musicV++; }
            foreach (var c in cast) { int i = c.add.IndexOf("g:" + from); if (i >= 0) c.add[i] = "g:" + to; }
            histV++; feedV++;
        }

        static void Follow(List<Coll> collections, List<Session> sessions, List<Event> events, List<Spin> spins, Wheel wheel, List<Wish> wishes, List<Visit> visits, List<Act> feed, List<Show> shows, string from, string to)
        {
            foreach (var s in shows) { int i = s.picks.IndexOf(from); if (i >= 0) s.picks[i] = to; }
            foreach (var c in collections)
            {
                int i = c.games.IndexOf(from);
                if (i < 0) continue;
                if (c.games.Contains(to)) c.games.RemoveAt(i); else c.games[i] = to;
            }
            foreach (var s in sessions) if (s.game == from) s.game = to;
            foreach (var e in events) if (e.game == from) e.game = to;
            foreach (var s in spins) if (s.game == from) s.game = to;
            if (wheel.skip.Remove(from) && !wheel.skip.Contains(to)) wheel.skip.Add(to);
            foreach (var w in wishes) if (w.kept.Remove(from) && !w.kept.Contains(to)) w.kept.Add(to);
            visits.RemoveAll(v => v.key == to);
            foreach (var v in visits) if (v.key == from) v.key = to;
            foreach (var x in feed)
            {
                if (x.game == from) x.game = to;
                int i = x.games == null ? -1 : x.games.IndexOf(from);
                if (i >= 0) x.games[i] = to;
            }
        }

        /// Brings an older or hand-edited file up to date. Only ever adds.
        public void Upgrade()
        {
            games = games.Where(g => g != null && g.id != null && g.path != null).GroupBy(g => g.id).Select(g => g.First()).ToList();
            past = past.Where(g => g != null && g.id != null && g.path != null).GroupBy(g => g.id).Select(g => g.First()).ToList();
            sessions = sessions.Where(s => s != null && s.id != null).GroupBy(s => s.id).Select(s => s.First()).ToList();
            wheel = wheel ?? new Wheel();
            spins = (spins ?? new List<Spin>()).Where(s => s != null && s.game != null && s.at != null).ToList();
            wishes = (wishes ?? new List<Wish>()).Where(w => w != null && !string.IsNullOrEmpty(w.id) && !string.IsNullOrEmpty(w.title)).GroupBy(w => w.id).Select(w => w.First()).ToList();
            wishCats = (wishCats ?? new List<WishCat>()).Where(c => c != null && !string.IsNullOrEmpty(c.id)).ToList();
            if (v < 2)
            {
                bgBright = Math.Max(10, 100 - bgDim);
                foreach (var g in games.Concat(past)) if (g.status == "" && g.seconds >= 60) g.status = "playing";
                v = 2;
            }
            people = (people ?? new List<Person>()).Where(p => p != null && !string.IsNullOrEmpty(p.id)).GroupBy(p => p.id).Select(p => p.First()).ToList();
            feed = (feed ?? new List<Act>()).Where(x => x != null && !string.IsNullOrEmpty(x.id) && x.at != null).ToList();
            won = (won ?? new List<Won>()).Where(w => w != null && w.id != null).GroupBy(w => w.id).Select(w => w.First()).ToList();
            playlists = (playlists ?? new List<Playlist>()).Where(p => p != null && !string.IsNullOrEmpty(p.id)).ToList();
            tracks = (tracks ?? new List<Track>()).Where(t => t != null && !string.IsNullOrEmpty(t.id) && !string.IsNullOrEmpty(t.path)).GroupBy(t => t.id).Select(t => t.First()).ToList();
            installs = (installs ?? new List<Install>()).Where(i => i != null && i.id != null && !string.IsNullOrEmpty(i.dir) && i.exe != null).ToList();
            foreach (var g in games.Concat(past)) { g.from = g.from ?? ""; g.ran = g.ran ?? new Dictionary<string, string>(); g.aims = Personal.Clean(g.aims); g.backdrop = g.backdrop ?? ""; g.clips = Media.Clean(g.clips); g.clipsOff = g.clipsOff ?? new List<string>(); }
            page = Media.Clean(page); castFavs = castFavs ?? new List<string>(); castNotes = castNotes ?? new Dictionary<string, string>();
            castSets = Clean(castSets); castSeen = (castSeen ?? new List<CastSeen>()).Where(x => x != null && x.id != null).ToList();
            castFound = (castFound ?? new List<CastFound>()).Where(x => x != null && !string.IsNullOrEmpty(x.id) && x.games != null).ToList();
            cast = (cast ?? new List<CastFix>()).Where(x => x != null && !string.IsNullOrEmpty(x.id)).GroupBy(x => x.id).Select(x => x.First()).ToList();
            foreach (var c in cast) { c.add = c.add ?? new List<string>(); c.drop = c.drop ?? new List<string>(); c.pics = c.pics ?? new List<Pic>(); c.face = c.face ?? ""; }
            upAt = upAt ?? ""; upFrom = upFrom ?? ""; volumes = volumes ?? new Dictionary<string, string>();
            foreach (var g in games.Concat(past)) { g.lost = g.lost ?? ""; g.lostAt = g.lostAt ?? ""; g.lostWhy = g.lostWhy ?? ""; g.lostOf = g.lostOf ?? ""; g.print = g.print ?? ""; }
            foreach (var g in past) g.lost = "";
            scene = Scenes.Clean(scene); hand = Hand.Clean(hand); secrets = Secrets.Clean(secrets); pads = PadSet.Clean(pads, hand); big = Big.Clean(big);
            shows = Personal.Clean(shows); passed = passed ?? new List<string>();
            foreach (var p in people)
            {
                p.page = Media.Clean(p.page); p.castFavs = p.castFavs ?? new List<string>(); p.castNotes = p.castNotes ?? new Dictionary<string, string>();
                p.castSets = Clean(p.castSets); p.castSeen = (p.castSeen ?? new List<CastSeen>()).Where(x => x != null && x.id != null).ToList();
                p.scene = Scenes.Clean(p.scene); p.hand = Hand.Clean(p.hand); p.secrets = Secrets.Clean(p.secrets); p.pads = PadSet.Clean(p.pads, p.hand); p.big = Big.Clean(p.big);
                p.shows = Personal.Clean(p.shows); p.passed = p.passed ?? new List<string>();
                foreach (var m in p.mine.Values) m.aims = Personal.Clean(m.aims);
            }
            if (!people.Any(p => p.id == me))
            {
                if (me == "" && !people.Any(p => p.id == "main")) me = "main"; // everything saved so far belongs to the first profile
                people.Insert(0, new Person { id = me, made = DateTime.UtcNow.ToString("o") });
            }
            if (!feedReady) Begin();
        }

        static List<CastSet> Clean(List<CastSet> l) { l = (l ?? new List<CastSet>()).Where(x => x != null && !string.IsNullOrEmpty(x.id)).ToList(); foreach (var x in l) x.ids = x.ids ?? new List<string>(); return l; }

        /// Starts the activity feed with what the history already holds. Ratings and collections had no dates, so they are left out.
        void Begin()
        {
            foreach (var s in sessions.Where(s => s.start != null)) feed.Add(new Act { id = s.id, at = s.start, kind = "play", game = s.game, title = s.title, sys = s.sys, sysName = s.sysName, seconds = s.seconds });
            foreach (var e in events.Where(e => e.at != null)) feed.Add(new Act { id = Guid.NewGuid().ToString("N"), at = e.at, kind = e.kind, game = e.game, title = e.title, sys = e.sys, sysName = e.sysName });
            foreach (var day in games.Where(g => g.added != null && g.added.Length > 10).GroupBy(g => g.added.Substring(0, 10)))
                if (day.Count() <= 3) foreach (var g in day) feed.Add(new Act { id = Guid.NewGuid().ToString("N"), at = g.added, kind = "add", game = g.id, title = g.title, sys = g.sys, sysName = g.sysName, n = 1 });
                else feed.Add(new Act { id = Guid.NewGuid().ToString("N"), at = day.Max(g => g.added), kind = "add", n = day.Count(), games = day.Take(6).Select(g => g.id).ToList() });
            feed = feed.OrderBy(x => x.at, StringComparer.Ordinal).ToList();
            if (feed.Count > 3000) feed.RemoveRange(0, feed.Count - 3000);
            feedReady = true;
        }
    }

    /// Times games while they run. What is running is noted on disk every few seconds, so time survives a crash or restart.
    public static class Play
    {
        public class Live : Session { public int pid; public long procStart; public string beat, emu, with; public bool back; } // back: the library's window takes the screen again afterwards

        static readonly List<Live> live = new List<Live>();
        static string File_ { get { return Path.Combine(App.DataDir, "playing.json"); } }
        public static int Running;
        public static string Note = "", NoteGame = "";
        public static long NoteAt;
        const double Least = 5; // shorter runs are failed starts, not play

        public static string[] Now() { lock (App.Gate) return live.Select(l => l.game).ToArray(); }

        static void Remember()
        {
            lock (App.Gate)
            {
                try
                {
                    if (live.Count == 0) { File.Delete(File_); return; }
                    string tmp = File_ + ".tmp";
                    File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(live), Encoding.UTF8);
                    if (File.Exists(File_)) File.Replace(tmp, File_, null); else File.Move(tmp, File_);
                }
                catch (IOException) { } // the next beat tries again
                catch (UnauthorizedAccessException) { }
            }
        }

        public static void Begin(Game g, string emuName, string with, bool back, Func<Process> start)
        {
            var l = new Live { id = Guid.NewGuid().ToString("N"), game = g.id, title = g.title, sys = g.sys, sysName = g.sysName, emu = emuName, with = with, back = back };
            lock (App.Gate)
            {
                if (live.Any(x => x.game == g.id)) throw new UserError(g.title + " is already running.");
                live.Add(l);
            }
            Process p;
            try { p = start(); }
            catch (System.ComponentModel.Win32Exception e)
            {
                lock (App.Gate) live.Remove(l);
                throw new UserError(emuName + " wouldn't start: " + e.Message);
            }
            l.start = l.beat = DateTime.UtcNow.ToString("o");
            l.pid = p.Id;
            try { l.procStart = p.StartTime.ToUniversalTime().Ticks; } catch (Exception) { } // it may have closed already
            Remember();
            lock (App.Gate) { var x = App.Feed("play", g); x.id = l.id; x.at = l.start; }
            App.Save();
            var front = new Thread(() => { try { using (var q = Process.GetProcessById(l.pid)) App.BringForward(q); } catch (Exception) { } }) { IsBackground = true };
            front.Start();
            Follow(p, l, true);
        }

        /// Puts a running game in front again.
        public static void Front(string game)
        {
            int pid; lock (App.Gate) { var l = live.FirstOrDefault(x => x.game == game); if (l == null) return; pid = l.pid; }
            try { using (var p = Process.GetProcessById(pid)) App.BringForward(p); } catch (ArgumentException) { } catch (InvalidOperationException) { } // it has just closed
        }

        static void Follow(Process p, Live l, bool ours)
        {
            Interlocked.Increment(ref Running);
            var t = new Thread(() =>
            {
                try
                {
                    var clock = Stopwatch.StartNew();
                    double seen = 0;
                    bool over;
                    do
                    {
                        over = p.WaitForExit(5000);
                        double now = clock.Elapsed.TotalSeconds;
                        // A long gap means the PC was asleep, not that someone was playing.
                        lock (App.Gate) { l.seconds += Math.Min(now - seen, 15); l.beat = DateTime.UtcNow.ToString("o"); }
                        seen = now;
                        if (!over) Remember();
                    } while (!over);
                    int code = 0;
                    if (l.with != null) lock (App.Gate) { var g = App.Data.games.FirstOrDefault(x => x.id == l.game); if (g != null && (l.seconds >= 60 || l.seconds < 3)) g.ran[l.with] = l.seconds >= 60 ? "ok" : "closed"; }
                    if (ours) try { code = p.ExitCode; } catch (InvalidOperationException) { }
                    string why = ours && l.seconds < Least && code != 0 ? Os.Why(p.StartInfo.FileName, code) : null;
                    if (ours && l.seconds < Least && (code != 0 || l.seconds < 3))
                        lock (App.Gate)
                        {
                            Note = why != null ? l.emu + " couldn't start " + l.title + ". " + why : l.emu + " closed as soon as it opened " + l.title + (code == 0 ? "" : " (error " + code + ")") + ". Try opening the game in " + l.emu + " itself to see what it says. A missing BIOS or a damaged file are the usual reasons.";
                            NoteGame = l.game; NoteAt = DateTime.UtcNow.Ticks / 10000;
                        }
                    else lock (App.Gate) if (NoteGame == l.game) NoteGame = "";
                }
                finally
                {
                    Finish(l);
                    Interlocked.Decrement(ref Running);
                    p.Dispose();
                    if (l.back) App.ComeBack(l.pid);
                }
            }) { IsBackground = true };
            t.Start();
        }

        /// Files a finished session away. The id makes sure it can never be counted twice.
        static void Finish(Live l)
        {
            lock (App.Gate)
            {
                var d = App.Data;
                if (l.seconds >= Least && !d.sessions.Any(s => s.id == l.id))
                {
                    var g = d.games.Concat(d.past).FirstOrDefault(x => x.id == l.game);
                    if (g != null)
                    {
                        g.seconds += l.seconds; g.plays++;
                        if (string.CompareOrdinal(l.start, g.last) > 0) g.last = l.start;
                        if (g.status == "" && !g.statusSet && g.seconds >= 60) g.status = "playing";
                    }
                    d.sessions.Add(new Session { id = l.id, game = l.game, title = l.title, sys = l.sys, sysName = l.sysName, start = l.start, seconds = Math.Round(l.seconds) });
                    d.histV++;
                }
                var line = d.feed.FirstOrDefault(f => f.id == l.id);
                if (line != null) { if (l.seconds < Least) d.feed.Remove(line); else line.seconds = Math.Round(l.seconds); d.feedV++; } // a failed start isn't activity
                App.Save();
                live.Remove(l);
                Remember();
            }
        }

        /// After a restart: keep timing games that are still running, and file away those that are not.
        public static void Recover()
        {
            if (!File.Exists(File_)) return;
            List<Live> was;
            try { was = new JavaScriptSerializer().Deserialize<List<Live>>(File.ReadAllText(File_, Encoding.UTF8)); }
            catch (Exception) { return; }
            foreach (var l in was ?? new List<Live>())
            {
                if (l == null || l.id == null || l.start == null) continue;
                lock (App.Gate) live.Add(l);
                Process p = null;
                try
                {
                    p = Process.GetProcessById(l.pid);
                    // Windows reuses process numbers, so the start time has to match too.
                    if (l.procStart == 0 || Math.Abs(p.StartTime.ToUniversalTime().Ticks - l.procStart) > 20000000L) { p.Dispose(); p = null; }
                }
                catch (Exception) { p = null; }
                if (p == null) { Finish(l); continue; }
                double gap = (DateTime.UtcNow - DateTime.Parse(l.beat, null, System.Globalization.DateTimeStyles.RoundtripKind)).TotalSeconds;
                l.seconds += Math.Max(0, Math.Min(gap, 12 * 3600)); // the game ran on while the library was closed
                Follow(p, l, false);
            }
        }
    }
}

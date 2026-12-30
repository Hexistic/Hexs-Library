// Everything the window can ask for.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    public static partial class App
    {
        static readonly string[] Themes = { "hex", "playstation", "nintendo", "xbox", "gameboy", "retro", "minimal" };
        static readonly string[] Statuses = { "", "playing", "done", "full" };

        // ---------- reading requests ----------

        static string Str(Dictionary<string, object> a, string k)
        {
            object v;
            return a.TryGetValue(k, out v) && v != null ? v.ToString() : null;
        }
        static string Cut(string s, int max) { s = (s ?? "").Trim(); return s.Length > max ? s.Substring(0, max) : s; }
        static int Num(Dictionary<string, object> a, string k, int min, int max)
        {
            int n;
            if (!int.TryParse(Str(a, k), out n)) throw new UserError("That number couldn't be read.");
            return Math.Max(min, Math.Min(max, n));
        }
        static List<string> Strings(Dictionary<string, object> a, string k)
        {
            object v;
            a.TryGetValue(k, out v);
            var many = v as IEnumerable;
            return v == null ? new List<string>() : v is string ? new List<string> { (string)v } : many == null ? new List<string>() : many.Cast<object>().Where(x => x != null).Select(x => x.ToString()).ToList();
        }
        static bool Color(string s) { return s != null && Regex.IsMatch(s, "^#[0-9a-fA-F]{6}\\z"); }

        static Game Find(string id)
        {
            lock (Gate)
            {
                var g = Data.games.FirstOrDefault(x => x.id == id);
                if (g == null) throw new UserError("That game is no longer in the library.");
                return g;
            }
        }
        static Coll FindColl(string id)
        {
            var c = Data.collections.FirstOrDefault(x => x.id == id);
            if (c == null) throw new UserError("That collection no longer exists.");
            return c;
        }

        // ---------- what the window shows ----------

        static object State()
        {
            lock (Gate)
            {
                var setups = Emulators.Setups();
                return new
                {
                    busy = Busy,
                    artNote = ArtNote,
                    infoNote = InfoNote,
                    launchNote = Play.Note, launchNoteAt = Play.NoteAt, launchNoteGame = Play.NoteGame,
                    playing = Play.Now(), dl = Downloads.Summary(), up = Updates.State(false),
                    Data.me, people = Data.people.Select(p => new { p.id, name = p.id == Data.me ? Data.name : p.name, meV = p.id == Data.me ? Data.meV : p.meV, accent = p.id == Data.me ? Data.accent : p.accent }).ToArray(),
                    Data.feedV, Data.musicV, tracks = Data.tracks.Count, fresh = Data.won.Where(w => !w.seen).Select(w => w.id).ToArray(),
                    Data.fullscreen, Data.storeKnown, Data.autoArt, Data.autoInfo, Data.histV, Data.visits, Data.shows, Data.passed, Data.page, Data.castFavs, Data.castSets, Data.castNotes, Data.castSeen, Data.cast, Data.castFound, Data.castArt,
                    look = new { Data.name, Data.meV, Data.theme, Data.accent, Data.bgColor, Data.bgV, Data.bgOn, Data.bgBright, Data.bgBlur, Data.bgOpacity },
                    folders = Data.folders.Select(f => new { path = f, missing = !Directory.Exists(f) }).ToArray(),
                    systems = Systems.All.Select(s => new { id = s.Id, name = s.Name }).ToArray(),
                    Data.sysEmu, Data.wheel, seen = Picked, Data.wishCats, Data.wishMoved, wishes = WishState(),
                    collections = Data.collections.Select(c => new { c.id, c.name, c.made, c.games }).ToArray(),
                    known = Emulators.All.Select(e => new { id = e.Id, name = e.Name, path = Data.emus.ContainsKey(e.Id) ? Data.emus[e.Id] : "" }).ToArray(),
                    emus = setups.Select(s => new { s.id, s.name, s.kind, s.path, s.args, s.core, s.systems, extra = s.id != s.kind, missing = !Emulators.Exists(s.path), plays = Emulators.Covers(s), files = s.systems.Count > 0 || Emulators.Get(s.kind) == null ? new string[0] : Emulators.Get(s.kind).Files }).ToArray(),
                    games = Data.games.Select(g => new { g, can = Emulators.CanPlay(g, setups) }).Select(x => new
                    {
                        x.g.id, x.g.title, x.g.region, x.g.sys, x.g.sysName, x.g.art, x.g.artV, x.g.shot, x.g.titleShot, x.g.customArt, x.g.customTitle, x.g.fav, x.g.hidden, x.g.note, x.g.guide,
                        x.g.last, x.g.added, x.g.seconds, x.g.plays, x.g.path, x.g.size, x.g.status, x.g.rating, x.g.official, x.g.dev, x.g.pub, x.g.genre, x.g.date, x.g.edited, x.g.links, x.g.memos, x.g.pics, x.g.wiki, x.g.wish, x.g.from, x.g.ran, x.g.review, x.g.reviewTitle, x.g.reviewAt, x.g.aims, x.g.backdrop, x.g.clips, x.g.clipsOff,
                        seek = Busy != "" && Data.autoArt && x.g.art != "box" && !x.g.customArt && x.g.artFrom == "" && Systems.Get(x.g.sys) != null, // its cover is being looked for
                        manual = x.g.manual != "", looked = x.g.infoAt != "",
                        own = x.g.emu,
                        emu = Emulators.Pick(x.g, x.can, setups),
                        x.can, runs = Shop.Runs(x.g), fails = x.can.Length > 0 && Shop.Fails(x.g, setups.First(s => s.id == Emulators.Pick(x.g, x.can, setups)).kind),
                        need = Emulators.Need(x.g, x.can, setups)
                    }).ToArray()
                };
            }
        }

        static object Ok = new { ok = true };

        static object Api(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "state": return State();
                case "history":
                    lock (Gate) return new { v = Data.histV, sessions = Data.sessions.ToArray(), events = Data.events.ToArray(), spins = Data.spins.ToArray() };
                case "about":
                    {
                        var g = Find(Str(a, "id"));
                        return new { g.desc, g.wiki };
                    }

                // ----- emulators -----
                case "detect":
                    Background("Looking for emulators", () =>
                    {
                        foreach (var kv in Emulators.Detect())
                        {
                            bool isNew;
                            lock (Gate)
                            {
                                // Also mends a connection whose program has moved.
                                isNew = !Data.emus.ContainsKey(kv.Key) || !File.Exists(Data.emus[kv.Key]);
                                if (isNew) Data.emus[kv.Key] = kv.Value;
                            }
                            if (isNew) Emulators.ImportFolders(kv.Key, kv.Value);
                        }
                        Save();
                        Busy = "Filling your shelves";
                        Scanner.Refresh();
                    });
                    return State();
                case "connect":
                    {
                        var emu = Emulators.Get(Str(a, "id"));
                        if (emu == null) throw new UserError("Unknown emulator.");
                        string exe = Str(a, "path") ?? PickFile("Find " + Os.Wanted(emu), Os.Filter(emu));
                        if (exe == null) return State();
                        exe = Program(exe);
                        lock (Gate) Data.emus[emu.Id] = exe;
                        Emulators.ImportFolders(emu.Id, exe);
                        Save();
                        Background("Reading games from " + emu.Name, Scanner.Refresh);
                        return State();
                    }
                case "disconnect":
                    lock (Gate)
                    {
                        string id = Str(a, "id") ?? "";
                        Data.emus.Remove(id);
                        if (id == "retroarch") Data.games.RemoveAll(g => g.fromPlaylist && !Data.Worth(g));
                    }
                    Save();
                    return State();
                case "readfolders":
                    {
                        var s = Emulators.Setup(Str(a, "id"));
                        if (s == null) throw new UserError("That emulator is no longer connected.");
                        if (!File.Exists(s.path)) throw new UserError(s.name + " has moved. Show me where it is first.");
                        Emulators.ImportFolders(s.kind, s.path);
                        Emulators.Forget();
                        Save();
                        Background("Reading games from " + s.name, Scanner.Refresh);
                        return State();
                    }
                case "pickprogram": return new { path = PickFile("Choose the emulator's program", Os.Programs) ?? "" };
                case "pickcore":
                    {
                        string ra = Str(a, "near") ?? "";
                        string dir = ra != "" && File.Exists(ra) ? Os.RaCores(ra)[0] : "";
                        return new { path = PickFile("Choose a RetroArch core", "RetroArch cores|*" + Os.Core, dir) ?? "" };
                    }
                case "savesetup":
                    {
                        string id = Str(a, "id") ?? "";
                        string args = Cut(Str(a, "args"), 500);
                        if (args.Contains("\r") || args.Contains("\n")) throw new UserError("Launch options have to be on one line.");
                        if (Emulators.Get(id) != null)
                        {
                            lock (Gate) if (args == "") Data.emuArgs.Remove(id); else Data.emuArgs[id] = args;
                            Save();
                            return State();
                        }
                        string kind = Str(a, "kind") ?? "custom", title = Cut(Str(a, "name"), 40), core = Str(a, "core") ?? "";
                        if (kind != "custom" && Emulators.Get(kind) == null) throw new UserError("Unknown emulator.");
                        if (title == "") throw new UserError("Give this setup a name.");
                        string path = Program(Str(a, "path"));
                        var systems = Strings(a, "systems").Where(s => Systems.Get(s) != null).Distinct().ToList();
                        if (kind == "custom" && systems.Count == 0) throw new UserError("Pick at least one console it plays.");
                        if (core != "" && (!File.Exists(core) || !core.EndsWith(Os.Core, StringComparison.OrdinalIgnoreCase))) throw new UserError("That isn't a RetroArch core.");
                        lock (Gate)
                        {
                            var s = Data.setups.FirstOrDefault(x => x.id == id);
                            if (s == null) Data.setups.Add(s = new Setup { id = "own-" + Guid.NewGuid().ToString("N").Substring(0, 10) });
                            s.name = title; s.kind = kind; s.path = path; s.args = args; s.core = kind == "retroarch" ? core : ""; s.systems = systems;
                        }
                        Save();
                        return State();
                    }
                case "dropsetup":
                    lock (Gate)
                    {
                        string id = Str(a, "id") ?? "";
                        Data.setups.RemoveAll(s => s.id == id);
                        foreach (var k in Data.sysEmu.Where(kv => kv.Value == id).Select(kv => kv.Key).ToList()) Data.sysEmu.Remove(k);
                    }
                    Save();
                    return State();
                case "consoleemu":
                    lock (Gate)
                    {
                        string sys = Str(a, "sys") ?? "", emu = Str(a, "emu") ?? "";
                        if (Systems.Get(sys) == null) throw new UserError("Unknown console.");
                        if (emu == "") Data.sysEmu.Remove(sys);
                        else if (Emulators.Setup(emu) == null) throw new UserError("That emulator is no longer connected.");
                        else Data.sysEmu[sys] = emu;
                    }
                    Save();
                    return State();

                // ----- folders and scanning -----
                case "addfolder":
                    {
                        string dir = Str(a, "path") ?? PickFolder();
                        if (dir == null) return State();
                        if (!Directory.Exists(dir)) throw new UserError("That folder doesn't exist.");
                        AddFolder(dir);
                        Save();
                        Background("Reading " + Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar)), Scanner.Refresh);
                        return State();
                    }
                case "removefolder":
                    lock (Gate) Data.folders.Remove(Str(a, "path"));
                    Save();
                    Background("Tidying the shelves", Scanner.Refresh);
                    return State();
                case "rescan":
                    Background("Checking your shelves", Scanner.Refresh);
                    return State();
                case "art":
                    Background("Finding pictures", () => Scanner.FetchArt(true));
                    return State();
                case "info":
                    {
                        List<string> ids;
                        lock (Gate) ids = Data.games.Where(g => g.desc == "" || g.dev == "" || g.genre == "" || g.date == "").Select(g => g.id).ToList();
                        Background("Looking up game details", () => Info.Fetch(ids));
                        return State();
                    }
                case "duplicates": return Duplicates.Find();

                // ----- pictures -----
                case "pickpicture":
                    {
                        string img = Str(a, "path") ?? PickFile("Choose a picture", "Pictures|*.png;*.jpg;*.jpeg;*.jfif;*.webp;*.avif;*.bmp;*.gif",
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
                        if (img == null) return new { pending = "" };
                        if (!File.Exists(img)) throw new UserError("That file has been moved or deleted.");
                        if (new FileInfo(img).Length > Guard.MaxBytes) throw new UserError("That picture is over " + Guard.MaxBytes / 1048576 + " MB. Try a smaller one.");
                        byte[] bytes = File.ReadAllBytes(img); // only ever read: the original is never changed or deleted
                        Guard.Check(bytes);
                        lock (Gate) { pendingId = Guid.NewGuid().ToString("N"); pendingBytes = bytes; return new { pending = pendingId }; }
                    }
                case "droppicture":
                    lock (Gate) { pendingId = ""; pendingBytes = null; }
                    return Ok;
                case "usepicture":
                    {
                        // The page checked these exact pixels; the original file is not used from here on.
                        string what = Str(a, "what");
                        if (what != "bg" && what != "me" && what != "cover" && what != "museum" && what != "wish" && what != "cast") throw new UserError("Unknown request.");
                        Game g = what == "cover" || what == "museum" ? Find(Str(a, "game")) : null;
                        Wish wish = what == "wish" ? FindWish(Str(a, "game")) : null;
                        string who = what == "cast" ? CastId(new Dictionary<string, object> { { "id", Str(a, "game") } }) : null;
                        string kind = Str(a, "kind") ?? "screenshot", pic = Guid.NewGuid().ToString("N");
                        if (!Museum.PicKinds.Contains(kind)) throw new UserError("Unknown kind of picture.");
                        if (what == "museum" && g.pics.Count >= 100) throw new UserError("That's 100 pictures for one game. Remove one first.");
                        lock (Gate)
                        {
                            if (pendingId == "" || Str(a, "id") != pendingId) throw new UserError("Choose the picture again.");
                            pendingId = ""; pendingBytes = null;
                        }
                        try
                        {
                            byte[] img = Convert.FromBase64String(Str(a, "data") ?? "");
                            Guard.CheckResult(img);
                            Directory.CreateDirectory(Path.Combine(DataDir, "look"));
                            if (what == "museum" || who != null) Art.SaveLook(img, Museum.MinePath(pic)); else if (g != null) Art.SaveBox(img, g.id); else if (wish != null) Art.SaveBox(img, wish.id); else Art.SaveLook(img, LookPath(what + "-draft"));
                        }
                        catch (FormatException) { throw new UserError("That picture couldn't be read."); }
                        catch (ArgumentException) { throw new UserError("That picture couldn't be read."); }
                        if (wish != null)
                        {
                            lock (Gate) { wish.art = "box"; wish.customArt = true; wish.artV++; wish.artFrom = "*yours"; }
                            Save();
                            return State();
                        }
                        if (who != null)
                        {
                            lock (Gate) { var f = FixOf(who); if (f.pics.Count >= 60) throw new UserError("That's 60 pictures for one character. Remove one first."); f.pics.Add(new Pic { id = pic, kind = "other", caption = Cut(Str(a, "caption"), 200), at = DateTime.UtcNow.ToString("o") }); if (Str(a, "face") == "True") f.face = pic; }
                            Save();
                            return State();
                        }
                        if (g == null) return new { draft = Stamp() }; // kept aside until the person presses Save
                        lock (Gate)
                            if (what == "museum") g.pics.Add(new Pic { id = pic, kind = kind, caption = Cut(Str(a, "caption"), 200), at = DateTime.UtcNow.ToString("o") });
                            else { g.art = "box"; g.customArt = true; g.artV++; g.artFrom = "*yours"; }
                        if (what == "museum" && Str(a, "back") == "True") lock (Gate) g.backdrop = "pic:" + pic;
                        Save();
                        return State();
                    }
                case "savelook":
                    {
                        string theme = Str(a, "theme"), accent = Str(a, "accent"), color = Str(a, "bgColor");
                        if (!Themes.Contains(theme) || !Color(accent) || !Color(color)) throw new UserError("Those colors couldn't be read.");
                        lock (Gate)
                        {
                            if (Data.people.Count > 1) NewName(Str(a, "name"), Data.me); // before anything is changed
                            foreach (var what in new[] { "bg", "me" })
                            {
                                string choice = Str(a, what), file = LookPath(what), draft = LookPath(what + "-draft");
                                if (choice == "draft" && File.Exists(draft))
                                {
                                    File.Copy(draft, file, true);
                                    if (what == "me") Data.meV = Stamp(); else Data.bgV = Stamp();
                                }
                                if (choice == "none")
                                {
                                    File.Delete(file);
                                    if (what == "me") Data.meV = 0; else Data.bgV = 0;
                                }
                                File.Delete(draft);
                            }
                            Data.theme = theme; Data.accent = accent; Data.bgColor = color;
                            Data.name = Data.people.Count > 1 ? NewName(Str(a, "name"), Data.me) : Cut(Str(a, "name"), 24);
                            Data.bgBright = Num(a, "bgBright", 10, 100); Data.bgBlur = Num(a, "bgBlur", 0, 40); Data.bgOpacity = Num(a, "bgOpacity", 10, 100);
                            Data.bgOn = Str(a, "bgOn") == "True" && Data.bgV > 0;
                            SaveShows(a);
                        }
                        Save();
                        return State();
                    }
                case "droplook":
                    File.Delete(LookPath("bg-draft"));
                    File.Delete(LookPath("me-draft"));
                    return Ok;
                case "settings":
                    lock (Gate)
                    {
                        if (a.ContainsKey("fullscreen")) Data.fullscreen = (bool)a["fullscreen"];
                        if (a.ContainsKey("autoArt")) Data.autoArt = (bool)a["autoArt"];
                        if (a.ContainsKey("upAuto")) Data.upAuto = (bool)a["upAuto"];
                        if (a.ContainsKey("storeKnown")) Data.storeKnown = (bool)a["storeKnown"];
                        if (a.ContainsKey("castArt")) Data.castArt = (bool)a["castArt"];
                        if (a.ContainsKey("autoInfo")) Data.autoInfo = (bool)a["autoInfo"];
                    }
                    Save();
                    if (a.ContainsKey("autoArt") && Data.autoArt) Background("Finding pictures", () => Scanner.FetchArt(false));
                    if (a.ContainsKey("autoInfo") && Data.autoInfo) Background("Looking up game details", () => Info.Fetch(null));
                    return State();

                // ----- one game -----
                case "game":
                    EditGame(Find(Str(a, "id")), a);
                    Save();
                    return State();
                case "resetinfo":
                    {
                        var g = Find(Str(a, "id"));
                        lock (Gate) { g.edited.Clear(); g.customTitle = false; g.dev = g.pub = g.genre = g.date = g.desc = g.wiki = g.official = g.infoAt = ""; g.mtime = 0; }
                        Save();
                        Background("Looking up game details", () => { Scanner.Scan(); if (g.from != "") Shop.Fill(g); else Info.Fetch(new[] { g.id }); });
                        return State();
                    }
                case "covers": // what can be chosen instead
                    {
                        bool wish = Str(a, "what") == "wish";
                        Game g; Wish w = null;
                        if (wish) { w = FindWish(Str(a, "id")); g = new Game { id = w.id, title = w.title, path = Scanner.Flat(w.title), region = "", sys = w.sys, artFrom = w.artFrom }; } else g = Find(Str(a, "id"));
                        var sys = Systems.Get(g.sys);
                        if (sys == null) return new { sys = "", now = "", list = new object[0] };
                        try { return new { sys = sys.Id, now = g.artFrom, list = Covers.Choices(g, sys, Cut(Str(a, "q"), 80)).Select(n => new { id = Covers.Id(n), name = n }).ToArray() }; }
                        catch (WebException) { throw new UserError("Couldn't reach the collection of covers. Check that you're online and try again."); }
                    }
                case "setcover":
                    {
                        bool wish = Str(a, "what") == "wish", none = Str(a, "how") == "plain";
                        Wish w = wish ? FindWish(Str(a, "id")) : null;
                        Game g = wish ? null : Find(Str(a, "id"));
                        string id = wish ? w.id : g.id, from = "*none";
                        if (!none)
                        {
                            var sys = Systems.Get(wish ? w.sys : g.sys);
                            string pick = Str(a, "pick") ?? "";
                            if (sys == null || !Regex.IsMatch(pick, @"^[0-9a-f]{16}\z") || Covers.Picture(sys, pick) == null) throw new UserError("That cover couldn't be fetched. Try another one.");
                            from = Covers.Boxes(sys).all.FirstOrDefault(n => Covers.Id(n) == pick) ?? "*yours";
                            File.Copy(Covers.FileOf(pick), CoverPath(id), true);
                        }
                        else File.Delete(CoverPath(id));
                        lock (Gate)
                            if (wish) { w.art = none ? "" : "box"; w.artV++; w.customArt = true; w.artFrom = from; }
                            else { g.art = none ? "" : "box"; g.artV++; g.customArt = true; g.artFrom = from; }
                        Save();
                        return State();
                    }
                case "clearcover":
                    {
                        var g = Find(Str(a, "id"));
                        lock (Gate) { g.art = ""; g.customArt = false; g.artV++; g.mtime = 0; g.artAt = g.artFrom = ""; }
                        File.Delete(CoverPath(g.id));
                        Background("Restoring the cover", () => { if (g.from != "") Shop.Fill(g); Scanner.Refresh(); });
                        return State();
                    }
                case "reveal":
                    {
                        string f = Game.Disk(Find(Str(a, "id")).path);
                        if (!File.Exists(f)) throw new UserError("The file has been moved or deleted.");
                        if (!quiet) Os.Show(f);
                        return Ok;
                    }
                case "addlink":
                    {
                        var g = Find(Str(a, "id"));
                        string url = WebAddress(Str(a, "url")), kind = Str(a, "kind") ?? "other", title = Cut(Str(a, "title"), 80);
                        if (url == "") throw new UserError("Paste a web address first.");
                        if (!new[] { "walkthrough", "guide", "manual", "wiki", "other" }.Contains(kind)) kind = "other";
                        lock (Gate)
                        {
                            if (g.links.Any(l => l.url == url)) throw new UserError("That link is already saved.");
                            if (g.links.Count >= 30) throw new UserError("That's 30 links already. Remove one first.");
                            g.links.Add(new Link { kind = kind, title = title == "" ? new Uri(url).Host.Replace("www.", "") : title, url = url });
                        }
                        Save();
                        return State();
                    }
                case "droplink":
                    {
                        var g = Find(Str(a, "id"));
                        lock (Gate) g.links.RemoveAll(l => l.url == Str(a, "url"));
                        Save();
                        return State();
                    }
                case "pickmanual":
                    {
                        var g = Find(Str(a, "id"));
                        string f = Str(a, "path") ?? PickFile("Choose the manual", "PDF manuals|*.pdf");
                        if (f == null) return State();
                        if (!IsPdf(f)) throw new UserError("That isn't a PDF.");
                        lock (Gate) g.manual = f;
                        Save();
                        return State();
                    }
                case "dropmanual":
                    lock (Gate) Find(Str(a, "id")).manual = "";
                    Save();
                    return State();
                case "openmanual":
                    {
                        string f = Find(Str(a, "id")).manual;
                        if (f == "" || !File.Exists(f)) throw new UserError("The manual has been moved or deleted.");
                        if (!IsPdf(f)) throw new UserError("That isn't a PDF.");
                        if (!quiet) Os.Open(f);
                        return Ok;
                    }
                case "help":
                    {
                        string site = Str(a, "site"), url;
                        if (site == "guide") url = Find(Str(a, "id")).guide;
                        else if (site == "wikipedia") url = Find(Str(a, "id")).wiki;
                        else if (site == "source") url = Str(a, "url") ?? ""; // a citation on a museum page
                        else if (site == "link") url = Find(Str(a, "id")).links.Where(l => l.url == Str(a, "url")).Select(l => l.url).FirstOrDefault() ?? "";
                        else url = HelpAddress(site, Str(a, "title"), Str(a, "system"), Str(a, "part"));
                        if (url == "") throw new UserError("There is no link saved for that.");
                        url = WebAddress(url);
                        if (!quiet) Os.Open(url); // opens in the person's usual browser
                        return new { url };
                    }
                case "launch":
                    Launch(Find(Str(a, "id")));
                    return State();

                // ----- collections -----
                case "newcollection":
                    {
                        string n = Cut(Str(a, "name"), 40);
                        lock (Gate)
                        {
                            Unused(n, null);
                            var c = new Coll { id = Guid.NewGuid().ToString("N").Substring(0, 12), name = n, made = DateTime.UtcNow.ToString("o") };
                            c.games = Strings(a, "games").Where(i => Data.games.Any(g => g.id == i)).Distinct().ToList();
                            Data.collections.Add(c);
                            FeedGames("collect", Data.games.Where(g => c.games.Contains(g.id)).ToList(), c.name, c.id);
                        }
                        Save();
                        return State();
                    }
                case "renamecollection":
                    lock (Gate) { var c = FindColl(Str(a, "id")); string n = Cut(Str(a, "name"), 40); Unused(n, c); c.name = n; }
                    Save();
                    return State();
                case "dropcollection":
                    lock (Gate) Data.collections.Remove(FindColl(Str(a, "id")));
                    Save();
                    return State();
                case "collect":
                    lock (Gate)
                    {
                        var c = FindColl(Str(a, "id"));
                        bool on = Str(a, "on") == "True";
                        var put = new List<Game>();
                        foreach (var i in Strings(a, "games"))
                        {
                            var g = Data.games.FirstOrDefault(x => x.id == i);
                            if (!on) c.games.Remove(i); else if (!c.games.Contains(i) && g != null) { c.games.Add(i); put.Add(g); }
                        }
                        FeedGames("collect", put, c.name, c.id);
                    }
                    Save();
                    return State();

                // ----- new versions of the library -----
                case "upstate": return Updates.State(true);
                case "upcheck": Updates.Check(); return Updates.State(true);
                case "upnow": Updates.Start(); return Updates.State(true);
                case "upcancel": Updates.Cancel(); return Updates.State(true);
                case "uplater": Updates.Later(); return Updates.State(true);
                case "upseen": Updates.Seen(); return Updates.State(true);
                case "uppage": { string url = Updates.Page; if (!quiet) Os.Open(url); return new { url }; }

                case "shortcut":
                    MakeShortcut();
                    return State();
            }
            object more = MuseumApi(name, a) ?? RouletteApi(name, a) ?? WishApi(name, a) ?? PeopleApi(name, a) ?? PersonalApi(name, a) ?? CastApi(name, a) ?? MediaApi(name, a) ?? HealthApi(name, a) ?? MusicApi(name, a) ?? CenterApi(name, a) ?? ShopApi(name, a) ?? (name == "news" ? News.Read(Str(a, "again") == "True") : null);
            if (more != null) return more;
            throw new UserError("Unknown request.");
        }

        static void Unused(string name, Coll self)
        {
            if (name == "") throw new UserError("Give the collection a name.");
            if (Data.collections.Any(c => c != self && c.name.Equals(name, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("You already have a collection called " + name + ".");
        }

        static string Program(string exe)
        {
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe) || !Os.IsProgram(exe)) throw new UserError("That isn't a program file.");
            Os.Ready(exe);
            return Path.GetFullPath(exe);
        }

        static bool IsPdf(string f)
        {
            if (!f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || !File.Exists(f)) return false;
            using (var s = File.OpenRead(f)) { var b = new byte[1024]; int n = s.Read(b, 0, b.Length); return System.Text.Encoding.ASCII.GetString(b, 0, n).Contains("%PDF-"); }
        }

        static void EditGame(Game g, Dictionary<string, object> a)
        {
            string date = Cut(Str(a, "date"), 10);
            CheckDate(date);
            string status = Str(a, "status");
            if (status != null && !Statuses.Contains(status)) throw new UserError("Unknown status.");
            string guide = a.ContainsKey("guide") ? WebAddress(Str(a, "guide")) : null;
            lock (Gate)
            {
                if (a.ContainsKey("fav")) g.fav = (bool)a["fav"];
                if (a.ContainsKey("hidden")) g.hidden = (bool)a["hidden"];
                if (a.ContainsKey("emu")) g.emu = Str(a, "emu") ?? "";
                if (a.ContainsKey("note")) g.note = Cut(Str(a, "note"), 5000);
                if (guide != null) g.guide = guide;
                if (a.ContainsKey("rating")) { int before = g.rating; g.rating = Num(a, "rating", 0, 10); if (g.rating != before) FeedRating(g, before); }
                if (a.ContainsKey("review"))
                {
                    string text = Cut(Str(a, "review"), 10000), head = Cut(Str(a, "reviewTitle"), 120);
                    bool had = g.review != "" || g.reviewTitle != "";
                    if (text != g.review || head != g.reviewTitle)
                    {
                        g.review = text; g.reviewTitle = head;
                        g.reviewAt = text == "" && head == "" ? "" : DateTime.UtcNow.ToString("o");
                        FeedReview(g, had);
                    }
                }
                string title = Cut(Str(a, "title"), 200);
                if (title != "" && title != g.title)
                {
                    g.title = title; g.customTitle = true;
                    if (g.art != "box" && !g.customArt) g.artAt = g.artFrom = ""; // the new title may find what the old one didn't
                }
                Action<string, string, int, Action<string>> own = (k, was, max, set) =>
                {
                    if (!a.ContainsKey(k)) return;
                    string now = Cut(Str(a, k), max);
                    if (now == was) return;
                    set(now);
                    if (!g.edited.Contains(k)) g.edited.Add(k); // from now on lookups leave this one alone
                };
                own("dev", g.dev, 120, v => g.dev = v);
                own("pub", g.pub, 120, v => g.pub = v);
                own("genre", g.genre, 60, v => g.genre = v);
                own("date", g.date, 10, v => g.date = v);
                own("desc", g.desc, 4000, v => g.desc = v);
                if (status != null && status != g.status)
                {
                    bool was = g.status == "done" || g.status == "full", now = status == "done" || status == "full";
                    string today = DateTime.UtcNow.AddDays(-1).ToString("o");
                    // Changing your mind within a day corrects the timeline; later on, the old completion stays in it.
                    if (was) { Data.events.RemoveAll(e => e.game == g.id && string.CompareOrdinal(e.at, today) > 0); Data.feed.RemoveAll(e => (e.kind == "done" || e.kind == "full") && e.game == g.id && string.CompareOrdinal(e.at, today) > 0); Data.feedV++; }
                    if (now) Feed(status, g);
                    if (now) Data.events.Add(new Event { at = DateTime.UtcNow.ToString("o"), kind = status, game = g.id, title = g.title, sys = g.sys, sysName = g.sysName });
                    g.status = status; g.statusSet = true;
                    Data.histV++;
                }
            }
        }

        static void Launch(Game g)
        {
            string file = Game.Disk(g.path);
            if (!File.Exists(file)) throw new UserError("The game file has been moved or deleted. Rescan the library if you moved it.");
            if (g.path.Contains("\"")) throw new UserError("This file name can't be opened safely.");
            var s = Emulators.Setup(Emulators.Pick(g));
            if (s == null)
            {
                var need = Emulators.Need(g, new string[0], Emulators.Setups());
                throw new UserError(need == null ? "Connect an emulator that plays " + g.sysName + " first." : need[1]);
            }
            if (!File.Exists(s.path)) throw new UserError(s.name + " has moved or been removed. In the Emulator Center you can show me where it is, or install it again.");
            bool full;
            lock (Gate) full = Data.fullscreen;
            string args = Emulators.Arguments(s, g, full);
            Play.Begin(g, s.name, s.id, () => Os.Launch(s.path, args));
            SpinPlayed(g.id);
        }
    }

    /// Finds games that are on the shelf more than once. It only reports: files are never touched.
    public static class Duplicates
    {
        public static object Find() { List<string[]> same, alike; Pairs(out same, out alike); return new { same, alike }; }

        public static void Pairs(out List<string[]> same, out List<string[]> alike)
        {
            List<Game> all;
            lock (App.Gate) all = App.Data.games.Where(g => !g.hidden).ToList();
            same = new List<string[]>();
            var taken = new HashSet<string>();
            foreach (var size in all.Where(g => g.size > 0 && !Game.Packed(g.path) && !g.path.EndsWith(".m3u", StringComparison.OrdinalIgnoreCase) && !g.path.EndsWith(".cue", StringComparison.OrdinalIgnoreCase)).GroupBy(g => g.size).Where(x => x.Count() > 1))
                foreach (var twin in size.GroupBy(g => Print(g.path)).Where(x => x.Key != "" && x.Count() > 1))
                {
                    same.Add(twin.Select(g => g.id).ToArray());
                    foreach (var g in twin.Skip(1)) taken.Add(g.id);
                }
            // Discs of one game are parts, not copies.
            Func<Game, bool> disc = g => Regex.IsMatch(Path.GetFileName(g.path), @"\((Disc|Disk|CD|Side) ?\w+", RegexOptions.IgnoreCase);
            alike = all.Where(g => !taken.Contains(g.id) && !disc(g)).GroupBy(g => g.sys + "|" + Scanner.Words(g.title)).Where(x => x.Count() > 1 && !x.Key.EndsWith("|"))
                .Select(x => x.Select(g => g.id).ToArray()).ToList();
        }

        /// A fingerprint of the file: all of a small one, or the start, middle and end of a large one.
        static string Print(string path)
        {
            try
            {
                using (var s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sha = SHA1.Create())
                {
                    if (s.Length <= 8 << 20) return BitConverter.ToString(sha.ComputeHash(s));
                    const int part = 1 << 20;
                    var b = new byte[part * 3];
                    for (int i = 0; i < 3; i++)
                    {
                        s.Position = i * ((s.Length - part) / 2);
                        int n = 0, r;
                        while (n < part && (r = s.Read(b, i * part + n, part - n)) > 0) n += r;
                    }
                    return BitConverter.ToString(sha.ComputeHash(b));
                }
            }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }
    }
}

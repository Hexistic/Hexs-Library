// Where the Game Store gets its games. Each source has a reader of its own, a list kept on this PC and a state,
// so one that is down or switched off never holds up the others.
// To add a source: write a reader that returns Items, and add a line to Sources.All.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Xml;

namespace HexsLibrary
{
    using Dict = Dictionary<string, object>;

    public class Source
    {
        public string Id, Name, Site, About, Rule;   // Rule: how it is decided which of its games may be downloaded
        public string[] Systems;
        public int Days = 7;                         // how old its list may get before it is read again
        public Func<List<Item>> Read;
    }

    /// What is known about a source from the last time it was read.
    public class SourceState { public string at = "", tried = "", error = ""; public int count, got, form; }

    public static class Sources
    {
        /// In order of trust: when two sources have the same game, the earlier one's download is offered.
        public static readonly Source[] All =
        {
            new Source { Id = "github", Name = "GitHub releases", Site = "https://github.com", Systems = W("md nes snes sms n64 gb gba nds 3ds gc wii wiiu ps1 ps2 psp saturn dc a26 ws"), Read = () => { Downloads.Read("https://api.github.com/rate_limit"); return Picked(); }, Days = 1,
                About = "Games fetched straight from their makers' own release pages. The list was put together by hand; the files are always the makers' newest.", Rule = "Each project's own licence was read before it was added." },
            new Source { Id = "hub", Name = "Homebrew Hub", Site = "https://hh.gbdev.io", Systems = W("gb gbc gba nes"), Read = Hub,
                About = "The gbdev community's archive of homebrew for the Game Boy family and the NES.", Rule = "A game can be downloaded when its entry, or its makers' own project page, names a licence that allows sharing." },
            new Source { Id = "udb", Name = "Universal-DB", Site = "https://db.universal-team.net", Systems = W("3ds nds"), Read = UniversalDb,
                About = "Universal-Team's database of homebrew for the Nintendo 3DS and DS. The files come from the makers' own GitHub pages.", Rule = "A game can be downloaded when its project has a licence that allows sharing, and it isn't built on somebody else's game." },
            new Source { Id = "osc", Name = "Open Shop Channel", Site = "https://oscwii.org", Systems = W("wii"), Read = OpenShop,
                About = "The community's library of homebrew for the Wii.", Rule = "The channel states no licences, so a game can be downloaded only when its makers' own project page does." },
            new Source { Id = "hbas", Name = "Homebrew App Store", Site = "https://hb-app.store/wiiu", Systems = W("wiiu"), Read = AppStore,
                About = "ForTheUsers' library of homebrew for the Wii U.", Rule = "A game can be downloaded when its entry names a licence that allows sharing." },
            new Source { Id = "psp", Name = "PSP Homebrew Database", Site = "https://pspdev.github.io/homebrew/", Systems = W("psp"), Read = PspDb,
                About = "The PSPDEV community's catalogue of PSP homebrew, most of it kept at the Internet Archive.", Rule = "A game can be downloaded when its entry names a licence that allows sharing. Most entries don't name one." },
            new Source { Id = "mojon", Name = "Spanish Homebrew Archive", Site = "https://archive.org/details/spahomebrew", Systems = W("zx cpc nes msx c64 sg1000 sms md"), Read = Mojon,
                About = "Games by The Mojon Twins, RetroWorks, 4MHz and others for home computers and consoles, kept at the Internet Archive.", Rule = "A game can be downloaded when its own entry there names a Creative Commons licence. New versions of other companies' games are left out." },
            new Source { Id = "scumm", Name = "ScummVM", Site = "https://www.scummvm.org/games/", Systems = W("scummvm"), Read = Adventures,
                About = "Classic adventure games that their owners made free, offered by the ScummVM project on its own download page.", Rule = "Only games the project itself offers as freeware, each one tried here in ScummVM. Add-ons for games you have to buy are left out." },
            new Source { Id = "wasm4", Name = "WASM-4", Site = "https://wasm4.org/play", Systems = W("wasm4"), Read = Carts,
                About = "Small games for a make-believe console, sent in by their makers to the WASM-4 project.", Rule = "The project has every game there under CC BY-NC-SA 4.0. Tools, tests and remakes of other people's games are left out." },
            new Source { Id = "ardu", Name = "Arduboy Collection", Site = "https://github.com/eried/ArduboyCollection", Systems = W("arduboy"), Read = Arduboy,
                About = "Games for the Arduboy, a game system the size of a credit card, from the community's collection.", Rule = "A game is only listed when its own entry names a licence that allows sharing. Remakes of other people's games are left out." },
            new Source { Id = "mame", Name = "MAMEdev", Site = "https://www.mamedev.org/roms/", Systems = W("arcade"), Read = Mamedev,
                About = "Arcade games whose owners gave the MAME project permission to offer them for free.", Rule = "Each game's owner allowed free use that isn't commercial. You are asked to agree to that first, as MAMEdev does." },
            new Source { Id = "brews", Name = "RetroBrews", Site = "https://github.com/retrobrews", Systems = W("nes snes gba gbc md sms a26"), Read = Brews,
                About = "A collection of homebrew whose makers approved its being shared there.", Rule = "RetroBrews had its games approved for its own project, so they are fetched only from there. Conversions of other people's games are left out." },
            new Source { Id = "itch", Name = "itch.io", Site = "https://itch.io", Systems = W("gb gba nes snes md sms gg nds n64 dc saturn psp pce vb a78 ws"), Read = Itch,
                About = "Free games on their makers' own pages. itch.io doesn't let other programs download, so these open in your browser.", Rule = "Nothing is downloaded here. Games that look built on somebody else's are left out." },
        };
        static string[] W(string s) { return s.Split(' '); }
        public static Source Get(string id) { return All.FirstOrDefault(s => s.Id == id); }

        static readonly object gate = new object();
        static readonly Dictionary<string, List<Item>> lists = new Dictionary<string, List<Item>>();
        static Dictionary<string, SourceState> states;
        static readonly HashSet<string> busy = new HashSet<string>();
        static int v = 1;
        const int Form = 3; // raised when lists are read in a new way, so the ones from before are read again
        public static int V { get { lock (gate) return v; } }

        static string Folder { get { return Path.Combine(App.DataDir, "store"); } }
        static string ListFile(string id) { return Path.Combine(Folder, "list-" + id + ".json"); }
        static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 60 }; }
        static string S(Dict d, string k) { return Center.S(d, k).Trim(); }

        // ---------- keeping the lists ----------

        /// Every list as it was last read. Nothing here waits for the internet.
        public static Dictionary<string, List<Item>> Lists()
        {
            lock (gate)
            {
                if (states == null)
                {
                    try { states = Json().Deserialize<Dictionary<string, SourceState>>(File.ReadAllText(Path.Combine(Folder, "sources.json"), Encoding.UTF8)); } catch (Exception) { }
                    states = states ?? new Dictionary<string, SourceState>();
                    foreach (var s in All)
                    {
                        if (!states.ContainsKey(s.Id) || states[s.Id] == null) states[s.Id] = new SourceState();
                        if (s.Id == "github") { lists[s.Id] = Picked(); continue; }
                        if (!File.Exists(ListFile(s.Id))) { states[s.Id].at = ""; continue; }
                        try { lists[s.Id] = Json().Deserialize<List<Item>>(File.ReadAllText(ListFile(s.Id), Encoding.UTF8)); }
                        catch (Exception) { states[s.Id].at = ""; } // unreadable: fetched again
                    }
                }
                return new Dictionary<string, List<Item>>(lists);
            }
        }

        public static bool On(string id) { lock (App.Gate) return !App.Data.storeOff.Contains(id); }
        public static string[] Busy() { lock (gate) return busy.ToArray(); }

        static bool Since(string at, double hours) { DateTime t; return DateTime.TryParse(at, null, System.Globalization.DateTimeStyles.RoundtripKind, out t) && (DateTime.UtcNow - t.ToUniversalTime()).TotalHours < hours && t.ToUniversalTime() < DateTime.UtcNow.AddMinutes(5); }

        /// Reads again whichever lists are old, each on its own, in the background. A source that failed gets some rest first.
        public static void Freshen(string only)
        {
            Lists();
            foreach (var s in All)
            {
                if (only != null ? s.Id != only : !On(s.Id)) continue;
                lock (gate)
                {
                    var st = states[s.Id];
                    if (busy.Contains(s.Id)) continue;
                    if (only == null ? Since(st.at, s.Days * 24) && st.form >= Form || Since(st.tried, 1) : Since(st.tried, 1 / 60.0)) continue;
                    busy.Add(s.Id); st.tried = DateTime.UtcNow.ToString("o"); v++;
                }
                var src = s;
                new Thread(() => Update(src)) { IsBackground = true }.Start();
            }
        }

        /// Whether the source a game came from has been read properly, so that a game missing from its list really isn't there.
        public static bool Told(string game)
        {
            string id = game.Split('-')[0]; if (id == "gh") id = "github";
            Lists();
            lock (gate) { SourceState st; return states.TryGetValue(id, out st) && lists.ContainsKey(id) && (id == "github" || st.at != "" && st.error == ""); }
        }

        static void Update(Source s)
        {
            string trouble = ""; List<Item> now = null;
            try
            {
                now = s.Read();
                if (now.Count == 0) throw new UserError("Its list came back empty.");
                List<Item> was; lock (gate) lists.TryGetValue(s.Id, out was);
                var before = was == null ? null : was.GroupBy(i => i.id).ToDictionary(g => g.Key, g => g.First().added);
                now = now.GroupBy(i => i.id).Select(g => g.First()).ToList();
                bool joined; lock (gate) joined = was == null && states.Values.Any(x => x.at != "" && !Since(x.at, 24)); // a source that came to a store already in use
                foreach (var i in now)
                {
                    i.src = s.Id; if (i.source == "") i.source = s.Name;
                    string a;
                    if (i.added == "" && before != null) i.added = before.TryGetValue(i.id, out a) ? a : DateTime.UtcNow.ToString("yyyy-MM-dd"); // new since last time
                    else if (i.added == "" && joined) i.added = DateTime.UtcNow.ToString("yyyy-MM-dd");
                }
                // A list that suddenly loses most of its games is a fault at the source, not news.
                if (was != null && now.Count < was.Count / 3) throw new UserError("Its list came back incomplete, so the earlier one is kept.");
                if (s.Id != "github") Write(ListFile(s.Id), Json().Serialize(now));
            }
            catch (WebException e) { now = null; trouble = e.Response == null ? "Couldn't reach it. Check that you're online." : Center.Paused(e) ? "It has had enough questions from this connection for now." : "It isn't answering properly right now."; }
            catch (UserError e) { now = null; trouble = e.Message; }
            catch (Exception e) { now = null; trouble = "Its list couldn't be read."; App.Log(e); }
            lock (gate)
            {
                var st = states[s.Id];
                st.error = trouble;
                if (now != null) { lists[s.Id] = now; st.at = DateTime.UtcNow.ToString("o"); st.form = Form; }
                busy.Remove(s.Id); v++;
                try { Write(Path.Combine(Folder, "sources.json"), Json().Serialize(states)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        static void Write(string file, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file + ".tmp", text, Encoding.UTF8);
            if (File.Exists(file)) File.Replace(file + ".tmp", file, null); else File.Move(file + ".tmp", file);
        }

        /// The page where sources are switched on and off.
        public static object Show()
        {
            var l = Lists();
            lock (gate) return new { v, list = All.Select(s => { var st = states[s.Id]; List<Item> i; l.TryGetValue(s.Id, out i); return new { id = s.Id, name = s.Name, site = s.Site, about = s.About, rule = s.Rule, systems = s.Systems, on = On(s.Id), busy = busy.Contains(s.Id), st.at, st.tried, st.error, count = i == null ? 0 : i.Count, get = i == null ? 0 : i.Count(x => Shop.Gettable(Shop.Settled(x))), page = i == null ? 0 : i.Count(x => Shop.Settled(x).kind == "page") }; }).ToArray() };
        }

        public static void Set(string id, bool on)
        {
            if (Get(id) == null) throw new UserError("There is no such source.");
            lock (App.Gate) { App.Data.storeOff.Remove(id); if (!on) App.Data.storeOff.Add(id); }
            App.Save();
            lock (gate) v++;
            if (on) Freshen(null);
        }

        // ---------- what the readers share ----------

        static object Ask(string url, int most = 8 << 20) { return Json().DeserializeObject(Encoding.UTF8.GetString(Downloads.Read(url, most))); }
        static IEnumerable<Dict> Rows(object o) { return (o as IEnumerable ?? new object[0]).OfType<Dict>(); }
        static object Key(Dict d, string k) { object x = null; if (d != null) d.TryGetValue(k, out x); return x; }
        static List<string> Words(Dict d, string k)
        {
            object x = Key(d, k);
            if (x == null) return new List<string>();
            var s = x as string;
            return s != null ? new List<string> { s } : x is IEnumerable ? ((IEnumerable)x).OfType<string>().ToList() : new List<string>();
        }
        static string Web(string s) { Uri u; return Uri.TryCreate((s ?? "").Trim(), UriKind.Absolute, out u) && (u.Scheme == "https" || u.Scheme == "http") ? u.AbsoluteUri : ""; }
        static string Path_(string s) { return string.Join("/", s.Split('/').Select(Uri.EscapeDataString)); }
        static bool Drawable(string u) { return u != "" && Regex.IsMatch(u.Split('?')[0], @"\.(png|jpe?g|gif|bmp)$", RegexOptions.IgnoreCase); }
        static string Slug(string s) { return Regex.Replace(s.ToLowerInvariant(), @"[^a-z0-9_.\-]+", "-").Trim('-', '.'); }
        static string Short(string s) { s = Regex.Replace(WebUtility.HtmlDecode(Bare((s ?? "").Replace("\\n", "\n").Replace("\r", ""))), @"\n{3,}", "\n\n").Trim(); return s.Length > 4000 ? s.Substring(0, 3997) + "..." : s; }
        static string One(string s) { return Regex.Replace(WebUtility.HtmlDecode(s ?? ""), @"\s+", " ").Trim(); }

        static readonly string[][] Genres = { new[] { "Role-playing", "rpg", "role playing", "role-playing", "role playing game", "roguelike" }, new[] { "Platform", "platform", "platformer", "metroidvania" }, new[] { "Puzzle", "puzzle", "puzzle game" }, new[] { "Shooter", "shooter", "shoot 'em up", "shmup", "shoot-em-up" }, new[] { "Racing", "racing" }, new[] { "Strategy", "strategy", "turn-based strategy" }, new[] { "Simulation", "simulation" }, new[] { "Sports", "sports" }, new[] { "Rhythm", "rhythm" }, new[] { "Card game", "card game", "cards", "card" }, new[] { "Visual novel", "visual novel", "interactive fiction" }, new[] { "Adventure", "adventure" }, new[] { "Arcade", "arcade" }, new[] { "Action", "action" } };
        static string Genre(IEnumerable<string> tags) { var l = tags.Select(t => t.ToLowerInvariant().Trim()).ToList(); var g = Genres.FirstOrDefault(x => x.Skip(1).Any(l.Contains)); return g == null ? "" : g[0]; }

        static readonly Regex Adult = new Regex(@"\b(nsfw|hentai|erotic|lewd|porn\w*|sexual|strip poker|nude|18\+)(?!\w)|adults? only", RegexOptions.IgnoreCase);

        // Names that belong to somebody else. A game built on one of these isn't its makers' alone to give away, whatever licence its code has.
        static readonly Regex Theirs = new Regex(@"pok. ?(da ?)?mon|mario\b|mayro|luigi|\bzelda|tri-?force|sonic\b|metroid|am2r|kirby|donkey ?kong|\bdk(64| ?jr)?\b|dkjunior|banjo|conker|yoshi|star ?fox|f-zero|splatoon|ikachan|animal crossing|duck ?hunt|smash bros|\bhalo\b|minecraft|minicraft ?plus|terraria|\bdoom\b|doomed|quake\b|duke nukem|half-?life|counter-?strike|geometry dash|undertale|deltarune|fnaf|five nights|simpsons|star (wars|trek)|mega ?man|rockman|castlevania|\bcontra\b|gradius|final f(antasy|ight)|chocobo|street fighter|mortal kombat|tekken|naruto|dragon ?ball|digimon|yu-?gi|crash (bandicoot|team)|\bctr\b|ctgp|spyro|tomb raider|lara croft|openlara|touhou|\bth0\d|among ?us|roblox|fortnite|pac-?man|space invaders|tetris|t[eé]twiis|frogger|lemmings|puzzle bobble|bust.a.move|barbie|disney|mickey|spongebob|shrek|harry potter|breaking bad|wordle|better call saul|balatro|spelunky|slender\b|backrooms|doki ?doki|ddlc|just monika|\boot\b|papa's|icy tower|lego\b|angry birds|plants vs|cuphead|hollow knight|stardew|cookie ?clicker|binding of isaac|shovel knight|mega drive mini|need for speed|resident evil|silent hill|persona \d|kingdom hearts|metal (slug|gear)|double dragon|golden axe|streets of rage|shinobi|bomber ?man|r-type|outrun|out run|virtua (fighter|racing)|darkstalkers|king of fighters|samurai sh|puyo|parodius|trogdor|space cadet|runescape|prince of persia|sdlpop|rick dangerous|another world|flashback|grand theft|\bgta\b|carmageddon|worms\b|bubble bobble|rainbow islands|arkanoid|galaga|dig ?dug|asteroids|centipede|missile command|q\*?bert|gorf|\btron\b|ghosts? ?'?n|batman|spider-?man|superman|x-men|transformers|ninja turtles|\btmnt\b|garfield|asterix|tintin|smurf|squid game|my little pony|brony|derpy|gunpey|kung-?fu master|yie ar|wolf(enstein|4sdl)|commander keen|omnispeak|raptor|postal\b|cave story|celeste|nyan|flappy ?paratroopa|super haxagon|hexagon\b.*cavanagh|virtual bmo|bloxorz|evoland|froggy ?kong|initial ?d|hotline miami|vvvv|syobon|parappa|fallout|skyrim|elder scrolls|dark souls|amogus|\bsans\b|judgement silversword|mr\.? ?boom", RegexOptions.IgnoreCase);
        // Programs that only start with files from a game you own.
        static readonly Regex Hungry = new Regex(@"\b(requires?|needs?|must (have|own|provide)|bring) (the |a |your |an? )?(own |original |legal(ly)? |retail )[\w' ]{0,40}(data|files?|copy|game|assets|rom)|openbor|megazeux|easyrpg|classicube|xash|edukee?|sources? port|level pack only", RegexOptions.IgnoreCase);

        // Looked at by hand: the licence covers the code, but the game rests on somebody else's, or it isn't a game.
        static readonly Regex Held = new Regex(@"^(nazi zombies: portable|tilefinch|crosscraft.*|dizzy|opensupaplex|hydra castle labyrinth|colditz escape|openttd.*|super photo studio|super-?haxagon|thextech|prboom\+?|tssm.*|ioquake.*|(yet another )?flappy-? ?bird|hrt3ds|block blast.*|3ds1010|yahtzee.*|orchestrina|nintencat.*|nic cage.*)$", RegexOptions.IgnoreCase);
        public static bool HeldBack(Item i) { return i.src != "github" && i.src != "hub" && Held.IsMatch(i.title); }

        // itch.io has unofficial versions of other companies' games and recordings of television shows among its free games. They aren't linked to.
        static readonly Regex Copied = new Regex(@"\bvideos?\b|\banime\b|\bseason \d|\bs\d/\d|episodes?\b|trivia|quiz\b.*(sega|wrestl)|demade|demakes?\b|\bports?\b|fan[- ]?(game|made)|unofficial|bootleg|based on the (game|movie|film|show|series|arcade|original|popular|classic)|original (arcade|game by|developers?)|arcade (game|version|classic|original|port)|remix\b.*(dx|snes)|improved|swapped|all rights (belong|go)|do(es)? ?n.t own|owned by (nintendo|sega|konami|capcom|namco)", RegexOptions.IgnoreCase);
        static readonly Regex CopiedTitle = new Regex(@"elden ring|lee carvallo|hatsune|miku\b|grimace|frasier|kenny vs|uma ?musume|gonna give you up|paper education|horizon zero|adastra|smash land|felix the cat|last of us|\bsuika|google dino|t-rex game|impossible game|saint seiya|\bakira\b|jurassic|ace attorney|phoenix wright|rec room|bop ?it|pikmin|jet ?pa[ck] dx|ninja garden|blupi|indivisible|slasher|goosebumps|sprunki|stunt car|blasnesmous|pizza tower|night funkin|clarence thomas|o\.?j\.? kart|metrohalo|river raid|\bfista\b|maxwell the cat|counterfeit|3dsen|dvd (logo|screen)|nick (trivia|toon)|hearthstone|chiikawa|alien vs|predator|ren & stimpy|peggle|reimu|gensokyo|pok[^a-z]|furr.mon|cyberpunk|rick (and|astley)|mouthwashing|\bpiu|heroes 2|kunio|xevious|thunder force|\bww[ef]\b|\bpang\b|wonder boy|\bcabal\b|monkey island|express raider|windjammers|fatal fury|hang-on|parasol stars|sandstorm|xain|elvira|alien syndrome|thundercats|\btokio\b|repulse|altered beast|ghostbusters|time pilot|bosconian|paddy|my hero|chip .n.? dale|flashgal|off road|dungeons (&|and) dragons|mystara|stooges|bomb ?jack|shoot out|moktar|titus|n.? roll racing|soleil|crusader of centy|aleste|dangerous dave|fami dave|space trader|\bdune\b|regulus|neverhood|bobby carrot|yamato|after the war|prehistorik|vigilante|gravity defied|papirium|master system brawl|baldi|club penguin|helluva|speaki|wario|hello neighbou?r|jovani|matthias|marble madness|kuriboh|nutty ?professor|turok|sega youtube|baku baku|truxton|dragon crystal|alex kidd|goomba|\btails\b|navy seals|shygoy|tecmo|maria renard|1944|shenmue|fruit ninja|^descent|fire and ice|buckshot|joy of creation|shotgun king|madoka|pepsi ?man|golfing over|getting around it|beatblock|theft auto|virtualcraft|harry dwarf|happy rotter|e-rect|earthworm|foster|persona|rayman|games collector|ds projects|bsod|ennuigi|anomalisa|super space acer|dispatch gba|free heroes|warcraft|diablo", RegexOptions.IgnoreCase);

        // Consoles as people name them in titles.
        static readonly string[][] Named = { new[] { "gba", @"\bgba\b|game ?boy advanced?\b|\badvance\b" }, new[] { "gbc", @"\bgbc\b|game ?boy colou?r" }, new[] { "gb", @"\bgb\b|game ?boy(?! (advance|colou?r))" }, new[] { "snes", @"\bsnes\b|super nintendo" }, new[] { "nes", @"\bnes\b|famicom" }, new[] { "md", @"mega ?drive|genesis|\bsmd\b" }, new[] { "sms", @"master system|\bsms\b" }, new[] { "gg", @"game ?gear" }, new[] { "nds", @"\bnds\b|\bds\b" }, new[] { "dc", @"dreamcast|\bdc\b" }, new[] { "psp", @"\bpsp\b" }, new[] { "n64", @"\bn64\b" }, new[] { "saturn", "saturn" }, new[] { "pce", @"\bpce\b|pc[- ]engine|turbo ?grafx" }, new[] { "a78", "7800" }, new[] { "vb", "virtual ?boy" }, new[] { "ws", "wonderswan" }, new[] { "", @"\b(amiga|zx spectrum|msx|c64|atari st|switch|android)\b" } };
        /// Which console a feed's game is for: its title knows better than its tags. Null when the title names others only.
        static string Meant(string tag, string title, string text)
        {
            var on = Named.Where(n => Regex.IsMatch(title, n[1], RegexOptions.IgnoreCase)).Select(n => n[0]).ToList();
            if (tag == "gb")
            {
                if (on.Count > 0) return on.Contains("gb") ? "gb" : on.Contains("gbc") ? "gbc" : on.Contains("gba") ? "gba" : null;
                bool adv = Regex.IsMatch(text, @"\bgba\b|game ?boy advance", RegexOptions.IgnoreCase), col = Regex.IsMatch(text, @"\bgbc\b|game ?boy colou?r", RegexOptions.IgnoreCase), old = Regex.IsMatch(text, @"\bgb\b|game ?boy(?! (advance|colou?r))|gb studio", RegexOptions.IgnoreCase);
                return adv && !col && !old ? "gba" : col ? "gbc" : "gb";
            }
            return on.Count == 0 || on.Contains(tag) ? tag : null;
        }

        /// Descriptions arrive as web pages, or with marks for headings and links. Only the words are kept.
        static string Bare(string s)
        {
            s = Regex.Replace(s ?? "", @"<br\s*/?>|<hr\s*/?>|</p>|</li>", "\n", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<[a-z/!][^>]*>", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"!\[[^\]]*\]\([^)]*\)", "");
            s = Regex.Replace(s, @"\[\s*\]\([^)]*\)", "");
            s = Regex.Replace(s, @"\[([^\]\[]+)\]\([^)]*\)", "$1");
            s = Regex.Replace(s, @"^[ \t]{0,3}#{1,6}[ \t]*|^[ \t]*>[ \t]?|^[ \t]*(-{3,}|={3,}|\*{3,})[ \t]*$|^[ \t]*```.*$", "", RegexOptions.Multiline);
            s = Regex.Replace(s, @"\*\*([^*\n]+)\*\*|__([^_\n]+)__|(?<!\w)[*_]([^*_\n]+)[*_](?!\w)|`([^`\n]+)`", m => m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value + m.Groups[4].Value);
            return Regex.Replace(s, @"^[ \t]*Origen:.*$|^[ \t]+$", "", RegexOptions.Multiline);
        }

        public static bool Borrowed(string title) { return Theirs.IsMatch(title); }

        /// Decides what may happen with a game from its licence, unless its name or description says it isn't simply its makers' to share.
        static void Judge(Item i, string license, string none)
        {
            i.license = Nice(license);
            i.kind = Shop.Kind(i.license);
            if (Borrowed(i.title)) { i.kind = "info"; i.why = "It is built on someone else's game or characters, so its makers may not be the only ones with a say."; }
            else if (Hungry.IsMatch(i.title + "\n" + i.desc)) { i.kind = "info"; i.why = "It only works with files from another game, which you would have to own."; }
            else if (i.license == "") i.why = none;
            else if (i.kind == "info") i.why = "The licence it names doesn't clearly allow handing it out.";
            else if (Regex.IsMatch(i.desc, @"\b(fan[- ]?(game|made)|decompil\w+|recompil\w+)\b", RegexOptions.IgnoreCase)) { i.kind = "info"; i.why = "It is a fan game or a rebuilt commercial game, so its makers may not be the only ones with a say."; }
            else if (i.url == "") { i.kind = "info"; i.why = "There is no file for this console to download."; }
        }

        /// The usual way of writing a licence's name.
        static string Nice(string l)
        {
            l = (l ?? "").Trim();
            if (Regex.IsMatch(l, "^(other|none|unknown|noassertion|all rights reserved|n/a|-)$", RegexOptions.IgnoreCase)) return "";
            l = Regex.Replace(l, @"^(A|L)?GPL ?v?(\d)(\.\d)?(?=$|\+|-)", m => m.Groups[1].Value.ToUpperInvariant() + "GPL-" + m.Groups[2].Value + (m.Groups[3].Success ? m.Groups[3].Value : ".0"), RegexOptions.IgnoreCase);
            if (Regex.IsMatch(l, @"^(mit|isc|0bsd|wtfpl|(a|l)?gpl-|mpl-|cc-|cc0)", RegexOptions.IgnoreCase)) return Regex.Replace(l.ToUpperInvariant(), "-(ONLY|OR-LATER)$", m => m.Value.ToLowerInvariant());
            foreach (var n in new[] { "Unlicense", "Zlib" }) if (l.Equals(n, StringComparison.OrdinalIgnoreCase)) return n;
            return Regex.Replace(Regex.Replace(l, "^apache-", "Apache-", RegexOptions.IgnoreCase), @"^bsd-(\d)-clause$", "BSD-$1-Clause", RegexOptions.IgnoreCase);
        }

        /// Homebrew sites write dates in many ways. Only what is certain is kept.
        static string Date(string s)
        {
            var m = Regex.Match(s, @"^((?:19|20)\d\d)(?:[-/](\d{1,2})(?:[-/](\d{1,2}))?)?(?!\d)");
            if (m.Success)
            {
                int mo, d; int.TryParse(m.Groups[2].Value, out mo); int.TryParse(m.Groups[3].Value, out d);
                return m.Groups[1].Value + (mo < 1 || mo > 12 ? "" : "-" + mo.ToString("00") + (d < 1 || d > DateTime.DaysInMonth(int.Parse(m.Groups[1].Value), mo) ? "" : "-" + d.ToString("00")));
            }
            long t;
            if (Regex.IsMatch(s, @"^\d{9,10}$") && long.TryParse(s, out t)) return new DateTime(1970, 1, 1).AddSeconds(t).ToString("yyyy-MM-dd");
            m = Regex.Match(s, @"(?<!\d)((?:19|20)\d\d)(?!\d)");
            return m.Success ? m.Groups[1].Value : "";
        }

        public static IEnumerable<string[]> Table(string name)
        {
            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name), Encoding.UTF8))
                for (string line; (line = r.ReadLine()) != null;)
                    if (line != "" && !line.StartsWith("#")) yield return line.Split('\t');
        }

        /// Licences found by hand on the makers' own project pages, for games whose entry doesn't name one: id, then licence and project.
        public static readonly Dictionary<string, string[]> Permits = Table("permits.tsv").ToDictionary(c => c[0], c => new[] { c[1], c[2] });

        // ---------- the readers ----------

        /// Hand-picked games on GitHub, each checked: the licence, and a release by its own makers.
        public static List<Item> Picked()
        {
            var l = new List<Item>();
            foreach (var c in Table("store.tsv"))
            {
                if (c.Length < 11) continue;
                string raw = "https://raw.githubusercontent.com/" + c[7] + "/HEAD/";
                var i = new Item { id = c[0], src = "github", title = c[1], sys = c[2], dev = c[3], genre = c[4], date = c[5], license = c[6], kind = Shop.Kind(c[6]), repo = c[7], asset = c[8], page = "https://github.com/" + c[7], code = "https://github.com/" + c[7], source = "GitHub", pics = c[9].Split('|').Where(p => p != "").Select(p => p.StartsWith("https://") ? p : raw + p).ToList(), desc = c[10], good = c.Length > 11 ? c[11] : "", bad = c.Length > 12 ? c[12] : "", needs = c.Length > 13 ? c[13] : "" };
                if (i.asset == "") { i.kind = "page"; i.page += "/releases"; }
                l.Add(i);
            }
            return l;
        }

        static List<Item> Hub()
        {
            var l = new List<Item>();
            for (int page = 1, pages = 1; page <= pages && page <= 40; page++)
            {
                if (page > 1) Thread.Sleep(150);
                var d = Ask("https://hh3.gbdev.io/api/search?typetag=game&results=100&page=" + page) as Dict;
                object o = Key(d, "entries");
                if (o == null) throw new UserError("Its list couldn't be read. Try again later.");
                int n; if (int.TryParse(S(d, "page_total"), out n)) pages = n;
                foreach (var e in Rows(o)) { var i = HubGame(e); if (i != null) l.Add(i); }
            }
            return l;
        }

        static Item HubGame(Dict e)
        {
            string slug = S(e, "slug"), basis = S(e, "basepath"), title = One(S(e, "title"));
            var tags = Words(e, "tags").Select(t => t.ToLowerInvariant()).ToList();
            if (!Regex.IsMatch(slug, @"^[\w\-.]+$") || slug.Contains("..") || !Regex.IsMatch(basis, @"^database-\w+$") || title == "" || tags.Any(t => t == "nsfw" || t == "adult" || t == "18+")) return null;
            string at = "https://hh3.gbdev.io/static/" + basis + "/entries/" + slug + "/";
            var i = new Item { id = "hub-" + slug, title = title, page = "https://hh.gbdev.io/game/" + slug, desc = Short(S(e, "description")), date = Date(S(e, "date")), added = S(e, "firstadded_date") };

            object o = Key(e, "developer");
            var people = o is string ? new List<string> { (string)o } : new List<string>();
            var makers = o as Dict;
            foreach (var p in makers != null ? new object[] { makers } : o is string || o == null ? new object[0] : ((IEnumerable)o).Cast<object>())
            {
                var q = p as Dict;
                string name = q == null ? p as string : S(q, "name");
                if (string.IsNullOrEmpty(name)) continue;
                if (q != null && S(q, "role").ToLowerInvariant().Contains("publisher")) i.pub = name; else people.Add(name);
            }
            i.dev = string.Join(", ", people.Distinct().Take(4));

            var files = Rows(Key(e, "files")).Where(f => S(f, "playable") == "True" && S(f, "filename") != "").ToList();
            var file = files.FirstOrDefault(f => S(f, "default") == "True") ?? files.FirstOrDefault();
            string fname = file == null ? "" : S(file, "filename"), ext = fname == "" ? "" : fname.Substring(fname.LastIndexOf('.') + 1).ToLowerInvariant();
            string on = S(e, "platform").ToLowerInvariant();
            i.sys = new[] { "gb", "gbc", "gba", "nes" }.Contains(on) ? on : ext == "cgb" ? "gbc" : new[] { "gb", "gbc", "gba", "nes" }.Contains(ext) ? ext : basis == "database-gba" ? "gba" : basis == "database-nes" ? "nes" : "gb";
            i.genre = Genre(tags);
            i.demo = tags.Contains("demo") || Regex.IsMatch(title, @"\bdemo\b", RegexOptions.IgnoreCase);
            i.version = file == null ? "" : S(file, "version");

            i.site = Words(e, "website").Concat(Words(e, "gameWebsite")).Select(Web).FirstOrDefault(s => s != "") ?? "";
            i.code = Words(e, "repository").Select(Web).FirstOrDefault(s => s != "") ?? "";
            i.pics = Words(e, "screenshots").Where(p => Drawable(p) && !p.Contains("..")).Take(6).Select(p => at + Path_(p)).ToList();

            i.license = S(e, "gameLicense"); if (i.license == "") i.license = S(e, "license");
            string art = S(e, "assetLicense"); if (art == "") art = S(e, "assetsLicense");
            i.kind = Shop.Kind(i.license);
            if (i.kind != "info" && art != "") { if (Shop.Kind(art) == "info") i.kind = "info"; i.license += ", pictures and sound " + art; }
            if (i.license == "") i.why = "Its makers haven't said which licence it is under, so I can't be sure it may be handed out.";
            else if (i.kind == "info") i.why = "The licence it names doesn't clearly allow handing it out.";
            if (tags.Contains("fangame") || Regex.IsMatch(i.desc, @"\bfan[- ]?(game|made)\b", RegexOptions.IgnoreCase)) { i.kind = "info"; i.why = "It is a fan game built on someone else's characters, so its makers may not be the only ones with a say."; i.shut = true; }
            else if (fname == "" || fname.Contains("..") || !new[] { "gb", "gbc", "cgb", "gba", "nes" }.Contains(ext)) { i.kind = "info"; i.why = "There is no game file to download."; i.shut = true; }
            else { i.url = at + Path_(fname); i.file = fname.Substring(fname.LastIndexOf('/') + 1); }
            return i;
        }

        static List<Item> UniversalDb()
        {
            var l = new List<Item>();
            foreach (var g in Rows(Ask("https://db.universal-team.net/data/full.json", 24 << 20)))
            {
                string title = One(S(g, "title")), slug = Slug(S(g, "slug"));
                if (title == "" || slug == "" || !Words(g, "categories").Contains("game") || Adult.IsMatch(title + " " + S(g, "description"))) continue;
                var files = Key(g, "downloads") as Dict ?? new Dict();
                foreach (var on in Words(g, "systems"))
                {
                    string sys = on == "3DS" ? "3ds" : on == "DS" ? "nds" : ""; if (sys == "") continue;
                    var names = files.Keys.Where(k => !Regex.IsMatch(k, @"\.cia|cia\.|\bcia\b|vita|switch|psp|linux|windows|\bpc\b|gamecube|wii|android|funkey|assets|manual|no-sound|data", RegexOptions.IgnoreCase)).ToList();
                    string name = names.FirstOrDefault(k => k.EndsWith(sys == "nds" ? ".nds" : ".3dsx", StringComparison.OrdinalIgnoreCase)) ?? names.Where(k => Regex.IsMatch(k, @"\.(zip|7z)$", RegexOptions.IgnoreCase) && (sys == "nds" ? !Regex.IsMatch(k, "3ds", RegexOptions.IgnoreCase) : !Regex.IsMatch(k, @"\bnds\b", RegexOptions.IgnoreCase))).OrderByDescending(k => Regex.IsMatch(k, "3dsx", RegexOptions.IgnoreCase)).FirstOrDefault();
                    var file = name == null ? null : files[name] as Dict;
                    var i = new Item
                    {
                        id = "udb-" + slug + (sys == "nds" ? "-ds" : ""), title = title, sys = sys, dev = One(S(g, "author")), version = Regex.Replace(S(g, "version"), @"^v(?=\d)", ""),
                        desc = Short(S(g, "long_description") != "" ? S(g, "long_description") : S(g, "description")), date = Date(S(g, "updated")),
                        page = Words(g, "urls").Select(Web).FirstOrDefault(u => u != "") ?? "https://db.universal-team.net/" + (sys == "nds" ? "ds" : "3ds") + "/" + slug, code = Web(S(g, "source")), site = Web(S(g, "website")),
                        pics = Rows(Key(g, "screenshots")).Select(p => Web(S(p, "url"))).Concat(new[] { Web(S(g, "image")) }).Where(Drawable).Distinct().Take(6).ToList()
                    };
                    if (file != null && Downloads.May(S(file, "url"))) { i.url = S(file, "url"); i.file = name; long.TryParse(S(file, "size"), out i.size); }
                    Judge(i, S(g, "license"), "Its makers haven't said which licence it is under, so I can't be sure it may be handed out.");
                    l.Add(i);
                }
            }
            return l;
        }

        static List<Item> OpenShop()
        {
            var l = new List<Item>();
            foreach (var g in Rows(Ask("https://hbb1.oscwii.org/api/v4/contents")))
            {
                string slug = S(g, "slug"), title = One(S(g, "name")), cat = S(g, "category");
                if (cat != "games" && cat != "demos" || !Regex.IsMatch(slug, @"^[\w\-.]+$") || title == "") continue;
                var assets = Key(g, "assets") as Dict; var bin = Key(assets, "binary") as Dict; var icon = Key(assets, "icon") as Dict; var about = Key(g, "description") as Dict;
                var i = new Item
                {
                    id = "osc-" + slug, title = title, sys = "wii", dev = One(string.Join(", ", new[] { S(g, "author") }.Concat(Words(g, "authors")).Where(a => a != "").Distinct().Take(4))), desc = Short(S(about, "long") != "" ? S(about, "long") : S(about, "short")),
                    date = Date(S(g, "release_date")), version = S(g, "version"), page = "https://oscwii.org/library/app/" + slug, demo = cat == "demos", bad = slug == "SnakeWii" ? "dolphin" : "", pics = new[] { Web(S(icon, "url")) }.Where(Drawable).ToList()
                };
                if (S(g, "package_type") == "dol" && Downloads.May(S(bin, "url"))) { i.url = S(bin, "url"); i.file = slug + ".dol"; long.TryParse(S(bin, "size"), out i.size); if (S(bin, "hash").Length == 32) i.hash = "md5:" + S(bin, "hash"); }
                // A single program starts by itself in an emulator. One with folders of its own looks for them on the console's SD card.
                if (Words(g, "subdirectories").Count > 1) i.needs = "It reads files from the Wii's SD card, so it has to be set up by hand in Dolphin or on a Wii.";
                long.TryParse(S(g, "downloads"), out i.pop);
                Judge(i, "", "The Open Shop Channel doesn't say which licence it is under, so I can't be sure it may be handed out.");
                l.Add(i);
            }
            return l;
        }

        static List<Item> AppStore()
        {
            var l = new List<Item>();
            foreach (var g in Rows(Key(Ask("https://wiiu.cdn.fortheusers.org/repo.json") as Dict, "packages")))
            {
                string name = S(g, "name"), title = One(S(g, "title"));
                if (S(g, "category") != "game" || !Regex.IsMatch(name, @"^[\w\-.]+$") || title == "") continue;
                var i = new Item { id = "hbas-" + name, title = title, sys = "wiiu", dev = One(S(g, "author")), version = S(g, "version"), desc = Short(S(g, "details") != "" ? S(g, "details") : S(g, "description")), page = "https://hb-app.store/wiiu/" + name, code = Web(S(g, "url")), pics = new List<string> { "https://wiiu.cdn.fortheusers.org/packages/" + name + "/screen.png" }, url = "https://wiiu.cdn.fortheusers.org/zips/" + name + ".zip", file = name + ".zip" };
                if (Regex.IsMatch(S(g, "md5"), "^[0-9a-fA-F]{32}$")) i.hash = "md5:" + S(g, "md5");
                long.TryParse(S(g, "app_dls"), out i.pop);
                var d = Regex.Match(S(g, "updated"), @"^(\d\d)/(\d\d)/(\d{4})$"); if (d.Success) i.date = Date(d.Groups[3].Value + "-" + d.Groups[2].Value + "-" + d.Groups[1].Value);
                Judge(i, S(g, "license"), "Its makers haven't said which licence it is under, so I can't be sure it may be handed out.");
                l.Add(i);
            }
            return l;
        }

        static List<Item> PspDb()
        {
            var l = new List<Item>();
            foreach (var g in Rows(Key(Ask("https://pspdev.github.io/homebrew/catalog.json", 24 << 20) as Dict, "apps")))
            {
                string id = S(g, "id"), title = One(S(g, "name")), desc = Short(S(g, "description") != "" ? S(g, "description") : S(g, "summary"));
                if (S(g, "category") != "game" || id == "" || title == "" || Adult.IsMatch(title + " " + desc)) continue;
                var media = Key(g, "media") as Dict;
                var rel = Rows(Key(g, "releases")).ToList();
                var r = rel.OrderByDescending(x => S(x, "published_at"), StringComparer.Ordinal).FirstOrDefault();
                var i = new Item { id = "psp-" + Slug(id), title = title, sys = "psp", dev = One(S(g, "author")), desc = desc, genre = Genre(Words(g, "tags").Concat(Regex.Matches(S(g, "summary"), @"[\w\-']+( game)?").Cast<Match>().Select(m => m.Value))), demo = Regex.IsMatch(title, @"\bdemo\b", RegexOptions.IgnoreCase), site = Web(S(g, "website")), code = Web(S(g, "source")),
                    page = "https://pspdev.github.io/homebrew/#" + Uri.EscapeDataString(id) };
                string icon = S(media, "icon");
                i.pics = Words(media, "screenshots").Select(Web).Concat(new[] { icon == "" ? "" : icon.StartsWith("https://") ? icon : "https://pspdev.github.io/homebrew/" + icon }).Where(Drawable).Take(5).ToList();
                if (r != null)
                {
                    i.date = Date(rel.Select(x => S(x, "published_at")).Where(x => x != "").OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault() ?? "");
                    i.version = Regex.Replace(S(r, "tag"), @"^v(?=\d)", ""); if (Regex.IsMatch(i.version, @"^\d{8}$")) i.version = "";
                    if (Downloads.May(S(r, "url"))) { i.url = S(r, "url"); i.file = Uri.UnescapeDataString(new Uri(i.url).Segments.Last()); long.TryParse(S(r, "size"), out i.size); if (S(r, "sha256").Length == 64) i.hash = "sha256:" + S(r, "sha256"); }
                }
                Judge(i, S(g, "license"), "The database doesn't say which licence it is under, so I can't be sure it may be handed out.");
                if (i.kind != "info" && S(g, "requires_additional_files") == "True") { i.kind = "info"; i.why = "It only works with files from another game, which you would have to own."; }
                l.Add(i);
            }
            return l;
        }

        // New versions of other companies' games, collections and tools among the archive's entries.
        static readonly HashSet<string> NotOurs = new HashSet<string> { "NES-CherilWriter", "MSX-KnightLoreRemake", "ZX-KingsValley", "ZX-GokuMal", "ZX-HoraceTower", "ZX-ElHobbitVahkahsCut", "ZX-Columns", "ZX-Loathsome", "ZX-MojonTwinsCovertape", "ZX-MojonTwinsCovertape2" };
        // Tried on both models: these only start on the bigger one, which RetroArch doesn't choose by itself.
        static readonly HashSet<string> Big = new HashSet<string> { "ZX-LosAmoresDeBrunilda", "ZX-MaritriniFreelanceMonster", "ZX-Ninjajar", "ZX-PhantomasTales4", "ZX-SgtHelmetZero" };
        /// Which of an entry's files is the game: a single file first, English before Spanish, and never its code or a copy for special hardware.
        static Dict GameFile(string sys, List<Dict> files)
        {
            string ends = sys == "zx" ? "tzx|tap|z80|sna" : sys == "cpc" ? "dsk|cdt" : sys == "c64" ? "d64|tap" : sys == "sg1000" ? "sg" : sys == "msx" ? "rom" : sys == "md" ? "md|bin|gen" : sys;
            var l = files.Where(x => S(x, "source") != "derivative" && Regex.IsMatch(S(x, "name"), @"\.(" + ends + @"|zip)$", RegexOptions.IgnoreCase) && !Regex.IsMatch(S(x, "name"), @"src|source|master|fuente|manual|wav|individual|side-b|cara-b|title_scc", RegexOptions.IgnoreCase)).ToList();
            Func<Dict, bool> odd = x => Regex.IsMatch(S(x, "name"), @"turbo|loader|unswastik|mass storage|_M4|-M4|3dos|esxdos|cartucho|-trd|ulaplus|russian|french|_dsk|plus3|_NQ", RegexOptions.IgnoreCase) && !(sys == "cpc" && Regex.IsMatch(S(x, "name"), "[_-]DSK", RegexOptions.IgnoreCase) && !Regex.IsMatch(S(x, "name"), "turbo|M4|mass|unsw", RegexOptions.IgnoreCase));
            Func<Dict, int> tongue = x => Regex.IsMatch(S(x, "name"), @"(^|[-_])(eng?)([-_.]|$)|neloquqoeng", RegexOptions.IgnoreCase) ? 0 : Regex.IsMatch(S(x, "name"), @"(^|[-_])(esp?|cat2?|eus|gal|ita|rus)([-_.]|$)|neloquqoesp", RegexOptions.IgnoreCase) ? 2 : 1;
            Func<Dict, int> kind = x => { string n = S(x, "name").ToLowerInvariant(); return n.EndsWith(".zip") ? (sys == "cpc" && n.Contains("cdt") ? 8 : 7) : Array.IndexOf(ends.Split('|'), n.Substring(n.LastIndexOf('.') + 1)); };
            return l.OrderBy(odd).ThenBy(tongue).ThenBy(kind).ThenBy(x => S(x, "name"), StringComparer.Ordinal).FirstOrDefault();
        }

        /// The Spanish Homebrew Archive at the Internet Archive. Its games were the Mojon Twins' alone before 3.0, which is where the short name comes from.
        static List<Item> Mojon()
        {
            var l = new List<Item>();
            var d = Ask("https://archive.org/advancedsearch.php?q=" + Uri.EscapeDataString("collection:spahomebrew AND licenseurl:*creativecommons*") + "&fl%5B%5D=identifier&fl%5B%5D=downloads&rows=500&output=json") as Dict;
            foreach (var doc in Rows(Key(Key(d, "response") as Dict, "docs")))
            {
                string id = S(doc, "identifier"); var m = Regex.Match(id, @"^(NES|SMS|MD|ZX|CPC|C64|MSX|SG1000)-[\w\-]+$");
                if (!m.Success || NotOurs.Contains(id)) continue;
                Thread.Sleep(150);
                var one = Ask("https://archive.org/metadata/" + id) as Dict; var about = Key(one, "metadata") as Dict;
                var by = Regex.Match(S(about, "licenseurl"), @"creativecommons\.org/licenses/(by[a-z\-]*)/(\d\.\d)", RegexOptions.IgnoreCase);
                if (!by.Success) continue;
                string sys = m.Groups[1].Value.ToLowerInvariant();
                var files = Rows(Key(one, "files")).ToList();
                var f = GameFile(sys, files);
                string at = "https://archive.org/download/" + id + "/", text = Key(about, "description") is string ? S(about, "description") : string.Join("\n", Words(about, "description"));
                int en = text.IndexOf("The Story\n", StringComparison.Ordinal); if (en > 0) text = text.Substring(en);
                string maker = One(string.Join(", ", Words(about, "creator"))); if (maker == "Mojon Twins") maker = "The Mojon Twins";
                var i = new Item { id = "mojon-" + id.ToLowerInvariant(), title = One(Regex.Replace(S(about, "title"), @"\s*\[[^\]]*\]", "")), sys = sys, dev = maker, date = Date(S(about, "date")), desc = Short(text), license = "CC " + by.Groups[1].Value.ToUpperInvariant() + " " + by.Groups[2].Value, page = "https://archive.org/details/" + id, site = Web(S(about, "source")),
                    pics = files.Select(x => S(x, "name")).Where(n => Drawable(n) && !n.StartsWith("__") && !n.Contains("_thumb")).OrderBy(n => Regex.IsMatch(n, "back|inlay|manual") ? 2 : Regex.IsMatch(n, "front|cover|portada") ? 0 : 1).Take(5).Select(n => at + Path_(n)).ToList() };
                if (i.title.Length > 90 && i.title.IndexOf(" en «", StringComparison.Ordinal) > 0) i.title = i.title.Substring(0, i.title.IndexOf(" en «", StringComparison.Ordinal)); // one has a whole sentence for a title
                long.TryParse(S(doc, "downloads"), out i.pop);
                if (Big.Contains(id)) i.desc = "This game needs the Spectrum 128K. While it runs in RetroArch, open the core options, set the model to Spectrum 128K, and start the game again.\n\n" + i.desc;
                i.kind = Shop.Kind(i.license);
                if (f == null) { i.kind = "info"; i.why = "There is no single game file to download."; }
                else { i.file = S(f, "name").Split('/').Last(); i.url = at + Path_(S(f, "name")); long.TryParse(S(f, "size"), out i.size); if (S(f, "sha1").Length == 40) i.hash = "sha1:" + S(f, "sha1"); }
                if (id == "CPC-SwordOfIanna" || id == "ZX-RetroWorksMini") i.needs = "It comes as a cartridge for the Dandanator, an add-on for the real computer, which emulators don't have.";
                if (sys == "msx" && f != null) i.needs = "MSX games need the system files of a real MSX, which RetroArch doesn't come with. If you have them, get the game from its page.";
                if (i.title != "") l.Add(i);
            }
            return l;
        }

        /// Adventure games offered by the ScummVM project. Its page is asked whether each is still there.
        static List<Item> Adventures()
        {
            string page = Uri.UnescapeDataString(WebUtility.HtmlDecode(Encoding.UTF8.GetString(Downloads.Read("https://www.scummvm.org/games/", 6 << 20))));
            var l = new List<Item>();
            foreach (var c in Table("adventures.tsv"))
            {
                if (c.Length < 11 || !page.Contains("frs/extras/" + c[2])) continue;
                var i = new Item { id = "scumm-" + c[0], title = c[1], sys = "scummvm", dev = c[5], pub = c[6], date = c[7], genre = c[8], kind = "permit", license = "Freeware, offered by the ScummVM project", url = "https://downloads.scummvm.org/frs/extras/" + Path_(c[2]), file = c[2].Split('/').Last(), hash = "sha256:" + c[3], page = "https://www.scummvm.org/games/", good = "scummvm", desc = c[10],
                    pics = c[9].Split('|').Where(p => p != "").Select(p => "https://www.scummvm.org" + p).ToList() };
                long.TryParse(c[4], out i.size);
                l.Add(i);
            }
            return l;
        }

        /// WASM-4's games, looked through by hand and pinned to the moment that was done. The project is asked whether its licence for them still stands.
        static List<Item> Carts()
        {
            const string at = "https://raw.githubusercontent.com/aduros/wasm4/", when = "912008e790966f6302c95e352f465b602c5c6fd5";
            string say = Encoding.UTF8.GetString(Downloads.Read(at + "HEAD/site/static/carts/README.md"));
            if (!Regex.IsMatch(say, @"by-nc-sa/4\.0|BY-NC-SA 4\.0|Attribution-NonCommercial-ShareAlike 4\.0", RegexOptions.IgnoreCase)) throw new UserError("The project no longer says which licence its games are under, so its earlier list is kept.");
            var l = new List<Item>();
            foreach (var c in Table("carts.tsv"))
            {
                if (c.Length < 8) continue;
                string raw = at + when + "/site/static/carts/" + c[0];
                var i = new Item { id = "wasm4-" + c[0], title = c[3], sys = "wasm4", dev = c[4], date = c[5], site = c[6], desc = c[7], license = "CC BY-NC-SA 4.0", kind = "free", url = raw + ".wasm", file = c[0] + ".wasm", hash = "git:" + c[1], page = "https://wasm4.org/play/" + c[0], pics = new List<string> { raw + ".png" } };
                long.TryParse(c[2], out i.size);
                l.Add(i);
            }
            return l;
        }

        static List<Item> Arduboy()
        {
            const string at = "https://raw.githubusercontent.com/eried/ArduboyCollection/", when = "42baf168715119bb450591e0e5739665f50e8b58";
            Downloads.Read(at + "HEAD/README.md"); // says whether it can be reached
            var l = new List<Item>();
            foreach (var c in Table("arduboy.tsv"))
            {
                if (c.Length < 10) continue;
                string dir = c[0].Substring(0, c[0].LastIndexOf('/'));
                var i = new Item { id = "ardu-" + Slug(dir.Split('/')[1]), title = c[3], sys = "arduboy", dev = c[4], date = c[5], genre = Genre(new[] { c[7] }), desc = c[9], url = at + when + "/" + Path_(c[0]), file = c[0].Split('/').Last(), hash = "git:" + c[1], page = "https://github.com/eried/ArduboyCollection/tree/master/" + Path_(dir), pics = c[8] == "" ? new List<string>() : new List<string> { at + when + "/" + Path_(c[8]) } };
                long.TryParse(c[2], out i.size);
                Judge(i, c[6], "Its entry doesn't say which licence it is under.");
                l.Add(i);
            }
            return l;
        }
        /// The arcade games are looked up by hand, because each has its own story. The site is asked whether it still offers them.
        static List<Item> Mamedev()
        {
            string grid = Encoding.UTF8.GetString(Downloads.Read("https://www.mamedev.org/roms/", 4 << 20));
            var l = new List<Item>();
            foreach (var c in Table("arcade.tsv"))
            {
                if (!Regex.IsMatch(grid, "\\b" + Regex.Escape(c[0]) + "\\b")) continue;
                string at = "https://www.mamedev.org/roms/" + c[0] + "/";
                l.Add(new Item { id = "mame-" + c[0], title = c[2], sys = "arcade", dev = c[3], date = c[4], genre = "Arcade", kind = "permit", license = "Free for use that isn't commercial", url = at + c[1] + ".zip", file = c[1] + ".zip", page = at, pics = c[6].Split('|').Where(p => p != "").Select(p => at + p).ToList(),
                    desc = "The original game from the arcades. " + c[5] + " made it available for free, non-commercial use, and it is offered by MAMEdev alone.", agree = "I understand that this game is for non-commercial use only" });
            }
            return l;
        }

        static List<Item> Brews()
        {
            // Repository, commit, file, checksum, size, and why a game is left out if it is: from looking through the collection by hand.
            var known = Table("brews.tsv").GroupBy(c => c[0]).ToDictionary(g => g.Key, g => g.ToDictionary(c => c[2]));
            var l = new List<Item>();
            foreach (var on in new[] { "nes nes", "snes snes", "gba gba", "gbc gbc", "md md", "sms sms", "a26 atari2600" })
            {
                string sys = on.Split(' ')[0], repo = on.Split(' ')[1] + "-games";
                Thread.Sleep(150);
                var x = new XmlDocument { XmlResolver = null };
                using (var r = XmlReader.Create(new MemoryStream(Downloads.Read("https://raw.githubusercontent.com/retrobrews/" + repo + "/HEAD/gamelist.xml")), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) x.Load(r);
                foreach (XmlElement g in x.GetElementsByTagName("game"))
                {
                    Func<string, string> t = k => { var n = g[k]; return n == null ? "" : n.InnerText.Trim(); };
                    string file = Regex.Replace(t("path"), @"^\.?/+", ""), title = One(t("name")), pic = Regex.Replace(t("image"), @"^\.?/+", "");
                    string[] c; if (file == "" || file.Contains("/") || title == "" || !known.ContainsKey(repo) || !known[repo].TryGetValue(file, out c)) continue; // not looked at yet
                    if (c[5] != "" || Adult.IsMatch(title)) continue;
                    if (title == title.ToUpperInvariant() && title.Length > 5) title = Regex.Replace(title.ToLowerInvariant(), @"(?<![\w'])\w", m => m.Value.ToUpperInvariant());
                    string raw = "https://raw.githubusercontent.com/retrobrews/" + repo + "/" + c[1] + "/", when = Regex.Replace(t("releasedate"), @"^(\d{4})(\d\d)(\d\d).*$", m => m.Groups[2].Value + m.Groups[3].Value == "0101" ? m.Groups[1].Value : m.Groups[1].Value + "-" + m.Groups[2].Value + "-" + m.Groups[3].Value);
                    var i = new Item { id = "brews-" + on.Split(' ')[1] + "-" + Slug(Path.GetFileNameWithoutExtension(file)), title = title, sys = sys, dev = One(t("developer")), genre = Genre(new[] { t("genre") }), date = Date(when), desc = Short(t("desc")), kind = "permit", license = "Shared with its makers' approval", url = raw + Path_(file), file = file, hash = "git:" + c[3], page = "https://github.com/retrobrews/" + repo, demo = Regex.IsMatch(title + " " + file, @"\bdemo\b", RegexOptions.IgnoreCase) };
                    long.TryParse(c[4], out i.size);
                    if (Drawable(pic)) i.pics.Add(raw + Path_(pic));
                    l.Add(i);
                }
            }
            return l;
        }

        /// itch.io's own feeds, one for each tag that stands for a console. A game counts only when the tag means a real cartridge or disc, or its own words name the console.
        static readonly string[][] Tags =
        {
            new[] { "gb", "game-boy-rom", "" }, new[] { "nes", "nes-rom", "" }, new[] { "snes", "snes-rom", "" }, new[] { "gba", "gameboy-advance", @"\bgba\b|game ?boy advance" }, new[] { "md", "sega-genesis", @"mega ?drive|genesis|\bsmd\b" },
            new[] { "nds", "nintendo-ds", @"nintendo ds|\bnds\b|\bds\b" }, new[] { "dc", "dreamcast", @"dreamcast" }, new[] { "sms", "master-system", @"master system|\bsms\b" }, new[] { "gg", "game-gear", @"game ?gear" }, new[] { "pce", "pc-engine", @"pc[- ]engine|turbo ?grafx|\.pce" },
            new[] { "n64", "n64", @"nintendo 64 (rom|homebrew)|n64 (rom|homebrew|game)|\.z64" }, new[] { "saturn", "sega-saturn", @"saturn" }, new[] { "psp", "psp", @"\bpsp\b" }, new[] { "vb", "virtual-boy", @"virtual boy|\.vb\b" }, new[] { "a78", "atari-7800", @"7800" }, new[] { "ws", "wonderswan", @"wonderswan" }
        };
        static List<Item> Itch()
        {
            var l = new List<Item>(); var seen = new HashSet<string>(); int missed = 0;
            foreach (var t in Tags)
                for (int page = 1; page <= 8; page++)
                {
                    Thread.Sleep(300);
                    var x = new XmlDocument { XmlResolver = null };
                    try { using (var r = XmlReader.Create(new MemoryStream(Downloads.Read("https://itch.io/games/free/tag-" + t[1] + ".xml?page=" + page)), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) x.Load(r); }
                    catch (XmlException) { missed++; break; }
                    catch (WebException e) { if (e.Response == null || Center.Paused(e) || ++missed > 4) throw; break; }
                    var all = x.GetElementsByTagName("item").Cast<XmlElement>().ToList();
                    foreach (var g in all)
                    {
                        Func<string, string> v = k => { var n = g[k]; return n == null ? "" : n.InnerText.Trim(); };
                        string title = One(v("plainTitle")), link = Web(v("link")), text = One(Regex.Replace(v("description"), "<[^>]+>", " ")), both = title + " " + text;
                        var at = Regex.Match(link, @"^https://([\w\-]+)\.itch\.io/[\w\-]+/?$");
                        if (!at.Success || title == "" || v("price") != "$0.00" || seen.Contains(link)) continue;
                        if (t[2] != "" && !Regex.IsMatch(both, t[2], RegexOptions.IgnoreCase)) continue;
                        // Made for a computer, in the style of the console: not a game for it.
                        if (Regex.IsMatch(both, @"\b(style|inspired|aesthetic|emulator|engine|asset|assets|tileset|template|tutorial|tool|editor|soundtrack|font|patch|translation|rom ?hack|hack|remaster\w*|demake|remake|recreation|port of|ported|conversion|decomp\w*)\b", RegexOptions.IgnoreCase) || Borrowed(both) || Copied.IsMatch(both) || CopiedTitle.IsMatch(title) || Adult.IsMatch(both)) continue;
                        string sys = Meant(t[0], title, text); if (sys == null) continue;
                        seen.Add(link);
                        DateTime when; string date = DateTime.TryParse(v("pubDate"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out when) ? when.ToString("yyyy-MM-dd") : "";
                        string pic = Web(v("imageurl"));
                        l.Add(new Item { id = "itch-" + App.Hash(link), title = title, sys = sys, dev = at.Groups[1].Value, date = date, desc = Short(text), kind = "page", why = "Its maker offers it for free on this page.", page = link, demo = Regex.IsMatch(title, @"\bdemo\b", RegexOptions.IgnoreCase), pics = pic == "" ? new List<string>() : new List<string> { pic } });
                    }
                    if (all.Count < 30) break;
                }
            return l;
        }
    }
}

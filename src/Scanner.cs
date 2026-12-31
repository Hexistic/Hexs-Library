// Finds games on disk, reads their real titles and icons, and collects box art.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml;

namespace HexsLibrary
{
    public static class Scanner
    {
        static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Windows", "$Recycle.Bin", "System Volume Information", "node_modules", ".git", "WindowsApps", "WinSxS", "Recovery", "ProgramData", "Temp" };

        public static IEnumerable<string> SubFolders(string dir)
        {
            DirectoryInfo[] subs;
            try { subs = new DirectoryInfo(dir).GetDirectories(); }
            catch (Exception) { yield break; } // no permission, or it vanished
            foreach (var s in subs)
                if (!Skip.Contains(s.Name) && (s.Attributes & FileAttributes.ReparsePoint) == 0) yield return s.FullName;
        }

        static IEnumerable<FileInfo> Files(string dir, int depth)
        {
            FileInfo[] files;
            try { files = new DirectoryInfo(dir).GetFiles(); }
            catch (Exception) { yield break; }
            foreach (var f in files) yield return f;
            if (depth >= 7) yield break;
            foreach (var s in SubFolders(dir))
                foreach (var f in Files(s, depth + 1)) yield return f;
        }

        /// Finds games, then goes and gets pictures for any that lack them.
        public static void Refresh()
        {
            Scan();
            App.Save();
            Lost.Prints();
            bool music; lock (App.Gate) music = App.Data.tracks.Count > 0 || App.Data.musicFolders.Count > 0;
            if (music) { Music.Scan(); App.Save(); App.Busy = "Checking your shelves"; }
            if (App.Data.autoArt) { App.Busy = "Finding pictures"; FetchArt(false); App.Save(); }
            if (App.Data.autoInfo) { App.Busy = "Looking up game details"; Info.Fetch(null); }
            Wishes.Fill();
        }

        public static readonly object Shelving = new object(); // held while games change places; profiles don't change meanwhile
        /// moved: where games are expected now, when the person has shown the way (by the game's id).
        public static void Scan(Dictionary<string, string> moved = null) { lock (Shelving) Shelve(moved ?? new Dictionary<string, string>()); }

        /// What the library would make of a file, without adding it. Null when it isn't a game.
        public static Game Peek(string file, string root) { lock (Shelving) { marked.Clear(); return Read(new FileInfo(file), root, new Dictionary<string, Game>()); } }

        static void Shelve(Dictionary<string, string> moved)
        {
            string began = DateTime.UtcNow.ToString("o");
            Dictionary<string, Game> old;
            List<Game> shelf;
            List<string> folders, away = new List<string>();
            string ra;
            lock (App.Gate)
            {
                old = App.Data.games.Concat(App.Data.past).GroupBy(g => g.id).ToDictionary(g => g.Key, g => g.First());
                shelf = App.Data.games.ToList();
                folders = App.Data.folders.ToList();
                App.Data.emus.TryGetValue("retroarch", out ra);
            }
            var now = new Dictionary<string, Game>();
            marked.Clear();
            foreach (var root in folders)
            {
                if (Lost.Away(root, shelf))
                {
                    // An unplugged drive should not wipe its games, favourites or play time.
                    away.Add(root);
                    foreach (var g in shelf.Where(g => Under(g.path, root))) now[g.id] = g;
                    continue;
                }
                var inFolder = new List<Game>();
                foreach (var f in Files(root, 0))
                {
                    var g = Read(f, root, old);
                    if (g != null) inFolder.Add(g);
                }
                // Discs listed in a playlist file (.m3u) are one game, not several.
                var parts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var g in inFolder.Where(g => g.path.EndsWith(".m3u", StringComparison.OrdinalIgnoreCase)))
                    foreach (var line in File.ReadAllLines(g.path))
                        if (line.Trim() != "" && !line.StartsWith("#") && line.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                            parts.Add(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(g.path), line.Trim())));
                foreach (var g in inFolder.Where(g => !parts.Contains(g.path))) now[g.id] = g;
            }
            if (ra != null) Playlists(ra, old, now);
            // Games whose file is gone, although nobody took them off the shelf. Those that turn up elsewhere follow it; the others stay, marked.
            var missed = shelf.Where(g => !now.ContainsKey(g.id) && !File.Exists(Game.Disk(g.path)) && (g.lost != "" || g.fromPlaylist && ra != null || moved.ContainsKey(g.id) || folders.Any(f => Under(g.path, f)))).ToList();
            var past = KeepHistory(old, now, missed, moved);
            bool changed; Lost.Mark(now.Values, away, out changed); Lost.At = DateTime.UtcNow.ToString("o");
            LocalArt(now.Values, ra);
            lock (App.Gate)
            {
                App.Data.games = now.Values.OrderBy(g => g.title, StringComparer.CurrentCultureIgnoreCase).ToList();
                App.Data.past = past;
                App.FeedGames("add", App.Data.games.Where(g => !old.ContainsKey(g.id) && string.CompareOrdinal(g.added, began) >= 0).ToList(), "", "");
            }
        }

        /// A game that was moved keeps its play time, favourite, name, note and pictures; one that vanished is remembered in case it returns.
        static List<Game> KeepHistory(Dictionary<string, Game> old, Dictionary<string, Game> now, List<Game> missed, Dictionary<string, string> moved)
        {
            List<Game> gone; string to;
            lock (App.Gate) gone = old.Values.Where(g => !now.ContainsKey(g.id) && (missed.Contains(g) || App.Data.Worth(g))).ToList();
            var fresh = now.Values.Where(g => !old.ContainsKey(g.id)).ToList();
            foreach (var was in gone.ToList())
            {
                if (!moved.TryGetValue(was.id, out to)) continue;
                var f = fresh.FirstOrDefault(g => g.size == was.size && g.path.Equals(to, StringComparison.OrdinalIgnoreCase));
                if (f == null) continue;
                Inherit(was, f); gone.Remove(was); fresh.Remove(f);
            }
            foreach (var p in Lost.Moves(gone.Where(o => !File.Exists(Game.Disk(o.path))).ToList(), fresh)) { Inherit(p[0], p[1]); gone.Remove(p[0]); }
            foreach (var g in gone.Where(missed.Contains).ToList()) { now[g.id] = g; gone.Remove(g); }
            return gone;
        }

        /// Hands everything a person had for a game over to the file it is in now.
        public static void Inherit(Game was, Game g)
        {
                lock (App.Gate)
                {
                    g.fav = was.fav; g.hidden = was.hidden; g.note = was.note; g.guide = was.guide; g.emu = was.emu;
                    g.last = was.last; g.added = was.added; g.seconds = was.seconds; g.plays = was.plays;
                    g.status = was.status; g.statusSet = was.statusSet; g.rating = was.rating; g.edited = was.edited; g.links = was.links; g.manual = was.manual;
                    g.official = was.official; g.dev = was.dev; g.pub = was.pub; g.genre = was.genre; g.date = was.date; g.desc = was.desc; g.wiki = was.wiki; g.infoAt = was.infoAt;
                    g.memos = was.memos; g.pics = was.pics; g.wish = was.wish; g.from = was.from; g.ran = was.ran; if (g.core == "") g.core = was.core;
                    g.review = was.review; g.reviewTitle = was.reviewTitle; g.reviewAt = was.reviewAt; g.aims = was.aims; g.backdrop = was.backdrop; g.clips = was.clips; g.clipsOff = was.clipsOff;
                    App.Data.Rename(was.id, g.id);
                    if (was.customTitle) { g.title = was.title; g.customTitle = true; }
                    if (File.Exists(App.CoverPath(was.id))) { File.Copy(App.CoverPath(was.id), App.CoverPath(g.id), true); g.art = was.art; g.artV = was.artV + 1; g.customArt = was.customArt; g.artFrom = was.artFrom; }
                    else if (was.customArt && was.art == "") { g.art = ""; g.customArt = true; g.artFrom = was.artFrom; } // a plain card, chosen on purpose
                    if (File.Exists(App.CoverPath(was.id + "-shot"))) { File.Copy(App.CoverPath(was.id + "-shot"), App.CoverPath(g.id + "-shot"), true); g.shot = was.shot; }
                    if (File.Exists(App.CoverPath(was.id + "-title"))) { File.Copy(App.CoverPath(was.id + "-title"), App.CoverPath(g.id + "-title"), true); g.titleShot = was.titleShot; }
                }
        }

        static bool Under(string path, string root)
        {
            return Os.Under(path, root);
        }

        static Game Read(FileInfo f, string root, Dictionary<string, Game> old)
        {
            string ext = f.Extension.TrimStart('.').ToLowerInvariant();
            Sys sys = ext == "" ? null : Systems.All.FirstOrDefault(s => s.Ext.Contains(ext));
            if (sys == null && !Systems.Shared.Contains(ext)) return null;
            if (ext == "rpx" && !f.Directory.Name.Equals("code", StringComparison.OrdinalIgnoreCase) && !f.Directory.Name.Equals("Wii U", StringComparison.OrdinalIgnoreCase)) return null;
            if (ext == "dol" && f.Name.Equals("main.dol", StringComparison.OrdinalIgnoreCase)) return null; // part of an unpacked disc
            if (ext != "scummvm" && InScumm(f, root)) return null; // the files of an adventure game, which can end in anything
            if (InPsp(f)) return null; // what a PSP game keeps in its folder, like pictures, archives and read-me files

            string id = App.Hash(f.FullName.ToLowerInvariant());
            Game g;
            if (old.TryGetValue(id, out g) && g.size == f.Length && g.mtime == f.LastWriteTimeUtc.Ticks) return g;

            var info = new Meta();
            try { info = Meta.Read(f, ext); }
            catch (Exception) { } // a damaged or unusual file still gets listed by its name
            if (sys == null) sys = Systems.Get(info.Sys) ?? Systems.FromFolder(f.FullName, root);
            if (sys == null || info.NotAGame || !Systems.Fits(ext, sys.Id)) return null;
            if (ext == "tap" && Starts(f, "C64-TAPE")) sys = Systems.Get("c64"); // the Commodore's tapes share their ending with the Spectrum's
            if (ext == "bin" && sys.Id != "md" && sys.Id != "a26") return null; // disc tracks belong to their .cue
            if (ext == "dol" && sys.Id != "gc" && sys.Id != "wii" || ext == "elf" && sys.Id != "ps2") return null;
            if (ext == "md" && f.Length < 1 << 20 && IsText(f)) return null; // a read-me file, which shares its ending with Mega Drive games

            string stem = Path.GetFileNameWithoutExtension(f.Name);
            string title = CleanTitle(stem);
            bool vague = ext == "rpx" && f.Directory.Name.Equals("code", StringComparison.OrdinalIgnoreCase) || title.Length < 2 || Regex.IsMatch(stem, @"^(game|disc|disk|rom|image|eboot|boot)$", RegexOptions.IgnoreCase) || stem == info.Code;
            if (vague && !string.IsNullOrWhiteSpace(info.Title)) title = info.Title;
            else if (vague && (ext == "pbp" || ext == "dol")) title = CleanTitle(f.Directory.Name);

            if (g == null) g = new Game { id = id, added = DateTime.UtcNow.ToString("o") };
            lock (App.Gate)
            {
                g.path = f.FullName;
                if (!g.customTitle) { g.title = title; Info.Name(g); }
                g.region = Region(stem);
                g.sys = sys.Id; g.sysName = sys.Name;
                if (g.size != f.Length || g.mtime != 0 && g.mtime != f.LastWriteTimeUtc.Ticks) g.print = "";
                g.size = f.Length; g.mtime = f.LastWriteTimeUtc.Ticks;
                g.fromPlaylist = false;
            }
            if (g.art != "box" && !g.customArt && info.Icon != null)
                using (info.Icon)
                {
                    info.Icon.Save(App.CoverPath(id), ImageFormat.Png);
                    lock (App.Gate) { g.art = "icon"; g.artV++; }
                }
            return g;
        }

        /// Whether a file belongs to a PSP game's own folder (PSP\GAME\<game> on a memory card, or PSP\<game>), other than the game itself.
        static bool InPsp(FileInfo f)
        {
            var d = f.Directory;
            for (int up = 0; up < 6 && d != null && d.Parent != null; up++, d = d.Parent)
            {
                string over = d.Parent.Name;
                if (!over.Equals("PSP", StringComparison.OrdinalIgnoreCase) && !over.Equals("GAME", StringComparison.OrdinalIgnoreCase)) continue;
                if (File.Exists(Path.Combine(d.FullName, "EBOOT.PBP"))) return up > 0 || !f.Name.Equals("EBOOT.PBP", StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        /// Whether a file sits in the folder of a game for ScummVM, which is marked by a file ending in .scummvm.
        static readonly Dictionary<string, bool> marked = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); // only used while shelving
        static bool InScumm(FileInfo f, string root)
        {
            for (var d = f.Directory; d != null && Os.Under(Os.In(d.FullName), root); d = d.Parent)
            {
                bool yes;
                if (!marked.TryGetValue(d.FullName, out yes)) { try { yes = d.GetFiles("*.scummvm").Length > 0; } catch (IOException) { } catch (UnauthorizedAccessException) { } marked[d.FullName] = yes; }
                if (yes) return true;
            }
            return false;
        }

        static bool Starts(FileInfo f, string word)
        {
            var b = new byte[word.Length]; int n;
            try { using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) n = s.Read(b, 0, b.Length); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
            return n == b.Length && Encoding.ASCII.GetString(b) == word;
        }

        static bool IsText(FileInfo f)
        {
            var b = new byte[512]; int n;
            try { using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) n = s.Read(b, 0, b.Length); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
            for (int i = 0; i < n; i++) if (b[i] < 32 && b[i] != 9 && b[i] != 10 && b[i] != 13) return false;
            return n > 0;
        }
        static void Playlists(string ra, Dictionary<string, Game> old, Dictionary<string, Game> now)
        {
            string dir = Path.Combine(Os.RaHome(ra), "playlists");
            if (!Directory.Exists(dir)) return;
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            foreach (var file in Directory.GetFiles(dir, "*.lpl"))
            {
                Dictionary<string, object> list;
                try { list = json.Deserialize<Dictionary<string, object>>(File.ReadAllText(file, Encoding.UTF8)); }
                catch (Exception) { continue; } // the pre-2019 text format
                object items;
                if (list == null || !list.TryGetValue("items", out items) || !(items is System.Collections.ArrayList)) continue;
                foreach (var o in (System.Collections.ArrayList)items)
                {
                    var it = o as Dictionary<string, object>;
                    if (it == null) continue;
                    string path = Text(it, "path"), label = Text(it, "label"), core = Text(it, "core_path");
                    path = Os.RaPath(ra, path);
                    string disk = Game.Disk(path);
                    if (disk == "" || disk.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !File.Exists(disk)) continue;
                    string id = App.Hash(path.ToLowerInvariant());
                    Game g;
                    if (core == "DETECT") core = "";
                    core = Os.RaPath(ra, core);
                    if (now.TryGetValue(id, out g)) { lock (App.Gate) g.core = core; continue; }
                    string db = Text(it, "db_name");
                    if (db.EndsWith(".lpl", StringComparison.OrdinalIgnoreCase)) db = db.Substring(0, db.Length - 4);
                    string stem = Path.GetFileNameWithoutExtension(disk);
                    var sys = Systems.ByLibretro(db) ?? Systems.ByLibretro(Path.GetFileNameWithoutExtension(file))
                        ?? Systems.All.FirstOrDefault(s => s.Ext.Contains(Path.GetExtension(path).TrimStart('.').ToLowerInvariant()));
                    if (!old.TryGetValue(id, out g)) g = new Game { id = id, added = DateTime.UtcNow.ToString("o") };
                    lock (App.Gate)
                    {
                        g.path = path; g.core = core; g.fromPlaylist = true;
                        if (!g.customTitle) { g.title = CleanTitle(label == "" ? stem : label); Info.Name(g); }
                        g.region = Region(label == "" ? stem : label);
                        g.sys = sys == null ? "other" : sys.Id;
                        g.sysName = sys == null ? "Other" : sys.Name;
                        long now_ = new FileInfo(disk).Length;
                        if (g.size != now_) g.print = "";
                        g.size = now_;
                    }
                    now[id] = g;
                }
            }
        }

        static string Text(Dictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? v.ToString() : "";
        }

        // ---------- names ----------

        public static string CleanTitle(string s)
        {
            s = Regex.Replace(s, @"\s*[\(\[\{][^\)\]\}]*[\)\]\}]", "").Replace('_', ' ');
            if (!s.Contains(" ")) s = s.Replace('.', ' ');
            s = Regex.Replace(s, @"^(.+?), (The|A|An)\b(.*)$", "$2 $1$3");
            s = Regex.Replace(s, @"\s+-\s+", ": ");
            return Regex.Replace(s, @"\s{2,}", " ").Trim();
        }

        static string Region(string s)
        {
            var m = Regex.Match(s, @"\(([^)]*\b(USA|Europe|Japan|World|Australia|Korea|Germany|France|Spain|Italy|Brazil|China)\b[^)]*)\)");
            return m.Success ? m.Groups[1].Value : "";
        }

        /// Lower-case words without punctuation, so small spelling differences still match.
        public static string Words(string s)
        {
            s = CleanTitle(s).ToLowerInvariant().Replace("&", " and ").Replace("\u00e9", "e").Replace("'", "");
            s = Regex.Replace(s, @"[^a-z0-9]+", " ").Trim();
            return Regex.Replace(s, @"^(the|a|an) ", "");
        }

        // ---------- box art ----------

        static void LocalArt(IEnumerable<Game> games, string ra)
        {
            string dolphin;
            lock (App.Gate) App.Data.emus.TryGetValue("dolphin", out dolphin);
            var dolphinCovers = Os.DolphinCovers(dolphin);

            foreach (var g in games)
            {
                if (g.customArt || g.art == "box" && g.artFrom != "") continue;
                var tries = new List<string>();
                var sys = Systems.Get(g.sys);
                if (ra != null && sys != null)
                {
                    string stem = Path.GetFileNameWithoutExtension(Game.Disk(g.path));
                    tries.Add(Path.Combine(Os.RaHome(ra), "thumbnails", sys.Libretro, "Named_Boxarts", stem.Replace('&', '_') + ".png"));
                }
                if (dolphin != null && (g.sys == "gc" || g.sys == "wii"))
                {
                    string code = null;
                    try { var f = new FileInfo(g.path); code = Meta.Read(f, f.Extension.TrimStart('.').ToLowerInvariant()).Code; } catch (Exception) { }
                    if (code != null) tries.AddRange(dolphinCovers.Select(d => Path.Combine(d, code + ".png")));
                }
                string hit = tries.FirstOrDefault(File.Exists);
                if (hit == null) continue;
                try { Art.SaveBox(File.ReadAllBytes(hit), g.id); lock (App.Gate) { g.art = "box"; g.artV++; g.artFrom = "*local"; } }
                catch (Exception) { }
            }
        }

        public enum Step { Keep, Replace, Drop }

        /// Decides about one game's cover. Img is the new picture, if there is one; name says where the cover comes from.
        /// Covers saved before 2.3 are checked as well, because titles that only began alike used to be taken for the same game.
        public static Step Settle(Game g, Sys sys, bool mayAsk, out byte[] img, out string name)
        {
            img = null;
            bool has = g.art == "box";
            name = g.artFrom;
            if (has && g.artFrom != "") return Step.Keep;
            var names = Covers.Find(g, sys, mayAsk);
            if (has)
            {
                var boxes = Covers.Boxes(sys);
                string was = Before(g, sys).Take(10).FirstOrDefault(n => !boxes.sure || boxes.set.Contains(Covers.FileName(n)));
                if (was == null) { name = "*local"; return Step.Keep; } // it can't have come from the collection, so it was put there by an emulator
                if (names.Any(n => Covers.FileName(n).Equals(Covers.FileName(was), StringComparison.OrdinalIgnoreCase))) { name = was; return Step.Keep; }
            }
            foreach (var n in names.Take(6))
            {
                img = First(Covers.Repo(sys) + "Named_Boxarts/", new List<string> { n }, 1);
                if (img != null) { name = n; return Step.Replace; }
            }
            name = "*none";
            return has ? Step.Drop : Step.Keep;
        }

        /// Gets a cover and screenshots for each game from the public libretro collection on GitHub.
        /// The full list of covers is downloaded and matched here. Only when a title is a little different is Wikipedia asked whether it is the same game.
        public static void FetchArt(bool again)
        {
            string stale = DateTime.UtcNow.AddDays(-7).ToString("o");
            List<Game> need;
            bool ask;
            lock (App.Gate)
            {
                ask = App.Data.autoInfo;
                foreach (var g in App.Data.games.Where(g => g.art == "box" && !File.Exists(App.CoverPath(g.id)))) { g.art = g.artFrom = g.artAt = ""; g.customArt = false; g.artV++; } // the picture file is gone
                need = App.Data.games.Where(g => g.from == "" && Systems.Get(g.sys) != null && (g.art != "box" && !g.customArt || g.artFrom == "" && !g.customArt || g.shot == 0 || g.titleShot == 0)
                    && (again || g.artFrom == "" && !g.customArt || string.CompareOrdinal(g.artAt, stale) < 0)).ToList();
            }
            App.ArtNote = "";
            int done = 0, failed = 0, consoles = 0;
            foreach (var group in need.GroupBy(g => g.sys))
            {
                var sys = Systems.Get(group.Key);
                try { Covers.Boxes(sys); Catalog(sys); }
                catch (WebException e)
                {
                    App.ArtNote = (e.Response == null ? "Couldn't get online to look for pictures." : "The picture collection isn't answering right now.") + " They will be tried again next time.";
                    done += group.Count();
                    if (e.Response == null || ++consoles > 2) return;
                    continue;
                }
                Parallel.ForEach(group, new ParallelOptions { MaxDegreeOfParallelism = 4 }, g =>
                {
                    if (failed > 6) return; // offline or being limited: stop asking and try again another time
                    bool reached = true;
                    try
                    {
                        if (!g.customArt)
                        {
                            byte[] img;
                            string name;
                            bool first = g.artFrom == "";
                            var step = Settle(g, sys, ask, out img, out name);
                            if (first && (g.shot > 0 || g.titleShot > 0) && !SameTitle(g, sys, name))
                                lock (App.Gate)
                                {
                                    g.shot = g.titleShot = 0; // pictures of the other game, too
                                    File.Delete(App.CoverPath(g.id + "-shot")); File.Delete(App.CoverPath(g.id + "-title"));
                                }
                            lock (App.Gate)
                                if (!g.customArt) // nothing was chosen by hand meanwhile
                                {
                                    if (step == Step.Replace) { Art.SaveBox(img, g.id); g.art = "box"; g.artV++; }
                                    if (step == Step.Drop) { File.Delete(App.CoverPath(g.id)); g.art = ""; g.artV++; g.mtime = 0; } // reading the file again brings back its icon
                                    g.artFrom = name;
                                }
                        }
                        var names = Titles(g, sys);
                        if (g.shot == 0)
                        {
                            var img = First(Covers.Repo(sys) + "Named_Snaps/", names, 6);
                            if (img != null) { Art.SaveBox(img, g.id + "-shot"); lock (App.Gate) g.shot = 1; }
                        }
                        if (g.titleShot == 0)
                        {
                            var img = First(Covers.Repo(sys) + "Named_Titles/", names, 4);
                            if (img != null) { Art.SaveBox(img, g.id + "-title"); lock (App.Gate) g.titleShot = 1; }
                        }
                    }
                    catch (WebException) { reached = false; Interlocked.Increment(ref failed); App.ArtNote = "Some pictures couldn't be downloaded. They will be tried again next time."; }
                    catch (ArgumentException) { } // not a readable picture
                    if (reached) lock (App.Gate) g.artAt = DateTime.UtcNow.ToString("o");
                    int n = Interlocked.Increment(ref done);
                    App.Busy = "Finding pictures, " + n + " of " + need.Count;
                    if (n % 25 == 0) App.Save();
                });
            }
        }

        /// A title as if it were a file name, so the 3 in "Super Mario Bros. 3" isn't taken for a file ending.
        public static string Flat(string title) { return Regex.Replace(title, @"[^\w\s'&]+", " ").Trim(); }

        /// Names under which this game's screenshots can be found: its cover's, then the same title among all known games.
        static List<string> Titles(Game g, Sys sys)
        {
            var l = new List<string>();
            if (g.artFrom != "" && !g.artFrom.StartsWith("*")) l.Add(g.artFrom);
            l.AddRange(Matches(g, Catalog(sys)));
            return l.Distinct().ToList();
        }
        static bool SameTitle(Game g, Sys sys, string cover)
        {
            var was = Before(g, sys).FirstOrDefault();
            if (was == null) return true;
            string key = Wishes.Key(was);
            return !cover.StartsWith("*") && Wishes.Key(cover) == key || Matches(g, Catalog(sys)).Any(n => Wishes.Key(n) == key);
        }

        /// The first of these names that exists in the collection.
        public static byte[] First(string folder, List<string> names, int tries)
        {
            foreach (var n in names.Take(tries).SelectMany(n => new[] { Covers.FileName(n), n.IndexOfAny("*/:`<>?\\|\"".ToCharArray()) < 0 ? n : "" }).Where(n => n != "").Distinct()) // a few files kept their "&"
            {
                string name = n + ".png";
                for (int hop = 0; hop < 3; hop++)
                {
                    byte[] b;
                    try { b = Download(folder + Uri.EscapeDataString(name)); }
                    catch (WebException e)
                    {
                        var r = e.Response as HttpWebResponse;
                        if (r != null && r.StatusCode == HttpStatusCode.NotFound) break;
                        throw;
                    }
                    if (b.Length > 4 && b[0] == 0x89 && b[1] == 0x50) return b;
                    if (b.Length > 400) break;
                    name = Path.GetFileName(Encoding.UTF8.GetString(b).Trim()); // an alias pointing at another file
                }
            }
            return null;
        }

        static readonly Regex Number = new Regex(@"^(\d+|[ivx]+)$");

        /// Known games with this very title, the right region first.
        public static List<string> Matches(Game g, NameList known)
        {
            string stem = Path.GetFileNameWithoutExtension(Game.Disk(g.path));
            foreach (var t in new[] { stem, g.title, g.official, g.artFrom.StartsWith("*") ? "" : g.artFrom })
            {
                string key = Wishes.Key(t);
                var hit = key == "" ? new List<string>() : known.byKey[key].Distinct().OrderBy(n => n == stem ? 0 : 1).ThenBy(n => Rank(n, g.region ?? "")).ToList();
                if (hit.Count > 0) return hit;
            }
            return new List<string>();
        }

        /// What versions before 2.3 would have picked, guesses included. Only used to find out whether an old cover was one of those guesses.
        static List<string> Before(Game g, Sys sys)
        {
            var known = Known(sys);
            var exact = known.ToLookup(k => k.Key.Replace(" ", ""), k => k.Value);
            string stem = Path.GetFileNameWithoutExtension(Game.Disk(g.path));
            var hits = new List<string>();
            foreach (var want in new[] { Words(stem), Words(g.title) }.Where(w => w != "").Distinct())
            {
                hits.AddRange(exact[want.Replace(" ", "")]);
                if (hits.Count > 0) break;
            }
            if (hits.Count == 0)
            {
                // "Pokemon Emerald" should find "Pokemon - Emerald Version", but "Mega Man" must not become "Mega Man 2".
                foreach (var want in new[] { Words(stem), Words(g.title) }.Where(w => w.Length >= 6 && w.Contains(" ")).Distinct())
                {
                    var near = known.Where(k => k.Key.StartsWith(want + " ", StringComparison.Ordinal) && !Number.IsMatch(k.Key.Substring(want.Length + 1).Split(' ')[0])).ToList();
                    if (near.Count == 0)
                        near = known.Where(k => k.Key.Length >= 8 && k.Key.Contains(" ") && want.Length > k.Key.Length && want[k.Key.Length] == ' ' && want.StartsWith(k.Key, StringComparison.Ordinal) && !Number.IsMatch(want.Substring(k.Key.Length + 1).Split(' ')[0])).ToList();
                    if (near.Count == 0) continue;
                    int best = near.Min(k => Math.Abs(k.Key.Length - want.Length));
                    hits.AddRange(near.Where(k => Math.Abs(k.Key.Length - want.Length) == best).Select(k => k.Value));
                    break;
                }
            }
            return hits.Distinct().OrderBy(n => n == stem ? 0 : 1).ThenBy(n => Rank(n, g.region)).ToList();
        }

        public static int Rank(string n, string region)
        {
            int s = n.Contains("USA") ? 1 : n.Contains("World") ? 2 : n.Contains("Europe") ? 3 : 4;
            if (region != "" && n.Contains(region.Split(',')[0])) s = 0;
            if (Regex.IsMatch(n, @"\((Beta|Proto|Demo|Sample|Kiosk|Pirate|Aftermarket|Unl\)|Virtual Console|Switch Online|Collection of|[^)]*Collection\))", RegexOptions.IgnoreCase) || Regex.IsMatch(n, @"\[(?!GBC|SGB|rumble)")) s += 10;
            return s * 100 + n.Count(c => c == '(');
        }

        /// Every known game for a console: matching words, then the full name. Kept for 30 days.
        public static List<KeyValuePair<string, string>> Known(Sys sys)
        {
            Refill(sys);
            return File.ReadAllLines(Path.Combine(App.DataDir, "names", sys.Id + ".txt"), Encoding.UTF8).Select(n => new KeyValuePair<string, string>(Words(n), n)).Where(k => k.Key != "").ToList();
        }

        /// The same games as a list that can be looked up by title.
        public static NameList Catalog(Sys sys)
        {
            Refill(sys);
            return Covers.Load("known " + sys.Id, Path.Combine(App.DataDir, "names", sys.Id + ".txt"), false);
        }

        static readonly Dictionary<string, object> refills = new Dictionary<string, object>();
        static readonly Dictionary<string, DateTime> tried = new Dictionary<string, DateTime>();
        static void Refill(Sys sys) { object o; lock (refills) if (!refills.TryGetValue(sys.Id, out o)) refills[sys.Id] = o = new object(); lock (o) RefillNow(sys); }
        static void RefillNow(Sys sys)
        {
            string dir = Path.Combine(App.DataDir, "names"), file = Path.Combine(dir, sys.Id + ".txt"), prints = Path.Combine(dir, sys.Id + "-files.txt");
            Directory.CreateDirectory(dir);
            DateTime last;
            bool lately; lock (tried) lately = tried.TryGetValue(sys.Id, out last) && last > DateTime.UtcNow.AddMinutes(-10);
            if (!File.Exists(file) || !lately && (File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-30) || Prints.Use(sys) && !File.Exists(prints)))
            {
                lock (tried) tried[sys.Id] = DateTime.UtcNow;
                var names = new HashSet<string>();
                var files = new Dictionary<string, string>(); // what each known file's contents add up to
                foreach (var set in new[] { "metadat/no-intro/", "metadat/redump/", "dat/" })
                {
                    string text;
                    try { text = Encoding.UTF8.GetString(Download("https://raw.githubusercontent.com/libretro/libretro-database/master/" + set + Uri.EscapeDataString(sys.Libretro) + ".dat")); }
                    catch (WebException e)
                    {
                        var r = e.Response as HttpWebResponse;
                        if (r != null && r.StatusCode == HttpStatusCode.NotFound) continue;
                        if (File.Exists(file)) { names.Clear(); break; } // offline: the older list still works
                        throw;
                    }
                    foreach (Match m in Regex.Matches(text, "^\\s*(?:name|comment) \"([^\"\\r\\n]+)\"\\s*$", RegexOptions.Multiline)) names.Add(m.Groups[1].Value);
                    if (set.Contains("no-intro"))
                    {
                        string game = "";
                        foreach (var line in text.Split('\n'))
                        {
                            var n = Regex.Match(line, "^\\s*name \"([^\"\\r\\n]+)\"\\s*$");
                            if (n.Success) { game = n.Groups[1].Value; continue; }
                            var crc = line.Contains("rom (") ? Regex.Match(line, @"\bcrc ([0-9A-Fa-f]{8})\b") : Match.Empty;
                            if (crc.Success && game != "") files[crc.Groups[1].Value.ToUpperInvariant()] = game;
                        }
                    }
                }
                if (names.Count > 0 || !File.Exists(file)) File.WriteAllLines(file, names, Encoding.UTF8);
                if (names.Count > 0 && Prints.Use(sys)) File.WriteAllLines(prints, files.Select(k => k.Key + " " + k.Value), Encoding.UTF8);
            }
        }

        static volatile bool useMirror;

        /// Asks GitHub first and a public mirror of it (jsDelivr) when GitHub is not answering.
        public static byte[] Download(string url)
        {
            string mirror = Regex.Replace(url, "^https://raw\\.githubusercontent\\.com/([^/]+/[^/]+)/master/", "https://cdn.jsdelivr.net/gh/$1@master/");
            for (int attempt = 0; ; attempt++)
            {
                bool viaMirror = useMirror ^ (attempt % 2 == 1);
                try
                {
                    var got = Get(viaMirror ? mirror : url);
                    useMirror = viaMirror; // start with whichever one is working
                    return got;
                }
                catch (WebException e)
                {
                    var r = e.Response as HttpWebResponse;
                    if (r != null && r.StatusCode == HttpStatusCode.NotFound) throw;
                    if (attempt == 3) throw;
                    if (attempt == 1) Thread.Sleep(800);
                }
            }
        }

        public static byte[] Get(string url, string agent = "Mozilla/5.0")
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = agent; r.Timeout = 20000; r.ReadWriteTimeout = 20000;
            r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var res = r.GetResponse())
            using (var s = res.GetResponseStream())
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }
    }

    public static class Art
    {
        public static void SaveLook(byte[] data, string file)
        {
            using (var ms = new MemoryStream(data))
            using (var src = Image.FromStream(ms))
            using (var b = new Bitmap(src))
            using (var q = new EncoderParameters(1))
            {
                q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);
                b.Save(file, ImageCodecInfo.GetImageEncoders().First(e => e.MimeType == "image/jpeg"), q);
            }
        }

        /// Small pixel art stays exact as PNG; bigger pictures become JPEGs of at most 640 pixels to save space.
        public static void SaveBox(byte[] data, string id)
        {
            using (var ms = new MemoryStream(data))
            using (var src = Image.FromStream(ms))
            {
                bool pixels = Math.Max(src.Width, src.Height) <= 400;
                double k = Math.Min(1, 640.0 / Math.Max(src.Width, src.Height));
                using (var b = new Bitmap(Math.Max(1, (int)(src.Width * k)), Math.Max(1, (int)(src.Height * k))))
                {
                    using (var g = Graphics.FromImage(b))
                    {
                        if (!pixels) g.Clear(Color.White);
                        g.InterpolationMode = pixels ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(src, 0, 0, b.Width, b.Height);
                    }
                    if (pixels) { b.Save(App.CoverPath(id), ImageFormat.Png); return; }
                    using (var q = new EncoderParameters(1))
                    {
                        q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 86L);
                        b.Save(App.CoverPath(id), ImageCodecInfo.GetImageEncoders().First(e => e.MimeType == "image/jpeg"), q);
                    }
                }
            }
        }
    }

    /// What a game file says about itself.
    public class Meta
    {
        public string Title, Code, Sys;
        public bool NotAGame;
        public Bitmap Icon;

        public static Meta Read(FileInfo f, string ext)
        {
            var m = new Meta();
            if (ext == "rpx") { m.WiiU(f.Directory.Parent); return m; }
            using (var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (ext == "nds" || ext == "dsi" || ext == "srl") m.Ds(s);
                else if (ext == "3ds" || ext == "cci") m.ThreeDs(s, U32(At(s, 0x120, 4), 0) * 0x200L);
                else if (ext == "cxi") m.ThreeDs(s, 0);
                else if (ext == "iso" || ext == "gcm") { m.Disc(At(s, 0, 0x60)); if (m.Sys == null && ext == "iso") m.PspDisc(s); }
                else if (ext == "rvz" || ext == "wia") m.Disc(At(s, 0x58, 0x60));
                else if (ext == "wbfs") m.Disc(At(s, 0x200, 0x60));
                else if (ext == "ciso") m.Disc(At(s, 0x8000, 0x60));
                else if (ext == "cue") m.Cue(f);
                else if (ext == "pbp") m.Pbp(s);
            }
            return m;
        }

        static byte[] At(Stream s, long pos, int len)
        {
            var b = new byte[len];
            if (pos < 0 || pos + len > s.Length) return b;
            s.Position = pos;
            int n = 0, r;
            while (n < len && (r = s.Read(b, n, len - n)) > 0) n += r;
            return b;
        }
        static uint U32(byte[] b, int i) { return BitConverter.ToUInt32(b, i); }

        void Disc(byte[] h)
        {
            if (h[0x1C] == 0xC2 && h[0x1D] == 0x33 && h[0x1E] == 0x9F && h[0x1F] == 0x3D) Sys = "gc";
            else if (h[0x18] == 0x5D && h[0x19] == 0x1C && h[0x1A] == 0x9E && h[0x1B] == 0xA3) Sys = "wii";
            else return;
            Code = Encoding.ASCII.GetString(h, 0, 6);
            Title = Encoding.GetEncoding(1252).GetString(h, 0x20, 0x40).Split('\0')[0].Trim();
        }

        void PspDisc(Stream s)
        {
            string id = Encoding.ASCII.GetString(At(s, 0x8000, 0x40));
            if (id.Contains("PSP GAME")) Sys = "psp";
            else if (id.Contains("PLAYSTATION")) Sys = s.Length < 900L * 1024 * 1024 ? "ps1" : "ps2";
        }

        /// A PBP holds either a PlayStation disc or a program for the PSP.
        void Pbp(Stream s)
        {
            Sys = "ps1";
            var h = At(s, 0, 0x28);
            if (h[1] != (byte)'P' || h[2] != (byte)'B' || h[3] != (byte)'P') return;
            string disc = Encoding.ASCII.GetString(At(s, U32(h, 0x24), 8));
            if (disc.StartsWith("PSISOIMG") || disc.StartsWith("PSTITLEI")) return;
            long sfo = U32(h, 8), icon = U32(h, 0xC); int size = (int)Math.Min(65536, Math.Max(0, icon - sfo));
            var b = At(s, sfo, size);
            if (size < 20 || b[1] != (byte)'P' || b[2] != (byte)'S' || b[3] != (byte)'F') return;
            int keys = (int)U32(b, 8), data = (int)U32(b, 12), n = (int)U32(b, 16);
            for (int i = 0; i < n && 20 + i * 16 + 16 <= size; i++)
            {
                int k = keys + BitConverter.ToUInt16(b, 20 + i * 16), len = (int)U32(b, 24 + i * 16), at = data + (int)U32(b, 32 + i * 16);
                if (k < 0 || k >= size || at < 0 || len < 0 || at + len > size) continue;
                string key = Encoding.ASCII.GetString(b, k, Math.Min(32, size - k)).Split('\0')[0], value = Encoding.UTF8.GetString(b, at, len).Split('\0')[0].Trim();
                if (key == "CATEGORY" && value != "ME") Sys = "psp"; else if (key == "TITLE") Title = Regex.Replace(value, @"\s+", " ");
            }
        }

        void Cue(FileInfo cue)
        {
            // Look at the start of the first track to tell PlayStation, Saturn and others apart.
            var t = Regex.Match(File.ReadAllText(cue.FullName), "FILE\\s+\"?([^\"\\r\\n]+?)\"?\\s+BINARY", RegexOptions.IgnoreCase);
            if (!t.Success) return;
            string bin = Path.Combine(cue.DirectoryName, t.Groups[1].Value);
            if (!File.Exists(bin)) return;
            using (var s = File.OpenRead(bin))
            {
                string h = Encoding.ASCII.GetString(At(s, 0, 0x9400));
                if (h.Contains("SEGA SEGASATURN")) Sys = "saturn";
                else if (h.Contains("PLAYSTATION")) Sys = "ps1";
            }
        }

        void Ds(Stream s)
        {
            uint at = U32(At(s, 0x68, 4), 0);
            if (at == 0 || at + 0x440 > s.Length) return;
            var b = At(s, at, 0x440);
            Title = Encoding.Unicode.GetString(b, 0x340, 0x100).Split('\0')[0].Split('\n')[0].Trim();
            var pal = new Color[16];
            for (int i = 0; i < 16; i++)
            {
                int c = b[0x220 + i * 2] | b[0x221 + i * 2] << 8;
                pal[i] = Color.FromArgb(i == 0 ? 0 : 255, (c & 31) * 255 / 31, (c >> 5 & 31) * 255 / 31, (c >> 10 & 31) * 255 / 31);
            }
            Icon = new Bitmap(32, 32);
            for (int i = 0; i < 1024; i++)
            {
                int tile = i / 64, px = i % 64, v = b[0x20 + i / 2] >> (i % 2 * 4) & 15;
                Icon.SetPixel(tile % 4 * 8 + px % 8, tile / 4 * 8 + px / 8, pal[v]);
            }
        }

        void ThreeDs(Stream s, long ncch)
        {
            if (Encoding.ASCII.GetString(At(s, ncch + 0x100, 4)) != "NCCH") return;
            long exefs = ncch + U32(At(s, ncch + 0x1A0, 4), 0) * 0x200L;
            var h = At(s, exefs, 0xA0);
            for (int i = 0; i < 10; i++)
            {
                if (Encoding.ASCII.GetString(h, i * 16, 8).TrimEnd('\0') != "icon") continue;
                var d = At(s, exefs + 0x200 + U32(h, i * 16 + 8), 0x36C0);
                if (Encoding.ASCII.GetString(d, 0, 4) != "SMDH") return; // encrypted
                Title = Encoding.Unicode.GetString(d, 0x208, 0x80).Split('\0')[0].Replace('\n', ' ').Trim();
                Icon = new Bitmap(48, 48);
                for (int p = 0; p < 48 * 48; p++)
                {
                    int tile = p / 64, m = p % 64, c = d[0x24C0 + p * 2] | d[0x24C1 + p * 2] << 8;
                    int x = (m & 1) | (m >> 1 & 2) | (m >> 2 & 4), y = (m >> 1 & 1) | (m >> 2 & 2) | (m >> 3 & 4);
                    Icon.SetPixel(tile % 6 * 8 + x, tile / 6 * 8 + y, Color.FromArgb((c >> 11) * 255 / 31, (c >> 5 & 63) * 255 / 63, (c & 31) * 255 / 31));
                }
                return;
            }
        }

        void WiiU(DirectoryInfo root)
        {
            string meta = Path.Combine(root.FullName, "meta", "meta.xml");
            if (!File.Exists(meta)) { Title = Scanner.CleanTitle(root.Name); return; }
            var x = new XmlDocument { XmlResolver = null };
            x.Load(meta);
            var id = x.SelectSingleNode("//title_id");
            // 0005000E is an update and 0005000C is add-on content.
            if (id != null && Regex.IsMatch(id.InnerText, "^0005000[EC]", RegexOptions.IgnoreCase)) { NotAGame = true; return; }
            var n = x.SelectSingleNode("//longname_en");
            Title = n != null && n.InnerText.Trim() != "" ? Regex.Replace(n.InnerText.Trim(), @"\s*\n\s*", " ") : Scanner.CleanTitle(root.Name);
            string tga = Path.Combine(root.FullName, "meta", "iconTex.tga");
            if (!File.Exists(tga)) return;
            var t = File.ReadAllBytes(tga);
            int w = t[12] | t[13] << 8, h = t[14] | t[15] << 8, at = 18 + t[0];
            if (t[2] != 2 || t[16] != 32 || w > 512 || h > 512 || at + w * h * 4 > t.Length) return;
            Icon = new Bitmap(w, h);
            bool top = (t[17] & 0x20) != 0;
            for (int i = 0; i < w * h; i++)
                Icon.SetPixel(i % w, top ? i / w : h - 1 - i / w, Color.FromArgb(t[at + i * 4 + 3], t[at + i * 4 + 2], t[at + i * 4 + 1], t[at + i * 4]));
        }
    }
}

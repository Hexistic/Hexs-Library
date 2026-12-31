// Game files that went missing, moved, or can't be reached right now.
// A game never leaves the shelf because its file did: it is marked, and the person decides. Files are only ever read.
// A game is handed over to another file by itself only when that file is certainly the same one: the same contents, or the
// same name and size where the contents were never seen, and no second file it could be as well.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

namespace HexsLibrary
{
    public static class Lost
    {
        // What Game.lost can say. "gone": not where it was. "drive": the drive isn't there. "folder": the game folder can't be found.
        // "locked": it is there, but can't be opened. "damaged": it is there, but its contents are broken. "" when all is well.

        // ---------- telling what is wrong ----------

        /// Folders that can't be reached now, or that hold a different drive's things under the same letter.
        public static bool Away(string root, ICollection<Game> shelf)
        {
            if (!Directory.Exists(root)) return true;
            string now = Os.Volume(root), was;
            lock (App.Gate) App.Data.volumes.TryGetValue(root, out was);
            if (now == "" || now == was) return false;
            // Another drive answers to this place. It only counts as the same library when some of the games are on it.
            if (!string.IsNullOrEmpty(was)) { var there = shelf.Where(g => Os.Under(g.path, root)).ToList(); if (there.Count > 0 && !there.Any(g => File.Exists(Game.Disk(g.path)))) return true; }
            lock (App.Gate) App.Data.volumes[root] = now;
            return false;
        }

        /// Looks at one game's file, without reading more than its first byte.
        static string Look(Game g, List<string> away)
        {
            string f = Game.Disk(g.path);
            if (File.Exists(f))
            {
                try
                {
                    var i = new FileInfo(f);
                    if (((int)i.Attributes & 0x401000) != 0) return ""; // kept in the cloud: it is there, and opening it would start a download
                    if (i.Length == 0 && !i.Extension.Equals(".scummvm", StringComparison.OrdinalIgnoreCase)) return "damaged";
                    if (g.lost == "damaged" && g.lostOf == Stamp(i)) return "damaged"; // the same file a full check found broken
                    using (i.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return "";
                }
                catch (UnauthorizedAccessException) { return "locked"; }
                catch (IOException) { return File.Exists(f) ? InUse(g) : Missing(f, away); }
            }
            return Missing(f, away);
        }
        /// Another program has the file to itself, like an emulator that is running. That isn't a problem with the file.
        static string InUse(Game g) { return g.lost == "damaged" ? "damaged" : ""; }
        static string Missing(string f, List<string> away)
        {
            if (Os.Gone(f)) return "drive";
            string root = away.FirstOrDefault(r => Os.Under(f, r));
            if (root != null) return Directory.Exists(root) ? "drive" : "folder";
            for (string d = Path.GetDirectoryName(f); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d))
                try { foreach (var x in Directory.EnumerateFileSystemEntries(d)) break; return "gone"; }
                catch (DirectoryNotFoundException) { }
                catch (UnauthorizedAccessException) { return "locked"; } // the folder is there, but may not be looked into
                catch (IOException) { return "folder"; }
            return "gone";
        }
        static string Stamp(FileInfo i) { return i.Length + "|" + i.LastWriteTimeUtc.Ticks; }

        /// Marks every game by how its file is doing. Returns the games that went missing just now.
        public static List<Game> Mark(ICollection<Game> games, List<string> away, out bool changed)
        {
            var fresh = new List<Game>(); changed = false;
            foreach (var g in games)
            {
                string is_ = Look(g, away);
                if (is_ == g.lost) continue;
                lock (App.Gate)
                {
                    if (is_ == "gone") fresh.Add(g);
                    g.lost = is_; g.lostAt = is_ == "" ? "" : DateTime.UtcNow.ToString("o"); g.lostWhy = is_ == "damaged" ? "Its file is empty." : ""; g.lostOf = "";
                    if (is_ == "damaged") try { g.lostOf = Stamp(new FileInfo(Game.Disk(g.path))); } catch (IOException) { }
                }
                changed = true;
            }
            return fresh;
        }

        /// What a full check found out about a file: null when it is fine.
        public static void Checked(Game g, string bad)
        {
            string f = Game.Disk(g.path);
            lock (App.Gate)
            {
                if (bad == null) { if (g.lost == "damaged" || g.lost == "locked") { g.lost = g.lostAt = g.lostWhy = g.lostOf = ""; } return; }
                if (g.lost == "locked") { g.lostWhy = bad; return; }
                if (g.lost != "damaged") g.lostAt = DateTime.UtcNow.ToString("o");
                g.lost = "damaged"; g.lostWhy = bad;
                try { g.lostOf = Stamp(new FileInfo(f)); } catch (IOException) { g.lostOf = ""; }
            }
        }

        // ---------- keeping an eye on them ----------

        static Timer timer;
        static int turn, inside;
        static string roots = "";
        public static string At = ""; // when every file was last looked for

        /// Looks every minute whether a drive or folder came or went, and every ten minutes whether each file is still there.
        public static void Begin() { timer = new Timer(_ => Tick(), null, 45000, 60000); }

        static void Tick()
        {
            if (Interlocked.Exchange(ref inside, 1) == 1) return; // a sleeping network drive can take its time to answer
            try
            {
                if (App.Busy != "" || Play.Running > 0) return;
                List<string> folders; lock (App.Gate) folders = App.Data.folders.ToList();
                string now = string.Join("|", folders.Where(f => !Directory.Exists(f)));
                bool moved = turn > 0 && now != roots; roots = now;
                if (moved) { App.Background("Checking your shelves", Scanner.Refresh); turn = 1; return; }
                if (turn++ % 10 == 0) Sweep();
            }
            catch (Exception e) { App.Log(e); }
            finally { Interlocked.Exchange(ref inside, 0); }
        }

        /// Whether every game's file is still there. When one has just gone, the shelves are read again, because it may only have moved.
        static void Sweep()
        {
            List<Game> games; List<string> folders;
            lock (App.Gate) { games = App.Data.games.ToList(); folders = App.Data.folders.ToList(); }
            if (games.Count == 0) return;
            bool changed; var gone = Mark(games, folders.Where(f => Away(f, games)).ToList(), out changed);
            At = DateTime.UtcNow.ToString("o");
            if (gone.Count > 0) App.Background("Checking your shelves", Scanner.Refresh);
            else if (changed) App.Save();
            else Prints();
        }

        // ---------- knowing a file by its contents ----------

        static int printing;
        /// Takes a fingerprint of each file that has none yet, so that it is known again after it was moved or renamed.
        public static void Prints()
        {
            if (Interlocked.Exchange(ref printing, 1) == 1) return;
            new Thread(() =>
            {
                try
                {
                    List<Game> l; lock (App.Gate) l = App.Data.games.Where(g => g.print == "" && g.lost == "" && g.size > 0).ToList();
                    int n = 0;
                    foreach (var g in l)
                    {
                        while (Play.Running > 0) Thread.Sleep(5000); // the drive belongs to the game now
                        string path = g.path, p = Print(Game.Disk(path));
                        lock (App.Gate) if (g.path == path) g.print = p == "" ? "-" : p; // "-": it can't be read without a download, or not at all
                        if (++n % 200 == 0) App.Save();
                    }
                    if (n > 0) App.Save();
                }
                catch (Exception e) { App.Log(e); }
                finally { Interlocked.Exchange(ref printing, 0); }
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        }

        /// All of a small file, or the start, middle and end of a large one. "" when it can't be read.
        public static string Print(string path)
        {
            try
            {
                if (((int)new FileInfo(path).Attributes & 0x401000) != 0) return "";
                using (var s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sha = SHA1.Create())
                {
                    byte[] sum;
                    if (s.Length <= 8 << 20) sum = sha.ComputeHash(s);
                    else
                    {
                        const int part = 1 << 20;
                        var b = new byte[part * 3];
                        for (int i = 0; i < 3; i++)
                        {
                            s.Position = i * ((s.Length - part) / 2);
                            int n = 0, r;
                            while (n < part && (r = s.Read(b, i * part + n, part - n)) > 0) n += r;
                        }
                        sum = sha.ComputeHash(b);
                    }
                    return BitConverter.ToString(sum).Replace("-", "").ToLowerInvariant();
                }
            }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }
        static bool Known(Game g) { return g.print.Length > 1; }

        static string NameOf(string path) { string d = Game.Disk(path); return Path.GetFileName(d) + path.Substring(d.Length); } // with what comes after a #
        static bool SameName(string a, string b) { return NameOf(a).Equals(NameOf(b), StringComparison.OrdinalIgnoreCase); }
        static bool Inner(string a, string b) { return a.Substring(Game.Disk(a).Length).Equals(b.Substring(Game.Disk(b).Length), StringComparison.OrdinalIgnoreCase); }

        /// Whether this file is certainly the one a game had. print is what the file's contents add up to, asked for only when it matters.
        static bool Sure(Game was, string path, long size, Func<string> print)
        {
            if (was.size != size || size == 0 || !Inner(was.path, path)) return false;
            bool same = SameName(was.path, path);
            if (!same && size < 512) return false; // too little in it to know it by
            if (Known(was)) { string p = print(); return p != "" && p == was.print; }
            return same;
        }

        /// How many folders at the end of two places are called the same.
        static int Tail(string a, string b)
        {
            var x = Game.Disk(a).Split('\\', '/'); var y = Game.Disk(b).Split('\\', '/'); int n = 0;
            while (n < x.Length && n < y.Length && x[x.Length - 1 - n].Equals(y[y.Length - 1 - n], StringComparison.OrdinalIgnoreCase)) n++;
            return n;
        }

        /// Finds out which new files are games that were somewhere else before: pairs of the old entry and the new one. What fits twice is left for the person to settle.
        public static List<Game[]> Moves(List<Game> gone, List<Game> fresh)
        {
            var pairs = new List<Game[]>(); var bySize = fresh.ToLookup(f => f.size); var prints = new Dictionary<string, string>();
            foreach (var was in gone)
                foreach (var f in bySize[was.size])
                {
                    string disk = Game.Disk(f.path);
                    if (Sure(was, f.path, f.size, () => { string p; if (!prints.TryGetValue(disk, out p)) prints[disk] = p = Print(disk); return p; }) && (was.sys == f.sys || SameName(was.path, f.path))) pairs.Add(new[] { was, f });
                }
            Func<Game[], bool> alone = p =>
            {
                int t = Tail(p[0].path, p[1].path); // of several that fit, the one that also kept its folder is the one that moved with it
                return !pairs.Any(q => q != p && (q[0] == p[0] || q[1] == p[1]) && Tail(q[0].path, q[1].path) >= t);
            };
            return pairs.Where(alone).ToList();
        }

        // ---------- finding one again ----------

        public class Spot { public string path = "", name = ""; public bool same; public long size; }

        static Game Of(string id) { lock (App.Gate) { var g = App.Data.games.Concat(App.Data.past).FirstOrDefault(x => x.id == id); if (g == null) throw new UserError("That game is no longer in the library."); return g; } }
        /// Nothing in the library with a history of its own uses this file.
        static bool Unclaimed(string f) { string id = App.Hash(f.ToLowerInvariant()); lock (App.Gate) return !App.Data.games.Any(x => x.id == id && App.Data.Worth(x)); }

        /// Searches the likely places for a game's file. Certain finds come first; the others only have the same name or the same size.
        public static List<Spot> Search(string id)
        {
            var g = Of(id); string was = Game.Disk(g.path), name = Path.GetFileName(was), ext = Path.GetExtension(name), rest = g.path.Substring(was.Length);
            var clock = Stopwatch.StartNew(); var found = new Dictionary<string, Spot>(StringComparer.OrdinalIgnoreCase); int read = 0;
            Action<string> weigh = f =>
            {
                try
                {
                    if (found.ContainsKey(f) || f.Equals(was, StringComparison.OrdinalIgnoreCase) || !File.Exists(f)) return;
                    long size = new FileInfo(f).Length; bool named = Path.GetFileName(f).Equals(name, StringComparison.OrdinalIgnoreCase);
                    if (size == 0 || size != g.size && !named) return;
                    bool same = size == g.size && ++read < 60 && Sure(g, f + rest, size, () => Print(f));
                    if (!same && !named && (Known(g) || size < 512)) return; // the same size by chance: its contents are different
                    if (!Unclaimed(f + rest)) return;
                    found[f] = new Spot { path = f + rest, name = Path.GetFileName(f), same = same, size = size };
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            };
            if (was.Length > 3 && was[1] == ':') // a drive that has another letter now
                foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady)) weigh(d.RootDirectory.FullName + was.Substring(3));
            List<string> folders; lock (App.Gate) folders = App.Data.folders.ToList();
            Func<Environment.SpecialFolder, string> sf = Environment.GetFolderPath; string home = sf(Environment.SpecialFolder.UserProfile);
            var roots = folders.Concat(folders.Select(Path.GetDirectoryName)).Concat(new[] { Path.GetDirectoryName(was), Center.Place("games"), Path.Combine(home, "Downloads"), sf(Environment.SpecialFolder.Desktop), sf(Environment.SpecialFolder.MyDocuments) }).Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<KeyValuePair<string, int>>(roots.Select(r => new KeyValuePair<string, int>(r, 0)));
            while (queue.Count > 0 && clock.Elapsed.TotalSeconds < 20 && found.Count < 40)
            {
                var at = queue.Dequeue(); if (!seen.Add(at.Key)) continue;
                try { foreach (var f in Directory.GetFiles(at.Key, "*" + ext)) weigh(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (at.Value < 5) foreach (var sub in Scanner.SubFolders(at.Key)) queue.Enqueue(new KeyValuePair<string, int>(sub, at.Value + 1));
            }
            return found.Values.OrderByDescending(s => s.same).ThenByDescending(s => s.name.Equals(name, StringComparison.OrdinalIgnoreCase)).ThenByDescending(s => Tail(s.path, was)).Take(12).ToList();
        }

        static string Size(long b) { return b >= 1 << 30 ? (b / 1073741824.0).ToString("0.0") + " GB" : b >= 1 << 20 ? (b / 1048576.0).ToString("0.#") + " MB" : Math.Max(1, b / 1024) + " KB"; }

        /// Gives a game, with everything the person has for it, to the file it is in now. Everything is checked before anything is changed,
        /// and what is only doubtful is asked about: the answer then holds "ask" instead of "say".
        public static object Use(string id, string file, bool yes)
        {
            if (string.IsNullOrEmpty(file)) return new { cancelled = true };
            var was = Of(id); string disk = Path.GetFullPath(Game.Disk(file)); file = disk + file.Substring(Game.Disk(file).Length);
            if (!File.Exists(disk)) throw new UserError("That file isn't there any more.");
            if (was.path.Equals(file, StringComparison.OrdinalIgnoreCase)) throw new UserError("That is the place it already has.");
            if (File.Exists(Game.Disk(was.path))) throw new UserError("Its own file is there again, so there is nothing to mend. Rescan the library.");
            if (!Unclaimed(file)) throw new UserError("That file is already in your library with play time or notes of its own. Choose another.");
            string dir = Path.GetDirectoryName(disk), root; bool added = false;
            lock (App.Gate) root = App.Data.folders.FirstOrDefault(f => Os.Under(Os.In(dir), f));
            if (root == null) { root = dir; added = true; }

            // What is it, does it work, and does the emulator open it?
            var see = Scanner.Peek(disk, root);
            if (see == null || see.sys != was.sys)
                throw new UserError(see != null ? "That file is a " + see.sysName + " game, and " + was.title + " is for " + was.sysName + ". Nothing was changed."
                    : Systems.Shared.Contains(Path.GetExtension(disk).TrimStart('.').ToLowerInvariant()) ? "I can't tell which console that file is for. Put it in a folder named after the console, such as “SNES”, and choose it again. Nothing was changed."
                    : "That file isn't a game I know how to play, so nothing was changed.");
            string bad = Health.Broken(see, disk);
            if (bad != null) throw new UserError("That file doesn't work. " + bad + " Nothing was changed.");
            var setups = Emulators.Setups(); see.path = file; see.emu = was.emu; see.core = was.core; see.from = was.from;
            string[] could = Emulators.CanPlay(was, setups), can = Emulators.CanPlay(see, setups);
            string end = Emulators.Ending(see), own = could.Contains(was.emu) ? was.emu : "";
            if (own != "" && !can.Contains(own)) throw new UserError(setups.First(s => s.id == own).name + ", the emulator chosen for this game, can't open that file. Choose another file, or another emulator on the game's page first. Nothing was changed.");
            if (could.Length > 0 && can.Length == 0) throw new UserError("None of your emulators opens ." + end + " files for " + was.sysName + ". Nothing was changed.");
            var doubts = new List<string>();
            if (can.Length > 0 && !Game.Packed(file)) { var s = setups.First(x => x.id == Emulators.Pick(see, can, setups)); if (!Emulators.Reads(s, see)) doubts.Add(s.name + " may not open ." + end + " files."); }
            long size = new FileInfo(disk).Length;
            if (!Sure(was, file, size, () => Print(disk)))
                doubts.Add(was.size == size && SameName(was.path, file) ? "It has the name and size I remember, but its contents are different."
                    : Scanner.Words(Path.GetFileNameWithoutExtension(disk)) == Scanner.Words(Path.GetFileNameWithoutExtension(Game.Disk(was.path))) ? "It isn't the same file as before: it is " + Size(size) + ", and the old one was " + Size(was.size) + ". It may be another version of the game."
                    : "It is called “" + Path.GetFileName(disk) + "”, and the old file was “" + Path.GetFileName(was.path) + "”. I can't tell whether it is the same game.");
            if (doubts.Count > 0 && !yes) return new { ask = string.Join(" ", doubts), path = file };

            if (added) App.AddFolder(dir);
            string began = DateTime.UtcNow.ToString("o"); Scanner.Scan();
            string to = App.Hash(file.ToLowerInvariant()); Game now;
            lock (App.Gate) now = App.Data.games.FirstOrDefault(g => g.id == to);
            if (now == null || now == was)
            {
                if (added) { lock (App.Gate) App.Data.folders.RemoveAll(f => f.Equals(Os.Bare(dir), StringComparison.OrdinalIgnoreCase)); Scanner.Scan(); }
                App.Save();
                throw new UserError("That file couldn't be added to the library, so nothing was changed.");
            }
            lock (Scanner.Shelving) lock (App.Gate)
                if (App.Data.games.Remove(was) | App.Data.past.Remove(was)) // otherwise the scan already recognised it
                {
                    Scanner.Inherit(was, now);
                    App.Data.feed.RemoveAll(x => x.kind == "add" && x.game == now.id && string.CompareOrdinal(x.at, began) >= 0); App.Data.feedV++; // it isn't new
                }
            lock (App.Gate) if (now.title != was.title) { now.title = was.title; now.customTitle = true; } // it is still called what it was called
            App.Save(); Health.Again("files", new[] { id, to });
            App.Background("Checking your shelves", Scanner.Refresh);
            return new { say = now.title + " is back, with everything you had for it." + (added ? " Its folder is one of your game folders now." : ""), id = to };
        }

        /// A whole game folder that is somewhere else now.
        public static string Folder(string from, string to)
        {
            if (!Directory.Exists(to)) throw new UserError("That folder doesn't exist.");
            to = Os.Bare(Path.GetFullPath(to));
            if (to.Equals(from, StringComparison.OrdinalIgnoreCase)) throw new UserError("That is the place it already has.");
            List<Game> were;
            lock (App.Gate)
            {
                if (!App.Data.folders.Contains(from)) throw new UserError("That folder isn't one of your game folders any more.");
                were = App.Data.games.Where(g => Os.Under(g.path, from) && !File.Exists(Game.Disk(g.path))).ToList();
                App.AddFolder(to); App.Data.volumes.Remove(from);
                App.Data.folders.RemoveAll(f => f == from);
            }
            // The same place inside the new folder comes before anything else, so a library full of files called the same finds its way.
            Scanner.Scan(were.ToDictionary(g => g.id, g => to + (to.EndsWith(Path.DirectorySeparatorChar.ToString()) ? "" : Path.DirectorySeparatorChar.ToString()) + g.path.Substring(Os.In(from).Length)));
            App.Save();
            int left; lock (App.Gate) left = were.Count(w => App.Data.games.Contains(w) || App.Data.past.Contains(w));
            int back = were.Count - left;
            Health.Again("files", null);
            App.Background("Checking your shelves", Scanner.Refresh);
            return were.Count == 0 ? "The folder is connected again." : left == 0 ? (back == 1 ? "Its game was found" : "All " + back.ToString("N0") + " games were found") + ", with their play time and notes." : back + " of " + were.Count.ToString("N0") + " games were found there. The others stay in your library, marked as missing.";
        }

        /// Stops looking for games in a folder. Marked ones that were in it leave with it; the others go with the next scan.
        public static void Leave(string folder)
        {
            lock (Scanner.Shelving) lock (App.Gate)
            {
                App.Data.folders.RemoveAll(f => f == folder); App.Data.volumes.Remove(folder);
                foreach (var g in App.Data.games.Where(g => g.lost != "" && Os.Under(g.path, folder) && !App.Data.folders.Any(f => Os.Under(g.path, f))).ToList())
                { App.Data.games.Remove(g); if (App.Data.Worth(g)) App.Data.past.Add(g); }
            }
        }

        /// What stands in the way of playing, in the shape of Emulators.Need: a short label, a sentence and the page that helps.
        public static string[] Need(Game g)
        {
            switch (g.lost)
            {
                case "gone": return new[] { "File not found", "Game file not found. This game may have been moved or deleted.", "files" };
                case "drive": return new[] { "Drive not connected", "The drive this game is on isn't connected. Plug it in and the game is ready again.", "files" };
                case "folder": return new[] { "Folder not found", "The folder this game is in can't be reached right now. It may be on a drive that is switched off, or it was moved.", "files" };
                case "locked": return new[] { "File can't be opened", Os.Name + " won't let me open this game's file. Check who may read it, in its properties.", "files" };
            }
            return null; // a damaged file may still be worth a try, so it only gets a warning
        }

        /// Takes entries off the shelf because the person said so. What they had for them is remembered in case the files come back.
        public static int Drop(List<string> ids)
        {
            int n = 0;
            lock (Scanner.Shelving) lock (App.Gate)
                foreach (var g in App.Data.games.Where(g => ids.Contains(g.id) && g.lost != "" && g.lost != "damaged" && g.lost != "locked").ToList())
                {
                    App.Data.games.Remove(g); n++;
                    if (App.Data.Worth(g)) App.Data.past.Add(g);
                }
            App.Save(); Health.Again("files", ids);
            return n;
        }

        /// The drive or folder that has to come back before a game can be played.
        public static string Place(Game g)
        {
            if (g.lost != "drive" && g.lost != "folder") return "";
            string f = Game.Disk(g.path);
            return App.Data.folders.FirstOrDefault(r => Os.Under(f, r)) ?? Path.GetDirectoryName(f);
        }
    }

    public static partial class App
    {
        static object LostApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "filecheck": // everything: which files are there, and whether what is in them is sound
                    Background("Checking your shelves", () => { Scanner.Scan(); Save(); Health.Scan(new List<string> { "files" }); });
                    return State();
                case "lostlook": return new { list = Lost.Search(Str(a, "id") ?? "") };
                case "lostuse":
                    {
                        string f = Str(a, "path");
                        if (f == null)
                        {
                            string was; lock (Gate) was = Data.games.Concat(Data.past).Where(g => g.id == Str(a, "id")).Select(g => Path.GetFileName(Game.Disk(g.path))).FirstOrDefault() ?? "";
                            string ext = Path.GetExtension(was);
                            f = PickFile("Find " + was, (ext == "" ? "" : "Files like it|*" + ext + "|") + "Any file|*.*");
                        }
                        return Lost.Use(Str(a, "id") ?? "", f, Str(a, "yes") == "True");
                    }
                case "lostfolder":
                    {
                        string from = Str(a, "from") ?? "", to = Str(a, "path") ?? PickFolder("Choose where the games from " + from + " are now");
                        return to == null ? (object)new { cancelled = true } : new { say = Lost.Folder(from, to) };
                    }
                case "lostdrop": Lost.Drop(Strings(a, "ids")); return State();
                case "lostpast": // off the shelf, but remembered
                    lock (Gate) return new { list = Data.past.Where(g => !g.hidden).Select(g => new { g.id, g.title, g.sys, g.sysName, g.path, g.seconds, g.last, back = File.Exists(Game.Disk(g.path)) }).ToArray() };
            }
            return null;
        }
    }
}

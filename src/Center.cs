// The Emulator Center: finding the newest official release of each emulator, and installing, updating and removing them.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    /// The newest version of an emulator, as its makers publish it.
    public class Release { public string version = "", at = "", url = "", file = "", hash = "", page = "", asked = ""; public long size; }

    /// An emulator this program put on the PC. Only these can be updated or uninstalled from here.
    public class Install { public string id, dir, exe, version = "", released = "", at = ""; }

    public static class Center
    {
        static readonly object gate = new object();   // guards latest; never held while waiting for the internet
        static Dictionary<string, Release> latest;
        static volatile bool checking;
        static string trouble = "";
        static DateTime checkedAt = DateTime.MinValue;

        static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; }
        static string Folder { get { return Path.Combine(App.DataDir, "center"); } }
        static string ListOf(string id) { return Path.Combine(Folder, id + ".files"); }

        // ---------- places ----------

        /// Beside the library, unless that is a folder OneDrive copies to the internet: then in the person's own folder.
        public static string Place(string what)
        {
            string own; lock (App.Gate) own = what == "games" ? App.Data.gamePlace : App.Data.emuPlace;
            if (own != "") return own;
#if LINUX
            return Path.Combine(Os.Place, what == "games" ? "Games" : "Emulators");
#else
            string cloud = Environment.GetEnvironmentVariable("OneDrive") ?? "", home = App.DataDir;
            if (cloud != "" && Os.Under(Os.In(home), cloud)) home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Hex's Library");
            return Path.Combine(home, what == "games" ? "Games" : "Emulators");
#endif
        }

        public static bool Ours(string exe) { lock (App.Gate) return App.Data.installs.Any(i => i.exe.Equals(exe, StringComparison.OrdinalIgnoreCase)); }

        // ---------- the newest versions ----------

        static Dictionary<string, Release> Known()
        {
            lock (gate)
            {
                if (latest != null) return latest;
                string f = Path.Combine(Folder, "latest.json");
                try { if (File.Exists(f)) latest = Json().Deserialize<Dictionary<string, Release>>(File.ReadAllText(f, Encoding.UTF8)); } catch (Exception) { }
                return latest = latest ?? new Dictionary<string, Release>();
            }
        }

        static bool Fresh(Release r, double hours) { DateTime t; return r != null && DateTime.TryParse(r.asked, null, System.Globalization.DateTimeStyles.RoundtripKind, out t) && Math.Abs((DateTime.UtcNow - t).TotalHours) < hours; }

        /// The newest release, asking its makers unless that was done recently.
        public static Release Latest(Emu e, double hours)
        {
            Release r;
            lock (gate) if (Known().TryGetValue(e.Id, out r) && Fresh(r, hours)) return r;
            if (e.From == "") throw new UserError("Its makers offer no download that runs on every " + Os.Name + ". Have a look at the official site.");
            if (e.From == "dolphin") r = Dolphin(); else if (e.From == "retroarch") r = RetroArch(); else if (e.From == "scummvm") r = ScummVM(); else r = GitHub(e.From.Substring(7), e.Asset, e.Stamp);
            r.asked = DateTime.UtcNow.ToString("o");
            lock (gate)
            {
                Known()[e.Id] = r;
                try { Directory.CreateDirectory(Folder); File.WriteAllText(Path.Combine(Folder, "latest.json"), Json().Serialize(latest), Encoding.UTF8); } catch (IOException) { }
            }
            return r;
        }

        /// GitHub answers 60 questions an hour from one connection, and then asks for a pause.
        public static bool Paused(WebException e) { var x = e.Response as HttpWebResponse; return x != null && (x.StatusCode == HttpStatusCode.Forbidden || (int)x.StatusCode == 429); }
        /// The newest release or, while GitHub wants a pause, the last one it told about.
        static Release Recent(Emu e)
        {
            try { return Latest(e, 1); }
            catch (WebException x) { Release r; lock (gate) if (Paused(x) && Known().TryGetValue(e.Id, out r)) return r; throw; }
        }

        static Dictionary<string, object> Ask(string url) { return Json().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(Downloads.Get(url))); }
        public static string S(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) && v != null ? v is DateTime ? ((DateTime)v).ToString("o") : v.ToString() : ""; }

        /// The newest release of a GitHub project, and the one file in it whose name fits.
        // What GitHub said about the store's projects, so that looking at a game and then getting it is one question and not two.
        static readonly Dictionary<string, KeyValuePair<DateTime, string>> told = new Dictionary<string, KeyValuePair<DateTime, string>>();
        static string Releases(string repo, double hours)
        {
            KeyValuePair<DateTime, string> t; bool known; lock (told) known = told.TryGetValue(repo, out t);
            if (known && hours > 0 && (DateTime.UtcNow - t.Key).TotalHours < hours) return t.Value;
            try
            {
                string now = Encoding.UTF8.GetString(Downloads.Get("https://api.github.com/repos/" + repo + "/releases?per_page=8"));
                if (hours > 0) lock (told) told[repo] = new KeyValuePair<DateTime, string>(DateTime.UtcNow, now);
                return now;
            }
            catch (WebException e) { if (hours > 0 && known && Paused(e)) return t.Value; throw; }
        }

        public static Release GitHub(string repo, string asset, string stamp, double hours = 0)
        {
            var all = Json().Deserialize<ArrayList>(Releases(repo, hours));
            var list = all.OfType<Dictionary<string, object>>().Where(x => S(x, "draft") != "True").ToList();
            // A finished release is preferred; a project that only has previews offers its newest preview.
            foreach (var rel in list.Where(x => S(x, "prerelease") != "True").Concat(list.Where(x => S(x, "prerelease") == "True")))
            {
                object o; rel.TryGetValue("assets", out o);
                var a = o == null ? null : ((IEnumerable)o).OfType<Dictionary<string, object>>().FirstOrDefault(x => Regex.IsMatch(S(x, "name"), asset, RegexOptions.IgnoreCase));
                if (a == null) continue;
                string tag = S(rel, "tag_name"), when = S(rel, "published_at"), name = S(a, "name");
                if (stamp == "date") { when = S(a, "updated_at"); tag = when.Length > 9 ? when.Substring(0, 10) : when; }
                else if (stamp != null) { var m = Regex.Match(name, stamp); if (m.Success) tag = m.Groups[1].Value; }
                long size; long.TryParse(S(a, "size"), out size);
                return new Release { version = Regex.Replace(tag, @"^v(?=\d)", ""), at = when, url = S(a, "browser_download_url"), file = name, size = size, hash = S(a, "digest").StartsWith("sha256:") ? S(a, "digest") : "", page = S(rel, "html_url") };
            }
            throw new UserError("Its makers have no file for " + Os.Name + " in their newest releases. Have a look at the official site.");
        }

        static Release Dolphin()
        {
            var d = Ask("https://dolphin-emu.org/update/latest/beta/");
            object o; d.TryGetValue("artifacts", out o);
            var a = o == null ? null : ((IEnumerable)o).OfType<Dictionary<string, object>>().FirstOrDefault(x => S(x, "system") == Os.Dolphin);
            if (a == null) throw new UserError("Dolphin's site lists no version for " + Os.Name + " right now. Have a look at the official site.");
            string url = S(a, "url");
            return new Release { version = S(d, "shortrev"), at = S(d, "date"), url = url, file = url.Substring(url.LastIndexOf('/') + 1), size = Downloads.SizeOf(url), page = "https://dolphin-emu.org/download/" };
        }

        static Release RetroArch()
        {
            string list = Encoding.UTF8.GetString(Downloads.Get("https://buildbot.libretro.com/stable/"));
            var found = Regex.Matches(list, @"stable/(\d+\.\d+(?:\.\d+)?)/").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderByDescending(v => new Version(v)).ToList();
            foreach (var v in found.Take(3)) // a brand new folder can be there before its files are
            {
                string url = "https://buildbot.libretro.com/stable/" + v + Os.RetroArch;
                try { return new Release { version = v, url = url, file = "RetroArch.7z", size = Downloads.SizeOf(url), page = "https://www.retroarch.com/?page=platforms" }; }
                catch (WebException e) { var r = e.Response as HttpWebResponse; if (r == null || r.StatusCode != HttpStatusCode.NotFound) throw; }
            }
            throw new UserError("RetroArch's site lists no version for " + Os.Name + " right now. Have a look at the official site.");
        }

        static Release ScummVM()
        {
            const string top = "https://downloads.scummvm.org/frs/scummvm/";
            string list = Encoding.UTF8.GetString(Downloads.Get(top));
            var found = Regex.Matches(list, "href=\"(\\d+\\.\\d+\\.\\d+)/\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderByDescending(v => new Version(v)).ToList();
            foreach (var v in found.Take(3)) // a brand new folder can be there before its files are
            {
                string file = "scummvm-" + v + "-win32-x86_64.zip", url = top + v + "/" + file;
                try
                {
                    long size = Downloads.SizeOf(url);
                    var sum = Regex.Match(Encoding.UTF8.GetString(Downloads.Get(url + ".sha256", 4096)), "^[0-9a-fA-F]{64}");
                    return new Release { version = v, url = url, file = file, size = size, hash = sum.Success ? "sha256:" + sum.Value.ToLowerInvariant() : "", page = "https://www.scummvm.org/downloads/" };
                }
                catch (WebException e) { var r = e.Response as HttpWebResponse; if (r == null || r.StatusCode != HttpStatusCode.NotFound) throw; }
            }
            throw new UserError("ScummVM's site lists no version for Windows right now. Have a look at the official site.");
        }

        /// Asks about every emulator in the background, politely and at most once a minute.
        public static void Check(bool now)
        {
            lock (gate)
            {
                if (checking || (DateTime.UtcNow - checkedAt).TotalSeconds < (now ? 60 : 600)) return;
                if (!now && Emulators.All.All(e => { Release r; return e.From == "" || Known().TryGetValue(e.Id, out r) && Fresh(r, 24); })) return;
                checking = true; checkedAt = DateTime.UtcNow; trouble = "";
            }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                int failed = 0;
                try
                {
                    foreach (var e in Emulators.All)
                        try { Latest(e, now ? 0.25 : 24); }
                        catch (WebException x)
                        {
                            failed++;
                            trouble = x.Response == null ? "Couldn't get online to check for new versions." : "Some of the official sites aren't answering right now, so some versions may be out of date.";
                            if (x.Response == null || failed > 3) break;
                        }
                        catch (UserError) { }
                        catch (Exception x) { App.Log(x); }
                }
                finally { checking = false; }
            });
        }

        /// Whether b is a later version than a. False when that can't be told.
        public static bool Newer(string a, string b)
        {
            if (a == b || a == "" || b == "") return false;
            var x = Regex.Matches(a, @"\d+").Cast<Match>().Select(m => long.Parse(m.Value.Length > 15 ? "0" : m.Value)).ToList();
            var y = Regex.Matches(b, @"\d+").Cast<Match>().Select(m => long.Parse(m.Value.Length > 15 ? "0" : m.Value)).ToList();
            for (int i = 0; i < Math.Max(x.Count, y.Count); i++)
            {
                long p = i < x.Count ? x[i] : 0, q = i < y.Count ? y[i] : 0;
                if (p != q) return q > p;
            }
            return string.CompareOrdinal(a, b) < 0; // 7.0b and 7.0c
        }

        static readonly Dictionary<string, KeyValuePair<long, string>> versions = new Dictionary<string, KeyValuePair<long, string>>(StringComparer.OrdinalIgnoreCase);
        /// What a program says its version is, if it says so.
        public static string VersionOf(string exe)
        {
            try
            {
                long at = File.GetLastWriteTimeUtc(exe).Ticks;
                KeyValuePair<long, string> k;
                lock (versions) if (versions.TryGetValue(exe, out k) && k.Key == at) return k.Value;
                var i = FileVersionInfo.GetVersionInfo(exe);
                string v = (i.ProductVersion ?? i.FileVersion ?? "").Trim();
                v = Regex.IsMatch(v, @"\d") && !Regex.IsMatch(v, @"^[0.]+$") ? v.Length > 40 ? v.Substring(0, 40) : v : "";
                lock (versions) versions[exe] = new KeyValuePair<long, string>(at, v);
                return v;
            }
            catch (Exception) { return ""; }
        }

        // ---------- what the pages show ----------

        public static object State()
        {
            Check(false);
            List<Install> mine; List<Setup> setups;
            lock (App.Gate) { mine = App.Data.installs.ToList(); setups = Emulators.Setups(); }
            Dictionary<string, Release> known; lock (gate) known = new Dictionary<string, Release>(Known());
            return new
            {
                checking, trouble, places = new { emulators = Place("emulators"), games = Place("games") },
                list = Emulators.All.Select(e =>
                {
                    Release r; known.TryGetValue(e.Id, out r);
                    var i = mine.FirstOrDefault(x => x.id == e.Id);
                    bool there = i != null && File.Exists(i.exe);
                    return new
                    {
                        id = e.Id, name = e.Name, dev = e.Dev, site = e.Site, also = e.Also, license = e.License, about = e.About, tips = e.Tips, compat = e.Compat, files = e.Files, late = e.Late, exe = e.Exe, none = e.From == "",
                        plays = e.Id == "retroarch" ? Systems.All.Where(s => s.Cores.Length > 0).Select(s => s.Id).ToArray() : e.Plays,
                        latest = r == null ? null : new { r.version, r.at, r.size, r.page, r.file, proof = r.hash != "", host = new Uri(r.url).Host },
                        ours = i == null ? null : new { i.dir, i.exe, i.version, i.at, missing = !there, update = there && r != null && Newer(i.version, r.version) },
                        copies = setups.Where(s => s.kind == e.Id).Select(s => new { s.id, s.name, s.path, version = i != null && i.exe.Equals(s.path, StringComparison.OrdinalIgnoreCase) ? i.version : VersionOf(s.path), missing = !File.Exists(s.path), ours = i != null && i.exe.Equals(s.path, StringComparison.OrdinalIgnoreCase) }).ToArray()
                    };
                }).ToArray()
            };
        }

        static Emu Want(string id) { var e = Emulators.Get(id ?? ""); if (e == null) throw new UserError("Unknown emulator."); return e; }
        static Install Mine(string id) { lock (App.Gate) return App.Data.installs.FirstOrDefault(i => i.id == id); }

        /// What is about to happen, for the person to look over first.
        public static object Plan(string id)
        {
            var e = Want(id);
            Release r;
            try { r = Recent(e); }
            catch (WebException x) { throw Unreachable(x, e); }
            var i = Mine(id);
            string to = i != null ? i.dir : Spot(e), other;
            lock (App.Gate) App.Data.emus.TryGetValue(id, out other);
            bool extra = other != null && File.Exists(other) && (i == null || !other.Equals(i.exe, StringComparison.OrdinalIgnoreCase));
            return new { id, name = e.Name, r.version, r.at, r.size, r.file, r.page, host = new Uri(r.url).Host, proof = r.hash != "", license = e.License, tips = e.Tips, to, have = i == null ? "" : i.version, broken = i != null && !File.Exists(i.exe), other = extra ? other : "" };
        }
        static UserError Unreachable(WebException x, Emu e)
        {
            var r = x.Response as HttpWebResponse;
            return new UserError(r == null ? "Couldn't reach " + e.Name + "'s official download. Check that you're online and try again."
                : r.StatusCode == HttpStatusCode.Forbidden || (int)r.StatusCode == 429 ? "GitHub has had enough questions from this connection for now. Try again in an hour, or use the official site." : e.Name + "'s download page isn't answering right now. Try again later.");
        }

        public static string Clean(string name) { return Regex.Replace(Regex.Replace(name, "[<>:\"/\\\\|?*\x00-\x1f]", " "), @"\s+", " ").Trim().TrimEnd('.'); }
        /// Where the saves of an emulator that was uninstalled still are, or "". Installing it again goes back there.
        static string LeftOf(string id) { return Path.Combine(Folder, id + ".left"); }
        static string Left(Emu e)
        {
            if (!File.Exists(LeftOf(e.Id))) return "";
            string d = File.ReadAllText(LeftOf(e.Id), Encoding.UTF8).Trim();
            return d != "" && Directory.Exists(d) && Directory.GetFiles(d, e.Exe).Length == 0 ? d : "";
        }
        static string Spot(Emu e) { string d = Left(e); return d != "" ? d : Free(Path.Combine(Place("emulators"), Clean(e.Name))); }
        /// A folder name nothing else is using.
        static string Free(string dir)
        {
            for (int n = 1; ; n++) { string d = n == 1 ? dir : dir + " " + n; if (!Directory.Exists(d) && !File.Exists(d) || Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) return d; }
        }

        public static void Get(string id)
        {
            var e = Want(id);
            var i = Mine(id);
            if (i != null) Closed(i, "updated");
            Release r;
            try { r = Recent(e); } catch (WebException x) { throw Unreachable(x, e); }
            Downloads.Add(new Job { kind = "emulator", what = id, title = e.Name, url = r.url, file = r.file, page = r.page, hash = r.hash, size = r.size, version = r.version, released = r.at, license = e.License, to = i != null ? i.dir : Spot(e) });
        }

        /// Before a retry: the file may have been replaced by a newer one since.
        public static void Renew(Job j)
        {
            if (j.kind == "core") { string crc; j.url = CoreUrl(j.what); CoreList().TryGetValue(j.what, out crc); j.hash = crc == null ? "" : "crc32:" + crc; return; }
            Release r = j.kind == "game" ? Shop.Renew(j.what) : Latest(Want(j.what), 0);
            if (r == null || r.url == j.url && r.size == j.size && r.hash == j.hash) return;
            j.url = r.url; j.size = r.size; j.hash = r.hash; j.file = r.file; j.version = r.version; j.released = r.at; j.etag = "";
        }

        // ---------- putting it in place ----------

        static void Closed(Install i, string what)
        {
            if (Running(i.exe)) throw new UserError(Emulators.Get(i.id).Name + " is open. Close it before it is " + what + ".");
        }
        static bool Running(string exe)
        {
#if LINUX
            return Os.Running(exe);
#else
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
                using (p) try { if (p.MainModule.FileName.Equals(exe, StringComparison.OrdinalIgnoreCase)) return true; } catch (Exception) { }
            return false;
#endif
        }

        public static void Finish(Job j, string file, string staging)
        {
            Downloads.Unpack(file, staging);
            if (j.kind == "core") { FinishCore(j, staging); return; }
            var e = Want(j.what);
            // The folder that holds the program is the one that matters; archives often wrap it in another.
            string exe = Directory.GetFiles(staging, e.Exe, SearchOption.AllDirectories).OrderBy(f => f.Length).FirstOrDefault();
#if LINUX
            if (exe == null && e.Exe.EndsWith(".AppImage")) // makers put the version in the name, which would change with every update
            {
                var images = Directory.GetFiles(staging, "*", SearchOption.AllDirectories).Where(f => f.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase)).ToList();
                if (images.Count == 1) File.Move(images[0], exe = Path.Combine(Path.GetDirectoryName(images[0]), e.Exe));
            }
#endif
            if (exe == null) throw new BadFile("The download doesn't contain " + e.Exe + ", so nothing was installed. Its makers may have changed how it is packed; the official site can help.");
            if (!Downloads.Runs(exe)) throw new BadFile(e.Exe + " in this download isn't a real program, so nothing was installed.");
            Os.Ready(exe);
            string root = Path.GetDirectoryName(exe);
            var i = Mine(e.Id);
            if (i != null) Closed(i, "updated");
            string dir = Path.GetFullPath(i != null ? i.dir : j.to);
            var lines = Place(root, dir, i != null, i == null && Left(e).Equals(dir, StringComparison.OrdinalIgnoreCase));
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(ListOf(e.Id), lines, Encoding.UTF8);
            File.Delete(LeftOf(e.Id));
            if (i == null && e.Own != "")
            {
                string own = Path.Combine(dir, e.Own.Substring(e.Own.IndexOf(':') + 1));
                if (e.Own.StartsWith("dir:")) Directory.CreateDirectory(own); else if (!File.Exists(own)) File.WriteAllText(own, own.EndsWith(".json") ? "{}" : "");
            }
            string at = Path.Combine(dir, Path.GetFileName(exe)), was = i == null ? null : i.exe;
            bool extra = false;
            lock (App.Gate)
            {
                if (i == null || !App.Data.installs.Contains(i)) App.Data.installs.Add(i = new Install { id = e.Id });
                i.dir = dir; i.exe = at; i.version = j.version; i.released = j.released; i.at = DateTime.UtcNow.ToString("o");
                string now;
                bool linked = App.Data.emus.TryGetValue(e.Id, out now);
                foreach (var s in App.Data.setups.Where(s => s.path == was)) s.path = at;
                if (linked && (now == was || now == at)) App.Data.emus[e.Id] = at;
                else if (App.Data.setups.Any(s => s.path == at)) { }
                else if (!linked || !File.Exists(now)) App.Data.emus[e.Id] = at; // nothing there yet, or a connection that was broken
                else { extra = true; App.Data.setups.Add(new Setup { id = "own-" + Guid.NewGuid().ToString("N").Substring(0, 10), name = e.Name + " (from the Center)", kind = e.Id, path = at }); }
            }
            Emulators.Forget();
            App.Save();
            j.where = at;
            j.note = extra ? "Installed next to the " + e.Name + " you already had" : was == null ? "Installed and connected" : "Up to date, with your settings kept";
        }

        static bool Program(string rel) { return Os.Part(rel); }
        static string Line(string file, string rel) { var f = new FileInfo(Downloads.Long(file)); return f.Length + "|" + f.LastWriteTimeUtc.Ticks + "|" + rel; }
        static Dictionary<string, string> Listed(string id)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(ListOf(id))) foreach (var l in File.ReadAllLines(ListOf(id), Encoding.UTF8)) { var p = l.Split(new[] { '|' }, 3); if (p.Length == 3 && !p[2].Contains("..") && !Path.IsPathRooted(p[2])) d[p[2]] = l; }
            return d;
        }
        static void Move(string from, string to)
        {
            Directory.CreateDirectory(Downloads.Long(Path.GetDirectoryName(to)));
            for (int n = 0; ; n++)
                try { File.Move(Downloads.Long(from), Downloads.Long(to)); return; }
                catch (IOException) { if (n == 5) throw; Thread.Sleep(300); } // a virus scanner may still be looking at it
        }

        /// Moves the new files in. Files the person changed or added are left alone, and if anything goes wrong the old version is put back.
        static List<string> Place(string from, string dir, bool update, bool kept)
        {
            string id = null; lock (App.Gate) if (update) id = App.Data.installs.First(i => Path.GetFullPath(i.dir).Equals(dir, StringComparison.OrdinalIgnoreCase)).id;
            var old = update ? Listed(id) : new Dictionary<string, string>();
            string backup = dir + ".before";
            var put = new List<string>(); var saved = new List<string>(); var lines = new List<string>();
            if (update && Directory.Exists(backup)) // an update that was cut off: go back to how it was before trying again
                foreach (var f in Directory.GetFiles(backup, "*", SearchOption.AllDirectories)) { string t = Path.Combine(dir, f.Substring(backup.Length + 1)); if (File.Exists(t)) File.Delete(t); Move(f, t); }
            else if (!update && !kept && Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any()) throw new UserError("The folder " + dir + " already has something in it, so nothing was installed there.");
            try
            {
                Directory.CreateDirectory(dir);
                var fresh = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(from.Length + 1), to = Path.Combine(dir, rel), was;
                    fresh.Add(rel);
                    if (File.Exists(to))
                    {
                        bool mine = old.TryGetValue(rel, out was) && was == Line(to, rel);
                        if (!mine && !Program(rel)) continue;
                        Move(to, Path.Combine(backup, rel)); saved.Add(rel);
                    }
                    Move(f, to); put.Add(rel);
                    lines.Add(Line(to, rel));
                }
                foreach (var k in old.Where(k => !fresh.Contains(k.Key)))
                {
                    string at = Path.Combine(dir, k.Key);
                    if (!File.Exists(at)) continue;
                    if (Os.IsCore(k.Key)) { lines.Add(k.Value); continue; } // cores were added separately and stay
                    if (k.Value == Line(at, k.Key)) { Move(at, Path.Combine(backup, k.Key)); saved.Add(k.Key); }
                }
            }
            catch (Exception x0)
            {
                foreach (var rel in put) try { File.Delete(Path.Combine(dir, rel)); } catch (Exception) { }
                foreach (var rel in saved) try { Move(Path.Combine(backup, rel), Path.Combine(dir, rel)); } catch (Exception x) { App.Log(x); }
                if (!update) Tidy(dir);
                if (x0 is IOException) throw new UserError("A file in " + dir + " is in use or can't be written, so " + (update ? "the version you had was put back" : "nothing was installed") + ". Close anything using it and press Retry.");
                throw;
            }
            try { if (Directory.Exists(backup)) Directory.Delete(backup, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return lines;
        }

        /// Removes folders with nothing in them, from the inside out.
        static void Tidy(string dir)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var d in Directory.GetDirectories(dir)) if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0) Tidy(d);
            try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        /// Takes away what was installed. Saves and settings stay unless asked for, and then go to the Recycle Bin.
        public static string Remove(string id, bool saves)
        {
            var e = Want(id);
            var i = Mine(id);
            if (i == null) throw new UserError(e.Name + " wasn't installed from here. Disconnect takes it off the list; to uninstall it, use the way it was installed.");
            if (Downloads.Has("emulator", id)) throw new UserError(e.Name + " is being downloaded. Cancel that first.");
            Closed(i, "removed");
            string dir = Path.GetFullPath(i.dir);
            if (dir.Length < 6 || dir == Path.GetPathRoot(dir)) throw new UserError("That folder doesn't look right, so nothing was removed.");
            if (File.Exists(i.exe)) try { using (File.Open(i.exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } } catch (IOException) { throw new UserError(e.Name + " is in use. Close it and try again."); }
            foreach (var k in Listed(id))
            {
                string at = Path.Combine(dir, k.Key);
                if (File.Exists(at) && (Program(k.Key) || k.Value == Line(at, k.Key))) File.Delete(Downloads.Long(at));
            }
            if (e.Own.StartsWith("file:")) { var own = new FileInfo(Path.Combine(dir, e.Own.Substring(5))); if (own.Exists && own.Length < 3) own.Delete(); } // our own marker, never written to
            Tidy(dir);
            bool left = Directory.Exists(dir);
            if (left && saves)
            {
                Os.Recycle(dir);
                left = Directory.Exists(dir);
            }
            lock (App.Gate)
            {
                App.Data.installs.RemoveAll(x => x.id == id);
                string now;
                if (App.Data.emus.TryGetValue(id, out now) && now.Equals(i.exe, StringComparison.OrdinalIgnoreCase)) App.Data.emus.Remove(id);
                foreach (var s in App.Data.setups.Where(s => s.path.Equals(i.exe, StringComparison.OrdinalIgnoreCase)).ToList())
                {
                    App.Data.setups.Remove(s);
                    foreach (var k in App.Data.sysEmu.Where(kv => kv.Value == s.id).Select(kv => kv.Key).ToList()) App.Data.sysEmu.Remove(k);
                }
                if (id == "retroarch" && !App.Data.emus.ContainsKey(id)) App.Data.games.RemoveAll(g => g.fromPlaylist && !App.Data.Worth(g)); // as when disconnecting
            }
            File.Delete(ListOf(id));
            if (left) File.WriteAllText(LeftOf(id), dir, Encoding.UTF8); else File.Delete(LeftOf(id));
            Emulators.Forget();
            App.Save();
            return left ? dir : "";
        }

        // ---------- RetroArch cores ----------

        static Dictionary<string, string> coreList;
        static DateTime coresAt = DateTime.MinValue;
        static string CoreUrl(string core) { return Os.CoreSite + core + Os.Core + ".zip"; }

        /// Every core RetroArch's makers offer, with the checksum of its file.
        static Dictionary<string, string> CoreList()
        {
            lock (gate) if (coreList != null && (DateTime.UtcNow - coresAt).TotalMinutes < 30) return coreList;
            var d = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(Encoding.UTF8.GetString(Downloads.Get(Os.CoreSite + ".index-extended")), @"^\S+ ([0-9a-f]{8}) ([\w\-+.]+)" + Regex.Escape(Os.Core) + @"\.zip\r?$", RegexOptions.Multiline)) d[m.Groups[2].Value] = m.Groups[1].Value;
            if (d.Count == 0) throw new UserError("RetroArch's list of cores couldn't be read. Try again later.");
            lock (gate) { coreList = d; coresAt = DateTime.UtcNow; }
            return d;
        }

        static string CoresDir()
        {
            string exe; lock (App.Gate) App.Data.emus.TryGetValue("retroarch", out exe);
            if (exe == null || !File.Exists(exe)) throw new UserError("Install or connect RetroArch first.");
            return Os.RaCores(exe)[0];
        }

        public static object Cores()
        {
            string exe; lock (App.Gate) App.Data.emus.TryGetValue("retroarch", out exe);
            string dir = exe == null ? null : Os.RaCores(exe)[0];
            var have = new HashSet<string>(exe == null ? new string[0] : Os.RaCores(exe).Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*" + Os.Core)).Select(f => Path.GetFileName(f).Replace(Os.Core, "")), StringComparer.OrdinalIgnoreCase);
            // Some games only run in one core, which isn't the usual one for their console.
            string[][] own; lock (App.Gate) own = App.Data.games.Select(g => new[] { g.sys, Shop.Core(g) }).Where(x => x[1] != "").ToArray();
            return new { linked = exe != null && File.Exists(exe), dir = dir ?? "", list = Systems.All.Where(s => s.Cores.Length > 0).Select(s => new { sys = s.Id, name = s.Name, core = s.Cores.FirstOrDefault(have.Contains) ?? "", get = s.Cores[0], only = 0 })
                .Concat(own.GroupBy(x => x[0] + "|" + x[1]).Select(x => new { sys = x.First()[0], name = Systems.Get(x.First()[0]).Name + ", some games", core = have.Contains(x.First()[1]) ? x.First()[1] : "", get = x.First()[1], only = x.Count() })).ToArray() };
        }

        public static void GetCore(string sysId, string which)
        {
            var sys = Systems.Get(sysId ?? "");
            if (sys == null || sys.Cores.Length == 0) throw new UserError("RetroArch has no core for that console.");
            string dir = CoresDir();
            Dictionary<string, string> list;
            try { list = CoreList(); } catch (WebException) { throw new UserError("Couldn't reach RetroArch's list of cores. Check that you're online and try again."); }
            string core = sys.Cores.FirstOrDefault(c => list.ContainsKey(c) && (string.IsNullOrEmpty(which) || c == which));
            if (core == null) throw new UserError("RetroArch's makers don't offer a core for this console right now.");
            if (File.Exists(Path.Combine(dir, core + Os.Core))) throw new UserError("You already have that core.");
            string url = CoreUrl(core); long size = 0;
            try { size = Downloads.SizeOf(url); } catch (WebException) { }
            Downloads.Add(new Job { kind = "core", what = core, title = core.Replace('_', ' ') + " core for " + sys.Name, sys = sys.Id, url = url, file = core + Os.Core + ".zip", page = "https://docs.libretro.com/library/", hash = "crc32:" + list[core], size = size, to = dir });
        }

        static void FinishCore(Job j, string staging)
        {
            string name = j.what + Os.Core, from = Path.Combine(staging, name), dir = CoresDir(), to = Path.Combine(dir, name);
            if (!File.Exists(from) || !Downloads.Runs(from)) throw new BadFile("The download doesn't contain the core, so nothing was installed.");
            if (j.hash.StartsWith("crc32:"))
            {
                if (Downloads.Crc32(File.ReadAllBytes(from)) != j.hash.Substring(6)) throw new BadFile("The core doesn't match the checksum its makers published, so it was thrown away. Press Retry to get it again.");
                j.proven = 1;
            }
            if (File.Exists(to)) { j.note = "You already had this core"; j.where = to; return; } // never replaced
            Move(from, to);
            var i = Mine("retroarch");
            if (i != null && Os.Under(to, Path.GetFullPath(i.dir))) File.AppendAllText(ListOf("retroarch"), Line(to, to.Substring(Os.In(Path.GetFullPath(i.dir)).Length)) + "\r\n", Encoding.UTF8);
            Emulators.Forget();
            j.where = to; j.note = "Ready to play " + (Systems.Get(j.sys) == null ? "" : Systems.Get(j.sys).Name + " games");
        }
    }

    public static partial class App
    {
        static object CenterApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "center": return Center.State();
                case "centercheck": Center.Check(true); return Center.State();
                case "emuplan": return Center.Plan(Str(a, "id"));
                case "emuget": Center.Get(Str(a, "id")); return State();
                case "emuremove":
                    {
                        string left = Center.Remove(Str(a, "id"), Str(a, "saves") == "True");
                        return new { left };
                    }
                case "cores": return Center.Cores();
                case "coreget": Center.GetCore(Str(a, "sys"), Str(a, "core")); return State();
                case "setplace":
                    {
                        string what = Str(a, "what") == "games" ? "games" : "emulators";
                        string dir = Str(a, "path") ?? PickFolder(what == "games" ? "Choose where downloaded games go" : "Choose where emulators are installed", true);
                        if (dir == null) return new { place = Center.Place(what) };
                        if (!Path.IsPathRooted(dir)) throw new UserError("Choose a folder on this PC.");
                        dir = Path.GetFullPath(dir);
#if LINUX
                        if (dir == "/" || new[] { "/usr", "/etc", "/bin", "/lib", "/boot", "/dev", "/proc", "/sys", "/tmp" }.Any(w => Os.Under(Os.In(dir), w))) throw new UserError("That place belongs to the system. Choose an ordinary folder, such as one in your own files.");
#else
                        string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), pf = Environment.GetEnvironmentVariable("ProgramW6432") ?? "?", pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "?";
                        if (dir == Path.GetPathRoot(dir) || new[] { win, pf, pf86 }.Any(w => (dir + "\\").StartsWith(w + "\\", StringComparison.OrdinalIgnoreCase))) throw new UserError("Windows guards that place. Choose an ordinary folder, such as one in your own files.");
#endif
                        try { Directory.CreateDirectory(dir); } catch (Exception e) { if (e is IOException || e is UnauthorizedAccessException) throw new UserError("That folder can't be used. Choose another."); throw; }
                        if (!CanWrite(dir)) throw new UserError(Os.Name + " won't let me write to that folder. Choose another.");
                        lock (Gate) if (what == "games") Data.gamePlace = dir; else Data.emuPlace = dir;
                        Save();
                        return new { place = dir };
                    }

                // ----- downloads -----
                case "downloads": return Downloads.List();
                case "dlpause": Downloads.Pause(Str(a, "id")); return Downloads.List();
                case "dlresume": Downloads.Resume(Str(a, "id")); return Downloads.List();
                case "dlcancel": Downloads.Cancel(Str(a, "id")); return Downloads.List();
                case "dlclear": Downloads.Clear(Str(a, "id")); return Downloads.List();
                case "dlopen":
                    {
                        string f = Downloads.Where(Str(a, "id"));
                        if (f == "" || !File.Exists(f)) throw new UserError("The file has been moved or deleted.");
                        if (!quiet) Os.Show(f);
                        return Ok;
                    }
#if TEST
                case "testjob":
                    Downloads.Add(new Job { kind = Str(a, "kind"), what = Str(a, "what"), title = Str(a, "title") ?? "Test", url = Str(a, "url"), file = Str(a, "file") ?? "", hash = Str(a, "hash") ?? "", sys = Str(a, "sys") ?? "", version = Str(a, "version") ?? "1.0", to = Str(a, "to") ?? Center.Place(Str(a, "kind") == "game" ? "games" : "emulators"), size = long.Parse(Str(a, "size") ?? "0") });
                    return Ok;
#endif
            }
            return null;
        }
    }
}

// New versions of Hex's Library itself: finding out about them, checking what arrives, and putting it in place without touching anything else.
//
// How an update goes, and why it can't leave a broken program behind:
//   1. The list of releases is asked from the project's own page on GitHub, over HTTPS, once a day at most.
//   2. The file is downloaded into the data folder and has to match the size and SHA-256 that GitHub published for it.
//   3. It is scanned, unpacked, and started once with --version: it has to run on this computer and be the version it claims.
//   4. The saved library is copied to library-before-update.json. The program file, and only that, changes places with the new one.
//   5. This program lets go of the library, starts the new one and waits for a sign that it is up. Without one it puts itself back.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    /// A release that is newer than this one.
    public class Newer { public string version = "", name = "", at = "", notes = "", page = "", url = "", hash = ""; public long size; }

    /// A version number that can be compared: major, minor, patch, and which beta it is.
    public class Ver : IComparable<Ver>
    {
        public int major, minor, patch, beta; // beta 0 is the finished version, which comes after all of its betas
        /// Reads "3.1", "v4.0.2" or "v4.0-linux-beta2". Null for anything else, so that an odd name is never taken for an update.
        public static Ver Read(string s)
        {
            var m = Regex.Match(s ?? "", @"^v?(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?(?:-linux)?(?:-beta\.?(\d{1,4}))?\z", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            Func<int, int> n = i => m.Groups[i].Success ? int.Parse(m.Groups[i].Value) : 0;
            return new Ver { major = n(1), minor = n(2), patch = n(3), beta = n(4) };
        }
        public int CompareTo(Ver o)
        {
            int c = major.CompareTo(o.major);
            if (c == 0) c = minor.CompareTo(o.minor);
            if (c == 0) c = patch.CompareTo(o.patch);
            return c != 0 ? c : (beta == 0 ? int.MaxValue : beta).CompareTo(o.beta == 0 ? int.MaxValue : o.beta);
        }
        public override string ToString() { return major + "." + minor + (patch > 0 ? "." + patch : "") + (beta > 0 ? "-beta" + beta : ""); }
    }

    public static class Updates
    {
        const string Home = "https://github.com/Hexistic/Hexs-Library", Api = "https://api.github.com/repos/Hexistic/Hexs-Library/releases?per_page=30";
        static readonly TimeSpan Often = TimeSpan.FromHours(20), Again = TimeSpan.FromMinutes(50); // between checks, and after one that failed

        static readonly object gate = new object();
        static string state = "idle";   // idle, checking, downloading, verifying, waiting, installing or restarting
        static string error = "", trouble = "", just = "", elsewhere = ""; // error: of an update; trouble: of a check; just: the version before this one, right after an update
        static bool later;
        static volatile bool stop;
        static long got;
        static DateTime tried = DateTime.MinValue;
        static System.Threading.Timer clock;

        public static readonly Ver Now = Mine();
        static Ver Mine() { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Ver { major = v.Major, minor = v.Minor, patch = Math.Max(0, v.Build), beta = Os.Beta }; }

        static string Feed
        {
            get
            {
#if TEST
                string t = Environment.GetEnvironmentVariable("HEX_UPDATES"); if (!string.IsNullOrEmpty(t)) return t;
#endif
                return Api;
            }
        }
        /// Only addresses that belong to this project's own releases are ever used.
        static bool Ours(string url)
        {
#if TEST
            if ((url ?? "").StartsWith("http://localhost:")) return true;
#endif
            return (url ?? "").StartsWith(Home + "/releases/", StringComparison.OrdinalIgnoreCase) && !url.Contains("..");
        }

        static string Dir { get { return Path.Combine(App.DataDir, "update"); } }
        static string Sign { get { return Path.Combine(App.DataDir, "update-ok"); } }

        // ---------- what the window shows ----------

        static Newer Latest { get { var n = App.Data.newer; var v = n == null ? null : Ver.Read(n.version); return v != null && v.CompareTo(Now) > 0 ? n : null; } }

        /// Why this copy can't replace itself, or "" when it can.
        static string Cannot()
        {
            string me = Os.Self;
            if (me == "") return "This copy wasn't started from the official download, so it can't replace itself.";
            if (!App.CanWrite(Path.GetDirectoryName(me))) return Os.Name + " doesn't let the library change files in the folder it is in. Download the new version and replace it by hand, or move the library to a folder of your own.";
            return "";
        }
        static string cannot;

        public static object State(bool all)
        {
            var n = Latest;
            lock (gate) return new
            {
                now = Now.ToString(), state, error, trouble, just, later, elsewhere, auto = App.Data.upAuto, at = App.Data.upAt, cannot = cannot ?? (cannot = Cannot()), page = Home + "/releases",
                got = all ? got : 0,
                latest = n == null ? null : new { n.version, n.name, n.at, n.notes, n.page, n.size, safe = n.hash != "" }
            };
        }
        static void Set(string s, string e = "") { lock (gate) { state = s; error = e; } }
        public static bool Working { get { lock (gate) return state != "idle" && state != "checking"; } }

        // ---------- checking ----------

        public static void Begin()
        {
            Settle();
            clock = new System.Threading.Timer(_ =>
            {
                try
                {
                    if (!App.Data.upAuto || Working) return;
                    DateTime at;
                    if (DateTime.TryParse(App.Data.upAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out at) && DateTime.UtcNow - at < Often && at <= DateTime.UtcNow) return;
                    if (DateTime.UtcNow - tried < Again) return;
                    Check();
                }
                catch (Exception e) { App.Log(e); }
            }, null, 6000, 60 * 60 * 1000);
        }

        public static void Check()
        {
            lock (gate) { if (state != "idle") return; state = "checking"; trouble = ""; error = ""; tried = DateTime.UtcNow; }
            string bad = "";
            try
            {
                string text = Encoding.UTF8.GetString(Downloads.Get(Feed, 4 << 20));
                string other; var found = Pick(text, out other);
                lock (App.Gate) { App.Data.newer = found; App.Data.upAt = DateTime.UtcNow.ToString("o"); }
                lock (gate) { later = false; elsewhere = other; }
                App.Save();
            }
            catch (WebException e) { bad = Reason(e); }
            catch (UserError e) { bad = e.Message; }
            catch (IOException) { bad = "The connection was lost while checking. Try again in a moment."; }
            catch (ArgumentException) { bad = Odd; }
            catch (InvalidOperationException) { bad = Odd; }
            catch (InvalidCastException) { bad = Odd; }
            finally { lock (gate) { state = "idle"; trouble = bad; } }
        }
        const string Odd = "GitHub's answer couldn't be read. Try again later, or look at the download page.";
        static string Reason(WebException e, bool file = false)
        {
            var r = e.Response as HttpWebResponse;
            int code = r == null ? 0 : (int)r.StatusCode;
            if (r != null) r.Close();
            if (code == 403 || code == 429) return "GitHub is turning questions from your connection away right now. Try again in an hour.";
            if (code == 404 && file) return "The file of the new version isn't there any more. Check for updates again.";
            if (code == 404) return "The official page has no list of versions right now. Try again later.";
            if (code >= 500 || e.Status == WebExceptionStatus.Timeout) return "GitHub isn't answering right now. Try again later.";
            if (code == 0) return "Couldn't get online. Check your internet connection, then try again.";
            return "GitHub answered with an error (" + code + "). Try again later.";
        }

        static string Text(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }
        static bool Yes(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is bool && (bool)v; }

        /// The newest release with a file for this system, when it is newer than this one. other: a newer one that has no file for it.
        public static Newer Pick(string json, out string other)
        {
            var list = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json) as object[];
            if (list == null) throw new ArgumentException("not a list");
            Newer best = null; Ver top = Now, any = Now;
            foreach (var r in list.OfType<Dictionary<string, object>>())
            {
                var v = Ver.Read(Text(r, "tag_name"));
                if (v == null || Yes(r, "draft")) continue;
                if ((Yes(r, "prerelease") || v.beta > 0) && Os.Beta == 0) continue; // unfinished versions are only for those who have one
                object l; r.TryGetValue("assets", out l);
                var file = l as IEnumerable == null ? null : ((IEnumerable)l).OfType<Dictionary<string, object>>().FirstOrDefault(a => Os.Release.IsMatch(Text(a, "name")) && Text(a, "state") != "starter" && Ours(Text(a, "browser_download_url")));
                if (file == null) { if (!Yes(r, "prerelease") && v.CompareTo(any) > 0) any = v; continue; }
                if (v.CompareTo(top) <= 0) continue;
                long size; long.TryParse(Text(file, "size"), out size);
                string hash = Text(file, "digest"), page = Text(r, "html_url"), notes = Text(r, "body");
                top = v;
                best = new Newer
                {
                    version = v.ToString(), name = Text(r, "name"), at = Text(r, "published_at"), page = Ours(page) ? page : Home + "/releases", url = Text(file, "browser_download_url"), size = size,
                    notes = notes.Length > 20000 ? notes.Substring(0, 20000) : notes, hash = Regex.IsMatch(hash, @"^sha256:[0-9a-fA-F]{64}\z") ? hash.ToLowerInvariant() : ""
                };
            }
            other = any.CompareTo(top) > 0 ? any.ToString() : "";
            return best;
        }

        public static void Later() { lock (gate) { later = true; if (state == "idle") error = ""; } }
        public static void Seen() { lock (gate) just = ""; }
        public static string Page { get { var n = Latest; return n == null ? Home + "/releases" : n.page; } }

        // ---------- updating ----------

        public static void Start()
        {
            var n = Latest;
            if (n == null) throw new UserError("You already have the newest version.");
            if (n.hash == "") throw new UserError("GitHub hasn't published a checksum for this version, so it can't be checked and won't be installed from here. You can get it from the official page.");
            cannot = Cannot();
            if (cannot != "") throw new UserError(cannot);
            Quiet();
            lock (gate) { if (state != "idle") throw new UserError(state == "checking" ? "Still checking for updates. Try again in a moment." : "The update is already under way."); state = "downloading"; error = ""; later = false; stop = false; got = 0; }
            new Thread(() => Run(n)) { IsBackground = true }.Start();
        }
        public static void Cancel()
        {
            lock (gate) { if (state != "downloading" && state != "verifying" && state != "waiting") throw new UserError("It is being put in place already, so it can't be stopped any more."); }
            stop = true;
        }
        static void Quiet() { if (Play.Running > 0) throw new UserError("Close the game that is running first, so that its play time is saved."); }
        class Stopped : Exception { }
        static void Stop() { if (stop) throw new Stopped(); }

        static void Run(Newer n)
        {
            string part = Path.Combine(Dir, "new.part"), staging = Path.Combine(Dir, "files"), put = "";
            try
            {
                Clear(Dir);
                Directory.CreateDirectory(Dir);
                Downloads.Pull(n.url, part, n.size, () => stop, x => { lock (gate) got = x; });
                Stop();

                Set("verifying");
                if (Downloads.Print(part) != n.hash.Substring(7)) throw new UserError("The file that arrived doesn't match the checksum GitHub published for it, so it was thrown away. Nothing was changed. Try again.");
                Downloads.Scan(part); // throws when something is found
                Stop();
                Downloads.Unpack(part, staging);
                string exe = Program(staging);
                Os.Ready(exe);
                string said = Os.Ask(exe, "--version");
                if (said != n.version) throw new UserError(said == "" ? "The new version doesn't start on this computer, so it wasn't installed. You still have the version you had. Its page may say what it needs." : "The download says it is version " + (said.Length > 20 ? said.Substring(0, 20) : said) + " rather than " + n.version + ", so it wasn't installed.");

                // Work that is under way is allowed to finish, so that no picture or file is cut off halfway.
                Set("waiting");
                for (int i = 0; App.Busy != ""; i++) { Stop(); if (i > 600) throw new UserError("The library is still busy: " + App.Busy + ". Try the update again when that is done."); Thread.Sleep(500); }
                Stop();
                Quiet();

                Set("installing");
                lock (App.Gate) App.Data.upFrom = Now.ToString();
                App.Save();
                string saved = Path.Combine(App.DataDir, "library.json");
                if (File.Exists(saved)) File.Copy(saved, Path.Combine(App.DataDir, "library-before-update.json"), true);
                put = Os.Self;
                Swap(exe, put);
                Papers(staging, Path.GetDirectoryName(put));
                Set("restarting");
                Thread.Sleep(1200); // the window hears about it before the line goes quiet
                App.Leave(put);
            }
            catch (Exception e)
            {
                bool plain = e is UserError;
                if (!plain && !(e is Stopped)) App.Log(e);
                lock (App.Gate) App.Data.upFrom = "";
                int c = e.HResult & 0xFFFF;
                Set("idle", e is Stopped ? "" : plain ? e.Message : e is WebException ? Reason((WebException)e, true) + " Nothing was changed."
                    : e is UnauthorizedAccessException ? Os.Name + " didn't let the library replace its own file, so nothing was changed. You can get the new version from the official page."
                    : e is IOException && (c == 112 || c == 39 || c == 28) ? "There isn't enough room on the disk for the update. Nothing was changed." : "The update couldn't be finished, and you still have the version you had. " + e.Message);
                Clear(Dir);
            }
        }

        static void Clear(string dir) { try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        static bool Drop(string file) { try { File.Delete(file); return true; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }

        static string Program(string staging)
        {
            var l = Directory.GetFiles(staging, "*", SearchOption.AllDirectories).Where(f => f.EndsWith(Os.Ending, StringComparison.OrdinalIgnoreCase)).ToList();
            if (l.Count != 1 || !Downloads.Runs(l[0])) throw new UserError("The download doesn't hold the program it should, so nothing was installed.");
            return l[0];
        }

        /// The new program goes next to the old one first, so that changing places is a matter of names and can't stop halfway through a copy.
        static void Swap(string from, string me)
        {
            string fresh = me + ".new", old = me + ".old";
            if (File.Exists(old) && !Drop(old)) throw new UserError("Another window of the library is still open from before. Close it, then try again.");
            try
            {
                File.Copy(from, fresh, true);
                if (Downloads.Print(fresh) != Downloads.Print(from)) throw new IOException("The copy of the new version is damaged.");
                Os.Ready(fresh);
                Os.Replace(fresh, me, old);
            }
            catch (Exception) { if (!File.Exists(me) && File.Exists(old)) File.Move(old, me); Drop(fresh); throw; }
        }

        /// The texts that came with the program are renewed too, but only where they still are ours, and only once the new version runs.
        static readonly Dictionary<string, byte[]> papers = new Dictionary<string, byte[]>();
        static void Papers(string staging, string dir)
        {
            papers.Clear();
            foreach (var name in new[] { "README.txt", "LICENSES.txt" })
                try
                {
                    string from = Path.Combine(staging, name), to = Path.Combine(dir, name);
                    if (File.Exists(from) && File.Exists(to) && File.ReadAllText(to).IndexOf("Hex's Library", StringComparison.OrdinalIgnoreCase) >= 0) papers[to] = File.ReadAllBytes(from);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
        }

        // ---------- handing over ----------

        /// Runs in the old program after it has let go of the library: starts the new one, and puts things back if that doesn't come up.
        public static void HandOver(string me, string args)
        {
            Drop(Sign);
            bool up = false;
            Process p = null;
            try
            {
                p = Os.Launch(me, args);
                for (int i = 0; i < 300 && !up; i++)
                {
                    Thread.Sleep(200);
                    up = File.Exists(Sign);
                    if (!up && p.HasExited) { Thread.Sleep(300); up = File.Exists(Sign); break; }
                }
            }
            catch (Exception e) { App.Log(e); }
            if (up)
            {
                Drop(Sign);
                foreach (var p2 in papers) try { File.WriteAllBytes(p2.Key, p2.Value); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                return;
            }
            try { if (p != null && !p.HasExited) { p.Kill(); p.WaitForExit(5000); } } catch (Exception e) { App.Log(e); }
            string bad = me + ".bad", old = me + ".old";
            try
            {
                Drop(bad);
                if (File.Exists(old)) { if (File.Exists(me)) File.Move(me, bad); File.Move(old, me); }
                Os.Launch(me, args + " --put-back");
            }
            catch (Exception e) { App.Log(e); }
        }

        /// Tells the program that started this one that everything is up. Called once the library is loaded and the window can connect.
        public static void Up(bool putBack)
        {
            File.WriteAllText(Sign, Now.ToString());
            if (putBack) lock (gate) error = "The new version didn't start properly, so the one you had was put back. Nothing in your library was lost.";
        }

        /// Tidies up after an update, and notices that there was one.
        static void Settle()
        {
            string from = App.Data.upFrom, me = Os.Self;
            if (from != "")
            {
                var was = Ver.Read(from);
                if (was != null && was.CompareTo(Now) < 0) lock (gate) just = from;
                lock (App.Gate) { App.Data.upFrom = ""; if (Latest == null) App.Data.newer = null; }
                App.Save();
            }
            Clear(Dir);
            if (me == "") return;
            new Thread(() =>
            {
                // The old program needs a moment to close before its file can go.
                foreach (var f in new[] { me + ".new", me + ".old", me + ".bad" })
                    for (int i = 0; i < 40 && File.Exists(f) && !Drop(f); i++) Thread.Sleep(1500);
            }) { IsBackground = true }.Start();
        }
    }
}

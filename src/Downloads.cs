// Downloads: a queue that survives restarts, and the checks every file has to pass before it is used.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    /// One file being fetched, and what happens to it afterwards.
    public class Job
    {
        public string id, kind, what, title, url;  // kind: "emulator", "core" or "game"; what: which one
        public string file = "", page = "", hash = "", etag = "", version = "", released = "", sys = "", license = "", to = "";
        public string state = "waiting";           // waiting, active, paused, working, done or failed
        public string note = "", error = "";
        public string scan = "";                   // "clean" once Microsoft Defender has looked at it
        public string at = "", doneAt = "", where = "", game = "";
        public long size, got;
        public int proven;                         // 1 when the source published a checksum and it matched
    }

    /// The file itself is no good, so it is thrown away and a retry fetches it afresh.
    public class BadFile : UserError { public BadFile(string m) : base(m) { } }

    public static class Downloads
    {
        class Live { public volatile bool stop; public bool drop; public HttpWebRequest req; public double speed; public Thread thread; }
        class Stopped : Exception { }

        const int AtOnce = 3, FromOne = 2;       // no more than two from the same place, so that a slow one never holds up the rest
        const long Largest = 4L << 30;
        public const string Agent = "HexsLibrary/3.2";

        static readonly object gate = new object(); // never take App.Gate while holding this
        static List<Job> jobs = new List<Job>();
        static readonly Dictionary<string, Live> live = new Dictionary<string, Live>();
        static int v = 1;

        static string Dir { get { return Path.Combine(App.DataDir, "downloads"); } }
        static string File_ { get { return Path.Combine(App.DataDir, "downloads.json"); } }
        static string Part(Job j) { return Path.Combine(Dir, j.id + ".part"); }
        static string Staging(Job j) { return Path.Combine(Dir, j.id); }

        public static bool Busy { get { lock (gate) return live.Count > 0 || jobs.Any(j => j.state == "waiting"); } }

        // ---------- the list ----------

        public static void Begin()
        {
            Directory.CreateDirectory(Dir);
            lock (gate)
            {
                foreach (var f in new[] { File_, File_ + ".bak" })
                {
                    if (!File.Exists(f)) continue;
                    try { jobs = (new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<Job>>(File.ReadAllText(f, Encoding.UTF8)) ?? new List<Job>()).Where(j => j != null && Regex.IsMatch(j.id ?? "", @"^[0-9a-f]{16}\z") && j.url != null).ToList(); break; }
                    catch (Exception) { }
                }
                foreach (var j in jobs)
                {
                    if (j.state == "active" || j.state == "working") { j.state = "waiting"; j.note = ""; } // cut off by a restart: carry on
                    if (j.state != "done") j.got = File.Exists(Part(j)) ? new FileInfo(Part(j)).Length : 0;
                }
                foreach (var f in Directory.GetFiles(Dir, "*.part").Where(f => !jobs.Any(j => j.state != "done" && Part(j).Equals(f, StringComparison.OrdinalIgnoreCase)))) Quietly(() => File.Delete(f));
                foreach (var d in Directory.GetDirectories(Dir)) Quietly(() => Directory.Delete(d, true)); // half-unpacked files from last time
            }
            Pump();
        }

        static void Quietly(Action a) { try { a(); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

        static void Save()
        {
            lock (gate)
            {
                if (resting) return;
                try
                {
                    string tmp = File_ + ".tmp";
                    File.WriteAllText(tmp, new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(jobs), Encoding.UTF8);
                    if (File.Exists(File_)) File.Replace(tmp, File_, File_ + ".bak"); else File.Move(tmp, File_);
                }
                catch (IOException) { } // the next change tries again
                catch (UnauthorizedAccessException) { }
            }
        }

        static void Set(Job j, string state, string note = "", string error = "")
        {
            lock (gate) { j.state = state; j.note = note; j.error = error; if (state == "done") j.doneAt = DateTime.UtcNow.ToString("o"); v++; }
            Save();
        }

        /// Only counts, so the window's regular question doesn't change with every byte.
        public static object Summary()
        {
            lock (gate) return new { v, active = jobs.Count(j => j.state == "active" || j.state == "working"), waiting = jobs.Count(j => j.state == "waiting"), paused = jobs.Count(j => j.state == "paused"), failed = jobs.Count(j => j.state == "failed") };
        }

        public static object List()
        {
            lock (gate) return new
            {
                v,
                list = jobs.AsEnumerable().Reverse().Select(j =>
                {
                    Live l;
                    double speed = live.TryGetValue(j.id, out l) && j.state == "active" ? l.speed : 0;
                    return new { j.id, j.kind, j.what, j.title, j.file, j.page, j.version, j.sys, j.license, j.state, j.note, j.error, j.scan, j.at, j.doneAt, j.where, j.game, j.size, j.got, j.proven, host = Host(j.url), speed = Math.Round(speed), left = speed > 1 && j.size > 0 ? Math.Ceiling((j.size - j.got) / speed) : -1 };
                }).ToArray()
            };
        }
        static string Host(string url) { Uri u; return Uri.TryCreate(url, UriKind.Absolute, out u) ? u.Host : ""; }

        /// Lines a file up. The same thing is never fetched twice at once.
        public static void Add(Job j)
        {
            Allowed(new Uri(j.url));
            lock (gate)
            {
                if (jobs.Any(x => x.kind == j.kind && x.what == j.what && x.state != "done" && x.state != "failed")) throw new UserError(j.title + " is already in your downloads.");
                foreach (var old in jobs.Where(x => x.kind == j.kind && x.what == j.what && x.state == "failed").ToList()) { Quietly(() => File.Delete(Part(old))); jobs.Remove(old); }
                j.id = Guid.NewGuid().ToString("N").Substring(0, 16);
                j.at = DateTime.UtcNow.ToString("o");
                jobs.Add(j);
                while (jobs.Count(x => x.state == "done") > 200) jobs.Remove(jobs.First(x => x.state == "done"));
                v++;
            }
            Save();
            Pump();
        }

        static Job Find(string id)
        {
            var j = jobs.FirstOrDefault(x => x.id == id);
            if (j == null) throw new UserError("That download is no longer in the list.");
            return j;
        }

        public static void Pause(string id)
        {
            lock (gate)
            {
                var j = Find(id);
                if (j.state == "working") throw new UserError("It has finished downloading and is being put in place.");
                if (j.state != "active" && j.state != "waiting") return;
                j.state = "paused"; j.note = ""; v++;
                Halt(id);
            }
            Save();
            Pump();
        }

        static void Halt(string id)
        {
            Live l;
            if (!live.TryGetValue(id, out l)) return;
            l.stop = true;
            if (l.req != null) l.req.Abort();
        }

        public static void Resume(string id)
        {
            Job j; bool failed;
            lock (gate) { j = Find(id); failed = j.state == "failed"; if (!failed && j.state != "paused") return; }
            if (failed) try { Center.Renew(j); } catch (WebException) { } // the source may have a newer file by now; without an answer the old address is tried
            lock (gate) { if (j.state != "failed" && j.state != "paused") return; j.state = "waiting"; j.error = j.note = ""; v++; }
            Save();
            Pump();
        }

        public static void Cancel(string id)
        {
            lock (gate)
            {
                var j = Find(id);
                if (j.state == "working") throw new UserError("It has finished downloading and is being put in place.");
                if (j.state == "done") return;
                jobs.Remove(j); v++;
                Live l;
                if (live.TryGetValue(id, out l)) { l.drop = true; Halt(id); } else Quietly(() => File.Delete(Part(j)));
            }
            Save();
            Pump();
        }

        /// Takes finished ones off the list. What they put on the PC stays.
        public static void Clear(string id)
        {
            lock (gate) { jobs.RemoveAll(j => j.state == "done" && (id == null || j.id == id)); v++; }
            Save();
        }

        public static string Where(string id) { lock (gate) return Find(id).where; }
        public static bool Has(string kind, string what) { lock (gate) return jobs.Any(j => j.kind == kind && j.what == what && j.state != "done" && j.state != "failed"); }

        // ---------- fetching ----------

        static string Host(Job j) { Uri u; return Uri.TryCreate(j.url, UriKind.Absolute, out u) ? u.Host : ""; }
        static void Pump()
        {
            lock (gate)
                while (live.Count < AtOnce && !resting)
                {
                    var from = jobs.Where(x => live.ContainsKey(x.id)).Select(Host).ToList();
                    var j = jobs.FirstOrDefault(x => x.state == "waiting" && !live.ContainsKey(x.id) && from.Count(h => h == Host(x)) < FromOne);
                    if (j == null) return;
                    var l = live[j.id] = new Live();
                    j.state = "active"; j.note = ""; v++;
                    l.thread = new Thread(() => Run(j, l)) { IsBackground = true };
                    l.thread.Start();
                }
        }

        static void Run(Job j, Live l)
        {
            try
            {
                if (!(j.size > 0 && File.Exists(Part(j)) && new FileInfo(Part(j)).Length == j.size)) Fetch(j, l);
                lock (gate) { if (l.stop) throw new Stopped(); j.state = "working"; v++; }
                Set(j, "working", "Checking the file");
                Check(j);
                Set(j, "working", "Scanning for viruses");
                j.scan = Scan(Part(j)) ? "clean" : "";
                Set(j, "working", j.kind == "game" ? "Adding it to your library" : "Installing");
                if (j.kind == "game") Shop.Finish(j, Part(j), Staging(j)); else Center.Finish(j, Part(j), Staging(j));
                Quietly(() => File.Delete(Part(j)));
                j.got = j.size;
                Set(j, "done", j.note == "Installing" || j.note == "Adding it to your library" ? "" : j.note);
            }
            catch (Stopped) { }
            catch (Exception e)
            {
                if (!l.stop)
                {
                    bool plain = e is UserError;
                    if (e is BadFile) Quietly(() => { File.Delete(Part(j)); j.got = 0; });
                    if (!plain) App.Log(e);
                    Set(j, "failed", "", plain ? e.Message : Full(e) ? "There isn't enough room on the disk. Free some up, then press Retry." : e is UnauthorizedAccessException ? Os.Name + " wouldn't let me write to " + j.to + ". Choose another folder." : "Something went wrong: " + e.Message);
                }
            }
            finally
            {
                Quietly(() => { if (Directory.Exists(Staging(j))) Directory.Delete(Staging(j), true); });
                lock (gate) { live.Remove(j.id); if (l.drop) Quietly(() => File.Delete(Part(j))); v++; }
                Save();
                Pump();
            }
        }

        static bool Full(Exception e) { int c = e.HResult & 0xFFFF; return e is IOException && (c == 112 || c == 39 || Os.Id == "linux" && c == 28); }

        // The only places files are fetched from. Every hop of a redirect has to be one of these, over HTTPS.
        static readonly Regex Hosts = new Regex(@"^(github\.com|api\.github\.com|(release-assets|objects|raw|user-images|private-user-images)\.githubusercontent\.com|dolphin-emu\.org|dl\.dolphin-emu\.org|buildbot\.libretro\.com|hh3\.gbdev\.io|([\w\-]+\.)*archive\.org|hbb1\.oscwii\.org|wiiu\.cdn\.fortheusers\.org|www\.mamedev\.org|downloads\.scummvm\.org)\z", RegexOptions.IgnoreCase);
        // Lists and pictures also come from these. Nothing from them is ever kept as a game or a program.
        static readonly Regex Shown = new Regex(@"^(db\.universal-team\.net|pspdev\.github\.io|itch\.io|img\.itch\.zone|www\.scummvm\.org|github-production-user-asset-[\w\-]+\.s3\.amazonaws\.com)\z", RegexOptions.IgnoreCase);
        /// Whether a file may be fetched from this address.
        public static bool May(string url) { Uri u; return Uri.TryCreate(url, UriKind.Absolute, out u) && u.Scheme == "https" && Hosts.IsMatch(u.Host); }
        static void Allowed(Uri u, bool look = false)
        {
#if TEST
            if (u.Host == "localhost") return;
#endif
            if (u.Scheme != "https") throw new UserError("That address isn't secure, so nothing was downloaded.");
            if (!Hosts.IsMatch(u.Host) && !(look && Shown.IsMatch(u.Host))) throw new UserError("The download was sent on to " + u.Host + ", which isn't one of the official sources, so it was stopped.");
        }

        /// Opens an address, following redirects one at a time so each can be checked.
        static HttpWebResponse Open(string url, Action<HttpWebRequest> prepare, bool look = false)
        {
            var u = new Uri(url);
            for (int hop = 0; hop < 6; hop++)
            {
                Allowed(u, look);
                var r = (HttpWebRequest)WebRequest.Create(u);
                r.UserAgent = Agent; r.Timeout = 25000; r.ReadWriteTimeout = 25000; r.AllowAutoRedirect = false; r.KeepAlive = true;
                if (prepare != null) prepare(r);
                var res = (HttpWebResponse)r.GetResponse();
                int c = (int)res.StatusCode;
                if (c < 300 || c >= 400) return res;
                string to = res.Headers["Location"];
                res.Close();
                if (string.IsNullOrEmpty(to)) break;
                u = new Uri(u, to);
            }
            throw new UserError("The source kept sending the download elsewhere, so it was stopped.");
        }

        /// A small file or page, from the official sources only.
        public static byte[] Get(string url, int most = 8 << 20) { return Take(url, most, false); }
        /// A list or a picture, which may also come from the places that are only looked at.
        public static byte[] Read(string url, int most = 8 << 20) { return Take(url, most, true); }
        static byte[] Take(string url, int most, bool look)
        {
            using (var res = Open(url, r => { r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; if (r.RequestUri.Host == "api.github.com") r.Accept = "application/vnd.github+json"; }, look))
            using (var s = res.GetResponseStream())
            using (var m = new MemoryStream())
            {
                var b = new byte[65536]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > most) throw new UserError("The source sent far more than expected."); }
                return m.ToArray();
            }
        }

        /// Fetches one file of a known size, carrying on after a lost connection. What arrives still has to be checked.
        public static void Pull(string url, string file, long size, Func<bool> stop, Action<long> tell)
        {
            if (size <= 0 || size > Largest) throw new UserError("The source doesn't say how big the file is, so it wasn't downloaded.");
            if (Room(Os.Disk(Path.GetFullPath(file))) < size * 5 + (50L << 20)) throw new UserError("There isn't enough room on the disk for the update. Nothing was changed.");
            for (int tries = 0; ; )
            {
                long have = File.Exists(file) ? new FileInfo(file).Length : 0, before = have;
                try
                {
                    using (var res = Open(url, r => { if (have > 0) r.AddRange(have); }))
                    {
                        if (res.StatusCode != HttpStatusCode.PartialContent) have = 0; else Total(res.Headers["Content-Range"], have);
                        using (var from = res.GetResponseStream())
                        using (var f = new FileStream(file, have > 0 ? FileMode.Open : FileMode.Create, FileAccess.Write))
                        {
                            f.Position = have;
                            var b = new byte[65536]; int n;
                            while ((n = from.Read(b, 0, b.Length)) > 0)
                            {
                                if (stop()) return;
                                f.Write(b, 0, n); have += n; tell(have);
                                if (have > size) throw new UserError("The source sent more than it said it would, so the update was stopped. Nothing was changed.");
                            }
                        }
                    }
                    if (have == size) return;
                }
                catch (WebException e) { var r = e.Response as HttpWebResponse; if (r != null && (int)r.StatusCode != 416 && (int)r.StatusCode < 500 || tries >= 3) throw; if (r != null) { if ((int)r.StatusCode == 416) File.Delete(file); r.Close(); } }
                catch (IOException e) { if (Full(e)) throw; }
                if (stop()) return;
                tries = have > before ? 1 : tries + 1;
                if (tries > 3) throw new UserError("The connection kept breaking off, so the update couldn't be downloaded. Nothing was changed. Try again later.");
                for (int i = 0; i < tries * 15 && !stop(); i++) Thread.Sleep(100);
            }
        }
        /// The SHA-256 of a file.
        public static string Print(string file) { return Sum("sha256", new FileInfo(file)); }
        /// Lets go of everything that is being fetched, just before the program closes for an update. It carries on from there afterwards.
        public static void Rest() { lock (gate) { resting = true; foreach (var id in live.Keys.ToList()) Halt(id); } }
        static bool resting;

        /// How big a file is, without fetching it. 0 when the source doesn't say.
        public static long SizeOf(string url) { using (var res = Open(url, r => r.Method = "HEAD")) return Math.Max(0, res.ContentLength); }

        static void Fetch(Job j, Live l)
        {
            string root = Os.Disk(Path.GetFullPath(Dir));
            if (j.size > 0 && Room(root) < j.size * 3 + (200L << 20)) throw new UserError("There isn't enough room on " + root + " for this. Free some up, then press Retry.");
            for (int tries = 0; ; )
            {
                long before = File.Exists(Part(j)) ? new FileInfo(Part(j)).Length : 0;
                try { Once(j, l); return; }
                catch (WebException e)
                {
                    if (l.stop) throw new Stopped();
                    var r = e.Response as HttpWebResponse;
                    int code = r == null ? 0 : (int)r.StatusCode;
                    if (r != null) r.Close();
                    if (code == 416) { File.Delete(Part(j)); j.etag = ""; }
                    else if (code == 404 || code == 410) throw new UserError("The source no longer has this file. Look at its page for a newer one.");
                    else if (code == 403 || code == 429) throw new UserError("The source is turning downloads away right now. Wait a while, then press Retry.");
                }
                catch (IOException e) { if (l.stop) throw new Stopped(); if (Full(e)) throw; }
                catch (ObjectDisposedException) { if (l.stop) throw new Stopped(); }
                long after = File.Exists(Part(j)) ? new FileInfo(Part(j)).Length : 0;
                tries = after > before ? 1 : tries + 1;
                if (tries > 3) throw new UserError("The connection was lost. What arrived is kept, so Retry carries on from there.");
                lock (gate) { l.speed = 0; j.note = "Connection lost, trying again"; v++; }
                for (int i = 0; i < tries * 20; i++) { if (l.stop) throw new Stopped(); Thread.Sleep(100); }
                lock (gate) { j.note = ""; v++; }
            }
        }
        static long Room(string root) { try { return new DriveInfo(root).AvailableFreeSpace; } catch (ArgumentException) { return long.MaxValue; } catch (IOException) { return long.MaxValue; } } // a network folder doesn't say

        static void Once(Job j, Live l)
        {
            long have = File.Exists(Part(j)) ? new FileInfo(Part(j)).Length : 0;
            // Carrying on is only safe when it can be told that the file at the source is still the same one.
            if (j.etag == "" && !Strong(j.hash) || j.size > 0 && have >= j.size) have = 0;
            using (var res = Open(j.url, r =>
            {
                lock (gate) l.req = r;
                if (l.stop) throw new Stopped();
                if (have <= 0) return;
                r.AddRange(have);
                if (j.etag != "") r.Headers["If-Range"] = j.etag;
            }))
            {
                if (res.StatusCode != HttpStatusCode.PartialContent) have = 0;
                long total = have > 0 ? Total(res.Headers["Content-Range"], have) : res.ContentLength;
                if (total > Largest) throw new UserError("That file is far bigger than it should be, so it wasn't downloaded.");
                if (j.size > 0 && total > 0 && total != j.size)
                {
                    if (Strong(j.hash)) { File.Delete(Part(j)); throw new UserError("The file at the source has changed since you looked. Press Retry to get the new one."); }
                    if (have > 0) { File.Delete(Part(j)); j.etag = ""; throw new IOException("The file at the source has changed."); }
                }
                string tag = res.Headers["ETag"] ?? "";
                lock (gate) { if (total > 0) j.size = total; j.etag = tag.StartsWith("W/") ? "" : tag; j.got = have; v++; }
                Save();
                using (var from = res.GetResponseStream())
                using (var f = new FileStream(Part(j), have > 0 ? FileMode.Open : FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    f.Position = have;
                    var b = new byte[65536];
                    var clock = Stopwatch.StartNew();
                    double tick = 0; long since = 0; int n;
                    while ((n = from.Read(b, 0, b.Length)) > 0)
                    {
                        if (l.stop) throw new Stopped();
                        f.Write(b, 0, n);
                        j.got += n; since += n;
                        if (j.got > Largest || j.size > 0 && j.got > j.size) throw new UserError("The source sent more than it said it would, so the download was stopped.");
                        double now = clock.Elapsed.TotalSeconds;
                        if (now - tick < 0.5) continue;
                        double s = since / (now - tick);
                        l.speed = l.speed == 0 ? s : l.speed * 0.7 + s * 0.3;
                        tick = now; since = 0;
                    }
                }
                if (l.stop) throw new Stopped();
                if (j.size > 0 && j.got < j.size) throw new IOException("The download ended early.");
                if (j.got == 0) throw new IOException("Nothing arrived.");
                if (j.size <= 0) j.size = j.got;
            }
        }
        static long Total(string range, long have)
        {
            var m = Regex.Match(range ?? "", @"^bytes (\d+)-\d+/(\d+)$");
            if (!m.Success || m.Groups[1].Value != have.ToString()) throw new IOException("The source answered with the wrong part of the file.");
            return long.Parse(m.Groups[2].Value);
        }

        // ---------- checking ----------

        /// A checksum of the whole file. "git" is the way GitHub names the files in a project.
        static bool Strong(string hash) { return Regex.IsMatch(hash, "^(sha256|sha1|md5|git):"); }
        static string Sum(string how, FileInfo f)
        {
            using (var h = how == "sha256" ? (HashAlgorithm)SHA256.Create() : how == "md5" ? (HashAlgorithm)MD5.Create() : SHA1.Create())
            using (var s = f.OpenRead())
            {
                if (how == "git") { var top = Encoding.ASCII.GetBytes("blob " + f.Length + "\0"); h.TransformBlock(top, 0, top.Length, null, 0); }
                var b = new byte[65536]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) h.TransformBlock(b, 0, n, null, 0);
                h.TransformFinalBlock(b, 0, 0);
                return BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        static void Check(Job j)
        {
            var f = new FileInfo(Part(j));
            if (f.Length != j.size) { f.Delete(); throw new UserError("The download is incomplete. Press Retry to get it again."); }
            j.proven = 0;
            if (Strong(j.hash))
            {
                var want = j.hash.Split(':');
                if (Sum(want[0], f) != want[1].Trim().ToLowerInvariant()) { f.Delete(); throw new UserError("The file doesn't match the checksum its source published, so it was thrown away. Press Retry to get it again."); }
                j.proven = 1;
            }
            string kind = Kind(Head(f.FullName));
            if (j.kind != "game" && kind != "zip" && kind != "7z" && kind != "appimage") { f.Delete(); throw new UserError("What arrived isn't the archive it should be, so it was thrown away. Press Retry, or look at the official site."); }
        }

        public static byte[] Head(string path, int most = 0x200)
        {
            using (var s = File.OpenRead(path)) { var b = new byte[most]; int n = 0, r; while (n < most && (r = s.Read(b, n, most - n)) > 0) n += r; if (n < most) Array.Resize(ref b, n); return b; }
        }
        /// Whether a file is a real program, or a part of one, for this kind of computer.
        public static bool Runs(string file) { string k = Kind(Head(file)); return k == (Os.Id == "linux" ? "elf" : "exe") || k == "appimage"; }
        /// What a file is, going by its contents and not its name.
        public static string Kind(byte[] h)
        {
            if (h.Length < 4) return "";
            if (h[0] == 'P' && h[1] == 'K' && h[2] == 3 && h[3] == 4) return "zip";
            if (h.Length > 5 && h[0] == '7' && h[1] == 'z' && h[2] == 0xBC && h[3] == 0xAF && h[4] == 0x27 && h[5] == 0x1C) return "7z";
            if (h[0] == 'M' && h[1] == 'Z') return "exe";
#if LINUX
            if (h.Length > 19 && h[0] == 0x7F && h[1] == 'E' && h[2] == 'L' && h[3] == 'F' && h[5] == 1 && (h[18] == 0x3E || h[18] == 3) && h[19] == 0) return h[8] == 'A' && h[9] == 'I' && h[10] == 2 ? "appimage" : "elf"; // programs for this kind of computer, and not for a console
#endif
            return "";
        }

        /// Has Microsoft Defender look at a file. True when it did and found nothing; false when it isn't there to ask.
        public static bool Scan(string path)
        {
#if LINUX
            foreach (var tool in new[] { "clamdscan", "clamscan" }.Select(Os.Which).Where(x => x != null))
            {
                string words; int got = Tool(tool, (tool.EndsWith("clamdscan") ? "--fdpass " : "--max-filesize=2000M --max-scansize=2000M ") + "--no-summary \"" + path + "\"", 300000, out words);
                if (got == 1) { Quietly(() => File.Delete(path)); throw new UserError("ClamAV found something harmful in this file, so it was deleted and nothing was installed."); }
                if (got == 0) return true;
            }
            return false;
#else
            string at = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows Defender\Platform"), exe = null;
            try { if (Directory.Exists(at)) exe = Directory.GetDirectories(at).OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase).Select(d => Path.Combine(d, "MpCmdRun.exe")).FirstOrDefault(File.Exists); } catch (UnauthorizedAccessException) { }
            exe = exe ?? Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe");
            if (!File.Exists(exe)) return false;
            string said; int code;
            try { code = Tool(exe, "-Scan -ScanType 3 -File \"" + path + "\" -DisableRemediation", 180000, out said); }
            catch (System.ComponentModel.Win32Exception) { return false; }
            if (code == 2 && !said.Contains("hr = 0x")) { Quietly(() => File.Delete(path)); throw new UserError("Microsoft Defender found something harmful in this file, so it was deleted and nothing was installed."); }
            return code == 0;
#endif
        }

        /// Runs one of Windows' own tools out of sight.
        static int Tool(string exe, string args, int most, out string said)
        {
            using (var p = new Process { StartInfo = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 } })
            {
                var text = new StringBuilder();
                p.OutputDataReceived += (o, e) => { if (e.Data != null) lock (text) text.Append(e.Data).Append('\n'); };
                p.ErrorDataReceived += (o, e) => { };
                p.Start();
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(most)) { try { p.Kill(); } catch (InvalidOperationException) { } said = ""; return -1; }
                p.WaitForExit(); // lets the last lines arrive
                lock (text) said = text.ToString();
                return p.ExitCode;
            }
        }

        // ---------- unpacking ----------

        const int MostFiles = 30000;
        const long MostBytes = 4L << 30;

        /// Unpacks into an empty folder of our own. Anything that tries to land outside it means the whole archive is refused.
        public static void Unpack(string archive, string into)
        {
            if (Directory.Exists(into)) Directory.Delete(into, true);
            Directory.CreateDirectory(into);
            string kind = Kind(Head(archive));
            if (kind == "zip") Unzip(archive, into); else if (kind == "7z") Un7z(archive, into); else if (kind == "appimage") File.Copy(archive, Path.Combine(into, "program.AppImage")); else throw new UserError("This kind of archive can't be opened.");
            foreach (var x in new DirectoryInfo(into).EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
                if ((x.Attributes & FileAttributes.ReparsePoint) != 0) throw Unsafe();
        }
        static UserError Unsafe() { return new BadFile("This archive tries to put files where they don't belong, so nothing was unpacked."); }
        static UserError Damaged() { return new BadFile("The archive is damaged, so nothing was installed. Press Retry to download it again."); }

        /// A path inside an archive, checked piece by piece.
        static string Inside(string name)
        {
            name = name.Replace('\\', '/');
            if (name.StartsWith("/") || name.Contains(":") || name.Any(c => c < 32)) throw Unsafe();
            var bits = name.Split('/').Where(b => b != "" && b != ".").ToArray();
            foreach (var b in bits)
                if (b == ".." || b.EndsWith(" ") || b.EndsWith(".") || b.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Regex.IsMatch(b, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|\z)", RegexOptions.IgnoreCase)) throw Unsafe();
            return string.Join(Path.DirectorySeparatorChar.ToString(), bits);
        }

        static void Unzip(string archive, string into)
        {
            try
            {
                using (var z = ZipFile.OpenRead(archive))
                {
                    if (z.Entries.Count > MostFiles || z.Entries.Sum(e => e.Length) > MostBytes) throw new UserError("This archive unpacks to far more than it should, so it was refused.");
                    var all = z.Entries.Select(e => new { e, rel = Inside(e.FullName) }).ToList(); // every name is checked before anything is written
                    long total = 0;
                    string root = Os.In(Path.GetFullPath(into));
                    foreach (var x in all)
                    {
                        if ((x.e.ExternalAttributes >> 16 & 0xF000) == 0xA000) throw Unsafe(); // a link
                        string to = Path.GetFullPath(Path.Combine(root, x.rel));
                        if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) { if (x.rel == "") continue; throw Unsafe(); }
                        if (x.e.FullName.EndsWith("/") || x.e.FullName.EndsWith("\\")) { Directory.CreateDirectory(Long(to)); continue; }
                        Directory.CreateDirectory(Long(Path.GetDirectoryName(to)));
                        using (var from = x.e.Open())
                        using (var f = new FileStream(Long(to), FileMode.CreateNew))
                        {
                            var b = new byte[65536]; int n; long size = 0;
                            while ((n = from.Read(b, 0, b.Length)) > 0) { f.Write(b, 0, n); size += n; total += n; if (total > MostBytes) throw new UserError("This archive unpacks to far more than it should, so it was refused."); }
                            if (size != x.e.Length) throw new InvalidDataException();
                        }
                    }
                }
            }
            catch (InvalidDataException) { throw Damaged(); }
            catch (IOException e) { if (Full(e) || e is PathTooLongException) throw; throw Damaged(); }
        }
        public static string Long(string p) { return Os.Id == "linux" || p.Length < 240 || p.StartsWith(@"\\") ? p : @"\\?\" + p; }

#if LINUX
        static void Un7z(string archive, string into)
        {
            string root = Os.In(Path.GetFullPath(into)); long total = 0; int count = 0;
            try
            {
                using (var z = SharpCompress.Archives.SevenZip.SevenZipArchive.Open(archive))
                {
                    foreach (var e in z.Entries)
                    {
                        if (++count > MostFiles || (total += e.Size) > MostBytes) throw new UserError("This archive unpacks to far more than it should, so it was refused.");
                        if (!string.IsNullOrEmpty(e.LinkTarget)) throw Unsafe();
                        Inside(e.Key ?? "");
                    }
                    if (count == 0) throw Damaged();
                    total = 0;
                    using (var r = z.ExtractAllEntries())
                        while (r.MoveToNextEntry())
                        {
                            string to = Path.GetFullPath(Path.Combine(root, Inside(r.Entry.Key ?? "")));
                            if (!to.StartsWith(root, StringComparison.Ordinal)) { if (r.Entry.IsDirectory) continue; throw Unsafe(); }
                            if (r.Entry.IsDirectory) { Directory.CreateDirectory(to); continue; }
                            Directory.CreateDirectory(Path.GetDirectoryName(to));
                            using (var from = r.OpenEntryStream()) using (var f = new FileStream(to, FileMode.CreateNew))
                            {
                                var b = new byte[65536]; int n;
                                while ((n = from.Read(b, 0, b.Length)) > 0) { f.Write(b, 0, n); total += n; if (total > MostBytes) throw new UserError("This archive unpacks to far more than it should, so it was refused."); }
                            }
                        }
                }
            }
            catch (IOException e) { if (Full(e)) throw; throw Damaged(); }
            catch (Exception e) { if (e is UserError || e is UnauthorizedAccessException) throw; throw Damaged(); } // the unpacker has many ways of saying so
        }
#else
        static void Un7z(string archive, string into)
        {
            string tar = Path.Combine(Environment.SystemDirectory, "tar.exe"), said;
            var cannot = new UserError("This version of Windows can't open 7z archives. Get the program from its official site, unpack it, and connect it here.");
            if (!File.Exists(tar)) throw cannot;
            if (Tool(tar, "-tf \"" + archive + "\"", 120000, out said) != 0) throw said == "" ? cannot : Damaged();
            var names = said.Split('\n').Select(n => n.TrimEnd('\r')).Where(n => n != "").ToList();
            if (names.Count == 0) throw Damaged();
            if (names.Count > MostFiles) throw new UserError("This archive unpacks to far more than it should, so it was refused.");
            foreach (var n in names) Inside(n);
            if (Tool(tar, "-tvf \"" + archive + "\"", 120000, out said) != 0) throw Damaged();
            if (said.Split('\n').Any(n => n.StartsWith("l") || n.StartsWith("h"))) throw Unsafe();
            if (Tool(tar, "-xf \"" + archive + "\" -C \"" + into + "\"", 600000, out said) != 0) throw Damaged();
        }
#endif

        public static string Crc32(byte[] b)
        {
            uint c = 0xFFFFFFFF;
            foreach (byte x in b) { c ^= x; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; }
            return (~c).ToString("x8");
        }
    }
}

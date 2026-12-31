// Hex's Library: local server, saved data and emulator launching.
// Built with the C# 5 compiler that ships with Windows (see build.cmd).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
#if !LINUX
using System.Windows.Forms;
#endif

[assembly: AssemblyTitle("Hex's Library")]
[assembly: AssemblyProduct("Hex's Library")]
[assembly: AssemblyVersion("3.4.0.0")]
#if !LINUX
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]
#endif

namespace HexsLibrary
{
    public class UserError : Exception { public UserError(string m) : base(m) { } }

    public static partial class App
    {
        public static readonly object Gate = new object();
        public static Db Data = new Db();
        public static string DataDir;
        public static volatile string Busy = "";
        public static volatile string ArtNote = "", InfoNote = "";
        static string token;
        static bool quiet;                 // started with --no-window: never open other programs' windows
        static string pendingId = "";      // a chosen picture waiting to pass its check; never written to disk before that
        static byte[] pendingBytes;
        static int port;
        static int idleTicks;
        static readonly Dictionary<string, byte[]> pages = new Dictionary<string, byte[]>();

        public static string CoverPath(string id) { return Path.Combine(DataDir, "covers", id + ".img"); }

        static JavaScriptSerializer Json()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        }

#if !LINUX
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
#endif

        [STAThread]
        static int Main(string[] args)
        {
#if LINUX
            Os.Begin();
#else
            SetProcessDPIAware();
            Application.EnableVisualStyles();
#endif
            if (args.Length == 1 && args[0] == "--version") { Console.Out.WriteLine(Updates.Now); Console.Out.Flush(); return 0; }
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            ServicePointManager.DefaultConnectionLimit = 8;
#if LINUX
            DataDir = Os.DataDir;
#else
            DataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            if (!CanWrite(AppDomain.CurrentDomain.BaseDirectory))
                DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hex's Library");
#endif
            bool window = true, putBack = false;
            string keep = "";                  // what a new version has to be started with to be the same library
            int back = 0;                      // the port the window is waiting on, when this is the start after an update
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--no-window") { window = false; quiet = true; keep += " --no-window"; }
                if (args[i] == "--put-back") putBack = true;
                if (args[i] == "--updated" && i + 1 < args.Length) int.TryParse(args[++i], out back);
                if (args[i] == "--data" && i + 1 < args.Length) { DataDir = Path.GetFullPath(args[++i]); keep += " --data \"" + DataDir.TrimEnd(Path.DirectorySeparatorChar) + "\""; }
            }
            string next = null;                // the new version to start once the library has been let go of
            try
            {
                Directory.CreateDirectory(Path.Combine(DataDir, "covers"));
                Directory.CreateDirectory(Path.Combine(DataDir, "look"));
                string portFile = Path.Combine(DataDir, "port.txt");
                bool first;
#if LINUX
                using (var mutex = Patiently(back > 0))
                {
                    first = mutex != null;
#else
                using (var mutex = new Mutex(true, "HexsLibrary-" + Hash(DataDir.ToLowerInvariant()), out first))
                {
#endif
#if !LINUX
                    if (!first && back > 0) try { first = mutex.WaitOne(30000); } catch (AbandonedMutexException) { first = true; } // the old version is just closing
#endif
                    if (!first)
                    {
                        if (window && File.Exists(portFile)) OpenWindow(File.ReadAllText(portFile).Trim());
                        return 0;
                    }
                    Load();
                    token = Guid.NewGuid().ToString("N");
                    foreach (var f in new[] { "index.html", "app.css", "app.js", "judge.js", "museum.js", "museum.css", "roulette.js", "roulette.css", "wishlist.js", "wishlist.css", "people.js", "compare.js", "music.js", "news.js", "more.css", "store.js", "center.js", "downloads.js", "platform.css", "aims.js", "health.js", "files.js", "scenes.js", "scenes.css", "pads.js", "hand.js", "hand.css", "big.js", "big.css", "secrets.js", "foryou.js", "showcase.js", "plus.css", "cinema.js", "characters.js", "cinema.css", "kit.js", "settings.js", "settings.css" })
                        using (var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(f), Encoding.UTF8))
                            pages["/" + (f == "index.html" ? "" : f)] = Encoding.UTF8.GetBytes(s.ReadToEnd().Replace("%TOKEN%", token).Replace("%OS%", Os.Id).Replace("%VERSION%", Updates.Now.ToString()));
                    File.Delete(LookPath("bg-draft"));
                    File.Delete(LookPath("me-draft")); File.Delete(MovingDraft);
                    Play.Recover();
                    Downloads.Begin();
                    var listener = Listen(back);
                    File.WriteAllText(portFile, port.ToString());
                    var t = new Thread(() => Serve(listener)) { IsBackground = true };
                    t.Start();
                    Updates.Begin();
                    Lost.Begin();
                    if (back > 0) Updates.Up(putBack);
                    // After an update the window that is already there connects again by itself. If it was closed meanwhile, a new one opens.
                    if (window && back > 0) new Thread(() => { Thread.Sleep(15000); if (!asked) OpenWindow(port.ToString()); }) { IsBackground = true }.Start();
                    else if (window) OpenWindow(port.ToString());
                    if (Data.emus.Count > 0 || Data.folders.Count > 0 || Data.musicFolders.Count > 0) Background("Checking your shelves", Scanner.Refresh);
                    else if (Data.wishes.Any(w => w.infoAt == "")) LookUpWishes();
                    // Quit about ten minutes after the window goes away, never while a game runs or something is being downloaded.
                    while (idleTicks < 60)
                    {
                        if (leave.WaitOne(10000)) break;
                        if (Play.Running > 0 || Busy != "" || Downloads.Busy || Updates.Working) idleTicks = 0; else idleTicks++;
                    }
                    if (goTo != null)
                    {
                        next = goTo; keep += " --updated " + port;
                        Downloads.Rest();
                        lock (Gate) closed = true; // from here on nothing of this version writes to the library any more
                    }
                    PadRest();
                    listener.Close();
#if !LINUX
                    mutex.ReleaseMutex();
#endif
                    GC.KeepAlive(mutex);
                }
                if (next != null) Updates.HandOver(next, keep.Trim());
                return 0;
            }
            catch (Exception ex)
            {
#if LINUX
                if (window) Os.Alarm(ex.Message);
#else
                if (window) MessageBox.Show(ex.Message, "Hex's Library could not start");
#endif
                else Console.Error.WriteLine(ex);
                return 1;
            }
        }

        static readonly ManualResetEvent leave = new ManualResetEvent(false);
        static volatile string goTo;
        static volatile bool asked;            // the window has been in touch
        static bool closed;
        /// Closes the library and starts the program at this place in its stead.
        public static void Leave(string program) { goTo = program; leave.Set(); }
#if LINUX
        static IDisposable Patiently(bool wait)
        {
            var m = Os.Alone(DataDir);
            for (int i = 0; m == null && wait && i < 150; i++) { Thread.Sleep(200); m = Os.Alone(DataDir); }
            return m;
        }
#endif

        public static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
                using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
                return true;
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (IOException) { return false; }
        }

        /// back: a port to have if at all possible, because a window is waiting there.
        static HttpListener Listen(int back)
        {
            Exception last = null;
            for (int i = 0; back > 0 && i < 40; i++)
            {
                var l = new HttpListener();
                l.Prefixes.Add("http://localhost:" + back + "/");
                try { l.Start(); port = back; return l; }
                catch (HttpListenerException) { Thread.Sleep(150); }
            }
            for (port = 47391; port < 47411; port++)
            {
                var l = new HttpListener();
                l.Prefixes.Add("http://localhost:" + port + "/");
                try { l.Start(); return l; }
                catch (HttpListenerException e) { last = e; }
            }
            throw new Exception("No free local port was found. " + (last == null ? "" : last.Message));
        }

        static void OpenWindow(string p)
        {
            string url = "http://localhost:" + p + "/";
#if LINUX
            Os.Window(url);
#else
            foreach (var root in new[] { Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramFiles") })
            {
                foreach (var rel in new[] { @"Microsoft\Edge\Application\msedge.exe", @"Google\Chrome\Application\chrome.exe" })
                {
                    if (root == null) continue;
                    string exe = Path.Combine(root, rel);
                    if (!File.Exists(exe)) continue;
                    Process.Start(new ProcessStartInfo(exe, "--app=" + url + " --window-size=1360,880") { UseShellExecute = false });
                    return;
                }
            }
            Process.Start(url);
#endif
        }

        // ---------- saved data ----------

        static void Load()
        {
            string f = Path.Combine(DataDir, "library.json");
            Data.v = 2;
            Data.Upgrade(); // a new library gets its first profile
            foreach (var from in new[] { f, f + ".bak" })
            {
                if (!File.Exists(from)) continue;
                try
                {
                    var d = Json().Deserialize<Db>(File.ReadAllText(from, Encoding.UTF8));
                    if (d == null) continue;
                    if (d.v < 2) File.Copy(from, Path.Combine(DataDir, "library-before-2.0.json"), true);
                    d.Upgrade();
                    Data = d;
                    return;
                }
                catch (Exception) { File.Copy(from, from + ".broken", true); } // keep it, then try the backup
            }
        }

        public static void Save()
        {
            lock (Gate)
            {
                if (closed) return;
                try { Goals.Check(); } catch (Exception e) { Log(e); } // saving comes first
                string f = Path.Combine(DataDir, "library.json"), tmp = f + ".tmp";
                File.WriteAllText(tmp, Json().Serialize(Data), Encoding.UTF8);
                if (File.Exists(f)) File.Replace(tmp, f, f + ".bak"); else File.Move(tmp, f);
            }
        }

        public static string Hash(string s)
        {
            using (var sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").Substring(0, 16).ToLowerInvariant();
        }

        // ---------- web server ----------

        static void Serve(HttpListener l)
        {
            while (true)
            {
                HttpListenerContext c;
                try { c = l.GetContext(); } catch (Exception) { return; }
                ThreadPool.QueueUserWorkItem(_ => Handle(c));
            }
        }

        static void Handle(HttpListenerContext c)
        {
            idleTicks = 0; asked = true;
            try
            {
                string path = c.Request.Url.AbsolutePath;
                c.Response.Headers["X-Content-Type-Options"] = "nosniff";
                if (pages.ContainsKey(path))
                {
                    c.Response.Headers["X-Frame-Options"] = "DENY";
                    c.Response.Headers["Cache-Control"] = "no-store";
                    // Nothing but our own files can run in the window, whatever a title or description contains.
                    c.Response.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self'; connect-src 'self' data: blob:; frame-src https://www.youtube-nocookie.com; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
                    Send(c, 200, (path == "/" ? "text/html" : path.EndsWith(".css") ? "text/css" : "text/javascript") + "; charset=utf-8", pages[path]);
                }
                else if (path.StartsWith("/cover/"))
                {
                    string id = path.Substring(7);
                    string hex = id.EndsWith("-shot") ? id.Substring(0, id.Length - 5) : id.EndsWith("-title") ? id.Substring(0, id.Length - 6) : id;
                    string f = hex.Length == 16 && hex.All(Uri.IsHexDigit) ? CoverPath(id) : null;
                    if (f == null || !File.Exists(f)) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    byte[] img = File.ReadAllBytes(f);
                    Send(c, 200, img.Length > 0 && img[0] == 0xFF ? "image/jpeg" : "image/png", img);
                }
                else if (path.StartsWith("/boxart/"))
                {
                    var m = Regex.Match(path, @"^/boxart/([a-z0-9]{2,8})/([0-9a-f]{16})\z");
                    var sys = m.Success ? Systems.Get(m.Groups[1].Value) : null;
                    byte[] img = sys == null ? null : Covers.Picture(sys, m.Groups[2].Value);
                    if (img == null) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, Museum.TypeOf(img), img);
                }
                else if (path == "/secrets.tsv") { c.Response.Headers["Cache-Control"] = "no-cache"; Send(c, 200, "text/plain; charset=utf-8", Secrets.Table()); }
                else if (path == "/characters.tsv") { c.Response.Headers["Cache-Control"] = "no-cache"; Send(c, 200, "text/plain; charset=utf-8", Cast.Table()); }
                else if (path.StartsWith("/portrait/"))
                {
                    bool later = false;
                    byte[] img = Cast.IsId(path.Substring(10)) ? Cast.Face(path.Substring(10), out later) : null;
                    if (img == null) { Send(c, later ? 503 : 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, Museum.TypeOf(img), img);
                }
                else if (path.StartsWith("/snap/") || path.StartsWith("/clip/"))
                {
                    var m = Regex.Match(path, @"^/(?:snap/([a-z0-9]{2,8})/([0-9a-f]{16})|clip/([\w-]{11}))\z");
                    var sys = m.Groups[1].Success ? Systems.Get(m.Groups[1].Value) : null;
                    byte[] img = m.Groups[3].Success ? Media.Still(m.Groups[3].Value) : sys == null ? null : Media.Snap(sys, m.Groups[2].Value);
                    if (img == null) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, Museum.TypeOf(img), img);
                }
                else if (path.StartsWith("/store/"))
                {
                    string key = path.Substring(7);
                    byte[] img = Regex.IsMatch(key, @"^[0-9a-f]{16}\z") ? Shop.Picture(key) : null;
                    if (img == null) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, Museum.TypeOf(img), img);
                }
                else if (path == "/look/bg" || path == "/look/me" || path == "/look/bg-draft" || path == "/look/me-draft")
                {
                    string f = LookPath(path.Substring(6));
                    if (!File.Exists(f)) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, "image/jpeg", File.ReadAllBytes(f));
                }
                else if (path.StartsWith("/look/face/")) // the picture of a profile that isn't in use
                {
                    string who = path.Substring(11), f = Regex.IsMatch(who, @"^[a-z0-9]{4,12}\z") ? FaceOf(who, "me") : null;
                    if (f == null || !File.Exists(f)) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, "image/jpeg", File.ReadAllBytes(f));
                }
                else if (path.StartsWith("/look/move/"))
                {
                    if (!ServeScene(c, path.Substring(11))) Send(c, 404, "text/plain", new byte[0]);
                }
                else if (path.StartsWith("/track/"))
                {
                    if (!Music.Serve(c, path.Substring(7))) Send(c, 404, "text/plain", new byte[0]);
                }
                else if (path.StartsWith("/albumart/"))
                {
                    string key = path.Substring(10);
                    byte[] img = Regex.IsMatch(key, @"^[0-9a-f]{16}\z") ? Music.Art(key) : null;
                    if (img == null) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, Museum.TypeOf(img), img);
                }
                else if (path.StartsWith("/museum/"))
                {
                    var m = Regex.Match(path, @"^/museum/(img|mine|cover)/([0-9a-f]{16,32})(-shot|-title)?\z");
                    string kind = m.Groups[1].Value, key = m.Groups[2].Value;
                    bool later = false;
                    byte[] img = !m.Success ? null : kind == "img" ? Museum.Picture(key, out later) : kind == "cover" ? Museum.Cover(key, m.Groups[3].Value) : File.Exists(Museum.MinePath(key)) ? File.ReadAllBytes(Museum.MinePath(key)) : null;
                    if (img == null) { Send(c, later ? 503 : 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "max-age=31536000";
                    Send(c, 200, Museum.TypeOf(img), img);
                }
                else if (path.StartsWith("/pending/"))
                {
                    byte[] b;
                    lock (Gate) b = pendingId != "" && path.Substring(9) == pendingId ? pendingBytes : null;
                    if (b == null) { Send(c, 404, "text/plain", new byte[0]); return; }
                    c.Response.Headers["Cache-Control"] = "no-store";
                    Send(c, 200, "application/octet-stream", b);
                }
                else if (path == "/nsfw/tf.js" || path == "/nsfw/model.js" || path == "/nsfw/weights.bin")
                {
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(path.Substring(6)))
                    using (var m = new MemoryStream())
                    {
                        s.CopyTo(m);
                        Send(c, 200, path.EndsWith(".js") ? "text/javascript; charset=utf-8" : "application/octet-stream", m.ToArray());
                    }
                }
                else if (path.StartsWith("/api/"))
                {
                    // Only our own page knows the token, so other websites cannot start programs through this server.
                    if (c.Request.Headers["X-Hex"] != token) { Send(c, 403, "text/plain", new byte[0]); return; }
                    if (c.Request.ContentLength64 > 64L * 1024 * 1024) { Send(c, 413, "text/plain", new byte[0]); return; }
                    string body;
                    using (var r = new StreamReader(c.Request.InputStream, Encoding.UTF8)) body = r.ReadToEnd();
                    var a = body == "" ? new Dictionary<string, object>() : Json().Deserialize<Dictionary<string, object>>(body);
                    object result;
                    try { result = Api(path.Substring(5), a); }
                    catch (UserError e) { result = new { error = e.Message }; }
                    string json;
                    lock (Gate) json = Json().Serialize(result);
                    if (path == "/api/state")
                    {
                        // The window asks often; when nothing changed there is no need to send a large library again.
                        string print = Hash(json);
                        json = Str(a, "have") == print ? "{\"same\":true}" : "{\"print\":\"" + print + "\"," + json.Substring(1);
                    }
                    Send(c, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));
                }
                else Send(c, 404, "text/plain", new byte[0]);
            }
            catch (Exception e)
            {
                try { Send(c, 500, "application/json", Encoding.UTF8.GetBytes(Json().Serialize(new { error = e.Message }))); }
                catch (Exception) { }
            }
        }

        static void Send(HttpListenerContext c, int code, string type, byte[] b)
        {
            c.Response.StatusCode = code;
            c.Response.ContentType = type;
            c.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin"; // other websites can't show your pictures
            c.Response.ContentLength64 = b.Length;
            c.Response.OutputStream.Write(b, 0, b.Length);
            c.Response.Close();
        }

        /// Accepts only real web addresses, because the result is handed to Windows to open.
        static string WebAddress(string s)
        {
            s = (s ?? "").Trim();
            if (s == "") return "";
            if (!s.Contains("://")) s = "https://" + s;
            Uri u;
            if (s.Length > 2000 || !Uri.TryCreate(s, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http") || !u.Host.Contains(".") || s.Contains(" "))
                throw new UserError("That doesn't look like a web address.");
            return u.AbsoluteUri;
        }

        static string HelpAddress(string site, string title, string system, string part)
        {
            Func<string, string> cut = s => { s = Regex.Replace(s ?? "", @"\s+", " ").Trim(); return s.Length > 150 ? s.Substring(0, 150) : s; };
            string words = cut(title) + " " + cut(system) + " " + cut(part);
            if (cut(title) == "") throw new UserError("That game is no longer in the library.");
            switch (site)
            {
                case "faqs": return "https://duckduckgo.com/?q=" + Uri.EscapeDataString("site:gamefaqs.gamespot.com " + words + " guide");
                case "video": return "https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(words + " walkthrough");
                case "web": return "https://duckduckgo.com/?q=" + Uri.EscapeDataString(words + " walkthrough");
                case "strategy": return "https://duckduckgo.com/?q=" + Uri.EscapeDataString("site:strategywiki.org " + words);
                case "wiki": return "https://duckduckgo.com/?q=" + Uri.EscapeDataString(words + " wiki");
                case "manual": return "https://duckduckgo.com/?q=" + Uri.EscapeDataString(words + " official instruction manual");
            }
            throw new UserError("Unknown request.");
        }

        static int Stamp() { return (int)(DateTime.UtcNow - new DateTime(2026, 1, 1)).TotalSeconds; }

        static string LookPath(string what) { return what.EndsWith("-draft") ? Path.Combine(DataDir, "look", what + ".jpg") : FaceOf(Data.me, what); }

        public static void AddFolder(string dir)
        {
            dir = Os.Bare(Path.GetFullPath(dir));
            lock (Gate)
                if (!Data.folders.Contains(dir, StringComparer.OrdinalIgnoreCase)) Data.folders.Add(dir);
        }

        static readonly object workGate = new object();
        static bool working;
        static readonly List<KeyValuePair<string, Action>> queue = new List<KeyValuePair<string, Action>>();
        public static bool Waiting { get { lock (workGate) return queue.Count > 0; } }

        /// Runs one job at a time, in order; the same job is never lined up twice.
        public static void Background(string label, Action work)
        {
            lock (workGate)
            {
                if (working) { queue.RemoveAll(q => q.Key == label); queue.Add(new KeyValuePair<string, Action>(label, work)); return; }
                working = true;
                Busy = label;
            }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                while (true)
                {
                    try { work(); Save(); }
                    catch (Exception e) { Log(e); }
                    try { Watch(); } catch (Exception e) { Log(e); }
                    lock (workGate)
                    {
                        if (queue.Count == 0) { working = false; Busy = ""; return; }
                        Busy = queue[0].Key;
                        work = queue[0].Value;
                        queue.RemoveAt(0);
                    }
                }
            });
        }

        static System.Threading.Timer infoTimer;
        static int infoTries;

        /// Asks again for details that could not be had, waiting longer each time. After a few tries it is left for the next start.
        public static void InfoLater()
        {
            lock (workGate)
            {
                if (infoTries >= 4) return;
                infoTries++;
                if (infoTimer == null) infoTimer = new System.Threading.Timer(_ => { if (Data.autoInfo) Background("Looking up game details", () => Info.Fetch(null)); });
                infoTimer.Change(infoTries * 90000, Timeout.Infinite);
            }
        }

        static readonly object logGate = new object();
        public static void Log(Exception e)
        {
            try { lock (logGate) File.AppendAllText(Path.Combine(DataDir, "errors.log"), DateTime.Now + " " + e + "\r\n"); } catch (IOException) { }
        }

        // ---------- noticing files that come and go ----------

        static readonly Dictionary<string, FileSystemWatcher> watchers = new Dictionary<string, FileSystemWatcher>(StringComparer.OrdinalIgnoreCase);
        static System.Threading.Timer settle;

        /// Watches the game folders, and rescans once things have been still for a few seconds.
        static void Watch()
        {
            List<string> want;
            lock (Gate) want = Data.folders.Where(Directory.Exists).ToList();
            lock (watchers)
            {
                if (settle == null) settle = new System.Threading.Timer(_ => Background("Checking your shelves", Scanner.Refresh));
                foreach (var gone in watchers.Keys.Where(k => !want.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList()) { watchers[gone].Dispose(); watchers.Remove(gone); }
                foreach (var dir in want.Where(d => !watchers.ContainsKey(d)))
                {
                    var w = new FileSystemWatcher(dir) { IncludeSubdirectories = true, InternalBufferSize = 65536, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size };
                    FileSystemEventHandler seen = (o, e) => Stir(e.FullPath);
                    w.Created += seen; w.Deleted += seen; w.Changed += seen;
                    w.Renamed += (o, e) => { Stir(e.FullPath); Stir(e.OldFullPath); };
                    w.Error += (o, e) => settle.Change(6000, Timeout.Infinite); // too many changes at once, or the drive went away
                    try { w.EnableRaisingEvents = true; watchers[dir] = w; }
                    catch (Exception) { w.Dispose(); } // some network drives can't be watched; the rescan button still works
                }
            }
        }

        static void Stir(string path)
        {
            string ext = "";
            try { ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant(); } catch (ArgumentException) { }
            // Emulators keep saves next to games; those must not set off a scan.
            if (ext == "" || Systems.Shared.Contains(ext) || Systems.All.Any(s => s.Ext.Contains(ext))) settle.Change(6000, Timeout.Infinite);
        }

#if !LINUX
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        /// Windows opens programs started by a background process behind the current window; put the game in front once.
        public static void BringForward(Process p)
        {
            for (int i = 0; i < 60; i++)
            {
                if (p.WaitForExit(200)) return;
                p.Refresh();
                IntPtr h = p.MainWindowHandle;
                if (h == IntPtr.Zero) continue;
                uint pid;
                uint front = GetWindowThreadProcessId(GetForegroundWindow(), out pid), me = GetCurrentThreadId();
                if (pid == p.Id) return;
                AttachThreadInput(me, front, true);
                BringWindowToTop(h);
                SetForegroundWindow(h);
                AttachThreadInput(me, front, false);
                return;
            }
        }

        static void MakeShortcut()
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            var type = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(type);
            object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Hex's Library.lnk") });
            Action<string, string> set = (k, v) => link.GetType().InvokeMember(k, BindingFlags.SetProperty, null, link, new object[] { v });
            set("TargetPath", exe);
            set("WorkingDirectory", Path.GetDirectoryName(exe));
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        }

        // ---------- native pickers ----------

        static T OnDesktop<T>(Func<IWin32Window, T> show)
        {
            T result = default(T);
            var t = new Thread(() =>
            {
                using (var owner = new Form { TopMost = true, ShowInTaskbar = false, Opacity = 0, FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterScreen, Width = 1, Height = 1 })
                {
                    owner.Show();
                    owner.Activate();
                    result = show(owner);
                }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            return result;
        }

        static string PickFile(string title, string filter, string folder = "")
        {
            return OnDesktop(o =>
            {
                using (var d = new OpenFileDialog { Title = title, Filter = filter, InitialDirectory = folder })
                    return d.ShowDialog(o) == DialogResult.OK ? d.FileName : null;
            });
        }

        static List<string> PickFiles(string title, string filter)
        {
            return OnDesktop(o =>
            {
                using (var d = new OpenFileDialog { Title = title, Filter = filter, Multiselect = true, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic) })
                    return d.ShowDialog(o) == DialogResult.OK ? d.FileNames.ToList() : new List<string>();
            });
        }

        static string PickFolder(string say = "Choose a folder that holds your games", bool mayMake = false)
        {
            return OnDesktop(o =>
            {
                using (var d = new FolderBrowserDialog { Description = say, ShowNewFolderButton = mayMake })
                    return d.ShowDialog(o) == DialogResult.OK ? d.SelectedPath : null;
            });
        }
#endif
    }
}

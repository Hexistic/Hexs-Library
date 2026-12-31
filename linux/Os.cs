// The Linux side of what src/Os.cs does for Windows: paths, programs, finding emulators, the desktop and the file windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HexsLibrary
{
    public static class Os
    {
        public const string Id = "linux", Name = "Linux", Guard = "ClamAV";
        public const string Programs = "Programs|*";
        public const string Core = "_libretro.so";
        public const string CoreSite = "https://buildbot.libretro.com/nightly/linux/x86_64/latest/";
        public const string RetroArch = "/linux/x86_64/RetroArch.7z", Dolphin = "Linux x64 (AppImage)";

        // ---------- new versions of the library ----------

        public const string Ending = ".AppImage";
        public const int Beta = 1; // which beta this is; 0 for a finished version
        public static readonly Regex Release = new Regex(@"^Hexs-Library-x86_64\.AppImage\z");
        /// The AppImage this program was started from, "" when it wasn't one.
        public static string Self { get { return self ?? ""; } }
        /// Starts a program with one word and gives the one line it answers, or "" when it doesn't.
        public static string Ask(string exe, string arg)
        {
            try
            {
                var i = Prepared(exe, arg); i.RedirectStandardOutput = i.RedirectStandardError = true;
                using (var p = new Process { StartInfo = i })
                {
                    var text = new StringBuilder();
                    p.OutputDataReceived += (o, e) => { if (e.Data != null) lock (text) text.Append(e.Data).Append('\n'); };
                    p.ErrorDataReceived += (o, e) => { };
                    p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                    if (!p.WaitForExit(90000)) { try { p.Kill(); } catch (InvalidOperationException) { } return ""; }
                    p.WaitForExit();
                    lock (text) return p.ExitCode == 0 ? text.ToString().Trim() : "";
                }
            }
            catch (System.ComponentModel.Win32Exception) { return ""; }
        }
        /// Puts a new file in the place of one that is in use, in a single step. The old one stays next to it as a copy.
        public static void Replace(string fresh, string me, string old)
        {
            File.Copy(me, old, true);
            File.SetUnixFileMode(old, File.GetUnixFileMode(me));
            File.SetUnixFileMode(fresh, File.GetUnixFileMode(me));
            File.Move(fresh, me, true);
        }

        // ---------- paths ----------

        public static string In(string dir) { return dir.TrimEnd('/') + "/"; }
        public static bool Under(string path, string dir) { return path.StartsWith(In(dir), StringComparison.OrdinalIgnoreCase); }
        public static string Bare(string dir) { return dir.Length > 1 ? dir.TrimEnd('/') : dir; }

        public static string Neat(string raw) { return Bare(raw.Trim()); }
        /// Never the places where every disk is, or one that holds the home folder.
        public static bool Fine(string dir) { return !Under(In(Home), dir) && dir != "/media" && dir != "/mnt" && dir != "/run/media"; }
        public static string Disk(string dir) { return dir; }
    /// Whether the drive a file is on isn't mounted. Its folder is either gone or left behind empty.
    public static bool Gone(string path)
    {
        var p = path.Split('/', StringSplitOptions.RemoveEmptyEntries); int first = path.StartsWith("/run/media/") ? 4 : path.StartsWith("/media/") ? 2 : path.StartsWith("/mnt/") ? 2 : 0;
        for (int n = first; first > 0 && n <= (path.StartsWith("/media/" + Environment.UserName + "/") ? 3 : first) && n < p.Length; n++)
        {
            string at = "/" + string.Join("/", p.Take(n));
            try { if (!Directory.Exists(at) || !Directory.EnumerateFileSystemEntries(at).Any()) return true; } catch (UnauthorizedAccessException) { } catch (IOException) { return true; }
        }
        return false;
    }
    public static string Volume(string dir) { return ""; } // drives are mounted under their own names here

        static string Env(string name) { return Environment.GetEnvironmentVariable(name) ?? ""; }
        public static string Home { get { string h = Env("HOME"); return h != "" ? h : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify); } }
        static string Xdg(string name, string usual) { string v = Env(name); return v.StartsWith("/") ? v : Path.Combine(Home, usual); }
        public static string Share { get { return Xdg("XDG_DATA_HOME", ".local/share"); } }
        public static string Config { get { return Xdg("XDG_CONFIG_HOME", ".config"); } }

        /// The library's own files. An AppImage is read-only, so they always live in the person's home folder.
        public static string DataDir { get { return Path.Combine(Share, "hexs-library"); } }
        /// Where new emulators and games go: a folder that is easy to find, unless the library was told to live somewhere of its own.
        public static string Place { get { return App.DataDir == DataDir ? Path.Combine(Home, "Hex's Library") : App.DataDir; } }

        // ---------- starting up ----------

        static string self = "";
        /// Remembers which AppImage this is, and keeps what it set for itself away from the programs started from here.
        public static void Begin()
        {
            self = Env("APPIMAGE");
            foreach (var k in new[] { "APPIMAGE", "APPDIR", "ARGV0", "OWD" }) Environment.SetEnvironmentVariable(k, null);
            try { Directory.SetCurrentDirectory(Home); } catch (Exception) { } // so that an AppImage on a USB stick can be closed and unplugged
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            ThreadPool.SetMinThreads(32, 32); // much here waits for the internet, and the window shouldn't have to wait with it
        }

        /// Makes sure that only one library uses this folder. Null when another already does.
        public static IDisposable Alone(string dir)
        {
            try { return new FileStream(Path.Combine(dir, "in-use"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { return null; }
        }

        static readonly string[] Browsers = { "google-chrome-stable", "google-chrome", "chromium", "chromium-browser", "brave-browser", "brave", "microsoft-edge-stable", "microsoft-edge", "vivaldi-stable",
            "com.google.Chrome", "org.chromium.Chromium", "com.brave.Browser", "com.microsoft.Edge" };

        /// A window of its own where a browser offers that, and otherwise a page in the usual browser.
        public static void Window(string url)
        {
            string exe = Browsers.Select(Which).FirstOrDefault(x => x != null);
            if (exe != null) try { Free(exe, "--app=" + url, "--window-size=1360,880"); return; } catch (System.ComponentModel.Win32Exception) { }
            try { Open(url); } catch (UserError) { Console.WriteLine("Hex's Library is running. Open " + url + " in a browser."); }
        }

        public static void Alarm(string text)
        {
            Console.Error.WriteLine("Hex's Library could not start: " + text);
            string say = "Hex's Library could not start.\n" + text, zenity = Which("zenity"), kdialog = Which("kdialog"), said;
            try { if (zenity != null) Run(zenity, 0, out said, "--error", "--no-markup", "--title=Hex's Library", "--text=" + say); else if (kdialog != null) Run(kdialog, 0, out said, "--title", "Hex's Library", "--error", say); } catch (Exception) { }
        }

        // ---------- running things ----------

        static string[] flat;
        static string[] Places
        {
            get
            {
                if (flat != null) return flat;
                return flat = Env("PATH").Split(':').Concat(new[] { "/usr/local/bin", "/usr/bin", "/bin", "/usr/games", "/usr/local/games", Path.Combine(Home, ".local/bin"), "/snap/bin", "/var/lib/flatpak/exports/bin", Path.Combine(Share, "flatpak/exports/bin") })
                    .Where(d => d.StartsWith("/")).Distinct().ToArray();
            }
        }
        /// The full path of a program, or null when it isn't installed.
        public static string Which(string name) { return Places.Select(d => Path.Combine(d, name)).FirstOrDefault(Runs); }

        /// Whether a file is there and allowed to run.
        public static bool Runs(string file)
        {
            try { return File.Exists(file) && (File.GetUnixFileMode(file) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        static ProcessStartInfo With(string exe, string[] args)
        {
            var i = new ProcessStartInfo(exe) { UseShellExecute = false };
            foreach (var a in args) i.ArgumentList.Add(a);
            return i;
        }
        static void Free(string exe, params string[] args) { using (Process.Start(With(exe, args))) { } }

        /// Runs a program and gives what it said and its exit code. It is stopped after so many milliseconds; 0 waits for as long as it takes.
        static int Run(string exe, int most, out string said, params string[] args)
        {
            var i = With(exe, args); i.RedirectStandardOutput = i.RedirectStandardError = true;
            using (var p = new Process { StartInfo = i })
            {
                var text = new StringBuilder();
                p.OutputDataReceived += (o, e) => { if (e.Data != null) lock (text) text.Append(e.Data).Append('\n'); };
                p.ErrorDataReceived += (o, e) => { };
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (most > 0 && !p.WaitForExit(most)) { try { p.Kill(); } catch (InvalidOperationException) { } said = ""; return -1; }
                p.WaitForExit();
                lock (text) said = text.ToString();
                return p.ExitCode;
            }
        }

        /// Starts an emulator. AppImages of the older kind need FUSE 2, which Fedora and others no longer come with, so where it is missing they are asked to unpack themselves instead.
        public static Process Launch(string exe, string args) { return Process.Start(Prepared(exe, args)); }
        static ProcessStartInfo Prepared(string exe, string args)
        {
            var i = new ProcessStartInfo(exe, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) };
            if (Packed(exe) && !CanMount(exe))
            {
                i.EnvironmentVariables["APPIMAGE_EXTRACT_AND_RUN"] = "1";
                i.EnvironmentVariables["APPIMAGE"] = exe; // so that it is known to be open
                if (Directory.Exists(exe + ".home")) { i.EnvironmentVariables["HOME"] = exe + ".home"; i.EnvironmentVariables.Remove("XDG_CONFIG_HOME"); i.EnvironmentVariables.Remove("XDG_DATA_HOME"); } // its own folder, which it would have used by itself
            }
            return i;
        }
        /// Error 127 means that the program never began, mostly because it needs a part of the system that isn't installed. Asked for its version, it names the part.
        public static string Why(string exe, int code)
        {
            if (code != 127) return null;
            try
            {
                var i = Prepared(exe, "--version"); i.RedirectStandardError = i.RedirectStandardOutput = true;
                using (var p = new Process { StartInfo = i })
                {
                    var text = new StringBuilder();
                    p.ErrorDataReceived += (o, e) => { if (e.Data != null) lock (text) text.Append(e.Data).Append('\n'); };
                    p.OutputDataReceived += (o, e) => { };
                    p.Start(); p.BeginErrorReadLine(); p.BeginOutputReadLine();
                    if (!p.WaitForExit(60000)) { try { p.Kill(); } catch (InvalidOperationException) { } return null; }
                    p.WaitForExit();
                    Match m; lock (text) m = Regex.Match(text.ToString(), @"loading shared libraries: ([\w.+-]+):");
                    if (!m.Success) return null;
                    string part = m.Groups[1].Value;
                    return "It needs " + part + ", which isn't installed on this system. " + (Which("dnf") != null ? "To add it, run this in a terminal: sudo dnf install \"" + part + "()(64bit)\"" : "Add it with your system's package manager, or get the emulator from Flathub, which brings everything along.");
                }
            }
            catch (System.ComponentModel.Win32Exception) { return null; }
            catch (IOException) { return null; }
        }
        static bool Packed(string exe) { try { return Downloads.Kind(Downloads.Head(exe, 64)) == "appimage"; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
        static bool CanMount(string exe)
        {
            if (!File.Exists("/dev/fuse") || Which("fusermount3") == null && Which("fusermount") == null) return false;
            if (Encoding.ASCII.GetString(Downloads.Head(exe, 300000)).IndexOf("libfuse.so.2", StringComparison.Ordinal) < 0) return true; // the newer kind brings everything along
            IntPtr lib;
            if (!System.Runtime.InteropServices.NativeLibrary.TryLoad("libfuse.so.2", out lib)) return false;
            System.Runtime.InteropServices.NativeLibrary.Free(lib);
            return Which("fusermount") != null;
        }

        // ---------- programs ----------

        /// A program here is told by its contents, or by a script that is allowed to run.
        public static bool IsProgram(string file)
        {
            try { var h = Downloads.Head(file, 64); string k = Downloads.Kind(h); return k == "elf" || k == "appimage" || h.Length > 2 && h[0] == '#' && h[1] == '!' && Runs(file); }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
        /// Lets a program run. Files from the internet arrive without that permission.
        public static void Ready(string file)
        {
            if (Runs(file)) return;
            try { File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute); }
            catch (Exception e) { if (e is IOException || e is UnauthorizedAccessException) throw new UserError("Linux won't let me run that program. Mark it as executable in its properties, then try again."); throw; }
        }
        public static bool Part(string rel) { string x = Path.GetExtension(rel).ToLowerInvariant(); return x == ".appimage" || x == ".so" || x == "" && rel.IndexOf('/') < 0; }

        /// Flatpaks are called things like "net.kuribo64.melonDS", where the last part isn't an ending.
        public static string Stem(string exe) { return Path.GetFileName(exe); }
        public static string Wanted(Emu e) { return e.Name; }
        public static string Filter(Emu e) { return Programs; }

        /// Whether a program is open. An AppImage runs from a place of its own, but remembers which file it came from.
        public static bool Running(string exe)
        {
            byte[] mark = Encoding.UTF8.GetBytes("APPIMAGE=" + exe + "\0");
            foreach (var d in Directory.GetDirectories("/proc").Where(d => Regex.IsMatch(d, @"^/proc/\d+\z")))
                try
                {
                    var real = new FileInfo(Path.Combine(d, "exe")).LinkTarget;
                    if (real == exe) return true;
                    if (File.ReadAllBytes(Path.Combine(d, "environ")).AsSpan().IndexOf(mark) >= 0) return true;
                }
                catch (Exception) { } // somebody else's program, or one that has just closed
            return false;
        }

        // ---------- RetroArch ----------

        /// Where a RetroArch keeps its settings, playlists and cores: beside an AppImage that came with a folder for them, in Flatpak's own place, or in the usual one.
        public static string RaHome(string exe)
        {
            string own = exe + ".home/.config/retroarch", there = Path.Combine(Home, ".var/app/org.libretro.RetroArch/config/retroarch");
            if (Directory.Exists(exe + ".home")) return own;
            if (Path.GetFileName(exe) == "org.libretro.RetroArch") return there;
            return Path.Combine(Config, "retroarch");
        }
        public static string[] RaCores(string exe)
        {
            var l = new List<string> { Path.Combine(RaHome(exe), "cores") };
            if (!Directory.Exists(exe + ".home") && Path.GetFileName(exe) != "org.libretro.RetroArch") l.AddRange(new[] { "/usr/lib/libretro", "/usr/lib64/libretro", "/usr/lib/x86_64-linux-gnu/libretro", "/usr/local/lib/libretro" }); // from the package manager
            return l.ToArray();
        }
        public static bool IsCore(string rel) { return rel.Contains("/cores/"); }
        public static string RaPath(string exe, string path)
        {
            if (path.StartsWith("~/")) return Path.Combine(Directory.Exists(exe + ".home") ? exe + ".home" : Home, path.Substring(2));
            return path.StartsWith(":/") ? RaHome(exe) + path.Substring(1) : path;
        }

        // ---------- the emulators ----------

        /// How an emulator is called on Linux: the file it becomes when installed from here, its commands, its Flatpak, and what its AppImage's name begins with.
        class Here { public string Exe, Asset, Flat, Tips; public string[] Names; public string Image; }
        static readonly Dictionary<string, Here> Known = new Dictionary<string, Here>
        {
            { "retroarch", new Here { Exe = "RetroArch-Linux-x86_64.AppImage", Names = new[] { "retroarch" }, Flat = "org.libretro.RetroArch", Image = "retroarch" } },
            { "dolphin", new Here { Exe = "Dolphin.AppImage", Names = new[] { "dolphin-emu" /* never "dolphin", which is KDE's file manager */ }, Flat = "org.DolphinEmu.dolphin-emu", Image = "dolphin([-_. ](emu|x64|\\d)|\\.appimage)" } },
            { "melonds", new Here { Exe = "melonDS.AppImage", Asset = @"appimage-x86_64\.zip$", Names = new[] { "melonDS", "melonds" }, Flat = "net.kuribo64.melonDS", Image = "melonds" } },
            { "mgba", new Here { Exe = "mGBA.AppImage", Asset = @"appimage-x64\.appimage$", Names = new[] { "mgba-qt" }, Flat = "io.mgba.mGBA", Image = "mgba" } },
            { "azahar", new Here { Exe = "Azahar.AppImage", Asset = @"^azahar\.AppImage$", Names = new[] { "azahar" }, Flat = "org.azahar_emu.Azahar", Image = "azahar(?!-room)" } },
            { "cemu", new Here { Exe = "Cemu.AppImage", Asset = @"x86_64\.AppImage$", Names = new[] { "cemu", "Cemu" }, Flat = "info.cemu.Cemu", Image = "cemu" } },
            { "ppsspp", new Here { Exe = "PPSSPP.AppImage", Asset = @"x86_64\.AppImage$", Names = new[] { "ppsspp", "PPSSPPSDL", "PPSSPPQt", "ppsspp-sdl", "ppsspp-qt" }, Flat = "org.ppsspp.PPSSPP", Image = "ppsspp" } },
            { "mesen", new Here { Exe = "Mesen", Asset = @"_Linux_x64\.zip$", Names = new[] { "Mesen", "mesen" }, Image = "mesen", Tips = "It needs SDL2, which most systems already have." } },
            { "snes9x", new Here { Exe = "Snes9x.AppImage", Asset = @"x86_64\.AppImage$", Names = new[] { "snes9x-gtk" }, Flat = "com.snes9x.Snes9x", Image = "snes9x" } },
            { "rmg", new Here { Exe = "RMG.AppImage", Asset = @"Linux64.*\.AppImage$", Names = new[] { "RMG" }, Flat = "com.github.Rosalie241.RMG", Image = "rmg" } },
            { "ares", new Here { Exe = "ares", Names = new[] { "ares" }, Flat = "dev.ares.ares", Image = "ares" } },
            { "duckstation", new Here { Exe = "DuckStation.AppImage", Asset = @"^DuckStation-x64\.AppImage$", Names = new[] { "duckstation-qt" }, Flat = "org.duckstation.DuckStation", Image = "duckstation" } },
            { "pcsx2", new Here { Exe = "PCSX2.AppImage", Asset = @"linux-appimage-x64-Qt\.AppImage$", Names = new[] { "pcsx2-qt" }, Flat = "net.pcsx2.PCSX2", Image = "pcsx2" } },
            { "flycast", new Here { Exe = "Flycast.AppImage", Asset = @"^flycast-x86_64.*\.AppImage$", Names = new[] { "flycast" }, Flat = "org.flycast.Flycast", Image = "flycast" } },
            { "stella", new Here { Exe = "stella", Names = new[] { "stella" }, Flat = "io.github.stella_emu.Stella", Image = "stella" } },
            { "scummvm", new Here { Exe = "scummvm", Names = new[] { "scummvm" }, Flat = "org.scummvm.ScummVM", Image = "scummvm" } }
        };

        /// Turns the list of emulators, which is written for Windows, into the one for Linux.
        public static void Fit(Emu[] all)
        {
            foreach (var e in all)
            {
                var h = Known[e.Id];
                e.Exe = h.Exe; e.Own = ""; // an AppImage keeps its settings in the home folder
                if (h.Tips != null) e.Tips = (e.Tips + " " + h.Tips).Trim();
                e.Also = e.Also == "Linux" ? "Windows" : e.Also.Replace("macOS, Linux", "Windows, macOS").Replace("macOS and Linux", "Windows and macOS");
                if (e.From.StartsWith("github:")) e.Asset = h.Asset;
                if (e.Asset == null && e.From != "dolphin" && e.From != "retroarch")
                {
                    e.From = ""; // its makers have no file that runs on every Linux
                    e.Tips = (e.Tips + " Its makers offer no download that runs on every Linux. Get it from your system's app store or from Flathub, then press “Find my emulators”.").Trim();
                }
            }
        }

        /// Looks for installed emulators: commands, Flatpaks and AppImages.
        public static Dictionary<string, string> Detect()
        {
            var found = new Dictionary<string, string>();
            foreach (var k in Known)
            {
                string at = k.Value.Names.Select(Which).FirstOrDefault(x => x != null) ?? (k.Value.Flat == null ? null : Which(k.Value.Flat));
                if (at != null) found[k.Key] = at;
            }
            var roots = new List<string> { Path.Combine(Home, "Applications"), Path.Combine(Home, "AppImages"), Path.Combine(Home, ".local/bin"), Path.Combine(Home, "bin"), Path.Combine(Home, "Games"), Path.Combine(Home, "Emulation/tools"), Path.Combine(Home, "Emulators"), Path.Combine(Place, "Emulators"),
                Folder(Environment.SpecialFolder.Desktop), Path.Combine(Home, "Downloads"), "/opt", Home };
            var clock = Stopwatch.StartNew(); var seen = new HashSet<string>();
            foreach (var root in roots.Where(r => r != ""))
            {
                var queue = new Queue<KeyValuePair<string, int>>(); queue.Enqueue(new KeyValuePair<string, int>(root, 0));
                while (queue.Count > 0 && found.Count < Known.Count && clock.Elapsed.TotalSeconds < 20)
                {
                    var at = queue.Dequeue();
                    if (!Directory.Exists(at.Key) || !seen.Add(at.Key + "|" + at.Value)) continue;
                    try
                    {
                        foreach (var f in Directory.GetFiles(at.Key).OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase))
                        {
                            string name = Path.GetFileName(f); bool image = name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase);
                            foreach (var k in Known.Where(k => !found.ContainsKey(k.Key)))
                                if ((image ? Regex.IsMatch(name, "^" + k.Value.Image, RegexOptions.IgnoreCase) : k.Value.Names.Contains(name)) && Runs(f) && IsProgram(f)) found[k.Key] = f;
                        }
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    if (at.Value >= 2) continue;
                    foreach (var sub in Scanner.SubFolders(at.Key)) if (!Path.GetFileName(sub).StartsWith(".")) queue.Enqueue(new KeyValuePair<string, int>(sub, at.Value + 1));
                }
            }
            return found;
        }

        /// Flatpak gives each app folders of its own: "config", "data" and "cache". Null when this isn't a Flatpak.
        static string Box(string id, string exe) { string app = Known[id].Flat; return app != null && exe != null && Path.GetFileName(exe) == app ? Path.Combine(Home, ".var/app", app) : null; }
        /// Where an emulator keeps a settings file.
        public static string Setting(string id, string exe, string file) { string b = Box(id, exe); return Path.Combine(b == null ? Config : Path.Combine(b, "config"), file); }
        public static string CemuDisk(string exe) { string b = Box("cemu", exe); return Path.Combine(b == null ? Share : Path.Combine(b, "data"), "Cemu/mlc01"); }
        public static List<string> DolphinCovers(string exe) { string b = Box("dolphin", exe); return new List<string> { Path.Combine(b == null ? Xdg("XDG_CACHE_HOME", ".cache") : Path.Combine(b, "cache"), "dolphin-emu/GameCovers") }; }
        // ---------- the desktop ----------

        static string Folder(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }

        public static void Open(string what)
        {
            string x = Which("xdg-open");
            if (x == null) throw new UserError("Nothing here can open that, because xdg-open isn't installed. The address is " + what);
            Free(x, what);
        }
        /// Shows a file in the file manager, or at least the folder it is in.
        public static void Show(string file)
        {
            string bus = Which("dbus-send"), said, uri = string.Concat(Encoding.UTF8.GetBytes(file).Select(b => b < 128 && (char.IsLetterOrDigit((char)b) || "/._-~".IndexOf((char)b) >= 0) ? ((char)b).ToString() : "%" + b.ToString("X2")));
            if (bus != null && Run(bus, 4000, out said, "--session", "--print-reply", "--dest=org.freedesktop.FileManager1", "--type=method_call", "/org/freedesktop/FileManager1", "org.freedesktop.FileManager1.ShowItems", "array:string:file://" + uri, "string:") == 0) return;
            string gdbus = Which("gdbus");
            if (gdbus != null && Run(gdbus, 4000, out said, "call", "--session", "--dest", "org.freedesktop.FileManager1", "--object-path", "/org/freedesktop/FileManager1", "--method", "org.freedesktop.FileManager1.ShowItems", "['file://" + uri + "']", "") == 0) return;
            Open(Path.GetDirectoryName(file));
        }
        public static void Recycle(string dir)
        {
            string gio = Which("gio"), put = Which("trash-put"), kio = Which("kioclient") ?? Which("kioclient6") ?? Which("kioclient5"), said; // the last is KDE's
            if (gio != null && Run(gio, 60000, out said, "trash", dir) == 0) return;
            if (put != null && Run(put, 60000, out said, dir) == 0) return;
            if (kio != null && Run(kio, 60000, out said, "--noninteractive", "move", dir, "trash:/") == 0 && !Directory.Exists(dir)) return;
            throw new UserError("The program is gone, but the wastebasket couldn't be used, so its saves are still in " + dir + ".");
        }

        /// Adds the library to the list of apps, and to the desktop where there is one.
        public static void Shortcut()
        {
            string exe = self != "" ? self : Environment.ProcessPath, icon = Path.Combine(Share, "icons/hicolor/256x256/apps/hexs-library.png");
            Directory.CreateDirectory(Path.GetDirectoryName(icon));
            using (var from = Assembly.GetExecutingAssembly().GetManifestResourceStream("hex.png")) using (var to = File.Create(icon)) from.CopyTo(to);
            string quoted = "\"" + Regex.Replace(exe, "([\"`$\\\\])", "\\$1").Replace("\\", "\\\\").Replace("%", "%%") + "\"";
            string text = "[Desktop Entry]\nType=Application\nName=Hex's Library\nComment=One place for all your emulator games\nExec=" + quoted + "\nIcon=" + icon + "\nTerminal=false\nCategories=Game;Emulator;\n";
            string apps = Path.Combine(Share, "applications"), desk = Folder(Environment.SpecialFolder.DesktopDirectory);
            Directory.CreateDirectory(apps);
            File.WriteAllText(Path.Combine(apps, "hexs-library.desktop"), text);
            if (desk == "" || !Directory.Exists(desk) || desk == Home) return;
            string link = Path.Combine(desk, "hexs-library.desktop");
            File.WriteAllText(link, text); Ready(link);
        }

        // ---------- the file windows ----------

        /// Turns "Pictures|*.png;*.jpg" into what each of the two file windows wants to hear.
        public static List<string> Choose(string title, string filter, string folder, bool many, bool dirs)
        {
            string zenity = Which("zenity"), kdialog = Which("kdialog"), said;
            bool kde = Env("XDG_CURRENT_DESKTOP").IndexOf("KDE", StringComparison.OrdinalIgnoreCase) >= 0;
            if (zenity == null && kdialog == null) throw new UserError("I can't open a file window, because neither zenity nor kdialog is installed. Install one of them with your system's app store, then try again.");
            if (folder == "" || !Directory.Exists(folder)) folder = Home;
            var kinds = new List<string[]>(); var bits = filter.Split('|');
            for (int i = 0; i + 1 < bits.Length; i += 2) kinds.Add(new[] { bits[i], string.Join(" ", bits[i + 1].Split(';').Select(p => p == "*.*" ? "*" : p).SelectMany(p => new[] { p, p.ToUpperInvariant() }).Distinct()) });
            var a = new List<string>(); int code;
            if (kdialog != null && (kde || zenity == null))
            {
                a.AddRange(new[] { "--title", title });
                if (dirs) a.AddRange(new[] { "--getexistingdirectory", folder });
                else { if (many) a.AddRange(new[] { "--multiple", "--separate-output" }); a.AddRange(new[] { "--getopenfilename", folder, string.Join("|", kinds.Select(k => k[0] + " (" + k[1] + ")")) }); }
                code = Run(kdialog, 0, out said, a.ToArray());
            }
            else
            {
                a.AddRange(new[] { "--file-selection", "--title=" + title, "--filename=" + In(folder) });
                if (dirs) a.Add("--directory"); else a.AddRange(kinds.Select(k => "--file-filter=" + k[0] + " | " + k[1]));
                if (many) a.AddRange(new[] { "--multiple", "--separator=\n" });
                code = Run(zenity, 0, out said, a.ToArray());
            }
            if (code != 0) return new List<string>(); // closed without choosing
            return said.Split('\n').Where(l => l.StartsWith("/")).ToList();
        }
    }

    public static partial class App
    {
        /// Linux puts a new window in front by itself.
        public static void BringForward(Process p) { }
        static void MakeShortcut() { Os.Shortcut(); }
        static string PickFile(string title, string filter, string folder = "") { return Os.Choose(title, filter, folder, false, false).FirstOrDefault(); }
        static List<string> PickFiles(string title, string filter) { return Os.Choose(title, filter, Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), true, false); }
        static string PickFolder(string say = "Choose a folder that holds your games", bool mayMake = false) { return Os.Choose(say, "", "", false, true).FirstOrDefault(); }
    }
}

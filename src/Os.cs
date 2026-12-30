// The things that differ between Windows and Linux. This is the Windows side; the Linux one is linux/Os.cs.
#if !LINUX
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;

namespace HexsLibrary
{
    public static class Os
    {
        public const string Id = "windows", Name = "Windows", Guard = "Microsoft Defender";
        public const string Programs = "Programs|*.exe";       // what the file window shows when a program is wanted
        public const string Core = "_libretro.dll";            // how the files of RetroArch's cores end
        public const string CoreSite = "https://buildbot.libretro.com/nightly/windows/x86_64/latest/";
        public const string RetroArch = "/windows/x86_64/RetroArch.7z", Dolphin = "Windows x64";

        // ---------- paths ----------

        /// A folder with a single slash at its end, so that what is inside it can be told from what only starts the same.
        public static string In(string dir) { return dir.TrimEnd('\\') + "\\"; }
        public static bool Under(string path, string dir) { return path.StartsWith(In(dir), StringComparison.OrdinalIgnoreCase); }
        /// A folder without a slash at its end, unless it is a whole drive.
        public static string Bare(string dir) { return dir.Length > 3 ? dir.TrimEnd('\\') : dir; }

        /// A folder as an emulator wrote it down, in the way this program writes it.
        public static string Neat(string raw) { return raw.Trim().Replace(@"\\", @"\").Replace('/', '\\').TrimEnd('\\'); }
        public static bool Fine(string dir) { return true; }
        public static string Disk(string dir) { return Path.GetPathRoot(dir); }

        // ---------- programs ----------

        public static bool IsProgram(string file) { return file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase); }
        public static void Ready(string file) { }
        /// The parts of an emulator that an update always replaces.
        public static bool Part(string rel) { string x = Path.GetExtension(rel).ToLowerInvariant(); return x == ".exe" || x == ".dll"; }

        public static string Stem(string exe) { return Path.GetFileNameWithoutExtension(exe); }
        public static string Wanted(Emu e) { return e.Exe; }
        public static string Filter(Emu e) { return e.Name + "|" + e.Exe + "|" + Programs; }

        /// Where a RetroArch keeps its playlists and pictures, where it gets cores from, and where a new one goes.
        public static string RaHome(string exe) { return Path.GetDirectoryName(exe); }
        public static string[] RaCores(string exe) { return new[] { Path.Combine(Path.GetDirectoryName(exe), "cores") }; }

        public static bool IsCore(string rel) { return rel.StartsWith("cores\\", StringComparison.OrdinalIgnoreCase); }
        /// RetroArch writes places inside its own folder as ":\something".
        public static string RaPath(string exe, string path) { return path.StartsWith(@":\") ? RaHome(exe) + path.Substring(1) : path; }

        public static List<string> DolphinCovers(string exe)
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), roam = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var l = new List<string> { docs + @"\Dolphin Emulator\Cache\GameCovers", roam + @"\Dolphin Emulator\Cache\GameCovers" };
            if (exe != null) l.Insert(0, Path.GetDirectoryName(exe) + @"\User\Cache\GameCovers");
            return l;
        }

        // ---------- the desktop ----------

        public static Process Launch(string exe, string args) { return Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }); }
        /// Why a program could not start, when the system can tell. Windows shows that by itself.
        public static string Why(string exe, int code) { return null; }
        public static void Open(string what) { Process.Start(what); }
        public static void Show(string file) { Process.Start("explorer.exe", "/select,\"" + file + "\""); }
        public static void Recycle(string dir) { Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(dir, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); }
    }
}
#endif

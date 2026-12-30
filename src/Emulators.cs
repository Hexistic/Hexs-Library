// What each console and emulator is, where to find it, and how to start a game in it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace HexsLibrary
{
    public class Sys
    {
        public string Id, Name, Libretro;
        public string[] Ext, Hints, Cores;
        public Sys(string id, string name, string libretro, string ext, string hints, string cores)
        {
            Id = id; Name = name; Libretro = libretro;
            Ext = Split(ext); Hints = Split(hints); Cores = Split(cores);
        }
        static string[] Split(string s) { return s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }
    }

    public static class Systems
    {
        // id, name, libretro database name, extensions that settle it, folder-name hints, RetroArch cores in order of preference
        public static readonly Sys[] All =
        {
            new Sys("gb", "Game Boy", "Nintendo - Game Boy", "gb", "gb gameboy dmg", "gambatte mgba sameboy gearboy"),
            new Sys("gbc", "Game Boy Color", "Nintendo - Game Boy Color", "gbc", "gbc gameboycolor", "gambatte mgba sameboy gearboy"),
            new Sys("gba", "Game Boy Advance", "Nintendo - Game Boy Advance", "gba agb", "gba gameboyadvance", "mgba vba_next vbam gpsp"),
            new Sys("nds", "Nintendo DS", "Nintendo - Nintendo DS", "nds dsi srl", "nds ds nintendods", "melondsds melonds desmume"),
            new Sys("3ds", "Nintendo 3DS", "Nintendo - Nintendo 3DS", "3ds cci cxi 3dsx zcci zcxi z3dsx", "3ds n3ds nintendo3ds", "azahar citra"),
            new Sys("gc", "GameCube", "Nintendo - GameCube", "gcm", "gc gcn gamecube ngc", "dolphin"),
            new Sys("wii", "Wii", "Nintendo - Wii", "wbfs wad", "wii nintendowii", "dolphin"),
            new Sys("wiiu", "Wii U", "Nintendo - Wii U", "wud wux wua rpx wuhb", "wiiu nintendowiiu", ""),
            new Sys("nes", "NES", "Nintendo - Nintendo Entertainment System", "nes fds unf", "nes famicom", "mesen nestopia fceumm quicknes"),
            new Sys("snes", "Super Nintendo", "Nintendo - Super Nintendo Entertainment System", "sfc smc", "snes sfc superfamicom supernintendo", "snes9x bsnes mesen-s"),
            new Sys("n64", "Nintendo 64", "Nintendo - Nintendo 64", "n64 z64 v64", "n64 nintendo64", "mupen64plus_next parallel_n64"),
            new Sys("md", "Mega Drive / Genesis", "Sega - Mega Drive - Genesis", "md gen smd 32x", "megadrive genesis md", "genesis_plus_gx picodrive blastem"),
            new Sys("sms", "Master System", "Sega - Master System - Mark III", "sms", "sms mastersystem", "genesis_plus_gx smsplus gearsystem"),
            new Sys("gg", "Game Gear", "Sega - Game Gear", "gg", "gg gamegear", "genesis_plus_gx gearsystem"),
            new Sys("saturn", "Saturn", "Sega - Saturn", "", "saturn segasaturn", "mednafen_saturn kronos yabause"),
            new Sys("dc", "Dreamcast", "Sega - Dreamcast", "gdi cdi", "dc dreamcast", "flycast"),
            new Sys("ps1", "PlayStation", "Sony - PlayStation", "psexe", "ps1 psx playstation", "swanstation mednafen_psx_hw mednafen_psx pcsx_rearmed"),
            new Sys("ps2", "PlayStation 2", "Sony - PlayStation 2", "", "ps2 playstation2", "pcsx2"),
            new Sys("psp", "PSP", "Sony - PlayStation Portable", "cso", "psp", "ppsspp"),
            new Sys("pce", "PC Engine", "NEC - PC Engine - TurboGrafx 16", "pce", "pce pcengine turbografx16 tg16", "mednafen_pce mednafen_pce_fast"),
            new Sys("a26", "Atari 2600", "Atari - 2600", "a26", "atari2600 a26", "stella stella2014"),
            new Sys("a78", "Atari 7800", "Atari - 7800", "a78", "atari7800 a78", "prosystem"),
            new Sys("ws", "WonderSwan", "Bandai - WonderSwan Color", "ws wsc", "wonderswan wonderswancolor wsc", "mednafen_wswan"),
            new Sys("vb", "Virtual Boy", "Nintendo - Virtual Boy", "vb vboy", "virtualboy vb", "mednafen_vb"),
            // Home computers and small game systems, since 3.0.
            new Sys("zx", "ZX Spectrum", "Sinclair - ZX Spectrum", "tap tzx z80 sna", "zx zxspectrum spectrum sinclairzxspectrum", "fuse"),
            new Sys("cpc", "Amstrad CPC", "Amstrad - CPC", "cdt", "cpc amstradcpc amstrad", "cap32"),
            new Sys("c64", "Commodore 64", "Commodore - 64", "d64 t64", "c64 commodore64", "vice_x64"),
            new Sys("msx", "MSX", "Microsoft - MSX", "mx1 mx2", "msx msx1 msx2", "bluemsx fmsx"),
            new Sys("sg1000", "SG-1000", "Sega - SG-1000", "sg", "sg1000 segasg1000", "genesis_plus_gx gearsystem bluemsx"),
            new Sys("arduboy", "Arduboy", "Arduboy Inc - Arduboy", "arduboy", "arduboy", "ardens arduous"),
            new Sys("wasm4", "WASM-4", "WASM-4", "", "wasm4", "wasm4"),
            new Sys("scummvm", "ScummVM", "ScummVM", "scummvm", "", ""),
            new Sys("arcade", "Arcade", "FBNeo - Arcade Games", "", "arcade mame fbneo fba", "fbneo mame"),
        };
        public static Sys Get(string id) { return All.FirstOrDefault(s => s.Id == id); }
        public static Sys ByLibretro(string name) { return All.FirstOrDefault(s => s.Libretro.Equals(name, StringComparison.OrdinalIgnoreCase)); }

        // Formats shared by several consoles: decided by the file itself, then by the folder it sits in.
        public static readonly HashSet<string> Shared = new HashSet<string> { "iso", "rvz", "wia", "gcz", "ciso", "chd", "cue", "m3u", "pbp", "zip", "7z", "bin", "dol", "elf", "dsk", "rom", "prg", "crt", "hex", "wasm" };
        /// Endings that also stand for other things. They count only in a folder that is named after the console.
        public static bool Fits(string ext, string sys)
        {
            switch (ext)
            {
                case "dsk": return sys == "cpc" || sys == "msx" || sys == "zx";
                case "rom": return sys == "msx";
                case "prg": case "crt": return sys == "c64";
                case "hex": return sys == "arduboy";
                case "wasm": return sys == "wasm4";
                default: return true;
            }
        }

        public static Sys FromFolder(string path, string root)
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(path));
            string stop = (Path.GetDirectoryName(root) ?? "").TrimEnd(Path.DirectorySeparatorChar);
            while (dir != null && !dir.FullName.TrimEnd(Path.DirectorySeparatorChar).Equals(stop, StringComparison.OrdinalIgnoreCase))
            {
                string n = dir.Name;
                var byName = ByLibretro(n);
                if (byName != null) return byName;
                n = Regex.Replace(n.ToLowerInvariant(), @"[^a-z0-9]|roms?$|games$", "");
                n = Regex.Replace(n, "(roms?|games)$", "");
                var hit = All.FirstOrDefault(s => s.Hints.Contains(n));
                if (hit != null) return hit;
                dir = dir.Parent;
            }
            return null;
        }
    }

    public class Emu
    {
        public string Id, Name, Exe;
        public string[] Plays;
        // since 2.6, for the Emulator Center
        public string Dev, Site, From;       // From: "github:owner/name", "dolphin" or "retroarch"
        public string Asset, Stamp;          // which file of a release is the one for Windows, and where its version is in the name when the release doesn't say
        public string Also, License, About, Tips = "", Compat = "";
        public string[] Files = new string[0]; // formats it opens; empty when that isn't known
        public string Own = "";              // what makes a copy keep its settings beside it: "file:name" or "dir:name"
        public bool Late;                    // came with 2.6; never takes over from an emulator that already plays a console
    }

    public static class Emulators
    {
        static string[] W(string s) { return s.Split(' '); }

        public static readonly Emu[] All =
        {
            new Emu { Id = "retroarch", Name = "RetroArch", Exe = "retroarch.exe", Plays = new string[0], // depends on installed cores
                Dev = "The Libretro team", Site = "https://www.retroarch.com", From = "retroarch", Also = "macOS, Linux, Android and iOS", License = "GPL-3.0",
                About = "One program for many consoles. Each console is played by a “core”, a small add-on you get separately, so it can cover nearly everything on your shelves.",
                Tips = "It comes without cores. Once it is connected, this page can get the ones your games need.", Compat = "https://docs.libretro.com/" },
            new Emu { Id = "dolphin", Name = "Dolphin", Exe = "Dolphin.exe", Plays = W("gc wii"), Files = W("iso gcm rvz wbfs ciso gcz wia wad dol elf m3u"), Own = "file:portable.txt",
                Dev = "The Dolphin Emulator Project", Site = "https://dolphin-emu.org", From = "dolphin", Also = "macOS, Linux and Android", License = "GPL-2.0 or later",
                About = "Plays GameCube and Wii games, with sharper pictures than the consoles could manage and support for many controllers.", Compat = "https://dolphin-emu.org/compat/" },
            new Emu { Id = "melonds", Name = "melonDS", Exe = "melonDS.exe", Plays = W("nds"), Files = W("nds srl dsi zip 7z"),
                Dev = "The melonDS team", Site = "https://melonds.kuribo64.net", From = "github:melonDS-emu/melonDS", Asset = @"windows-x86_64\.zip$", Also = "macOS and Linux", License = "GPL-3.0",
                About = "Plays Nintendo DS games, with both screens laid out the way you like and local multiplayer." },
            new Emu { Id = "mgba", Name = "mGBA", Exe = "mGBA.exe", Plays = W("gba gbc gb"), Files = W("gba agb gbc gb zip 7z"), Own = "file:portable.ini",
                Dev = "Vicki Pfau (endrift)", Site = "https://mgba.io", From = "github:mgba-emu/mgba", Asset = @"win64\.7z$", Also = "macOS and Linux", License = "MPL-2.0",
                About = "Plays Game Boy Advance, Game Boy Color and Game Boy games. Light, quick to start and accurate." },
            new Emu { Id = "azahar", Name = "Azahar", Exe = "azahar.exe", Plays = W("3ds"), Files = W("3ds cci cxi 3dsx zcci zcxi z3dsx"), Own = "dir:user",
                Dev = "The Azahar team", Site = "https://azahar-emu.org", From = "github:azahar-emu/azahar", Asset = @"windows-msvc-[\d.]+\.zip$", Also = "macOS, Linux and Android", License = "GPL-3.0",
                About = "Plays Nintendo 3DS games. It carries on the work of the Citra emulator.", Tips = "It only opens decrypted games." },
            new Emu { Id = "cemu", Name = "Cemu", Exe = "Cemu.exe", Plays = W("wiiu"), Files = W("wud wux wua rpx wuhb iso"), Own = "dir:portable",
                Dev = "Team Cemu", Site = "https://cemu.info", From = "github:cemu-project/Cemu", Asset = @"windows-x64\.zip$", Also = "macOS and Linux", License = "MPL-2.0",
                About = "Plays Wii U games, with support for graphics packs that change resolution and more.", Compat = "https://wiki.cemu.info/wiki/Main_Page" },

            new Emu { Id = "ppsspp", Name = "PPSSPP", Exe = "PPSSPPWindows64.exe", Late = true, Plays = W("psp"), Files = W("iso cso pbp chd elf prx"),
                Dev = "Henrik Rydgård and contributors", Site = "https://www.ppsspp.org", From = "github:hrydgard/ppsspp", Asset = @"Windows-x64\.zip$", Also = "macOS, Linux, Android and iOS", License = "GPL-2.0 or later",
                About = "Plays PSP games in high resolution. No system files from a real PSP are needed.", Compat = "https://report.ppsspp.org/games" },
            new Emu { Id = "mesen", Name = "Mesen", Exe = "Mesen.exe", Late = true, Plays = W("nes snes sms gg pce gbc gb gba ws"), Files = W("nes fds unf sfc smc sms gg pce gbc gb gba agb ws wsc cue zip 7z"), Own = "file:settings.json",
                Dev = "Sour", Site = "https://www.mesen.ca", From = "github:SourMesen/Mesen2", Asset = @"_Windows\.zip$", Also = "macOS and Linux", License = "GPL-3.0",
                About = "One very accurate program for NES, Super Nintendo, Master System, Game Gear, PC Engine and the Game Boy family.",
                Tips = "Game Boy Advance games need a BIOS file from your own console, and Famicom Disk System games do too." },
            new Emu { Id = "snes9x", Name = "Snes9x", Exe = "snes9x-x64.exe", Late = true, Plays = W("snes"), Files = W("sfc smc zip"),
                Dev = "The Snes9x team", Site = "https://www.snes9x.com", From = "github:snes9xgit/snes9x", Asset = @"win32-x64\.zip$", Also = "macOS and Linux", License = "Snes9x licence, free for personal use",
                About = "A long-running Super Nintendo emulator that is light and plays nearly everything." },
            new Emu { Id = "rmg", Name = "Rosalie's Mupen GUI", Exe = "RMG.exe", Late = true, Plays = W("n64"), Files = W("n64 z64 v64 zip 7z"),
                Dev = "Rosalie", Site = "https://github.com/Rosalie241/RMG", From = "github:Rosalie241/RMG", Asset = @"Portable-Windows64.*\.zip$", Also = "Linux", License = "GPL-3.0",
                About = "Plays Nintendo 64 games using mupen64plus, with a window that makes it easy to set up." },
            new Emu { Id = "ares", Name = "ares", Exe = "ares.exe", Late = true, Plays = W("md sms gg pce nes snes n64 gbc gb"), Files = W("md gen smd 32x bin sms gg pce nes sfc smc n64 z64 v64 gbc gb zip"), Own = "file:settings.bml",
                Dev = "The ares team, begun by Near", Site = "https://ares-emu.net", From = "github:ares-emulator/ares", Asset = @"^ares-windows-x64\.zip$", Also = "macOS and Linux", License = "ISC",
                About = "Plays Mega Drive, Master System, Game Gear, PC Engine, NES, Super Nintendo, Nintendo 64 and Game Boy games, with accuracy put first." },
            new Emu { Id = "duckstation", Name = "DuckStation", Exe = "duckstation-qt-x64-ReleaseLTCG.exe", Late = true, Plays = W("ps1"), Files = W("cue bin iso img chd pbp m3u psexe"), Own = "file:portable.txt",
                Dev = "Stenzek", Site = "https://github.com/stenzek/duckstation", From = "github:stenzek/duckstation", Asset = @"^duckstation-windows-x64-release\.zip$", Stamp = "date", Also = "macOS, Linux and Android", License = "CC BY-NC-ND 4.0",
                About = "Plays PlayStation games, quickly and with cleaner 3D than the console.", Tips = "It needs a PlayStation BIOS file from your own console. It asks for one the first time it opens." },
            new Emu { Id = "pcsx2", Name = "PCSX2", Exe = "pcsx2-qt.exe", Late = true, Plays = W("ps2"), Files = W("iso chd cso bin elf"), Own = "file:portable.ini",
                Dev = "The PCSX2 team", Site = "https://pcsx2.net", From = "github:PCSX2/pcsx2", Asset = @"windows-x64-Qt\.7z$", Also = "macOS and Linux", License = "GPL-3.0 or later",
                About = "Plays PlayStation 2 games, in far higher resolution than the console.", Tips = "It needs a PlayStation 2 BIOS file from your own console. It asks for one the first time it opens.", Compat = "https://pcsx2.net/compat/" },
            new Emu { Id = "flycast", Name = "Flycast", Exe = "flycast.exe", Late = true, Plays = W("dc"), Files = W("gdi cdi chd cue m3u"),
                Dev = "flyinghead and contributors", Site = "https://www.flyca.st", From = "github:flyinghead/flycast", Asset = @"^flycast-win64-.*\.zip$", Also = "macOS, Linux, Android and iOS", License = "GPL-2.0",
                About = "Plays Dreamcast games. A real console's BIOS isn't needed for most of them." },
            new Emu { Id = "stella", Name = "Stella", Exe = "Stella.exe", Late = true, Plays = W("a26"), Files = W("a26 bin zip"),
                Dev = "The Stella team, begun by Bradford W. Mott", Site = "https://stella-emu.github.io", From = "github:stella-emu/stella", Asset = @"-windows\.zip$", Stamp = @"^Stella-([\d.]+[a-z]?)-", Also = "macOS and Linux", License = "GPL-2.0",
                About = "The long-standing Atari 2600 emulator, with paddles, joysticks and the look of an old television." },
            new Emu { Id = "scummvm", Name = "ScummVM", Exe = "scummvm.exe", Late = true, Plays = W("scummvm"), Files = W("scummvm"), Own = "file:scummvm.ini",
                Dev = "The ScummVM team", Site = "https://www.scummvm.org", From = "scummvm", Also = "macOS, Linux, Android, iOS and many more", License = "GPL-3.0 or later",
                About = "Plays classic adventure and role-playing games from their original files, by standing in for the programs they came with.",
                Tips = "The Game Store has adventure games whose owners made them free. A game of your own shows up here when its folder holds an empty text file ending in .scummvm.", Compat = "https://www.scummvm.org/compatibility/" },
        };
#if LINUX
        static Emulators() { Os.Fit(All); }
#endif
        public static Emu Get(string id) { return All.FirstOrDefault(e => e.Id == id); }

        // ---------- which emulator plays what ----------

        static readonly Dictionary<string, KeyValuePair<DateTime, HashSet<string>>> cores = new Dictionary<string, KeyValuePair<DateTime, HashSet<string>>>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, KeyValuePair<DateTime, bool>> there = new Dictionary<string, KeyValuePair<DateTime, bool>>(StringComparer.OrdinalIgnoreCase);

        /// Look at the disk again rather than trusting what was seen a moment ago.
        public static void Forget() { lock (App.Gate) { cores.Clear(); there.Clear(); } }

        /// Whether a program is still there, asking the disk at most every few seconds.
        public static bool Exists(string path)
        {
            lock (App.Gate)
            {
                KeyValuePair<DateTime, bool> k;
                if (!there.TryGetValue(path, out k) || (DateTime.UtcNow - k.Key).TotalSeconds > 4)
                    there[path] = k = new KeyValuePair<DateTime, bool>(DateTime.UtcNow, File.Exists(path));
                return k.Value;
            }
        }

        static HashSet<string> Cores(string exe)
        {
            lock (App.Gate)
            {
                KeyValuePair<DateTime, HashSet<string>> k;
                // Re-read at most every few seconds so freshly downloaded cores show up.
                if (cores.TryGetValue(exe, out k) && (DateTime.UtcNow - k.Key).TotalSeconds < 5) return k.Value;
                var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var dir in Os.RaCores(exe).Where(Directory.Exists))
                    foreach (var f in Directory.GetFiles(dir, "*" + Os.Core))
                        found.Add(Path.GetFileName(f).Replace(Os.Core, ""));
                cores[exe] = new KeyValuePair<DateTime, HashSet<string>>(DateTime.UtcNow, found);
                return found;
            }
        }

        static string CorePath(Game g, Setup s)
        {
            if (s.core != "") return File.Exists(s.core) ? s.core : null;
            if (!string.IsNullOrEmpty(g.core) && File.Exists(g.core)) return g.core;
            var sys = Systems.Get(g.sys);
            if (sys == null) return null;
            var have = Cores(s.path);
            string must = Shop.Core(g), c = must != "" ? (have.Contains(must) ? must : null) : sys.Cores.FirstOrDefault(have.Contains);
            return c == null ? null : Os.RaCores(s.path).Select(d => Path.Combine(d, c + Os.Core)).FirstOrDefault(File.Exists) ?? Path.Combine(Os.RaCores(s.path)[0], c + Os.Core);
        }

        /// Everything that can start games: the connected emulators first, then the person's own extra setups.
        public static List<Setup> Setups()
        {
            lock (App.Gate)
            {
                var d = App.Data;
                string args;
                return All.Where(e => d.emus.ContainsKey(e.Id))
                    .Select(e => new Setup { id = e.Id, name = e.Name, kind = e.Id, path = d.emus[e.Id], args = d.emuArgs.TryGetValue(e.Id, out args) ? args : "" })
                    .Concat(d.setups).ToList();
            }
        }
        public static Setup Setup(string id) { return Setups().FirstOrDefault(s => s.id == id); }

        /// The consoles a setup can play, as far as can be told without looking at a game.
        public static string[] Covers(Setup s)
        {
            if (s.systems.Count > 0) return s.systems.ToArray();
            if (s.kind == "retroarch") { var have = Cores(s.path); return Systems.All.Where(y => y.Cores.Any(have.Contains)).Select(y => y.Id).ToArray(); }
            var e = Get(s.kind);
            return e == null ? new string[0] : e.Plays;
        }

        /// The ending of a game file, without the dot.
        public static string Ending(Game g) { try { return Path.GetExtension(g.path).TrimStart('.').ToLowerInvariant(); } catch (ArgumentException) { return ""; } }
        /// False only when it is known that this emulator doesn't open this kind of file.
        public static bool Reads(Setup s, Game g) { var e = Get(s.kind); return s.systems.Count > 0 || e == null || e.Files.Length == 0 || e.Files.Contains(Ending(g)); }

        static bool Opens(Setup s, Game g)
        {
            if (s.systems.Count > 0 && !s.systems.Contains(g.sys)) return false;
            if (Game.Packed(g.path) && s.kind != "retroarch") return false; // a file inside an archive
            if (s.kind == "custom") return true;
            if (s.kind == "retroarch") return CorePath(g, s) != null;
            var e = Get(s.kind);
            return e != null && e.Plays.Contains(g.sys) && (!e.Late || Reads(s, g));
        }

        /// Setups that can open this game, best first: single-console emulators, then the person's own, then RetroArch, then the ones added in 2.6, so nobody's usual choice changes by itself.
        public static string[] CanPlay(Game g, List<Setup> setups)
        {
            return setups.Where(s => Opens(s, g)).OrderBy(s => Shop.Fails(g, s.kind)).ThenBy(s => s.id == "retroarch" ? 1 : s.id == s.kind && Get(s.kind) != null && Get(s.kind).Late ? 2 : 0).Select(s => s.id).ToArray();
        }

        /// What is missing before this game can be played: a short label, an instruction and the page that helps; or null.
        public static string[] Need(Game g, string[] can, List<Setup> setups)
        {
            if (can.Length > 0)
            {
                var s = setups.First(x => x.id == Pick(g, can, setups));
                return Exists(s.path) ? null : new[] { s.name + " is missing", s.name + " has moved or been removed. In the Emulator Center you can show me where it is, or install it again.", Get(s.kind) == null ? "emulators" : "emulator/" + s.kind };
            }
            bool inside = Game.Packed(g.path), ra = setups.Any(s => s.kind == "retroarch");
            var sys = Systems.Get(g.sys);
            var own = inside ? null : All.FirstOrDefault(e => !e.Late && e.Plays.Contains(g.sys));
            if (own == null && !(ra && sys != null && sys.Cores.Length > 0) && !inside) own = All.FirstOrDefault(e => e.Late && e.Plays.Contains(g.sys) && e.Files.Contains(Ending(g)));
            if (own != null && own.Id == "scummvm") return new[] { "Needs ScummVM", "You don't have ScummVM yet, which plays adventure games like this one. Get it from the Emulator Center, or connect a copy you already have.", "emulator/scummvm" };
            if (own != null) return new[] { "Needs " + own.Name, "You don't have an emulator for this yet. " + own.Name + " plays " + g.sysName + " games: get it from the Emulator Center, or connect one you already have.", "emulator/" + own.Id };
            if (!ra) return new[] { "Needs RetroArch", "You don't have an emulator for this yet. RetroArch plays " + g.sysName + " games: get it from the Emulator Center, or connect one you already have.", "emulator/retroarch" };
            if (Shop.Core(g) != "") return new[] { "Needs a RetroArch core", "This game only runs in RetroArch's “" + Shop.Core(g) + "” core. The Emulator Center can get it for you.", "emulator/retroarch" };
            string core = sys == null || sys.Cores.Length == 0 ? null : sys.Cores[0].Replace('_', ' ');
            return new[] { "Needs a RetroArch core", core == null ? "RetroArch has no core for this one yet."
                : "RetroArch needs a core for " + sys.Name + ". The Emulator Center can get “" + core + "” for you.", "emulator/retroarch" };
        }
        public static string Pick(Game g) { var s = Setups(); return Pick(g, CanPlay(g, s), s); }

        /// The game's own choice, then the console's, then the first one that is still installed.
        public static string Pick(Game g, string[] can, List<Setup> setups)
        {
            if (can.Contains(g.emu)) return g.emu;
            string byConsole;
            lock (App.Gate) if (App.Data.sysEmu.TryGetValue(g.sys, out byConsole) && can.Contains(byConsole) && !Shop.Fails(g, setups.First(s => s.id == byConsole).kind)) return byConsole;
            return can.FirstOrDefault(c => Exists(setups.First(s => s.id == c).path)) ?? can.FirstOrDefault() ?? "";
        }

        public static string Arguments(Setup s, Game g, bool full)
        {
            string file = "\"" + g.path + "\"", more = s.args.Trim();
            if (s.kind == "custom")
            {
                if (more == "") return file;
                return more.Contains("{game}") ? more.Replace("\"{game}\"", "{game}").Replace("{game}", file) : more + " " + file;
            }
            if (more != "") more += " ";
            switch (s.kind)
            {
                case "retroarch": return more + (full ? "-f " : "") + "-L \"" + CorePath(g, s) + "\" " + file;
                case "dolphin": return more + "-b " + (full ? "-C Dolphin.Display.Fullscreen=True " : "") + "-e " + file;
                case "ppsspp": case "ares": case "mesen": return more + (full ? "--fullscreen " : "") + file;
                case "rmg": return more + (full ? "--fullscreen " : "") + "--quit-after-emulation " + file;
                case "snes9x": return more + (full && Os.Id == "windows" ? "-fullscreen " : "") + file; // the Linux one remembers this by itself
                case "duckstation": return more + "-batch " + (full ? "-fullscreen " : "") + "-- " + file;
                case "pcsx2": return more + "-batch " + (full ? "-fullscreen " : "") + (Ending(g) == "elf" ? "-elf " : "-- ") + file;
                case "flycast": return more + (full ? "-config window:fullscreen=yes " : "") + file;
                case "stella": return more + (Center.Ours(s.path) ? "-baseinappdir " : "") + (full ? "-fullscreen 1 " : "") + file; // our own copy keeps its settings beside it
                case "scummvm": return more + (full ? "--fullscreen " : "--no-fullscreen ") + "--path=\"" + Path.GetDirectoryName(g.path).TrimEnd(Path.DirectorySeparatorChar) + "\" --auto-detect";
                case "cemu": return more + (full ? "-f " : "") + "-g " + file;
                default: return more + (full ? "-f " : "") + file; // melonDS, mGBA, Azahar
            }
        }

        // ---------- finding installed emulators ----------

#if LINUX
        public static Dictionary<string, string> Detect() { return Os.Detect(); }
#else
        public static Dictionary<string, string> Detect()
        {
            var found = new Dictionary<string, string>();
            Func<Environment.SpecialFolder, string> sf = Environment.GetFolderPath;
            string home = sf(Environment.SpecialFolder.UserProfile), local = sf(Environment.SpecialFolder.LocalApplicationData);
            string x86 = sf(Environment.SpecialFolder.ProgramFilesX86);
            var roots = new List<string>
            {
                Path.Combine(x86, @"Steam\steamapps\common"), Path.Combine(home, @"scoop\apps"),
                Path.Combine(local, "Programs"), Path.Combine(local, @"Microsoft\WinGet\Packages"),
                sf(Environment.SpecialFolder.Desktop), Path.Combine(home, "Downloads"), sf(Environment.SpecialFolder.MyDocuments),
                sf(Environment.SpecialFolder.ApplicationData), local,
                sf(Environment.SpecialFolder.ProgramFiles), x86, home
            };
            foreach (var d in DriveInfo.GetDrives())
                if (d.IsReady && (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable)) roots.Add(d.RootDirectory.FullName);

            var clock = Stopwatch.StartNew();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var root in roots)
            {
                // Breadth first, so the shallowest copy of a program wins.
                var queue = new Queue<KeyValuePair<string, int>>();
                queue.Enqueue(new KeyValuePair<string, int>(root, 0));
                while (queue.Count > 0 && found.Count < All.Length && clock.Elapsed.TotalSeconds < 25)
                {
                    var at = queue.Dequeue();
                    if (!Directory.Exists(at.Key) || !seen.Add(at.Key + "|" + at.Value)) continue;
                    foreach (var e in All)
                    {
                        string exe = Path.Combine(at.Key, e.Exe);
                        if (!found.ContainsKey(e.Id) && File.Exists(exe)) found[e.Id] = exe;
                    }
                    if (at.Value >= 3) continue;
                    foreach (var sub in Scanner.SubFolders(at.Key)) queue.Enqueue(new KeyValuePair<string, int>(sub, at.Value + 1));
                }
            }
            return found;
        }
#endif

        // ---------- reading game folders from each emulator's own settings ----------

        public static void ImportFolders(string id, string exe)
        {
            string here = Path.GetDirectoryName(exe);
            string roam = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var dirs = new List<string>();
            try
            {
#if LINUX
                switch (id)
                {
                    case "dolphin": dirs.AddRange(Lines(@"^ISOPath\d+\s*=\s*(.+)$", Os.Setting(id, exe, "dolphin-emu/Dolphin.ini"))); break;
                    case "mgba": dirs.AddRange(Lines(@"^lastDirectory\s*=\s*(.+)$", Os.Setting(id, exe, "mgba/config.ini"))); break;
                    case "melonds": dirs.AddRange(Lines(@"^\s*LastROMFolder\s*=\s*[""']?(.+?)[""']?\s*$", Os.Setting(id, exe, "melonDS/melonDS.toml"), Os.Setting(id, exe, "melonDS/melonDS.ini"))); break;
                    case "azahar": dirs.AddRange(Lines(@"gamedirs\\\d+\\path\s*=\s*""?(.+?)""?\s*$", Os.Setting(id, exe, "azahar-emu/qt-config.ini"))); break;
                    case "retroarch": dirs.AddRange(Lines(@"^rgui_browser_directory\s*=\s*""(.+)""", Path.Combine(Os.RaHome(exe), "retroarch.cfg")).Select(d => Os.RaPath(exe, d))); break;
                    case "cemu": Cemu(dirs, Os.Setting(id, exe, "Cemu/settings.xml"), Os.CemuDisk(exe)); break;
                }
#else
                switch (id)
                {
                    case "dolphin":
                        dirs.AddRange(Lines(@"^ISOPath\d+\s*=\s*(.+)$", here + @"\User\Config\Dolphin.ini", docs + @"\Dolphin Emulator\Config\Dolphin.ini", roam + @"\Dolphin Emulator\Config\Dolphin.ini"));
                        break;
                    case "mgba":
                        dirs.AddRange(Lines(@"^lastDirectory\s*=\s*(.+)$", here + @"\config.ini", roam + @"\mGBA\config.ini"));
                        break;
                    case "melonds":
                        dirs.AddRange(Lines(@"^\s*LastROMFolder\s*=\s*[""']?(.+?)[""']?\s*$", here + @"\melonDS.toml", roam + @"\melonDS\melonDS.toml", here + @"\melonDS.ini", roam + @"\melonDS\melonDS.ini"));
                        break;
                    case "azahar":
                        dirs.AddRange(Lines(@"gamedirs\\\d+\\path\s*=\s*""?(.+?)""?\s*$", here + @"\user\config\qt-config.ini", roam + @"\Azahar\config\qt-config.ini"));
                        break;
                    case "retroarch":
                        dirs.AddRange(Lines(@"^rgui_browser_directory\s*=\s*""(.+)""", here + @"\retroarch.cfg", roam + @"\RetroArch\retroarch.cfg")
                            .Select(d => d.StartsWith(@":\") ? here + d.Substring(1) : d));
                        break;
                    case "cemu":
                        foreach (var f in new[] { here + @"\portable\settings.xml", here + @"\settings.xml", roam + @"\Cemu\settings.xml" })
                        {
                            if (!File.Exists(f)) continue;
                            var x = new XmlDocument { XmlResolver = null };
                            x.Load(f);
                            foreach (XmlNode n in x.SelectNodes("//GamePaths/Entry")) dirs.Add(n.InnerText);
                            var mlc = x.SelectSingleNode("//mlc_path");
                            string m = mlc != null && mlc.InnerText.Trim() != "" ? mlc.InnerText.Trim() : Path.Combine(Path.GetDirectoryName(f), "mlc01");
                            dirs.Add(Path.Combine(m, @"usr\title\00050000"));
                            break;
                        }
                        break;
                }
#endif
            }
            catch (XmlException) { }
            catch (IOException) { }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var raw in dirs)
            {
                string d = Os.Neat(raw);
                // Never import a whole drive or the whole user folder just because it was the last place browsed.
                if (d.Length < 4 || d.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(d) || !Directory.Exists(d)) continue;
                if (d.Equals(home, StringComparison.OrdinalIgnoreCase) || !Os.Fine(d)) continue;
                App.AddFolder(d);
            }
        }

#if LINUX
        static void Cemu(List<string> dirs, string settings, string disk)
        {
            if (!File.Exists(settings)) return;
            var x = new XmlDocument { XmlResolver = null };
            x.Load(settings);
            foreach (XmlNode n in x.SelectNodes("//GamePaths/Entry")) dirs.Add(n.InnerText);
            var mlc = x.SelectSingleNode("//mlc_path");
            dirs.Add(Path.Combine(mlc != null && mlc.InnerText.Trim() != "" ? mlc.InnerText.Trim() : disk, "usr/title/00050000"));
        }
#endif

        static IEnumerable<string> Lines(string pattern, params string[] files)
        {
            string f = files.FirstOrDefault(File.Exists);
            if (f == null) return new string[0];
            return File.ReadAllLines(f).Select(l => Regex.Match(l, pattern, RegexOptions.IgnoreCase)).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        }
    }
}

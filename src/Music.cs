// Soundtracks: music files the person already has. The library remembers where they are and reads their tags;
// it never copies, changes or deletes them, and never downloads any.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    public class Track
    {
        public string id = "", path = "", title = "", artist = "", album = "", added = "";
        public string game = "";    // the library game it belongs to, if any
        public bool linked;         // the game was chosen by hand, also when that is none
        public string art = "";     // fingerprint of the picture inside the file
        public double seconds;
        public int no;
        public long size, mtime;
        public List<string> edited = new List<string>(); // written by hand; reading the file again leaves these alone
    }

    public static class Music
    {
        public static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        { { ".mp3", "audio/mpeg" }, { ".m4a", "audio/mp4" }, { ".aac", "audio/aac" }, { ".flac", "audio/flac" }, { ".ogg", "audio/ogg" }, { ".oga", "audio/ogg" }, { ".opus", "audio/ogg" }, { ".wav", "audio/wav" } };

        static IEnumerable<string> Files(string dir, int depth)
        {
            string[] files;
            try { files = Directory.GetFiles(dir); } catch (Exception) { yield break; } // no permission, or it vanished
            foreach (var f in files) if (Types.ContainsKey(Path.GetExtension(f))) yield return f;
            if (depth < 8) foreach (var s in Scanner.SubFolders(dir)) foreach (var f in Files(s, depth + 1)) yield return f;
        }

        /// Looks through the music folders again, and at files that were added one by one.
        public static void Scan()
        {
            List<string> folders; HashSet<string> skip;
            lock (App.Gate) { folders = App.Data.musicFolders.ToList(); skip = new HashSet<string>(App.Data.musicSkip, StringComparer.OrdinalIgnoreCase); }
            Add(folders.Where(Directory.Exists).SelectMany(d => Files(d, 0)).Where(f => !skip.Contains(f)).ToList());
        }

        public static int Add(List<string> files)
        {
            Dictionary<string, Track> have;
            lock (App.Gate) have = App.Data.tracks.GroupBy(t => t.path.ToLowerInvariant()).ToDictionary(t => t.Key, t => t.First());
            int fresh = 0, done = 0;
            files = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            foreach (var f in files.Concat(have.Values.Select(t => t.path)).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            {
                if (++done % 25 == 0) App.Busy = "Reading soundtracks, " + done + " so far";
                FileInfo i;
                try { i = new FileInfo(f); if (!i.Exists) continue; } catch (Exception) { continue; }
                Track t;
                if (have.TryGetValue(f.ToLowerInvariant(), out t) && t.size == i.Length && t.mtime == i.LastWriteTimeUtc.Ticks) continue;
                var tag = Tags.Read(f, false);
                lock (App.Gate)
                {
                    if (t == null) // a file that was moved keeps its place in playlists
                    {
                        t = App.Data.tracks.FirstOrDefault(x => x.size == i.Length && Path.GetFileName(x.path).Equals(i.Name, StringComparison.OrdinalIgnoreCase) && !File.Exists(x.path));
                        if (t != null) t.path = f;
                    }
                    if (t == null)
                    {
                        if (App.Data.tracks.Count >= 50000) break;
                        t = new Track { id = App.Hash("track:" + f.ToLowerInvariant()), path = f, added = DateTime.UtcNow.ToString("o") };
                        App.Data.tracks.Add(t); fresh++;
                    }
                    have[f.ToLowerInvariant()] = t;
                    if (t.size != i.Length) t.seconds = 0;
                    t.size = i.Length; t.mtime = i.LastWriteTimeUtc.Ticks;
                    if (!t.edited.Contains("title")) t.title = tag.title != "" ? tag.title : FromName(f);
                    if (!t.edited.Contains("artist")) t.artist = tag.artist;
                    if (!t.edited.Contains("album")) t.album = tag.album;
                    if (tag.seconds > 0) t.seconds = Math.Round(tag.seconds, 1);
                    t.no = tag.no; t.art = tag.art;
                    App.Data.musicV++;
                }
            }
            Link();
            return fresh;
        }

        static string FromName(string f)
        {
            string n = Path.GetFileNameWithoutExtension(f).Replace('_', ' ');
            string s = Regex.Replace(n, @"^\s*(\d{1,2}[-.])?\d{1,3}\s*[-.)]?\s+", "").Trim();
            return s == "" ? n.Trim() : s;
        }

        static string GameKey(string s)
        {
            return Wishes.Key(Regex.Replace(s, @"\b(the )?(original|official|complete|full|video ?game|game)?\s*(sound ?tracks?|o\.?s\.?t\.?|gamerip|game ?music|sound version|score)\b|\b(original|official|complete)$", " ", RegexOptions.IgnoreCase).Trim(' ', '-', ':', '~'));
        }

        /// Ties tracks to games when the album or folder is named exactly like one game, on one console. Anything less certain is left to the person.
        public static void Link()
        {
            lock (App.Gate)
            {
                var by = new Dictionary<string, HashSet<string>>();
                foreach (var g in App.Data.games.Where(g => !g.hidden)) foreach (var t in new[] { g.title, g.official }.Where(t => t != ""))
                {
                    string k = Wishes.Key(t); HashSet<string> l;
                    if (k == "") continue;
                    if (!by.TryGetValue(k, out l)) by[k] = l = new HashSet<string>();
                    l.Add(g.id);
                }
                foreach (var t in App.Data.tracks.Where(t => !t.linked && t.game == ""))
                    foreach (var n in new[] { t.album, Path.GetFileName(Path.GetDirectoryName(t.path) ?? "") ?? "" }.Where(n => n != ""))
                    {
                        HashSet<string> l;
                        if (!by.TryGetValue(GameKey(n), out l) || l.Count != 1) continue;
                        t.game = l.First(); App.Data.musicV++;
                        break;
                    }
            }
        }

        public static Track Find(string id)
        {
            lock (App.Gate)
            {
                var t = App.Data.tracks.FirstOrDefault(x => x.id == id);
                if (t == null) throw new UserError("That track is no longer in your soundtracks.");
                return t;
            }
        }

        /// Sends a file a piece at a time, so skipping around in it works. Only files that were added can be asked for.
        public static bool Serve(HttpListenerContext c, string id)
        {
            string path;
            lock (App.Gate) path = App.Data.tracks.Where(t => t.id == id).Select(t => t.path).FirstOrDefault();
            string type;
            if (path == null || !Types.TryGetValue(Path.GetExtension(path), out type) || !File.Exists(path)) return false;
            return Send(c, path, type);
        }

        /// Sends a file, or the part of it that was asked for.
        public static bool Send(HttpListenerContext c, string path, string type)
        {
            using (var s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long from = 0, to = s.Length - 1;
                var m = Regex.Match(c.Request.Headers["Range"] ?? "", @"^bytes=(\d*)-(\d*)$");
                bool part = m.Success && (m.Groups[1].Value != "" || m.Groups[2].Value != "");
                if (part)
                {
                    long a, b;
                    bool hasA = long.TryParse(m.Groups[1].Value, out a), hasB = long.TryParse(m.Groups[2].Value, out b);
                    if (hasA) { from = a; if (hasB) to = Math.Min(b, to); } else from = Math.Max(0, s.Length - b);
                    if (from > to) { c.Response.StatusCode = 416; c.Response.Headers["Content-Range"] = "bytes */" + s.Length; c.Response.Close(); return true; }
                    c.Response.Headers["Content-Range"] = "bytes " + from + "-" + to + "/" + s.Length;
                }
                c.Response.StatusCode = part ? 206 : 200;
                c.Response.ContentType = type;
                c.Response.Headers["Accept-Ranges"] = "bytes";
                c.Response.Headers["Cache-Control"] = "no-store";
                c.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
                c.Response.ContentLength64 = to - from + 1;
                try
                {
                    s.Position = from;
                    var buf = new byte[65536];
                    for (long left = to - from + 1; left > 0;) { int n = s.Read(buf, 0, (int)Math.Min(buf.Length, left)); if (n == 0) break; c.Response.OutputStream.Write(buf, 0, n); left -= n; }
                    c.Response.Close();
                }
                catch (HttpListenerException) { c.Response.Abort(); } // the player moved on to another part
                catch (InvalidOperationException) { c.Response.Abort(); } // the file got shorter meanwhile
            }
            return true;
        }

        /// The picture inside a music file, by its fingerprint.
        public static byte[] Art(string key)
        {
            List<string> from;
            lock (App.Gate)
            {
                bool ok;
                if (App.Data.albumOk.TryGetValue(key, out ok) && !ok) return null; // it didn't pass the check
                from = App.Data.tracks.Where(t => t.art == key).Select(t => t.path).Take(3).ToList();
            }
            foreach (var f in from.Where(File.Exists)) { var t = Tags.Read(f, true); if (t.art == key && t.picture != null) return t.picture; }
            return null;
        }
    }

    /// Title, artist, album, number, length and picture out of a music file. Whatever isn't there stays empty.
    public class Tags
    {
        public string title = "", artist = "", album = "", composer = "", art = "";
        public int no;
        public double seconds;
        public byte[] picture;

        public static Tags Read(string file, bool keep)
        {
            var t = new Tags();
            try
            {
                using (var s = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    switch (Path.GetExtension(file).ToLowerInvariant())
                    {
                        case ".mp3": case ".aac": t.Mp3(s); break;
                        case ".flac": t.Flac(s); break;
                        case ".ogg": case ".oga": case ".opus": t.Ogg(s); break;
                        case ".m4a": t.Mp4(s, 0, s.Length, ""); break;
                        case ".wav": t.Wav(s); break;
                    }
            }
            catch (Exception) { } // damaged or unusual: it is still listed by its name
            if (t.artist == "") t.artist = t.composer;
            t.title = Tidy(t.title); t.artist = Tidy(t.artist); t.album = Tidy(t.album);
            if (t.seconds < 0 || t.seconds > 1e6 || double.IsNaN(t.seconds)) t.seconds = 0;
            if (t.picture != null && t.picture.Length > 64 && t.picture.Length < 20 << 20 && Museum.TypeOf(t.picture).StartsWith("image/"))
            {
                using (var sha = System.Security.Cryptography.SHA1.Create()) t.art = BitConverter.ToString(sha.ComputeHash(t.picture)).Replace("-", "").Substring(0, 16).ToLowerInvariant();
                if (!keep) t.picture = null;
            }
            else t.picture = null;
            return t;
        }

        static string Tidy(string s) { s = Regex.Replace(s ?? "", @"[\0-\x1f]+", " ").Trim(); return s.Length > 200 ? s.Substring(0, 200) : s; }
        static byte[] Take(Stream s, long n)
        {
            if (n < 0 || n > 32 << 20) throw new IOException("too large");
            var b = new byte[n];
            int at = 0, r;
            while (at < n && (r = s.Read(b, at, (int)n - at)) > 0) at += r;
            if (at < n) throw new EndOfStreamException();
            return b;
        }
        static long Big(byte[] b, int at, int n) { long v = 0; for (int i = 0; i < n; i++) v = v << 8 | b[at + i]; return v; }
        static long Small(byte[] b, int at, int n) { long v = 0; for (int i = n - 1; i >= 0; i--) v = v << 8 | b[at + i]; return v; }
        static string Latin(byte[] b, int at, int n) { return Encoding.GetEncoding(28591).GetString(b, at, n); }
        static int Number(string s) { var m = Regex.Match(s ?? "", @"^\s*(\d{1,4})"); return m.Success ? int.Parse(m.Value) : 0; }

        // ---------- MP3 ----------

        static long Syncsafe(byte[] b, int at) { return (b[at] & 127) << 21 | (b[at + 1] & 127) << 14 | (b[at + 2] & 127) << 7 | b[at + 3] & 127; }

        void Id3(byte[] b, int version, bool unsync)
        {
            if (unsync && version < 4) b = Desync(b);
            int at = 0, head = version == 2 ? 6 : 10;
            while (at + head <= b.Length && b[at] != 0)
            {
                string id = Latin(b, at, version == 2 ? 3 : 4);
                long n = version == 2 ? Big(b, at + 3, 3) : version == 4 ? Syncsafe(b, at + 4) : Big(b, at + 4, 4);
                int flags = version == 2 ? 0 : b[at + 9];
                at += head;
                if (n <= 0 || at + n > b.Length) break;
                var f = new byte[n];
                Array.Copy(b, at, f, 0, n);
                at += (int)n;
                if (version == 4) { if ((flags & 1) != 0 && f.Length > 4) f = f.Skip(4).ToArray(); if ((flags & 2) != 0) f = Desync(f); }
                if ((flags & (version == 4 ? 12 : version == 3 ? 192 : 0)) != 0) continue; // squeezed or locked
                switch (id)
                {
                    case "TIT2": case "TT2": title = Words(f); break;
                    case "TPE1": case "TP1": artist = Words(f); break;
                    case "TALB": case "TAL": album = Words(f); break;
                    case "TCOM": case "TCM": composer = Words(f); break;
                    case "TRCK": case "TRK": no = Number(Words(f)); break;
                    case "APIC": case "PIC":
                        int p = 1;
                        if (id == "PIC") p += 3; else { while (p < f.Length && f[p] != 0) p++; p++; }
                        int kind = f[p++];
                        if (f[0] == 1 || f[0] == 2) { while (p + 1 < f.Length && (f[p] != 0 || f[p + 1] != 0)) p += 2; p += 2; } else { while (p < f.Length && f[p] != 0) p++; p++; }
                        if (p < f.Length && (picture == null || kind == 3)) picture = f.Skip(p).ToArray();
                        break;
                }
            }
        }
        static byte[] Desync(byte[] b) { var m = new MemoryStream(); for (int i = 0; i < b.Length; i++) { m.WriteByte(b[i]); if (b[i] == 255 && i + 1 < b.Length && b[i + 1] == 0) i++; } return m.ToArray(); }
        static string Words(byte[] f)
        {
            string s = f[0] == 3 ? Encoding.UTF8.GetString(f, 1, f.Length - 1) : f[0] == 2 ? Encoding.BigEndianUnicode.GetString(f, 1, f.Length - 1)
                : f[0] == 1 ? f.Length > 2 && f[1] == 0xFE ? Encoding.BigEndianUnicode.GetString(f, 3, f.Length - 3) : f.Length > 2 ? Encoding.Unicode.GetString(f, 3, f.Length - 3) : "" : Encoding.GetEncoding(1252).GetString(f, 1, f.Length - 1);
            return string.Join(", ", s.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries));
        }

        static readonly int[] Rates1 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 }, Rates2 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160 }, Hertz = { 44100, 48000, 32000 };

        void Mp3(Stream s)
        {
            long start = 0;
            var h = Take(s, 10);
            if (Latin(h, 0, 3) == "ID3" && h[3] >= 2 && h[3] <= 4)
            {
                long n = Syncsafe(h, 6);
                start = 10 + n;
                var b = Take(s, n);
                if ((h[5] & 64) != 0 && h[3] > 2) b = b.Skip((int)(h[3] == 4 ? Syncsafe(b, 0) : Big(b, 0, 4) + 4)).ToArray();
                Id3(b, h[3], (h[5] & 128) != 0);
            }
            if (title == "" && s.Length > 138)
            {
                s.Position = s.Length - 128;
                var o = Take(s, 128);
                if (Latin(o, 0, 3) == "TAG")
                {
                    Func<int, string> old = at => Encoding.GetEncoding(1252).GetString(o, at, 30).Split('\0')[0].Trim();
                    title = old(3); if (artist == "") artist = old(33); if (album == "") album = old(63); if (no == 0 && o[125] == 0) no = o[126];
                }
            }
            s.Position = start;
            var f = Take(s, Math.Min(s.Length - start, 65536));
            for (int i = 0; i + 200 < f.Length; i++)
            {
                if (f[i] != 255 || (f[i + 1] & 0xE6) != 0xE2) continue; // the start of a layer 3 frame
                int v = f[i + 1] >> 3 & 3, rate = f[i + 2] >> 4, hz = f[i + 2] >> 2 & 3;
                if (v == 1 || rate == 0 || rate == 15 || hz == 3) continue;
                bool one = v == 3, mono = f[i + 3] >> 6 == 3;
                int hertz = Hertz[hz] / (one ? 1 : v == 2 ? 2 : 4), kbps = (one ? Rates1 : Rates2)[rate], per = one ? 1152 : 576, x = i + 4 + (one ? mono ? 17 : 32 : mono ? 9 : 17);
                string mark = Latin(f, x, 4);
                long frames = (mark == "Xing" || mark == "Info") && (f[x + 7] & 1) != 0 ? Big(f, x + 8, 4) : Latin(f, i + 36, 4) == "VBRI" ? Big(f, i + 50, 4) : 0;
                seconds = frames > 0 ? (double)frames * per / hertz : (s.Length - start - i) * 8.0 / (kbps * 1000);
                return;
            }
        }

        // ---------- FLAC and Ogg ----------

        void Comments(byte[] b, int at)
        {
            at += 4 + (int)Small(b, at, 4);
            long n = Small(b, at, 4); at += 4;
            for (; n > 0 && at + 4 <= b.Length; n--)
            {
                int len = (int)Small(b, at, 4); at += 4;
                if (len < 0 || at + len > b.Length) return;
                string c = Encoding.UTF8.GetString(b, at, len); at += len;
                int eq = c.IndexOf('=');
                if (eq < 0) continue;
                string v = c.Substring(eq + 1);
                switch (c.Substring(0, eq).ToUpperInvariant())
                {
                    case "TITLE": title = v; break;
                    case "ARTIST": artist = artist == "" ? v : artist + ", " + v; break;
                    case "ALBUM": album = v; break;
                    case "COMPOSER": composer = v; break;
                    case "TRACKNUMBER": no = Number(v); break;
                    case "METADATA_BLOCK_PICTURE": try { Picture(Convert.FromBase64String(v)); } catch (FormatException) { } break;
                }
            }
        }
        void Picture(byte[] b)
        {
            int kind = (int)Big(b, 0, 4), at = 4;
            at += 4 + (int)Big(b, at, 4); at += 4 + (int)Big(b, at, 4); at += 16;
            int n = (int)Big(b, at, 4); at += 4;
            if (n > 0 && at + n <= b.Length && (picture == null || kind == 3)) picture = b.Skip(at).Take(n).ToArray();
        }

        void Flac(Stream s)
        {
            var h = Take(s, 10);
            s.Position = Latin(h, 0, 3) == "ID3" ? 10 + Syncsafe(h, 6) : 0;
            if (Latin(Take(s, 4), 0, 4) != "fLaC") return;
            while (true)
            {
                var b = Take(s, 4);
                long n = Big(b, 1, 3);
                int kind = b[0] & 127;
                if (kind == 0) { var i = Take(s, n); long hz = Big(i, 10, 3) >> 4, all = Big(i, 13, 5) & 0xFFFFFFFFFL; if (hz > 0) seconds = (double)all / hz; }
                else if (kind == 4) Comments(Take(s, n), 0);
                else if (kind == 6) Picture(Take(s, n));
                else s.Position += n;
                if ((b[0] & 128) != 0) return;
            }
        }

        void Ogg(Stream s)
        {
            // The first two packets say what it is and what it's called.
            var packets = new List<byte[]>();
            var now = new MemoryStream();
            long serial = -1;
            while (packets.Count < 2)
            {
                var h = Take(s, 27);
                if (Latin(h, 0, 4) != "OggS") return;
                var sizes = Take(s, h[26]);
                long who = Small(h, 14, 4);
                if (serial < 0) serial = who;
                if (who != serial) { s.Position += sizes.Sum(x => (long)x); continue; }
                foreach (byte n in sizes)
                {
                    if (now.Length > 32 << 20) return;
                    now.Write(Take(s, n), 0, n);
                    if (n < 255) { packets.Add(now.ToArray()); now = new MemoryStream(); }
                }
            }
            bool opus = Latin(packets[0], 0, 4) == "Opus";
            double hz = opus ? 48000 : Small(packets[0], 12, 4);
            long skip = opus ? Small(packets[0], 10, 2) : 0;
            // The last page knows where the music ends.
            s.Position = Math.Max(0, s.Length - 70000);
            var end = Take(s, s.Length - s.Position);
            for (int i = end.Length - 27; i >= 0; i--)
                if (end[i] == 'O' && end[i + 1] == 'g' && end[i + 2] == 'g' && end[i + 3] == 'S' && Small(end, i + 14, 4) == serial) { long g = Small(end, i + 6, 8); if (g > 0 && hz > 0) seconds = (g - skip) / hz; break; }
            Comments(packets[1], opus ? 8 : 7);
        }

        // ---------- M4A and WAV ----------

        void Mp4(Stream s, long at, long end, string path)
        {
            while (at + 8 <= end)
            {
                s.Position = at;
                var h = Take(s, 8);
                long n = Big(h, 0, 4), head = 8;
                string kind = Latin(h, 4, 4), full = path + "/" + kind;
                if (n == 1) { n = Big(Take(s, 8), 0, 8); head = 16; }
                if (n == 0) n = end - at;
                if (n < head || at + n > end) return;
                if (full == "/moov" || full == "/moov/udta" || full == "/moov/udta/meta/ilst") Mp4(s, at + head, at + n, full);
                else if (full == "/moov/udta/meta") Mp4(s, at + head + 4, at + n, full);
                else if (full == "/moov/mvhd") { var b = Take(s, 32); bool wide = b[0] == 1; long unit = Big(b, wide ? 20 : 12, 4), len = wide ? Big(b, 24, 8) : Big(b, 16, 4); if (unit > 0) seconds = (double)len / unit; }
                else if (path == "/moov/udta/meta/ilst" && n > head + 16)
                {
                    string k = kind.TrimStart('\u00a9');
                    if (k == "nam" || k == "ART" || k == "alb" || k == "wrt" || k == "trkn" || k == "covr")
                    {
                        var b = Take(s, 16);
                        long len = Math.Min(Big(b, 0, 4), n - head) - 16;
                        if (len > 0)
                        {
                            var v = Take(s, len);
                            if (k == "covr") picture = picture ?? v; else if (k == "trkn") no = v.Length > 3 ? (int)Big(v, 2, 2) : 0;
                            else { string t = Encoding.UTF8.GetString(v); if (k == "nam") title = t; else if (k == "ART") artist = t; else if (k == "alb") album = t; else composer = t; }
                        }
                    }
                }
                at += n;
            }
        }

        void Wav(Stream s)
        {
            var h = Take(s, 12);
            if (Latin(h, 0, 4) != "RIFF" || Latin(h, 8, 4) != "WAVE") return;
            long perSecond = 0;
            while (s.Position + 8 <= s.Length)
            {
                var c = Take(s, 8);
                string kind = Latin(c, 0, 4);
                long n = Small(c, 4, 4), next = s.Position + n + (n & 1);
                if (kind == "fmt ") perSecond = Small(Take(s, 16), 8, 4);
                else if (kind == "data") { if (perSecond > 0) seconds = (double)Math.Min(n, s.Length - s.Position) / perSecond; }
                else if (kind == "LIST" && n < 1 << 20)
                {
                    var b = Take(s, n);
                    if (Latin(b, 0, 4) == "INFO")
                        for (int at = 4; at + 8 <= b.Length;)
                        {
                            string k = Latin(b, at, 4); int len = (int)Small(b, at + 4, 4); at += 8;
                            if (len < 0 || at + len > b.Length) break;
                            string v = Encoding.UTF8.GetString(b, at, len).Split('\0')[0];
                            if (k == "INAM") title = v; else if (k == "IART") artist = v; else if (k == "IPRD") album = v;
                            at += len + (len & 1);
                        }
                }
                s.Position = Math.Min(next, s.Length);
            }
        }
    }

    public static partial class App
    {
        static Playlist FindList(string id)
        {
            var p = Data.playlists.FirstOrDefault(x => x.id == id);
            if (p == null) throw new UserError("That playlist no longer exists.");
            return p;
        }
        static string ListName(string name, Playlist self)
        {
            name = Cut(name, 60);
            if (name == "") throw new UserError("Give the playlist a name.");
            if (Data.playlists.Any(p => p != self && p.name.Equals(name, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("You already have a playlist called " + name + ".");
            return name;
        }
        static List<string> RealTracks(Dictionary<string, object> a) { var all = new HashSet<string>(Data.tracks.Select(t => t.id)); return Strings(a, "tracks").Where(all.Contains).ToList(); }

        static object MusicApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "music":
                    {
                        List<Track> l; object folders, lists; Dictionary<string, bool> ok;
                        lock (Gate)
                        {
                            l = Data.tracks.ToList(); ok = new Dictionary<string, bool>(Data.albumOk);
                            folders = Data.musicFolders.Select(f => new { path = f, missing = !Directory.Exists(f) }).ToArray();
                            lists = Data.playlists.Select(p => new { p.id, p.name, p.made, tracks = p.tracks.ToArray() }).ToArray();
                        }
                        return new { folders, playlists = lists, tracks = l.Select(t => new { t.id, t.path, t.title, t.artist, t.album, t.game, t.seconds, t.no, t.added, t.art, artOk = t.art == "" ? 0 : ok.ContainsKey(t.art) ? ok[t.art] ? 1 : 2 : 0, missing = !File.Exists(t.path) }).ToArray() };
                    }
                case "musicfolder":
                    {
                        string dir = Str(a, "path") ?? PickFolder("Choose a folder that holds your soundtracks");
                        if (dir == null) return State();
                        if (!Directory.Exists(dir)) throw new UserError("That folder doesn't exist.");
                        dir = Os.Bare(Path.GetFullPath(dir));
                        lock (Gate)
                        {
                            if (!Data.musicFolders.Contains(dir, StringComparer.OrdinalIgnoreCase)) Data.musicFolders.Add(dir);
                            Data.musicSkip.RemoveAll(f => Os.Under(f, dir)); // asked for again
                            Data.musicV++;
                        }
                        Save();
                        Background("Reading soundtracks", Music.Scan);
                        return State();
                    }
                case "musicunfolder":
                    lock (Gate)
                    {
                        string dir = Str(a, "path") ?? "";
                        Data.musicFolders.RemoveAll(f => f.Equals(dir, StringComparison.OrdinalIgnoreCase));
                        // Its tracks go too, unless another folder also holds them. Playlists remember them in case the folder comes back.
                        Func<string, string, bool> under = Os.Under;
                        if (dir != "") Data.tracks.RemoveAll(t => under(t.path, dir) && !Data.musicFolders.Any(f => under(t.path, f)));
                        Data.musicV++;
                    }
                    Save();
                    return State();
                case "musicfiles":
                    {
                        var files = a.ContainsKey("paths") ? Strings(a, "paths") : PickFiles("Choose music files", "Music|" + string.Join(";", Music.Types.Keys.Select(k => "*" + k)));
                        files = files.Where(f => Music.Types.ContainsKey(Path.GetExtension(f)) && File.Exists(f)).Select(Path.GetFullPath).ToList();
                        if (files.Count == 0) { if (a.ContainsKey("paths")) throw new UserError("Those aren't music files I can play."); return State(); }
                        lock (Gate) Data.musicSkip.RemoveAll(f => files.Contains(f, StringComparer.OrdinalIgnoreCase));
                        Background("Reading soundtracks", () => Music.Add(files));
                        return State();
                    }
                case "musicscan":
                    Background("Reading soundtracks", Music.Scan);
                    return State();
                case "musicdrop": // off the list only; the files are never touched
                    lock (Gate)
                    {
                        var ids = new HashSet<string>(Strings(a, "tracks"));
                        foreach (var t in Data.tracks.Where(t => ids.Contains(t.id))) if (!Data.musicSkip.Contains(t.path, StringComparer.OrdinalIgnoreCase)) Data.musicSkip.Add(t.path);
                        Data.tracks.RemoveAll(t => ids.Contains(t.id));
                        Data.musicV++;
                    }
                    Save();
                    return State();
                case "trackset":
                    lock (Gate)
                    {
                        var ids = new HashSet<string>(Strings(a, "tracks"));
                        string game = Str(a, "game");
                        if (!string.IsNullOrEmpty(game)) Find(game);
                        foreach (var t in Data.tracks.Where(t => ids.Contains(t.id)))
                        {
                            if (game != null && game != t.game) { t.game = game; t.linked = true; }
                            Action<string, string, Action<string>> own = (k, was, set) => { if (!a.ContainsKey(k)) return; string v = Cut(Str(a, k), 200); if (v == was || k == "title" && v == "") return; set(v); if (!t.edited.Contains(k)) t.edited.Add(k); };
                            own("title", t.title, v => t.title = v); own("artist", t.artist, v => t.artist = v); own("album", t.album, v => t.album = v);
                        }
                        Data.musicV++;
                    }
                    Save();
                    return State();
                case "tracktime": // the player knows the length when the file itself doesn't say
                    {
                        var t = Music.Find(Str(a, "id"));
                        lock (Gate) if (t.seconds == 0) { t.seconds = Num(a, "seconds", 0, 1000000); Data.musicV++; }
                        Save();
                        return Ok;
                    }
                case "albumok":
                    {
                        string key = Str(a, "key") ?? "";
                        lock (Gate) if (Data.tracks.Any(t => t.art == key)) { Data.albumOk[key] = Str(a, "ok") == "True"; Data.musicV++; }
                        Save();
                        return State();
                    }
                case "playlistnew":
                    lock (Gate)
                    {
                        if (Data.playlists.Count >= 500) throw new UserError("That's 500 playlists. Remove one first.");
                        Data.playlists.Add(new Playlist { id = Guid.NewGuid().ToString("N").Substring(0, 12), name = ListName(Str(a, "name"), null), made = DateTime.UtcNow.ToString("o"), tracks = RealTracks(a).Distinct().ToList() });
                        Data.musicV++;
                    }
                    Save();
                    return State();
                case "playlistname":
                    lock (Gate) { var p = FindList(Str(a, "id")); p.name = ListName(Str(a, "name"), p); Data.musicV++; }
                    Save();
                    return State();
                case "playlistdrop":
                    lock (Gate) { Data.playlists.Remove(FindList(Str(a, "id"))); Data.musicV++; }
                    Save();
                    return State();
                case "playlistadd":
                    lock (Gate) { var p = FindList(Str(a, "id")); foreach (var t in RealTracks(a)) if (!p.tracks.Contains(t)) p.tracks.Add(t); Data.musicV++; }
                    Save();
                    return State();
                case "playlistcut":
                    lock (Gate) { var p = FindList(Str(a, "id")); foreach (var t in Strings(a, "tracks")) p.tracks.Remove(t); Data.musicV++; }
                    Save();
                    return State();
                case "playlistmove": // before the track given, or to the end
                    lock (Gate)
                    {
                        var p = FindList(Str(a, "id")); string t = Str(a, "track") ?? "", to = Str(a, "before") ?? "";
                        if (t != to && p.tracks.Remove(t)) { int i = p.tracks.IndexOf(to); if (i < 0) p.tracks.Add(t); else p.tracks.Insert(i, t); }
                        Data.musicV++;
                    }
                    Save();
                    return State();
            }
            return null;
        }
    }
}

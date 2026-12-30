// Decides whether a chosen file really is a picture of a sensible size, by reading its contents and never its name.
// This runs before the adult-content check in the window (see ui/judge.js), not instead of it.
using System;
using System.Text;

namespace HexsLibrary
{
    public static class Guard
    {
        public const int MaxBytes = 40 * 1024 * 1024, MaxSide = 12000, MinSide = 32;
        const long MaxPixels = 80L * 1000 * 1000;

        /// Throws a message meant for people unless these bytes are a picture we accept.
        public static void Check(byte[] b)
        {
            int w = 0, h = 0;
            if (!Measure(b, ref w, ref h)) throw new UserError("That file isn't a picture I can read, whatever its name says. Try a PNG, JPEG, WebP, AVIF, GIF or BMP.");
            if (w < MinSide || h < MinSide) throw new UserError("That picture is too small. It needs to be at least " + MinSide + " pixels each way.");
            if (w > MaxSide || h > MaxSide || (long)w * h > MaxPixels) throw new UserError("That picture is " + w + " by " + h + " pixels, which is too big. Try one under " + MaxSide + " pixels each way.");
        }

        /// Only what our own window produces after checking a picture: a plain PNG or JPEG.
        public static void CheckResult(byte[] b)
        {
            int w = 0, h = 0;
            bool plain = b.Length > 8 && (b[0] == 0x89 && b[1] == 0x50 || b[0] == 0xFF && b[1] == 0xD8);
            if (!plain || !Measure(b, ref w, ref h) || w < 1 || h < 1 || w > 4096 || h > 4096) throw new UserError("That picture couldn't be read.");
        }

        static int Be(byte[] b, int i, int n) { int v = 0; for (int k = 0; k < n; k++) v = v << 8 | b[i + k]; return v; }
        static int Le(byte[] b, int i, int n) { int v = 0; for (int k = n - 1; k >= 0; k--) v = v << 8 | b[i + k]; return v; }
        static bool Is(byte[] b, int i, string s) { return b.Length >= i + s.Length && Encoding.ASCII.GetString(b, i, s.Length) == s; }

        static bool Measure(byte[] b, ref int w, ref int h)
        {
            if (b.Length < 30) return false;
            if (b[0] == 0x89 && Is(b, 1, "PNG\r\n\u001a\n") && Is(b, 12, "IHDR")) { w = Be(b, 16, 4); h = Be(b, 20, 4); return w > 0 && h > 0; }
            if (Is(b, 0, "GIF87a") || Is(b, 0, "GIF89a")) { w = Le(b, 6, 2); h = Le(b, 8, 2); return true; }
            if (Is(b, 0, "BM") && Le(b, 14, 4) >= 40) { w = Le(b, 18, 4); h = Le(b, 22, 4); if (h < 0 && h != int.MinValue) h = -h; return w > 0 && h > 0; }
            if (Is(b, 0, "RIFF") && Is(b, 8, "WEBP"))
            {
                if (Is(b, 12, "VP8X")) { w = Le(b, 24, 3) + 1; h = Le(b, 27, 3) + 1; return true; }
                if (Is(b, 12, "VP8L")) { int v = Le(b, 21, 4); w = (v & 0x3FFF) + 1; h = (v >> 14 & 0x3FFF) + 1; return b[20] == 0x2F; }
                if (Is(b, 12, "VP8 ")) { w = Le(b, 26, 2) & 0x3FFF; h = Le(b, 28, 2) & 0x3FFF; return b[23] == 0x9D && b[24] == 0x01 && b[25] == 0x2A; }
                return false;
            }
            if (Is(b, 4, "ftypavif") || Is(b, 4, "ftypavis") || Is(b, 4, "ftypmif1"))
            {
                // The largest size mentioned near the start; previews and tiles are smaller.
                for (int i = 8; i + 20 <= Math.Min(b.Length, 65536); i++)
                    if (b[i] == 'i' && Is(b, i, "ispe")) { int x = Be(b, i + 8, 4), y = Be(b, i + 12, 4); if (x < 0 || y < 0) return false; w = Math.Max(w, x); h = Math.Max(h, y); }
                return w > 0 && h > 0;
            }
            if (b[0] == 0xFF && b[1] == 0xD8)
            {
                int i = 2;
                while (i + 9 < b.Length)
                {
                    if (b[i] != 0xFF) return false;
                    int m = b[i + 1];
                    if (m == 0xFF) { i++; continue; }
                    if (m >= 0xC0 && m <= 0xCF && m != 0xC4 && m != 0xC8 && m != 0xCC) { h = Be(b, i + 5, 2); w = Be(b, i + 7, 2); return w > 0 && h > 0; }
                    if (m == 0xD9 || m == 0xDA) return false;
                    if (m == 0x01 || m >= 0xD0 && m <= 0xD7) { i += 2; continue; }
                    i += 2 + Be(b, i + 2, 2);
                }
            }
            return false;
        }
    }
}

// .NET for Linux can't draw pictures the way Windows does. This is the small part of it that this program uses, drawn with SkiaSharp.
using System.IO;
using SkiaSharp;

namespace System.Drawing
{
    public class Image : IDisposable
    {
        internal SKBitmap Bits;
        public int Width { get { return Bits.Width; } }
        public int Height { get { return Bits.Height; } }

        public static Image FromStream(Stream s)
        {
            SKBitmap b = null;
            using (var m = new MemoryStream())
            {
                s.CopyTo(m);
                try { b = SKBitmap.Decode(m.ToArray()); } catch (ArgumentNullException) { } // it is no picture at all
            }
            if (b == null || b.Width < 1) throw new ArgumentException("That isn't a picture.");
            return new Image { Bits = b };
        }

        public void Save(string file, Imaging.ImageFormat how) { using (var f = File.Create(file)) Save(f, how); }
        public void Save(Stream to, Imaging.ImageFormat how) { Write(to, SKEncodedImageFormat.Png, 100); }
        public void Save(string file, Imaging.ImageCodecInfo how, Imaging.EncoderParameters q) { using (var f = File.Create(file)) Save(f, how, q); }
        public void Save(Stream to, Imaging.ImageCodecInfo how, Imaging.EncoderParameters q) { Write(to, SKEncodedImageFormat.Jpeg, (int)q.Param[0].Value); }
        void Write(Stream to, SKEncodedImageFormat how, int quality)
        {
            using (var i = SKImage.FromBitmap(Bits))
            using (var d = i.Encode(how, quality))
            {
                if (d == null) throw new Runtime.InteropServices.ExternalException("The picture couldn't be saved.");
                d.SaveTo(to);
            }
        }
        public void Dispose() { if (Bits != null) Bits.Dispose(); Bits = null; }
    }

    public class Bitmap : Image
    {
        public Bitmap(int w, int h) { Bits = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul)); Bits.Erase(SKColors.Transparent); }
        public Bitmap(Image from) : this(from.Width, from.Height) { using (var g = Graphics.FromImage(this)) g.DrawImage(from, 0, 0, Width, Height); }
        public void SetPixel(int x, int y, Color c) { Bits.SetPixel(x, y, new SKColor(c.R, c.G, c.B, c.A)); }
        public Color GetPixel(int x, int y) { var c = Bits.GetPixel(x, y); return Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue); }
    }

    public class Graphics : IDisposable
    {
        SKSurface s; SKBitmap onto;
        public Drawing2D.InterpolationMode InterpolationMode;
        public Drawing2D.PixelOffsetMode PixelOffsetMode;

        public static Graphics FromImage(Image i)
        {
            var g = new Graphics { onto = i.Bits };
            g.s = SKSurface.Create(new SKImageInfo(i.Width, i.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (g.s == null) throw new OutOfMemoryException();
            g.s.Canvas.Clear(SKColors.Transparent);
            return g;
        }
        public void Clear(Color c) { s.Canvas.Clear(new SKColor(c.R, c.G, c.B, c.A)); }
        public void DrawImage(Image i, int x, int y, int w, int h)
        {
            var how = InterpolationMode == Drawing2D.InterpolationMode.NearestNeighbor || w == i.Width && h == i.Height ? new SKSamplingOptions(SKFilterMode.Nearest) : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
            using (var p = new SKPaint()) using (var from = SKImage.FromBitmap(i.Bits)) s.Canvas.DrawImage(from, new SKRect(0, 0, i.Width, i.Height), new SKRect(x, y, x + w, y + h), how, p);
        }
        public void Dispose()
        {
            if (s == null) return;
            s.Canvas.Flush();
            s.ReadPixels(onto.Info, onto.GetPixels(), onto.RowBytes, 0, 0);
            s.Dispose(); s = null;
        }
    }
}

namespace System.Drawing.Drawing2D
{
    public enum InterpolationMode { Default, NearestNeighbor, HighQualityBicubic }
    public enum PixelOffsetMode { Default, HighQuality }
}

namespace System.Drawing.Imaging
{
    public class ImageFormat { public static readonly ImageFormat Png = new ImageFormat(); }
    public class ImageCodecInfo { public string MimeType; public static ImageCodecInfo[] GetImageEncoders() { return new[] { new ImageCodecInfo { MimeType = "image/jpeg" } }; } }
    public class Encoder { public static readonly Encoder Quality = new Encoder(); }
    public class EncoderParameter { public long Value; public EncoderParameter(Encoder what, long value) { Value = value; } }
    public class EncoderParameters : IDisposable { public EncoderParameter[] Param; public EncoderParameters(int n) { Param = new EncoderParameter[n]; } public void Dispose() { } }
}

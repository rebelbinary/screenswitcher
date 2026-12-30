using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Run from the repo root with the .NET Framework C# compiler.
class Icons
{
    static void Round(Graphics g, Brush brush, float x, float y, float w, float h, float r)
    {
        using (var shape = new GraphicsPath())
        {
            float d = r * 2;
            shape.AddArc(x, y, d, d, 180, 90);
            shape.AddArc(x + w - d, y, d, d, 270, 90);
            shape.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            shape.AddArc(x, y + h - d, d, d, 90, 90);
            shape.CloseFigure();
            g.FillPath(brush, shape);
        }
    }

    static Bitmap Draw(int size, bool tray)
    {
        var result = new Bitmap(size, size);
        using (var g = Graphics.FromImage(result))
        using (var tile = new SolidBrush(Color.FromArgb(0, 40, 49)))
        using (var mint = new SolidBrush(Color.FromArgb(180, 246, 229)))
        using (var screen = new LinearGradientBrush(new Point(0,0), new Point(160,0),
            Color.FromArgb(0, 92, 100), Color.FromArgb(0, 231, 199)))
        {
            // Work in a 160-unit grid so the smallest tray icon fits pixel boundaries.
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.ScaleTransform(size / 160f, size / 160f);
            if (!tray)
            {
                Round(g, tile, 0, 0, 160, 160, 22);
                g.TranslateTransform(11, 22);
                g.ScaleTransform(.8625f, .8625f);
            }
            Round(g, screen, 0, 10, 160, 110, 16);
            g.FillPolygon(mint, new Point[] {new Point(60,124),new Point(100,124),
                new Point(111,147),new Point(49,147)});
            int half = size <= 24 ? 10 : 8;
            for (int i = 0; i < 2; i++)
            {
                g.FillPolygon(Brushes.White, new Point[] {
                    new Point(25,45-half),new Point(110,45-half),new Point(110,24),
                    new Point(140,45),new Point(110,66),new Point(110,45+half),new Point(25,45+half)});
                g.TranslateTransform(160,130);
                g.RotateTransform(180);
            }
        }
        return result;
    }

    // Classic alpha DIB frames for System.Drawing.Icon and PNG for the 256px shell icon.
    static byte[] Frame(Bitmap b)
    {
        using (var data = new MemoryStream())
        using (var w = new BinaryWriter(data))
        {
            int n = b.Width;
            if (n == 256) b.Save(data, ImageFormat.Png);
            else
            {
                w.Write(40); w.Write(n); w.Write(2*n); w.Write((short)1); w.Write((short)32);
                w.Write(new byte[24]);
                for (int y=n-1; y>=0; y--)
                    for (int x=0; x<n; x++) w.Write(b.GetPixel(x,y).ToArgb());
                for (int y=n-1; y>=0; y--)
                {
                    var mask = new byte[((n+31)/32)*4];
                    for (int x=0; x<n; x++)
                        if (b.GetPixel(x,y).A == 0) mask[x/8] |= (byte)(128 >> (x%8));
                    w.Write(mask);
                }
            }
            return data.ToArray();
        }
    }

    static void Main()
    {
        foreach (bool tray in new [] {false,true})
        using (var w = new BinaryWriter(File.Create(tray ? "Tray.ico" : "Switch.ico")))
        {
            int[] sizes = {16,20,24,28,32,40,48,64,96,128,256};
            var frames = new byte[sizes.Length][];
            int offset = 6 + 16*sizes.Length;
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            for (int i=0; i<sizes.Length; i++)
            {
                int n = sizes[i];
                using (var b = Draw(n,tray)) frames[i] = Frame(b);
                w.Write((byte)n); w.Write((byte)n); w.Write((short)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(frames[i].Length); w.Write(offset);
                offset += frames[i].Length;
            }
            foreach (var frame in frames) w.Write(frame);
        }
    }
}

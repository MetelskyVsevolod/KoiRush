using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace KoiRush
{
    public partial class Pond
    {
        void Save(string name, int x = 0, int y = 0, int w = Width, int h = Height)
        {
            using (var bmp = new Bitmap(w, h))
            {
                var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly,
                                        PixelFormat.Format32bppArgb);
                for (int j = 0; j < h; j++)
                    Marshal.Copy(Pixels, (y + j) * Width + x, IntPtr.Add(data.Scan0, j * data.Stride), w);
                bmp.UnlockBits(data);
                bmp.Save(name + ".png", ImageFormat.Png);
            }
        }
        void Export()
        {
            Save("pond");
            Array.Copy(menu, Pixels, Pixels.Length);
            Save("garden");
            Array.Clear(Pixels, 0, Pixels.Length);
            Title();
            Save("logo", 105, 78, 270, 70);
            Array.Clear(Pixels, 0, Pixels.Length);
            for (int i = 0; i < 12; i++)
                for (int j = 0; j < 2; j++)
                    Fish(25 + 40 * i, 18 + j * 36, new Vec(1, 0), j, i * .05818f);
            Save("fish", 0, 0, 480, 72);
            Array.Clear(Pixels, 0, Pixels.Length);
            for (int i = 0; i < Chars.Length; i++)
                Text(i * 6 + 3, 0, Chars[i].ToString(), 0xffffff);
            Save("font", 0, 0, Chars.Length * 6, 7);
            Draw(new Session());
            Save("title");
        }
        public static void Main()
        {
            new Pond().Export();
        }
    }
}

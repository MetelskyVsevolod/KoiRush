using System;
namespace KoiRush
{
    // Logical canvas. Pixels are ARGB in top-down order on both platforms.
    public partial class Pond
    {
        public const int Width = 480, Height = 304;
        const int Ink = 0x212435, Black = 0x151e2a, Cream = 0xffefbe, Sun = 0xffc554, Red = 0xe34730,
                  Foam = 0xb2e2c0, Water = 0x247979, Deep = 0x19495b, Dark = 0x133445;
        public readonly int[] Pixels = new int[Width * Height];
        readonly int[] menu = new int[Width * Height];
        readonly int[] garden = new int[Width * Height];
        readonly Random seed = new Random(379);
        int Rand(int limit) => seed.Next(limit);
        void Dot(int x, int y, int c)
        {
            if ((uint)x < Width && (uint)y < Height)
                Pixels[y * Width + x] = c | unchecked((int)0xff000000);
        }
        void Rect(int x, int y, int w, int h, int c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Dot(i, j, c);
        }
        void Oval(int x, int y, int w, int h, int c)
        {
            for (int j = -h; j <= h; j++)
            {
                int d = (int)(w * Math.Sqrt(1 - j * j / (h * h + .2)));
                Rect(x - d, y + j, 2 * d + 1, 1, c);
            }
        }
        void Ripple(int x, int y, int r, int c)
        {
            for (int i = 0; i < 30; i++)
            {
                double a = i * .21;
                if (i % 7 > 4)
                    continue;
                Rect(x + (int)(r * Math.Cos(a)), y + (int)(r * .55 * Math.Sin(a)), 2, 1, c);
            }
        }
        void Stone(int x, int y, int w, int h)
        {
            Oval(x, y + 3, w + 1, h, Dark);
            Oval(x, y, w, h, 0x384054);
            Oval(x - 1, y - 2, w - 1, h - 1, 0x64616b);
            Oval(x - 2, y - 3, w - 3, h - 2, 0x918583);
            Rect(x - w / 2, y - h - 1, w / 2, 1, 0xc5b290);
            for (int j = 0; j < 6; j++)
                Rect(x + Rand(w) - w / 2, y + Rand(h) - h / 2, 2, 1, 0x726977);
        }
        void Leaves(int x, int y, int r, bool maple)
        {
            int[] colors = maple ? new[] { 0x632b3c, 0x9a3438, 0xd84a2f, 0xf77932, 0xffae42 }
                                 : new[] { 0x173941, 0x235341, 0x438043, 0x83aa46, 0xc0c957 };
            for (int k = 0; k < 5; k++)
            {
                int v = r - k * r / 8;
                for (int j = 0; j < 20; j++)
                {
                    int dx = Rand(v * 2) - v, dy = Rand(v) - v / 2;
                    int u = x + dx - k * 2, z = y + dy - k * 2;
                    Oval(u, z, 2 + Rand(4), 1 + Rand(3), colors[k]);
                    Rect(u + 4, z - 4, 2, 2, colors[k]);
                }
            }
        }
        void Pad(int x, int y, int r, bool flower)
        {
            Oval(x + 1, y + 2, r, r * 2 / 3, Deep);
            Oval(x, y, r, r * 2 / 3, 0x345942);
            Oval(x - 1, y - 1, r - 1, r * 2 / 3 - 1, 0x78a746);
            Rect(x - r + 2, y - 3, r / 2, 1, 0xc9d55a);
            for (int j = 0; j <= r; j++)
                Rect(x + j, y - j / 2, 1, 1 + j / 3, 0x265f60);
            if (!flower)
                return;
            for (int j = -2; j <= 2; j++)
            {
                Oval(x + j * 2, y - 3 + Math.Abs(j), 2, 3, 0xc54a69);
                Oval(x + j * 2, y - 5 + Math.Abs(j), 1, 2, 0xffaba2);
                Dot(x + j * 2, y - 7 + Math.Abs(j), 0xfff4ca);
            }
            Rect(x - 2, y - 3, 5, 2, Sun);
        }
        void Shrine(int x, int y)
        {
            Oval(x + 2, y + 5, 22, 15, Deep);
            Ripple(x, y + 5, 25, 0x69b299);
            Stone(x + 1, y + 3, 18, 12);
            Stone(x - 9, y + 8, 8, 6);
            Stone(x + 10, y + 10, 7, 5);
            Leaves(x + 12, y + 7, 5, false);
            Rect(x - 5, y - 14, 11, 20, Ink);
            Rect(x - 4, y - 12, 8, 17, 0x666172);
            Rect(x - 4, y - 11, 3, 15, 0xb09c86);
            Rect(x - 9, y - 9, 19, 4, Ink);
            Rect(x - 10, y - 10, 20, 2, 0xb09c86);
            Rect(x - 7, y - 22, 15, 12, Ink);
            Rect(x - 5, y - 20, 11, 9, 0xde6736);
            Rect(x - 4, y - 19, 9, 7, Sun);
            Rect(x - 3, y - 18, 6, 5, Cream);
            Rect(x, y - 20, 1, 10, 0x9a4933);
            Rect(x - 6, y - 16, 12, 1, 0x9a4933);
            for (int i = 0; i < 8; i++)
            {
                int w = 3 + i * 2;
                Rect(x - w, y - 28 + i, w * 2 + 1, 3, Ink);
                Rect(x - w, y - 28 + i, w, 1, 0x897a75);
                Rect(x, y - 28 + i, w, 1, 0x47485b);
            }
            Rect(x - 15, y - 22, 31, 1, 0xd8b385);
            Oval(x, y - 30, 3, 3, Ink);
            Rect(x - 1, y - 32, 2, 2, Sun);
        }
        void Gate(int x, int side)
        {
            int y = 150;
            Oval(x, y, 24, 22, Deep);
            Oval(x, y, 22, 20, side == 0 ? 0x934039 : 0x9a6d29);
            Oval(x, y, 20, 18, 0x235666);
            for (int i = -1; i <= 1; i += 2)
            {
                int z = x + i * 15;
                Rect(z - 3, y - 20, 7, 32, Ink);
                Rect(z - 2, y - 17, 5, 24, side == 0 ? 0xcd392c : 0xd0812b);
                Rect(z - 2, y - 18, 2, 24, side == 0 ? 0xff8253 : Sun);
                Rect(z - 4, y + 8, 9, 5, Ink);
                Rect(z - 4, y + 8, 9, 1, 0x9e8171);
            }
            Rect(x - 21, y - 14, 43, 4, Ink);
            Rect(x - 21, y - 14, 43, 2, side == 0 ? Red : Sun);
            Rect(x - 22, y - 23, 45, 5, side == 0 ? Red : Sun);
            Rect(x - 24, y - 26, 49, 5, Ink);
            Rect(x - 24, y - 26, 49, 1, 0x948078);
            Rect(x - 26, y - 28, 6, 4, Ink);
            Rect(x + 21, y - 28, 6, 4, Ink);
            Rect(x - 4, y - 21, 9, 9, Ink);
            Rect(x - 2, y - 19, 5, 5, Sun);
        }
        void Lantern(int x, int y)
        {
            Rect(x, 28, 1, y - 26, Ink);
            Rect(x, y + 8, 1, 7, Sun);
            Rect(x - 1, y + 12, 3, 5, Red);
            Oval(x, y, 7, 9, 0x732634);
            Oval(x, y - 1, 6, 8, 0xcf3722);
            Oval(x - 1, y - 1, 4, 7, 0xff732e);
            Oval(x - 2, y - 1, 2, 6, Sun);
            for (int j = -5; j < 8; j += 4)
                Rect(x - 6, y + j, 13, 1, 0xb63120);
            Rect(x - 4, y - 10, 9, 3, Ink);
            Rect(x - 4, y + 8, 9, 2, Ink);
            Rect(x - 2, y - 4, 2, 3, Cream);
        }
        public Pond()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    double d = Math.Min(Math.Min(x - 10, 470 - x), Math.Min(y - 42, 260 - y)) +
                               Math.Sin(x * .09 + y * .08) * 5 + Math.Cos(x * .045 - y * .1) * 6 + Rand(3);
                    Dot(x, y,
                        d < 0    ? Dark
                        : d < 8  ? 0x348a78
                        : d < 18 ? 0x399883
                        : d < 35 ? 0x318d83
                        : d < 48 ? 0x2b8580
                                 : Water);
                }
            for (int i = 0; i < 1150; i++)
            {
                int x = Rand(480), y = Rand(300);
                Rect(x, y, 1 + Rand(7), 1, Rand(2) == 0 ? 0x328d86 : 0x247675);
            }
            // Broken reflections under the overhanging trees.
            for (int y = 42; y < 264; y++)
                for (int x = 0; x < 480; x += 3)
                {
                    double distance = Math.Abs(x - 240) / 240.0;
                    double edge = Math.Sin(x * .07 + y * .12) * 5 + Math.Sin(x * .13) * 4 + Rand(8);
                    if (y < 50 + edge + distance * distance * 46 || y > 250 - edge - distance * distance * 28)
                        Rect(x, y, 3, 1, Rand(5) == 0 ? 0x24685f : 0x1d625f);
                    else if ((x + y * .69) % 162 < 13 && Rand(8) == 0)
                        Rect(x, y, 3 + Rand(7), 1, 0x41978a);
                }
            for (int x = 0; x < 490; x += 16)
            {
                Stone(x, 40 + Rand(4), 10 + Rand(6), 8);
                Stone(x, 259 + Rand(5), 12 + Rand(5), 8);
            }
            for (int y = 38; y < 265; y += 14)
            {
                Stone(7, y, 10, 10);
                Stone(473, y, 10, 10);
            }
            for (int x = 0; x < 500; x += 16)
            {
                Leaves(x, 36 + Rand(12), 14, false);
                Leaves(x, 268 + Rand(9), 13, false);
            }
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 0 : 479, s = 1 - side * 2;
                for (int j = 0; j < 12; j++)
                {
                    Leaves(x, 35 + j * 8, 11, false);
                    Leaves(x, 192 + j * 7, 10, false);
                }
                for (int j = 0; j < 7; j++)
                {
                    Leaves(x + s * (j * 15), 68 - j * 5 + Rand(10), 18, side == 0 || j < 3);
                    Leaves(x + s * (j * 13), 248 + j * 6, 17, side == 1);
                }
                for (int j = 0; j < 3; j++)
                {
                    int px = x + s * (54 + 18 * j), py = 73 + Rand(12);
                    Pad(px, py, 8, j == 1);
                    Pad(px + s * 9, py + 7, 5, false);
                    Pad(px, 223 + Rand(9), 8, j == 0);
                }
                if (side == 0)
                {
                    Lantern(27, 79);
                    Lantern(84, 57);
                }
                else
                {
                    Lantern(449, 68);
                }
                Gate(side == 0 ? 44 : 436, side);
            }
            for (int i = 0; i < 7; i++)
                Leaves(338 + i * 9, 36 + Rand(15), 10, i < 4);
            Pad(207, 64, 8, true);
            Pad(222, 63, 6, false);
            Pad(264, 235, 9, true);
            Pad(280, 240, 6, false);
            // A bamboo spout and a broken trail of stepping stones.
            for (int j = 0; j < 5; j++)
                Stone(106 + j * 16, 253 + (j % 2) * 3, 9, 6);
            for (int j = 0; j < 4; j++)
                Leaves(5 + j * 8, 210 + Rand(10), 8, false);
            for (int j = 0; j < 34; j++)
            {
                int y = 196 + j / 3;
                Rect(j, y, 1, 10, Ink);
                Rect(j, y + 1, 1, 7, 0x999748);
                Rect(j, y + 2, 1, 2, 0xe2cf69);
                if (j % 15 == 7)
                    Rect(j, y, 2, 9, 0x465634);
            }
            Oval(34, 211, 4, 5, Cream);
            Oval(34, 211, 3, 4, Dark);
            for (int j = 0; j < 13; j++)
                Rect(33 + j, 211 + j * j / 12, 4, 2 + j / 5, 0x7cd4c7);
            Ripple(48, 226, 8, Foam);
            for (int i = 0; i < 4; i++)
                Pad(365 + 9 * i, 60 + Rand(8), 5, i == 2);
            Array.Copy(Pixels, menu, Pixels.Length);
            foreach (var p in Arena.Pylons)
                Shrine((int)(p.X * .4f), (int)(p.Y * .4f));
            Array.Copy(Pixels, garden, Pixels.Length);
        }
    }
}

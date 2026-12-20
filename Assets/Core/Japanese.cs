namespace KoiRush
{
    public partial class Pond
    {
        // 13 x 13 coverage masks keep the Japanese HUD independent of system fonts.
        void DrawKana(int x, int y, char ch, int color)
        {
            int index = JapaneseChars.IndexOf(ch);
            if (index < 0)
                return;
            int offset = index * 169;
            for (int j = 0; j < 13; j++)
                for (int i = 0; i < 13; i++)
                {
                    int alpha = Masks[offset++];
                    if (alpha == 0 || (uint)(x + i) >= Width || (uint)(y + j) >= Height)
                        continue;
                    int bg = Pixels[(y + j) * Width + x + i];
                    int rgb = 0;
                    for (int shift = 0; shift <= 16; shift += 8)
                        rgb |= (((color >> shift & 255) * alpha + (bg >> shift & 255) * (255 - alpha)) / 255)
                               << shift;
                    Dot(x + i, y + j, rgb);
                }
        }
    }
}

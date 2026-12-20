using System;
namespace KoiRush
{
    public partial class Pond
    {
        // Five columns per glyph, bit zero is the top row.
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.:/+-%!?";
        static readonly byte[] Font = {
            126, 9,  9,   9,  126, 127, 73,  73, 73,  54,  62,  65, 65, 65,  34,  127, 65, 65,  34, 28,
            127, 73, 73,  73, 65,  127, 9,   9,  9,   1,   62,  65, 73, 73,  122, 127, 8,  8,   8,  127,
            65,  65, 127, 65, 65,  32,  64,  65, 63,  1,   127, 8,  20, 34,  65,  127, 64, 64,  64, 64,
            127, 2,  12,  2,  127, 127, 4,   8,  16,  127, 62,  65, 65, 65,  62,  127, 9,  9,   9,  6,
            62,  65, 81,  33, 94,  127, 9,   25, 41,  70,  38,  73, 73, 73,  50,  1,   1,  127, 1,  1,
            63,  64, 64,  64, 63,  31,  32,  64, 32,  31,  63,  64, 56, 64,  63,  99,  20, 8,   20, 99,
            3,   4,  120, 4,  3,   97,  81,  73, 69,  67,  62,  81, 73, 69,  62,  0,   66, 127, 64, 0,
            98,  81, 73,  73, 70,  34,  65,  73, 73,  54,  24,  20, 18, 127, 16,  39,  69, 69,  69, 57,
            62,  73, 73,  73, 50,  1,   113, 9,  5,   3,   54,  73, 73, 73,  54,  38,  73, 73,  73, 62,
            0,   96, 96,  0,  0,   0,   54,  54, 0,   0,   96,  16, 8,  4,   3,   8,   8,  62,  8,  8,
            8,   8,  8,   8,  8,   99,  19,  8,  100, 99,  0,   0,  95, 0,   0,   2,   1,  89,  9,  6
        };
        void Text(int x, int y, string text, int c, int size = 1)
        {
            int width = 0;
            foreach (char ch in text)
                width += ch > 127 ? 13 : 6 * size;
            x -= width / 2;
            foreach (char ch in text)
            {
                if (ch > 127)
                {
                    DrawKana(x, y - 3, ch, c);
                    x += 13;
                    continue;
                }
                int k = Chars.IndexOf(char.ToUpperInvariant(ch)) * 5;
                if (k >= 0)
                    for (int u = 0; u < 5; u++)
                        for (int v = 0; v < 7; v++)
                            if ((Font[k + u] & (1 << v)) != 0)
                                Rect(x + u * size, y + v * size, size, size, c);
                x += 6 * size;
            }
        }
        static readonly string[] Lettering = { "110011 011110 1111  111110 110011 011111 110011",
                                               "110110 110011 0110  110011 110011 110000 110011",
                                               "111100 110011 0110  110011 110011 110000 110011",
                                               "111000 110011 0110  111110 110011 011110 111111",
                                               "111100 110011 0110  111100 110011 000011 110011",
                                               "110110 110011 0110  110110 110011 000011 110011",
                                               "110011 011110 1111  110011 011110 111110 110011" };
        void Title()
        {
            // Stepped brush lettering, with separate shadow, outline, and enamel layers.
            string[] rows = Lettering;
            for (int layer = 0; layer < 3; layer++)
                for (int j = 0; j < 7; j++)
                    for (int i = 0; i < rows[j].Length; i++)
                    {
                        if (rows[j][i] != '1')
                            continue;
                        int x = 116 + i * 5 + 6 - j + (i > 18 ? 8 : 0), y = 88 + j * 6 + (i > 18 ? 3 : 0);
                        if (layer == 0)
                            Rect(x - 3, y + 2, 12, 12, Black);
                        else if (layer == 1)
                            Rect(x - 3, y - 3, 12, 12, Ink);
                        else
                        {
                            Rect(x, y, 6, 6, i < 18 ? j < 5 ? Cream : 0xffd790 : j < 4 ? Sun : 0xf68035);
                            if (j == 0 || rows[j - 1][i] != '1')
                                Rect(x + 1, y, 5, 1, 0xfff5d6);
                        }
                    }
        }
        void Pearl(int x, int y, float t)
        {
            Oval(x, y + 2, 8, 7, Deep);
            Oval(x, y, 7, 7, 0x913d2b);
            Oval(x, y, 6, 6, 0xeb8031);
            Oval(x - 1, y - 1, 5, 5, Sun);
            Oval(x - 2, y - 2, 3, 3, Cream);
            Rect(x - 3, y - 4, 3, 2, 0xffffff);
            for (int i = 0; i < 3; i++)
            {
                double a = t * 2 + i * 2.094;
                int u = x + (int)(Math.Cos(a) * 13), v = y + (int)(Math.Sin(a) * 12);
                Rect(u, v - 2, 1, 5, Cream);
                Rect(u - 1, v, 3, 1, Cream);
            }
        }
        void Fish(int x, int y, Vec f, int team, float t, float z = 1)
        {
            Vec side = f.Side;
            int baseC = team == 0 ? Cream : 0x27354a, patch = team == 0 ? Red : Sun,
                edge = team == 0 ? 0xc1a291 : 0x526181;
            // Draw tail-to-head cross sections. The travelling wave grows towards the tail.
            for (int pass = 0; pass < 2; pass++)
                for (int i = -20; i <= 10; i++)
                {
                    float wave = (float)Math.Sin(t * 9 + i * .24f) * Math.Max(0, -i + 3) * .21f;
                    float radius = i < -12 ? (-i - 11) * .66f
                                   : i < 0 ? 6 + i * .37f
                                           : (float)Math.Sqrt(101 - i * i) * .62f;
                    Vec center = new Vec(x, y) + f *(i * z) + side *(wave * z);
                    for (int j = -10; j <= 10; j++)
                    {
                        int a = Math.Abs(j);
                        bool fin = i >= -6 && i <= 2 && a < 10 - (i + 6) * .67 + Math.Sin(t * 11);
                        if (a > radius && !fin || i < -15 && a < (-i - 15) * .57)
                            continue;
                        Vec p = center + side * (j * z);
                        int c = a > radius ? edge
                                : i < -12  ? baseC
                                : (i - 5) * (i - 5) + j * j < 15 ||
                                        (i + 3) * (i + 3) + (j - 2) * (j - 2) < 13 || i < -7
                                    ? patch
                                    : baseC;
                        if (j <= -radius + 1)
                            c = edge;
                        if ((i == 6 || i == 5) && a >= 3 && a <= 4)
                            c = Black;
                        if (i == 7 && a >= 3 && a <= 4)
                            c = 0xffffff;
                        if (i < 0 && i > -9 && j == 0)
                            c = team == 0 ? 0xffcf98 : 0xffac38;
                        int px = (int)p.X, py = (int)p.Y;
                        if (pass == 0)
                            Rect(px - 1, py + 1, (int)z + 3, (int)z + 3, Deep);
                        else
                            Rect(px, py, (int)z + 1, (int)z + 1, c);
                    }
                }
        }
        void Backdrop(float t, bool lobby)
        {
            Array.Copy(lobby ? menu : garden, Pixels, garden.Length);
            Ripple(48, 226, 4 + (int)(t * 14) % 12, 0x82c2b1);
            Rect(34 + (int)(t * 14) % 11, 211 + (int)Math.Pow((int)(t * 14) % 11, 2) / 12, 2, 2, Cream);
            for (int i = 0; i < 78; i++)
            {
                int x = 25 + i * 137 % 430, y = 57 + i * 71 % 188;
                int w = (int)(Math.Sin(t * 2 + i * 45) * 4);
                if (w > 0)
                    Rect(x + w, y, w, 1, 0x75be9f);
            }
            for (int i = 0; i < 17; i++)
            {
                int x = 10 + (int)((i * 137 + t * (i % 5 + 2)) % 454), y = 53 + (int)((i * 73 + t * 2) % 194);
                Rect(x, y, 3, 1, 0xa75635);
                Rect(x + 2, y - 1, 2, 1, 0xff9249);
            }
            for (int i = 0; i < 6; i++)
            {
                int r = (int)(t * 12 + i * 17) % 28;
                if (r > 4)
                    Ripple(68 + i * 67, 86 + i * 63 % 141, r, r < 14 ? 0x5fb49d : 0x388e86);
            }
        }
        static int Accent(int i) => i == 0 ? 0xff7852 : Sun;
        void Ribbon(int x, int y, int w, int c)
        {
            Rect(x - w / 2 + 3, y + 3, w, 16, Black);
            Rect(x - w / 2, y, w, 16, c);
            for (int i = 0; i < 4; i++)
            {
                Rect(x - w / 2 - i, y + 2 * i, 1, 16 - 4 * i, c);
                Rect(x + w / 2 + i, y + 2 * i, 1, 16 - 4 * i, c);
            }
        }
        public void Draw(Session game)
        {
            bool ja = game.Japanese;
            float t = game.Clock;
            var p = game.Player;
            Backdrop(t, p == null || !p.Online);
            Rect(0, 0, 480, 29, Dark);
            Rect(0, 27, 480, 2, 0x985433);
            Rect(0, 26, 480, 1, Sun);
            Rect(0, 268, 480, 36, Dark);
            Rect(0, 268, 480, 2, 0xb96c39);
            Rect(0, 268, 480, 1, Sun);
            if (p == null || !p.Online)
            {
                Text(240, 10, (ja ? "二匹の鯉の真珠争奪戦" : "A TWO PLAYER POND RACE"), Cream);
                for (int i = 0; i < 2; i++)
                {
                    double angle = t * .48 + i * Math.PI;
                    int x = 240 + (int)(Math.Cos(angle) * 146), y = 148 + (int)(Math.Sin(angle) * 72);
                    Fish(x, y, new Vec((float)-Math.Sin(angle) * 2, (float)Math.Cos(angle)).Unit, i, t, 2);
                }
                Title();
                Text(428, 10, ja ? "B ENGLISH" : "B 日本語", Sun);
                if (p != null)
                {
                    Ribbon(240, 175, 210, Ink);
                    Text(240, 180, (ja ? "接続中...  ESC で中止" : "CONNECTING...  ESC TO CANCEL"), Cream);
                }
                else if (game.Editing)
                {
                    Ribbon(240, 165, 224, Ink);
                    Text(240, 170, (ja ? "ホスト IP  " : "HOST IP  ") + game.Address, Sun);
                    Ribbon(240, 190, 208, Ink);
                    Text(240, 195, (ja ? "BACKSPACE 修正  ENTER 参加" : "BACKSPACE EDIT  ENTER JOIN"), Cream);
                }
                else
                {
                    Ribbon(240, 158, 144, 0x982b26);
                    Text(240, 163, (ja ? "ENTER ひとりで遊ぶ" : "ENTER   SOLO RACE"), Cream);
                    Ribbon(240, 183, 172, Ink);
                    Text(240, 188, (ja ? "H 部屋作成  J 参加" : "H HOST LAN   J JOIN LAN"), Cream);
                }
                if (game.Error != "")
                {
                    Ribbon(240, 211, 330, Ink);
                    Text(240, 216,
                         ja ? (game.Error.StartsWith("Enter") ? "IPアドレスを入力してください"
                                                              : "接続失敗。IPとポートを確認してください")
                            : game.Error,
                         Sun);
                }
                Text(240, 276,
                     (ja ? "真珠を自分の門に３回運ぶと勝ち" : "BRING THE PEARL TO YOUR GATE THREE TIMES"),
                     Cream);
                Text(240, 290,
                     (ja ? "WASD で泳ぐ   SPACE でダッシュして奪う"
                         : "WASD TO SWIM    SPACE TO DASH AND STEAL"),
                     Sun);
                return;
            }
            Arena a = p.World;
            for (int i = 0; i < 2; i++)
            {
                bool local = i == p.Slot;
                int u = i == 0 ? 45 : 360;
                Text(u, 10,
                     (i == 0 ? (ja ? "赤" : "RED") : (ja ? "金" : "GOLD")) + (local ? (ja ? " 自分" : " YOU")
                                                                              : p.Bot  ? " CPU"
                                                                              : i == 0 ? " P1"
                                                                                       : " P2"),
                     Accent(i));
                for (int n = 0; n < 3; n++)
                {
                    Oval(u + 40 + n * 15, 13, 5, 5, 0x426069);
                    Oval(u + 40 + n * 15, 13, 4, 4, n < a.Score[i] ? Sun : Ink);
                    if (n < a.Score[i])
                        Oval(u + 39 + n * 15, 12, 2, 2, Cream);
                }
                Swimmer fish = local ? p.Local : p.Remote;
                for (int j = 3; j < Math.Min(game.Samples, 24); j += 3)
                {
                    Vec past = game.Trail[i, (game.Samples - 1 - j) % 24] * .4f;
                    int r = 3 + j / 2;
                    if ((past - fish.P * .4f).Length < 5)
                        continue;
                    Ripple((int)past.X, (int)past.Y, r, fish.Dash > 0 ? Cream : j < 10 ? Foam : 0x58ab99);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                bool local = i == p.Slot;
                Swimmer fish = local ? p.Local : p.Remote;
                int x = (int)(fish.P.X * .4f), y = (int)(fish.P.Y * .4f);
                if (local && p.Ghost)
                {
                    Vec delta = (a.Fish[i].P - fish.P) * .4f;
                    for (float d = 9; d < delta.Length; d += 5)
                    {
                        Vec pixel = delta.Unit * d;
                        Rect(x + (int)pixel.X, y + (int)pixel.Y, 2, 1, Cream);
                    }
                    Ripple((int)(a.Fish[i].P.X * .4f), (int)(a.Fish[i].P.Y * .4f), 14, 0xffffff);
                }
                Fish(x, y, fish.Face, i, t);
                if (local)
                {
                    int v = y + 16;
                    for (int j = 0; j < 4; j++)
                        Rect(x - j, v - j, j * 2 + 1, 1, Cream);
                    if (fish.Cool > 0)
                    {
                        Rect(x - 9, v + 2, 18, 2, Ink);
                        Rect(x - 9, v + 2, 18 - fish.Cool / 5, 2, Sun);
                    }
                }
                if (i == a.Owner)
                    Pearl(x, y - 17, t);
                if (fish.Stun > 0)
                    Text(x, y - 17, "!!!", Sun);
            }
            if (a.Owner < 0)
                Pearl((int)(a.Core.X * .4), (int)(a.Core.Y * .4), t);
            Text(240, 10,
                 a.Pause > 0   ? (ja ? "次の勝負" : "NEXT ROUND")
                 : a.Owner < 0 ? (ja ? "真珠を取ろう" : "GRAB THE PEARL")
                 : a.Owner == p.Slot
                     ? p.Slot == 0 ? (ja ? "左の門へ" : "RETURN LEFT") : (ja ? "右の門へ" : "RETURN RIGHT")
                     : (ja ? "ダッシュで奪おう" : "DASH TO STEAL"),
                 Cream);
            if (a.Pause > 0)
            {
                Ribbon(240, 142, 130, Ink);
                Text(240, 147,
                     (a.Owner == 0 ? (ja ? "赤" : "RED") : (ja ? "金" : "GOLD")) +
                         (a.Won ? (ja ? "の勝ち！" : " WINS!") : (ja ? "が得点！" : " SCORES!")),
                     Accent(a.Owner));
            }
            if (game.Stats)
            {
                Text(240, 276,
                     ja ? "L " + (p.Profile == 2 ? "233 MS / 8% 損失" : p.Network) + "   P 予測 " +
                              (p.Prediction ? "ON" : "OFF") + "   G 残像 " + (p.Ghost ? "ON" : "OFF") +
                              "   TAB 閉じる"
                        : "L " + p.Network + "    P PREDICT " + (p.Prediction ? "ON" : "OFF") +
                              "    G GHOST " + (p.Ghost ? "ON" : "OFF") + "   TAB HIDE",
                     Cream);
                Text(240, 290,
                     ja ? "PING " + p.Ping + " MS   ACK " + p.Latency + " MS   再生 " +
                              (p.Prediction ? p.Pending : 0) + "   補正 " + p.Correction.ToString("0.0") +
                              " PX   損失 " + p.Dropped
                        : "PING " + p.Ping + " MS   ACK " + p.Latency + " MS    REPLAY " +
                              (p.Prediction ? p.Pending : 0) + "    FIX " + p.Correction.ToString("0.0") +
                              " PX    DROP " + p.Dropped,
                     Sun);
            }
            else
            {
                Text(240, 282,
                     (ja ? "WASD 泳ぐ   SPACE ダッシュ   TAB 通信   ESC メニュー"
                         : "WASD SWIM    SPACE DASH    TAB NETWORK    ESC MENU"),
                     Cream);
            }
        }
    }
}

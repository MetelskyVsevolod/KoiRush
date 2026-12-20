using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using KoiRush;
using Keys = KoiRush.Keys;
using Key = System.Windows.Forms.Keys;

class Surface : IDisposable
{
    readonly Pond pond = new Pond();
    readonly Bitmap buffer = new Bitmap(Pond.Width, Pond.Height);
    public void Paint(Graphics g, Session game, int width, int height)
    {
        pond.Draw(game);
        var data = buffer.LockBits(new Rectangle(0, 0, Pond.Width, Pond.Height),
                                   System.Drawing.Imaging.ImageLockMode.WriteOnly,
                                   System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        System.Runtime.InteropServices.Marshal.Copy(pond.Pixels, 0, data.Scan0, pond.Pixels.Length);
        buffer.UnlockBits(data);
        float scale = Math.Min(width / (float)Pond.Width, height / (float)Pond.Height);
        g.Clear(Color.Black);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(buffer, (width - Pond.Width * scale) / 2, (height - Pond.Height * scale) / 2,
                    Pond.Width * scale, Pond.Height * scale);
    }
    public void Dispose() => buffer.Dispose();
}

class Runner : Form
{
    readonly Session game = new Session();
    readonly Surface display = new Surface();
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly Timer timer = new Timer { Interval = 15 };
    readonly System.Collections.Generic.HashSet<Key> down = new System.Collections.Generic.HashSet<Key>();
    double last;
    protected override bool IsInputKey(Key key) => key == Key.Tab || base.IsInputKey(key);
    Runner()
    {
        Text = "Koi Rush";
        ClientSize = new Size(960, 608);
        DoubleBuffered = true;
        var sounds = new System.Media.SoundPlayer[5];
        for (int i = 0; i < sounds.Length; i++)
            sounds[i] =
                new System.Media.SoundPlayer(new System.IO.MemoryStream(Chimes.Wav(Chimes.Render((Cue)i))));
        game.Play = cue => sounds[(int)cue].Play();
        KeyDown += (o, e) =>
        {
            if (!down.Add(e.KeyCode))
                return;
            if (e.KeyCode == Key.Tab)
                game.Press((char)9);
            else if (e.KeyCode == Key.Escape)
                game.Press((char)27);
            else if (e.KeyCode == Key.Enter)
                game.Press((char)13);
            else if (e.KeyCode == Key.Space)
                game.Press(' ');
            else if (e.KeyCode >= Key.A && e.KeyCode <= Key.Z)
                game.Press(char.ToLowerInvariant((char)e.KeyCode));
        };
        KeyPress += (o, e) =>
        {
            if (game.Editing && (char.IsDigit(e.KeyChar) || e.KeyChar == '.' || e.KeyChar == 8))
                game.Press(e.KeyChar);
        };
        KeyUp += (o, e) => down.Remove(e.KeyCode);
        Deactivate += (o, e) => down.Clear();
        FormClosed += (o, e) =>
        {
            timer.Stop();
            display.Dispose();
            foreach (var sound in sounds)
                sound.Dispose();
            game.Dispose();
        };
        timer.Tick += (o, e) =>
        {
            double now = watch.Elapsed.TotalSeconds;
            Keys k = 0;
            if (down.Contains(Key.A) || down.Contains(Key.Left))
                k |= Keys.Left;
            if (down.Contains(Key.D) || down.Contains(Key.Right))
                k |= Keys.Right;
            if (down.Contains(Key.W) || down.Contains(Key.Up))
                k |= Keys.Up;
            if (down.Contains(Key.S) || down.Contains(Key.Down))
                k |= Keys.Down;
            game.Advance(now - last, k);
            last = now;
            Invalidate();
        };
        timer.Start();
    }
    protected override void OnPaint(PaintEventArgs e) => display.Paint(e.Graphics, game, ClientSize.Width,
                                                                       ClientSize.Height);
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--server")
        {
            using (var server = new Server(Session.Port, true))
            {
                var clock = Stopwatch.StartNew();
                while (true)
                {
                    if (clock.Elapsed.TotalSeconds * 60 > server.Game.Tick)
                        server.Step();
                    else
                        System.Threading.Thread.Sleep(1);
                }
            }
        }
        if (args.Length > 0 && args[0] == "--film")
        {
            using (var bmp = new Bitmap(1440, 912)) using (var game = new Session())
            {
                game.Japanese = Array.IndexOf(args, "--ja") >= 0;
                var surface = new Surface();
                var track = new float[16 * Chimes.Rate];
                int cursor = 0;
                game.Play = cue =>
                {
                    var clip = Chimes.Render(cue);
                    for (int j = 0; j < clip.Length && cursor + j < track.Length; j++)
                        track[cursor + j] += clip[j];
                };
                for (int i = -120; i < 840; i++)
                {
                    cursor = (i + 120) * 400;
                    if (i == 0)
                        game.Start(true);
                    if (i == 180)
                    {
                        game.Press('l');
                        game.Press('g');
                    }
                    if (i == 315)
                        game.Press('l');
                    if (i == 470 || i == 620)
                        game.Press('p');
                    Keys input = i < 0 ? 0 : game.Player.World.Pilot(0);
                    if (i % 260 == 38)
                        input |= Keys.Boost;
                    game.Advance(1d / 60, input);
                    if (i % 2 == 0)
                    {
                        using (var g = Graphics.FromImage(bmp)) surface.Paint(g, game, 1440, 912);
                        bmp.Save("frame" + ((i + 120) / 2).ToString("000") + ".png",
                                 System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                System.IO.File.WriteAllBytes("chimes.wav", Chimes.Wav(track));
                Console.WriteLine("Round " + game.Player.World.Round);
            }
            return;
        }
        if (args.Length > 0 && args[0] == "--capture")
        {
            using (var bmp = new Bitmap(1440, 912)) using (var game = new Session())
            {
                game.Japanese = Array.IndexOf(args, "--ja") >= 0;
                var surface = new Surface();
                using (var g = Graphics.FromImage(bmp)) surface.Paint(g, game, 1440, 912);
                bmp.Save("menu.png");
                game.Start(true);
                for (int i = 0; i < 135; i++)
                {
                    if (i == 16)
                    {
                        game.Press('l');
                        game.Press('g');
                    }
                    if (i == 42)
                        game.Press(' ');
                    game.Advance(1d / 60, i < 65 ? Keys.Right : i < 87 ? Keys.Up : Keys.Left);
                }
                if (!game.Player.Online)
                    throw new Exception("No server");
                using (var g = Graphics.FromImage(bmp)) surface.Paint(g, game, 1440, 912);
                bmp.Save("match.png");
            }
            return;
        }
        Application.EnableVisualStyles();
        Application.Run(new Runner());
    }
}

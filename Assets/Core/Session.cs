using System;
using System.Net;
using System.Net.Sockets;
namespace KoiRush
{
    public class Session : IDisposable
    {
        public const int Port = 39721;
        public Server Host;
        public Client Player;
        public string Address = "127.0.0.1", Error = "";
        public bool Japanese =
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
        public bool Editing, Stats;
        public Action<Cue> Play;
        public float Clock;
        double accumulator;
        Keys edges;
        public readonly Vec[,] Trail = new Vec[2, 24];
        public int Samples;
        public void Start(bool host, bool lan = false)
        {
            Dispose();
            try
            {
                IPAddress ip;
                if (!host &&
                    (!IPAddress.TryParse(Address, out ip) || ip.AddressFamily != AddressFamily.InterNetwork))
                {
                    Error = "Enter an IPv4 address";
                    return;
                }
                if (host)
                    Host = new Server(lan ? Port : 0, lan);
                Player = new Client(host ? "127.0.0.1" : Address, host ? Host.Port : Port);
                Samples = 0;
                Editing = false;
                Error = "";
                edges = 0;
                accumulator = 0;
            }
            catch (SocketException)
            {
                Dispose();
                Error = "Connection unavailable. Check the address or port.";
            }
        }
        public void Press(char ch)
        {
            if (ch == 'b' || ch == 'B')
            {
                Japanese = !Japanese;
                return;
            }
            if (ch == 27)
            {
                Editing = false;
                Error = "";
                Dispose();
                return;
            }
            if (Player != null)
            {
                if (ch == 9)
                    Stats = !Stats;
                if (ch == 'p' || ch == 'g' || ch == 'l')
                    Stats = true;
                if (ch == ' ')
                    edges |= Keys.Boost;
                if (ch == 'p')
                    Player.Prediction = !Player.Prediction;
                if (ch == 'g')
                    Player.Ghost = !Player.Ghost;
                if (ch == 'l')
                    Player.Profile = (Player.Profile + 1) % Client.ProfileCount;
                return;
            }
            if (Editing)
            {
                if (ch == 13)
                    Start(false);
                else if (ch == 8 && Address.Length > 0)
                    Address = Address.Substring(0, Address.Length - 1);
                else if ((char.IsDigit(ch) || ch == '.') && Address.Length < 15)
                    Address += ch;
                return;
            }
            if (ch == 'j')
                Editing = true;
            if (ch == 'h')
                Start(true, true);
            if (ch == 13)
                Start(true);
        }
        public void Advance(double dt, Keys held)
        {
            Clock += (float)dt;
            if (Player == null)
                return;
            accumulator += Math.Min(.2, dt);
            while (accumulator >= 1.0 / Arena.Hz)
            {
                accumulator -= 1.0 / Arena.Hz;
                Arena prior = Player.World;
                int round = prior.Round;
                int oldDash = Player.Local.Dash;
                Player.Step(held | edges);
                edges = 0;
                Arena now = Player.World;
                if (now.Pause > 0 && prior.Pause == 0)
                    Play?.Invoke(now.Won ? Cue.Win : Cue.Score);
                else if (now.Owner >= 0 && now.Owner != prior.Owner)
                    Play?.Invoke(prior.Owner < 0 ? Cue.Pick : Cue.Steal);
                else if (Player.Local.Dash > 0 && oldDash == 0)
                    Play?.Invoke(Cue.Dash);
                if (Host != null)
                    Host.Step();
                if (round != Player.World.Round)
                    Samples = 0;
                Trail[Player.Slot, Samples % 24] = Player.Local.P;
                Trail[1 - Player.Slot, Samples % 24] = Player.Remote.P;
                Samples++;
            }
        }
        public void Dispose()
        {
            if (Player != null)
                Player.Dispose();
            if (Host != null)
                Host.Dispose();
            Player = null;
            Host = null;
        }
    }
}

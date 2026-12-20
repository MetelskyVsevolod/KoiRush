using System;
using KoiRush;
class Checks
{
    static void Check(bool success, string name)
    {
        if (!success)
            throw new Exception(name);
        Console.WriteLine("PASS  " + name);
    }
    static void Main()
    {
        int i, j;
        bool b;
        Keys k;
        var a = new Arena();
        Check(!Protocol.ReadCommand(new byte[3], out i, out k, out j) &&
                  !Protocol.ReadCommand(Protocol.Command(1, (Keys)255, 1), out i, out k, out j),
              "reject truncation and invalid flags");
        a.Fish[0].P = a.Core;
        a.Step(0, 0);
        Check(a.Owner == 0, "pickup");
        a.Fish[1].P = a.Core + new Vec(50, 0);
        a.Step(0, Keys.Left | Keys.Boost);
        Check(a.Owner == 0, "pickup shield");
        a.Shield = 0;
        a.Step(0, 0);
        Check(a.Owner == 1 && a.Fish[0].Stun > 0, "dash steal and stun");
        a.Fish[1].P = Arena.Gate[1];
        a.Step(0, 0);
        a.Step(0, 0);
        Check(a.Score[1] == 1 && a.Pause > 0, "score once");
        var copy = Protocol.Decode(Protocol.Snapshot(a, 1, 19, true), out i, out j, out b);
        Check(copy != null && i == 1 && j == 19 && b && copy.Fish[1].Cool == a.Fish[1].Cool,
              "snapshot round trip");
        using (var server = new Server(0)) using (var x = new Client("127.0.0.1", server.Port))
        {
            for (i = 0; i < 30; i++)
            {
                x.Step(0);
                server.Step();
            }
            Check(x.Online && x.Bot, "loopback host vs bot");
            using (var y = new Client("127.0.0.1", server.Port))
            {
                x.Profile = 2;
                for (i = 0; i < 240; i++)
                {
                    x.Step(i < 60 ? Keys.Right : 0);
                    y.Step(i < 60 ? Keys.Left : 0);
                    server.Step();
                    if (i == 3)
                        Check(x.Local.P.X > x.World.Fish[0].P.X, "visible client prediction");
                }
                Check(y.Online && x.Slot != y.Slot && !x.Bot && !y.Bot, "two independent UDP peers");
                Check(x.Dropped > 0 && x.Pending >= 14, "simulated latency and packet loss");
                Check((x.Local.P - server.Game.Fish[0].P).Length < .01f && x.World.Owner == y.World.Owner,
                      "convergence after input stops");
            }
            for (i = 0; i < 220; i++)
            {
                x.Step(0);
                server.Step();
            }
            Check(x.Bot, "bot replacement after disconnect");
        }

        using (var host = new Session()) using (var guest = new Session())
        {
            host.Press('h');
            Check(host.Host != null, "LAN listener on the documented port");
            for (i = 0; i < 10; i++)
                host.Advance(1d / 60, 0);
            guest.Press('j');
            guest.Press((char)13);
            for (i = 0; i < 30; i++)
            {
                host.Advance(1d / 60, 0);
                guest.Advance(1d / 60, 0);
            }
            Check(guest.Player.Online && guest.Player.Slot == 1 && !host.Player.Bot, "join from lobby");
            guest.Press('l');
            guest.Press('l');
            int scores = 0;
            for (i = 0; i < 3600; i++)
            {
                host.Advance(1d / 60, host.Player.World.Pilot(0));
                guest.Advance(1d / 60, guest.Player.World.Pilot(1));
                var world = host.Host.Game;
                if (world.Pause == 80 || world.Pause == 210)
                    scores++;
                if (world.Fish[0].P.Length > 1400 || world.Owner > 1)
                    throw new Exception("invalid world");
            }
            Check(scores >= 3 && guest.Player.Online && guest.Player.Dropped > 0,
                  "60 simulated seconds with packet loss and " + scores + " scores");
            guest.Press((char)27);
            for (i = 0; i < 205; i++)
                host.Advance(1d / 60, 0);
            guest.Press('j');
            guest.Press((char)13);
            for (i = 0; i < 30; i++)
            {
                host.Advance(1d / 60, 0);
                guest.Advance(1d / 60, 0);
            }
            Check(guest.Player.Online && !host.Player.Bot, "rejoin after peer timeout");
        }
    }
}

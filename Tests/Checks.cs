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
    static void CheckFullMatch()
    {
        using (var server = new Server(0))
        using (var first = new Client("127.0.0.1", server.Port))
        using (var second = new Client("127.0.0.1", server.Port))
        using (var waiting = new Client("127.0.0.1", server.Port))
        {
            for (int tick = 0; tick < 30; tick++)
            {
                first.Step(0);
                second.Step(0);
                server.Step();
            }
            int retained = first.Slot, released = second.Slot;
            Check(first.Online && second.Online && retained != released, "both match slots occupied");

            // Send the third peer first to expose any accidental eviction based on packet order.
            for (int tick = 0; tick < 60; tick++)
            {
                waiting.Step(Keys.Boost | Keys.Left);
                first.Step(0);
                second.Step(0);
                server.Step();
            }
            Check(!waiting.Online && first.Slot == retained && second.Slot == released &&
                  first.World.Tick >= 84 && second.World.Tick >= 84, "full match keeps both original peers");

            // The second client goes silent. Its slot remains reserved until the server timeout.
            for (int tick = 0; tick < 170; tick++)
            {
                first.Step(0);
                waiting.Step(0);
                server.Step();
            }
            Check(!waiting.Online && first.Online && !first.Bot, "silent peer retains its slot during grace period");
            for (int tick = 0; tick < 40; tick++)
            {
                first.Step(0);
                waiting.Step(0);
                server.Step();
            }
            Check(waiting.Online && waiting.Slot == released && first.Online && first.Slot == retained &&
                  !waiting.Bot && !first.Bot, "waiting peer acquires only the expired slot");
        }
    }

    static void CheckScoreFreeze()
    {
        using (var server = new Server(0))
        using (var viewer = new Client("127.0.0.1", server.Port))
        using (var scorer = new Client("127.0.0.1", server.Port))
        {
            for (int i = 0; i < 30; i++)
            {
                viewer.Step(0);
                scorer.Step(Keys.Left);
                server.Step();
            }
            Check(viewer.Online && scorer.Online && viewer.Slot != scorer.Slot, "score fixture connected");
            int slot = scorer.Slot;
            server.Game.Owner = slot;
            server.Game.Fish[slot].P = Arena.Gate[slot];
            server.Game.Fish[slot].V = new Vec();
            int round = viewer.World.Round;
            for (int i = 0; i < 12 && viewer.World.Pause == 0; i++)
            {
                viewer.Step(0);
                scorer.Step(0);
                server.Step();
            }
            Check(viewer.World.Score[slot] == 1 && viewer.World.Pause > 0, "received scoring snapshot");
            Check((viewer.Remote.P - viewer.World.Core).Length < .01f, "remote scorer freezes with cargo immediately");
            for (int i = 0; i < 100 && viewer.World.Round == round; i++)
            {
                viewer.Step(0);
                scorer.Step(0);
                server.Step();
            }
            Check(viewer.World.Round == round + 1 && viewer.World.Pause == 0 &&
                  (viewer.Remote.P - viewer.World.Fish[slot].P).Length < .01f, "new round starts at spawn");
        }
    }

    static void CheckJitter()
    {
        using (var session = new Session())
        {
            session.Press('h');
            var client = session.Player;
            for (int i = 0; i < 3; i++) session.Press('l');
            Check(session.Stats && client.Profile == 3, "L selects native jitter profile");
            int lastTick = 0;
            for (int tick = 0; tick < 600; tick++)
            {
                session.Advance(1d / 60, tick < 60 ? Keys.Right : 0);
                if (client.World.Tick < lastTick) throw new Exception("stale snapshot rewound game");
                lastTick = client.World.Tick;
            }
            Check(client.Online && lastTick > 575 && client.Dropped == 0, "jitter without artificial loss");
            Check(client.LateSnapshots > 0 && client.Network == "JITTER LATE " + client.LateSnapshots,
                  "HUD reports rejected late snapshots");
            session.Press('l');
            session.Press('l');
            Check(client.Profile == 0, "cycle back to LAN");
            for (int tick = 0; tick < 60; tick++) session.Advance(1d / 60, 0);
            Check(client.Online && client.Pending < 5 &&
                  (client.Local.P - session.Host.Game.Fish[client.Slot].P).Length < .01f,
                  "old packets drain and prediction converges on LAN");
        }
    }

    static void CheckBurst()
    {
        using (var session = new Session())
        {
            session.Start(true);
            var client = session.Player;
            var arena = session.Host.Game;
            double dt = 1d / Arena.Hz;
            for (int i = 0; i < 30; i++) session.Advance(dt, 0);
            for (int i = 0; i < 4; i++) session.Press('l');
            Check(client.Online && client.Profile == 4 && session.Stats, "select burst after joining");
            session.Press(' ');
            for (int i = 0; i < 6; i++) session.Advance(dt, 0);
            Check(client.Dropped == 6 && client.Network == "BURST DROP" &&
                  arena.Fish[client.Slot].Dash == 0, "first six commands lost including dash");
            session.Advance(dt, 0);
            Check(arena.Fish[client.Slot].Dash == 10 && client.Network == "BURST 100 MS",
                  "next command recovers dash");
            int activations = 1;
            for (int tick = 8; tick <= 120; tick++)
            {
                session.Advance(dt, 0);
                if (arena.Fish[client.Slot].Dash == 10) activations++;
            }
            Check(activations == 1 && client.Dropped == 6 && client.Online,
                  "no repeated dash after cooldown");
            session.Advance(dt, 0);
            Check(client.Dropped == 7, "second burst starts two seconds after first");
            session.Press('l');
            for (int i = 0; i < 12; i++) session.Advance(dt, 0);
            Check(client.Profile == 0 && client.Dropped == 7 && client.Pending < 5,
                  "LAN cancels active burst immediately");
        }
    }

    // A guest may open the game before the host does. Joining must not need a restart.
    static void CheckLateHost()
    {
        const int waitingTicks = Arena.Hz;
        const int joiningTicks = Arena.Hz / 2;
        int port;
        using (var closed = new Server(0))
        {
            port = closed.Port;
        }
        using (var guest = new Client("127.0.0.1", port))
        {
            for (var tick = 0; tick < waitingTicks; tick++)
            {
                guest.Step(0);
            }
            Check(!guest.Online, "guest waits while no host is listening");
            using (var host = new Server(port))
            {
                for (var tick = 0; tick < joiningTicks; tick++)
                {
                    guest.Step(0);
                    host.Step();
                }
                Check(guest.Online && guest.Bot, "waiting guest joins once the host starts");
            }
        }
    }

    static void CheckAckAge()
    {
        using (var server = new Server(0))
        using (var guest = new Client("127.0.0.1", server.Port))
        {
            for (int i = 0; i < 30; i++)
            {
                guest.Step(0);
                server.Step();
            }
            guest.Step(0); // Consume the last snapshot, then hold the server still.
            int pending = guest.Pending, tick = guest.World.Tick, ping = guest.Ping;
            int replayed = guest.Replayed;
            for (int i = 0; i < 18; i++) guest.Step(0);
            Check(replayed == pending && guest.Replayed == replayed, "stall adds no replay work");
            Check(guest.Online && guest.World.Tick == tick && guest.Ping == ping &&
                  guest.Pending == pending + 18 && guest.Latency == (pending + 18) * 1000 / Arena.Hz,
                  "ACK age advances between snapshots without changing ping");
            for (int i = 0; i < 15; i++)
            {
                guest.Step(0);
                server.Step();
            }
            Check(guest.World.Tick > tick && guest.Pending < 5, "fresh ACK clears simulated stall");
            guest.Prediction = false;
            for (int i = 0; i < 6; i++)
            {
                guest.Step(0);
                server.Step();
            }
            Check(guest.Replayed == 0 && guest.Pending > 0, "prediction off has no replay work");
        }
    }

    static void Main()
    {
        CheckAckAge();
        CheckLateHost();
        CheckBurst();
        CheckJitter();
        CheckFullMatch();
        CheckScoreFreeze();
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

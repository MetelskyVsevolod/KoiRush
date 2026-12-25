using System;
using System.Net;
using System.Threading;
using SyncShoal;

class Checks : ISyncTarget<int>
{
    int state, spawns, despawns;
    public int Capture() => state;
    public void OnSpawn()
    {
        spawns++;
    }
    public void Apply(int value)
    {
        state = value;
    }
    public void OnDespawn()
    {
        despawns++;
    }
    static int passed;
    static void Test(bool ok, string name)
    {
        if (!ok)
            throw new Exception(name);
        passed++;
    }
    static void CheckRouting()
    {
        var router = new ReplicaRouter<int>();
        var red = new Checks();
        var blue = new Checks();
        router.Register(10, 1, red);
        router.Register(11, 2, blue);
        Test(!router.Receive(1, 99, 0, 1, 3) && !router.Despawn(1, 99, 0, 2), "unknown object");
        Test(!router.Receive(2, 10, 99, 100, 5) && red.spawns == 0, "foreign spawn");
        Test(router.Receive(1, 10, 0, 1, 7) && router.Receive(2, 11, 0, 1, 8), "independent clocks");
        Test(!router.Despawn(1, 11, 4, 90) && blue.despawns == 0, "foreign despawn");
        Test(!router.Receive(1, 11, 0, 2, 9) && blue.Capture() == 8, "foreign write");
        Test(router.Receive(2, 11, 0, 2, 10) && red.Capture() == 7, "owner still writable");
        Test(router.Despawn(1, 10, 0, 3) && red.despawns == 1, "owner removal");
        bool duplicate = false;
        try { router.Register(10, 2, blue); }
        catch (ArgumentException) { duplicate = true; }
        Test(duplicate && !router.Receive(1, 10, 0, 4, 6), "duplicate preserves tombstone");
        Test(router.Receive(1, 10, 1, 0, 12) && red.spawns == 2 && blue.spawns == 1, "owner reuse");
    }

    static void CheckRecovery()
    {
        var source = new ReplicaRouter<int>();
        var viewer = new ReplicaRouter<int>();
        var local = new Checks();
        var remote = new Checks();
        source.Register(10, 1, local);
        viewer.Register(10, 1, remote);
        ReplicaCheckpoint<int> live, gone;
        Test(!source.TryGetCheckpoint(99, out live) && !source.TryGetCheckpoint(10, out live),
             "no update for unknown or unseen ID");
        source.Receive(1, 10, 2, 5, 7);
        source.Receive(1, 10, 2, 9, 8);
        local.Apply(100); // Presentation may already have advanced beyond the wire state.
        Test(source.TryGetCheckpoint(10, out live) && live.State == 8 && live.Tick == 9, "accepted state");
        Test(!viewer.Restore(2, 10, live) && remote.spawns == 0, "foreign checkpoint");
        Test(viewer.Restore(1, 10, live) && remote.Capture() == 8 && remote.spawns == 1, "late join");
        Test(!viewer.Restore(1, 10, live) && !viewer.Receive(1, 10, 2, 8, 3), "duplicate and stale state");

        source.Despawn(1, 10, 2, 10); // Drop this datagram. The next checkpoint must repair the viewer.
        Test(source.TryGetCheckpoint(10, out gone) && !gone.Active && gone.State == 0, "cleared state");
        Test(!viewer.Restore(2, 10, gone) && viewer.Restore(1, 10, gone), "recover missed despawn");
        Test(!viewer.Restore(1, 10, gone) && remote.despawns == 1, "idempotent removal");
        var newcomer = new ReplicaRouter<int>();
        var target = new Checks();
        newcomer.Register(10, 1, target);
        Test(newcomer.Restore(1, 10, gone) && !newcomer.Restore(1, 10, live) &&
             target.spawns == 0 && target.despawns == 0, "late join after removal");
        Test(viewer.Receive(1, 10, 3, 0, 42) && !viewer.Restore(1, 10, gone) &&
             remote.Capture() == 42 && remote.despawns == 1, "delayed removal after ID reuse");
    }

    static string JitterTrace(int seed)
    {
        var network = new PacketDelay(new Random(seed), allowReordering: true);
        for (int i = 0; i < 64; i++)
            network.Enqueue(new byte[] { (byte)i }, i, 1, 9, .15);
        var trace = new System.Text.StringBuilder();
        int received = 0, previous = -1;
        bool reordered = false;
        var seen = new bool[64];
        for (int tick = 0; tick <= 72; tick++)
        {
            byte[] packet;
            while (network.TryTake(tick, out packet))
            {
                int id = packet[0];
                if (seen[id] || tick - id < 1 || tick - id > 9)
                    throw new Exception("duplicate or outside jitter window");
                seen[id] = true;
                reordered |= id < previous;
                previous = id;
                received++;
                trace.Append(tick).Append('/').Append(id).Append(' ');
            }
        }
        Test(reordered && network.Dropped > 0 && received + network.Dropped == 64, "jitter and loss");
        return trace.ToString();
    }

    static void CheckDelay()
    {
        var fifo = new PacketDelay(new Random(1));
        var ordered = new PacketDelay(new Random(1), true);
        foreach (var queue in new[] { fifo, ordered })
        {
            queue.Enqueue(new byte[] { 1 }, 0, 8, 0);
            queue.Enqueue(new byte[] { 2 }, 1, 2, 0);
            queue.Enqueue(new byte[] { 3 }, 2, 1, 0);
        }
        byte[] data;
        Test(!fifo.TryTake(3, out data) && fifo.TryTake(8, out data) && data[0] == 1, "legacy FIFO");
        Test(!ordered.TryTake(2, out data) && ordered.TryTake(3, out data) && data[0] == 2 &&
             ordered.TryTake(3, out data) && data[0] == 3, "stable ties after overtaking");
        Test(!ordered.TryTake(7, out data) && ordered.TryTake(8, out data) && data[0] == 1 &&
             !ordered.TryTake(8, out data), "delayed packet drains once");
        bool rejected = false;
        try { ordered.Enqueue(new byte[1], 0, 4, 2, 0); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Test(rejected, "inverted jitter range");
        Test(JitterTrace(725) == JitterTrace(725), "repeatable jitter trace");
    }

    static void CheckLossBurst()
    {
        foreach (bool reorder in new[] { false, true })
        {
            var link = new PacketDelay(new Random(4), reorder);
            link.SetLossBurst(10, 3);
            link.Enqueue(new byte[] { 1 }, 9, 2, 0);
            link.Enqueue(new byte[] { 2 }, 10, 0, 0);
            link.Enqueue(new byte[] { 3 }, 10, 0, 1);
            link.Enqueue(new byte[] { 4 }, 12, 0, 0);
            link.Enqueue(new byte[] { 5 }, 13, 0, 0);
            byte[] data;
            Test(link.Dropped == 3 && link.InLossBurst(10) && !link.InLossBurst(13), "burst boundaries");
            Test(link.TryTake(11, out data) && data[0] == 1 && !link.TryTake(12, out data),
                 "preserve in-flight traffic");
            Test(link.TryTake(13, out data) && data[0] == 5 && !link.TryTake(13, out data),
                 "resume after skipped ticks");
            link.SetLossBurst(int.MaxValue - 1, 4);
            Test(link.InLossBurst(int.MaxValue) && !link.InLossBurst(10), "replace without overflow");
            bool rejected = false;
            try { link.SetLossBurst(0, -1); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Test(rejected && link.InLossBurst(int.MaxValue), "invalid duration preserves schedule");
            link.SetLossBurst(0, 0);
            Test(!link.InLossBurst(int.MaxValue) && !link.InLossBurst(0), "cancel burst");
        }
    }

    static bool Await(UdpChannel channel, out byte[] data, out IPEndPoint sender)
    {
        const int attempts = 200;
        const int pauseMilliseconds = 5;
        for (var i = 0; i < attempts; i++)
        {
            if (channel.TryReceive(out data, out sender))
            {
                return true;
            }
            Thread.Sleep(pauseMilliseconds);
        }
        data = null;
        sender = null;
        return false;
    }

    // Send to a port that was just closed. Loopback returns the report before the pause ends.
    static UdpChannel ChannelWithReport(out int closedPort)
    {
        const int reportMilliseconds = 50;
        using (var closed = new UdpChannel(0))
        {
            closedPort = closed.Port;
        }
        var channel = new UdpChannel(IPAddress.Loopback, closedPort);
        channel.Send(new byte[] { 1 });
        Thread.Sleep(reportMilliseconds);
        return channel;
    }

    static void CheckUnreachablePeer()
    {
        byte[] data;
        IPEndPoint sender;
        int port;
        using (var client = ChannelWithReport(out port))
        {
            Test(!client.TryReceive(out data, out sender) && data == null && sender == null, "report is not a packet");
            Test(client.Unreachable == 1, "count closed port");
            using (var server = new UdpChannel(port))
            {
                client.Send(new byte[] { 2 });
                Test(Await(server, out data, out sender) && data[0] == 2, "same channel reaches a late server");
                server.Send(new byte[] { 3 }, sender);
                Test(Await(client, out data, out sender) && data[0] == 3 && client.Unreachable == 1, "reply");
            }
        }
        using (var client = ChannelWithReport(out port))
        using (var server = new UdpChannel(port))
        {
            client.Send(new byte[] { 4 });
            Test(Await(server, out data, out sender) && data[0] == 4, "report does not swallow the next send");
        }
        using (var client = ChannelWithReport(out port))
        using (var server = new UdpChannel(port))
        {
            const int deliveryMilliseconds = 50;
            server.Send(new byte[] { 5 }, new IPEndPoint(IPAddress.Loopback, client.Port));
            Thread.Sleep(deliveryMilliseconds);
            Test(client.TryReceive(out data, out sender) && data[0] == 5, "report does not hide a waiting packet");
        }
    }

    static void Main()
    {
        CheckUnreachablePeer();
        CheckLossBurst();
        CheckDelay();
        CheckRouting();
        CheckRecovery();
        var inputs = new InputHistory<int>(3);
        for (int i = 1; i <= 4; i++)
            inputs.Record(i, 17 * i);
        Test(!inputs.Contains(1) && !inputs.Contains(5) && inputs.SentAt(2) == 34, "ring retention");
        Test(inputs.Replay(2, 0, (s, i) => s * 10 + i) == 34, "ordered replay");
        var buffer = new SnapshotBuffer<int>(2, 4);
        int a, b;
        float f;
        Test(!buffer.Advance(out a, out b, out f), "empty");
        buffer.Push(10, 1);
        Test(!buffer.Push(9, 4) && !buffer.Push(10, 3), "stale");
        buffer.Push(13, 2);
        buffer.Advance(out a, out b, out f);
        Test(a == 1 && b == 2 && f == 0, "no extrapolation");
        buffer.Advance(out a, out b, out f);
        Test(Math.Abs(f - 1f / 3) < .0001, "fractional tick");
        buffer.Push(50, 7);
        buffer.Advance(out a, out b, out f);
        Test(a == 2 && b == 7 && f > .9, "catch up");
        buffer.Clear();
        Test(buffer.Push(0, 2), "reset clock");
        var delay = new PacketDelay(new Random(1));
        delay.Enqueue(new byte[] { 7 }, 3, 2, 0);
        delay.Enqueue(new byte[] { 9 }, 3, 0, 1);
        byte[] packet;
        Test(!delay.TryTake(4, out packet) && delay.TryTake(5, out packet) && packet[0] == 7 &&
                 delay.Dropped == 1,
             "delay and loss");
        var target = new Checks();
        var r = new Replica<int>(target);
        Test(r.Receive(0, 1, 5) && r.Receive(0, 3, 6) && !r.Receive(0, 2, 8) && target.Capture() == 6 &&
                 target.spawns == 1,
             "spawn");
        Test(!r.Despawn(0, 2) && r.Despawn(0, 4) && !r.Receive(0, 5, 7), "late state");
        Test(r.Despawn(1, 1) && !r.Receive(1, 0, 4) && target.despawns == 1, "despawn before spawn");
        Test(r.Receive(2, 0, 9) && !r.Despawn(1, 40) && target.spawns == 2, "reuse");
        Test(r.Receive(3, 1, 5) && target.despawns == 2 && target.spawns == 3, "replace live");
        Console.WriteLine(passed + " SyncShoal checks passed");
    }
}

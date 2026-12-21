using System;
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
    static void Main()
    {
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

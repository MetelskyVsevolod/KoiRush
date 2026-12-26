using System;
using System.Net;
using System.Net.Sockets;
using SyncShoal;

namespace KoiRush
{
    public sealed class Client : IDisposable
    {
        readonly PacketDelay incoming, outgoing;
        readonly UdpChannel udp;
        readonly InputHistory<Keys> history = new InputHistory<Keys>();
        readonly SnapshotBuffer<Arena> frames = new SnapshotBuffer<Arena>();
        int seq => history.Sequence;
        int dash, lastSeen = -999;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        int lastAck;
        public int Ping, Slot;
        // ACK age advances on client ticks even when the server has stopped sending.
        public int Pending => Online ? seq - lastAck : 0;
        public int Latency => (int)(Pending * 1000L / Arena.Hz);
        public int Replayed { get; private set; }
        public const int ProfileCount = 5;
        const int BurstProfile = 4;
        int profile, burstOrigin;
        public int Profile
        {
            get => profile;
            set
            {
                if (profile == value) return;
                outgoing.SetLossBurst(0, 0);
                profile = value;
                burstOrigin = seq;
            }
        }
        public int LateSnapshots { get; private set; }
        public int Dropped => incoming.Dropped + outgoing.Dropped;
        public bool Bot, Prediction = true, Ghost;
        public float Correction;
        public Arena World = new Arena();
        public Swimmer Local, Remote;
        public bool Online => seq - lastSeen < 120;
        public string Network => Profile == BurstProfile ?
                                     (outgoing.InLossBurst(seq) ? "BURST DROP" : "BURST 100 MS") :
                                 Profile == 3 ? "JITTER LATE " + LateSnapshots :
                                 Profile == 2 ? "233 ms / 8% loss" : Profile == 1 ? "133 ms" : "LAN";
        public Client(string ip, int port)
        {
            udp = new UdpChannel(IPAddress.Parse(ip), port);
            var random = new Random(725);
            incoming = new PacketDelay(random, allowReordering: true);
            outgoing = new PacketDelay(random, allowReordering: true);
        }
        void Enqueue(PacketDelay queue, byte[] bytes)
        {
            if (Profile == 3)
            {
                // Vary both directions independently of the simulation clock.
                queue.Enqueue(bytes, seq, 1, 9, 0);
                return;
            }
            queue.Enqueue(bytes, seq, Profile == 2 ? 7 : Profile == 1 ? 4 : 0, Profile == 2 ? .08 : 0);
        }
        static Swimmer Predict(Swimmer state, Keys input)
        {
            state.Move(input);
            return state;
        }
        void Accept(byte[] data)
        {
            var next = Protocol.Decode(data, out int slot, out int ack, out bool bot);
            if (next == null || !history.Contains(ack))
                return;
            if (Online && next.Tick <= World.Tick)
            {
                LateSnapshots++;
                return;
            }
            // Cross-player contact is never predicted locally. Replay only our movement.
            // A score freezes the arena immediately. Discard pre-goal interpolation frames.
            bool reset = !Online || World.Round != next.Round || Slot != slot ||
                         (World.Pause == 0 && next.Pause > 0);
            World = next;
            Slot = slot;
            Bot = bot;
            lastSeen = seq;
            if (ack != lastAck)
            {
                Ping = (int)(clock.ElapsedMilliseconds - history.SentAt(ack));
                lastAck = ack;
            }
            Replayed = 0;
            Swimmer before = Local;
            Local = World.Fish[Slot];
            if (Prediction && World.Pause == 0)
            {
                Local = history.Replay(ack, Local, Predict);
                Replayed = seq - ack;
            }
            Correction = reset ? 0 : (before.P - Local.P).Length;
            if (reset)
                frames.Clear();
            frames.Push(World.Tick, World);
        }
        void Interpolate()
        {
            if (!frames.Advance(out Arena left, out Arena right, out float blend))
                return;
            Remote = left.Fish[1 - Slot];
            Remote.P += (right.Fish[1 - Slot].P - Remote.P) * blend;
        }
        public void Step(Keys keys)
        {
            history.Record(keys, clock.ElapsedMilliseconds);
            if ((keys & Keys.Boost) != 0)
                dash = seq;
            if (Online && Prediction && World.Pause == 0)
                Local.Move(keys);
            // Drop six consecutive commands at 60 Hz. Keep returning snapshots visible.
            if (Profile == BurstProfile && (seq - burstOrigin - 1) % (2 * Arena.Hz) == 0)
                outgoing.SetLossBurst(seq, Arena.Hz / 10);
            Enqueue(outgoing, Protocol.Command(seq, keys & ~Keys.Boost, dash));
            try
            {
                while (outgoing.TryTake(seq, out byte[] packet))
                    udp.Send(packet);
                for (int n = 0; n < 32 && udp.TryReceive(out byte[] bytes, out _); n++)
                    Enqueue(incoming, bytes);
            }
            catch (SocketException)
            {
            } // server may not have started yet
            while (incoming.TryTake(seq, out byte[] data))
                Accept(data);
            Interpolate();
        }
        public void Dispose() => udp.Dispose();
    }
}

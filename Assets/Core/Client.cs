using System;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;

namespace KoiRush
{
    public sealed class Client : IDisposable
    {
        struct Packet
        {
            public int Due;
            public byte[] Bytes;
        }
        readonly Queue<Packet> incoming = new Queue<Packet>(), outgoing = new Queue<Packet>();
        readonly UdpClient udp = new UdpClient(AddressFamily.InterNetwork);
        readonly Random random = new Random(725);
        readonly Keys[] history = new Keys[256];
        readonly List<Arena> frames = new List<Arena>();
        int seq, dash, lastSeen = -999, renderTick;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly long[] sent = new long[256];
        int lastAck;
        public int Ping, Slot, Latency, Pending, Profile, Dropped;
        public bool Bot, Prediction = true, Ghost;
        public float Correction;
        public Arena World = new Arena();
        public Swimmer Local, Remote;
        public bool Online => seq - lastSeen < 120;
        public string Network => Profile == 0 ? "LAN" : Profile == 1 ? "133 ms" : "233 ms / 8% loss";
        public Client(string ip, int port)
        {
            udp.Connect(IPAddress.Parse(ip), port);
        }
        void Enqueue(Queue<Packet> queue, byte[] bytes)
        {
            if (Profile == 2 && random.NextDouble() < .08)
            {
                Dropped++;
                return;
            }
            queue.Enqueue(new Packet { Bytes = bytes, Due = seq + (Profile == 2   ? 7
                                                                   : Profile == 1 ? 4
                                                                                  : 0) });
        }
        void Accept(byte[] data)
        {
            var next = Protocol.Decode(data, out int slot, out int ack, out bool bot);
            if (next == null || ack > seq || ack <= 0 || seq - ack >= history.Length)
                return;
            if (Online && next.Tick <= World.Tick)
                return;
            // Cross-player contact is never predicted locally. Replay only our movement.
            bool reset = !Online || World.Round != next.Round || Slot != slot;
            World = next;
            Slot = slot;
            Bot = bot;
            lastSeen = seq;
            if (ack != lastAck)
            {
                Ping = (int)(clock.ElapsedMilliseconds - sent[ack % sent.Length]);
                lastAck = ack;
            }
            Pending = seq - ack;
            Latency = Pending * 1000 / Arena.Hz;
            Swimmer before = Local;
            Local = World.Fish[Slot];
            if (Prediction && World.Pause == 0)
                for (int i = ack + 1; i <= seq; i++)
                    Local.Move(history[i % history.Length]);
            Correction = reset ? 0 : (before.P - Local.P).Length;
            if (reset)
            {
                frames.Clear();
                renderTick = World.Tick - 6;
            }
            frames.Add(World);
        }
        void Interpolate()
        {
            if (frames.Count == 0)
                return;
            if (renderTick < World.Tick)
                renderTick++;
            renderTick = Math.Max(renderTick, World.Tick - 9);
            while (frames.Count > 1 && frames[1].Tick <= renderTick)
                frames.RemoveAt(0);
            Arena left = frames[0], right = frames[Math.Min(1, frames.Count - 1)];
            Remote = left.Fish[1 - Slot];
            if (right.Tick > left.Tick)
                Remote.P += (right.Fish[1 - Slot].P - Remote.P) *
                            ((renderTick - left.Tick) / (float)(right.Tick - left.Tick));
        }
        public void Step(Keys keys)
        {
            seq++;
            sent[seq % sent.Length] = clock.ElapsedMilliseconds;
            history[seq % history.Length] = keys;
            if ((keys & Keys.Boost) != 0)
                dash = seq;
            if (Online && Prediction && World.Pause == 0)
                Local.Move(keys);
            Enqueue(outgoing, Protocol.Command(seq, keys & ~Keys.Boost, dash));
            try
            {
                while (outgoing.Count > 0 && outgoing.Peek().Due <= seq)
                {
                    var packet = outgoing.Dequeue().Bytes;
                    udp.Send(packet, packet.Length);
                }
                IPEndPoint ep = null;
                for (int n = 0; n < 32 && udp.Client.Poll(0, SelectMode.SelectRead); n++)
                    Enqueue(incoming, udp.Receive(ref ep));
            }
            catch (SocketException)
            {
            } // server may not have started yet
            while (incoming.Count > 0 && incoming.Peek().Due <= seq)
                Accept(incoming.Dequeue().Bytes);
            Interpolate();
        }
        public void Dispose() => udp.Close();
    }
}

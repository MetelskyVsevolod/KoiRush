using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace SyncShoal
{
    // Tick-driven IPv4 transport. Call on the simulation thread and bound each receive loop.
    public sealed class UdpChannel : IDisposable
    {
        readonly UdpClient socket;
        public int Port => ((IPEndPoint)socket.Client.LocalEndPoint).Port;

        public UdpChannel(int port, bool lan = false)
        {
            socket = new UdpClient(new IPEndPoint(lan ? IPAddress.Any : IPAddress.Loopback, port));
        }

        public UdpChannel(IPAddress server, int port)
        {
            socket = new UdpClient(AddressFamily.InterNetwork);
            try
            {
                socket.Connect(server, port);
            }
            catch
            {
                socket.Close();
                throw;
            }
        }

        public bool TryReceive(out byte[] bytes, out IPEndPoint sender)
        {
            sender = null;
            bytes = null;
            if (!socket.Client.Poll(0, SelectMode.SelectRead))
                return false;
            bytes = socket.Receive(ref sender);
            return true;
        }

        public void Send(byte[] bytes) => socket.Send(bytes, bytes.Length);
        public void Send(byte[] bytes, IPEndPoint peer) => socket.Send(bytes, bytes.Length, peer);
        public void Dispose() => socket.Close();
    }

    // Tick-based delay simulator. The caller transfers ownership of the byte array until delivery.
    public sealed class PacketDelay
    {
        struct Packet
        {
            public int Due;
            public byte[] Data;
        }
        readonly Queue<Packet> packets = new Queue<Packet>();
        // Small simulation windows only. Keep earliest arrivals at the end for cheap removal.
        readonly List<Packet> scheduled;
        readonly Random random;
        public int Dropped { get; private set; }
        int burstStart;
        long burstEnd;

        // Replace the loss window. Already scheduled datagrams remain in flight.
        public void SetLossBurst(int firstTick, int durationTicks)
        {
            if (durationTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(durationTicks));
            burstStart = firstTick;
            burstEnd = (long)firstTick + durationTicks;
        }

        public bool InLossBurst(int tick) => tick >= burstStart && tick < burstEnd;

        public PacketDelay(Random random) : this(random, false) {}

        public PacketDelay(Random random, bool allowReordering)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (allowReordering) scheduled = new List<Packet>();
        }

        public void Enqueue(byte[] data, int tick, int delay, double loss)
        {
            Enqueue(data, tick, delay, delay, loss);
        }

        // Draw a uniform delay from the inclusive range after simulating packet loss.
        public void Enqueue(byte[] data, int tick, int minimumDelay, int maximumDelay, double loss)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (minimumDelay < 0)
                throw new ArgumentOutOfRangeException(nameof(minimumDelay));
            if (maximumDelay < minimumDelay || maximumDelay > int.MaxValue - (long)tick)
                throw new ArgumentOutOfRangeException(nameof(maximumDelay));
            if (!(loss >= 0 && loss <= 1))
                throw new ArgumentOutOfRangeException(nameof(loss));
            if (InLossBurst(tick) || (loss > 0 && random.NextDouble() < loss))
            {
                Dropped++;
                return;
            }
            int delay = minimumDelay;
            if (minimumDelay != maximumDelay)
                delay += (int)(random.NextDouble() * (maximumDelay - minimumDelay + 1.0));
            var packet = new Packet { Due = checked(tick + delay), Data = data };
            if (scheduled == null)
            {
                packets.Enqueue(packet);
                return;
            }
            int index = scheduled.Count;
            while (index > 0 && scheduled[index - 1].Due <= packet.Due) index--;
            scheduled.Insert(index, packet);
        }

        public bool TryTake(int tick, out byte[] data)
        {
            data = null;
            if (scheduled != null)
            {
                int last = scheduled.Count - 1;
                if (last < 0 || scheduled[last].Due > tick) return false;
                data = scheduled[last].Data;
                scheduled.RemoveAt(last);
                return true;
            }
            if (packets.Count == 0 || packets.Peek().Due > tick)
                return false;
            data = packets.Dequeue().Data;
            return true;
        }
    }
}

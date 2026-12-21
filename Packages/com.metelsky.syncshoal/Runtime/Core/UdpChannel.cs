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

    // FIFO delay simulator. The caller transfers ownership of the byte array until delivery.
    public sealed class PacketDelay
    {
        struct Packet
        {
            public int Due;
            public byte[] Data;
        }
        readonly Queue<Packet> packets = new Queue<Packet>();
        readonly Random random;
        public int Dropped { get; private set; }

        public PacketDelay(Random random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public void Enqueue(byte[] data, int tick, int delay, double loss)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (delay < 0)
                throw new ArgumentOutOfRangeException(nameof(delay));
            if (!(loss >= 0 && loss <= 1))
                throw new ArgumentOutOfRangeException(nameof(loss));
            if (loss > 0 && random.NextDouble() < loss)
            {
                Dropped++;
                return;
            }
            packets.Enqueue(new Packet { Due = checked(tick + delay), Data = data });
        }

        public bool TryTake(int tick, out byte[] data)
        {
            data = null;
            if (packets.Count == 0 || packets.Peek().Due > tick)
                return false;
            data = packets.Dequeue().Data;
            return true;
        }
    }
}

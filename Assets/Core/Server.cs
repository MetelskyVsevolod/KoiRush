using System;
using System.Net;
using System.Net.Sockets;

namespace KoiRush
{
    public sealed class Server : IDisposable
    {
        class Peer
        {
            public IPEndPoint Address;
            public int Ack, LastTick;
            public Keys Held;
            public bool Boost;
        }
        readonly Peer[] peers = new Peer[2];
        readonly UdpClient udp;
        public readonly Arena Game = new Arena();
        public int Port => ((IPEndPoint)udp.Client.LocalEndPoint).Port;
        public Server(int port, bool lan = false)
        {
            udp = new UdpClient(new IPEndPoint(lan ? IPAddress.Any : IPAddress.Loopback, port));
        }
        void Receive()
        {
            IPEndPoint from = null;
            for (int n = 0; n < 64 && udp.Client.Poll(0, SelectMode.SelectRead); n++)
            {
                byte[] data = udp.Receive(ref from);
                if (!Protocol.ReadCommand(data, out int seq, out Keys keys, out int dash))
                    continue;
                int i = Array.FindIndex(peers, p => p != null && p.Address.Equals(from));
                if (i < 0)
                {
                    i = Array.IndexOf(peers, null);
                    if (i < 0)
                        continue;
                    peers[i] = new Peer { Address = from };
                }
                Peer peer = peers[i];
                if (seq <= peer.Ack)
                    continue;
                // Last dash sequence is repeated until replaced, so a lost edge can recover.
                peer.Boost |= dash > peer.Ack && seq - dash < 10;
                peer.Ack = seq;
                peer.Held = keys;
                peer.LastTick = Game.Tick;
            }
        }
        Keys Input(int i)
        {
            Peer p = peers[i];
            if (p == null)
                return Game.Pilot(i);
            Keys k = Game.Tick - p.LastTick > 9 ? 0 : p.Held;
            if (p.Boost)
                k |= Keys.Boost;
            p.Boost = false;
            return k;
        }
        public void Step()
        {
            for (int i = 0; i < 2; i++)
                if (peers[i] != null && Game.Tick - peers[i].LastTick >= 180)
                    peers[i] = null;
            try
            {
                Receive();
            }
            catch (SocketException)
            {
            }
            if (peers[0] == null && peers[1] == null)
            {
                Game.Tick++;
                return;
            }
            // Even a burst of 64 commands advances the world by just one tick.
            Game.Step(Input(0), Input(1));
            if (Game.Tick % 3 != 0)
                return;
            for (int i = 0; i < 2; i++)
            {
                Peer p = peers[i];
                if (p == null)
                    continue;
                var bytes = Protocol.Snapshot(Game, i, p.Ack, peers[1 - i] == null);
                try
                {
                    udp.Send(bytes, bytes.Length, p.Address);
                }
                catch (SocketException)
                {
                }
            }
        }
        public void Dispose() => udp.Close();
    }
}

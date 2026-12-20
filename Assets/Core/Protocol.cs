using System;
using System.IO;

namespace KoiRush
{
    // Fixed-size little-endian datagrams. Inputs never contain positions or scores.
    public static class Protocol
    {
        const int Magic = 0x534C5001;
        public static byte[] Command(int seq, Keys keys, int dash)
        {
            var w = new BinaryWriter(new MemoryStream(13));
            w.Write(Magic);
            w.Write(seq);
            w.Write((byte)keys);
            w.Write(dash);
            return ((MemoryStream)w.BaseStream).ToArray();
        }
        public static bool ReadCommand(byte[] data, out int seq, out Keys keys, out int dash)
        {
            seq = dash = 0;
            keys = 0;
            if (data.Length != 13)
                return false;
            var r = new BinaryReader(new MemoryStream(data));
            if (r.ReadInt32() != Magic)
                return false;
            seq = r.ReadInt32();
            keys = (Keys)r.ReadByte();
            dash = r.ReadInt32();
            return seq > 0 && (int)keys < 16 && dash >= 0 && dash <= seq;
        }
        static void Write(BinaryWriter w, Vec v)
        {
            w.Write(v.X);
            w.Write(v.Y);
        }
        static Vec Read(BinaryReader r) => new Vec(r.ReadSingle(), r.ReadSingle());
        public static byte[] Snapshot(Arena a, int slot, int ack, bool bot)
        {
            var w = new BinaryWriter(new MemoryStream(121));
            w.Write(Magic);
            w.Write(slot);
            w.Write(ack);
            w.Write(bot);
            w.Write(a.Tick);
            w.Write(a.Round);
            w.Write(a.Owner);
            w.Write(a.Pause);
            w.Write(a.Shield);
            Write(w, a.Core);
            for (int i = 0; i < 2; i++)
            {
                var s = a.Fish[i];
                w.Write(a.Score[i]);
                Write(w, s.P);
                Write(w, s.V);
                Write(w, s.Face);
                w.Write(s.Cool);
                w.Write(s.Dash);
                w.Write(s.Stun);
            }
            return ((MemoryStream)w.BaseStream).ToArray();
        }
        public static Arena Decode(byte[] data, out int slot, out int ack, out bool bot)
        {
            slot = ack = 0;
            bot = false;
            if (data.Length != 121)
                return null;
            var r = new BinaryReader(new MemoryStream(data));
            if (r.ReadInt32() != Magic)
                return null;
            slot = r.ReadInt32();
            ack = r.ReadInt32();
            bot = r.ReadBoolean();
            var a = new Arena { Tick = r.ReadInt32(),  Round = r.ReadInt32(),  Owner = r.ReadInt32(),
                                Pause = r.ReadInt32(), Shield = r.ReadInt32(), Core = Read(r) };
            if (slot < 0 || slot > 1 || a.Owner < -1 || a.Owner > 1)
                return null;
            for (int i = 0; i < 2; i++)
            {
                a.Score[i] = r.ReadInt32();
                a.Fish[i] = new Swimmer { P = Read(r),          V = Read(r),          Face = Read(r),
                                         Cool = r.ReadInt32(), Dash = r.ReadInt32(), Stun = r.ReadInt32() };
            }
            return a;
        }
    }
}

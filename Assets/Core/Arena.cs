using System;

namespace KoiRush
{
    public struct Vec
    {
        public float X, Y;
        public Vec(float x, float y)
        {
            X = x;
            Y = y;
        }
        public static Vec operator +(Vec a, Vec b) => new Vec(a.X + b.X, a.Y + b.Y);
        public static Vec operator -(Vec a, Vec b) => new Vec(a.X - b.X, a.Y - b.Y);
        public static Vec operator *(Vec a, float n) => new Vec(a.X * n, a.Y *n);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public Vec Unit => this * (1 / Math.Max(.001f, Length));
        public Vec Side => new Vec(-Y, X);
        public static Vec Polar(double a) => new Vec((float)Math.Cos(a), (float)Math.Sin(a));
        public static float Dot(Vec a, Vec b) => a.X * b.X + a.Y * b.Y;
    }

    [Flags]
    public enum Keys : byte
    {
        Left = 1,
        Right = 2,
        Up = 4,
        Down = 8,
        Boost = 16
    }

    public struct Swimmer
    {
        public Vec P, V, Face;
        public int Dash, Cool, Stun;
        public void Move(Keys keys)
        {
            if (Cool > 0)
                Cool--;
            if (Dash > 0)
                Dash--;
            if (Stun > 0)
            {
                Stun--;
                V = V * .90f;
            }
            else if (Dash == 0)
            {
                int bits = (int)keys;
                Vec input = new Vec((bits >> 1 & 1) - (bits & 1), (bits >> 3 & 1) - (bits >> 2 & 1)).Unit;
                if (input.Length > .5f)
                    Face = input;
                V = V * .78f + input * 1.14f;
                if ((keys & Keys.Boost) != 0 && Cool == 0)
                {
                    Dash = 10;
                    Cool = 90;
                    V = Face * 15;
                }
            }
            P += V;
            foreach (Vec pylon in Arena.Pylons)
            {
                Vec delta = P - pylon;
                if (delta.Length >= 60)
                    continue;
                Vec normal = delta.Length < .001f ? Face : delta.Unit;
                P = pylon + normal * 60;
                V -= normal * Math.Min(0, Vec.Dot(V, normal));
            }
            P.X = Math.Min(1136, Math.Max(64, P.X));
            P.Y = Math.Min(610, Math.Max(140, P.Y));
        }
    }

    public sealed class Arena
    {
        public const int Hz = 60, Target = 3;
        public static readonly Vec[] Pylons = { new Vec(392, 259), new Vec(808, 259), new Vec(392, 491),
                                                new Vec(808, 491) };
        public static readonly Vec[] Gate = { new Vec(110, 375), new Vec(1090, 375) };
        public readonly Swimmer[] Fish = new Swimmer[2];
        public readonly int[] Score = new int[2];
        public int Tick, Owner = -1, Pause, Shield, Round;
        public Vec Core = new Vec(600, 375);
        public bool Won => Score[0] >= Target || Score[1] >= Target;
        public Arena()
        {
            Reset();
        }
        void Reset()
        {
            if (Won)
            {
                Score[0] = Score[1] = 0;
            }
            Round++;
            Owner = -1;
            Shield = 0;
            Core = new Vec(600, 375 + ((Round + 2) % 3 == 0 ? 0 : Round % 3 == 2 ? -108 : 108));
            for (int i = 0; i < 2; i++)
                Fish[i] = new Swimmer { P = Gate[i] + new Vec(i == 0 ? 105 : -105, 0),
                                       Face = new Vec(i == 0 ? 1 : -1, 0) };
        }
        public Keys Pilot(int i)
        {
            Swimmer s = Fish[i];
            Vec target = Owner == i ? Gate[i] : Owner < 0 ? Core : Fish[Owner].P;
            Vec delta = target - s.P;
            Vec aim = delta;
            foreach (Vec p in Pylons)
            {
                Vec d = p - s.P;
                float along = Vec.Dot(d, delta.Unit);
                if (along > 0 && along < Math.Min(delta.Length, 140) &&
                    Math.Abs(Vec.Dot(d, delta.Unit.Side)) < 66)
                    aim = new Vec(0, p.Y < 375 ? 1 : -1) * 100;
            }
            int k = (aim.X > 14 ? 2 : aim.X < -14 ? 1 : 0) | (aim.Y > 14 ? 8 : aim.Y < -14 ? 4 : 0);
            if (Owner == 1 - i && delta.Length < 145 && Shield < 6)
                k |= 16;
            return (Keys)k;
        }
        public void Step(Keys left, Keys right)
        {
            Tick++;
            if (Pause > 0)
            {
                if (--Pause == 0)
                    Reset();
                return;
            }
            Fish[0].Move(left);
            Fish[1].Move(right);
            if (Shield > 0)
                Shield--;
            if (Owner < 0)
            {
                float a = (Fish[0].P - Core).Length, b = (Fish[1].P - Core).Length;
                if (Math.Min(a, b) > 36)
                    return;
                Owner = a == b ? Round % 2 : a < b ? 0 : 1;
                Shield = 12;
            }
            int challenger = 1 - Owner;
            Vec hit = Fish[Owner].P - Fish[challenger].P;
            if (Shield == 0 && Fish[challenger].Dash > 0 && hit.Length < 48)
            {
                Fish[Owner].Stun = 20;
                Fish[Owner].Dash = 0;
                Fish[Owner].V = Fish[challenger].Face * 10;
                Owner = challenger;
                Shield = 30;
            }
            Core = Fish[Owner].P;
            if ((Core - Gate[Owner]).Length < 64)
            {
                Score[Owner]++;
                Pause = Won ? 210 : 80;
            }
        }
    }
}

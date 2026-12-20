using System;
using System.IO;
namespace KoiRush
{
    public enum Cue
    {
        Dash,
        Pick,
        Steal,
        Score,
        Win
    }
    public static class Chimes
    {
        public const int Rate = 24000;
        static readonly int[][] pitches = { new[] { 294, 392 }, new[] { 587, 880 }, new[] { 740, 494, 660 },
                                            new[] { 440, 587, 740, 880 },
                                            new[] { 440, 587, 740, 880, 1175, 1480 } };
        public static float[] Render(Cue cue)
        {
            int[] notes = pitches[(int)cue];
            int step = cue == Cue.Dash ? 900 : 2100;
            var samples = new float[step * notes.Length + 7600];
            for (int n = 0; n < notes.Length; n++)
                for (int i = n * step; i < samples.Length; i++)
                {
                    double t = (i - n * step) / (double)Rate;
                    double phase = 2 * Math.PI * notes[n] * t;
                    double envelope = Math.Min(1, t * 450) * Math.Exp(-15 * t);
                    samples[i] += (float)(.23 * envelope *
                                          (Math.Sin(phase) + .31 * Math.Sin(phase * 2.01) +
                                           .12 * Math.Sin(phase * 3.98)));
                }
            return samples;
        }
        public static byte[] Wav(float[] data)
        {
            using (var stream = new MemoryStream()) using (var w = new BinaryWriter(stream))
            {
                w.Write(0x46464952);
                w.Write(36 + data.Length * 2);
                w.Write(0x45564157);
                w.Write(0x20746d66);
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(Rate);
                w.Write(Rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(0x61746164);
                w.Write(data.Length * 2);
                foreach (float s in data)
                    w.Write((short)(Math.Max(-1, Math.Min(1, s)) * 32767));
                return stream.ToArray();
            }
        }
    }
}

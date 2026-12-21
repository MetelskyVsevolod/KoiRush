using System;
using System.Collections.Generic;

namespace SyncShoal
{
    public sealed class InputHistory<T>
    {
        readonly T[] inputs;
        readonly long[] times;
        public int Sequence { get; private set; }

        public InputHistory(int capacity = 256)
        {
            if (capacity < 1)
                throw new ArgumentOutOfRangeException(nameof(capacity));
            inputs = new T[capacity];
            times = new long[capacity];
        }

        public int Record(T input, long milliseconds)
        {
            int index = checked(++Sequence) % inputs.Length;
            inputs[index] = input;
            times[index] = milliseconds;
            return Sequence;
        }

        public bool Contains(int ack) => ack > 0 && ack <= Sequence && Sequence - ack < inputs.Length;

        public long SentAt(int ack)
        {
            if (!Contains(ack))
                throw new ArgumentOutOfRangeException(nameof(ack));
            return times[ack % inputs.Length];
        }

        public TState Replay<TState>(int ack, TState state, Func<TState, T, TState> move)
        {
            if (!Contains(ack))
                throw new ArgumentOutOfRangeException(nameof(ack));
            for (int i = ack; i < Sequence;)
                state = move(state, inputs[++i % inputs.Length]);
            return state;
        }
    }

    // Push immutable snapshots in server tick order. Advance once per local simulation tick.
    public sealed class SnapshotBuffer<T>
    {
        struct Frame
        {
            public int Tick;
            public T Value;
        }
        readonly Queue<Frame> frames = new Queue<Frame>();
        readonly int delay, maxLag;
        int latest, cursor;
        Frame left;
        bool ready;

        public SnapshotBuffer(int delay = 6, int maxLag = 9)
        {
            if (delay < 0 || maxLag < delay)
                throw new ArgumentException("Invalid interpolation window");
            this.delay = delay;
            this.maxLag = maxLag;
        }

        public void Clear()
        {
            frames.Clear();
            left = default(Frame);
            ready = false;
        }

        public bool Push(int tick, T value)
        {
            if (tick < 0 || (ready && tick <= latest))
                return false;
            latest = tick;
            var frame = new Frame { Tick = tick, Value = value };
            if (!ready)
            {
                left = frame;
                cursor = tick - delay;
                ready = true;
            }
            else
                frames.Enqueue(frame);
            cursor = Math.Max(cursor, latest - maxLag);
            while (frames.Count > 0 && frames.Peek().Tick <= cursor)
                left = frames.Dequeue();
            return true;
        }

        public bool Advance(out T from, out T to, out float alpha)
        {
            if (ready && cursor < latest)
                cursor++;
            while (frames.Count > 0 && frames.Peek().Tick <= cursor)
                left = frames.Dequeue();
            Frame right = frames.Count == 0 ? left : frames.Peek();
            from = left.Value;
            to = right.Value;
            alpha = cursor <= left.Tick ? 0 : (cursor - left.Tick) / (float)(right.Tick - left.Tick);
            return ready;
        }
    }
}

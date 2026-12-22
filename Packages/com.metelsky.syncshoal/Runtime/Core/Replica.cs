using System;

namespace SyncShoal
{
    public interface ISyncTarget<T>
    {
        T Capture();
        void OnSpawn();
        void Apply(T state);
        void OnDespawn();
    }

    // A complete update for one registered ID. State is meaningful only when active.
    public struct ReplicaCheckpoint<T>
    {
        public readonly int Generation, Tick;
        public readonly bool Active;
        public readonly T State;

        public ReplicaCheckpoint(int generation, int tick, bool active, T state)
        {
            Generation = generation;
            Tick = tick;
            Active = active;
            State = state;
        }
    }

    // One replica per object ID per session. Increment generation when reusing an ID.
    public sealed class Replica<T>
    {
        readonly ISyncTarget<T> target;
        T lastState;
        int generation = -1, lastTick = -1;
        public bool Active { get; private set; }

        public Replica(ISyncTarget<T> target)
        {
            this.target = target ?? throw new ArgumentNullException(nameof(target));
        }

        public bool Receive(int version, int tick, T state)
        {
            if (version < 0 || tick < 0 || version < generation)
                return false;
            if (version == generation && (!Active || tick <= lastTick))
                return false;
            if (version > generation)
            {
                if (Active)
                    target.OnDespawn();
                generation = version;
                Active = true;
                target.OnSpawn();
            }
            lastTick = tick;
            lastState = state;
            target.Apply(state);
            return true;
        }

        // Capture accepted wire state, never a locally interpolated target pose.
        public bool TryGetCheckpoint(out ReplicaCheckpoint<T> checkpoint)
        {
            checkpoint = new ReplicaCheckpoint<T>(generation, lastTick, Active, lastState);
            return generation >= 0;
        }

        // Keep a tombstone even when the despawn arrives before the spawn.
        public bool Despawn(int version, int tick)
        {
            if (version < 0 || tick < 0 || version < generation)
                return false;
            if (version == generation && (!Active || tick < lastTick))
                return false;
            generation = version;
            lastTick = tick;
            bool notify = Active;
            Active = false;
            lastState = default(T);
            if (notify)
                target.OnDespawn();
            return true;
        }
    }
}

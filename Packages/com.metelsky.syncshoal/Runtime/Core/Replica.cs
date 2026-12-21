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

    // One replica per object ID per session. Increment generation when reusing an ID.
    public sealed class Replica<T>
    {
        readonly ISyncTarget<T> target;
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
            target.Apply(state);
            return true;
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
            if (notify)
                target.OnDespawn();
            return true;
        }
    }
}

using System;
using System.Collections.Generic;

namespace SyncShoal
{
    // One routing table per session and state type. Only trusted setup code registers IDs.
    // Resolve sender from the session, never from an ID supplied in the payload.
    public sealed class ReplicaRouter<T>
    {
        sealed class Route
        {
            public readonly int Owner;
            public readonly Replica<T> Replica;

            public Route(int owner, ISyncTarget<T> target)
            {
                Owner = owner;
                Replica = new Replica<T>(target);
            }
        }

        readonly Dictionary<int, Route> routes = new Dictionary<int, Route>();

        // Ownership is fixed for this session. Duplicate IDs must never reset tombstones.
        public void Register(int objectId, int owner, ISyncTarget<T> target)
        {
            if (objectId < 0)
                throw new ArgumentOutOfRangeException(nameof(objectId));
            if (owner < 0)
                throw new ArgumentOutOfRangeException(nameof(owner));
            routes.Add(objectId, new Route(owner, target));
        }

        Replica<T> Resolve(int sender, int objectId)
        {
            Route route;
            return routes.TryGetValue(objectId, out route) && route.Owner == sender ? route.Replica : null;
        }

        public bool TryGetCheckpoint(int objectId, out ReplicaCheckpoint<T> checkpoint)
        {
            Route route;
            if (routes.TryGetValue(objectId, out route))
                return route.Replica.TryGetCheckpoint(out checkpoint);
            checkpoint = new ReplicaCheckpoint<T>(-1, -1, false, default(T));
            return false;
        }

        public bool Restore(int sender, int objectId, ReplicaCheckpoint<T> checkpoint)
        {
            return checkpoint.Active
                ? Receive(sender, objectId, checkpoint.Generation, checkpoint.Tick, checkpoint.State)
                : Despawn(sender, objectId, checkpoint.Generation, checkpoint.Tick);
        }

        public bool Receive(int sender, int objectId, int generation, int tick, T state)
        {
            var replica = Resolve(sender, objectId);
            return replica != null && replica.Receive(generation, tick, state);
        }

        public bool Despawn(int sender, int objectId, int generation, int tick)
        {
            var replica = Resolve(sender, objectId);
            return replica != null && replica.Despawn(generation, tick);
        }
    }
}

using UnityEngine;

namespace SyncShoal
{
    // Keep this component on an active parent and assign its visual child.
    // The game routes authenticated snapshots for one network ID to this component.
    [DisallowMultipleComponent]
    public sealed class SyncPose : MonoBehaviour, ISyncTarget<Pose>
    {
        [SerializeField]
        Transform visual;
        Replica<Pose> replica;
        // Router callbacks bypass the private replica. Track visibility at the shared target.
        bool hasPose;

        void Awake()
        {
            if (visual == null || visual == transform || !visual.IsChildOf(transform))
            {
                Debug.LogError("SyncPose requires a child visual.", this);
                enabled = false;
                return;
            }
            replica = new Replica<Pose>(this);
            visual.gameObject.SetActive(false);
        }

        public Pose Capture() => new Pose(visual.position, visual.rotation);

        // Keep tracking while disabled. A resent update has the same tick and would be ignored later.
        public bool Receive(int generation, int tick, Pose pose)
        {
            return replica != null && visual != null && replica.Receive(generation, tick, pose);
        }

        public bool Despawn(int generation, int tick) => replica != null && replica.Despawn(generation, tick);
        public void OnSpawn() {}
        public void Apply(Pose state)
        {
            hasPose = true;
            visual.SetPositionAndRotation(state.position, state.rotation);
            visual.gameObject.SetActive(isActiveAndEnabled);
        }
        public void OnDespawn()
        {
            hasPose = false;
            visual.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (replica != null && visual != null)
            {
                visual.gameObject.SetActive(hasPose);
            }
        }

        void OnDisable()
        {
            if (replica != null && visual != null)
                visual.gameObject.SetActive(false);
        }
    }
}

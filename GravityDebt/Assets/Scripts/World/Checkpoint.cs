using GravityDebt.Core;

namespace GravityDebt.World
{
    /// <summary>Its transform is a safe place to respawn: just above the ground, facing along the route.</summary>
    public sealed class Checkpoint : RiderTrigger
    {
        internal CheckpointFlags Flags;

        protected override void OnRider(IRider rider)
        {
            if (Flags != null) Flags.Raise();
            GameEvents.RaiseCheckpointReached(transform);
        }
    }
}

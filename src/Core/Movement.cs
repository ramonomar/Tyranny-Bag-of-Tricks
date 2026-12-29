using BagOfTricks.Storage;
using System;

namespace BagOfTricks.Core
{
    // Only undo a value that we actually set. If the game changed it meanwhile,
    // that new value becomes the one to restore when the override ends.
    internal struct TemporaryValue<T> where T : struct, IEquatable<T>
    {
        private bool applied;
        private T original;
        private T last;

        public bool Change(T current, bool enabled, T desired, out T next)
        {
            if (!applied || !current.Equals(last))
                original = current;

            next = enabled ? desired : original;
            last = next;
            applied = enabled;
            return !current.Equals(next);
        }
    }

    internal struct Movement
    {
        private TemporaryValue<float> run, walk, stealth;

        public void Apply(Mover mover, Settings settings)
        {
            if (mover == null)
                return;

            float runValue = settings?.Run.Value ?? Settings.DefaultRun;
            float walkValue = settings?.Walk.Value ?? Settings.DefaultWalk;
            float stealthValue = settings?.Stealth.Value ?? Settings.DefaultStealth;
            if (run.Change(mover.RunSpeed, runValue != Settings.DefaultRun, runValue, out float speed))
                mover.SetRunSpeed(speed);
            if (walk.Change(mover.WalkSpeed, walkValue != Settings.DefaultWalk, walkValue, out speed))
                mover.SetWalkSpeed(speed);
            if (stealth.Change(mover.StealthSpeed, stealthValue != Settings.DefaultStealth, stealthValue, out speed))
                mover.StealthSpeed = speed;
        }
    }
}

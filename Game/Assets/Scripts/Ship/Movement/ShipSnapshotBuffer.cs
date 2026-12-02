using System;
using UnityEngine;

namespace Vessels.Ship.Movement
{
    /// <summary>
    /// Recent ship states received from the simulating peer, oldest first. Samples them at any time:
    /// interpolated between the two snapshots around it, or extrapolated with the ship model for a short
    /// while past the newest one when updates are late.
    /// </summary>
    public sealed class ShipSnapshotBuffer
    {
        private const float FullCircleDegrees = 360f;

        // Extrapolation is integrated in steps no longer than this, so a long gap still follows the turn.
        private const float MaxExtrapolationStep = 1f / 30f;

        private readonly ShipSnapshot[] snapshots;
        private int start;

        public ShipSnapshotBuffer(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Needs room for one snapshot");
            }

            snapshots = new ShipSnapshot[capacity];
        }

        public int Count { get; private set; }

        /// <summary>Adds a snapshot newer than all the others; stale or duplicate ones are ignored.</summary>
        public void Add(in ShipSnapshot snapshot)
        {
            if (Count > 0 && snapshot.Time <= Newest.Time)
            {
                return;
            }

            if (Count == snapshots.Length)
            {
                start = (start + 1) % snapshots.Length;
                Count--;
            }

            snapshots[(start + Count) % snapshots.Length] = snapshot;
            Count++;
        }

        public void Clear()
        {
            start = 0;
            Count = 0;
        }

        /// <summary>
        /// The ship state at <paramref name="time"/>. Before the oldest snapshot it holds the oldest one;
        /// after the newest it runs the ship model on from it for at most <paramref name="maxExtrapolation"/>
        /// seconds. False when the buffer is empty.
        /// </summary>
        public bool TrySample(double time, in ShipMovementSettings settings, float maxExtrapolation,
            out ShipSnapshot sample)
        {
            if (Count == 0)
            {
                sample = default;
                return false;
            }

            if (time >= Newest.Time)
            {
                var ahead = (float)Math.Min(time - Newest.Time, maxExtrapolation);
                sample = Extrapolate(Newest, ahead, settings);
                return true;
            }

            var older = At(0);
            if (time <= older.Time)
            {
                sample = older;
                return true;
            }

            for (var i = 1; i < Count; i++)
            {
                var newer = At(i);
                if (time < newer.Time)
                {
                    var t = (float)((time - older.Time) / (newer.Time - older.Time));
                    sample = new ShipSnapshot(time, Lerp(older.Motion, newer.Motion, t), Lerp(older.Helm, newer.Helm, t));
                    return true;
                }

                older = newer;
            }

            sample = Newest;
            return true;
        }

        private ShipSnapshot Newest => At(Count - 1);

        private ShipSnapshot At(int index) => snapshots[(start + index) % snapshots.Length];

        private static ShipSnapshot Extrapolate(in ShipSnapshot from, float seconds, in ShipMovementSettings settings)
        {
            var motion = from.Motion;
            var remaining = seconds;
            while (remaining > 0f)
            {
                var step = Mathf.Min(remaining, MaxExtrapolationStep);
                motion = ShipKinematics.Step(motion, from.Helm, settings, step);
                remaining -= step;
            }

            return new ShipSnapshot(from.Time + seconds, motion, from.Helm);
        }

        private static ShipMotionState Lerp(in ShipMotionState a, in ShipMotionState b, float t)
        {
            var heading = Mathf.Repeat(Mathf.LerpAngle(a.HeadingDegrees, b.HeadingDegrees, t), FullCircleDegrees);
            return new ShipMotionState(
                Vector2.Lerp(a.Position, b.Position, t),
                heading,
                Mathf.Lerp(a.Speed, b.Speed, t),
                Mathf.Lerp(a.TurnRate, b.TurnRate, t));
        }

        private static HelmState Lerp(in HelmState a, in HelmState b, float t) =>
            new HelmState(Mathf.Lerp(a.Throttle, b.Throttle, t), Mathf.Lerp(a.Rudder, b.Rudder, t));
    }
}

using NUnit.Framework;
using UnityEngine;
using Vessels.Ship.Movement;

namespace Vessels.Tests.EditMode
{
    public class ShipSnapshotBufferTests
    {
        private const float Tolerance = 1e-4f;
        private const float MaxExtrapolation = 0.5f;

        private static readonly ShipMovementSettings Settings = ShipMovementSettings.Default;

        private static ShipSnapshot Snapshot(double time, float x, float heading, float speed = 0f,
            float throttle = 0f) =>
            new ShipSnapshot(time, new ShipMotionState(new Vector2(x, 0f), heading, speed, 0f),
                new HelmState(throttle, 0f));

        [Test]
        public void EmptyBufferHasNoSample()
        {
            var buffer = new ShipSnapshotBuffer(4);

            Assert.IsFalse(buffer.TrySample(1.0, Settings, MaxExtrapolation, out _));
        }

        [Test]
        public void InterpolatesBetweenTheSnapshotsAroundTheTime()
        {
            var buffer = new ShipSnapshotBuffer(4);
            buffer.Add(Snapshot(1.0, x: 0f, heading: 10f, speed: 2f, throttle: 0.2f));
            buffer.Add(Snapshot(2.0, x: 10f, heading: 20f, speed: 4f, throttle: 0.4f));

            Assert.IsTrue(buffer.TrySample(1.25, Settings, MaxExtrapolation, out var sample));

            Assert.AreEqual(2.5f, sample.Motion.Position.x, Tolerance);
            Assert.AreEqual(12.5f, sample.Motion.HeadingDegrees, Tolerance);
            Assert.AreEqual(2.5f, sample.Motion.Speed, Tolerance);
            Assert.AreEqual(0.25f, sample.Helm.Throttle, Tolerance);
        }

        [Test]
        public void InterpolatesHeadingTheShortWayAcrossNorth()
        {
            var buffer = new ShipSnapshotBuffer(4);
            buffer.Add(Snapshot(1.0, x: 0f, heading: 350f));
            buffer.Add(Snapshot(2.0, x: 0f, heading: 10f));

            buffer.TrySample(1.75, Settings, MaxExtrapolation, out var sample);

            Assert.AreEqual(5f, sample.Motion.HeadingDegrees, Tolerance);
        }

        [Test]
        public void HoldsTheOldestSnapshotBeforeIt()
        {
            var buffer = new ShipSnapshotBuffer(4);
            buffer.Add(Snapshot(1.0, x: 3f, heading: 0f));
            buffer.Add(Snapshot(2.0, x: 6f, heading: 0f));

            buffer.TrySample(0.5, Settings, MaxExtrapolation, out var sample);

            Assert.AreEqual(3f, sample.Motion.Position.x, Tolerance);
        }

        [Test]
        public void ExtrapolatesPastTheNewestSnapshotForALimitedTime()
        {
            const float speed = 5f;
            var buffer = new ShipSnapshotBuffer(4);
            // Heading 90° (east, +X) at a steady speed with the throttle holding it.
            var throttle = speed / Settings.maxForwardSpeed;
            buffer.Add(Snapshot(1.0, x: 0f, heading: 90f, speed: speed, throttle: throttle));

            buffer.TrySample(1.2, Settings, MaxExtrapolation, out var shortGap);
            buffer.TrySample(10.0, Settings, MaxExtrapolation, out var longGap);

            Assert.AreEqual(speed * 0.2f, shortGap.Motion.Position.x, 1e-3f);
            Assert.AreEqual(speed * MaxExtrapolation, longGap.Motion.Position.x, 1e-3f);
        }

        [Test]
        public void IgnoresSnapshotsOlderThanTheNewest()
        {
            var buffer = new ShipSnapshotBuffer(4);
            buffer.Add(Snapshot(2.0, x: 10f, heading: 0f));
            buffer.Add(Snapshot(1.0, x: 99f, heading: 0f));

            Assert.AreEqual(1, buffer.Count);
        }

        [Test]
        public void DropsTheOldestSnapshotWhenFull()
        {
            var buffer = new ShipSnapshotBuffer(2);
            buffer.Add(Snapshot(1.0, x: 1f, heading: 0f));
            buffer.Add(Snapshot(2.0, x: 2f, heading: 0f));
            buffer.Add(Snapshot(3.0, x: 3f, heading: 0f));

            buffer.TrySample(0.0, Settings, MaxExtrapolation, out var oldest);

            Assert.AreEqual(2, buffer.Count);
            Assert.AreEqual(2f, oldest.Motion.Position.x, Tolerance);
        }
    }
}

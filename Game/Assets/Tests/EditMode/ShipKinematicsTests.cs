using NUnit.Framework;
using UnityEngine;
using Vessels.Ship.Movement;

namespace Vessels.Tests.EditMode
{
    public class ShipKinematicsTests
    {
        private const float StepSeconds = 0.02f;
        private const float Tolerance = 1e-3f;

        private static readonly ShipMovementSettings Settings = ShipMovementSettings.Default;

        private static ShipMotionState Simulate(ShipMotionState state, HelmState helm, float seconds)
        {
            var steps = Mathf.RoundToInt(seconds / StepSeconds);
            for (var i = 0; i < steps; i++)
            {
                state = ShipKinematics.Step(state, helm, Settings, StepSeconds);
            }

            return state;
        }

        private static ShipMotionState AtRest(float heading = 0f) =>
            new ShipMotionState(Vector2.zero, heading, speed: 0f, turnRate: 0f);

        [Test]
        public void SpeedIsLimitedByAcceleration()
        {
            var state = Simulate(AtRest(), new HelmState(HelmState.FullAhead, 0f), seconds: 1f);

            Assert.AreEqual(Settings.acceleration * 1f, state.Speed, Tolerance);
        }

        [Test]
        public void FullThrottleReachesButNeverExceedsTopSpeed()
        {
            var state = Simulate(AtRest(), new HelmState(HelmState.FullAhead, 0f), seconds: 60f);

            Assert.AreEqual(Settings.maxForwardSpeed, state.Speed, Tolerance);
        }

        [Test]
        public void FullAsternReachesReverseTopSpeed()
        {
            var state = Simulate(AtRest(), new HelmState(HelmState.FullAstern, 0f), seconds: 60f);

            Assert.AreEqual(-Settings.maxReverseSpeed, state.Speed, Tolerance);
        }

        [Test]
        public void ShipMovesAlongItsHeading()
        {
            var state = Simulate(AtRest(heading: 90f), new HelmState(HelmState.FullAhead, 0f), seconds: 20f);

            Assert.Greater(state.Position.x, 0f);
            Assert.AreEqual(0f, state.Position.y, Tolerance);
        }

        [Test]
        public void RudderDoesNotTurnShipAtRest()
        {
            var state = Simulate(AtRest(), new HelmState(0f, HelmState.HardStarboard), seconds: 10f);

            Assert.AreEqual(0f, state.HeadingDegrees, Tolerance);
        }

        [Test]
        public void StarboardRudderTurnsClockwiseWhenMovingAhead()
        {
            var moving = new ShipMotionState(Vector2.zero, 0f, Settings.maxForwardSpeed, 0f);

            var state = Simulate(moving, new HelmState(HelmState.FullAhead, HelmState.HardStarboard), seconds: 5f);

            Assert.Greater(state.HeadingDegrees, 0f);
            Assert.Less(state.HeadingDegrees, 180f);
        }

        [Test]
        public void TurnRateBuildsUpWithInertia()
        {
            var moving = new ShipMotionState(Vector2.zero, 0f, Settings.maxForwardSpeed, 0f);

            var state = ShipKinematics.Step(
                moving, new HelmState(HelmState.FullAhead, HelmState.HardStarboard), Settings, StepSeconds);

            Assert.AreEqual(Settings.turnAcceleration * StepSeconds, state.TurnRate, Tolerance);
        }

        [Test]
        public void TurnRateNeverExceedsMaximum()
        {
            var moving = new ShipMotionState(Vector2.zero, 0f, Settings.maxForwardSpeed, 0f);

            var state = Simulate(moving, new HelmState(HelmState.FullAhead, HelmState.HardStarboard), seconds: 30f);

            Assert.AreEqual(Settings.maxTurnRate, state.TurnRate, Tolerance);
        }

        [Test]
        public void HeadingStaysInZeroToThreeSixty()
        {
            var moving = new ShipMotionState(Vector2.zero, 0f, Settings.maxForwardSpeed, 0f);

            var state = Simulate(moving, new HelmState(HelmState.FullAhead, HelmState.HardPort), seconds: 30f);

            Assert.GreaterOrEqual(state.HeadingDegrees, 0f);
            Assert.Less(state.HeadingDegrees, 360f);
        }
    }
}

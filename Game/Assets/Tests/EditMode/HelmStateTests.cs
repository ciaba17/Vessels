using NUnit.Framework;
using Vessels.Ship.Movement;

namespace Vessels.Tests.EditMode
{
    public class HelmStateTests
    {
        private const float Tolerance = 1e-4f;

        private static readonly ShipMovementSettings Settings = ShipMovementSettings.Default;

        [Test]
        public void LeversMoveAtConfiguredRates()
        {
            var helm = new HelmState().Adjust(1f, -1f, Settings, deltaTime: 0.5f);

            Assert.AreEqual(Settings.throttleChangeRate * 0.5f, helm.Throttle, Tolerance);
            Assert.AreEqual(-Settings.rudderChangeRate * 0.5f, helm.Rudder, Tolerance);
        }

        [Test]
        public void LeversStayWhereTheyWereLeft()
        {
            var helm = new HelmState(0.7f, -0.3f).Adjust(0f, 0f, Settings, deltaTime: 10f);

            Assert.AreEqual(0.7f, helm.Throttle, Tolerance);
            Assert.AreEqual(-0.3f, helm.Rudder, Tolerance);
        }

        [Test]
        public void LeversAreClampedToTheirRange()
        {
            var helm = new HelmState().Adjust(1f, -1f, Settings, deltaTime: 100f);

            Assert.AreEqual(HelmState.FullAhead, helm.Throttle, Tolerance);
            Assert.AreEqual(HelmState.HardPort, helm.Rudder, Tolerance);
        }

        [Test]
        public void CenteringRudderKeepsThrottle()
        {
            var helm = new HelmState(0.5f, 0.8f).WithRudderAmidships();

            Assert.AreEqual(0.5f, helm.Throttle, Tolerance);
            Assert.AreEqual(0f, helm.Rudder, Tolerance);
        }
    }
}

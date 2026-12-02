namespace Vessels.Ship.Movement
{
    /// <summary>The simulated state of a ship at a point in (network) time.</summary>
    public readonly struct ShipSnapshot
    {
        public ShipSnapshot(double time, ShipMotionState motion, HelmState helm)
        {
            Time = time;
            Motion = motion;
            Helm = helm;
        }

        /// <summary>Time the state was simulated at, seconds.</summary>
        public double Time { get; }

        public ShipMotionState Motion { get; }

        public HelmState Helm { get; }
    }
}

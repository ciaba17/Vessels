using UnityEngine;

namespace Vessels.Ship.Movement
{
    /// <summary>
    /// Positions of the throttle and rudder. Both stay where they were left: the ship keeps its
    /// orders when nobody is at the helm.
    /// </summary>
    public struct HelmState
    {
        public const float FullAstern = -1f;
        public const float FullAhead = 1f;
        public const float HardPort = -1f;
        public const float HardStarboard = 1f;

        private float throttle;
        private float rudder;

        public HelmState(float throttle, float rudder)
        {
            this.throttle = Mathf.Clamp(throttle, FullAstern, FullAhead);
            this.rudder = Mathf.Clamp(rudder, HardPort, HardStarboard);
        }

        /// <summary>-1 full astern, 0 stop, +1 full ahead.</summary>
        public float Throttle => throttle;

        /// <summary>-1 hard to port, 0 amidships, +1 hard to starboard.</summary>
        public float Rudder => rudder;

        /// <summary>
        /// Moves the levers while the helm controls are held. Inputs are in [-1, 1]; the levers move at
        /// the rates in <paramref name="settings"/>.
        /// </summary>
        public HelmState Adjust(float throttleInput, float rudderInput, in ShipMovementSettings settings, float deltaTime)
        {
            return new HelmState(
                throttle + Mathf.Clamp(throttleInput, -1f, 1f) * settings.throttleChangeRate * deltaTime,
                rudder + Mathf.Clamp(rudderInput, -1f, 1f) * settings.rudderChangeRate * deltaTime);
        }

        public HelmState WithRudderAmidships() => new HelmState(throttle, 0f);
    }
}

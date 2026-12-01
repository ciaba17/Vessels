using UnityEngine;

namespace Vessels.Ship.Movement
{
    /// <summary>Simulated planar motion of a ship on the sea, before wave motion is added.</summary>
    public readonly struct ShipMotionState
    {
        public ShipMotionState(Vector2 position, float headingDegrees, float speed, float turnRate)
        {
            Position = position;
            HeadingDegrees = headingDegrees;
            Speed = speed;
            TurnRate = turnRate;
        }

        /// <summary>World X/Z position of the hull's reference point, metres.</summary>
        public Vector2 Position { get; }

        /// <summary>Degrees clockwise from world +Z, in [0, 360).</summary>
        public float HeadingDegrees { get; }

        /// <summary>Signed speed along the heading, m/s. Negative when going astern.</summary>
        public float Speed { get; }

        /// <summary>Signed rate of turn, degrees/s. Positive turns to starboard.</summary>
        public float TurnRate { get; }

        public Vector2 Forward
        {
            get
            {
                var radians = HeadingDegrees * Mathf.Deg2Rad;
                return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
            }
        }
    }
}

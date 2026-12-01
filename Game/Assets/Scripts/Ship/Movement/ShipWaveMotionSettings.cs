using System;
using UnityEngine;

namespace Vessels.Ship.Movement
{
    /// <summary>How a hull rides the waves: where it samples the sea and how much of it it follows.</summary>
    [Serializable]
    public struct ShipWaveMotionSettings
    {
        [Tooltip("Distance from the hull centre to the bow and stern sample points, metres.")]
        [Min(0.1f)] public float halfLength;

        [Tooltip("Distance from the hull centre to the port and starboard sample points, metres.")]
        [Min(0.1f)] public float halfBeam;

        [Tooltip("Fraction of the sea's vertical motion the hull follows.")]
        [Range(0f, 1f)] public float heaveResponse;

        [Tooltip("Fraction of the sea's bow-to-stern slope the hull follows.")]
        [Range(0f, 1f)] public float pitchResponse;

        [Tooltip("Fraction of the sea's side-to-side slope the hull follows.")]
        [Range(0f, 1f)] public float rollResponse;

        public static ShipWaveMotionSettings Default => new ShipWaveMotionSettings
        {
            halfLength = 25f,
            halfBeam = 6f,
            heaveResponse = 0.6f,
            pitchResponse = 0.6f,
            rollResponse = 0.5f,
        };
    }
}

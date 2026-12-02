using System;
using UnityEngine;

namespace Vessels.Ship.Networking
{
    /// <summary>How clients follow a ship simulated on the server.</summary>
    [Serializable]
    public struct ShipNetworkSettings
    {
        [Tooltip("How far behind the server's clock clients show the ship, seconds. Must cover a few network " +
                 "ticks plus jitter so there is always a newer snapshot to interpolate toward.")]
        [Min(0f)] public float interpolationDelay;

        [Tooltip("How long clients keep predicting the ship's motion when snapshots stop arriving, seconds.")]
        [Min(0f)] public float maxExtrapolation;

        public static ShipNetworkSettings Default => new ShipNetworkSettings
        {
            interpolationDelay = 0.1f,
            maxExtrapolation = 0.5f,
        };
    }
}

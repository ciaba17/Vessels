using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vessels.Core.Sea
{
    /// <summary>Sea state: the set of waves that make up the surface.</summary>
    [CreateAssetMenu(fileName = "SeaConfig", menuName = "Vessels/Sea Config")]
    public sealed class SeaConfig : ScriptableObject
    {
        [SerializeField] private Wave[] waves =
        {
            new Wave(directionDegrees: 0f, amplitude: 0.35f, wavelength: 42f, speed: 7f),
            new Wave(directionDegrees: 35f, amplitude: 0.18f, wavelength: 19f, speed: 5f),
            new Wave(directionDegrees: -40f, amplitude: 0.08f, wavelength: 8f, speed: 3.5f),
        };

        public IReadOnlyList<Wave> Waves => waves;

        /// <summary>
        /// Clock the sea runs on, in seconds. Networking sets it to the shared network time so every peer
        /// draws the same waves; when unset the sea runs on local level time.
        /// </summary>
        public static Func<double> TimeSource { get; set; }

        /// <summary>Seconds since the sea started, on <see cref="TimeSource"/> when set.</summary>
        public static float CurrentTime => TimeSource != null ? (float)TimeSource() : Time.timeSinceLevelLoad;
    }
}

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

        /// <summary>Seconds since the sea started. Single place to swap in a network clock later.</summary>
        public static float CurrentTime => Time.timeSinceLevelLoad;
    }
}

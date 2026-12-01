using System;
using UnityEngine;

namespace Vessels.Core.Sea
{
    /// <summary>
    /// One sine wave component of the sea surface. Heights are in metres, directions in degrees
    /// clockwise from world +Z (the same convention as a ship heading).
    /// </summary>
    [Serializable]
    public struct Wave
    {
        [Tooltip("Direction the wave travels, degrees clockwise from world +Z.")]
        public float directionDegrees;

        [Tooltip("Crest height above the mean sea level, in metres.")]
        [Min(0f)] public float amplitude;

        [Tooltip("Distance between two crests, in metres.")]
        [Min(0.1f)] public float wavelength;

        [Tooltip("Crest travel speed, in metres per second.")]
        [Min(0f)] public float speed;

        public Wave(float directionDegrees, float amplitude, float wavelength, float speed)
        {
            this.directionDegrees = directionDegrees;
            this.amplitude = amplitude;
            this.wavelength = wavelength;
            this.speed = speed;
        }
    }
}

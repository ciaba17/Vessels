using System.Collections.Generic;
using UnityEngine;

namespace Vessels.Core.Sea
{
    /// <summary>
    /// Deterministic sea height function: a sum of sine waves. Shared by the sea mesh and the
    /// ship motion so that hulls ride the waves that are drawn. Pure function of position and time,
    /// so every peer computes the same surface from the same clock.
    /// </summary>
    public static class WaveField
    {
        private const float FullCircleRadians = 2f * Mathf.PI;

        public static float SampleHeight(IReadOnlyList<Wave> waves, float x, float z, float time)
        {
            var height = 0f;
            for (var i = 0; i < waves.Count; i++)
            {
                height += waves[i].amplitude * Mathf.Sin(Phase(waves[i], x, z, time, out _, out _, out _));
            }

            return height;
        }

        /// <summary>Height and its partial derivatives dH/dx and dH/dz, for analytic normals.</summary>
        public static float SampleHeight(
            IReadOnlyList<Wave> waves, float x, float z, float time, out float slopeX, out float slopeZ)
        {
            var height = 0f;
            slopeX = 0f;
            slopeZ = 0f;
            for (var i = 0; i < waves.Count; i++)
            {
                var wave = waves[i];
                var phase = Phase(wave, x, z, time, out var waveNumber, out var dirX, out var dirZ);
                height += wave.amplitude * Mathf.Sin(phase);
                var slope = wave.amplitude * waveNumber * Mathf.Cos(phase);
                slopeX += slope * dirX;
                slopeZ += slope * dirZ;
            }

            return height;
        }

        /// <summary>Upper bound of |height| for the given waves.</summary>
        public static float MaxAmplitude(IReadOnlyList<Wave> waves)
        {
            var total = 0f;
            for (var i = 0; i < waves.Count; i++)
            {
                total += waves[i].amplitude;
            }

            return total;
        }

        private static float Phase(
            in Wave wave, float x, float z, float time, out float waveNumber, out float dirX, out float dirZ)
        {
            var directionRadians = wave.directionDegrees * Mathf.Deg2Rad;
            dirX = Mathf.Sin(directionRadians);
            dirZ = Mathf.Cos(directionRadians);
            waveNumber = FullCircleRadians / wave.wavelength;
            var angularFrequency = waveNumber * wave.speed;
            return waveNumber * (dirX * x + dirZ * z) - angularFrequency * time;
        }
    }
}

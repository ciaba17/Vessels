using NUnit.Framework;
using UnityEngine;
using Vessels.Core.Sea;

namespace Vessels.Tests.EditMode
{
    public class WaveFieldTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly Wave[] Waves =
        {
            new Wave(directionDegrees: 0f, amplitude: 0.5f, wavelength: 40f, speed: 6f),
            new Wave(directionDegrees: 60f, amplitude: 0.2f, wavelength: 15f, speed: 4f),
        };

        [Test]
        public void HeightNeverExceedsSumOfAmplitudes()
        {
            var limit = WaveField.MaxAmplitude(Waves);
            for (var x = -50f; x <= 50f; x += 3.7f)
            {
                for (var t = 0f; t <= 10f; t += 0.9f)
                {
                    Assert.LessOrEqual(Mathf.Abs(WaveField.SampleHeight(Waves, x, x * 0.5f, t)), limit + Tolerance);
                }
            }
        }

        [Test]
        public void SameInputsGiveSameHeight()
        {
            Assert.AreEqual(
                WaveField.SampleHeight(Waves, 12.3f, -4.5f, 7.8f),
                WaveField.SampleHeight(Waves, 12.3f, -4.5f, 7.8f));
        }

        [Test]
        public void SlopeMatchesFiniteDifference()
        {
            const float x = 3.1f;
            const float z = -7.4f;
            const float time = 2.5f;
            const float delta = 1e-3f;

            WaveField.SampleHeight(Waves, x, z, time, out var slopeX, out var slopeZ);
            var numericX = (WaveField.SampleHeight(Waves, x + delta, z, time) -
                            WaveField.SampleHeight(Waves, x - delta, z, time)) / (2f * delta);
            var numericZ = (WaveField.SampleHeight(Waves, x, z + delta, time) -
                            WaveField.SampleHeight(Waves, x, z - delta, time)) / (2f * delta);

            Assert.AreEqual(numericX, slopeX, 1e-2f);
            Assert.AreEqual(numericZ, slopeZ, 1e-2f);
        }

        [Test]
        public void CalmSeaIsFlat()
        {
            Assert.AreEqual(0f, WaveField.SampleHeight(new Wave[0], 1f, 2f, 3f));
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Vessels.Core.Sea;

namespace Vessels.Ship.Movement
{
    /// <summary>Heave, pitch and roll of a hull floating on a <see cref="WaveField"/>.</summary>
    public static class ShipWaveMotion
    {
        public static Pose ComputePose(
            in ShipMotionState motion,
            float waterlineHeight,
            IReadOnlyList<Wave> waves,
            in ShipWaveMotionSettings settings,
            float time)
        {
            var center = motion.Position;
            var forward = motion.Forward;
            var right = new Vector2(forward.y, -forward.x);

            var bow = Sample(waves, center + forward * settings.halfLength, time);
            var stern = Sample(waves, center - forward * settings.halfLength, time);
            var starboard = Sample(waves, center + right * settings.halfBeam, time);
            var port = Sample(waves, center - right * settings.halfBeam, time);

            var heave = (bow + stern + starboard + port) * 0.25f * settings.heaveResponse;
            // Unity: positive rotation about X pitches the bow down; positive about Z rolls to port.
            var pitch = -SlopeDegrees(bow - stern, settings.halfLength * 2f) * settings.pitchResponse;
            var roll = SlopeDegrees(starboard - port, settings.halfBeam * 2f) * settings.rollResponse;

            var position = new Vector3(center.x, waterlineHeight + heave, center.y);
            var rotation = Quaternion.Euler(0f, motion.HeadingDegrees, 0f) * Quaternion.Euler(pitch, 0f, roll);
            return new Pose(position, rotation);
        }

        private static float Sample(IReadOnlyList<Wave> waves, Vector2 point, float time) =>
            WaveField.SampleHeight(waves, point.x, point.y, time);

        private static float SlopeDegrees(float rise, float run) => Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
    }
}

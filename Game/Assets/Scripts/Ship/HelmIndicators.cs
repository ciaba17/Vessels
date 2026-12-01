using UnityEngine;

namespace Vessels.Ship
{
    /// <summary>
    /// Physical gauges on the helm console: throttle lever, rudder angle needle and speed needle.
    /// Lets the helmsman read the ship's state without any HUD text.
    /// </summary>
    public sealed class HelmIndicators : MonoBehaviour
    {
        [SerializeField] private ShipController ship;

        [Tooltip("Pivot tilted about its local X axis by the throttle setting.")]
        [SerializeField] private Transform throttleLever;
        [SerializeField, Range(0f, 90f)] private float throttleLeverMaxAngle = 40f;

        [Tooltip("Pivot turned about its local Y axis by the rudder setting.")]
        [SerializeField] private Transform rudderNeedle;
        [SerializeField, Range(0f, 90f)] private float rudderNeedleMaxAngle = 45f;

        [Tooltip("Pivot turned about its local Y axis by the speed, full scale at the ship's top speed.")]
        [SerializeField] private Transform speedNeedle;
        [SerializeField, Range(0f, 180f)] private float speedNeedleMaxAngle = 90f;

        private void LateUpdate()
        {
            var helm = ship.Helm;
            throttleLever.localRotation = Quaternion.Euler(helm.Throttle * throttleLeverMaxAngle, 0f, 0f);
            rudderNeedle.localRotation = Quaternion.Euler(0f, helm.Rudder * rudderNeedleMaxAngle, 0f);
            var topSpeed = Mathf.Max(ship.MovementSettings.maxForwardSpeed, Mathf.Epsilon);
            var speedFraction = Mathf.Clamp(ship.Motion.Speed / topSpeed, -1f, 1f);
            speedNeedle.localRotation = Quaternion.Euler(0f, speedFraction * speedNeedleMaxAngle, 0f);
        }
    }
}

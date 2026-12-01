using System;
using UnityEngine;

namespace Vessels.Ship.Movement
{
    /// <summary>Handling of a ship class: speeds, accelerations, turning and helm response.</summary>
    [Serializable]
    public struct ShipMovementSettings
    {
        [Tooltip("Top speed ahead at full throttle, m/s.")]
        [Min(0f)] public float maxForwardSpeed;

        [Tooltip("Top speed astern at full reverse throttle, m/s.")]
        [Min(0f)] public float maxReverseSpeed;

        [Tooltip("Rate at which speed builds up toward the throttle setting, m/s².")]
        [Min(0f)] public float acceleration;

        [Tooltip("Rate at which speed drops when the throttle asks for less, m/s².")]
        [Min(0f)] public float deceleration;

        [Tooltip("Turn rate at full rudder and at or above the full-rudder-effect speed, degrees/s.")]
        [Min(0f)] public float maxTurnRate;

        [Tooltip("How quickly the turn rate follows the rudder (turning inertia), degrees/s².")]
        [Min(0f)] public float turnAcceleration;

        [Tooltip("Speed at which the rudder reaches full effect; below it turning scales down to zero at rest, m/s.")]
        [Min(0.01f)] public float fullRudderEffectSpeed;

        [Tooltip("How fast the throttle lever moves while held, full range fractions per second.")]
        [Min(0f)] public float throttleChangeRate;

        [Tooltip("How fast the rudder moves while held, full range fractions per second.")]
        [Min(0f)] public float rudderChangeRate;

        public static ShipMovementSettings Default => new ShipMovementSettings
        {
            maxForwardSpeed = 12f,
            maxReverseSpeed = 4f,
            acceleration = 1.2f,
            deceleration = 1.8f,
            maxTurnRate = 8f,
            turnAcceleration = 4f,
            fullRudderEffectSpeed = 6f,
            throttleChangeRate = 0.5f,
            rudderChangeRate = 0.6f,
        };
    }
}

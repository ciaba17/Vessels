using System;
using UnityEngine;

namespace Vessels.Roles.Crew
{
    /// <summary>On-foot movement and camera tuning for a crew member.</summary>
    [Serializable]
    public struct CrewMovementSettings
    {
        [Tooltip("Walking speed relative to the deck, m/s.")]
        [Min(0f)] public float walkSpeed;

        [Tooltip("Running speed relative to the deck, m/s.")]
        [Min(0f)] public float sprintSpeed;

        [Tooltip("Downward acceleration while airborne, m/s².")]
        [Min(0f)] public float gravity;

        [Tooltip("Small downward speed kept while grounded so the controller stays on the deck, m/s.")]
        [Min(0f)] public float groundStickSpeed;

        [Tooltip("Camera rotation per unit of look input (mouse: degrees per pixel).")]
        [Min(0f)] public float lookSensitivity;

        [Tooltip("Maximum camera angle above or below the horizon, degrees.")]
        [Range(0f, 90f)] public float maxPitch;

        [Tooltip("Maximum distance at which a station can be used, metres.")]
        [Min(0f)] public float interactRange;

        [Tooltip("Extra reach the server allows when checking a station request, for the delay with which it " +
                 "sees the crew member's position, metres.")]
        [Min(0f)] public float reachValidationTolerance;

        public static CrewMovementSettings Default => new CrewMovementSettings
        {
            walkSpeed = 4f,
            sprintSpeed = 6.5f,
            gravity = 20f,
            groundStickSpeed = 2f,
            lookSensitivity = 0.1f,
            maxPitch = 85f,
            interactRange = 2.5f,
            reachValidationTolerance = 1f,
        };
    }
}

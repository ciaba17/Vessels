using UnityEngine;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// Mouse look relative to the ship: yaw turns the crew member about the deck's up axis, pitch tilts
    /// the camera pivot. Because both are local rotations, the view turns with the ship.
    /// </summary>
    public sealed class CrewLook : MonoBehaviour
    {
        [SerializeField] private CrewMovementConfig config;
        [SerializeField] private Transform cameraPivot;

        private float pitch;

        public Transform CameraPivot => cameraPivot;

        public void AddLookInput(Vector2 delta)
        {
            var settings = config.Settings;
            transform.localRotation *= Quaternion.Euler(0f, delta.x * settings.lookSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - delta.y * settings.lookSensitivity, -settings.maxPitch, settings.maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Turns to face a direction given in the parent's (ship's) space, keeping pitch level.</summary>
        public void FaceLocalDirection(Vector3 localDirection)
        {
            localDirection.y = 0f;
            if (localDirection.sqrMagnitude > 0f)
            {
                transform.localRotation = Quaternion.LookRotation(localDirection, Vector3.up);
            }
        }
    }
}

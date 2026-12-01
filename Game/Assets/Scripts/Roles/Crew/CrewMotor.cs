using UnityEngine;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// First-person walking on board. The crew member is a child of the ship, so the ship's motion
    /// carries it rigidly; this component only adds the walking motion relative to the deck. It runs
    /// after <c>ShipController</c> (default execution order), against the deck of the current frame.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CrewMotor : MonoBehaviour
    {
        [SerializeField] private CrewMovementConfig config;

        private CharacterController controller;
        private Vector2 moveInput;
        private bool sprinting;
        private float verticalSpeed;

        /// <summary>When true the crew member stands still (for example while manning a station).</summary>
        public bool MovementLocked { get; set; }

        public bool IsGrounded => controller.isGrounded;

        /// <summary>Walking direction for this frame, x = strafe, y = forward, magnitude up to 1.</summary>
        public void SetMoveInput(Vector2 input, bool sprint)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
            sprinting = sprint;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            var settings = config.Settings;
            var deltaTime = Time.deltaTime;
            var input = MovementLocked ? Vector2.zero : moveInput;
            var speed = sprinting ? settings.sprintSpeed : settings.walkSpeed;

            if (controller.isGrounded && verticalSpeed <= 0f)
            {
                verticalSpeed = -settings.groundStickSpeed;
            }
            else
            {
                verticalSpeed -= settings.gravity * deltaTime;
            }

            var walk = (transform.right * input.x + transform.forward * input.y) * speed;
            var motion = walk + Vector3.up * verticalSpeed;
            controller.Move(motion * deltaTime);
        }
    }
}

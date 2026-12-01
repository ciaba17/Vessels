using UnityEngine;
using UnityEngine.InputSystem;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// Reads the local player's input from the project-wide input actions and forwards it to the crew
    /// components. Only the locally controlled crew member has this component enabled.
    /// </summary>
    public sealed class CrewInput : MonoBehaviour
    {
        private const string MoveAction = "Player/Move";
        private const string LookAction = "Player/Look";
        private const string SprintAction = "Player/Sprint";
        private const string InteractAction = "Player/Interact";
        private const string LockCursorAction = "Player/Attack";
        private const string ThrottleAction = "Helm/Throttle";
        private const string RudderAction = "Helm/Rudder";
        private const string CenterRudderAction = "Helm/CenterRudder";

        [SerializeField] private CrewMotor motor;
        [SerializeField] private CrewLook look;
        [SerializeField] private CrewInteractor interactor;

        private InputAction move;
        private InputAction lookAction;
        private InputAction sprint;
        private InputAction interact;
        private InputAction lockCursor;
        private InputAction throttle;
        private InputAction rudder;
        private InputAction centerRudder;

        public float HelmThrottle => throttle.ReadValue<float>();
        public float HelmRudder => rudder.ReadValue<float>();
        public bool CenterRudderPressed => centerRudder.WasPressedThisFrame();

        private void Awake()
        {
            var actions = InputSystem.actions;
            move = actions.FindAction(MoveAction, throwIfNotFound: true);
            lookAction = actions.FindAction(LookAction, throwIfNotFound: true);
            sprint = actions.FindAction(SprintAction, throwIfNotFound: true);
            interact = actions.FindAction(InteractAction, throwIfNotFound: true);
            lockCursor = actions.FindAction(LockCursorAction, throwIfNotFound: true);
            throttle = actions.FindAction(ThrottleAction, throwIfNotFound: true);
            rudder = actions.FindAction(RudderAction, throwIfNotFound: true);
            centerRudder = actions.FindAction(CenterRudderAction, throwIfNotFound: true);
        }

        private void OnEnable()
        {
            LockCursor();
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (lockCursor.WasPressedThisFrame())
                {
                    LockCursor();
                }

                motor.SetMoveInput(Vector2.zero, sprint: false);
                return;
            }

            motor.SetMoveInput(move.ReadValue<Vector2>(), sprint.IsPressed());
            look.AddLookInput(lookAction.ReadValue<Vector2>());

            if (interact.WasPressedThisFrame())
            {
                interactor.Interact();
            }
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}

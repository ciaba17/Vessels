using UnityEngine;
using Vessels.Core.Sea;
using Vessels.Ship.Movement;

namespace Vessels.Ship
{
    /// <summary>
    /// Drives a ship: applies helm input, steps the kinematic model and places the hull on the waves.
    /// Runs before every other gameplay script so that crew standing on board (children of this
    /// transform) always move with the deck of the current frame.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class ShipController : MonoBehaviour
    {
        public const int ExecutionOrder = -100;

        [SerializeField] private ShipMovementConfig movement;
        [SerializeField] private ShipWaveMotionConfig waveMotion;
        [SerializeField] private SeaConfig sea;

        private ShipMotionState motion;
        private HelmState helm;
        private Vector2 helmInput;
        private float waterlineHeight;

        public HelmState Helm => helm;
        public ShipMotionState Motion => motion;
        public ShipMovementSettings MovementSettings => movement.Settings;

        /// <summary>
        /// Continuous helm input for this frame: throttle and rudder lever movement in [-1, 1].
        /// Hold-to-move; the levers keep their position once input stops.
        /// </summary>
        public void SetHelmInput(float throttleInput, float rudderInput)
        {
            helmInput = new Vector2(throttleInput, rudderInput);
        }

        public void CenterRudder()
        {
            helm = helm.WithRudderAmidships();
        }

        /// <summary>Sets lever positions directly (bots, tests, debug).</summary>
        public void SetHelmOrder(float throttle, float rudder)
        {
            helm = new HelmState(throttle, rudder);
        }

        private void Awake()
        {
            var position = transform.position;
            waterlineHeight = position.y;
            motion = new ShipMotionState(
                new Vector2(position.x, position.z), transform.eulerAngles.y, speed: 0f, turnRate: 0f);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            var settings = movement.Settings;

            helm = helm.Adjust(helmInput.x, helmInput.y, settings, deltaTime);
            helmInput = Vector2.zero;
            motion = ShipKinematics.Step(motion, helm, settings, deltaTime);

            var pose = ShipWaveMotion.ComputePose(
                motion, waterlineHeight, sea.Waves, waveMotion.Settings, SeaConfig.CurrentTime);
            transform.SetPositionAndRotation(pose.position, pose.rotation);

            // Crew controllers query physics against the deck later this frame.
            Physics.SyncTransforms();
        }
    }
}

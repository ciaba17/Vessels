using UnityEngine;

namespace Vessels.Ship.Movement
{
    /// <summary>
    /// Simplified kinematic ship model: speed follows the throttle with limited acceleration, turn
    /// rate follows the rudder with limited angular acceleration, and the rudder only bites when the
    /// ship is moving. No fluid dynamics.
    /// </summary>
    public static class ShipKinematics
    {
        private const float FullCircleDegrees = 360f;

        public static ShipMotionState Step(
            in ShipMotionState state, in HelmState helm, in ShipMovementSettings settings, float deltaTime)
        {
            var speed = StepSpeed(state.Speed, TargetSpeed(helm, settings), settings, deltaTime);
            var turnRate = Mathf.MoveTowards(
                state.TurnRate, TargetTurnRate(helm, speed, settings), settings.turnAcceleration * deltaTime);
            var heading = Mathf.Repeat(state.HeadingDegrees + turnRate * deltaTime, FullCircleDegrees);

            var radians = heading * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
            var position = state.Position + forward * (speed * deltaTime);

            return new ShipMotionState(position, heading, speed, turnRate);
        }

        public static float TargetSpeed(in HelmState helm, in ShipMovementSettings settings)
        {
            var maxSpeed = helm.Throttle >= 0f ? settings.maxForwardSpeed : settings.maxReverseSpeed;
            return helm.Throttle * maxSpeed;
        }

        public static float TargetTurnRate(in HelmState helm, float speed, in ShipMovementSettings settings)
        {
            var rudderEffect = Mathf.Clamp01(Mathf.Abs(speed) / settings.fullRudderEffectSpeed);
            var direction = speed < 0f ? -1f : 1f;
            return helm.Rudder * settings.maxTurnRate * rudderEffect * direction;
        }

        private static float StepSpeed(float speed, float targetSpeed, in ShipMovementSettings settings, float deltaTime)
        {
            var speedingUp = Mathf.Abs(targetSpeed) > Mathf.Abs(speed) && !IsReversing(speed, targetSpeed);
            var rate = speedingUp ? settings.acceleration : settings.deceleration;
            return Mathf.MoveTowards(speed, targetSpeed, rate * deltaTime);
        }

        private static bool IsReversing(float speed, float targetSpeed) => speed * targetSpeed < 0f;
    }
}

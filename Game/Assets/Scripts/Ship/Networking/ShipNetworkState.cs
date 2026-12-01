using Unity.Netcode;
using UnityEngine;
using Vessels.Ship.Movement;

namespace Vessels.Ship.Networking
{
    /// <summary>Wire format of a <see cref="ShipSnapshot"/>: plain values, copied as raw memory.</summary>
    public struct ShipNetworkState : INetworkSerializeByMemcpy
    {
        public double Time;
        public Vector2 Position;
        public float HeadingDegrees;
        public float Speed;
        public float TurnRate;
        public float Throttle;
        public float Rudder;

        public static ShipNetworkState From(in ShipSnapshot snapshot) => new ShipNetworkState
        {
            Time = snapshot.Time,
            Position = snapshot.Motion.Position,
            HeadingDegrees = snapshot.Motion.HeadingDegrees,
            Speed = snapshot.Motion.Speed,
            TurnRate = snapshot.Motion.TurnRate,
            Throttle = snapshot.Helm.Throttle,
            Rudder = snapshot.Helm.Rudder,
        };

        public ShipSnapshot ToSnapshot() => new ShipSnapshot(
            Time,
            new ShipMotionState(Position, HeadingDegrees, Speed, TurnRate),
            new HelmState(Throttle, Rudder));
    }
}

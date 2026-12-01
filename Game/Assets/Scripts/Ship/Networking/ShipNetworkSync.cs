using Unity.Netcode;
using UnityEngine;
using Vessels.Ship.Movement;

namespace Vessels.Ship.Networking
{
    /// <summary>
    /// Server-authoritative ship movement. The server runs the ship model and publishes its state every
    /// frame (sent once per network tick); clients buffer those snapshots and show the ship a little in
    /// the past, interpolating between them. Clients compute the wave motion themselves from the shared
    /// sea clock, so only the planar state travels over the network.
    /// Runs just before <see cref="ShipController"/>, so the hull is placed from this frame's sample.
    /// </summary>
    [DefaultExecutionOrder(ShipController.ExecutionOrder - 1)]
    [RequireComponent(typeof(ShipController))]
    public sealed class ShipNetworkSync : NetworkBehaviour
    {
        // About one second of snapshots at the default tick rate: plenty for any interpolation delay.
        private const int SnapshotCapacity = 32;

        [SerializeField] private ShipNetworkConfig config;

        private readonly NetworkVariable<ShipNetworkState> state = new NetworkVariable<ShipNetworkState>();
        private readonly ShipSnapshotBuffer snapshots = new ShipSnapshotBuffer(SnapshotCapacity);
        private ShipController ship;

        private void Awake()
        {
            ship = GetComponent<ShipController>();
        }

        public override void OnNetworkSpawn()
        {
            ship.IsSimulating = IsServer;
            if (IsServer)
            {
                Publish();
                return;
            }

            snapshots.Clear();
            snapshots.Add(state.Value.ToSnapshot());
            state.OnValueChanged += OnStateChanged;
        }

        public override void OnNetworkDespawn()
        {
            state.OnValueChanged -= OnStateChanged;
            ship.IsSimulating = true;
        }

        private void Update()
        {
            if (!IsSpawned || IsServer)
            {
                return;
            }

            var settings = config.Settings;
            var renderTime = NetworkManager.ServerTime.Time - settings.interpolationDelay;
            if (snapshots.TrySample(renderTime, ship.MovementSettings, settings.maxExtrapolation, out var sample))
            {
                ship.ApplyRemoteState(sample.Motion, sample.Helm);
            }
        }

        private void LateUpdate()
        {
            // After ShipController has stepped the model this frame.
            if (IsSpawned && IsServer)
            {
                Publish();
            }
        }

        private void Publish()
        {
            var snapshot = new ShipSnapshot(NetworkManager.ServerTime.Time, ship.Motion, ship.Helm);
            state.Value = ShipNetworkState.From(snapshot);
        }

        private void OnStateChanged(ShipNetworkState previous, ShipNetworkState current)
        {
            snapshots.Add(current.ToSnapshot());
        }
    }
}

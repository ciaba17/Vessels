using System;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using Vessels.Ship;

namespace Vessels.Networking
{
    /// <summary>
    /// Server side: admits players while there are free berths and spawns each one's crew member on board,
    /// parented to its ship in ship-local space. Clients get their crew member once they have finished
    /// synchronizing the scene, so the ship it is parented to already exists on their side.
    /// </summary>
    public sealed class CrewSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkManager network;
        [SerializeField] private NetworkObject crewPrefab;

        private ShipCrewBerths[] ships = Array.Empty<ShipCrewBerths>();
        private CrewRoster roster;

        private void OnEnable()
        {
            network.ConnectionApprovalCallback = Approve;
            network.OnServerStarted += OnServerStarted;
            network.OnServerStopped += OnServerStopped;
            network.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void OnDisable()
        {
            network.ConnectionApprovalCallback = null;
            network.OnServerStarted -= OnServerStarted;
            network.OnServerStopped -= OnServerStopped;
            network.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        // Also runs for the host's own player, before OnServerStarted.
        private void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Approved = Roster.FreeCount > 0;
            if (!response.Approved)
            {
                response.Reason = SessionLauncher.ServerFullReason;
            }
        }

        private CrewRoster Roster
        {
            get
            {
                if (roster == null)
                {
                    // Sorted by name so berth order does not depend on scene load order.
                    ships = FindObjectsByType<ShipCrewBerths>()
                        .OrderBy(ship => ship.name, StringComparer.Ordinal)
                        .ToArray();
                    roster = new CrewRoster(ships.Select(ship => ship.Capacity).ToArray());
                }

                return roster;
            }
        }

        private void OnServerStarted()
        {
            network.SceneManager.OnSceneEvent += OnSceneEvent;
            if (network.IsHost)
            {
                Spawn(network.LocalClientId);
            }
        }

        private void OnServerStopped(bool wasHost)
        {
            if (network.SceneManager != null)
            {
                network.SceneManager.OnSceneEvent -= OnSceneEvent;
            }

            roster = null;
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            if (sceneEvent.SceneEventType == SceneEventType.SynchronizeComplete &&
                sceneEvent.ClientId != network.LocalClientId)
            {
                Spawn(sceneEvent.ClientId);
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (network.IsServer)
            {
                Roster.Release(clientId);
            }
        }

        private void Spawn(ulong clientId)
        {
            if (!Roster.TryAssign(clientId, out var berth))
            {
                Debug.Log($"Client {clientId} turned away: no free berth.");
                network.DisconnectClient(clientId, SessionLauncher.ServerFullReason);
                return;
            }

            var ship = ships[berth.Ship];
            var pose = ship.GetLocalPose(berth.Slot);

            // Created at the berth's ship-local pose as if it were a world pose: parenting below keeps the
            // local values, so the crew member lands on its berth on every peer, wherever the ship is there.
            var crew = Instantiate(crewPrefab, pose.position, pose.rotation);
            crew.SpawnAsPlayerObject(clientId, destroyWithScene: true);
            crew.TrySetParent(ship.GetComponent<NetworkObject>(), worldPositionStays: false);
            Debug.Log($"Client {clientId} joined the crew of {ship.name}, berth {berth.Slot + 1}.");
        }
    }
}

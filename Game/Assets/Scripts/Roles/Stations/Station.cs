using Unity.Netcode;
using UnityEngine;
using Vessels.Roles.Crew;

namespace Vessels.Roles.Stations
{
    /// <summary>
    /// A console on board that one crew member at a time can man. In a network session the server owns
    /// who mans it: crew members ask, the server checks the station is free and within their reach, and
    /// the result reaches every peer. Outside a session (tests) it is managed locally.
    /// </summary>
    public abstract class Station : NetworkBehaviour
    {
        private const ulong NoOccupant = ulong.MaxValue;

        private readonly NetworkVariable<ulong> occupantClientId = new NetworkVariable<ulong>(NoOccupant);
        private Collider console;
        private CrewInteractor offlineOccupant;

        /// <summary>
        /// The crew member manning the station, when this peer can see it: on the server always, on a
        /// client only when it is the local player.
        /// </summary>
        public CrewInteractor Occupant => IsSpawned ? FindCrew(occupantClientId.Value) : offlineOccupant;

        public bool IsOccupied => IsSpawned ? occupantClientId.Value != NoOccupant : offlineOccupant != null;

        /// <summary>True on the peer that decides the station's state: the server, or this game offline.</summary>
        protected bool IsAuthority => !IsSpawned || IsServer;

        /// <summary>Closest point of the console to <paramref name="position"/>, for reach checks.</summary>
        public Vector3 ClosestPoint(Vector3 position) => console.ClosestPoint(position);

        public void RequestOccupy(CrewInteractor crew)
        {
            if (IsSpawned)
            {
                OccupyRpc();
            }
            else if (offlineOccupant == null)
            {
                offlineOccupant = crew;
                ChangeOccupant(null, crew);
            }
        }

        public void RequestRelease(CrewInteractor crew)
        {
            if (IsSpawned)
            {
                ReleaseRpc();
            }
            else if (offlineOccupant == crew)
            {
                offlineOccupant = null;
                ChangeOccupant(crew, null);
            }
        }

        protected virtual void Awake()
        {
            console = GetComponentInChildren<Collider>();
        }

        public override void OnNetworkSpawn()
        {
            occupantClientId.OnValueChanged += OnOccupantChanged;
            if (IsServer)
            {
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            }
        }

        public override void OnNetworkDespawn()
        {
            occupantClientId.OnValueChanged -= OnOccupantChanged;
            if (IsServer)
            {
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }

            ChangeOccupant(Occupant, null);
        }

        protected virtual void OnOccupied(CrewInteractor crew)
        {
        }

        protected virtual void OnReleased(CrewInteractor crew)
        {
        }

        /// <summary>True when the client that sent an RPC is the one manning the station.</summary>
        protected bool IsSentByOccupant(in RpcParams rpcParams) =>
            occupantClientId.Value != NoOccupant && rpcParams.Receive.SenderClientId == occupantClientId.Value;

        [Rpc(SendTo.Server)]
        private void OccupyRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (occupantClientId.Value != NoOccupant)
            {
                return;
            }

            var crew = FindCrew(sender);
            if (crew != null && crew.CanReach(this))
            {
                occupantClientId.Value = sender;
            }
        }

        [Rpc(SendTo.Server)]
        private void ReleaseRpc(RpcParams rpcParams = default)
        {
            if (IsSentByOccupant(rpcParams))
            {
                occupantClientId.Value = NoOccupant;
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (occupantClientId.Value == clientId)
            {
                occupantClientId.Value = NoOccupant;
            }
        }

        private void OnOccupantChanged(ulong previous, ulong current)
        {
            ChangeOccupant(FindCrew(previous), FindCrew(current));
        }

        private void ChangeOccupant(CrewInteractor previous, CrewInteractor current)
        {
            if (previous != null)
            {
                OnReleased(previous);
                previous.OnStationLeft(this);
            }

            if (current != null)
            {
                OnOccupied(current);
                current.OnStationTaken(this);
            }
        }

        private CrewInteractor FindCrew(ulong clientId)
        {
            // Clients only know their own player object.
            if (clientId == NoOccupant || (!IsServer && clientId != NetworkManager.LocalClientId))
            {
                return null;
            }

            var player = NetworkManager.SpawnManager.GetPlayerNetworkObject(clientId);
            return player != null ? player.GetComponent<CrewInteractor>() : null;
        }
    }
}

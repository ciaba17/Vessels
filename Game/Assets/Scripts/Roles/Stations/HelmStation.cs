using Unity.Netcode;
using UnityEngine;
using Vessels.Roles.Crew;
using Vessels.Ship;

namespace Vessels.Roles.Stations
{
    /// <summary>
    /// Ship's wheel and engine telegraph on the bridge. The occupant's client sends its helm input to the
    /// server whenever it changes; the server moves the throttle and rudder with it. The levers stay where
    /// they were left when the occupant walks away.
    /// </summary>
    public sealed class HelmStation : Station
    {
        [SerializeField] private ShipController ship;

        // Authority side: the occupant's latest lever input, applied every frame while manned.
        private Vector2 helmInput;

        // Occupant side: the last input sent to the server.
        private Vector2 sentInput;

        private void Update()
        {
            var occupant = Occupant;
            if (occupant != null && occupant.IsLocallyControlled)
            {
                ReadLocalInput(occupant.Input);
            }

            if (IsAuthority && IsOccupied)
            {
                ship.SetHelmInput(helmInput.x, helmInput.y);
            }
        }

        protected override void OnOccupied(CrewInteractor crew)
        {
            helmInput = Vector2.zero;
            sentInput = Vector2.zero;
        }

        protected override void OnReleased(CrewInteractor crew)
        {
            helmInput = Vector2.zero;
            sentInput = Vector2.zero;
        }

        private void ReadLocalInput(CrewInput input)
        {
            var levers = new Vector2(input.HelmThrottle, input.HelmRudder);
            var centerRudder = input.CenterRudderPressed;

            if (!IsSpawned)
            {
                helmInput = levers;
                if (centerRudder)
                {
                    ship.CenterRudder();
                }

                return;
            }

            if (levers != sentInput)
            {
                sentInput = levers;
                SetHelmInputRpc(levers);
            }

            if (centerRudder)
            {
                CenterRudderRpc();
            }
        }

        [Rpc(SendTo.Server)]
        private void SetHelmInputRpc(Vector2 levers, RpcParams rpcParams = default)
        {
            // The ship clamps the input range itself; only reject values it cannot use.
            if (IsSentByOccupant(rpcParams) && float.IsFinite(levers.x) && float.IsFinite(levers.y))
            {
                helmInput = levers;
            }
        }

        [Rpc(SendTo.Server)]
        private void CenterRudderRpc(RpcParams rpcParams = default)
        {
            if (IsSentByOccupant(rpcParams))
            {
                ship.CenterRudder();
            }
        }
    }
}

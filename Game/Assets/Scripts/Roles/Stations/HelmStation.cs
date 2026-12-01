using UnityEngine;
using Vessels.Ship;

namespace Vessels.Roles.Stations
{
    /// <summary>
    /// Ship's wheel and engine telegraph on the bridge. While manned, the occupant's helm input moves
    /// the throttle and rudder; the levers stay where they were left when the occupant walks away.
    /// </summary>
    public sealed class HelmStation : Station
    {
        [SerializeField] private ShipController ship;

        private void Update()
        {
            if (Occupant == null)
            {
                return;
            }

            var input = Occupant.Input;
            ship.SetHelmInput(input.HelmThrottle, input.HelmRudder);
            if (input.CenterRudderPressed)
            {
                ship.CenterRudder();
            }
        }
    }
}

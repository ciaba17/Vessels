using UnityEngine;

namespace Vessels.Ship.Networking
{
    [CreateAssetMenu(fileName = "ShipNetworkConfig", menuName = "Vessels/Ship Network Config")]
    public sealed class ShipNetworkConfig : ScriptableObject
    {
        [SerializeField] private ShipNetworkSettings settings = ShipNetworkSettings.Default;

        public ShipNetworkSettings Settings => settings;
    }
}

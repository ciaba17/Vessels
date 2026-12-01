using UnityEngine;

namespace Vessels.Ship.Movement
{
    [CreateAssetMenu(fileName = "ShipMovementConfig", menuName = "Vessels/Ship Movement Config")]
    public sealed class ShipMovementConfig : ScriptableObject
    {
        [SerializeField] private ShipMovementSettings settings = ShipMovementSettings.Default;

        public ShipMovementSettings Settings => settings;
    }
}

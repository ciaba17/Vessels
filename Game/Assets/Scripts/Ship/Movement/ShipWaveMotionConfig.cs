using UnityEngine;

namespace Vessels.Ship.Movement
{
    [CreateAssetMenu(fileName = "ShipWaveMotionConfig", menuName = "Vessels/Ship Wave Motion Config")]
    public sealed class ShipWaveMotionConfig : ScriptableObject
    {
        [SerializeField] private ShipWaveMotionSettings settings = ShipWaveMotionSettings.Default;

        public ShipWaveMotionSettings Settings => settings;
    }
}

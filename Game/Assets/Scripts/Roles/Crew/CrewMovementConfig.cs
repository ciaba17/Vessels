using UnityEngine;

namespace Vessels.Roles.Crew
{
    [CreateAssetMenu(fileName = "CrewMovementConfig", menuName = "Vessels/Crew Movement Config")]
    public sealed class CrewMovementConfig : ScriptableObject
    {
        [SerializeField] private CrewMovementSettings settings = CrewMovementSettings.Default;

        public CrewMovementSettings Settings => settings;
    }
}

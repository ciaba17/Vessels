using UnityEngine;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// Scene camera used while this peer has no crew member of its own (menu, connecting, dedicated
    /// server). It switches off while the local crew member's first-person camera is in use.
    /// </summary>
    public sealed class StandbyCamera : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private AudioListener listener;

        private void OnEnable()
        {
            CrewNetworkPresence.LocalCrewSpawned += OnLocalCrewSpawned;
            CrewNetworkPresence.LocalCrewDespawned += OnLocalCrewDespawned;
        }

        private void OnDisable()
        {
            CrewNetworkPresence.LocalCrewSpawned -= OnLocalCrewSpawned;
            CrewNetworkPresence.LocalCrewDespawned -= OnLocalCrewDespawned;
        }

        private void OnLocalCrewSpawned(CrewNetworkPresence crew) => SetInUse(false);

        private void OnLocalCrewDespawned(CrewNetworkPresence crew) => SetInUse(true);

        private void SetInUse(bool inUse)
        {
            view.enabled = inUse;
            listener.enabled = inUse;
        }
    }
}

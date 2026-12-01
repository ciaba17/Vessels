using UnityEngine;
using Vessels.Roles.Crew;

namespace Vessels.Roles.Stations
{
    /// <summary>A console on board that one crew member at a time can man.</summary>
    public abstract class Station : MonoBehaviour
    {
        public CrewInteractor Occupant { get; private set; }

        public bool IsOccupied => Occupant != null;

        public bool TryOccupy(CrewInteractor crew)
        {
            if (IsOccupied)
            {
                return false;
            }

            Occupant = crew;
            OnOccupied(crew);
            return true;
        }

        public void Release(CrewInteractor crew)
        {
            if (Occupant != crew)
            {
                return;
            }

            OnReleased(crew);
            Occupant = null;
        }

        protected virtual void OnOccupied(CrewInteractor crew)
        {
        }

        protected virtual void OnReleased(CrewInteractor crew)
        {
        }
    }
}

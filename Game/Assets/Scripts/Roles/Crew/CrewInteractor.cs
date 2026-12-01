using UnityEngine;
using Vessels.Roles.Stations;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// Lets a crew member take and leave stations: looking at a station and interacting mans it,
    /// interacting again leaves it. Walking is locked while a station is manned.
    /// </summary>
    public sealed class CrewInteractor : MonoBehaviour
    {
        private const int MaxRaycastHits = 8;

        [SerializeField] private CrewMovementConfig config;
        [SerializeField] private CrewMotor motor;
        [SerializeField] private CrewLook look;
        [SerializeField] private CrewInput input;

        private readonly RaycastHit[] hits = new RaycastHit[MaxRaycastHits];

        public Station ActiveStation { get; private set; }

        /// <summary>The local input of this crew member, read by the station it mans.</summary>
        public CrewInput Input => input;

        public void Interact()
        {
            if (ActiveStation != null)
            {
                LeaveStation();
                return;
            }

            var station = FindStationInView();
            if (station != null && station.TryOccupy(this))
            {
                ActiveStation = station;
                motor.MovementLocked = true;
            }
        }

        public void LeaveStation()
        {
            if (ActiveStation == null)
            {
                return;
            }

            ActiveStation.Release(this);
            ActiveStation = null;
            motor.MovementLocked = false;
        }

        private void OnDisable()
        {
            LeaveStation();
        }

        private Station FindStationInView()
        {
            var pivot = look.CameraPivot;
            var count = Physics.RaycastNonAlloc(pivot.position, pivot.forward, hits, config.Settings.interactRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            // The ray starts inside our own character controller, which it also reports: skip it.
            var nearest = -1;
            for (var i = 0; i < count; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (nearest < 0 || hits[i].distance < hits[nearest].distance)
                {
                    nearest = i;
                }
            }

            return nearest < 0 ? null : hits[nearest].collider.GetComponentInParent<Station>();
        }
    }
}

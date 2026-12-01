using UnityEngine;
using Vessels.Roles.Stations;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// Lets a crew member take and leave stations: looking at a station and interacting asks to man it,
    /// interacting again asks to leave it. The station decides (on the server in a network session) and
    /// reports back through <see cref="OnStationTaken"/> and <see cref="OnStationLeft"/>. Walking is
    /// locked while a station is manned.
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

        /// <summary>True on the peer whose player controls this crew member.</summary>
        public bool IsLocallyControlled => input.isActiveAndEnabled;

        public void Interact()
        {
            if (ActiveStation != null)
            {
                LeaveStation();
                return;
            }

            var station = FindStationInView();
            if (station != null)
            {
                station.RequestOccupy(this);
            }
        }

        public void LeaveStation()
        {
            if (ActiveStation != null)
            {
                ActiveStation.RequestRelease(this);
            }
        }

        /// <summary>
        /// Whether the station is close enough to man. Used by the server to validate requests, so it
        /// allows a small tolerance for the delay with which it sees the crew member's position.
        /// </summary>
        public bool CanReach(Station station)
        {
            var settings = config.Settings;
            var eye = look.CameraPivot.position;
            var distance = Vector3.Distance(eye, station.ClosestPoint(eye));
            return distance <= settings.interactRange + settings.reachValidationTolerance;
        }

        internal void OnStationTaken(Station station)
        {
            ActiveStation = station;
            motor.MovementLocked = true;
        }

        internal void OnStationLeft(Station station)
        {
            if (ActiveStation != station)
            {
                return;
            }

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

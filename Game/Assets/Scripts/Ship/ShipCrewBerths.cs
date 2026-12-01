using UnityEngine;

namespace Vessels.Ship
{
    /// <summary>
    /// Places on board where crew members appear when they join, one per crew slot. Their number is the
    /// ship's crew capacity.
    /// </summary>
    public sealed class ShipCrewBerths : MonoBehaviour
    {
        [SerializeField] private Transform[] berths = System.Array.Empty<Transform>();

        public int Capacity => berths.Length;

        public Transform Ship => transform;

        /// <summary>Berth pose in the ship's local space.</summary>
        public Pose GetLocalPose(int index)
        {
            var berth = berths[index];
            return new Pose(
                transform.InverseTransformPoint(berth.position),
                Quaternion.Inverse(transform.rotation) * berth.rotation);
        }
    }
}

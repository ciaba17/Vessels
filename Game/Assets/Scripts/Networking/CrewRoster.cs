using System;
using System.Collections.Generic;

namespace Vessels.Networking
{
    /// <summary>
    /// Which crew berth each connected player holds, across all ships. Players fill the first free berth,
    /// ship by ship, so a ship is crewed before the next one; a berth frees up when its player leaves.
    /// </summary>
    public sealed class CrewRoster
    {
        private readonly int[] capacities;
        private readonly Dictionary<ulong, CrewBerth> assigned = new Dictionary<ulong, CrewBerth>();
        private readonly HashSet<CrewBerth> taken = new HashSet<CrewBerth>();

        public CrewRoster(IReadOnlyList<int> shipCapacities)
        {
            capacities = new int[shipCapacities.Count];
            for (var i = 0; i < capacities.Length; i++)
            {
                if (shipCapacities[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(shipCapacities), "Capacity cannot be negative");
                }

                capacities[i] = shipCapacities[i];
                Capacity += capacities[i];
            }
        }

        public int Capacity { get; }

        public int FreeCount => Capacity - taken.Count;

        /// <summary>Gives the player a berth, or the one it already holds. False when every berth is taken.</summary>
        public bool TryAssign(ulong clientId, out CrewBerth berth)
        {
            if (assigned.TryGetValue(clientId, out berth))
            {
                return true;
            }

            for (var ship = 0; ship < capacities.Length; ship++)
            {
                for (var slot = 0; slot < capacities[ship]; slot++)
                {
                    var candidate = new CrewBerth(ship, slot);
                    if (taken.Add(candidate))
                    {
                        assigned.Add(clientId, candidate);
                        berth = candidate;
                        return true;
                    }
                }
            }

            berth = default;
            return false;
        }

        public void Release(ulong clientId)
        {
            if (assigned.Remove(clientId, out var berth))
            {
                taken.Remove(berth);
            }
        }
    }

    /// <summary>A crew slot: the ship's index and the berth's index on board.</summary>
    public readonly struct CrewBerth : IEquatable<CrewBerth>
    {
        public CrewBerth(int ship, int slot)
        {
            Ship = ship;
            Slot = slot;
        }

        public int Ship { get; }

        public int Slot { get; }

        public bool Equals(CrewBerth other) => Ship == other.Ship && Slot == other.Slot;

        public override bool Equals(object obj) => obj is CrewBerth other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Ship, Slot);
    }
}

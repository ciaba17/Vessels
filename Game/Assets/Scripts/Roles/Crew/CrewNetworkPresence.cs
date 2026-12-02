using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vessels.Roles.Crew
{
    /// <summary>
    /// Splits a networked crew member between the player who controls it and everyone else. The owner
    /// runs input, walking and the first-person camera, and sees only its own body's shadow; on other
    /// peers the crew member is a visible body moved by its network transform.
    /// </summary>
    public sealed class CrewNetworkPresence : NetworkBehaviour
    {
        [Tooltip("Components that only run for the player controlling this crew member.")]
        [SerializeField] private Behaviour[] ownerOnly = Array.Empty<Behaviour>();

        [Tooltip("Body renderers: hidden (shadow only) for the owner, visible to everyone else.")]
        [SerializeField] private Renderer[] body = Array.Empty<Renderer>();

        /// <summary>Raised when the crew member controlled by this peer's player spawns.</summary>
        public static event Action<CrewNetworkPresence> LocalCrewSpawned;

        /// <summary>Raised when the crew member controlled by this peer's player despawns.</summary>
        public static event Action<CrewNetworkPresence> LocalCrewDespawned;

        public override void OnNetworkSpawn()
        {
            var isLocal = IsOwner;
            foreach (var behaviour in ownerOnly)
            {
                behaviour.enabled = isLocal;
            }

            foreach (var part in body)
            {
                part.shadowCastingMode = isLocal ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }

            if (isLocal)
            {
                LocalCrewSpawned?.Invoke(this);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner)
            {
                LocalCrewDespawned?.Invoke(this);
            }
        }
    }
}

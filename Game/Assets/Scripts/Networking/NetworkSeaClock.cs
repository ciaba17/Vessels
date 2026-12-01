using Unity.Netcode;
using UnityEngine;
using Vessels.Core.Sea;

namespace Vessels.Networking
{
    /// <summary>Runs the sea on the server's clock during a session, so every peer draws the same waves.</summary>
    public sealed class NetworkSeaClock : MonoBehaviour
    {
        [SerializeField] private NetworkManager network;

        private void OnEnable()
        {
            network.OnServerStarted += UseNetworkTime;
            network.OnClientStarted += UseNetworkTime;
            network.OnServerStopped += UseLocalTime;
            network.OnClientStopped += UseLocalTime;
        }

        private void OnDisable()
        {
            network.OnServerStarted -= UseNetworkTime;
            network.OnClientStarted -= UseNetworkTime;
            network.OnServerStopped -= UseLocalTime;
            network.OnClientStopped -= UseLocalTime;
            UseLocalTime(false);
        }

        private void UseNetworkTime()
        {
            SeaConfig.TimeSource = () => network.ServerTime.Time;
        }

        private static void UseLocalTime(bool wasHost)
        {
            SeaConfig.TimeSource = null;
        }
    }
}

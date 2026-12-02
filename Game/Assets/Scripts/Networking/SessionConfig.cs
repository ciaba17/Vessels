using UnityEngine;

namespace Vessels.Networking
{
    /// <summary>Connection defaults shown in the menu and used by command-line launches.</summary>
    [CreateAssetMenu(fileName = "SessionConfig", menuName = "Vessels/Session Config")]
    public sealed class SessionConfig : ScriptableObject
    {
        [Tooltip("Server address a client connects to by default.")]
        [SerializeField] private string defaultAddress = "127.0.0.1";

        [Tooltip("UDP port the server listens on and clients connect to by default.")]
        [SerializeField] private ushort defaultPort = 7777;

        [Tooltip("Address a host or server listens on. 0.0.0.0 accepts connections on every network interface.")]
        [SerializeField] private string listenAddress = "0.0.0.0";

        public string DefaultAddress => defaultAddress;

        public ushort DefaultPort => defaultPort;

        public string ListenAddress => listenAddress;
    }
}

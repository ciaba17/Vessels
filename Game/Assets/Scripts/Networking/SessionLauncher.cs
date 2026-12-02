using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Vessels.Networking
{
    /// <summary>
    /// Starts and stops this peer's network session as host, client or dedicated server, and reports
    /// its status. The command-line arguments <c>-mode host|client|server</c>, <c>-address</c> and
    /// <c>-port</c> start a session at launch, so several instances can be started on one machine
    /// without the menu. Connection data is always forced: the transport's own <c>-ip</c>/<c>-port</c>
    /// parsing would otherwise override what the player typed in the menu (and Netcode 2.14 misreads
    /// <c>-ip</c> as a port).
    /// </summary>
    public sealed class SessionLauncher : MonoBehaviour
    {
        public const string ModeArgument = "-mode";
        public const string AddressArgument = "-address";
        public const string PortArgument = "-port";
        public const string HostMode = "host";
        public const string ClientMode = "client";
        public const string ServerMode = "server";

        /// <summary>Disconnect reason sent to a client turned away because every berth is taken.</summary>
        public const string ServerFullReason = "server_full";

        [SerializeField] private NetworkManager network;
        [SerializeField] private UnityTransport transport;
        [SerializeField] private SessionConfig config;

        public SessionStatus Status { get; private set; } = SessionStatus.Offline;

        public string DefaultAddress => config.DefaultAddress;

        public ushort DefaultPort => config.DefaultPort;

        public event Action<SessionStatus> StatusChanged;

        public bool StartHost(ushort port)
        {
            transport.SetConnectionData(true, config.DefaultAddress, port, config.ListenAddress);
            return Begin(network.StartHost(), SessionStatus.Hosting);
        }

        public bool StartServer(ushort port)
        {
            transport.SetConnectionData(true, config.DefaultAddress, port, config.ListenAddress);
            return Begin(network.StartServer(), SessionStatus.Serving);
        }

        public bool StartClient(string address, ushort port)
        {
            transport.SetConnectionData(true, address, port);
            return Begin(network.StartClient(), SessionStatus.Connecting);
        }

        private void OnEnable()
        {
            network.OnClientConnectedCallback += OnClientConnected;
            network.OnClientStopped += OnClientStopped;
            network.OnServerStopped += OnServerStopped;
        }

        private void OnDisable()
        {
            network.OnClientConnectedCallback -= OnClientConnected;
            network.OnClientStopped -= OnClientStopped;
            network.OnServerStopped -= OnServerStopped;
        }

        private void Start()
        {
            if (!CommandLineOptions.TryGetArg(ModeArgument, out var mode))
            {
                return;
            }

            var address = CommandLineOptions.TryGetArg(AddressArgument, out var addressArgument)
                ? addressArgument
                : config.DefaultAddress;
            var port = config.DefaultPort;
            if (CommandLineOptions.TryGetArg(PortArgument, out var portArgument) &&
                !ushort.TryParse(portArgument, out port))
            {
                Debug.LogWarning($"Invalid {PortArgument} '{portArgument}', using {config.DefaultPort}.");
                port = config.DefaultPort;
            }

            switch (mode)
            {
                case HostMode:
                    StartHost(port);
                    break;
                case ClientMode:
                    StartClient(address, port);
                    break;
                case ServerMode:
                    StartServer(port);
                    break;
                default:
                    Debug.LogWarning($"Unknown {ModeArgument} '{mode}': expected {HostMode}, {ClientMode} or {ServerMode}.");
                    break;
            }
        }

        private bool Begin(bool started, SessionStatus status)
        {
            SetStatus(started ? status : SessionStatus.ConnectionFailed);
            return started;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!network.IsServer && clientId == network.LocalClientId)
            {
                SetStatus(SessionStatus.Connected);
            }
        }

        private void OnClientStopped(bool wasHost)
        {
            if (wasHost)
            {
                return;
            }

            if (network.DisconnectReason == ServerFullReason)
            {
                SetStatus(SessionStatus.ServerFull);
            }
            else
            {
                SetStatus(Status == SessionStatus.Connecting ? SessionStatus.ConnectionFailed : SessionStatus.Disconnected);
            }
        }

        private void OnServerStopped(bool wasHost)
        {
            SetStatus(SessionStatus.Offline);
        }

        private void SetStatus(SessionStatus status)
        {
            if (Status == status)
            {
                return;
            }

            Status = status;
            Debug.Log($"Session status: {status}");
            StatusChanged?.Invoke(status);
        }
    }
}

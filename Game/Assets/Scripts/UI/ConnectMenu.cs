using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using Vessels.Networking;

namespace Vessels.UI
{
    /// <summary>
    /// Minimal lobby: host a game or join one by address and port, with the session status underneath.
    /// Shown whenever this peer is not in a game; every text comes from the localized string tables.
    /// </summary>
    public sealed class ConnectMenu : MonoBehaviour
    {
        [Serializable]
        private struct StatusMessage
        {
            public SessionStatus status;
            public LocalizedString message;
        }

        [SerializeField] private SessionLauncher session;
        [SerializeField] private GameObject panel;
        [SerializeField] private InputField addressField;
        [SerializeField] private InputField portField;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;

        [Tooltip("Status line; its string reference is swapped for the message of the current status.")]
        [SerializeField] private LocalizeStringEvent statusText;

        [SerializeField] private StatusMessage[] statusMessages = Array.Empty<StatusMessage>();
        [SerializeField] private LocalizedString invalidPortMessage;

        private void Awake()
        {
            addressField.text = session.DefaultAddress;
            portField.text = session.DefaultPort.ToString();
            // The buttons belong to this menu and live exactly as long as it does.
            hostButton.onClick.AddListener(Host);
            joinButton.onClick.AddListener(Join);
        }

        private void OnEnable()
        {
            session.StatusChanged += Show;
            Show(session.Status);
        }

        private void OnDisable()
        {
            // On unload the session may be destroyed first: destruction order is not defined.
            if (session != null)
            {
                session.StatusChanged -= Show;
            }
        }

        private void Host()
        {
            if (TryReadPort(out var port))
            {
                session.StartHost(port);
            }
        }

        private void Join()
        {
            if (TryReadPort(out var port))
            {
                session.StartClient(addressField.text.Trim(), port);
            }
        }

        private bool TryReadPort(out ushort port)
        {
            if (ushort.TryParse(portField.text.Trim(), out port) && port > 0)
            {
                return true;
            }

            ShowMessage(invalidPortMessage);
            return false;
        }

        private void Show(SessionStatus status)
        {
            var inGame = status == SessionStatus.Hosting || status == SessionStatus.Serving ||
                         status == SessionStatus.Connected;
            panel.SetActive(!inGame);
            hostButton.interactable = status != SessionStatus.Connecting;
            joinButton.interactable = status != SessionStatus.Connecting;

            if (!inGame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            ShowMessage(FindMessage(status));
        }

        private LocalizedString FindMessage(SessionStatus status)
        {
            foreach (var entry in statusMessages)
            {
                if (entry.status == status)
                {
                    return entry.message;
                }
            }

            return null;
        }

        private void ShowMessage(LocalizedString message)
        {
            var hasMessage = message != null && !message.IsEmpty;
            statusText.gameObject.SetActive(hasMessage);
            if (hasMessage)
            {
                statusText.StringReference = message;
                statusText.RefreshString();
            }
        }
    }
}

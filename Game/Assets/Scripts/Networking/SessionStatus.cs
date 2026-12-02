namespace Vessels.Networking
{
    /// <summary>Where this peer stands in a network session.</summary>
    public enum SessionStatus
    {
        Offline,
        Connecting,
        Hosting,
        Serving,
        Connected,
        ConnectionFailed,
        ServerFull,
        Disconnected,
    }
}

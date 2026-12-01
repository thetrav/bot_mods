using Mirror;
using UnityEngine;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// Logs the game's real network configuration whenever a NetworkManagerMMO instance appears
    /// (the game destroys and recreates it on logout). Useful while we're still learning the game.
    /// </summary>
    internal class Diagnostics
    {
        private NetworkManagerMMO _lastSeen;

        public void Tick()
        {
            var manager = NetworkManagerMMO.Instance;
            if (manager == null || manager == _lastSeen)
                return;
            _lastSeen = manager;

            var transport = Transport.activeTransport;
            var transportPort = transport is TelepathyTransport telepathy ? telepathy.port.ToString() : "n/a";
            var tools = PersistentTools.Instance;

            Plugin.Log.LogInfo(
                "Network manager found:\n" +
                $"  game version        : {Application.version} (Unity {Application.unityVersion})\n" +
                $"  headless            : {ExtensionMethods.IsHeadless()} (batch mode {Application.isBatchMode})\n" +
                $"  transport           : {transport?.GetType().FullName ?? "none"}, port {transportPort}\n" +
                $"  networkPort         : {manager.networkPort}\n" +
                $"  networkAddress      : {manager.networkAddress}\n" +
                $"  maxConnections      : {manager.maxConnections}\n" +
                $"  UseRemoteServer     : {tools?.UseRemoteServer}\n" +
                $"  ServerAndPlay       : {tools?.ServerAndPlay}\n" +
                $"  persistentDataPath  : {Application.persistentDataPath}");
        }
    }
}

using Mirror;
using UnityEngine;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// Waits for the game's network manager and menu to come up, then starts the built-in
    /// server in "local" mode (SQLite save, name+password login, no master server).
    /// This mirrors what the game's own (unused) UILogin.ServerOnly() does.
    /// </summary>
    internal class ServerRunner
    {
        // After the network manager exists, give the menu this long to appear before starting anyway
        // (in -nographics mode the menu may never finish initialising).
        private const float MenuGraceSeconds = 30f;
        private const float StatusIntervalSeconds = 300f;

        private bool _started;
        private float _managerSeenAt = -1f;
        private float _nextWaitLog;
        private float _nextStatusLog;

        public void Tick()
        {
            if (_started)
            {
                LogConnectionChanges();
                LogStatusPeriodically();
                return;
            }

            var manager = NetworkManagerMMO.Instance;
            var tools = PersistentTools.Instance;
            var now = Time.realtimeSinceStartup;

            if (manager == null || tools == null)
            {
                if (now >= _nextWaitLog)
                {
                    Plugin.Log.LogInfo($"Waiting for game to initialise (NetworkManagerMMO: {manager != null}, PersistentTools: {tools != null})");
                    _nextWaitLog = now + 10f;
                }
                return;
            }

            if (_managerSeenAt < 0f)
                _managerSeenAt = now;

            var menuReady = UILogin.Instance != null;
            if (!menuReady && now - _managerSeenAt < MenuGraceSeconds)
                return;
            if (!menuReady)
                Plugin.Log.LogWarning($"Menu (UILogin) didn't appear within {MenuGraceSeconds}s; starting server anyway.");

            StartServer(manager, tools);
        }

        private void StartServer(NetworkManagerMMO manager, PersistentTools tools)
        {
            _started = true;
            var port = (ushort)Plugin.Settings.Port.Value;

            tools.ServerAndPlay = false;
            tools.UseRemoteServer = false;
            tools.Environment = "LAN dedicated server";

            manager.networkAddress = "localhost";
            manager.networkPort = port;
            manager.SetNetworkPort();
            manager.maxConnections = Plugin.Settings.MaxPlayers.Value;

            Plugin.Log.LogInfo($"Starting LAN server on TCP port {port} (max {manager.maxConnections} players). " +
                               $"Save database: {Application.persistentDataPath}/data.sav");
            manager.StartServer();

            Plugin.Log.LogInfo(NetworkServer.active
                ? "Server is listening."
                : "StartServer() returned but NetworkServer is not active; check the log above for errors.");
            _nextStatusLog = Time.realtimeSinceStartup + 60f;
        }

        /// <summary>Saves every player in the world now (characters and inventories).</summary>
        internal static void SaveAllPlayers(string reason)
        {
            try
            {
                var players = System.Linq.Enumerable.ToList(
                    System.Linq.Enumerable.Where(PlayerBase.onlinePlayers.Values, p => p != null));
                if (players.Count == 0)
                {
                    Plugin.Log.LogInfo($"Save ({reason}): no players in the world.");
                    return;
                }
                Database.Transact(players, true, (System.Action<System.Collections.Generic.List<PlayerBase>, bool>)Database.CharacterSave);
                Plugin.Log.LogInfo($"Save ({reason}): saved {players.Count} player(s).");
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogError($"Save ({reason}) failed: {e}");
            }
        }

        // Polled rather than patched: patching the game's connect/disconnect handlers broke them.
        private readonly System.Collections.Generic.Dictionary<int, string> _knownConnections =
            new System.Collections.Generic.Dictionary<int, string>();

        private void LogConnectionChanges()
        {
            var current = NetworkServer.connections;
            foreach (var pair in current)
            {
                if (pair.Value != null && !_knownConnections.ContainsKey(pair.Key))
                {
                    _knownConnections[pair.Key] = pair.Value.address;
                    Plugin.Log.LogInfo($"Client connected: {pair.Value.address} (connection {pair.Key}); {current.Count} connected");
                }
            }

            if (_knownConnections.Count == current.Count)
                return;
            foreach (var id in new System.Collections.Generic.List<int>(_knownConnections.Keys))
            {
                if (current.ContainsKey(id))
                    continue;
                Plugin.Log.LogInfo($"Client disconnected: {_knownConnections[id]} (connection {id}); {current.Count} connected");
                _knownConnections.Remove(id);
            }
        }

        private void LogStatusPeriodically()
        {
            var now = Time.realtimeSinceStartup;
            if (now < _nextStatusLog)
                return;
            _nextStatusLog = now + StatusIntervalSeconds;

            var manager = NetworkManagerMMO.Instance;
            Plugin.Log.LogInfo($"Status: server active={NetworkServer.active}, connections={NetworkServer.connections.Count}, " +
                               $"players in world={PlayerBase.onlinePlayers.Count}, setup done={manager != null && manager.SetupDone}");
        }
    }
}

using Mirror;
using UnityEngine;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// A small IMGUI window on the main menu for connecting to a LAN server.
    /// It uses the game's own local-server login path (the "Local" option from the
    /// game's development builds), but with an address you choose instead of 127.0.0.1.
    /// </summary>
    internal class ClientOverlay
    {
        /// <summary>True while a connection started from this window is in progress or open.</summary>
        internal static bool LanSessionActive;

        private bool _visible;
        private Rect _window = new Rect(40, 40, 360, 210);
        private string _address;
        private string _account;
        private string _password;
        private string _message = "";

        public ClientOverlay()
        {
            _address = Plugin.Settings.ServerAddress.Value;
            _account = Plugin.Settings.AccountName.Value;
            _password = Plugin.Settings.Password.Value;
        }

        private static bool OnMenu => NetworkManagerMMO.Instance != null && !NetworkClient.active && !NetworkServer.active;

        public void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == Plugin.Settings.ToggleKey.Value)
            {
                _visible = !_visible;
                e.Use();
            }

            if (!OnMenu && !(_visible && NetworkClient.active && LanSessionActive))
                return;

            if (!_visible)
            {
                GUI.Label(new Rect(10, Screen.height - 30, 400, 24), $"[{Plugin.Settings.ToggleKey.Value}] LAN play");
                return;
            }

            _window = GUILayout.Window(0x4C414E, _window, DrawWindow, "LAN play");
        }

        private void DrawWindow(int id)
        {
            GUILayout.Label("Server address (host or host:port)");
            _address = GUILayout.TextField(_address ?? "");
            GUILayout.Label("Account name");
            _account = GUILayout.TextField(_account ?? "");
            GUILayout.Label("Password (don't use a real one)");
            _password = GUILayout.PasswordField(_password ?? "", '*');

            GUILayout.BeginHorizontal();
            if (NetworkClient.active)
            {
                GUILayout.Label(NetworkClient.isConnected ? "Connected." : "Connecting...");
                if (GUILayout.Button("Cancel"))
                    NetworkManagerMMO.Instance?.StopClient();
            }
            else
            {
                if (GUILayout.Button("Connect"))
                    Connect();
                if (GUILayout.Button("Close"))
                    _visible = false;
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_message))
                GUILayout.Label(_message);

            GUI.DragWindow();
        }

        private void Connect()
        {
            var manager = NetworkManagerMMO.Instance;
            var tools = PersistentTools.Instance;
            if (manager == null || tools == null)
            {
                _message = "Game not ready yet.";
                return;
            }
            if (string.IsNullOrWhiteSpace(_account) || string.IsNullOrWhiteSpace(_password))
            {
                _message = "Enter an account name and password.";
                return;
            }
            if (!TryParseAddress(_address, out var host, out var port))
            {
                _message = "Address should look like 192.168.1.20 or 192.168.1.20:7777";
                return;
            }

            Plugin.Settings.ServerAddress.Value = _address.Trim();
            Plugin.Settings.AccountName.Value = _account.Trim();
            Plugin.Settings.Password.Value = _password;

            tools.ServerAndPlay = false;
            tools.UseRemoteServer = false;
            tools.Environment = "LAN client";

            manager.networkAddress = host;
            manager.networkPort = port;
            manager.SetNetworkPort();

            LanSessionActive = true;
            _message = $"Connecting to {host}:{port}...";
            Plugin.Log.LogInfo($"LAN client connecting to {host}:{port} as '{_account.Trim()}'");
            manager.StartClient();
        }

        private static bool TryParseAddress(string text, out string host, out ushort port)
        {
            host = null;
            port = (ushort)Plugin.Settings.Port.Value;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var parts = text.Trim().Split(':');
            host = parts[0];
            if (parts.Length == 1)
                return host.Length > 0;
            return parts.Length == 2 && host.Length > 0 && ushort.TryParse(parts[1], out port);
        }

        internal static string Account => Plugin.Settings.AccountName.Value.Trim();
        internal static string Password => Plugin.Settings.Password.Value;
    }
}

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
        private Rect _window = new Rect(40, 40, 360, 230);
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

        private const int WindowId = 0x4C414E;
        private static readonly string[] FieldOrder = { "lan_address", "lan_account", "lan_password" };

        private string _focusNext;
        private int _mouseDownsLogged;

        public void OnGUI()
        {
            if (LanSessionActive && !NetworkClient.active)
            {
                LanSessionActive = false;
                _message = "Disconnected.";
                Plugin.Log.LogInfo("Disconnected from LAN server.");
            }

            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == Plugin.Settings.ToggleKey.Value)
            {
                _visible = !_visible;
                if (_visible)
                    _focusNext = string.IsNullOrWhiteSpace(_address) ? "lan_address"
                        : string.IsNullOrWhiteSpace(_account) ? "lan_account" : "lan_password";
                e.Use();
            }

            if (!OnMenu && !(_visible && NetworkClient.active && LanSessionActive))
                return;

            if (!_visible)
            {
                GUI.Label(new Rect(10, Screen.height - 30, 400, 24), $"[{Plugin.Settings.ToggleKey.Value}] LAN play");
                return;
            }

            LogMouseDiagnostics(e);
            HandleKeyboardNavigation(e);

            _window = GUILayout.Window(WindowId, _window, DrawWindow, "LAN play");

            // Mouse clicks don't reach IMGUI on some setups (seen on Wayland with the game running at a
            // non-native resolution), so make sure the window is fully usable from the keyboard.
            if (_focusNext != null && e.type == EventType.Repaint)
            {
                GUI.FocusWindow(WindowId);
                GUI.FocusControl(_focusNext);
                _focusNext = null;
            }
        }

        private void HandleKeyboardNavigation(Event e)
        {
            if (e.type != EventType.KeyDown)
                return;

            if (e.keyCode == KeyCode.Tab)
            {
                var current = System.Array.IndexOf(FieldOrder, GUI.GetNameOfFocusedControl());
                var step = e.shift ? FieldOrder.Length - 1 : 1;
                _focusNext = FieldOrder[(current + step + FieldOrder.Length) % FieldOrder.Length];
                e.Use();
            }
            else if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && !NetworkClient.active)
            {
                Connect();
                e.Use();
            }
            else if (e.keyCode == KeyCode.Escape)
            {
                _visible = false;
                e.Use();
            }
        }

        private void LogMouseDiagnostics(Event e)
        {
            if (e.type != EventType.MouseDown || _mouseDownsLogged >= 5)
                return;
            _mouseDownsLogged++;
            Plugin.Log.LogInfo($"IMGUI MouseDown at {e.mousePosition} (button {e.button}); window {_window}; " +
                               $"screen {Screen.width}x{Screen.height}, fullscreen {Screen.fullScreenMode}");
        }

        private void DrawWindow(int id)
        {
            GUILayout.Label("Server address (host or host:port)");
            GUI.SetNextControlName("lan_address");
            _address = GUILayout.TextField(_address ?? "");
            GUILayout.Label("Account name");
            GUI.SetNextControlName("lan_account");
            _account = GUILayout.TextField(_account ?? "");
            GUILayout.Label("Password (don't use a real one)");
            GUI.SetNextControlName("lan_password");
            _password = GUILayout.PasswordField(_password ?? "", '*');
            GUILayout.Label("Tab: next field   Enter: connect   Esc: close");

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

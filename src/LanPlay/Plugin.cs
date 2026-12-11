using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// Runs the game's built-in (SQLite-backed) server as a dedicated LAN server,
    /// and lets ordinary clients connect to it by address.
    ///
    /// Server: launch with --lan-server (usually also -batchmode -nographics).
    /// Client: press F8 on the main menu.
    /// </summary>
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "bookoftravels.lanplay";
        public const string Name = "Book of Travels LAN Play";
        public const string Version = "0.1.0";

        internal static ManualLogSource Log;
        internal static Settings Settings;

        private void Awake()
        {
            Log = Logger;
            Settings = new Settings(Config);
            Settings.ApplyCommandLine(Environment.GetCommandLineArgs());
            if (Settings.ServerMode)
                ServerData.Apply(Settings.DataDir);

            // A client started from the same install writes BepInEx/LogOutput.log too, so give the
            // server its own complete log that can't be clobbered.
            // Linux has no cross-process file locks, so both would write into the same LogOutput.log.
            // The server therefore drops BepInEx's LogOutput.log listener and logs only to LanServer.log.
            if (Settings.ServerMode)
            {
                foreach (var disk in BepInEx.Logging.Logger.Listeners.OfType<BepInEx.Logging.DiskLogListener>().ToList())
                {
                    BepInEx.Logging.Logger.Listeners.Remove(disk);
                    disk.Dispose();
                }
                BepInEx.Logging.Logger.Listeners.Add(new BepInEx.Logging.DiskLogListener("LanServer.log", BepInEx.Logging.LogLevel.All));
            }

            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);

            // The game destroys BepInEx's manager object during startup, which silently stops this
            // plugin's Update/OnGUI. Run on our own hidden, persistent object instead.
            var host = new GameObject("BookOfTravels.LanPlay");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);
            host.AddComponent<LanPlayBehaviour>();
            if (Settings.MemoryReport)
                MemoryReport.TrackSceneLoads();

            Log.LogInfo($"{Name} {Version} loaded. Mode: {(Settings.ServerMode ? "SERVER" : "client")}, " +
                        $"port {Settings.Port.Value}, args: {string.Join(" ", Environment.GetCommandLineArgs().Skip(1))}");
        }
    }

    internal class LanPlayBehaviour : MonoBehaviour
    {
        private ServerRunner _server;
        private ClientOverlay _client;
        private Diagnostics _diagnostics;

        private void Awake()
        {
            _diagnostics = new Diagnostics();
            if (Plugin.Settings.ServerMode)
                _server = new ServerRunner();
            else
                _client = new ClientOverlay();
        }

        private void OnDestroy()
        {
            Plugin.Log.LogWarning("LAN Play behaviour was destroyed; the mod has stopped running.");
        }

        private void Update()
        {
            try
            {
                _diagnostics.Tick();
                _server?.Tick();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }

        private void OnGUI()
        {
            try
            {
                _client?.OnGUI();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }
    }

    internal class Settings
    {
        public readonly ConfigEntry<int> Port;
        public readonly ConfigEntry<bool> StartServerOnLaunch;
        public readonly ConfigEntry<int> MaxPlayers;
        public readonly ConfigEntry<string> ServerAddress;
        public readonly ConfigEntry<string> AccountName;
        public readonly ConfigEntry<string> Password;
        public readonly ConfigEntry<KeyCode> ToggleKey;

        /// <summary>Server mode is on if the config says so or --lan-server was passed.</summary>
        public bool ServerMode;

        /// <summary>--lan-memory-report: log memory per scene load, and a breakdown once the world is set up.</summary>
        public bool MemoryReport;

        /// <summary>
        /// --lan-data-dir=PATH: where the server keeps its save database. Unset means the game's own
        /// profile folder (on Linux, run-server.sh moves that whole profile with XDG_CONFIG_HOME instead).
        /// </summary>
        public string DataDir;

        public Settings(ConfigFile config)
        {
            Port = config.Bind("General", "Port", 7777,
                "TCP port the server listens on and clients connect to. Override with --lan-port=N.");

            StartServerOnLaunch = config.Bind("Server", "StartServerOnLaunch", false,
                "Start a dedicated server as soon as the game boots. Usually you'd pass --lan-server instead, " +
                "so the same install can still be used as a normal client.");
            MaxPlayers = config.Bind("Server", "MaxPlayers", 8,
                "Maximum simultaneous connections. Override with --lan-max-players=N.");

            ServerAddress = config.Bind("Client", "ServerAddress", "127.0.0.1",
                "Server to connect to. 'host' or 'host:port'. Editable in the F8 window.");
            AccountName = config.Bind("Client", "AccountName", "",
                "Account name on the LAN server. A new name creates a new account on first login.");
            Password = config.Bind("Client", "Password", "",
                "Password for that account. Stored in plain text here and on the server: don't reuse a real password.");
            ToggleKey = config.Bind("Client", "ToggleKey", KeyCode.F8,
                "Key that opens the LAN connect window on the main menu.");

            ServerMode = StartServerOnLaunch.Value;
        }

        public void ApplyCommandLine(string[] args)
        {
            foreach (var arg in args)
            {
                if (arg == "--lan-server")
                    ServerMode = true;
                else if (arg == "--lan-memory-report")
                    MemoryReport = true;
                else if (TryValue(arg, "--lan-port=", out var port) && int.TryParse(port, out var p))
                    Port.Value = p;
                else if (TryValue(arg, "--lan-max-players=", out var max) && int.TryParse(max, out var m))
                    MaxPlayers.Value = m;
                else if (TryValue(arg, "--lan-data-dir=", out var dir) && dir.Length > 0)
                    DataDir = dir;
            }
        }

        private static bool TryValue(string arg, string prefix, out string value)
        {
            value = arg.StartsWith(prefix, StringComparison.Ordinal) ? arg.Substring(prefix.Length) : null;
            return value != null;
        }
    }
}

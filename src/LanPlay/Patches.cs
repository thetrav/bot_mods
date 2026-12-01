using HarmonyLib;
using Mirror;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// The game's UILogin copies its own (hidden) account fields into NetworkManagerMMO.loginAccount
    /// every frame, so set the LAN credentials at the last moment: just before the LoginMsg is built.
    /// </summary>
    [HarmonyPatch(typeof(NetworkManagerMMO), nameof(NetworkManagerMMO.OnClientConnect))]
    internal static class ClientConnectPatch
    {
        private static void Prefix(NetworkManagerMMO __instance)
        {
            if (!ClientOverlay.LanSessionActive)
                return;
            __instance.loginAccount = ClientOverlay.Account;
            __instance.loginPassword = ClientOverlay.Password;
            Plugin.Log.LogInfo("Connected to LAN server; sending login.");
        }
    }

    [HarmonyPatch(typeof(NetworkManagerMMO), nameof(NetworkManagerMMO.OnClientDisconnect))]
    internal static class ClientDisconnectPatch
    {
        private static void Prefix()
        {
            if (ClientOverlay.LanSessionActive)
                Plugin.Log.LogInfo("Disconnected from LAN server.");
            ClientOverlay.LanSessionActive = false;
        }
    }

    // ---- Keep the dedicated server away from Steam. ----
    // The server doesn't need Steam (local login), and if it registers with Steam, Steam counts the
    // game as running, which blocks starting a normal copy to play on the same machine.

    [HarmonyPatch(typeof(Steamworks.SteamAPI), nameof(Steamworks.SteamAPI.Init))]
    internal static class SteamInitPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!Plugin.Settings.ServerMode)
                return true;
            Plugin.Log.LogInfo("Server mode: not connecting to Steam.");
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Steamworks.SteamAPI), nameof(Steamworks.SteamAPI.RestartAppIfNecessary))]
    internal static class SteamRestartPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!Plugin.Settings.ServerMode)
                return true;
            __result = false;
            return false;
        }
    }

    // ---- Server-side logging, so the dedicated server's log shows who comes and goes. ----

    [HarmonyPatch(typeof(NetworkManager), nameof(NetworkManager.OnServerConnect))]
    internal static class ServerConnectPatch
    {
        private static void Postfix(NetworkConnectionToClient conn)
        {
            if (Plugin.Settings.ServerMode)
                Plugin.Log.LogInfo($"Client connected: {conn.address} (connection {conn.connectionId}); " +
                                   $"{NetworkServer.connections.Count} connected");
        }
    }

    [HarmonyPatch(typeof(NetworkManagerMMO), nameof(NetworkManagerMMO.OnServerDisconnect))]
    internal static class ServerDisconnectPatch
    {
        private static void Prefix(NetworkConnectionToClient conn)
        {
            if (Plugin.Settings.ServerMode)
                Plugin.Log.LogInfo($"Client disconnected: {conn.address} (connection {conn.connectionId})");
        }
    }

    [HarmonyPatch(typeof(NetworkManagerMMO), "OnServerLogin")]
    internal static class ServerLoginPatch
    {
        private static void Prefix(NetworkConnectionToClient conn, LoginMsg message)
        {
            if (!Plugin.Settings.ServerMode)
                return;
            // Token is "account;password" in local mode: only ever log the account part.
            var account = message.token?.Split(';')[0] ?? "";
            Plugin.Log.LogInfo($"Login attempt from {conn.address}: account '{account}', client version {message.version}");
        }
    }
}

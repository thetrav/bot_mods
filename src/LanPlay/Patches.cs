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

    // No patch on OnClientDisconnect (it calls base.OnClientDisconnect, which breaks under Harmony, see
    // below); ClientOverlay notices the disconnect by polling NetworkClient.active instead.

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

    // Connects/disconnects are logged by ServerRunner polling NetworkServer.connections. Don't patch
    // NetworkManagerMMO.OnServerDisconnect: Harmony's rewrite of it fails at runtime ("Method has zero
    // rva", from its base.OnServerDisconnect call), which skips the game's player cleanup.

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

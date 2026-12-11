using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace BookOfTravels.LanPlay
{
    /// <summary>
    /// Where the dedicated server keeps its files, and the stop-file used to shut it down cleanly.
    /// </summary>
    internal static class ServerData
    {
        private const string StopFileName = "stop-server";
        private const float StopCheckSeconds = 1f;

        private static string _stopFile;
        private static float _nextStopCheck;
        private static bool _stopping;

        /// <summary>The game's SQLite save database (static readonly Database.path).</summary>
        internal static string DatabasePath =>
            (string)AccessTools.Field(typeof(Database), "path").GetValue(null);

        /// <summary>
        /// Points the game's save database at <paramref name="dir"/>/data.sav when a data folder is given.
        /// On Windows the game's profile folder (AppData\LocalLow) can't be moved per process, so this is
        /// how the server stays out of the single-player save. Must run before the game first opens the
        /// database, i.e. from the plugin's Awake: Mono reads the static readonly field afresh in
        /// methods it hasn't compiled yet.
        /// </summary>
        internal static void Apply(string dir)
        {
            _stopFile = Path.Combine(string.IsNullOrEmpty(dir) ? Paths.BepInExRootPath : dir, StopFileName);
            TryDelete(_stopFile); // left over from a run that didn't pick it up

            if (string.IsNullOrEmpty(dir))
                return;
            try
            {
                Directory.CreateDirectory(dir);
                AccessTools.Field(typeof(Database), "path").SetValue(null, Path.Combine(dir, "data.sav"));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Couldn't move the save database to '{dir}': {e}");
            }
        }

        /// <summary>
        /// Quits the game (which saves every player, see SaveOnStopServerPatch) when the stop file appears.
        /// Linux can send SIGTERM; on Windows a headless game has no window to close, so stop-server.bat
        /// creates this file instead. Works on both.
        /// </summary>
        internal static void CheckStopRequest()
        {
            if (_stopping || _stopFile == null || Time.realtimeSinceStartup < _nextStopCheck)
                return;
            _nextStopCheck = Time.realtimeSinceStartup + StopCheckSeconds;
            if (!File.Exists(_stopFile))
                return;
            _stopping = true;
            TryDelete(_stopFile);
            Plugin.Log.LogMessage("Stop requested: saving players and shutting down.");
            Application.Quit();
        }

        private static void TryDelete(string file)
        {
            try
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't delete {file}: {e.Message}");
            }
        }
    }
}

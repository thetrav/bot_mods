#!/usr/bin/env bash
# Runs a headless dedicated LAN server from the installed game.
#   scripts/run-server.sh                      port from config (default 7777)
#   scripts/run-server.sh --lan-port=7800      any extra args are passed to the game
#   NOGRAPHICS=0 scripts/run-server.sh         keep a (small) window, for debugging
#
# Log: BepInEx/LanServer.log in the game folder (plugin + BepInEx), and the game's own log on stdout.
# Steam doesn't see the server (the plugin skips Steam in server mode), so you can still launch the
# game normally from Steam on the same machine and join via F8 -> 127.0.0.1.
# The world/characters are saved in ~/.config/unity3d/MightAndDelight/BookOfTravels/data.sav
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

if [[ ! -f "$GAME_DIR/BepInEx/plugins/$PLUGIN_NAME.dll" ]]; then
  echo "Plugin not deployed; run scripts/install-bepinex.sh and scripts/deploy.sh first." >&2
  exit 1
fi

args=(-batchmode -logFile - --lan-server)
if [[ "${NOGRAPHICS:-1}" == "1" ]]; then
  args+=(-nographics)
else
  args+=(-screen-fullscreen 0 -screen-width 640 -screen-height 360)
fi

cd "$GAME_DIR"
# SteamAppId stops Steamworks from relaunching the game through Steam.
export SteamAppId="$STEAM_APP_ID"
exec ./run_bepinex.sh "./$GAME_EXE" "${args[@]}" "$@"

#!/usr/bin/env bash
# Runs a headless dedicated LAN server from the installed game.
#   scripts/run-server.sh                      port from config (default 7777)
#   scripts/run-server.sh --lan-port=7800      any extra args are passed to the game
#   NOGRAPHICS=0 scripts/run-server.sh         keep a (small) window, for debugging
#   SERVER_DATA_DIR=/path scripts/run-server.sh   where the world/characters are kept
#
# Stop it with Ctrl+C or scripts/stop-server.sh: both save every player before shutting down.
#
# The server runs with its own game profile (save database, settings, prefs) under SERVER_DATA_DIR,
# so it never touches the single-player profile in ~/.config/unity3d/MightAndDelight/BookOfTravels.
# Unity derives its profile folder (Application.persistentDataPath) from XDG_CONFIG_HOME.
#
# Log: BepInEx/LanServer.log in the game folder (plugin + BepInEx), and the game's own log on stdout.
# Steam doesn't see the server (the plugin skips Steam in server mode), so you can still launch the
# game normally from Steam on the same machine and join via F8 -> 127.0.0.1.
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

SERVER_DATA_DIR="${SERVER_DATA_DIR:-$HOME/.local/share/book-of-travels-lan-server}"

if [[ ! -f "$GAME_DIR/BepInEx/plugins/$PLUGIN_NAME.dll" ]]; then
  echo "Plugin not deployed; run scripts/install-bepinex.sh and scripts/deploy.sh first." >&2
  exit 1
fi
if ps -eo args | grep -q '[B]ookOfTravels.x86_64 .*--lan-server'; then
  echo "A LAN server is already running." >&2
  exit 1
fi

args=(-batchmode -logFile - --lan-server)
if [[ "${NOGRAPHICS:-1}" == "1" ]]; then
  args+=(-nographics)
else
  args+=(-screen-fullscreen 0 -screen-width 640 -screen-height 360)
fi

mkdir -p "$SERVER_DATA_DIR"
echo "Server data: $SERVER_DATA_DIR/unity3d/MightAndDelight/BookOfTravels"

cd "$GAME_DIR"
# SteamAppId stops Steamworks from relaunching the game through Steam.
export SteamAppId="$STEAM_APP_ID"
export XDG_CONFIG_HOME="$SERVER_DATA_DIR"

launcher=()
if [[ -n "${MEMORY_HIGH:-}" ]]; then
  # Soft RAM cap (cgroup memory.high): above it the kernel pushes the server's coldest memory into swap
  # (zram on Fedora, compressed ~3:1) instead of squeezing other programs, such as a game client on
  # the same machine. Most of the server's memory is world it rarely touches.
  echo "Soft memory cap: $MEMORY_HIGH"
  launcher=(systemd-run --user --scope --quiet --collect -p "MemoryHigh=$MEMORY_HIGH" --)
fi

"${launcher[@]}" ./run_bepinex.sh "./$GAME_EXE" "${args[@]}" "$@" &
game_pid=$!

# Turn Ctrl+C (and our own SIGTERM) into a single SIGTERM to the game, which quits cleanly and saves.
stop() {
  echo "Stopping server (saving players)..."
  kill -TERM "$game_pid" 2>/dev/null || true
}
trap stop INT TERM

# `wait` returns early when a trapped signal arrives; keep waiting until the game has really exited.
while kill -0 "$game_pid" 2>/dev/null; do
  wait "$game_pid" || true
done
echo "Server stopped."

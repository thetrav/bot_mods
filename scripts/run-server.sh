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
# Console: the server's own messages (loading, READY, joins and leaves, saves, status every 5 minutes,
# errors). Full logs: BepInEx/LanServer.log in the game folder, and the game engine's log in
# SERVER_DATA_DIR/engine.log (very noisy). The previous run's logs are kept as *.1.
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

ENGINE_LOG="$SERVER_DATA_DIR/engine.log"
SERVER_LOG="$GAME_DIR/BepInEx/LanServer.log"

args=(-batchmode -logFile "$ENGINE_LOG" --lan-server)
if [[ "${NOGRAPHICS:-1}" == "1" ]]; then
  args+=(-nographics)
else
  args+=(-screen-fullscreen 0 -screen-width 640 -screen-height 360)
fi

mkdir -p "$SERVER_DATA_DIR"
# Keep the previous run's logs as *.1. Moving the server log aside also lets the console tail below
# pick up the new one from its first line.
for log in "$ENGINE_LOG" "$SERVER_LOG"; do
  if [[ -f "$log" ]]; then mv -f "$log" "$log.1"; fi
done
echo "Server data: $SERVER_DATA_DIR/unity3d/MightAndDelight/BookOfTravels"
echo "Logs: $SERVER_LOG (server), $ENGINE_LOG (engine)"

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

# Show the plugin's lines from the server log on the console. tail waits for the game to create the log,
# and exits when the game does. Errors from the game itself stay in the logs.
tail -n0 -F --pid="$game_pid" "$SERVER_LOG" 2>/dev/null \
  | grep --line-buffered -E ':Book of Travels LAN Play\]|^\[Fatal' \
  | sed -u -E 's/^\[(Info|Message) *:Book of Travels LAN Play\] //; s/^\[(Warning|Error) *:Book of Travels LAN Play\] /\1: /' &
console_pid=$!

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
wait "$console_pid" 2>/dev/null || true
echo "Server stopped."

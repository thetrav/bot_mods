#!/usr/bin/env bash
# Installer shipped inside dist/lanplay-client.tar.gz (see scripts/package.sh).
# Run it as the user who plays the game:
#   ./install.sh [server-address]     install/update; optionally preset the server address
#   ./install.sh --remove             uninstall
# Set GAME_DIR to skip auto-detection.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
game_folder="Book of Travels"

find_game() {
  local steam vdf lib
  for steam in "$HOME/.local/share/Steam" "$HOME/.steam/steam" "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"; do
    vdf="$steam/steamapps/libraryfolders.vdf"
    [[ -f "$vdf" ]] || continue
    while read -r lib; do
      if [[ -x "$lib/steamapps/common/$game_folder/BookOfTravels.x86_64" ]]; then
        echo "$lib/steamapps/common/$game_folder"
        return 0
      fi
    done < <(sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"/\1/p' "$vdf")
  done
  return 1
}

GAME_DIR="${GAME_DIR:-$(find_game || true)}"
if [[ -z "$GAME_DIR" || ! -x "$GAME_DIR/BookOfTravels.x86_64" ]]; then
  echo "Couldn't find Book of Travels for user $(whoami). Set GAME_DIR=/path/to/Book of Travels" >&2
  exit 1
fi

if [[ "${1:-}" == "--remove" ]]; then
  rm -rf "$GAME_DIR/BepInEx" "$GAME_DIR/libdoorstop.so" "$GAME_DIR/run_bepinex.sh" "$GAME_DIR/.doorstop_version"
  echo "Removed LAN Play and BepInEx from $GAME_DIR. Clear the Steam launch options too."
  exit 0
fi

cp -r "$here/payload/." "$GAME_DIR/"
mkdir -p "$GAME_DIR/BepInEx/config"

cfg="$GAME_DIR/BepInEx/config/bookoftravels.lanplay.cfg"
if [[ -n "${1:-}" ]]; then
  if [[ -f "$cfg" ]]; then
    sed -i "s/^ServerAddress = .*/ServerAddress = $1/" "$cfg"
  else
    # BepInEx fills in the remaining settings (with comments) on first launch.
    printf '[Client]\n\nServerAddress = %s\n' "$1" > "$cfg"
  fi
fi

echo "Installed LAN Play into: $GAME_DIR"
echo "In Steam: Book of Travels > Properties > Launch Options:  ./run_bepinex.sh %command%"

#!/usr/bin/env bash
# Installs BepInEx 5 (Linux) into the game folder. Re-running is safe.
#   scripts/install-bepinex.sh            install
#   scripts/install-bepinex.sh --remove   remove BepInEx and all plugins/config from the game folder
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

if [[ "${1:-}" == "--remove" ]]; then
  rm -rf "$GAME_DIR/BepInEx" "$GAME_DIR/libdoorstop.so" "$GAME_DIR/run_bepinex.sh" \
         "$GAME_DIR/.doorstop_version" "$GAME_DIR/changelog.txt"
  echo "Removed BepInEx from $GAME_DIR"
  echo "Remember to clear the game's Steam launch options if you set them."
  exit 0
fi

fetch_bepinex

cp -r "$BEPINEX_CACHE/BepInEx" "$GAME_DIR/"
cp "$BEPINEX_CACHE/libdoorstop.so" "$BEPINEX_CACHE/.doorstop_version" "$GAME_DIR/"
# Point the launcher script at the game binary so it also works without arguments.
sed "s/^executable_name=\"\"/executable_name=\"$GAME_EXE\"/" "$BEPINEX_CACHE/run_bepinex.sh" > "$GAME_DIR/run_bepinex.sh"
chmod +x "$GAME_DIR/run_bepinex.sh"
mkdir -p "$GAME_DIR/BepInEx/plugins" "$GAME_DIR/BepInEx/config"

echo "BepInEx $BEPINEX_VERSION installed into $GAME_DIR"
echo
echo "To load mods when playing through Steam, set the game's launch options to:"
echo "    ./run_bepinex.sh %command%"

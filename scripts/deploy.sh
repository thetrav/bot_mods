#!/usr/bin/env bash
# Builds the plugin and copies it into the game's BepInEx/plugins folder.
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

if [[ ! -d "$GAME_DIR/BepInEx/core" ]]; then
  echo "BepInEx isn't installed in the game yet; run scripts/install-bepinex.sh first." >&2
  exit 1
fi
fetch_bepinex

dotnet build "$REPO_DIR/src/LanPlay" -c Release -nologo -v quiet -p:GameDir="$GAME_DIR"

mkdir -p "$GAME_DIR/BepInEx/plugins"
cp "$REPO_DIR/src/LanPlay/bin/Release/netstandard2.1/$PLUGIN_NAME.dll" "$GAME_DIR/BepInEx/plugins/"
echo "Deployed $PLUGIN_NAME.dll to $GAME_DIR/BepInEx/plugins/"

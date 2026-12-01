#!/usr/bin/env bash
# Builds a self-contained client bundle (BepInEx + plugin + installer) for installing on other machines
# that don't have this repo or the .NET SDK:
#   scripts/package.sh                  -> dist/lanplay-client.tar.gz
# On the target machine, as the user who plays:
#   tar -xzf lanplay-client.tar.gz -C /tmp && /tmp/lanplay/install.sh [server-address]
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

fetch_bepinex
dotnet build "$REPO_DIR/src/LanPlay" -c Release -nologo -v quiet -p:GameDir="$GAME_DIR"

stage="$REPO_DIR/dist/lanplay"
rm -rf "$stage"
mkdir -p "$stage/payload/BepInEx/plugins"

cp -r "$BEPINEX_CACHE/BepInEx/core" "$stage/payload/BepInEx/"
cp "$BEPINEX_CACHE/libdoorstop.so" "$BEPINEX_CACHE/.doorstop_version" "$stage/payload/"
sed "s/^executable_name=\"\"/executable_name=\"$GAME_EXE\"/" "$BEPINEX_CACHE/run_bepinex.sh" > "$stage/payload/run_bepinex.sh"
chmod +x "$stage/payload/run_bepinex.sh"
cp "$REPO_DIR/src/LanPlay/bin/Release/netstandard2.1/$PLUGIN_NAME.dll" "$stage/payload/BepInEx/plugins/"
cp "$REPO_DIR/scripts/bundle-install.sh" "$stage/install.sh"
chmod +x "$stage/install.sh"

tar -czf "$REPO_DIR/dist/lanplay-client.tar.gz" -C "$REPO_DIR/dist" lanplay
echo "Built $REPO_DIR/dist/lanplay-client.tar.gz"

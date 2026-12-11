#!/usr/bin/env bash
# Builds the files to attach to a GitHub release, in dist/release/:
#   LanPlay-<version>-windows.zip     unzip into the game folder: BepInEx (Windows), the plugin and the
#                                     server scripts. Players then start the game from Steam as usual.
#   LanPlay-<version>-linux.tar.gz    the Linux client bundle from scripts/package.sh (with install.sh)
#
#   scripts/release.sh
# The version comes from Plugin.Version in src/LanPlay/Plugin.cs.
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

out="$REPO_DIR/dist/release"
rm -rf "$out"
mkdir -p "$out"

# Linux bundle (also builds the plugin in Release).
"$REPO_DIR/scripts/package.sh"
cp "$REPO_DIR/dist/lanplay-client.tar.gz" "$out/LanPlay-$PLUGIN_VERSION-linux.tar.gz"

# Windows: the same plugin DLL, with the Windows BepInEx loader.
fetch_bepinex_windows
stage="$REPO_DIR/dist/windows"
rm -rf "$stage"
mkdir -p "$stage/BepInEx/plugins"
cp -r "$BEPINEX_WIN_CACHE/BepInEx/core" "$stage/BepInEx/"
cp "$BEPINEX_WIN_CACHE/winhttp.dll" "$BEPINEX_WIN_CACHE/doorstop_config.ini" "$BEPINEX_WIN_CACHE/.doorstop_version" "$stage/"
cp "$REPO_DIR/src/LanPlay/bin/Release/netstandard2.1/$PLUGIN_NAME.dll" "$stage/BepInEx/plugins/"
for f in "$REPO_DIR"/windows/*.bat "$REPO_DIR"/windows/*.ps1; do
  copy_crlf "$f" "$stage/$(basename "$f")"
done
copy_crlf "$REPO_DIR/windows/README.txt" "$stage/LanPlay-README.txt"

(cd "$stage" && zip -qrX "$out/LanPlay-$PLUGIN_VERSION-windows.zip" .)

echo
echo "Release files for v$PLUGIN_VERSION:"
ls -l "$out"
unzip -l "$out/LanPlay-$PLUGIN_VERSION-windows.zip" | grep -v 'BepInEx/core/'

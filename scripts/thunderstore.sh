#!/usr/bin/env bash
# Builds the Thunderstore package: dist/<PACKAGE_NAME>-<version>.zip, ready to upload at
# https://thunderstore.io/c/book-of-travels/create/
#   scripts/thunderstore.sh
# The version comes from Plugin.Version in src/LanPlay/Plugin.cs; bump it there (and add a
# thunderstore/CHANGELOG.md entry) for each upload. Thunderstore rejects re-used versions.
#
# The package holds only the plugin and the Windows server scripts. BepInEx comes from the
# BepInExPack dependency, which the mod manager installs alongside it.
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

PACKAGE_NAME="LanPlay"
DESCRIPTION="Run your own Book of Travels server now the official ones are gone. Host a dedicated server (Windows or Linux) and join it from the main menu with F8."
WEBSITE_URL="https://github.com/thetrav/bot_mods"
DEPENDENCIES='["BepInEx-BepInExPack-5.4.2305"]'

version="$(sed -n 's/.*public const string Version = "\([0-9.]*\)".*/\1/p' "$REPO_DIR/src/LanPlay/Plugin.cs")"
if [[ ! "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "Couldn't read a Major.Minor.Patch version from Plugin.cs (got '$version')." >&2
  exit 1
fi
if (( ${#DESCRIPTION} > 250 )); then
  echo "Description is ${#DESCRIPTION} characters; Thunderstore allows 250." >&2
  exit 1
fi
if ! grep -q "^## $version\$" "$REPO_DIR/thunderstore/CHANGELOG.md"; then
  echo "thunderstore/CHANGELOG.md has no '## $version' entry." >&2
  exit 1
fi
if ! file "$REPO_DIR/thunderstore/icon.png" | grep -q 'PNG image data, 256 x 256'; then
  echo "thunderstore/icon.png must be a 256x256 PNG." >&2
  exit 1
fi

fetch_bepinex
dotnet build "$REPO_DIR/src/LanPlay" -c Release -nologo -v quiet -p:GameDir="$GAME_DIR"

stage="$REPO_DIR/dist/thunderstore"
zip_path="$REPO_DIR/dist/${PACKAGE_NAME}-${version}.zip"
rm -rf "$stage" "$zip_path"
mkdir -p "$stage/plugins"

cat > "$stage/manifest.json" <<JSON
{
  "name": "$PACKAGE_NAME",
  "version_number": "$version",
  "website_url": "$WEBSITE_URL",
  "description": "$DESCRIPTION",
  "dependencies": $DEPENDENCIES
}
JSON
cp "$REPO_DIR/thunderstore/README.md" "$REPO_DIR/thunderstore/CHANGELOG.md" "$REPO_DIR/thunderstore/icon.png" "$stage/"

# Mod managers install everything under plugins/ into BepInEx/plugins/<team>-<name>/.
cp "$REPO_DIR/src/LanPlay/bin/Release/netstandard2.1/$PLUGIN_NAME.dll" "$stage/plugins/"
# Windows scripts get CRLF line endings: cmd.exe misreads labels and blocks in LF-only .bat files.
for f in "$REPO_DIR"/windows/*.bat "$REPO_DIR"/windows/*.ps1; do
  sed 's/\r*$/\r/' "$f" > "$stage/plugins/$(basename "$f")"
done

# Files at the zip root, not inside a folder. -X: no Unix extra fields.
(cd "$stage" && zip -qrX "$zip_path" .)
echo "Built $zip_path"
unzip -l "$zip_path"

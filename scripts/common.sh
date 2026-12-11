# Shared settings for the scripts in this folder. Source it, don't run it.
set -euo pipefail

REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
GAME_DIR="${GAME_DIR:-$HOME/.local/share/Steam/steamapps/common/Book of Travels}"
GAME_EXE="BookOfTravels.x86_64"
STEAM_APP_ID=1152340

BEPINEX_VERSION="5.4.23.6"
BEPINEX_ZIP="BepInEx_linux_x64_${BEPINEX_VERSION}.zip"
BEPINEX_URL="https://github.com/BepInEx/BepInEx/releases/download/v${BEPINEX_VERSION}/${BEPINEX_ZIP}"
BEPINEX_SHA256="f8ac87a97fb1ef85451c04ace1fddb7dd7eb0b079c179b989d6bc462c98bd365"
BEPINEX_CACHE="$REPO_DIR/.cache/BepInEx_${BEPINEX_VERSION}"

# Windows build of the same BepInEx, bundled into the Windows release zip (scripts/release.sh).
BEPINEX_WIN_ZIP="BepInEx_win_x64_${BEPINEX_VERSION}.zip"
BEPINEX_WIN_URL="https://github.com/BepInEx/BepInEx/releases/download/v${BEPINEX_VERSION}/${BEPINEX_WIN_ZIP}"
BEPINEX_WIN_SHA256="6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755"
BEPINEX_WIN_CACHE="$REPO_DIR/.cache/BepInEx_win_${BEPINEX_VERSION}"

PLUGIN_NAME="BookOfTravels.LanPlay"
PLUGIN_VERSION="$(sed -n 's/.*public const string Version = "\([0-9.]*\)".*/\1/p' "$REPO_DIR/src/LanPlay/Plugin.cs")"

if [[ ! -x "$GAME_DIR/$GAME_EXE" ]]; then
  echo "Game not found at: $GAME_DIR" >&2
  echo "Set GAME_DIR=/path/to/Book of Travels" >&2
  exit 1
fi

fetch_bepinex() {
  if [[ -f "$BEPINEX_CACHE/BepInEx/core/BepInEx.dll" ]]; then
    return
  fi
  mkdir -p "$REPO_DIR/.cache"
  echo "Downloading BepInEx $BEPINEX_VERSION..."
  curl -fsSL -o "$REPO_DIR/.cache/$BEPINEX_ZIP" "$BEPINEX_URL"
  echo "$BEPINEX_SHA256  $REPO_DIR/.cache/$BEPINEX_ZIP" | sha256sum -c --quiet
  mkdir -p "$BEPINEX_CACHE"
  unzip -qo "$REPO_DIR/.cache/$BEPINEX_ZIP" -d "$BEPINEX_CACHE"
}

fetch_bepinex_windows() {
  if [[ -f "$BEPINEX_WIN_CACHE/BepInEx/core/BepInEx.dll" ]]; then
    return
  fi
  mkdir -p "$REPO_DIR/.cache"
  echo "Downloading BepInEx $BEPINEX_VERSION (Windows)..."
  curl -fsSL -o "$REPO_DIR/.cache/$BEPINEX_WIN_ZIP" "$BEPINEX_WIN_URL"
  echo "$BEPINEX_WIN_SHA256  $REPO_DIR/.cache/$BEPINEX_WIN_ZIP" | sha256sum -c --quiet
  mkdir -p "$BEPINEX_WIN_CACHE"
  unzip -qo "$REPO_DIR/.cache/$BEPINEX_WIN_ZIP" -d "$BEPINEX_WIN_CACHE"
}

# Copies a text file with CRLF line endings: cmd.exe misreads labels and blocks in LF-only .bat files.
copy_crlf() {
  sed 's/\r*$/\r/' "$1" > "$2"
}

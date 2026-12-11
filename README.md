# Book of Travels mods

Mods for [Book of Travels](https://store.steampowered.com/app/1152340/Book_of_Travels/) now that the
official servers are gone (shut down 31 July 2026; the developer, Might and Delight, has said modding,
including self-hosted servers, is allowed).

## LAN Play (`src/LanPlay`)

Run your own dedicated server and have other copies of the game on your network join it.

### How it works

The shipped game still contains its full server: offline single-player mode is the game hosting a
server for itself. The game also has an older "local" mode, used in development, in which the server
stores everything in a SQLite file and clients log in with a plain name and password, with no master
server and no Steam check. The menus that used it are hidden and the client address is hard-coded to
`127.0.0.1`.

This plugin:

- **Server:** with `--lan-server`, waits for the game to boot, switches it into local mode and calls the
  game's own `StartServer()` on a TCP port (default **7777**). It runs headless (`-batchmode -nographics`).
- **Client:** adds an **F8** window on the main menu where you enter the server address and an account
  name and password, then connects using the game's local login path.

Accounts are created automatically the first time a name logs in. Characters and the world are saved
on the **server** machine, in a game profile of their own:
`~/.local/share/book-of-travels-lan-server/unity3d/MightAndDelight/BookOfTravels/data.sav`. Override the
folder with `SERVER_DATA_DIR`. The server never touches the normal single-player profile in
`~/.config/unity3d/MightAndDelight/BookOfTravels`.

### Setup (Linux, native Steam build)

Requirements: the .NET 8 SDK (`dotnet`), `curl`, `unzip`.

```sh
scripts/install-bepinex.sh   # puts BepInEx 5 into the game folder
scripts/deploy.sh            # builds the plugin and copies it into BepInEx/plugins
```

If the game isn't in the default Steam library, set `GAME_DIR=/path/to/Book of Travels` for the
scripts, and `-p:GameDir=...` (or a `Directory.Build.user.props`) for a plain `dotnet build`.

**Run a server:**

```sh
scripts/run-server.sh                    # headless, port from config (7777)
scripts/run-server.sh --lan-port=7800    # other port
NOGRAPHICS=0 scripts/run-server.sh       # small window instead of headless, for debugging
scripts/stop-server.sh                   # stop a server running elsewhere (or press Ctrl+C in its terminal)
```

Stopping the server with Ctrl+C or `stop-server.sh` saves every player first. The game also saves on
its own every 60 seconds. A hard kill (`kill -9`, power loss) loses at most that minute.

Allow the port through the server's firewall, for example
`sudo firewall-cmd --add-port=7777/tcp` (add `--permanent` to keep it).

**Join from a client:** set the game's Steam launch options to `./run_bepinex.sh %command%`, start the
game, press **F8** on the main menu, then enter the server's LAN IP, a name and a password.

**Playing on the server machine:** the server doesn't register with Steam, so Steam won't think the
game is already running. Launch the game from Steam as usual and join `127.0.0.1` with F8.

The server holds the whole world in memory, about **8 GB**. If you also play on the server machine,
start it with a soft memory cap:

```sh
MEMORY_HIGH=4G scripts/run-server.sh
```

Above the cap, Linux moves the server's least-used memory (mostly areas nobody is in) into swap. On
Fedora that is zram, compressed RAM at about 3:1. The game client then keeps the real RAM. In testing,
a 4G cap left an idle server at the same ~30 fps as uncapped, with world setup about 10 s slower.
This needs swap (or zram) to be enabled.

Why not shrink the server itself? See *Server memory* below.

The world takes 2–3 minutes to load. The console says `Server is listening` first, then
`READY for players` with the addresses to type into F8. Players who connect before that wait at the
login screen. The console then shows joins, leaves, saves, a status line every 5 minutes and plugin
errors.

Settings live in `BepInEx/config/bookoftravels.lanplay.cfg` in the game folder. Full logs:
`BepInEx/LanServer.log` in the game folder (plugin and BepInEx), and the game engine's own log in
`~/.local/share/book-of-travels-lan-server/engine.log`. The previous run's logs are kept as `*.1`.

**Uninstall:** run `scripts/install-bepinex.sh --remove` and clear the Steam launch options.

### Releases

```sh
scripts/release.sh           # -> dist/release/LanPlay-<version>-windows.zip and -linux.tar.gz
```

Attach both files to a GitHub release tagged `v<version>`. The Windows zip is a manual install: unzip
it into the game folder and it adds BepInEx (Windows x64), the plugin, the server scripts and
`LanPlay-README.txt`. Players then start the game from Steam as usual, and hosts double-click
`start-server.bat`. The Linux tarball is the client bundle from `scripts/package.sh`.

### Windows and Thunderstore

The plugin is a single platform-neutral DLL, so Windows players use the same build. Only the BepInEx
loader differs, and on Thunderstore that comes from the `BepInEx-BepInExPack` dependency, which the mod
manager installs.

```sh
scripts/thunderstore.sh      # -> dist/LanPlay-<version>.zip, upload at thunderstore.io/c/book-of-travels
```

The package's version is `Plugin.Version` in `src/LanPlay/Plugin.cs`. Bump it and add a
`thunderstore/CHANGELOG.md` entry before each upload. The package's own README and icon are in
`thunderstore/`.

Windows hosting uses `windows/start-server.bat` and `windows/stop-server.bat`, which run
`lanplay-server.ps1`. The package puts them in `BepInEx\plugins\<team>-LanPlay\`. The script finds the
game through Steam and BepInEx from the mod manager profile it sits in, or from the game folder for a
manual install. It starts the game headless with the server's save in
`%LOCALAPPDATA%\BookOfTravelsLanServer` (`--lan-data-dir`) and shows the server's console lines.

Windows can't move the game's profile folder per process the way `XDG_CONFIG_HOME` does on Linux, so
`--lan-data-dir` points the game's save database (`Database.path`) somewhere else instead. Windows also
has no SIGTERM for a windowless process, so a clean stop works by creating a `stop-server` file in the
data folder (in `BepInEx/` when no data folder is set). The plugin checks for it every second and quits,
saving everyone first. This works on Linux too.

### Server memory

Measured with `scripts/run-server.sh --lan-memory-report`, which logs memory per scene and a breakdown
by asset type:

- `Essentials` (managers, UI, prefab libraries) takes 1.4 GB. The 50 level scenes add 4 GB. Spawning the
  world's NPCs, props and events adds another 2 GB.
- It is mostly the world's ~850k GameObjects and 1.8M components, not graphics. With no GPU, Unity keeps
  little texture data.
- Things that were tried and rejected:
  - Unloading textures and audio frees only ~0.3 GB, and it breaks NPC spawning, because
    `CharacterForm.AlphaTextureCheck` reads clothing textures.
  - Destroying renderers frees ~0.6 GB, and `CloudManager` then throws every frame.
  - Unity's allocator doesn't return freed memory to the OS, so freeing after load doesn't shrink the
    process at all.

### Status

Early. The headless server boots and listens. Joining and actually playing together still needs
testing, and the game's offline mode has many "single player host" code paths that may misbehave with
several players.

Note: the password is stored in plain text and the connection is not encrypted. Use this on a LAN, or
over a VPN (Tailscale, WireGuard), not as an open internet server.

## Repo rules

- Never commit game code or assets. `.gitignore` blocks `*.dll` and `decomp/`. Decompile into a folder
  outside the repo when investigating.
- Game and BepInEx assemblies are referenced from the install at build time, never copied.

## License

The code in this repo is under the [MIT License](LICENSE). It contains no game code or assets: you need
your own copy of Book of Travels to build or use it. Book of Travels is the property of Might and Delight;
this project is unofficial and not affiliated with them.

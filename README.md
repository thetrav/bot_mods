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
game is already running. Launch the game from Steam as usual and join `127.0.0.1` with F8. Mind the
memory: the server alone uses about 8 GB of RAM.

Settings live in `BepInEx/config/bookoftravels.lanplay.cfg` in the game folder. The server writes its
own log to `BepInEx/LanServer.log`.

**Uninstall:** run `scripts/install-bepinex.sh --remove` and clear the Steam launch options.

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

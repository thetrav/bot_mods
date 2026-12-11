# LAN Play: your own Book of Travels server

The official servers closed on 31 July 2026. This mod lets you run your own dedicated server and play
together again: at home on your LAN, or with friends over a VPN such as Tailscale or ZeroTier.

The game already contains its own server, which offline single-player mode uses. This mod starts that
server as a standalone, headless program and adds a **Connect** window to the main menu so other
copies of the game can join it.

Every player needs their own copy of Book of Travels with this mod installed.

## Joining a server (everyone)

1. Install this mod with r2modman or the Thunderstore Mod Manager. BepInEx is installed with it.
2. Start the game from the mod manager (**Start modded**).
3. On the main menu, press **F8**. Type the server's address, an account name and a password, then
   press Enter.

Accounts are created the first time a name logs in. Use the same name and password next time to get
your characters back. Characters are stored on the server, not on your PC.

## Hosting a server on Windows

The server needs about **8 GB of RAM**. You can host and play on the same PC if it has 16 GB or more.

1. Install the mod and start the game modded once, then quit. This sets BepInEx up in the game folder.
2. In the mod manager, open **Settings → Browse profile folder**. Go to
   `BepInEx\plugins\<this package's folder>` and run **`start-server.bat`**.
3. Wait for `READY for players`. The world takes 2–3 minutes to load. The console then lists the
   addresses to type into F8, for example `192.168.1.20`. If you're playing on the same PC, use
   `127.0.0.1`.
4. If Windows asks whether to let `BookOfTravels.exe` through the firewall, allow **Private networks**.

To stop the server, press **Ctrl+C** or **Q** in its window, or run `stop-server.bat`. Every player is
saved first. The game also saves every 60 seconds by itself.

To change settings, open `start-server.bat` in Notepad. You can set the game folder, the save folder
and debug options there. To use a different port, add it when you start the server:
`start-server.bat --lan-port=7800`. Players then type `address:7800`.

The world and characters are saved in `%LOCALAPPDATA%\BookOfTravelsLanServer`. Back that folder up to
keep your world. The server never touches your own single-player save.

Logs:
- `BepInEx\LanServer.log` in the profile folder (server)
- `engine.log` in the save folder (game engine)

## Hosting on Linux

Use the scripts in the [source repository](https://github.com/thetrav/bot_mods). They include a soft
memory cap, so you can play on the same machine as the server.

## Settings

The settings file is `BepInEx\config\bookoftravels.lanplay.cfg`. It holds the port, the maximum number
of players, and the default address, name and key for the F8 window.

## Notes

- This is early and has had little testing. Hosting on Windows in particular is new.
- Passwords are stored in plain text, and the connection isn't encrypted. Don't reuse a real password,
  and don't expose the server directly to the internet; use a VPN instead.
- This is an unofficial fan project, not affiliated with Might and Delight. They have said modding,
  including self-hosted servers, is allowed.

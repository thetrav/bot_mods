Book of Travels LAN Play - Windows
==================================

Run your own Book of Travels server and play together on your LAN, or over a VPN such as Tailscale.
Every player needs their own copy of the game with this mod installed.

Source, Linux version and help: https://github.com/thetrav/bot_mods


INSTALL (everyone)
------------------
1. In Steam, right-click Book of Travels > Manage > Browse local files. This opens the game folder,
   the one that contains BookOfTravels.exe.
2. Copy everything from this zip into that folder: winhttp.dll, doorstop_config.ini,
   .doorstop_version, the BepInEx folder and the .bat/.ps1 files.

Don't install this if you already use a mod manager (r2modman / Thunderstore Mod Manager) for this
game. Use one or the other.


JOIN A SERVER
-------------
1. Start the game from Steam as usual.
2. On the main menu, press F8.
3. Type the server's address, an account name and a password, then press Enter.

Accounts are created the first time a name logs in. Use the same name and password next time to get
your characters back. Characters are stored on the server.


HOST A SERVER
-------------
The server needs about 8 GB of RAM. You can host and play on the same PC if it has 16 GB or more.

1. Double-click start-server.bat in the game folder. If Windows warns about running a downloaded file,
   choose Run.
2. Wait for "READY for players". The world takes 2-3 minutes to load. The console then lists the
   addresses players should type into F8. On the same PC, use 127.0.0.1.
3. If Windows asks whether to let BookOfTravels.exe through the firewall, allow Private networks.

To stop the server, press Ctrl+C or Q in its window, or double-click stop-server.bat. Every player is
saved first.

The world and characters are saved in %LOCALAPPDATA%\BookOfTravelsLanServer. Back that folder up to
keep your world. Settings are explained at the top of start-server.bat (open it in Notepad).


UNINSTALL
---------
Delete winhttp.dll from the game folder. The game then starts without mods. To remove everything,
also delete doorstop_config.ini, .doorstop_version, the BepInEx folder and the .bat/.ps1/README files.


NOTES
-----
- This is early and has had little testing.
- Passwords are stored in plain text, and the connection isn't encrypted. Don't reuse a real password,
  and don't expose the server directly to the internet; use a VPN instead.
- Includes BepInEx (https://github.com/BepInEx/BepInEx), LGPL-2.1.
- Unofficial fan project, not affiliated with Might and Delight.

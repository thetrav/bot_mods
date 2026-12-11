@echo off
rem Book of Travels LAN Play: starts a headless dedicated server on this PC.
rem Stop it with Ctrl+C or Q in this window, or by running stop-server.bat. Both save every player first.
rem
rem Optional settings: remove "rem " at the start of a line to use it.
rem   Game folder, if it isn't found automatically:
rem set "GAME_DIR=D:\SteamLibrary\steamapps\common\Book of Travels"
rem   Where the server keeps its world and characters (default: %LOCALAPPDATA%\BookOfTravelsLanServer):
rem set "SERVER_DATA_DIR=D:\BookOfTravelsServer"
rem   Show a small game window instead of running headless (for debugging):
rem set "NOGRAPHICS=0"
rem
rem Extra arguments go to the game, for example:  start-server.bat --lan-port=7800 --lan-max-players=4

set "LANPLAY_ACTION=start"
set "LANPLAY_ARGS=%*"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0lanplay-server.ps1"
echo.
pause

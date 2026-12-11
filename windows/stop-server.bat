@echo off
rem Book of Travels LAN Play: stops a running server cleanly (every player is saved first).
rem If you set SERVER_DATA_DIR in start-server.bat, set the same folder here.
rem set "SERVER_DATA_DIR=D:\BookOfTravelsServer"

set "LANPLAY_ACTION=stop"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0lanplay-server.ps1"
echo.
pause

# Book of Travels LAN Play: dedicated server launcher for Windows.
# Run it through start-server.bat or stop-server.bat, which set these environment variables:
#   LANPLAY_ACTION   start | stop
#   LANPLAY_ARGS     extra arguments for the game (e.g. --lan-port=7800)
#   GAME_DIR         game folder (default: found through Steam)
#   SERVER_DATA_DIR  server's world and characters (default: %LOCALAPPDATA%\BookOfTravelsLanServer)
#   NOGRAPHICS       0 = show a small window instead of running headless
#
# Works with both installs:
#   - mod manager (r2modman / Thunderstore Mod Manager): this script sits in
#     <profile>\BepInEx\plugins\<package>\, and BepInEx is loaded from that profile;
#   - manual: BepInEx extracted into the game folder.

$ErrorActionPreference = 'Stop'
$Exe = 'BookOfTravels.exe'
$PluginDll = 'BookOfTravels.LanPlay.dll'
$SteamAppId = '1152340'

$DataDir = if ($env:SERVER_DATA_DIR) { $env:SERVER_DATA_DIR } else { Join-Path $env:LOCALAPPDATA 'BookOfTravelsLanServer' }
$DataDir = $DataDir.TrimEnd('\')
$StopFile = Join-Path $DataDir 'stop-server'

function Fail([string]$Message) {
    Write-Host $Message -ForegroundColor Red
    exit 1
}

function Find-ServerProcess {
    Get-CimInstance Win32_Process -Filter "Name = '$Exe'" |
        Where-Object { $_.CommandLine -like '*--lan-server*' } |
        Select-Object -First 1
}

# Creates the stop file the plugin polls for, then waits for the game to save and exit.
function Request-Stop([int]$ProcessId) {
    New-Item -ItemType Directory -Force -Path $DataDir | Out-Null
    Set-Content -Path $StopFile -Value 'stop'
    Write-Host 'Stopping server (saving players)...'
    for ($i = 0; $i -lt 60; $i++) {
        if (-not (Get-Process -Id $ProcessId -ErrorAction SilentlyContinue)) { return $true }
        Start-Sleep -Seconds 1
    }
    return $false
}

if ($env:LANPLAY_ACTION -eq 'stop') {
    $server = Find-ServerProcess
    if (-not $server) { Write-Host 'No LAN server running.'; exit 0 }
    if (Request-Stop $server.ProcessId) { Write-Host 'Server stopped.'; exit 0 }
    Fail "Server still running after 60 s. Check the server log; force it with: taskkill /F /PID $($server.ProcessId)"
}

# ---- Find the game ----

function Find-Game {
    if ($env:GAME_DIR) { return $env:GAME_DIR }
    if (Test-Path (Join-Path $PSScriptRoot $Exe)) { return $PSScriptRoot }

    $libraries = @()
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $libraries += $steam
        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path $vdf) {
            $libraries += Select-String -Path $vdf -Pattern '^\s*"path"\s*"(.*)"' |
                ForEach-Object { $_.Matches[0].Groups[1].Value -replace '\\\\', '\' }
        }
    }
    $libraries += Join-Path ${env:ProgramFiles(x86)} 'Steam'
    foreach ($library in $libraries) {
        $dir = Join-Path $library 'steamapps\common\Book of Travels'
        if (Test-Path (Join-Path $dir $Exe)) { return $dir }
    }
    return $null
}

$GameDir = Find-Game
if (-not $GameDir -or -not (Test-Path (Join-Path $GameDir $Exe))) {
    Fail 'Could not find Book of Travels. Open start-server.bat in Notepad and set GAME_DIR to the game folder.'
}

# ---- Find BepInEx: the mod manager profile this script is in, or the game folder ----

$BepInExRoot = $null
$dir = $PSScriptRoot
for ($i = 0; $i -lt 4 -and $dir; $i++) {
    if (Test-Path (Join-Path $dir 'core\BepInEx.Preloader.dll')) { $BepInExRoot = $dir; break }
    $dir = Split-Path $dir -Parent
}
if (-not $BepInExRoot -and (Test-Path (Join-Path $GameDir 'BepInEx\core\BepInEx.Preloader.dll'))) {
    $BepInExRoot = Join-Path $GameDir 'BepInEx'
}
if (-not $BepInExRoot) {
    Fail 'Could not find BepInEx. Install the mod with a mod manager (it installs BepInExPack too), or extract BepInEx into the game folder.'
}
if (-not (Get-ChildItem -Path (Join-Path $BepInExRoot 'plugins') -Filter $PluginDll -Recurse -ErrorAction SilentlyContinue)) {
    Fail "$PluginDll is not in $BepInExRoot\plugins. Is the LAN Play mod installed in this profile?"
}

# BepInEx hooks into the game through winhttp.dll in the game folder. A mod manager copies it there
# when you first launch the game modded; copy it ourselves if that hasn't happened yet.
$proxy = Join-Path $GameDir 'winhttp.dll'
if (-not (Test-Path $proxy)) {
    $profileProxy = Join-Path (Split-Path $BepInExRoot -Parent) 'winhttp.dll'
    if (-not (Test-Path $profileProxy)) {
        Fail 'BepInEx''s winhttp.dll is missing from the game folder. Launch the game modded once from your mod manager, then try again.'
    }
    Write-Host "Copying BepInEx's winhttp.dll into the game folder."
    Copy-Item $profileProxy $proxy
}

if (Find-ServerProcess) { Fail 'A LAN server is already running. Stop it with stop-server.bat.' }

# ---- Start ----

New-Item -ItemType Directory -Force -Path $DataDir | Out-Null
Remove-Item $StopFile -ErrorAction SilentlyContinue
$EngineLog = Join-Path $DataDir 'engine.log'
$ServerLog = Join-Path $BepInExRoot 'LanServer.log'
# Keep the previous run's logs as *.1.
foreach ($log in $EngineLog, $ServerLog) {
    if (Test-Path $log) { Move-Item -Force $log "$log.1" }
}

function Quote([string]$Arg) { if ($Arg -match '[\s"]') { '"' + $Arg.TrimEnd('\') + '"' } else { $Arg } }

$gameArgs = @('-batchmode', '-logFile', (Quote $EngineLog), '--lan-server', (Quote "--lan-data-dir=$DataDir"),
              '--doorstop-enabled', 'true', '--doorstop-target-assembly', (Quote (Join-Path $BepInExRoot 'core\BepInEx.Preloader.dll')))
if ($env:NOGRAPHICS -eq '0') {
    $gameArgs += '-screen-fullscreen', '0', '-screen-width', '640', '-screen-height', '360'
} else {
    $gameArgs += '-nographics'
}
if ($env:LANPLAY_ARGS) { $gameArgs += ($env:LANPLAY_ARGS -split '\s+' | Where-Object { $_ }) }

Write-Host "Game:        $GameDir"
Write-Host "Server data: $DataDir"
Write-Host "Logs:        $ServerLog (server), $EngineLog (engine)"
Write-Host 'If Windows asks whether to let BookOfTravels.exe through the firewall, allow Private networks.'
Write-Host 'Stop with Ctrl+C or Q in this window, or run stop-server.bat. Closing the window leaves the server running.'
Write-Host ''

# Stops Steamworks from relaunching the game through Steam.
$env:SteamAppId = $SteamAppId
$game = Start-Process -FilePath (Join-Path $GameDir $Exe) -WorkingDirectory $GameDir `
    -ArgumentList ($gameArgs -join ' ') -PassThru

# ---- Console: show the plugin's lines from the server log until the game exits ----

$prefix = ':Book of Travels LAN Play\]'
$position = 0
$partial = ''
$stopRequested = $false
try { [Console]::TreatControlCAsInput = $true } catch { }

function Show-NewLogLines {
    if (-not (Test-Path $ServerLog)) { return }
    $stream = [System.IO.File]::Open($ServerLog, 'Open', 'Read', 'ReadWrite, Delete')
    try {
        if ($stream.Length -lt $script:position) { $script:position = 0 }
        $null = $stream.Seek($script:position, 'Begin')
        $text = (New-Object System.IO.StreamReader($stream)).ReadToEnd()
        $script:position = $stream.Length
    } finally { $stream.Dispose() }
    $lines = ($script:partial + $text) -split "`r?`n"
    $script:partial = $lines[-1]
    if ($lines.Count -lt 2) { return }
    foreach ($line in $lines[0..($lines.Count - 2)]) {
        if ($line -match "^\[(Info|Message) *$prefix (.*)") { Write-Host $Matches[2] }
        elseif ($line -match "^\[(Warning|Error) *$prefix (.*)") { Write-Host "$($Matches[1]): $($Matches[2])" -ForegroundColor Yellow }
        elseif ($line -match '^\[Fatal') { Write-Host $line -ForegroundColor Red }
    }
}

while (-not $game.HasExited) {
    try { Show-NewLogLines } catch { }
    try {
        while ([Console]::KeyAvailable) {
            $key = [Console]::ReadKey($true)
            $ctrlC = $key.Key -eq 'C' -and ($key.Modifiers -band [ConsoleModifiers]::Control)
            if (($ctrlC -or $key.Key -eq 'Q') -and -not $stopRequested) {
                $stopRequested = $true
                New-Item -ItemType Directory -Force -Path $DataDir | Out-Null
                Set-Content -Path $StopFile -Value 'stop'
                Write-Host 'Stopping server (saving players)...'
            }
        }
    } catch { }
    Start-Sleep -Milliseconds 500
}
try { Show-NewLogLines } catch { }
Remove-Item $StopFile -ErrorAction SilentlyContinue
Write-Host 'Server stopped.'

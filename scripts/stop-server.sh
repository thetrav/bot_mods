#!/usr/bin/env bash
# Stops a running LAN server cleanly: the game quits, saving every player first.
set -euo pipefail

pid="$(ps -eo pid,args | grep '[B]ookOfTravels.x86_64 .*--lan-server' | awk '{print $1}' | head -1)"
if [[ -z "$pid" ]]; then
  echo "No LAN server running."
  exit 0
fi

echo "Stopping LAN server (pid $pid)..."
kill -TERM "$pid"
for _ in $(seq 1 60); do
  kill -0 "$pid" 2>/dev/null || { echo "Server stopped."; exit 0; }
  sleep 1
done
echo "Server still running after 60s; check BepInEx/LanServer.log. Force with: kill -KILL $pid" >&2
exit 1

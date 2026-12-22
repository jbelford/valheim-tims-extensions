#!/usr/bin/env bash
# Boots a Linux Valheim dedicated server with BepInEx, Jotunn, the pinned TIMS and the built plugin,
# then checks the BepInEx log that every feature started and nothing of ours logged an error.
# A server boot proves the plugin loads and patches on Valheim's own Mono runtime; it does not
# exercise client UI, which still needs an in-game check.
#
#   tools/smoke-server.sh            # needs 'mise run deps' and a Release build first
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
deps="$root/.deps"
server="$deps/server-full"
bepinex_version="5.4.2360"
jotunn_version="2.30.3"
timeout_seconds="${SMOKE_TIMEOUT:-300}"

dll="$root/src/TimsExtensions/bin/Release/TimsExtensions.dll"
[[ -f "$dll" ]] || { echo "$dll is missing; run 'dotnet build -c Release' first" >&2; exit 1; }
[[ -f "$deps/tims/TIMS.dll" ]] || { echo "TIMS is missing; run 'mise run deps' first" >&2; exit 1; }
[[ -x "$deps/tools/DepotDownloader" ]] || "$root/tools/fetch-valheim.sh"

if [[ ! -f "$server/valheim_server.x86_64" ]]; then
  "$deps/tools/DepotDownloader" -app 896660 -os linux -dir "$server"
fi
chmod +x "$server/valheim_server.x86_64"

package() { # namespace name version -> extracted directory
  local dir="$deps/pkgs/$1-$2-$3"
  if [[ ! -d "$dir" ]]; then
    mkdir -p "$dir"
    curl -fsSL "https://thunderstore.io/package/download/$1/$2/$3/" -o "$dir.zip"
    unzip -o -q "$dir.zip" -d "$dir" && rm "$dir.zip"
  fi
  echo "$dir"
}

bepinex="$(package denikson BepInExPack_Valheim "$bepinex_version")"
jotunn="$(package ValheimModding Jotunn "$jotunn_version")"

rm -rf "$server/BepInEx" "$server/doorstop_libs"
cp -R "$bepinex/BepInExPack_Valheim/BepInEx" "$bepinex/BepInExPack_Valheim/doorstop_libs" "$server/"
plugins="$server/BepInEx/plugins"
mkdir -p "$plugins/Jotunn" "$plugins/TIMS" "$plugins/TimsExtensions"
cp -R "$jotunn/plugins/." "$plugins/Jotunn/"
cp "$deps/tims/TIMS.dll" "$plugins/TIMS/"
cp "$dll" "$plugins/TimsExtensions/"

log="$server/BepInEx/LogOutput.log"
save="$deps/smoke-save"
rm -rf "$save" && mkdir -p "$save"

cd "$server"
export DOORSTOP_ENABLED=1
export DOORSTOP_TARGET_ASSEMBLY=./BepInEx/core/BepInEx.Preloader.dll
export LD_LIBRARY_PATH="./doorstop_libs:./linux64:${LD_LIBRARY_PATH:-}"
export LD_PRELOAD="libdoorstop_x64.so:${LD_PRELOAD:-}"
export SteamAppId=892970
./valheim_server.x86_64 -batchmode -nographics -name "TIMS Extensions smoke" -port 2456 \
  -world smoke -password "smoke-test-only" -public 0 -savedir "$save" > "$deps/smoke-server.out" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true' EXIT

ready=""
for ((i = 0; i < timeout_seconds; i += 5)); do
  if ! kill -0 "$pid" 2>/dev/null; then
    echo "Server exited early; see $deps/smoke-server.out" >&2
    break
  fi
  if grep -q "Game server connected\|Dedicated server .* started\|Zonesystem Start" "$deps/smoke-server.out" 2>/dev/null; then
    ready=1
    sleep 10
    break
  fi
  sleep 5
done

status=0
if [[ -z "$ready" ]]; then
  echo "FAIL: server did not finish starting within ${timeout_seconds}s" >&2
  status=1
fi
if ! grep -q "Loading \[TIMS Extensions" "$log"; then
  echo "FAIL: BepInEx did not load TIMS Extensions" >&2
  status=1
fi
if grep -E "is off|failed to start" "$log" | grep -i "TIMS Extensions"; then
  echo "FAIL: a feature did not start" >&2
  status=1
fi
if grep -E "^\[(Error|Fatal) *: *TIMS Extensions\]" "$log"; then
  echo "FAIL: TIMS Extensions logged errors" >&2
  status=1
fi
grep -E "TIMS Extensions|Total Inventory Management System" "$log" || true
[[ $status -eq 0 ]] && echo "PASS: server started with TIMS Extensions loaded and all features on"
exit $status

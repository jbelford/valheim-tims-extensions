#!/usr/bin/env bash
# Populates .deps/valheim/Managed with the Valheim assemblies the build references.
#
#   tools/fetch-valheim.sh                 # download the dedicated server's assemblies (anonymous Steam)
#   tools/fetch-valheim.sh --from <dir>    # copy from an installed game or server (the folder holding *_Data/Managed)
#
# The assemblies are only used as compile/test references. They are never committed or packaged.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/.deps/valheim"
managed="$out/Managed"

dd_version="3.4.0"
dd_sha256="a999dec66b4850fc961bd50366696d23c2d0fad7b18790e6a5647b2f19097a53"
app_id=896660

copy_managed() {
  local src
  src="$(find "$1" -maxdepth 2 -type d -ipath '*_Data/Managed' | head -n1)"
  [[ -n "$src" ]] || { echo "No *_Data/Managed folder under $1" >&2; exit 1; }
  rm -rf "$managed" && mkdir -p "$managed"
  cp "$src"/*.dll "$managed"/
  echo "Copied $(ls "$managed" | wc -l) assemblies from $src"
}

if [[ "${1:-}" == "--from" ]]; then
  copy_managed "${2:?--from needs a directory}"
  echo "local" > "$out/BUILD"
  exit 0
fi

tools="$root/.deps/tools"
dd="$tools/DepotDownloader"
if [[ ! -x "$dd" ]]; then
  mkdir -p "$tools"
  zip="$tools/DepotDownloader.zip"
  curl -fsSL "https://github.com/SteamRE/DepotDownloader/releases/download/DepotDownloader_${dd_version}/DepotDownloader-linux-x64.zip" -o "$zip"
  echo "$dd_sha256  $zip" | sha256sum -c --quiet
  unzip -o -q "$zip" -d "$tools" && rm "$zip"
  chmod +x "$dd"
fi

download="$out/server"
filelist="$out/filelist.txt"
mkdir -p "$out"
printf 'regex:^valheim_server_Data/Managed/[^/]+\\.dll$\n' > "$filelist"
"$dd" -app "$app_id" -os linux -filelist "$filelist" -dir "$download"
copy_managed "$download"
curl -fsS "https://api.steamcmd.net/v1/info/$app_id" \
  | python3 -c "import json,sys; print(json.load(sys.stdin)['data']['$app_id']['depots']['branches']['public']['buildid'])" \
  > "$out/BUILD" || echo "unknown" > "$out/BUILD"
echo "Valheim server build $(cat "$out/BUILD")"

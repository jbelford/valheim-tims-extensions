#!/usr/bin/env bash
# Downloads a TIMS release into .deps/tims for the binding tests.
# TIMS is never compiled against, committed or packaged; the plugin finds it by name at runtime.
#
#   tools/fetch-tims.sh             # the pinned version from tims.env, checksum verified
#   tools/fetch-tims.sh 1.4.0       # another version, unverified (used to check new TIMS releases)
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
# shellcheck source=../tims.env
source "$root/tims.env"
out="$root/.deps/tims"

version="${1:-$TIMS_VERSION}"
sha256=""
[[ "$version" == "$TIMS_VERSION" ]] && sha256="$TIMS_DLL_SHA256"

if [[ -n "$sha256" && -f "$out/TIMS.dll" ]] && echo "$sha256  $out/TIMS.dll" | sha256sum -c --quiet 2>/dev/null; then
  echo "TIMS $version already present"
  exit 0
fi

rm -rf "$out" && mkdir -p "$out"
curl -fsSL "https://thunderstore.io/package/download/Dwarf_Haven_Games/Total_Inventory_Management_System/$version/" -o "$out/tims.zip"
unzip -o -q "$out/tims.zip" TIMS.dll -d "$out" && rm "$out/tims.zip"
if [[ -n "$sha256" ]]; then
  echo "$sha256  $out/TIMS.dll" | sha256sum -c --quiet
fi
echo "TIMS $version downloaded"

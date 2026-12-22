#!/usr/bin/env bash
# Builds the Thunderstore package zip into dist/ from an existing Release build.
#   tools/package.sh [version]   # version defaults to <Version> in Directory.Build.props
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

project_version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)"
version="${1:-$project_version}"
if [[ "$version" != "$project_version" ]]; then
  echo "Version $version does not match <Version>$project_version</Version> in Directory.Build.props" >&2
  exit 1
fi

dll="src/TimsExtensions/bin/Release/TimsExtensions.dll"
[[ -f "$dll" ]] || { echo "$dll is missing; run 'dotnet build -c Release' first" >&2; exit 1; }

rm -rf dist
dotnet tool restore >/dev/null
dotnet tcli build --package-version "$version"
ls dist/*.zip

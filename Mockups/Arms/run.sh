#!/bin/bash
# The poses of both sides of index.html: before.js from the game as it is, after.js from a copy of it with arms.patch. Needs the .NET 8 SDK.
set -e
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../.." && pwd); copy=$(mktemp -d); trap 'rm -rf "$copy"' EXIT
mkdir -p "$copy/game/Assets" "$copy/game/Tools/Tests"; cp -r "$root/Assets/Scripts" "$copy/game/Assets/"; cp "$root/Tools/Tests/Unity.cs" "$copy/game/Tools/Tests/"
mkdir "$copy/tool"; cp "$root"/Tools/ArmPoses/*.cs "$root"/Tools/ArmPoses/*.csproj "$copy/tool/"
(cd "$copy/game" && patch -sp1 < "$here/arms.patch")
echo "now"; (cd "$root/Tools/ArmPoses" && dotnet run -c Release -- "$copy/before.json")
echo "proposed"; (cd "$copy/tool" && dotnet run -c Release -p:Root="$copy/game/" -- "$copy/after.json")
(printf 'const BEFORE = '; cat "$copy/before.json") > "$here/before.js"; (printf 'const AFTER = '; cat "$copy/after.json") > "$here/after.js"

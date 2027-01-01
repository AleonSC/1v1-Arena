#!/bin/bash
# The poses of the right side of index.html, after.js, from the game as it is. The left side, before.js, is how the arms were. Needs the .NET 8 SDK.
set -e
here=$(cd "$(dirname "$0")" && pwd); work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
(cd "$here/../../Tools/ArmPoses" && dotnet run -c Release -- "$work/after.json")
(printf 'const AFTER = '; cat "$work/after.json") > "$here/after.js"

#!/bin/sh
# Everything at once: sh go.sh [width] [height] [name ...]. Needs models.py to have been run.
cd "$(dirname "$0")" && dotnet build -v q 2>&1 | grep -E "error" | sed 's/ \[.*//' | sort -u; w=${1:-960}; h=${2:-540}; [ $# -ge 2 ] && shift 2
dotnet run --no-build -- "$@" || exit 1
for i in 0 1 2; do PART=$i/3 node see.js $w $h "$@" > /dev/null & done; wait

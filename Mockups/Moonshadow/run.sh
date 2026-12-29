#!/bin/sh
# All four at once, then the pictures. ./run.sh [scale]
cd "$(dirname "$0")" && mkdir -p "${MOON_WORK:=$PWD/work}" && export MOON_WORK
export THREADS=${THREADS:-1}
python3 parts.py >/dev/null || exit 1
for v in lake gorge temple town; do python3 shots.py $v ${1:-1} >"$MOON_WORK/$v.log" 2>&1 & done; wait
grep -h '"seen_at_start"' "$MOON_WORK"/*.log
python3 sheet.py

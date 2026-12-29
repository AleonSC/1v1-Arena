#!/bin/sh
# Battles, then all four rooms at once, then the pictures. ./run.sh [scale]
cd "$(dirname "$0")" && mkdir -p "${FLOOR_WORK:=$PWD/work}" && export FLOOR_WORK
export THREADS=${THREADS:-1}
python3 play.py 24 || exit 1
for v in kitchen bathroom bedroom sandbox; do python3 shots.py $v ${1:-1} >"$FLOOR_WORK/$v.log" 2>&1 & done; wait
python3 sheet.py

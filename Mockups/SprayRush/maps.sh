#!/bin/sh
# The four new maps. ./maps.sh [scale] [samples]: twelve pictures and four plans, four at a time, ten minutes or so at full size.
cd "$(dirname "$0")"; export OUT=${OUT:-work} PYTHONDONTWRITEBYTECODE=1 THREADS=1 TILE=${TILE:-160} S=${1:-1} N=${2:-24} PY=${PY:-python3}; export FONTS=${FONTS:-$OUT/fonts}; mkdir -p "$OUT" "$FONTS"
[ -s "$FONTS/TiltNeon.ttf" ] || curl -s -o "$FONTS/TiltNeon.ttf" "$(curl -s "https://fonts.googleapis.com/css2?family=Tilt+Neon" | grep -o 'https://fonts.gstatic.com[^)]*' | tail -1)"
for k in over plan new play; do for m in yard docks funfair factory; do echo $m $k; done; done | xargs -P4 -L1 sh -c '$PY mapshot.py $0 $1 $S $N >"$OUT/$0-$1.log" 2>&1 || echo "$0 $1 failed: see $OUT/$0-$1.log"'
$PY mapsheet.py

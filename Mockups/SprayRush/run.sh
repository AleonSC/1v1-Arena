#!/bin/sh
# Both pictures. ./run.sh [scale] [samples]. Lettering comes from Google Fonts.
cd "$(dirname "$0")"; export OUT=${OUT:-work} PYTHONDONTWRITEBYTECODE=1 THREADS=${THREADS:-2}; export FONTS=${FONTS:-$OUT/fonts}; mkdir -p "$OUT" "$FONTS" pictures
get() { [ -s "$FONTS/$1.ttf" ] || curl -s -o "$FONTS/$1.ttf" "$(curl -s "https://fonts.googleapis.com/css2?family=$2" | grep -o 'https://fonts.gstatic.com[^)]*' | tail -1)"; }
get TiltNeon Tilt+Neon
for m in roof wall; do (python3 shot.py blacklight $m ${1:-1} ${2:-20} >"$OUT/$m.log" 2>&1 || echo "$m failed: see $OUT/$m.log") & done; wait
python3 -c "from PIL import Image; [Image.open(f'$OUT/blacklight-{m}.png').save(f'pictures/{m}.jpg', quality=90) for m in ('roof', 'wall')]"

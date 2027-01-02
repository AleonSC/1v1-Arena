#!/bin/bash
# The game's film before the first turn, with its sound: film.sh <out.mp4> [width height] [who begins: 0 red, 1 blue].
# Some minutes, four parts at a time.
# Needs dotnet, pip install bpy numpy pillow, node with playwright, and ffmpeg.
set -e
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../.." && pwd); out=$(realpath -m "$1"); w=${2:-1280}; h=${3:-720}; who=${4:-0}
work=$root/Art/SoldSeparately/work/intro
rm -rf "$work"; mkdir -p "$work" "$(dirname "$out")"
dotnet run --project "$here" -c Release -- "$work" "$who"
python3 "$here/models.py" "$work" >/dev/null
for i in 0 1 2 3; do echo "$i/4"; done | xargs -P 4 -I{} env PART={} node "$here/see.js" "$work" "$w" "$h"
python3 "$here/finish.py" "$work"
ffmpeg -loglevel error -y -framerate 30 -i "$work/final/%04d.jpg" -i "$work/sound.wav" -c:v libx264 -preset slow -crf 22 -pix_fmt yuv420p -g 30 -c:a aac -b:a 192k -movflags +faststart -shortest "$out"
echo "$out"

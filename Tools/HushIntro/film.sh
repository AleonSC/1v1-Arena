#!/bin/bash
# The whole mockup as a film with sound: film.sh <out.mp4> [width height]. About a quarter of an hour, four parts at a time.
# The models are taken apart afresh every time (bpy): old ones under new pictures come out in patches.
set -e
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../.." && pwd); out=$(realpath -m "$1"); w=${2:-1280}; h=${3:-720}
work=$root/Art/Hush/work/intro
python3 "$root/Tools/HushFrames/models.py" >/dev/null
rm -rf "$work"; mkdir -p "$work" "$(dirname "$out")"
dotnet run --project "$here" -c Release -- "$work"
for i in 0 1 2 3; do echo "$i/4"; done | xargs -P 4 -I{} env PART={} FRAMES="$work/frames.json" OUT="$work/pictures" node "$root/Tools/HushFrames/see.js" "$w" "$h"
python3 "$here/finish.py" "$work"
ffmpeg -loglevel error -y -framerate 30 -i "$work/final/%04d.jpg" -i "$work/sound.wav" -c:v libx264 -preset slow -crf 23 -pix_fmt yuv420p -g 30 -c:a aac -b:a 192k -movflags +faststart -shortest "$out"
echo "$out"

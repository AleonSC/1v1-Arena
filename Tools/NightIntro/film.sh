#!/bin/bash
# Until Sunrise's intro as a film with sound: film.sh <out.mp4> [width height]. Half an hour on four cores.
# Needs dotnet 8, node with playwright, python3 with numpy, and ffmpeg.
set -e
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../.." && pwd); out=$(realpath -m "$1"); w=${2:-1280}; h=${3:-720}
export WORK=$root/Art/Night/work/intro
export NODE_PATH=${NODE_PATH:-$(npm root -g)}
dotnet run --project "$here" -c Release
node "$root/Tools/NightFrames/see.js" "$w" "$h" > /dev/null
python3 "$here/sound.py" "$WORK"
# The frames are named after their number, at 24 a second.
mkdir -p "$(dirname "$out")"
ffmpeg -loglevel error -y -framerate 24 -i "$WORK/intro-%04d.png" -i "$WORK/sound.wav" -c:v libx264 -preset slow -crf 23 -maxrate 9M -bufsize 18M -pix_fmt yuv420p -g 24 -c:a aac -b:a 192k -movflags +faststart -shortest "$out"
echo "$out"

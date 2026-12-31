#!/bin/bash
# The intro as a film with sound: film.sh <out.mp4> [width height]. About four minutes on four cores.
# Needs what Art/Train/press.py does (its first lines say what), scipy and ffmpeg.
set -e
here=$(cd "$(dirname "$0")" && pwd); out=$(realpath -m "$1"); w=${2:-1280}; h=${3:-720}
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT; mkdir -p "$(dirname "$out")"
dotnet build "$here" -c Release -v q --nologo >/dev/null; tool="$here/bin/Release/net8.0/TrainIntro.dll"
python3 "$here/film.py" resources
dotnet "$tool" sound "$work/sound.wav" & dotnet "$tool" frames "$here/../../Art/Train/work/press/resources.txt" "$work" "$w" "$h" 30; wait
seq 0 2 | xargs -P 3 -I{} python3 "$here/film.py" print "$work" "$w" "$h" {}/3
python3 "$here/film.py" finish "$work" "$w" "$h"
ffmpeg -loglevel error -y -framerate 30 -i "$work/%04d.jpg" -i "$work/sound.wav" -c:v libx264 -preset slow -crf 22 -maxrate 8M -bufsize 16M -pix_fmt yuv420p -g 60 -c:a aac -b:a 192k -movflags +faststart -shortest "$out"
echo "$out"

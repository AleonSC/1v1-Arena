#!/bin/bash
# All of the intro as a film with sound: film.sh <out.mp4> [width height frames-a-second]. Takes a quarter of an hour; four parts at a time.
set -e
here=$(cd "$(dirname "$0")" && pwd); out=$(realpath -m "$1"); w=${2:-1280}; h=${3:-720}; fps=${4:-60}
work=$(mktemp -d); mkdir -p "$work/pictures" "$(dirname "$out")"
dotnet build "$here" -c Release -v q --nologo >/dev/null
dotnet "$here/bin/Release/net8.0/SprayIntro.dll" sound "$work/sound.wav"
all=$((331 * fps / 10)); part=$((fps * 3 / 2))
for i in $(seq 0 $((all / part))); do echo "$((i * part)) $(((i + 1) * part))"; done | xargs -P 4 -L 1 sh -c 'node "$0/film.js" "$1" "$2" "$3" "$5" "$6" "$4/pictures"' "$here" "$w" "$h" "$fps" "$work"
ffmpeg -loglevel error -y -framerate "$fps" -i "$work/pictures/%05d.jpg" -i "$work/sound.wav" -c:v libx264 -preset slow -crf 20 -maxrate 10M -bufsize 20M -pix_fmt yuv420p -g "$fps" -c:a aac -b:a 192k -movflags +faststart -shortest "$out"
echo "$out, pictures in $work/pictures"

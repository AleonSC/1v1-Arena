#!/bin/bash
# All of the intro as a film with sound: film.sh <circuit 0-4> <out.mp4> [width height frames-a-second]. Takes a while; four parts at a time.
set -e
here=$(cd "$(dirname "$0")" && pwd); out=$(realpath -m "$2"); w=${3:-1280}; h=${4:-720}; fps=${5:-60}
work=$(mktemp -d); mkdir -p "$work/pictures" "$(dirname "$out")"
dotnet build "$here" -c Release -v q --nologo >/dev/null
dotnet "$here/bin/Release/net8.0/ApexIntro.dll" sounds "$work/noises"
all=$((304 * fps / 10)); part=$((all / 12 + 1))
for i in $(seq 0 11); do echo "$((i * part)) $(((i + 1) * part))"; done | xargs -P 4 -L 1 sh -c 'node "$0/film.js" "$1" "$2" "$3" "$4" "$6" "$7" 1 "$5/pictures"' "$here" "$1" "$w" "$h" "$fps" "$work"
python3 "$here/mix.py" "$work/pictures" "$work/noises" "$work/sound.wav"
ffmpeg -loglevel error -y -framerate "$fps" -i "$work/pictures/%05d.jpg" -i "$work/sound.wav" -c:v libx264 -preset slow -crf 21 -maxrate 6M -bufsize 12M -pix_fmt yuv420p -g "$fps" -c:a aac -b:a 160k -movflags +faststart -shortest "$out"
echo "$out, pictures in $work/pictures"

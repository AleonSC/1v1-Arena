#!/bin/bash
# All of the intro as a film with sound: film.sh <out.mp4> [width height frames-a-second seed]. Another seed is another street. Takes about fifteen minutes; four parts at a time.
set -e
here=$(cd "$(dirname "$0")" && pwd); out=$(realpath -m "$1"); w=${2:-1280}; h=${3:-720}; fps=${4:-24}; seed=${5:-3}
work=$(mktemp -d); mkdir -p "$work/pictures" "$work/things" "$(dirname "$out")"
dotnet build "$here" -c Release -v q --nologo >/dev/null; tool="$here/bin/Release/net8.0/ZombieIntro.dll"
dotnet "$tool" sound "$work/sound.wav" & dotnet "$tool" things "$work/things" "$seed"; wait
all=$((43 * fps)); part=$((fps + fps / 2))
for i in $(seq 0 $(((all - 1) / part))); do echo "$((i * part)) $(((i + 1) * part < all ? (i + 1) * part : all))"; done | xargs -P 4 -L 1 bash -c '
  set -e; f="$1/part$7"; mkdir "$f"; dotnet "$2" frames "$f" "$3" "$7" "$8" "$6"; node "$0/see.js" "$1/things" "$1/pictures" "$4" "$5" "$f"/*.frame; rm -r "$f"' "$here" "$work" "$tool" "$fps" "$w" "$h" "$seed" 2>&1 || exit 1
ffmpeg -loglevel error -y -framerate "$fps" -i "$work/pictures/%05d.jpg" -i "$work/sound.wav" -c:v libx264 -preset slow -crf 19 -maxrate 10M -bufsize 20M -pix_fmt yuv420p -g "$((fps * 2))" -c:a aac -b:a 192k -movflags +faststart -shortest "$out"
echo "$out, pictures in $work/pictures"

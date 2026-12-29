#!/bin/sh
# The game's graveyard and monsters, the three shots, the pictures, and the reel. ./run.sh [scale]; .5 is quick
cd "$(dirname "$0")" && mkdir -p "${OUT:=$PWD/work}/fonts" "${PICTURES:=$PWD/pictures}" && export OUT
# New Rocker and Federant, both under the Open Font License.
get() { [ -s "$OUT/fonts/$1.ttf" ] || (cd "$OUT/fonts" && npm pack --silent "@fontsource/$2" >/dev/null && tar xzf fontsource-$2-*.tgz && fonttools ttLib.woff2 decompress -o "$1.ttf" package/files/$2-latin-400-normal.woff2 && rm -rf package fontsource-$2-*.tgz) || exit 1; }
get Rocker new-rocker; get Federant federant
[ -s "$OUT/night.bin" ] || (cd ../../Tools/NightShapes && dotnet run "$OUT/night.bin" 7) || exit 1
for s in prey hunter dawn; do echo $s ${1:-1}; done | xargs -P2 -L1 python3 scene.py >"$OUT/scene.log" 2>&1
printf 'prey 5\nhunter 23\ndawn 20\ntitle 4\n' | xargs -P2 -L1 python3 film.py
python3 - <<'P'
import os
from PIL import Image
for a, b in (('prey', '1-survivor'), ('hunter', '2-monster'), ('dawn', '3-sunrise'), ('title', '4-title')): Image.open(f"{os.environ['OUT']}/film-{a}.png").save(f"{os.environ.get('PICTURES', 'pictures')}/{b}.jpg", quality=90)
P
[ -n "$STILLS" ] && exit
# The reel: countdown, title, the three shots. 18 frames a second, as they were.
i=0; for s in leader:36 title:36 prey:54 hunter:54 dawn:64; do n=${s#*:}; f=0; while [ $f -lt $n ]; do echo reel ${s%:*} $f $((n - f < 18 ? n - f : 18)) $i; f=$((f + 18)); done; i=$((i + 1)); done | xargs -P${THREADS:-4} -L1 python3 film.py
ffmpeg -v error -y -framerate 18 -pattern_type glob -i "$OUT/reel/*.png" -vf scale=1280:720:flags=area,format=yuv420p -c:v libx264 -preset slow -crf 27 -movflags +faststart "$PICTURES/reel.mp4"

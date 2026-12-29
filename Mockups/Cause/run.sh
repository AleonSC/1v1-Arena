#!/bin/sh
# Every picture and clip, into pictures/. ./run.sh [scale of the pictures, 1 is 1600 wide]; PYTHON=... if Blender's module is in another Python
cd "$(dirname "$0")"; PY=${PYTHON:-python3}; s=${1:-.9}; T=${CAUSE_WORK:-${TMPDIR:-/tmp}/cause-mockups}; export CAUSE_WORK=$T OUT=$T; mkdir -p "$T" pictures
for look in noir vinyl felt; do
    n=$(sed -n "s/.*'\([1-3]-$look\)'.*/\1/p" $look.py | head -1)
    for v in driver officer; do $PY $look.py $s $v >"$T/$look-$v.log" 2>&1 & done; wait
    ffmpeg -loglevel error -y -i "$T/$n-driver.png" -i "$T/$n-officer.png" -filter_complex "[0]pad=iw:ih+12:0:0:black[a];[a][1]vstack" -q:v 2 pictures/$n.jpg
    rm -rf "$T/$n"; for m in 0 1 2 3; do $PY $look.py .3 clip %$m /4 >"$T/$look-clip$m.log" 2>&1 & done; wait
done
ffmpeg -loglevel error -y -framerate 12 -i "$T/1-felt/%03d-driver.png" -framerate 12 -i "$T/2-vinyl/%03d-driver.png" -framerate 12 -i "$T/3-noir/%03d-driver.png" \
    -filter_complex "[0][1][2]vstack=3,split[a][b];[a]palettegen=max_colors=200[p];[b][p]paletteuse=dither=bayer:bayer_scale=4" pictures/clip.gif

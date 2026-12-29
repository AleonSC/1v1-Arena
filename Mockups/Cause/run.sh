#!/bin/sh
# Every picture, into pictures/. ./run.sh [scale of the pictures, 1 is 1600 wide]; PYTHON=... if Blender's module is in another Python
cd "$(dirname "$0")"; PY=${PYTHON:-python3}; s=${1:-.9}; T=${CAUSE_WORK:-${TMPDIR:-/tmp}/cause-mockups}; export CAUSE_WORK=$T OUT=$T; mkdir -p "$T" pictures
for look in noir vinyl felt; do
    n=$(sed -n "s/.*'\([1-3]-$look\)'.*/\1/p" $look.py | head -1)
    for v in driver officer; do $PY $look.py $s $v >"$T/$look-$v.log" 2>&1 & done; wait
    ffmpeg -loglevel error -y -i "$T/$n-driver.png" -i "$T/$n-officer.png" -filter_complex "[0]pad=iw:ih+12:0:0:black[a];[a][1]vstack" -q:v 2 pictures/$n.jpg
done

#!/bin/sh
# Every picture, into pictures/. ./run.sh [scale, 1 is 1920 wide]; PYTHON=... if Blender's module is in another Python
cd "$(dirname "$0")"; PY=${PYTHON:-python3}; export SCALE=${1:-1} ROBBERS_WORK=${ROBBERS_WORK:-${TMPDIR:-/tmp}/robbers-mockups}; mkdir -p "$ROBBERS_WORK" pictures
i=0; for w in title play shove; do $PY caper.py $w >"$ROBBERS_WORK/$w.log" 2>&1 & done; wait
for w in title play shove; do $PY -c "import sys; from PIL import Image; Image.open(sys.argv[1]).save(sys.argv[2], quality=92)" "$ROBBERS_WORK/caper-$w.png" pictures/$i-$w.jpg; i=$((i + 1)); done

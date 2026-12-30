#!/bin/sh
# Everything the page needs: about half an hour on 4 cores. Needs Blender's Python with xatlas, and the guests' poses (see Art/Den/README.md).
cd "$(dirname "$0")" && export DEN_WORK="${DEN_WORK:-$PWD/work}" && mkdir -p "$DEN_WORK" play && P="${PYTHON:-python3}"
"$P" attic.py build && "$P" attic.py shapes && "$P" attic.py me
for i in 0 1 2 3 4 5 6 7 8; do "$P" -c "import sys; sys.argv = ['attic.py']; import paint; paint.drape($i)"; done; "$P" attic.py cups
"$P" attic.py home 40 & "$P" attic.py attic 40 & wait
"$P" attic.py around 24 && "$P" attic.py pack && "$P" attic.py pictures

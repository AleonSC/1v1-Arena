#!/bin/sh
# All the pictures, then the models that the page turns round: about an hour on 4 cores. Needs Blender's Python and the players' poses (see Art/Den/README.md).
cd "$(dirname "$0")" && export DEN_WORK="${DEN_WORK:-$PWD/work}" && mkdir -p "$DEN_WORK" pictures models && P="${PYTHON:-python3}"
"$P" treehouse.py now yard game
for w in fort ship cabin; do "$P" treehouse.py $w yard close inside game; "$P" treehouse.py $w model; done
"$P" treehouse.py cabin under
"$P" pack.py

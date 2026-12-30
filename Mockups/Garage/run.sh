#!/bin/sh
# All the pictures and what the page's game needs, two sets at a time: about 25 minutes on 4 cores. Needs Blender's Python (see Art/Den/README.md).
cd "$(dirname "$0")" && export DEN_WORK="${DEN_WORK:-$PWD/work}" && mkdir -p "$DEN_WORK" pictures play && P="${PYTHON:-python3}"
"$P" garage.py now kitchen 28 & "$P" garage.py work around 24 & wait
"$P" garage.py band around 24 & "$P" garage.py hall around 24 & wait
"$P" garage.py work kitchen inside back plan 28 & "$P" garage.py band kitchen inside back plan 28 & wait
"$P" garage.py hall kitchen inside back plan 28
"$P" pack.py

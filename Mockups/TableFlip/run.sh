#!/bin/sh
# Everything the page needs in play/, two at a time: about 25 minutes on 4 cores. Needs Blender's Python (see Art/Den/README.md).
cd "$(dirname "$0")" && P="${PYTHON:-python3}" && mkdir -p play
"$P" tables.py pool 24 & "$P" tables.py hockey 24 & wait
"$P" tables.py foosball 32 & "$P" tables.py tennis 32 & wait
"$P" tables.py shuffle 32 & "$P" tables.py stand 32 & wait
"$P" tables.py around 28
"$P" pack.py

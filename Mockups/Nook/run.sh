#!/bin/sh
# All the pictures, two sets at a time: about 10 minutes on 4 cores. Needs Blender's Python (see Art/Den/README.md).
cd "$(dirname "$0")" && export DEN_WORK="${DEN_WORK:-$PWD/work}" && mkdir -p "$DEN_WORK" pictures && P="${PYTHON:-python3}"
"$P" nooks.py now 24 & "$P" nooks.py room 24 & wait
"$P" nooks.py booth 24 & "$P" nooks.py club 24 & wait
"$P" - <<'E'
import os
from PIL import Image
for n in ('now', 'room', 'booth', 'club'):
    for v in ('wall', 'inside', 'plan'): Image.open(f"{os.environ['DEN_WORK']}/{n}-{v}.png").convert('RGB').save(f'pictures/{n}-{v}.jpg', quality=88)
E

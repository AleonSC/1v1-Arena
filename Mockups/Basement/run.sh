#!/bin/sh
# All the pictures, five jobs at a time: about 10 minutes on 4 cores. Needs Blender's Python (see Art/Den/README.md).
cd "$(dirname "$0")" && export DEN_WORK="${DEN_WORK:-$PWD/work}" && mkdir -p "$DEN_WORK" pictures && P="${PYTHON:-python3}"
"$P" basement.py cellar stairs room back shelf --have=34 & "$P" basement.py cellar stairs room back shelf --have=16 & "$P" basement.py cellar stairs room back shelf --have=5 & "$P" basement.py now kitchen hallway plan &
"$P" basement.py cellar kitchen open down hallway plan cut & wait
"$P" - <<'P'
import glob, os
from PIL import Image
for f in glob.glob(os.environ['DEN_WORK'] + '/*.png'):
    n = os.path.basename(f)[:-4]
    if n[:3] == 'now' or n in ['cellar-' + v for v in ('kitchen', 'open', 'down', 'hallway', 'plan', 'cut')] or n[-2:] in ('34', '16') or n[-1:] == '5': Image.open(f).convert('RGB').save(f'pictures/{n}.jpg', quality=88)
P

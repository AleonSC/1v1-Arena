#!/bin/sh
# All the pictures, about 30 minutes on 4 cores. Needs Blender's Python (see Art/Den/README.md) and MODEL_STORAGE, a checkout of AleonSC/Model-Storage.
cd "$(dirname "$0")" && export DEN_WORK="${DEN_WORK:-$PWD/work}" && mkdir -p "$DEN_WORK" pictures
python3 reach.py 2>&1 | grep "{"
python3 shots.py now game eye back plan 24
for l in media lounge hearth; do python3 shots.py $l game eye back plan 24; done
python3 - <<'P'
import os, glob
from PIL import Image
for f in glob.glob(os.environ['DEN_WORK'] + '/*-*.png'):
    n = os.path.basename(f)[:-4]
    if n.split('-')[0] in ('now', 'media', 'lounge', 'hearth') and n.split('-')[1] in ('game', 'eye', 'back', 'plan'): Image.open(f).convert('RGB').save('pictures/' + n + '.jpg', quality=88)
P

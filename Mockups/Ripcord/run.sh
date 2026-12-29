#!/bin/sh
# All the pictures, a quarter of an hour. ./run.sh [scale] [samples]: .4 12 is quick and small. Needs Art/Den/work (run Tools/KidPoses once).
cd "$(dirname "$0")"; export OUT=${OUT:-$PWD/work} THREADS=${THREADS:-2}; mkdir -p "$OUT" pictures; q=${1:-1}; n=${2:-40}
for b in 'Phoenix 2' 'Mammoth 0.4' 'Wyvern 1' 'Tortoise 1' 'Stag 0.8' 'Octopus 1'; do set -- $b; [ -s "$OUT/$1-$2.npz" ] || python3 cast.py $b; done  # the beasts, once
toon() { python3 scene.py $1-cut $q; for s in play shout; do python3 scene.py $1-$s $q; python3 cel.py $1-$s; done; }
hall() { python3 hall.py stadium-cut $q $n; python3 hud.py stadium-cut; for s in play shout; do python3 hall.py stadium-$s $q $n; python3 hud.py stadium-$s; done; }
hall & { toon canyon; toon volcano; } ; wait
python3 - <<'P'
import os
from PIL import Image
for i, s in enumerate(('stadium', 'canyon', 'volcano')):
    a, b = (Image.open(os.path.join(os.environ['OUT'], f'{s}-{v}.png')).convert('RGB') for v in ('play', 'shout')); c = Image.new('RGB', (a.width, a.height * 2 + 24), (20, 20, 24)); c.paste(a); c.paste(b, (0, a.height + 24)); c.save(f'pictures/{i + 1}-{s}.jpg', quality=88)
P

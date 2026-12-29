#!/bin/sh
# All the pictures, some minutes. ./run.sh [scale]: .5 is quick and small. Lettering comes from Google Fonts.
cd "$(dirname "$0")"; export OUT=${OUT:-work} PYTHONDONTWRITEBYTECODE=1; export FONTS=${FONTS:-$OUT/fonts}; mkdir -p "$OUT" "$FONTS" pictures
get() { [ -s "$FONTS/$1.ttf" ] || curl -s -o "$FONTS/$1.ttf" "$(curl -s "https://fonts.googleapis.com/css2?family=$2" | grep -o 'https://fonts.gstatic.com[^)]*' | tail -1)"; }
get Rye Rye; get Holtwood Holtwood+One+SC; get FellSC IM+Fell+English+SC; get Sancreek Sancreek; get Ultra Ultra; get Bevan Bevan; get Playfair Playfair+Display+SC:wght@900; get Elite Special+Elite; get Slab Alfa+Slab+One; get Smokum Smokum
for s in plan show end red blue Shoot Duck Kick Switch; do echo $s; done | xargs -P2 -I{} python3 scene.py {} ${1:-1}
for m in plan show end; do for l in engraving showbill tintype cutouts; do echo $l $m; done; done | xargs -P3 -L1 python3 looks.py
python3 - <<'P'
import os
from PIL import Image
for i, l in enumerate(('engraving', 'showbill', 'tintype', 'cutouts')):
    q = [Image.open(os.path.join(os.environ['OUT'], f'{l}-{m}.png')) for m in ('plan', 'show', 'end')]; w, h = q[0].size; c = Image.new('RGB', (w, h * 3 + 48), (20, 16, 14))
    for k, im in enumerate(q): c.paste(im, (0, k * (h + 24)))
    c.save(f'pictures/{i + 1}-{l}.jpg', quality=88)
P

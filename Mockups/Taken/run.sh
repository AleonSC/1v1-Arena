#!/bin/sh
# All the pictures, some minutes. ./run.sh [scale]: .5 is quick and small. Lettering comes from Google Fonts.
cd "$(dirname "$0")"; export OUT=${OUT:-work} FONTS=${FONTS:-work/fonts}; mkdir -p "$OUT" "$FONTS" pictures
get() { [ -s "$FONTS/$1.ttf" ] || curl -s -o "$FONTS/$1.ttf" "$(curl -s "https://fonts.googleapis.com/css2?family=$2" | grep -o 'https://fonts.gstatic.com[^)]*' | tail -1)"; }
get Bangers Bangers; get Comic 'Comic+Neue:wght@700'; get PatrickHandSC Patrick+Hand+SC; get ArchitectsDaughter Architects+Daughter; get Anton Anton; get BowlbyOne Bowlby+One; get Audiowide Audiowide; get FasterOne Faster+One
for v in fly foot; do python3 scene.py $v ${1:-1}; for s in newsstand album twoinks cover; do python3 ink.py $v $s; done; done
python3 - <<'P'
import os
from PIL import Image
for i, s in enumerate(('newsstand', 'album', 'twoinks', 'cover')):
    a, b = (Image.open(os.path.join(os.environ['OUT'], f'{s}-{v}.png')) for v in ('fly', 'foot')); c = Image.new('RGB', (a.width, a.height * 2 + 24), (20, 20, 24)); c.paste(a); c.paste(b, (0, a.height + 24)); c.save(f'pictures/{i + 1}-{s}.jpg', quality=88)
P

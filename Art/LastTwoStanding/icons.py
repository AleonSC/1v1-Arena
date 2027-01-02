#!/usr/bin/env python3
"""Draws the small pictures of the kit (Assets/Resources/LastTwoStanding/Icons) with the mockup's own view: python3 Art/LastTwoStanding/icons.py

Needs what pack.py needs, node, and Playwright with a Chromium.
"""
import json, pathlib, subprocess, tempfile
import numpy as np

here = pathlib.Path(__file__).resolve().parent
root = here.parent.parent
text = (here / 'pack.py').read_text()
space = {'np': np}
exec(text[text.index('def medkit()'):text.index('out = bytearray()')], space)
kit = dict(zip('PNCUX', (v.ravel().tolist() for v in space['medkit']())))
with tempfile.TemporaryDirectory() as work:
    file = pathlib.Path(work) / 'medkit.json'
    file.write_text(json.dumps(kit))
    subprocess.run(['node', here / 'icons.js', root / 'Art/LastTwoStanding/source', file, root / 'Assets/Resources/LastTwoStanding/Icons'], check=True)

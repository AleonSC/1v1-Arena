#!/usr/bin/env python3
"""Pictures of Draw the Line, without Unity. Needs the .NET SDK, numpy and Pillow.

python3 Art/DrawTheLine/press.py menu                 the menu's picture, into Assets/Resources/DrawTheLine
python3 Art/DrawTheLine/press.py play FOLDER [SEED]   how a match between two bots looks at a few moments
"""
import struct, subprocess, sys, tempfile
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]


def main():
    what = sys.argv[1] if len(sys.argv) > 1 else "menu"
    out = Path(sys.argv[2]) if what == "play" else ROOT / "Assets/Resources/DrawTheLine"
    more = [sys.argv[3] if len(sys.argv) > 3 else "3", "4", "9", "15", "22", "30", "41", "70", "90"] if what == "play" else []
    out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as raw:
        subprocess.run(["dotnet", "run", "-c", "Release", "--project", str(ROOT / "Tools/DoodlePress"), "--", what, raw, *more], check=True)
        for f in sorted(Path(raw).glob("*.rgba")):
            data = f.read_bytes()
            w, h = struct.unpack("<ii", data[:8])
            Image.fromarray(np.frombuffer(data, np.uint8, offset=8).reshape(h, w, 4), "RGBA").save(out / (f.stem + ".png"), optimize=True)


main()

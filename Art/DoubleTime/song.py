#!/usr/bin/env python3
"""Cuts the parts Double Time plays out of the whole song and writes Assets/Resources/DoubleTime/Sector7Loop.ogg.

    python3 Art/DoubleTime/song.py <song>

song: "Sector 7 Loop", with its first beat at 0 s and exactly 108 beats a minute (32 bit floats as .npy, two across, 48000 a second).
Needs numpy, and ffmpeg with libvorbis. What it cuts has to agree with Sim/Song.cs: beats 11 to 49 and 135 to 257, a quarter of a
second into the file, with a click at 0.1 s. The game looks for that click, so it doesn't matter if something puts silence in front.
"""
import pathlib
import subprocess
import sys

import numpy as np

RATE, BEAT = 48000, 60 / 108
OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Resources/DoubleTime/Sector7Loop.ogg"

song = np.load(sys.argv[1]).astype(np.float32)
part = lambda a, b: song[round(a * BEAT * RATE):round(b * BEAT * RATE)]
head = np.zeros((int(0.25 * RATE), 2), np.float32)
head[int(0.1 * RATE)] = 0.95
whole = np.concatenate([head, part(11, 49), part(135, 257)]) * 0.94  # room, so that nothing clips once it's packed
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", "-", "-map_metadata", "-1",
                "-c:a", "libvorbis", "-q:a", "6", str(OUT)], input=whole.tobytes(), check=True)
print(f"{len(whole) / RATE:.1f} s, {OUT.stat().st_size // 1024} KB")

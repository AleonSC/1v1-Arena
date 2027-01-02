#!/usr/bin/env python3
"""Packs the models of Hang Time into Assets/Resources/HangTime/Models.bytes. Run from anywhere: python3 Art/HangTime/pack.py

They were made for the mockup (Art/HangTime/source: make_people.py, make_props.py), and are read from what those wrote. In the file, all of
it little-endian: first The Magpie, then The Gumshoe (player 1 is red, player 2 blue), then the things in Props below.
  a person: corners, indices (int each); the 17 joints (3 floats each); places (int16 x 3, 1e-4 m), normals (int8 x 3), colours (byte x 4,
            the last one: 1 white whatever the light, 2 their own colour), bones and weights (byte x 4 each), indices (uint16)
  a thing:  corners, indices; metres per step (float); places, normals, colours, indices as above
"""
import base64, json, pathlib, re, struct

here = pathlib.Path(__file__).resolve().parent
mock = here.parent.parent / 'Art' / 'Hang' / 'source'
Bones = 'hips spine chest neck head armL foreL handL armR foreR handR thighL shinL footL thighR shinR footR'.split()
Props = ['street_lamp_classic', 'street_water_tower', 'aircraft_blimp', 'racer_hotrod', 'car_sedan']


def read(name):
    text = (mock / name).read_text().strip().rstrip(';')
    return json.loads(text[re.search(r'=\s*[\[{]\s*"|=\[\{', text).start() + 1:])


def raw(s):
    return base64.b64decode(s)


def whole(weights):
    """All four together exactly 255: a body far up the avenue shows every bit that is missing."""
    w = bytearray(weights)
    for k in range(0, len(w), 4):
        w[k] += 255 - sum(w[k:k + 4])
    return bytes(w)


out = bytearray()
gumshoe, magpie = read('people_noir.js')
for who in (magpie, gumshoe):
    p, i = raw(who['p']), raw(who['i'])
    out += struct.pack('<ii', len(p) // 6, len(i) // 2)
    for b in Bones:
        out += struct.pack('<3f', *who['j'][b])
    out += p + raw(who['n']) + raw(who['c']) + raw(who['b']) + whole(raw(who['w'])) + i
    print(len(p) // 6, 'corners', len(i) // 6, 'triangles')
props = read('props_data.js')
for name in Props:
    d = props[name]
    p, i = raw(d['p']), raw(d['i'])
    out += struct.pack('<iif', len(p) // 6, len(i) // 2, d['s']) + p + raw(d['n']) + raw(d['c']) + i
    print(name, len(p) // 6, 'corners', len(i) // 6, 'triangles')
to = here.parent.parent / 'Assets' / 'Resources' / 'Hang' / 'Models.bytes'
to.write_bytes(out)
print(to, len(out) // 1024, 'KB')

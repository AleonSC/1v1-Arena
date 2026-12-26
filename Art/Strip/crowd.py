"""Everybody behind the fences: ten people in summer clothes, a few hundred triangles each. Arms that wave are marked, so that the
shader can move them (v of their texture coordinates), and shirts take a colour in the game (u: 'cloth')."""
from base import *

SKINS = ('#dba488', '#c98e72', '#8a5a3e', '#e3b79e', '#a56f52', '#6e4630')
HAIR = ('#2a1d16', '#17120f', '#5a3a22', '#8a5e30', '#3a2a20', '#c9a05a')


def person(i):
    m = Model(f'P{i}'); m.part = f'P{i}'
    r = np.random.default_rng(40 + i)
    tall = (1.0, 0.94, 1.05, 0.72, 0.97, 1.08, 0.92, 1.02, 0.78, 0.99)[i]; wide = 1.0 + (0.14 if i in (2, 5) else 0.0)
    skin, hair = SKINS[i % 6], HAIR[(i * 5 + 1) % 6]
    legs = ('#2c3a55', '#1f2127', '#4a4438', '#2f4a6a', '#23262e', '#394a63', '#6a2f3a', '#2b2d33', '#3f5a7d', '#53503f')[i]
    dress, shorts = i in (6,), i in (3, 5, 8)
    m.place = kit.scale(tall)
    M = dict(alpha=CLOTH)
    with m.put('plain'):
        for s in (-1, 1):
            hip, knee, foot = Vector((s * 0.088, 0, 0.88)), Vector((s * 0.105, -0.015, 0.47)), Vector((s * 0.115, 0.01, 0.075))
            bare = skin if (shorts or dress) else legs
            m.tube([hip, knee], [0.092, 0.066], 'Suit', legs, seg=7, caps=False, **M); m.tube([knee + Vector((0, 0, 0.02)), foot], [0.060, 0.043], 'Suit', bare, seg=7, caps=False, alpha=SKIN if bare == skin else CLOTH)
            m.tube([foot + Vector((0, 0.045, -0.035)), foot + Vector((s * 0.02, -0.15, -0.04))], [0.046, 0.040], 'Suit', ('#e8e4da', '#22201e', '#b33a2c')[i % 3], seg=6, alpha=SATIN)
        h = 1.62
        m.tube([(0, 0.01, 1.42), (0, 0, 1.54)], [0.05, 0.047], 'Suit', skin, seg=7, caps=False, alpha=SKIN)
        m.ball((0, 0, h), (0.083, 0.098, 0.118), 'Suit', skin, seg=11, alpha=SKIN); m.ball((0, -0.098, h - 0.012), 0.017, 'Suit', skin, seg=5, alpha=SKIN)
        for s in (-1, 1): m.box((s * 0.034, -0.088, h + 0.018), (0.02, 0.014, 0.014), 'Suit', '#15110f', alpha=GLOSS)
        if i in (0, 5, 7):  # caps
            c = ('#c0392b', '#e9e6df', '#1f3d7a')[(0, 5, 7).index(i)]
            m.lathe([(0.098, 0.03), (0.104, 0.045), (0.094, 0.105), (0.05, 0.135), (0, 0.14)], 'Suit', c, (0, 0.006, h), seg=11, **M); m.box((0, -0.135, h + 0.042), (0.13, 0.11, 0.014), 'Suit', c, bevel=0.005, **M)
        elif i == 2:  # a cowboy hat
            m.lathe([(0.20, 0.075), (0.205, 0.066), (0.10, 0.05), (0.092, 0.14), (0.055, 0.165), (0, 0.15)], 'Suit', '#7a5a38', (0, 0, h), seg=14, **M)
        else:
            m.ball((0, 0.018, h + 0.028), (0.094, 0.104, 0.112), 'Suit', hair, seg=10, alpha=SATIN)
            if i in (1, 4, 6, 9): m.lathe([(0.096, 0.03), (0.105, -0.08), (0.085, -0.20), (0.03, -0.22)], 'Suit', hair, (0, 0.045, h), seg=9, caps=False, alpha=SATIN)  # long
    with m.put('cloth'):
        low = 0.62 if dress else 0.80
        flare = 0.24 if dress else 0.158
        m.lathe([(0.0, low + 0.03), (flare * wide, low), (0.155 * wide, 0.96), (0.150 * wide, 1.08), (0.182 * wide, 1.28), (0.165 * wide, 1.40), (0.075, 1.465), (0.05, 1.45)], 'Suit', '#ffffff', seg=12, size=(1, 0.66, 1), caps=False, **M)
    # Arms.
    up = {1: (1, 1), 3: (1, 1), 4: (0, 1), 7: (1, 0), 8: (1, 1)}.get(i, (0, 0))
    for k, s in enumerate((-1, 1)):
        sh = Vector((s * 0.176 * wide, 0, 1.375))
        phone = i in (0, 9) and s > 0
        if up[k]: el, wr = sh + Vector((s * 0.15, -0.05, 0.20)), sh + Vector((s * 0.10, -0.09, 0.47))
        elif phone: el, wr = sh + Vector((s * 0.05, -0.12, -0.20)), sh + Vector((-0.10, -0.33, 0.08))
        elif i in (2, 5): el, wr = sh + Vector((s * 0.09, -0.02, -0.26)), sh + Vector((-s * 0.13, -0.19, -0.18))  # folded
        else: el, wr = sh + Vector((s * 0.09, 0.03, -0.27)), sh + Vector((s * 0.05, -0.08, -0.49))
        def arm():
            with m.put('cloth'): m.tube([sh - Vector((s * 0.03, 0, 0)), sh.lerp(el, 0.62)], [0.068, 0.058], 'Suit', '#ffffff', seg=7, **M)
            with m.put('plain'):
                m.tube([sh.lerp(el, 0.5), el, wr], [0.043, 0.041, 0.033], 'Suit', skin, seg=6, alpha=SKIN); m.ball(tuple(wr + (wr - el).normalized() * 0.05), (0.036, 0.040, 0.052), 'Suit', skin, seg=6, alpha=SKIN)
        b = m.bins[(m.part, 'Suit')]; n = len(b['uv'])
        arm()
        if up[k]:
            for j in range(n, len(b['uv'])): b['uv'][j] = (b['uv'][j][0], 1.0)
        if phone:
            p = wr + Vector((0, -0.045, 0.07))
            with m.put('plain'): m.box(tuple(p), (0.078, 0.010, 0.155), 'Suit', '#101216', bevel=0.004, alpha=GLOSS)
            with m.put('head'): m.box(tuple(p + Vector((0, 0.007, 0))), (0.068, 0.003, 0.140), 'Suit', '#7fa8d8', alpha=GLOSS)
            for j in range(len(b['uv'])):
                if b['uv'][j][1] > 1: b['uv'][j] = (b['uv'][j][0], 0.0)
    for j, (u, v) in enumerate(m.bins[(m.part, 'Suit')]['uv']): m.bins[(m.part, 'Suit')]['uv'][j] = (u, 1.0 if v == 1.0 else 0.0)
    m.place = Matrix.Identity(4)
    m.shade_corners(0.35, 0.4, rays=10)
    return m


def Folk():
    m = Model('Folk')
    for i in range(10): m.join(person(i), Matrix.Identity(4))
    return m


if __name__ == '__main__':
    kit.clear(); m = Model('x')
    for i in range(10):
        p = person(i); print(i, p.faces())
        for b in p.bins.values():
            for j, (u, v) in enumerate(b['uv']):
                if int(u) == SLOTS['cloth']: b['c'][j] = (*rgb(('#b8402e', '#e0b050', '#4c7a8a', '#d9d3c5', '#8a3f6a', '#46603c', '#d06a4a', '#3a4a7a', '#e8e4da', '#22242a')[i]), CLOTH)
        m.join(p, at(((i - 4.5) * -0.72, 0, 0)))
    _, made = m.objects(); kit.picture(os.path.join(WORK, 'folk.png'), made, (1500, 520), (0.15, -1, 0.12), 24, world=0.7, far=9.5)

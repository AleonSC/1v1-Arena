"""The arenas, who stands where in them, and what the camera sees: python3 scene.py canyon-play [scale]   writes OUT/canyon-play.npz for cel.py.

Everything is in the game's own units, a blade being about 1.4 across; the dish of today is 8.6 across, these are about 22.
"""
import random
from cast import *

GROUND, ROCK, FAR, LAVA, FX, DUST = 900, 901, 950, 960, 2000, 2100  # idents
BIG = 11.0  # how far out the floor goes


def bump(x, seed, n=64):
    """Straight lines between random heights, -1 to 1: corners, not waves."""
    r = np.random.RandomState(seed).uniform(-1, 1, n + 1); r[-1] = r[0]; x = np.asarray(x) % n; i = x.astype(int); return r[i] + (r[i + 1] - r[i]) * (x - i)


def polar(rows, a):
    """A surface from rows of (radius, height), each a list as long as a (degrees), all the way round."""
    n = len(a); k = np.radians(a); v = np.concatenate([np.stack([r * np.cos(k), r * np.sin(k), z + 0 * k], 1) for r, z in rows]); j = np.arange(len(rows) - 1)[:, None] * n; i = np.arange(n); nxt = (i + 1) % n
    return v, np.stack([j + i, j + nxt, j + n + nxt, j + n + i], -1).reshape(-1, 4)


def boulder(at, size, seed, m=Matrix(), ident=ROCK, col=(.4, .2, .1), n=16, squash=(1, 1, 1), smooth=False):
    """A rock with flat sides."""
    r = np.random.RandomState(seed); p = r.normal(size=(n, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p *= r.uniform(.8, 1.1, (n, 1)) * size * np.array(squash); bm = bmesh.new(); vs = [bm.verts.new(q) for q in p]; h = bmesh.ops.convex_hull(bm, input=vs); bmesh.ops.delete(bm, geom=[g for g in set(h['geom_interior'] + h['geom_unused']) if isinstance(g, bmesh.types.BMVert)], context='VERTS')
    me = bpy.data.meshes.new('rock'); bm.to_mesh(me); bm.free(); v = [tuple(q.co) for q in me.vertices]; f = [tuple(q.vertices) for q in me.polygons]; return mesh(v, f, col, move(V(at)) @ m, ident=ident, name='rock')


def pillar(at, r, high, seed, ident=ROCK, sides=7, col=(.4, .2, .1), taper=.75, steps=3):
    """A spire: ledges of rock on top of each other."""
    q = np.random.RandomState(seed); a = np.sort(q.uniform(0, 360, sides) * .35 + np.arange(sides) * 360 / sides); rows, z = [], -1.5
    for i in range(steps):
        k = r * (1 - (1 - taper) * i / max(1, steps - 1)) * q.uniform(.92, 1.08); w = q.uniform(.85, 1.15, sides); top = high * (i + 1) / steps; rows += [(k * w * 1.05, np.full(sides, z)), (k * w, np.full(sides, top - .12)), (k * w * .9, np.full(sides, top))]; z = top
    rows.append((np.full(sides, .01), np.full(sides, high + .02))); v, f = polar(rows, a); return mesh(v, f, col, move(V(at)), ident=ident, name='pillar')


def ribbon(pts, wide, col, ident=FX, up=(0, 0, 1), glow=1.0):
    """A streak along a path, thin at its far end."""
    p = np.array(pts, float); d = np.gradient(p, axis=0); s = np.cross(d, up); s /= np.linalg.norm(s, axis=1)[:, None] + 1e-9; t = np.linspace(0, 1, len(p)); w = (wide * np.minimum(1, t * 1.25) ** 1.3)[:, None]; v = np.concatenate([p - s * w, p + s * w]); n = len(p); return mesh(v, [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], col, ident=ident, glow=glow, name='ribbon')


def trail(floor, at, way, back, bend, wide, col, lift=.12, n=40, **k):
    """The path a blade came along: at its end now, heading `way` (degrees), `back` long, turning by `bend` degrees over that."""
    pts, a, p = [], math.radians(way), V((at[0], at[1])); d = back / n
    for i in range(n): pts.append((p.x, p.y)); p = p - V((math.cos(a), math.sin(a))) * d; a -= math.radians(bend / n)
    return ribbon([(x, y, floor(x, y) + lift) for x, y in pts[::-1]], wide, col, **k)


def puffs(floor, at, way, n, seed, size=.45, long=2.4, col=(.8, .62, .42), spread=.5, high=.5):
    """A cloud of dust, thrown up behind something that goes `way`."""
    r = random.Random(seed); a = math.radians(way); d, s = V((math.cos(a), math.sin(a))), V((-math.sin(a), math.cos(a)))
    for i in range(n):
        t = (i / n) ** .8; q = V((at[0], at[1])) - d * long * t + s * r.uniform(-1, 1) * spread * (.4 + t); k = size * (1.1 - .55 * abs(t - .45)) * r.uniform(.6, 1.1); ball((q.x, q.y, floor(q.x, q.y) + k * .45 + r.random() * high * t), k, col)


def ball(at, r, col, ident=DUST, glow=0.0, squash=(1, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=3, radius=r); me = bpy.data.meshes.new('b'); bm.to_mesh(me); bm.free(); v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.array([tuple(p.vertices) for p in me.polygons]); return mesh(v.reshape(-1, 3) * squash, f, col, move(V(at)), smooth=True, ident=ident, glow=glow)


def lamp(group, kind, at, power, col=(1, 1, 1), to=None, size=.3):
    l = bpy.data.lights.new(group, kind); l.energy = power; l.color = col
    if kind == 'SUN': l.angle = size
    elif kind == 'AREA': l.size = size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new(group, l); o['group'] = group; o.location = at; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler()
    return o


def camera(at, to, fov, roll=0):
    s = bpy.context.scene; c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(c); c.location = at; c.rotation_euler = ((V(to) - V(at)).to_track_quat('-Z', 'Y').to_matrix().to_4x4() @ turn(z=roll)).to_euler(); c.data.angle = math.radians(fov); c.data.clip_end = 2000; c.data.clip_start = .05; s.camera = c
    return c


HIGH = {'Phoenix': (0.95, 0.88), 'Wyvern': (0.95, 0.82), 'Tortoise': (0.72, 0.78), 'Stag': (0.7, 0.78), 'Mammoth': (0.66, 0.84), 'Octopus': (0.70, 0.88)}
def fighter(floor, who, name, at, face, ring='Iron', tip='Flat', big=2.0, size=1.35, high=None, pitch=0, roll=0, t=None, lean=(0, 0), back=0):
    """A blade, and its beast over it, turned to `face` (degrees from +x). big: how much larger the beast is than today."""
    z = floor(*at); blade((*at, z), who, name, ring, tip, lean, 20 + 50 * who, size); h, s = HIGH[name]; h = h * size if high is None else high; a = math.radians(face)
    b = beast(name, MOMENT[name] if t is None else t, move((at[0] - math.cos(a) * back, at[1] - math.sin(a) * back, z + h)) @ turn(z=face + 90) @ turn(pitch, roll) @ Matrix.Scale(s * big, 4)); BEASTS.append(b.pass_index); return V((*at, z))


MOMENT = dict(Phoenix=2.0, Mammoth=.4, Wyvern=1.0, Tortoise=1.0, Stag=.8, Octopus=1.0)
BEASTS = []  # their idents, red's first
SPOTS = {}  # places the lettering wants to know about


# ---------------------------------------------------------------- the canyon
def canyon():
    """A bowl of rock on top of a mesa: walls in steps on both sides, nothing at all at the ends."""
    a = np.arange(512) * 360 / 512; s = a / 360 * 64; r0 = BIG + .55 * bump(s, 1) + .25 * bump(s * 3, 2)
    open_ = lambda mid, half: np.clip((half - np.abs((a - mid + 180) % 360 - 180)) / 5, 0, 1); w = 1 - np.clip(open_(97, 34) + open_(268, 58), 0, 1)
    rows, f = [], lambda r: .020 * r * r
    for r in (0, .5, 1, 1.5, 2, 3, 4, 5, 6, 7, 8, 9, 10): rows.append((r * (1 + 0 * a), f(r) + 0 * a))
    z = f(r0); rows += [(r0 - .15, z), (r0, z + .06 * (1 - w))]; r, top = r0, z
    for i, (step, high) in enumerate(((3.4, 2.0), (3.6, 3.6), (5.0, 4.6), (12, 6.5))):
        high = high * (1 + .25 * bump(s * .5 + 9, 11 + i)); wall = r + .18 + .10 * i; up = top + high; drop = -6.0 * (i + 1) ** 1.6; out = r + .35 + 1.0 * i
        mix = lambda p, q: p * w + q * (1 - w); rows += [(mix(wall, out), mix(up - .22, drop)), (mix(wall + .22, out + .2), mix(up, drop - .4))]; r = wall + step + 1.1 * bump(s * (1 + .4 * i) + 5, 21 + i) * (1 + .4 * i); rows.append((mix(r, out + .5), mix(up + .05, drop - 1))); top = up + .05
    v, q = polar(rows, a); mesh(v, q, (.5, .3, .2), ident=GROUND, name='ground')
    # a spine of rock that a blade can climb and jump off, and boulders to be thrown into
    for i, (x, y, k, h) in enumerate(((-1.8, 6.4, 1.1, 1.0), (-.4, 6.9, 1.2, 1.7), (1.2, 7.0, 1.3, 2.3), (2.9, 6.6, 1.2, 1.6), (4.3, 5.8, 1.0, .9))): pillar((x, y, f(math.hypot(x, y))), k, h, 40 + i, steps=2, taper=.86)
    for i, (x, y, k) in enumerate(((-6.6, 4.6, 1.15), (-7.7, 3.3, .7), (7.6, -3.0, .95), (8.4, -1.9, .55), (-5.2, -6.6, .8))): boulder((x, y, f(math.hypot(x, y)) + k * .25), k, 60 + i, squash=(1.1, 1, .85))
    # the arch behind it, and mesas out to the horizon
    n = 26; t = np.linspace(0, math.pi, n); mid = np.stack([17 + 7.5 * np.cos(t), 25 + 3 * np.cos(t), -4 + 17 * np.sin(t) ** .8], 1); k = 9; ring = []
    for i in range(n):
        d = V(mid[min(i + 1, n - 1)] - mid[max(i - 1, 0)]).normalized(); side = V((0, 1, 0)); u = d.cross(side).normalized(); wide = 1.9 + 1.5 * abs(math.cos(t[i])) + .35 * bump(i * 1.7, 71); ring += [tuple(V(mid[i]) + (side * math.cos(b) * 1.2 + u * math.sin(b)) * wide * (1 + .16 * bump(j * 3 + i * .5, 72))) for j in range(k) for b in [math.tau * j / k]]
    mesh(ring, [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(n - 1) for j in range(k)], (.4, .2, .1), ident=FAR, name='arch')
    for i, (x, y, r, h) in enumerate(((-30, 66, 8, 9), (-52, 100, 16, 19), (-20, 150, 13, 15), (24, 170, 20, 13), (62, 130, 17, 22), (-6, 330, 40, 16), (-130, 260, 40, 30), (130, 300, 50, 26))):
        q = 22; b = np.arange(q) * 360 / q; k = 1 + .22 * bump(np.arange(q) * 1.0, 80 + i); rows = [(r * 1.5 * k, np.full(q, -40.)), (r * 1.12 * k, np.full(q, h * .45)), (r * k, np.full(q, h * .55)), (r * .96 * k, np.full(q, h * 1.)), (np.full(q, .1), np.full(q, h * 1.0 + .1))]; v, g = polar(rows, b); mesh(v, g, (.4, .2, .1), move((x, y, 0)), ident=FAR + 1 + i, name='mesa')
    lamp('sun', 'SUN', (0, 0, 0), math.pi, to=(-.36, .62, -.62), size=0); bpy.context.scene['sun'] = (.36, -.62, .62)
    ledge = lambda deg, r: (r * math.cos(math.radians(deg)), r * math.sin(math.radians(deg)))
    return lambda x, y: f(math.hypot(x, y)), ledge


def stand(who, xy, face, name, big=2.3, z=None, **k):
    """A kid on whatever is under that spot. face: degrees from +x."""
    if z is None: bpy.context.view_layer.update(); hit, p, *_ = bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(), V((*xy, 60)), V((0, 0, -1))); z = p.z if hit else 0
    m = move((*xy, z)) @ turn(z=face + 90) @ Matrix.Scale(big, 4); kid(who, pose(**{**SHOUT[name], **k}), m); return V((*xy, z + 1.3 * big))


def canyon_play():
    f, on = canyon(); a, b = (-3.5, -1.6), (3.7, .9)
    fighter(f, 0, 'Wyvern', a, 18, 'Saw', 'Flat'); fighter(f, 1, 'Tortoise', b, 200, 'Rubber', 'Round')
    trail(f, a, 55, 9.0, 105, .34, lin(rgb(RED))); trail(f, b, 238, 9.0, 100, .34, lin(rgb(BLUE))); behind(f, a, 55, 3); behind(f, b, 238, 4)
    SPOTS['red'] = stand(0, on(149, 12.7), -48, 'attack'); SPOTS['blue'] = stand(1, on(31, 12.7), 228, 'defend')
    glows(f, a, b); camera((0, -19.5, 7.9), (0, 2.0, 3.6), 56)


def behind(f, at, way, seed, n=8, size=.42, long=2.0, far=1.1, col=(.8, .62, .42)):
    k = math.radians(way); puffs(f, (at[0] - math.cos(k) * far, at[1] - math.sin(k) * far), way, n, seed, size, long, col)


def glows(f, a, b, power=260): lamp('g0', 'POINT', (*a, f(*a) + 2.6), power, size=0); lamp('g1', 'POINT', (*b, f(*b) + 2.2), power, size=0)


def canyon_shout():
    """The wyvern dives, the tortoise has just been told to throw it back."""
    f, on = canyon(); a, b = (-1.75, -.55), (.55, .35)
    fighter(f, 0, 'Wyvern', a, 18, 'Saw', 'Flat', lean=(4, 13), big=2.1, high=2.5, pitch=22, roll=-16, back=1.2); fighter(f, 1, 'Tortoise', b, 200, 'Rubber', 'Round', lean=(-3, -10), big=2.1, high=1.05, pitch=-17, back=1.25)
    trail(f, a, 28, 8, 40, .40, lin(rgb(RED))); trail(f, b, 204, 6, -45, .36, lin(rgb(BLUE))); behind(f, a, 28, 5, 8, .34, 1.6, 1.0); behind(f, b, 204, 6, 7, .5, 2.0)
    m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); SPOTS['hit'] = V((*m, f(*m) + .45)); glows(f, a, b); camera((-1.9, -9.6, 2.9), (2.9, 1.0, 2.0), 72, 4)


def cut(who, name, at, face, eye, to, fov, roll=0, big=1.0, **k):
    """Only the one who shouts, close by."""
    kid(who, pose(**{**SHOUT[name], **k}), move(V(at)) @ turn(z=face + 90) @ Matrix.Scale(big, 4)); lamp('sun', 'SUN', (0, 0, 0), math.pi, to=(.62, .55, -.50), size=0); bpy.context.scene['sun'] = (-.62, -.55, .5); camera(eye, to, fov, roll)


# arms thrown out to where the blades are, over the edge of the panel
ATTACK = dict(lean=14, yaw=-30, tilt=5, head=(2, 0, 4), arms=((-.62, -.10, .80), (-.55, .05, .85), (.72, -.62, -.10), (-.10, .62, .75)))
COUNTER = dict(lean=10, yaw=24, tilt=-4, head=(2, 2, -5), arms=((-.72, -.62, -.05), (.10, .70, .70), (.80, .16, .58), (.72, .20, .66)))
def canyon_cut(): cut(1, 'counter', (.70, .05, 0), 232, (-.02, -1.62, .74), (.10, 0, .84), 64, -5, **COUNTER)


# ---------------------------------------------------------------- the volcano
def volcano():
    """Columns of black stone in a sea of lava. Some have sunk, some stand up out of the floor."""
    R, r_ = .98, np.random.RandomState(4); f = lambda r: .020 * r * r; ring = np.arange(6) * 60; v, q, n = [], [], 0; pools = ((-1.6, 6.2, 1.5), (6.3, -4.6, 1.5), (-7.4, -3.6, 1.2)); up = ((2.6, 5.6, 1.1), (3.9, 5.0, .7), (-6.4, 3.2, 1.0), (-5.0, 4.0, .6))
    tops = {}
    for i in range(-14, 15):
        for j in range(-16, 17):
            x, y = i * 1.5 * R, (j + (i % 2) * .5) * math.sqrt(3) * R; r = math.hypot(x, y); a = math.degrees(math.atan2(y, x)); wob = r + .9 * bump(np.array([a / 360 * 64]), 5)[0]
            if r > 15.5 or any(math.hypot(x - p, y - k) < w for p, k, w in pools): continue
            sector = max(np.clip((31 - abs((a - m + 180) % 360 - 180)) / 6, 0, 1) for m in (152, 28)); z = f(min(r, 11)) + r_.uniform(-.03, .03)
            if wob > 10.6:
                if sector > .3: z += (2.5 + r_.uniform(-.05, .05) if wob < 13.8 else 4.2 + r_.uniform(0, 3.2)) * min(1, sector + .2)
                elif wob > 12.4 or r_.rand() < .25: continue
                else: z -= r_.uniform(.35, 1.9)
            for p, k, h in up:
                if math.hypot(x - p, y - k) < .9: z += h
            c = .955 * R; e = .87 * R
            for k, zz in ((c, -3.0), (c, z - .09), (e, z)): v += [(x + k * math.cos(math.radians(t)), y + k * math.sin(math.radians(t)), zz) for t in ring]
            for s in range(6): p = (s + 1) % 6; q += [(n + s, n + p, n + 6 + p, n + 6 + s), (n + 6 + s, n + 6 + p, n + 12 + p, n + 12 + s)]
            q.append(tuple(n + 12 + s for s in range(6))); n += 18
    mesh(v, q, (.1, .09, .12), ident=GROUND, name='columns')
    mesh([(-900, -200, -1.7), (900, -200, -1.7), (900, 1600, -1.7), (-900, 1600, -1.7)], [(0, 1, 2, 3)], (1, .3, .02), ident=LAVA, name='lava')
    for i, (x, y, k, h) in enumerate(((-24, 24, 2.6, 8), (-19, 33, 2.0, 5), (27, 30, 3.0, 10), (21, 40, 2.0, 5.5), (-46, 60, 6, 17), (50, 66, 6, 18), (-30, 80, 4, 9), (34, 95, 5, 9))): pillar((x, y, -1.7), k, h, 90 + i, ident=FAR + i, steps=4, taper=.35)
    q = 40; b = np.arange(q) * 360 / q; k = 1 + .10 * bump(np.arange(q) * 1.6, 97); rows = [(125 * k, np.full(q, -2.)), (74 * k, np.full(q, 11.)), (40 * k, np.full(q, 26.)), (20 * k, 39. + 3 * bump(np.arange(q) * 2.0, 98)), (14 * k, np.full(q, 34.))]; w, g = polar(rows, b); mesh(w, g, (.1, .08, .1), move((14, 420, 0)), ident=FAR + 9, name='cone'); SPOTS['summit'] = V((14, 420, 39))
    lamp('sun', 'SUN', (0, 0, 0), math.pi, to=(-.40, .60, -.60), size=0); bpy.context.scene['sun'] = (.40, -.60, .60)
    return lambda x, y: f(min(11, math.hypot(x, y))), lambda deg, r: (r * math.cos(math.radians(deg)), r * math.sin(math.radians(deg)))


SMOKE = (.45, .40, .5)
def volcano_play():
    f, on = volcano(); a, b = (-3.3, -1.2), (3.6, 1.1)
    fighter(f, 0, 'Phoenix', a, 18, 'Saw', 'Flat'); fighter(f, 1, 'Octopus', b, 205, 'Iron', 'Round')
    trail(f, a, -28, 9.0, -100, .34, lin(rgb(RED))); trail(f, b, 120, 9.0, 100, .34, lin(rgb(BLUE))); behind(f, a, -28, 3, col=SMOKE); behind(f, b, 120, 4, col=SMOKE)
    SPOTS['red'] = stand(0, on(150, 12.3), -48, 'counter'); SPOTS['blue'] = stand(1, on(30, 12.3), 228, 'flee')
    glows(f, a, b); camera((0, -19.5, 7.9), (0, 2.0, 3.6), 56)


def volcano_shout():
    """The octopus breaks away, the phoenix after it."""
    f, on = volcano(); a, b = (-2.9, -1.0), (1.35, 1.3)
    fighter(f, 0, 'Phoenix', a, 24, 'Saw', 'Flat', lean=(4, 13), big=2.1, high=2.3, pitch=12, roll=-14, back=.4); fighter(f, 1, 'Octopus', b, 215, 'Iron', 'Round', lean=(6, 12), big=1.9, high=1.2, pitch=14)
    trail(f, a, 24, 8, 30, .40, lin(rgb(RED))); trail(f, b, 40, 7, 95, .36, lin(rgb(BLUE))); behind(f, a, 24, 5, 9, .5, 2.6, col=SMOKE); behind(f, b, 40, 6, 9, .5, 2.4, col=SMOKE)
    SPOTS['hit'] = V((*b, f(*b) + .5)); glows(f, a, b); camera((-2.6, -9.4, 3.0), (2.9, 1.0, 2.2), 74, -4)


def volcano_cut(): cut(1, 'flee', (.74, .05, 0), 240, (-.02, -1.62, .74), (.10, 0, .84), 64, -5, lean=-4, yaw=26, tilt=-5, head=(-4, 2, 6), arms=((-.80, .45, .30), (-.35, .85, .35), (.88, -.10, .40), (.75, .18, .62)))


SHOTS = {f'{p}-{k}': globals()[f'{p}_{k}'] for p in ('canyon', 'volcano') for k in ('play', 'shout', 'cut')}


def shoot(name, scale, sub=2):
    """Everything about every spot of the picture, and each light by itself on white."""
    import OpenEXR
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; Wd, Hg = int(1920 * scale) // 2 * 2, int(1080 * scale) // 2 * 2; s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('THREADS', 4))
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'; s.view_settings.view_transform = 'Raw'; vl = s.view_layers[0]; vl.use_pass_normal = vl.use_pass_z = vl.use_pass_position = vl.use_pass_object_index = True
    for a in ('alb', 'own'): q = vl.aovs.add(); q.name = a; q.type = 'COLOR'
    w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (0, 0, 0, 1); s.cycles.max_bounces = 0; lamps = [o for o in s.objects if o.type == 'LIGHT']; out = {}
    def go(tag, size, samples, keep):
        s.render.resolution_x, s.render.resolution_y = size; s.cycles.samples = samples; s.cycles.use_denoising = samples > 1; s.cycles.pixel_filter_type = 'BOX' if samples == 1 else 'BLACKMAN_HARRIS'; s.cycles.filter_width = .01 if samples == 1 else 1.5; f = os.path.join(W, f'{name}_{tag}.exr'); s.render.filepath = f; bpy.ops.render.render(write_still=True); ch = {}
        for part in OpenEXR.File(f, separate_channels=True).parts:
            for k, v in part.channels.items(): ch[k] = np.asarray(v.pixels, np.float32)
        os.remove(f); get = lambda *e: np.stack([next(v for k, v in ch.items() if k.endswith(q)) for q in e], -1).squeeze()
        for k, e in keep.items(): out[k] = get(*e)
    for o in lamps: o.hide_render = True
    go('a', (Wd * sub, Hg * sub), 1, dict(alb=('alb.R', 'alb.G', 'alb.B'), own=('own.R',), n=('Normal.X', 'Normal.Y', 'Normal.Z'), p=('Position.X', 'Position.Y', 'Position.Z'), z=('Depth.Z',), id=('Object Index.X',)))
    fx = [o for o in s.objects if o.type == 'MESH' and o.pass_index >= FX and o.pass_index < DUST]
    for o in fx: o.hide_render = True
    white = bpy.data.materials.new('white'); white.use_nodes = True; b = white.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (1, 1, 1, 1); b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0; vl.material_override = white
    for g in dict.fromkeys(o['group'] for o in lamps):  # hard light, spot for spot with the rest
        for o in lamps: o.hide_render = o['group'] != g
        go('l' + g, (Wd * sub, Hg * sub), 1, {'l_' + g: ('Combined.G',)})
    for o in lamps: o.hide_render = True
    bg.inputs[0].default_value = (1, 1, 1, 1); go('sky', (Wd, Hg), 12, {'l_sky': ('Combined.G',)})
    c = s.camera; out['cam'] = np.array(c.matrix_world, np.float32); out['fov'] = np.array(c.data.angle); out['sun'] = np.array(s.get('sun', (0, 0, 1)), np.float32)
    out['beasts'] = np.array(BEASTS)
    from bpy_extras.object_utils import world_to_camera_view
    for k, p in SPOTS.items(): q = world_to_camera_view(s, c, V(p)); out['at_' + k] = np.array((q.x * 1920, (1 - q.y) * 1080))
    np.savez(os.path.join(W, name + '.npz'), **out)


if __name__ == '__main__':
    import time
    t = time.time(); new(); SHOTS[sys.argv[1]](); print('built %.0f s' % (time.time() - t), flush=True); shoot(sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 1); print('done %.0f s' % (time.time() - t), flush=True)

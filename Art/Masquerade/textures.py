"""Paints what the ball needs that the museum (../Heist/textures.py) doesn't have: python3 textures.py [damask portrait menu]

  Damask.png     the pattern on the walls, grey, smoothness in alpha
  Portrait.png   the painting that guests study: one of the guests, posed and painted over
  Menu0-2.png    the picture on the menu: the room, the crowd, and whoever stands in front
"""
import sys
from PIL import Image, ImageDraw, ImageFilter
from base import *


def damask():
    n = 2048
    im = Image.new('L', (n, n), 0)
    d = ImageDraw.Draw(im)

    def leaf(cx, cy, a, long, wide, fill=255):
        pts = []
        for i in range(41):
            t = i / 40
            w = wide * math.sin(math.pi * t ** 0.75) * (1 - 0.15 * t)
            pts.append((t, w))
        way, side = (math.sin(a), -math.cos(a)), (math.cos(a), math.sin(a))
        p = [(cx + way[0] * t * long + side[0] * w, cy + way[1] * t * long + side[1] * w) for t, w in pts] + [(cx + way[0] * t * long - side[0] * w, cy + way[1] * t * long - side[1] * w) for t, w in reversed(pts)]
        for ox in (-n, 0, n):
            for oy in (-n, 0, n): d.polygon([(x + ox, y + oy) for x, y in p], fill=fill)

    def dot(cx, cy, r, fill=255):
        for ox in (-n, 0, n):
            for oy in (-n, 0, n): d.ellipse((cx + ox - r, cy + oy - r, cx + ox + r, cy + oy + r), fill=fill)

    def flower(cx, cy):
        k = n / 1024
        for s in (-1, 1):  # the stems, which join up into a net of ogees
            pts = [(cx + s * k * 128 * (1 - math.cos(math.pi * t / 24)), cy + k * (-250 + 512 * t / 24)) for t in range(25)]
            for (xa, ya), (xb, yb) in zip(pts, pts[1:]):
                for ox in (-n, 0, n):
                    for oy in (-n, 0, n): d.line((xa + ox, ya + oy, xb + ox, yb + oy), fill=255, width=int(11 * k))
            for t in range(3, 24, 3):
                x, y = pts[t]
                leaf(x, y, s * (0.9 if t % 2 else 2.3), 62 * k, 15 * k); leaf(x, y, -s * (0.7 if t % 2 else 2.2), 50 * k, 13 * k)
        for a in (-1.25, -0.85, -0.42, 0, 0.42, 0.85, 1.25): leaf(cx, cy + 50 * k, a, (178 - 36 * abs(a)) * k, 33 * k)
        for a in (-1.05, -0.63, -0.21, 0.21, 0.63, 1.05): leaf(cx, cy + 50 * k, a, (120 - 20 * abs(a)) * k, 13 * k, 0)
        for a in (-2.6, -2.1, 2.1, 2.6): leaf(cx, cy + 44 * k, a, 96 * k, 22 * k)
        dot(cx, cy + 50 * k, 30 * k); dot(cx, cy + 50 * k, 17 * k, 0); dot(cx, cy + 50 * k, 8 * k)
        for i in range(-2, 3): dot(cx + i * 34 * k, cy + (-168 + abs(i) * 26) * k, 8 * k)
    for x, y in ((0.25, 0.25), (0.75, 0.25), (0.0, 0.75), (0.5, 0.75)): flower(x * n, y * n)
    m = np.asarray(im.filter(ImageFilter.GaussianBlur(1.6)).resize((1024, 1024), Image.LANCZOS), np.float32) / 255
    y, x = np.mgrid[0:1024, 0:1024]
    weave = 0.012 * np.sin(y * math.pi / 2) + 0.02 * np.sin(x * math.pi / 2 + y * math.pi) * m
    grey = 0.44 + 0.17 * m + weave
    a = 0.35 + 0.4 * m
    out = np.stack([grey, grey, grey, a], -1)
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Damask.png'), optimize=True)


def painted(a, r=4):
    """Kuwahara's filter: every spot takes the colour of the calmest patch beside it, which looks like brush strokes."""
    from scipy.ndimage import uniform_filter
    size = r + 1
    lum = a.mean(-1)
    mean = np.stack([uniform_filter(a[..., c], size) for c in range(3)], -1)
    var = uniform_filter(lum * lum, size) - uniform_filter(lum, size) ** 2
    s = r // 2 + 1
    best, low = None, None
    for dy in (-s, s):
        for dx in (-s, s):
            m, v = np.roll(mean, (dy, dx), (0, 1)), np.roll(var, (dy, dx), (0, 1))
            if best is None: best, low = m.copy(), v.copy()
            else:
                k = v < low
                best[k] = m[k]; low[k] = v[k]
    return best


def lamp(sc, p, aim, power, size, color):
    l = bpy.data.lights.new('l', 'AREA'); l.energy, l.size, l.color = power, size, color
    o = bpy.data.objects.new('l', l); o.location = p
    o.rotation_euler = (Vector(aim) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)


def eye(sc, p, aim, fov):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle = p, math.radians(fov)
    cam.rotation_euler = (Vector(aim) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
    return cam


def place(g, m, hide=('Aim',)):
    g.bins = {k: v for k, v in g.bins.items() if k[0] not in hide}
    root, made = g.objects(); root.matrix_world = m
    return made


def portrait():
    import guests
    kit.clear()
    sc = bpy.context.scene
    place(guests.finished(guests.Cigna, 1.8), at((0, 0, 0), (0, 0, 24)))
    back = kit.Model('back'); back.quad([(-4, 1.4, -1), (4, 1.4, -1), (4, 1.4, 4), (-4, 1.4, 4)], 'Fabric', '#3a4a2e'); back.objects()
    lamp(sc, (-1.7, -2.2, 3.0), (0, 0, 1.4), 170, 0.7, (1, 0.86, 0.66)); lamp(sc, (2.2, -0.6, 1.8), (0, 0, 1.4), 22, 1.2, (0.6, 0.7, 1))
    kit.render(os.path.join(WORK, 'portrait.png'), eye(sc, (0.05, -3.5, 1.62), (0.02, 0, 1.38), 24), (1024, 852), 40, (0.01, 0.01, 0.01), 0.3)
    a = np.asarray(Image.open(os.path.join(WORK, 'portrait.png')).convert('RGB'), np.float32) / 255
    a = painted(painted(np.pad(a, ((16, 16), (16, 16), (0, 0)), 'edge'), 8), 5)[16:-16, 16:-16]
    y, x = np.mgrid[0:852, 0:1024]
    v = 1 - 0.75 * np.clip(((x / 512 - 1) ** 2 + (y / 426 - 1) ** 2) / 1.7, 0, 1) ** 1.4
    grain = np.random.default_rng(2).normal(0, 0.012, (852, 1024, 1))
    a = np.clip(a * v[..., None] * (1.06, 0.98, 0.84) + grain, 0, 1)
    Image.fromarray((a * 255).astype(np.uint8)).save(os.path.join(OUT, 'Portrait.png'), optimize=True)


MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle


def menu(size=MENU, samples=72):
    """Three pictures from the same eye, so that they fit on top of each other however little they are moved."""
    import ball, guests
    from bpy_extras.object_utils import world_to_camera_view
    kit.clear()
    sc = bpy.context.scene
    for m in (ball.Still(), ball.Flowers()): m.objects()

    def guest(i, x, y, yaw):  # yaw: 0 looks at the camera, in degrees
        return place(guests.finished(guests.LOOKS[i], 3.0 if y < -4 else 0.8), at(spot(x, y), (0, 0, 180 + yaw)))
    crowd = [(2, -2.2, 0.6, 30), (3, 1.9, 0.2, -40), (0, 0.2, 1.8, 160), (4, -0.9, 0.9, -30), (1, 1.0, 2.6, 20), (2, 3.0, 2.4, 60), (0, -3.4, 2.4, -20), (4, 2.6, 3.8, 10), (3, -1.9, 3.6, 40), (1, -4.4, 4.4, 0)]
    layers = [[o for g in crowd for o in guest(*g)],
              [o for g in ((1, -1.22, -3.1, 24), (3, 1.25, -3.2, -28), (2, 0.06, -2.5, -8)) for o in guest(*g)],
              [o for g in ((0, -0.47, -5.45, 20), (4, 0.5, -5.55, -24)) for o in guest(*g)]]
    for x, y in ball.CHANDELIERS: lamp(sc, spot(x, y, 5.1), spot(x, y, 0), 900, 1.6, (1, 0.72, 0.45))
    lamp(sc, spot(-2.4, -8.6, 3.2), spot(0, -5, 1.4), 150, 1.2, (1, 0.84, 0.66)); lamp(sc, spot(2.6, -4.2, 3.4), spot(0.4, -5.4, 1.5), 90, 0.8, (0.75, 0.82, 1))
    cam = eye(sc, spot(0, -9.3, 1.78), spot(0, -5.4, 1.42), 27)
    cam.data.dof.use_dof, cam.data.dof.focus_distance, cam.data.dof.aperture_fstop = True, 3.85, 0.9
    bpy.context.view_layer.update()
    for o in layers[2]:
        if o.name.startswith('Head'):
            for s in (-1, 1):
                p = world_to_camera_view(sc, cam, o.matrix_world @ (guests.HEAD + Vector((s * 0.045, -0.125, 0.018))))
                print(f'eye at {(p.x - 0.5) * 330:.0f}, {(0.5 - p.y) * 330:.0f}', flush=True)
    everyone = [o for l in layers for o in l]
    room = [o for o in bpy.data.objects if o.type == 'MESH' and o not in everyone]
    for i, l in enumerate(layers):
        for o in everyone: o.visible_camera = o in l
        for o in room: o.visible_camera = i == 0
        for j, k in enumerate(layers):  # nobody is in anybody's picture but the ones behind them
            for o in k: o.hide_render = j > i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'), cam, (size, size), samples, (0.01, 0.01, 0.02), 0.15)


ALL = dict(damask=damask, portrait=portrait, menu=menu)
if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: ALL[n](); print(n, flush=True)

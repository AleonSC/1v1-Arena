"""Red, Blue, the can and what flies about in Kick the Can. python3 models.py  ->  Assets/Resources/Tin/Things.bytes

A kid is one mesh that the game bends, like Pop 'Em's (Art/Fair/toons.py): bone 0 the chest (its middle is the hips), 1 the shorts, 2 the head, 3 and 4 the
hands, 5 and 6 the feet; limbs 0 and 1 the arms, 2 and 3 the legs, where z is how far along it is. part: a piece of a face, by the numbers in PART.
"""
from shapes import *
PART = dict(open=1, shut=2, cross=3, grin=4, oh=5, sly=6, grit=7)
RED, BLUE, WHITE, INK = C('d8261c'), C('2257d2'), C('f6f1e6'), C('17120f')


def put_part(n): return put(part=PART[n])


def shoe(c):
    """Seen from below more often than any other shoe."""
    white = C('f2ecdf')
    ball((0, .075, -.004), .1, c, (.84, 1.5, .72), n=18); ball((0, -.05, .045), .086, c, (.86, 1.05, 1.0), n=14)
    lathe([(.07, -.004), (.094, .0), (.097, .018), (.088, .036)], white, (0, .05, -.082), s=(.94, 1.78, 1), n=22); ball((0, .195, -.02), .066, white, (1.1, .7, .75), n=14)
    for i in range(7): y = -.085 + i * .046; box((0, y, -.092), (.155 * math.sqrt(max(.1, 1 - ((y - .05) / .19) ** 2)), .026, .02), c)
    for i in range(3): tube([(-.042, .05 + i * .036, .066 - i * .010), (0, .052 + i * .036, .083 - i * .011), (.042, .05 + i * .036, .066 - i * .010)], .009, white, each=3, n=5)


def head(skin, hair, hat, own):
    S, H, WH = C(skin), C(hair), C('fbf8f0')
    ball((0, 0, 0), .25, S, (1, .97, .96), n=26); [ball((q * .248, -.01, -.02), .056, S, (.5, 1, 1.1), n=10) for q in (-1, 1)]
    lathe([(.26 * math.sin(math.radians(a)), .26 * math.cos(math.radians(a))) for a in range(118, -1, -10)], H, (0, -.028, .014), (26, 0, 0), n=22, sharp=80)
    if hat == 'cap':  # back to front
        lathe([(.272 * math.sin(math.radians(a)), .25 * math.cos(math.radians(a))) for a in range(90, -1, -10)], own, (0, -.01, .065), (8, 0, 0), n=24, sharp=80)
        with at((0, -.2, .08), (12, 0, 0)): lathe([(.19, 0), (.2, .012), (.19, .026)], own, s=(1, .85, 1), n=22)
        ball((0, -.03, .32), .028, own, n=8)
        for i in range(4): ball((-.09 + i * .06, .219, .091), .034, H, (1, .7, 1.1), (0, -18, 0), n=8)
    else:
        lathe([(.276 * math.sin(math.radians(a)), .27 * math.cos(math.radians(a))) for a in range(90, -1, -10)], own, (0, -.01, .065), (7, 0, 0), n=24, sharp=80)
        torus((0, 0, .079), .26, .034, WH, (-7, 0, 0), n=26, k=7); ball((0, -.045, .37), .066, WH, n=12)
        for i in range(5): ball((-.14 + i * .07, .186 - abs(i - 2) * .011, .046), .042, H, (1, .7, 1.2), n=8)
    for q in (-1, 1):
        with put_part('open'):
            ball((q * .086, .2, 0), .066, WH, (.92, .55, 1.15), n=14); ball((q * .080, .234, -.004), .030, INK, (1, .4, 1.15), n=10); ball((q * .080 + .010, .245, .010), .008, WH, n=6)
        with put_part('shut'): tube([(q * .15, .195, .0), (q * .086, .237, -.024), (q * .03, .24, .0)], .012, INK, each=4, n=5)
        with put_part('cross'): [box((q * .086, .236, 0), (.12, .02, .024), INK, (0, a, q * -14)) for a in (45, -45)]
        tube([(q * .14, .2, .108), (q * .09, .224, .124), (q * .036, .232, .106)], .013, H, each=4, n=6)
        ball((q * .142, .176, -.07), .036, C('e88a78'), (1, .35, .7), (0, 0, -q * 38), n=10)
    ball((0, .256, -.05), .03, S, (1.1, 1, .9), n=10)
    mouth, tongue = C('5a1512'), C('e0655a')
    with put_part('grin'): ball((0, .213, -.118), .083, mouth, (1, .42, .56), (12, 0, 0), n=16); box((0, .243, -.092), (.11, .018, .022), WH, (16, 0, 0)); ball((0, .233, -.146), .036, tongue, (1.1, .5, .5), n=8)
    with put_part('oh'): ball((0, .218, -.128), .05, mouth, (1, .5, 1.25), n=12); ball((0, .238, -.158), .026, tongue, (1.1, .4, .6), n=8)
    with put_part('sly'): tube([(-.09, .212, -.1), (-.02, .24, -.122), (.065, .224, -.1), (.105, .2, -.066)], .013, mouth, each=5, n=6)
    with put_part('grit'): ball((0, .213, -.12), .072, WH, (1.15, .4, .5), n=12); box((0, .2425, -.12), (.15, .006, .009), mouth); [box((x, .242, -.12), (.007, .006, .05), mouth) for x in (-.045, 0, .045)]


def hand(side, skin):
    S = C(skin); r = .062
    ball((0, 0, 0), r, S, (1, .85, 1), n=12)
    for k in (-1, 0, 1): ball((k * r * .62, .01, r * .95), r * .42, S, (.95, 1, 1.5), (0, k * 18, 0), n=8)
    ball((side * r * .95, .01, r * .1), r * .40, S, (1, 1, 1.5), (0, side * 55, 0), n=8)


def kid(name, own, pants, skin, hair, hat, sole):
    S = C(skin); P = C(pants); W_ = WHITE
    with shape(name):
        with put(bone=0):
            lathe([(.12, -.045), (.214, -.04), (.216, .08), (.202, .2), (.17, .34), (.1, .45), (.06, .49)], own, s=(1, .84, 1), n=22, sharp=80); torus((0, 0, .47), .078, .024, W_, n=18, k=6); cyl((0, 0, .42), (0, 0, .58), .056, S)
        with put(bone=1): lathe([(.07, -.13), (.17, -.1), (.19, -.03), (.185, .0)], P, s=(1, .86, 1), n=20, sharp=80)
        with put(bone=2): head(skin, hair, hat, own)
        for i, q in ((3, 1), (4, -1)):
            with put(bone=i): hand(q, skin)
        for i in (5, 6):
            with put(bone=i): shoe(sole)
        for i in range(4):
            k = 14
            with put(limb=(i,)):
                if i < 2:
                    lathe([(.043, j / k) for j in range(k + 1)], S, n=10, sharp=80)
                    lathe([(.01, .0), (.074, .01), (.08, .12), (.078, .26), (.082, .40), (.05, .405)], own, n=14, sharp=70)
                else:
                    lathe([(.052, .3 + .7 * j / k) for j in range(k + 1)], S, n=10, sharp=80)
                    lathe([(.02, .0), (.092, .01), (.092, .12), (.094, .24), (.098, .36), (.104, .5), (.06, .505)], P, n=14, sharp=70)
                    lathe([(.05, .70), (.061, .71), (.06, .8), (.058, .9), (.056, 1.)], W_, n=12, sharp=70); lathe([(.05, .735), (.066, .74), (.066, .765), (.05, .77)], own, n=12, sharp=80)


def can(name, dents):
    """Lies along z, with its middle at 0. Its label is painted on, letters and all."""
    r, h = .14, .35
    def out(p):
        a, z, R = math.atan2(p[1], p[0]), p[2] / h + .5, math.hypot(p[0], p[1])
        for da, dz, size, deep in dents:
            q = math.hypot(((a - da + math.pi) % math.tau - math.pi) * r, (z - dz) * h) / (size * h)
            if q < 1: R -= deep * r * (1 - q * q) ** 2 * (R / r)
        return (R * math.cos(a), R * math.sin(a), p[2])
    green, cream, gold, dark, tin = C('3e8e48', SHINY), C('f6e8c4', SHINY), C('e8a828', SHINY), C('2c241c', SHINY), C('d2d4d6', METAL)
    with shape(name):
        s = kit.now[0]
        lathe([(r, (z / 28 - .5) * h) for z in range(29)], green, n=56, caps=False, sharp=80)
        def band(z0, z1, m, lift): lathe([(r + lift, (z0 + (z1 - z0) * i / 4 - .5) * h) for i in range(5)], m, n=56, caps=False, sharp=80)
        band(.0, .13, cream, .0012); band(.87, 1., cream, .0012); band(.13, .155, gold, .0014); band(.845, .87, gold, .0014)
        # Three ovals with its name, laid flat and then wound round
        def wind(x, z, lift): a = x / r; return ((r + lift) * math.cos(a), (r + lift) * math.sin(a), z)
        def patch(fn, m, lift, face=1):
            v, f = fn; add([wind(x, z, lift) for x, z in v], f, m, sharp=80)
        def oval(cx, sx, sz, rings=5, n=30):
            v = [(cx, 0)] + [(cx + sx * j / rings * math.cos(i / n * math.tau), sz * j / rings * math.sin(i / n * math.tau)) for j in range(1, rings + 1) for i in range(n)]
            f = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + (j - 1) * n + i, 1 + j * n + i, 1 + j * n + (i + 1) % n, 1 + (j - 1) * n + (i + 1) % n) for j in range(1, rings) for i in range(n)]; return v, f
        for k in range(3):
            cx = (k + .5) * math.tau * r / 3; patch(oval(cx, .127, .084), gold, .0016); patch(oval(cx, .121, .078), cream, .0021); patch(letters('BEANS', .105, cx, .0), dark, .0028); patch(letters('NET WT. 15 OZ', .026, cx, .152), green, .0028)
        for i in range(len(s.v)): s.v[i] = np.array([out(p) for p in s.v[i]])
        for z in (-h / 2, h / 2): torus((0, 0, z), r * 1.0, r * .06, tin, n=36, k=7)
        lathe([(r * .98, h * .47), (r * .9, h * .465), (r * .88, h * .48), (r * .5, h * .48), (r * .48, h * .47), (.001, h * .47)], tin, n=36, caps=False); lathe([(.001, -h * .47), (r * .5, -h * .47), (r * .9, -h * .465), (r * .98, -h * .47)], tin, n=36, caps=False)
        torus((0, .05, h * .487), .028, .006, tin, n=14, k=5)


def letters(text, size, cx, cz):
    """Words as triangles, cut small enough to be wound round something."""
    import bpy, bmesh
    c = bpy.data.curves.new('t', 'FONT'); c.body = text; c.size = size; c.font = bpy.data.fonts.load(os.path.join(kit.FONTS, 'Bangers-Regular.ttf'), check_existing=True); c.align_x = c.align_y = 'CENTER'; c.resolution_u = 2
    o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); d = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    b = bmesh.new(); b.from_mesh(d); bmesh.ops.triangulate(b, faces=b.faces)
    for x in np.arange(-.2, .2, .012): bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(x, 0, 0), plane_no=(1, 0, 0))
    bmesh.ops.triangulate(b, faces=b.faces); b.verts.index_update(); xs = [p.co.x for p in b.verts]; mid = (min(xs) + max(xs)) / 2
    v = [(p.co.x - mid + cx, p.co.y + cz) for p in b.verts]; f = []
    for q in b.faces:
        i = [p.index for p in q.verts]; A, B_, C_ = (v[k] for k in i); s = (B_[0] - A[0]) * (C_[1] - A[1]) - (B_[1] - A[1]) * (C_[0] - A[0])
        if abs(s) > 1e-9: f.append(tuple(i) if s > 0 else tuple(i[::-1]))
    return v, f


def camcorder(name):
    """What each of them holds. The lens looks along y, and 0 is in the middle of it."""
    dark, grey, black, glass = C('2b2c31'), C('8d9096'), C('0e0e11', SHINY), C('27365c', SHINY)
    with shape(name):
        box((0, 0, 0), (.088, .20, .115), dark); box((0, -.012, .064), (.060, .15, .020), grey); box((0, -.108, -.004), (.074, .030, .092), black)
        cyl((0, .09, .004), (0, .150, .004), .047, black); torus((0, .150, .004), .043, .009, grey, (90, 0, 0), n=20, k=6); ball((0, .146, .004), .036, glass, (1, .35, 1), n=14)
        cyl((.022, -.15, .080), (.022, -.03, .080), .021, black); torus((.022, -.15, .080), .020, .007, dark, (90, 0, 0), n=14, k=5)
        ball((-.026, .102, .040), .011, C('ff3a2c', GLOW), n=8); box((.0455, -.01, .012), (.003, .11, .022), C('e8a828'))


if __name__ == '__main__':
    kid('Red', RED, '3d5478', 'e8b48c', '5a3018', 'cap', C('c92a20')); kid('Blue', BLUE, '6d5d42', '9c613c', '17110f', 'beanie', C('2757c4'))
    can('Can', [(-1.2, .5, .6, .16), (2.0, .75, .35, .12)]); can('Can1', [(-1.2, .5, .62, .30), (2.0, .75, .4, .22), (.6, .3, .45, .24)]); can('Can2', [(-1.2, .45, .7, .42), (2.0, .7, .5, .36), (.5, .3, .5, .36), (3.6, .25, .4, .3), (-2.4, .8, .4, .25)])
    camcorder('Camcorder')
    with shape('Bit'): ball((0, 0, 0), 1, C('ffffff'), n=8)
    with shape('Rod'): lathe([(1, 0), (1, 1)], C('f6efdc'), n=7)
    with shape('Star'): poly(star(1, .45, 5), .35, C('ffd23c', GLOW), (0, -.17, 0))
    with shape('Sky'):  # from inside
        ball((0, 0, 0), 1, C('ffffff'), n=36); s = kit.now[0]; s.f = [f[:, ::-1] for f in s.f]
    made = {n: coloured(n) for n in kit.LIBRARY}; write(os.path.join(MADE, 'Things.bytes'), made)
    print({n: (len(m[0]), m[4].size // 3) for n, m in made.items()}, os.path.getsize(os.path.join(MADE, 'Things.bytes')))

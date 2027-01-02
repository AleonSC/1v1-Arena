"""The landers and the astronauts: Apollo's, the silent film's and the cardboard ones."""
from kit import *

# ================================================================== Apollo
def lm(M, trim):
    """Two groups, (upper, lower). The ladder faces -y. Stands on z = 0, about 7 m tall."""
    c, s = math.cos, math.sin
    with group() as low:
        R, z0, z1 = 2.25, 1.35, 3.0
        def ring(r, z): return [(r * c(a) , r * s(a), z) for k in range(4) for a in (k * math.pi / 2 - .52, k * math.pi / 2 + .52)]
        hull(ring(R, z0) + ring(R, z1), M['gold'], .03)
        hull(ring(R + .03, z1 - .12) + ring(R + .03, z1 + .02), M['dark'], .02); hull(ring(R + .02, z0 - .03) + ring(R + .02, z0 + .1), M['black'], .02)
        for k in range(8):                                  # panels in the sides
            a = k * math.pi / 4 - math.pi / 2; wide = k % 2 == 0; d = R * c(.52) if wide else R * c(math.pi / 4 - .52)
            w = 2 * R * (s(.52) if wide else s(math.pi / 4 - .52)) - .16
            for j, h in enumerate((.62, .68)):
                box((w, .05, h), (d * c(a), d * s(a), z0 + .5 + j * .72), M[('gold', 'gold', 'black', 'orange', 'gold', 'gold', 'dark', 'gold')[(k + j * 3) % 8]], (0, 0, a + math.pi / 2), .015)
        lathe([(.32, 1.4), (.36, 1.2), (.6, .85), (.76, .5), (.74, .5), (.56, .85), (.3, 1.2)], M['bell'])
        for k in range(4):
            a = k * math.pi / 2; d = V((c(a), s(a), 0)); t = V((-s(a), c(a), 0)); up = V((0, 0, 1))
            top = d * 2.15 + up * 2.95; foot = d * 4.15 + up * .28; knee = top.lerp(foot, .56)
            tube(top, knee, .11, M['gold']); tube(knee, foot, .075, M['orange']); tube(top.lerp(foot, .5), top.lerp(foot, .6), .13, M['black'])
            for q in (-1, 1):
                tube(d * 1.95 + t * 1.12 * q + up * 1.42, knee, .055, M['gold']); tube(d * 1.95 + t * 1.12 * q + up * 2.9, top.lerp(foot, .3), .045, M['dark'])
            lathe([(0, .02), (.3, 0), (.46, .09), (.5, .17), (.47, .18), (.3, .08), (0, .1)], M['orange']).location = d * 4.15; ball(d * 4.15 + up * .24, .11, M['dark'], sub=3)
            torus(.485, .03, trim, d * 4.15 + up * .17, seg=40)
            if k == 3:
                for q in (-1, 1): tube(top + t * .24 * q - d * -.16 + up * .1, foot + t * .24 * q + d * .02 + up * .75, .022, M['steel'])
                for j in range(9):
                    p = top.lerp(foot, j / 9.6) + d * .16 + up * (.1 + j * .06); tube(p - t * .24, p + t * .24, .018, M['steel'])
                box((.95, .9, .06), d * 2.55 + up * 3.06, M['dark'], bev=.015)
                for q in (-1, 1): wire([d * 2.2 + t * .47 * q + up * 3.1, d * 2.25 + t * .47 * q + up * 3.75, d * 2.9 + t * .47 * q + up * 3.7, d * 2.98 + t * .47 * q + up * 3.1], .02, M['steel'])
    with group() as up:
        z = 3.08
        lathe([(0, -.95), (1.12, -.95), (1.18, -.9), (1.18, .5), (0, .5)], M['grey'], 40, loc=(0, -.95, z + 1.28), rot=(math.pi / 2, 0, 0)).rotation_euler = (-math.pi / 2, 0, 0)
        # the face: a snout with two sloping window planes
        hull([(-.42, -2.35, z + .35), (.42, -2.35, z + .35), (-.42, -2.35, z + 1.0), (.42, -2.35, z + 1.0), (-.36, -1.95, z + 2.25), (.36, -1.95, z + 2.25), (-1.05, -1.8, z + .55), (1.05, -1.8, z + .55), (-1.1, -1.75, z + 1.75), (1.1, -1.75, z + 1.75), (-.3, -1.8, z + 2.4), (.3, -1.8, z + 2.4), (-1, -1.5, z + .4), (1, -1.5, z + .4), (-1.05, -1.5, z + 1.95), (1.05, -1.5, z + 1.95)], M['silver'], .03)
        box((.82, .06, .8), (0, -2.37, z + .68), M['dark'], bev=.03); box((.7, .05, .68), (0, -2.41, z + .68), M['silver'], bev=.05); tube((.2, -2.44, z + .6), (.2, -2.44, z + .8), .02, M['steel'])
        for q in (-1, 1):
            n = V((q * .66, -.7, .28)).normalized(); m = n.to_track_quat('-Y', 'Z').to_matrix().to_4x4(); p = V((q * .78, -2.1, z + 1.46))
            for sc, mat, off in ((1.22, M['black'], .0), (1, M['glass'], .03)):
                o = flat([(-.3 * q * sc, .24 * sc), (.33 * q * sc, .2 * sc), (.02 * q * sc, -.34 * sc)], .06, mat, bev=.02); o.matrix_world = Matrix.Translation(p + n * off) @ m
        hull([(x, y, h) for x in (-1.0, 1.0) for y in (-.55, 1.15) for h in (z + .1, z + 2.3)] + [(x, y, z + 2.62) for x in (-.7, .7) for y in (-.4, 1)], M['grey'], .04)
        for q in (-1, 1):                                   # tanks, and the boxes round them
            hull([(q * 1.0, -.7, z + .25), (q * 1.0, 1.05, z + .25), (q * 2.05, -.4, z + .5), (q * 2.05, .75, z + .5), (q * 2.2, -.3, z + 1.0), (q * 2.2, .7, z + 1.0), (q * 1.95, -.4, z + 1.75), (q * 1.95, .75, z + 1.75), (q * 1.0, -.65, z + 2.15), (q * 1.0, 1.0, z + 2.15)], M['black' if q > 0 else 'silver'], .04)
            box((.04, .8, .5), (q * 2.2, .18, z + .95), M['gold' if q > 0 else 'black'], (0, q * -.05, 0), .01)
            ball((q * 1.45, .2, z + .22), .62, M['gold'], (1, 1, .8))
        box((2.5, .8, 1.75), (0, 1.62, z + 1.05), M['dark'], bev=.03)
        for i in range(3):
            for j in range(2): box((.76, .05, .8), ((i - 1) * .82, 2.04, z + .62 + j * .86), M[('silver', 'gold', 'grey', 'black', 'silver', 'gold')[i + 3 * j]], bev=.015)
        lathe([(0, 0), (.52, 0), (.52, .28), (.46, .36), (0, .36)], M['silver'], loc=(0, .3, z + 2.6)); torus(.5, .035, M['dark'], (0, .3, z + 2.9))
        for q in (-1, 1):                                   # steering jets
            for y in (-1.3, 1.75):
                p = V((q * 1.98, y, z + 1.35)); tube((q * 1.1, y * .75, z + 1.3), p, .05, M['dark']); box((.24, .24, .24), p, M['silver'], bev=.04)
                for d in ((0, 0, 1), (0, 0, -1), (q, 0, 0), (0, 1 if y > 0 else -1, 0)): tube(p + V(d) * .1, p + V(d) * .34, .035, M['bell'], .09, cap=False)
        def dish(p, r, d, m):
            o = lathe([(0, 0), (r * .5, .06 * r), (r, .3 * r), (r * .98, .33 * r), (r * .5, .1 * r), (0, .05 * r)], m); o.matrix_world = Matrix.Translation(p) @ aim((0, 0, 0), d)[0]; tube(V(p), V(p) + V(d).normalized() * r * .55, .015, M['steel']); ball(V(p) + V(d).normalized() * r * .55, .04, M['steel'], sub=2)
        tube((0, -1.5, z + 2.2), (0, -1.55, z + 2.85), .06, M['dark']); dish((0, -1.6, z + 2.9), .42, (0, -.8, .35), M['white'])
        tube((1.5, .6, z + 1.9), (1.75, .8, z + 2.9), .04, M['dark']); dish((1.75, .8, z + 2.9), .5, (.5, -.5, .6), M['white'])
        for x, y in ((-.8, .9), (.75, -.3)): tube((x, y, z + 2.5), (x * 1.3, y * 1.2, z + 3.7), .012, M['steel'])
        lathe([(.3, .2), (.36, 0), (.42, -.12), (.39, -.12), (.28, .1)], M['bell'], loc=(0, .2, z - .02))
        # whose it is
        lathe([(1.195, -.09), (1.21, -.09), (1.21, .09), (1.195, .09)], trim, 40, loc=(0, -1.0, z + 1.28)).rotation_euler = (-math.pi / 2, 0, 0)
        for q in (-1, 1): box((.05, 1.02, .24), (q * 2.12, .18, z + 1.5), trim, (0, q * -.32, 0), .01)
        box((1.5, .02, .2), (0, 2.06, z + 2.05), trim); lathe([(.53, .1), (.545, .1), (.545, .2), (.53, .2)], trim, loc=(0, .3, z + 2.6))
    return up, low

POSES = {   # hip height, lean, hands, feet, knees and elbows; facing +y, left is -x
    'stand': dict(hip=.92, lean=.06, hands=((-.42, .16, .86), (.42, .2, .9)), feet=((-.17, -.04, 0), (.19, .12, 0))),
    'scoop': dict(hip=.80, lean=.52, hands=((-.36, .52, .82), (.30, .86, .74)), feet=((-.22, -.22, 0), (.22, .32, 0))),
    'run':   dict(hip=.98, lean=.26, hands=((-.44, .42, 1.18), (.46, -.12, .92)), feet=((-.16, -.55, .34), (.17, .46, .10))),
    'carry': dict(hip=.95, lean=.2, hands=((-.3, .42, .98), (.3, .42, .98)), feet=((-.17, -.42, .16), (.18, .34, .0))),
    'wave':  dict(hip=.93, lean=-.02, hands=((-.62, .12, 1.92), (.42, .1, .86)), feet=((-.2, 0, 0), (.2, .05, 0))),
}
def bend(a, b, l1, l2, way):
    """Where the elbow or knee goes."""
    a, b = V(a), V(b); d = b - a; L = min(d.length, (l1 + l2) * .995); d.normalize(); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = math.sqrt(max(0, l1 * l1 - x * x)); w = V(way); w = (w - d * w.dot(d)).normalized(); return a + d * x + w * h

def joints(pose, fat=1):
    p = POSES[pose]; hip = V((0, 0, p['hip'])); up = V((0, math.sin(p['lean']), math.cos(p['lean']))); fwd = V((0, up.z, -up.y))
    J = dict(hip=hip, up=up, fwd=fwd, chest=hip + up * .42, neck=hip + up * .62, head=hip + up * .80 + fwd * .03, limbs=[])
    for i, q in enumerate((-1, 1)):
        sh = hip + up * .52 + V((q * .25 * fat, 0, 0)); hand = V(p['hands'][i]); el = bend(sh, hand, .31, .30, (q * .7, -.8, -.5)); leg = hip + V((q * .13 * fat, 0, -.02)); ft = V(p['feet'][i]) + V((0, 0, .12)); kn = bend(leg, ft, .44, .42, (q * .15, 1, 0))
        J['limbs'].append(dict(q=q, sh=sh, el=el, hand=hand, leg=leg, kn=kn, ft=ft))
    return J
def tilt(J):
    return Matrix((( 1, 0, 0), (0, J['fwd'].y, J['up'].y), (0, J['fwd'].z, J['up'].z))).to_4x4()
def on(J, p, o):
    """Put o at p in the body's own frame (right, forward, up), from the hips."""
    o.matrix_world = Matrix.Translation(J['hip']) @ tilt(J) @ Matrix.Translation(p) @ o.matrix_basis; return o

def boots(J, mat, sole=None, r=.095):
    for l in J['limbs']:
        d = V((0, 1, -.1 if l['ft'].z < .3 else -.75)).normalized(); a = l['ft'] - d * .05 + V((0, 0, -.02))
        blend([(l['ft'] + (l['kn'] - l['ft']).normalized() * .16, l['ft'], r * 1.02, r), (a, a + d * .2, r, r * .86)], mat, .015)
        if sole: o = hull([(x, y, z) for x in (-.09, .09) for y in (-.13, .24) for z in (0, .035)], sole, .012); o.matrix_world = Matrix.Translation(l['ft'] + V((0, 0, -.115))) @ aim((0, 0, 0), d)[0] @ Matrix.Rotation(-math.pi / 2, 4, 'X')

def astronaut(M, trim, pose='stand'):
    J = joints(pose, 1.05)
    with group() as g:
        h, u = J['hip'], J['up']
        blend([(h + u * .02, h + u * .2, .215, .22), (h + u * .2, h + u * .46, .22, .24)] + [(h + V((l['q'] * .1, 0, .04)), l['leg'], .16, .15) for l in J['limbs']] + [x for l in J['limbs'] for x in ((h + u * .5 + V((l['q'] * .12, 0, 0)), l['sh'], .17, .135), (l['sh'], l['el'], .125, .105), (l['el'], l['hand'], .105, .08), (l['leg'], l['kn'], .155, .125), (l['kn'], l['ft'], .125, .11))], M['suit'], .016, 5, .022, 9)
        for l in J['limbs']:
            blend([(l['hand'].lerp(l['el'], .12), l['hand'], .075, .07), (l['hand'], l['hand'] + (l['hand'] - l['el']).normalized() * .09, .07, .045)], M['glove'], .012)
            band(l['el'], l['hand'], .72, .1, .035, trim if l['q'] else M['steel']); band(l['sh'], l['el'], .5, .132, .06, trim); band(l['leg'], l['kn'], .62, .155, .06, trim)
        boots(J, M['boot'], M['black'])
        on(J, (0, .02, .82), lathe([(0, .17), (.08, .16), (.15, .1), (.175, 0), (.16, -.1), (.13, -.14)], M['white'])); on(J, (0, .02, .66), torus(.15, .025, M['steel']))
        o = ball((0, .055, .825), .158, M['visor'], (1, 1, .92)); o.matrix_world = Matrix.LocRotScale(o.location, None, o.scale); on(J, (0, 0, 0), o)
        on(J, (0, .02, .955), box((.045, .3, .02), (0, 0, 0), trim, bev=.008))
        on(J, (0, -.33, .36), box((.5, .24, .66), (0, 0, 0), M['pack'], bev=.05)); on(J, (0, -.31, .76), box((.46, .22, .13), (0, 0, 0), M['pack'], bev=.03)); on(J, (0, -.455, .52), box((.38, .02, .05), (0, 0, 0), trim, bev=.005)); on(J, (0, -.455, .3), box((.34, .015, .24), (0, 0, 0), M['silver'], bev=.01))
        on(J, (.2, -.3, .8), tube((0, 0, 0), (0, 0, .34), .006, M['steel'])); on(J, (0, .25, .32), box((.3, .12, .2), (0, 0, 0), M['pack'], bev=.02))
        for q in (-1, 1): on(J, (0, 0, 0), wire([(q * .22, -.26, .1), (q * .33, -.02, .12), (q * .2, .2, .22), (q * .1, .24, .3)], .02, M['steel'] if q > 0 else trim))
    g.J = J; return g

# ================================================================== the silent film
def shell(M, trim):
    """A gun shell with portholes, on an iron stand like a stove's."""
    with group() as low:
        lathe([(0, 1.15), (1.55, 1.15), (1.62, 1.25), (1.62, 1.5), (1.75, 1.58), (1.75, 1.72), (1.5, 1.8), (0, 1.8)], M['iron']); torus(1.66, .06, M['brass'], (0, 0, 1.4))
        lathe([(.35, 1.2), (.4, .95), (.75, .55), (.7, .55), (.3, .95)], M['brass'])
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4; d = V((math.cos(a), math.sin(a), 0)); up = V((0, 0, 1))
            wire([d * 1.5 + up * 1.6, d * 2.3 + up * 1.75, d * 2.6 + up * 1.1, d * 2.35 + up * .5, d * 2.75 + up * .12, d * 3.15 + up * .2, d * 3.1 + up * .45, d * 2.92 + up * .4], .1, M['iron'])
            wire([d * 1.55 + up * 1.2, d * 1.95 + up * .95, d * 2.1 + up * 1.2, d * 1.9 + up * 1.35, d * 1.8 + up * 1.2], .05, M['brass']); ball(d * 2.62 + up * 1.15, .16, M['brass'], sub=3); lathe([(0, 0), (.42, 0), (.42, .08), (.2, .14), (0, .14)], trim).location = d * 2.78
        for j in range(4): tube((-.3, -1.75 - .24 * j, 1.35 - .33 * j), (.3, -1.75 - .24 * j, 1.35 - .33 * j), .035, M['brass'])
        for q in (-.3, .3): tube((q, -1.6, 1.6), (q, -2.7, .06), .035, M['iron'])
    with group() as up:
        z = 1.8; prof = [(0, 0), (1.32, 0), (1.42, .1), (1.44, .4), (1.44, 2.3), (1.4, 2.9), (1.22, 3.6), (.9, 4.25), (.45, 4.75), (.12, 4.95), (0, 4.97)]
        lathe(prof, M['tin'], 40, loc=(0, 0, z), sharp=.9)
        def r(h):
            for (a, b), (c, d) in zip(prof[1:], prof[2:]):
                if b <= h <= d: return a + (c - a) * (h - b) / max(d - b, 1e-6)
        for h in (.22, 1.15, 2.3, 3.3): lathe([(r(h) - .02, -.09), (r(h + .09) + .045, -.09), (r(h + .09) + .045, .09), (r(h + .09) - .02, .09)], M['brass'], loc=(0, 0, z + h))
        for h in (.22, 1.15, 2.3, 3.3):
            for k in range(20): a = k * math.pi / 10; ball((math.cos(a) * (r(h + .09) + .05), math.sin(a) * (r(h + .09) + .05), z + h), .045, M['iron'], sub=2)
        for k in range(8):
            a = k * math.pi / 4 + .39
            for j in range(9): h = .4 + j * .21; ball((math.cos(a) * 1.445, math.sin(a) * 1.445, z + h), .03, M['iron'], sub=1)
        lathe([(1.45, 0), (1.475, 0), (1.475, .5), (1.45, .5)], trim, loc=(0, 0, z + 2.42 - 1.05))
        for a in (-math.pi / 2, -math.pi / 2 + 1.15, -math.pi / 2 - 1.15, math.pi / 2):
            d = V((math.cos(a), math.sin(a), 0)); p = d * 1.42 + V((0, 0, z + 2.72)); rot = Matrix.Translation(p) @ aim((0, 0, 0), d)[0]
            o = torus(.36, .08, M['brass']); o.matrix_world = rot; o = lathe([(0, .03), (.34, 0)], M['lamp']); o.matrix_world = rot
            for q in ((-.3, 0), (0, .3)): o = box((abs(q[0]) * 2 + .04, abs(q[1]) * 2 + .04, .03), (0, 0, 0), M['brass']); o.matrix_world = rot @ Matrix.Translation((0, 0, .05))
        o = flat([(-.42, 0), (.42, 0), (.42, 1.05)] + [(.42 * math.cos(t), 1.05 + .42 * math.sin(t)) for t in np.linspace(.2, 2.94, 9)] + [(-.42, 1.05)], .1, M['wood'], (0, -1.44, z + .1), bev=.02); ball((.26, -1.52, z + .72), .06, M['brass'], sub=3)
        for q in (-1, 1): box((.1, .05, 1.25), (q * .46, -1.47, z + .68), M['brass'], bev=.01)
        ball((0, 0, z + 5.05), .16, M['brass'], sub=3); tube((0, 0, z + 5.1), (0, 0, z + 5.9), .025, M['brass']); box((.9, .02, .5), (.47, 0, z + 5.62), trim)
    return up, low

def professor(M, trim, pose='stand', brolly=False):
    J = joints(pose); h, u = J['hip'], J['up']
    with group() as g:
        blend([(h, h + u * .3, .17, .2), (h + u * .3, h + u * .5, .2, .17)] + [x for l in J['limbs'] for x in ((h + u * .5, l['sh'], .13, .1), (l['sh'], l['el'], .1, .08), (l['el'], l['hand'].lerp(l['el'], .15), .08, .075))], trim, .015, 5, .01, 8)
        # the skirts of the coat
        b = V((0, -math.sin(POSES[pose]['lean']) * .5 - .1, -.62)); rows = []
        for k in range(8):
            t = k / 7; row = []
            for i in range(41):
                a = math.radians(-250 + 320 * i / 40); r = .185 + t * (.17 + .035 * math.sin(a * 7)); row.append(h + u * .05 * (1 - t) + V((r * math.cos(a), r * math.sin(a) * .95, 0)) + b * t)
            rows += row
        o = mesh(rows, [(k * 41 + i, k * 41 + i + 1, k * 41 + i + 42, k * 41 + i + 41) for k in range(7) for i in range(40)], trim, True); m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = .025
        for l in J['limbs']:
            blend([(l['leg'], l['kn'], .11, .085), (l['kn'], l['ft'], .085, .065)], M['cloth'], .015, 4, .008, 9); blend([(l['hand'], l['hand'] + (l['hand'] - l['el']).normalized() * .07, .055, .04)], M['skin'], .012); band(l['el'], l['hand'], .8, .085, .07, M['shirt'])
        boots(J, M['black'], None, .07)
        on(J, (0, .02, .8), ball((0, 0, 0), .13, M['skin'], (1, 1, 1.12))) if False else None
        o = ball((0, 0, 0), .125, M['skin']); on(J, (0, .02, .8), o); o = lathe([(.1, 0), (.125, .02), (.13, .1), (.09, .17)], M['hair']); on(J, (0, -.012, .74), o)
        o = blend([((0, .12, -.03), (0, .16, -.25), .085, .02)], M['hair'], .012, 3, .015, 14); on(J, (0, .02, .78), o); on(J, (0, .02, .62), torus(.13, .04, M['shirt']))
        o = lathe([(0, .35), (.155, .35), (.16, .34), (.135, .05), (.14, .03), (.235, .02), (.25, .045), (.25, .03), (.235, 0), (0, 0)], M['black']); on(J, (0, .01, .895), o); on(J, (0, .01, .935), lathe([(.142, 0), (.146, 0), (.146, .06), (.142, .06)], trim))
        o = ball((0, 0, 0), .345, M['bubble'], (1, 1, 1.05)); on(J, (0, .02, .98), o); on(J, (0, .02, .63), torus(.19, .03, M['brass']))
        on(J, (0, -.27, .32), lathe([(0, -.2), (.13, -.2), (.13, .2), (.09, .26), (0, .27)], M['brass']))
        on(J, (0, 0, 0), wire([(0, -.24, .56), (.1, -.27, .68), (.08, -.17, .68)], .018, M['black']))
        if brolly:
            p = J['limbs'][0]['hand']; tube(p - V((0, 0, .25)), p + V((0, 0, .95)), .014, M['wood']); n = 8; v = [p + V((0, 0, .95))]
            for j, (r, z) in enumerate(((.35, .86), (.62, .66), (.78, .42))):
                v += [p + V((math.cos(a) * r * k, math.sin(a) * r * k, z + (0 if i % 2 == 0 else -.0) + (.04 * j if i % 2 else 0))) for i in range(n * 2) for a, k in ((i * math.pi / n, 1 if i % 2 == 0 else .95),)]
            f = [(0, 1 + i, 1 + (i + 1) % 16) for i in range(16)] + [(1 + j * 16 + i, 17 + j * 16 + i, 17 + j * 16 + (i + 1) % 16, 1 + j * 16 + (i + 1) % 16) for j in range(2) for i in range(16)]; mesh(v, f, trim)
    g.J = J; return g

# ================================================================== cardboard
def carton(M, trim):
    """Boxes, kitchen foil, paper plates and bottle tops."""
    with group() as low:
        box((3.0, 3.0, 1.35), (0, 0, 2.0), M['foil'], (0, 0, 0), .1)
        for a in range(4):
            r = Matrix.Rotation(a * math.pi / 2, 4, 'Z'); o = box((2.3, .06, .8), (0, 0, 0), M['card']); o.matrix_world = r @ Matrix.Translation((.1 * (a % 2), -1.55, 2.0)) @ Matrix.Rotation(.03 * (a - 1), 4, 'Y'); o = box((.5, .05, .16), (0, 0, 0), M['tape']); o.matrix_world = r @ Matrix.Translation((-1.0, -1.59, 2.36)) @ Matrix.Rotation(.6, 4, 'Y'); o = box((.5, .05, .16), (0, 0, 0), M['tape']); o.matrix_world = r @ Matrix.Translation((1.15, -1.59, 1.66)) @ Matrix.Rotation(.7, 4, 'Y')
        for k in range(4):                                  # kitchen roll legs on paper plates
            a = k * math.pi / 2 + math.pi / 4; d = V((math.cos(a), math.sin(a), 0)); up = V((0, 0, 1)); f = d * 3.5 + up * .2; tube(d * 1.7 + up * 2.3, f, .19, M['tubes'], cap=False); tube(d * 1.7 + up * 2.3, d * 1.7 + up * 2.3 + (f - d * 1.7 - up * 2.3) * .99, .165, M['dark'], cap=False)
            p = [(0, .05), (.45, .05), (.55, .13), (.78, .2), (.79, .18), (.57, .09), (.46, 0), (0, 0)]; lathe(p, M['plate'], 48).location = d * 3.5; torus(.62, .035, trim, d * 3.5 + up * .15); lathe([(.196, -.12), (.2, -.12), (.2, .12), (.196, .12)], M['tape']).matrix_world = Matrix.Translation(d * 2.6 + up * 1.25) @ aim(d * 1.7 + up * 2.3, f)[0]
        lathe([(.42, 1.35), (.45, 1.1), (.85, .45), (.82, .45), (.4, 1.1)], M['cup'], 32)
        for q in (-.42, .42): tube((q, -1.62, 2.55), (q, -2.75, .1), .05, M['stick'])
        for j in range(6): p = V((0, -1.72 - .175 * j, 2.3 - .38 * j)); tube(p - V((.52, 0, 0)), p + V((.52, 0, 0)), .045, M['stick'])
    with group() as up:
        z = 2.72
        box((2.7, 2.4, 2.1), (0, .1, z + 1.06), M['card'], bev=.015); box((.36, .03, 2.1), (0, -1.115, z + 1.05), M['tape'])
        for q in (-1, 1):                                   # open flaps, windows cut out by hand
            o = flat([(-.4 * q, .36), (.42 * q, .3), (.05 * q, -.42)], .02, M['dark'], (q * .78, -1.12, z + 1.42)); wire([(q * .78 - .47 * q, -1.13, z + 1.86), (q * .78 + .52 * q, -1.13, z + 1.78), (q * .78 + .05 * q, -1.13, z + .9)], .035, trim, False, True)
            box((.95, 1.15, .95), (q * 1.8, .2, z + .75), M['card2'], (0, 0, q * .06), .012); box((.97, .2, .97), (q * 1.8, .2, z + .75), M['tape'], (0, 0, q * .06)); box((.05, .8, .6), (q * 2.29, .2, z + .75), trim, (0, 0, q * .06))
            o = lathe([(0, 0), (.3, 0), (.32, .05), (.32, .2), (.3, .24), (0, .24)], M['cap' if q > 0 else 'cap2'], 40, loc=(q * .55, -1.13, z + .42), rot=(math.pi / 2, 0, 0))
            box((1.3, 1.1, .05), (q * 1.55, .3, z + 2.35), M['card'], (0, q * -.55, 0)) if q > 0 else box((.7, 2.3, .05), (q * 1.42, .1, z + 2.36), M['card'], (0, q * -.9, 0))
        o = flat([(-.36, 0), (.36, 0), (.36, .95), (-.36, .95)], .05, M['card2'], (0, -1.16, z + .06)); box((.7, .02, .12), (0, -1.2, z + .9), M['tape'], (0, .1, 0))
        lathe([(.0, 0), (.62, 0), (.6, .55), (.58, .55), (.0, .54)], M['tubes'], loc=(-.1, .2, z + 2.1)); lathe([(0, 0), (.1, .0), (.75, .4), (.8, .42), (.78, .46), (.1, .06), (0, .06)], M['foil'], 40, loc=(.55, .7, z + 2.95), rot=(.75, .55, 0)); tube((.5, .7, z + 2.1), (.55, .7, z + 3.0), .05, M['stick'])
        tube((-1.0, .9, z + 2.1), (-1.15, .95, z + 4.0), .04, M['stick']); flat([(0, 0), (1.1, .1), (.95, .4), (1.1, .72), (0, .66)], .02, trim, (-1.13, .95, z + 3.25))
        for x, m in ((-.95, 'cap'), (-.55, 'cap2'), (.95, 'cap')): lathe([(0, 0), (.13, 0), (.14, .08), (0, .1)], M[m], 24, loc=(x, -1.12, z + .12), rot=(math.pi / 2, 0, 0))
        lathe([(.32, .1), (.36, -.1), (.55, -.42), (.52, -.42), (.3, -.1)], M['cup'], 32, loc=(0, 0, z))
    return up, low

def kid(M, trim, pose='stand'):
    """A child in pyjamas with a box on the head and two bottles on the back."""
    J = joints(pose); h, u = J['hip'], J['up']
    with group() as g:
        blend([(h, h + u * .25, .19, .195), (h + u * .25, h + u * .48, .195, .16)] + [x for l in J['limbs'] for x in ((h + u * .48, l['sh'], .13, .11), (l['sh'], l['el'], .1, .085), (l['el'], l['hand'].lerp(l['el'], .12), .085, .07), (h + V((l['q'] * .08, 0, 0)), l['leg'], .15, .14), (l['leg'], l['kn'], .135, .105), (l['kn'], l['ft'] + V((0, 0, .03)), .105, .085))], M['pyjama'], .015, 5, .014, 8)
        for l in J['limbs']:
            blend([(l['hand'].lerp(l['el'], .1), l['hand'], .06, .068), (l['hand'], l['hand'] + (l['hand'] - l['el']).normalized() * .1, .068, .055), (l['hand'], l['hand'] + V((-l['q'] * .06, .05, .04)), .04, .03)], M['mitten'], .012); band(l['sh'], l['el'], .5, .108, .07, trim); band(l['el'], l['hand'], .55, .095, .07, M['foil']); band(l['leg'], l['kn'], .55, .14, .07, M['foil'])
        boots(J, trim, None, .085)
        W = .5; T = .012
        def side(p, s, m): return on(J, V((0, .03, .94)), box(s, p, m))
        for p, s in (((-W / 2, 0, 0), (T, .46, .48)), ((W / 2, 0, 0), (T, .46, .48)), ((0, -.23, 0), (W, T, .48)), ((0, 0, .24), (W, .46, T)), ((0, .23, .19), (W, T, .1)), ((0, .23, -.17), (W, T, .14)), ((-.21, .23, 0), (.08, T, .48)), ((.21, .23, 0), (.08, T, .48))): side(p, s, M['card'])
        for p, s in (((0, 0, .247), (.09, .47, .004)), ((0, -.237, .1), (.09, .004, .29)), ((0, -.237, -.12), (.3, .004, .07))): side(p, s, M['tape'] if s[0] < .2 else trim)
        o = ball((0, 0, 0), .15, M['skin'], sub=4); on(J, (0, .06, .88), o); o = ball((0, 0, 0), .165, M['hair'], (1, .95, 1), 4); on(J, (0, .025, .92), o)
        on(J, (.14, .0, 1.18), tube((0, 0, 0), (.03, 0, .3), .008, M['steel'])); on(J, (.17, .0, 1.49), ball((0, 0, 0), .04, trim, sub=3))
        for q in (-1, 1):                                   # two bottles in foil
            on(J, (q * .11, -.29, .3), lathe([(0, .26), (.035, .26), (.04, .2), (.095, .1), (.1, .05), (.1, -.26), (.08, -.28), (0, -.28)], M['foil'], 24)); on(J, (q * .11, -.29, .02), lathe([(0, 0), (.04, 0), (.04, -.05), (0, -.05)], M['cap'], 20)); on(J, (0, 0, 0), wire([(q * .13, -.2, .5), (q * .16, .02, .56), (q * .14, .19, .4), (q * .15, .16, .12), (q * .13, -.18, .1)], .02, trim))
        on(J, (0, -.29, .34), box((.44, .23, .07), (0, 0, 0), M['tape'], bev=.05))
    g.J = J; return g

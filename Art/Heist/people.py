"""The thief and the guard, each on a skeleton of 17 bones, and their hands as they see them themselves."""
import math
import bpy
import numpy as np
from mathutils import Vector, Matrix
import kit
from kit import Model, at, turn, move, scale, shade
from props import GOLD, BRASS, STEEL, IRON, INK


def bones(tall, wide, hip):
    """name: (from, to, parent). Arms hang out to the sides a little, so shoulders bend well."""
    k = tall / 1.8
    V = lambda x, y, z: Vector((x, y, z * k))
    b = {
        'Hips': (V(0, 0.01, 0.98), V(0, 0.01, 1.08), None), 'Spine': (V(0, 0.01, 1.08), V(0, 0.01, 1.27), 'Hips'), 'Chest': (V(0, 0.01, 1.27), V(0, 0.02, 1.5), 'Spine'),
        'Neck': (V(0, 0.02, 1.5), V(0, 0.0, 1.6), 'Chest'), 'Head': (V(0, 0.0, 1.6), V(0, 0.0, 1.8), 'Neck'),
    }
    for s, n in ((1, 'L'), (-1, 'R')):
        sh = V(s * wide, 0.015, 1.45)
        el = sh + Vector((s * 0.115, 0.012, -0.265)) * k
        wr = el + Vector((s * 0.09, -0.03, -0.235)) * k
        b['Arm' + n] = (sh, el, 'Chest'); b['Fore' + n] = (el, wr, 'Arm' + n); b['Hand' + n] = (wr, wr + Vector((s * 0.05, -0.015, -0.14)) * k, 'Fore' + n)
        b['Leg' + n] = (V(s * hip, 0.01, 0.95), V(s * hip * 1.12, -0.005, 0.5), 'Hips'); b['Shin' + n] = (V(s * hip * 1.12, -0.005, 0.5), V(s * hip * 1.18, 0.03, 0.09), 'Leg' + n)
        b['Foot' + n] = (V(s * hip * 1.18, 0.03, 0.09), V(s * hip * 1.22, -0.14, 0.025), 'Shin' + n)
    return b


def seg_distance(p, a, b):
    d = b - a
    t = np.clip(((p - a) @ d) / max(d @ d, 1e-9), 0, 1)
    return np.linalg.norm(p - (a + t[:, None] * d), axis=1)


THICK = dict(Hips=0.13, Spine=0.12, Chest=0.14, Neck=0.05, Head=0.1, Arm=0.05, Fore=0.04, Hand=0.04, Leg=0.08, Shin=0.055, Foot=0.045)


def rig(model, skel, name):
    """Puts a model on a skeleton. A part named after a bone moves stiffly with it; 'Soft' parts bend."""
    arm = bpy.data.armatures.new(name + 'Bones')
    rigob = bpy.data.objects.new(name, arm)
    bpy.context.scene.collection.objects.link(rigob)
    bpy.context.view_layer.objects.active = rigob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (a, b, up) in skel.items():
        e = arm.edit_bones.new(n)
        e.head, e.tail = a, b
        if up:
            e.parent = arm.edit_bones[up]
    bpy.ops.object.mode_set(mode='OBJECT')
    names = list(skel)
    near = {n: {n, skel[n][2]} | {m for m in names if skel[m][2] == n} for n in names}
    # Gather everything of one material into one skin.
    groups = {}
    for (part, mat), b in sorted(model.bins.items()):
        g = groups.setdefault(mat, (Model(name), []))
        base = len(g[0].bins.get(('Body', mat), {'v': []})['v'])
        one = Model('x'); one.bins[(part, mat)] = b
        g[0].merge(one, Matrix.Identity(4), part='Body')
        g[1].append((part, base, len(b['v'])))
    made = []
    for mat, (m, spans) in groups.items():
        ob = kit.build('Body_' + mat, m.bins[('Body', mat)], mat)
        ob.parent = rigob
        vg = {n: ob.vertex_groups.new(name=n) for n in names}
        p = np.array([v.co[:] for v in ob.data.vertices])
        for part, base, count in spans:
            if part in skel:
                vg[part].add(list(range(base, base + count)), 1.0, 'REPLACE')
                continue
            q = p[base:base + count]
            d = np.stack([seg_distance(q, np.array(skel[n][0]), np.array(skel[n][1])) / 1.0 - THICK[n.rstrip('LR') if n[:-1] in THICK else n] for n in names], 1)
            for i, n in enumerate(names):  # the left arm has no say in the right leg
                if n[-1] == 'L' and n[:-1] in THICK:
                    d[q[:, 0] < -0.015, i] = 9
                if n[-1] == 'R' and n[:-1] in THICK:
                    d[q[:, 0] > 0.015, i] = 9
            best = d.argmin(1)
            w = np.exp(-((d - d.min(1, keepdims=True)) / 0.045) ** 2)
            for i, n in enumerate(names):
                ok = np.array([names[b] in near[n] for b in range(len(names))])
                w[~ok[best], i] = 0
            keep = np.argsort(-w, 1)[:, 4:]
            np.put_along_axis(w, keep, 0, 1)
            w /= w.sum(1, keepdims=True)
            for i, n in enumerate(names):
                for v in np.nonzero(w[:, i] > 0.01)[0]:
                    vg[n].add([base + int(v)], float(w[v, i]), 'REPLACE')
        mod = ob.modifiers.new('Armature', 'ARMATURE')
        mod.object = rigob
        made.append(ob)
    return rigob, made


def limb(sk, n, r0, r1, grow=0.0, a=0.0, b=1.0):
    p, q = sk[n][0], sk[n][1]
    return (p.lerp(q, a), p.lerp(q, b), r0 + grow, r1 + grow)


def hand_shapes(w, d, s, size=1.0, curl=0.55):
    """A loosely closed glove at the wrist w, pointing along d. s: 1 for the left hand."""
    d = d.normalized()
    palm = Vector((s, 0.35, 0)).normalized()  # the back of the hand faces out
    palm = (palm - d * palm.dot(d)).normalized()
    side = d.cross(palm).normalized() * s  # towards the thumb is -side
    fwd = Vector((0, -1, 0)); side = side if side.dot(fwd) < 0 else -side
    k = size
    out = [(w + d * 0.01 * k, w + d * 0.05 * k, 0.03 * k, 0.034 * k)]
    for i in range(4):
        base = w + d * 0.082 * k + side * (i - 1.5) * 0.0195 * k
        out.append((w + d * 0.03 * k + side * (i - 1.5) * 0.014 * k, base, 0.018 * k, 0.0125 * k))
        L = (0.036, 0.042, 0.04, 0.031)[i] * k
        d1 = (d * math.cos(curl) - palm * math.sin(curl)); d2 = (d * math.cos(curl * 2.3) - palm * math.sin(curl * 2.3))
        out += [(base, base + d1 * L, 0.0115 * k, 0.0105 * k), (base + d1 * L, base + d1 * L + d2 * L * 1.05, 0.0105 * k, 0.009 * k)]
    t0 = w + d * 0.03 * k - side * 0.028 * k
    t1 = t0 + (d * 0.75 - side * 0.5 - palm * 0.35).normalized() * 0.042 * k
    out += [(t0, t1, 0.0165 * k, 0.0125 * k), (t1, t1 + (d - palm * 0.4).normalized() * 0.032 * k, 0.012 * k, 0.0095 * k)]
    return out


def Thief():
    sk = bones(1.72, 0.165, 0.085)
    m = Model('Thief')
    S, D, L = '#262b35', '#171a21', '#0f1115'
    z = lambda v: v * 1.72 / 1.8
    m.part = 'Soft'
    # The suit.
    body = [((0, 0.012, z(1.36)), (0.158, 0.105, 0.155)), ((0, 0.0, z(1.42)), (0.15, 0.1, 0.09)), ((0, 0.01, z(1.18)), (0.122, 0.09, 0.14)), ((0, 0.02, z(1.02)), (0.148, 0.108, 0.11)), ((0, 0.02, z(1.46)), (0, 0.01, z(1.6)), 0.062, 0.052)]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        body += [limb(sk, 'Arm' + n, 0.057, 0.042), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0.0)), 0.062), limb(sk, 'Fore' + n, 0.043, 0.03), limb(sk, 'Leg' + n, 0.086, 0.056), ((s * 0.09, 0.045, z(0.96)), (0.082, 0.085, 0.09)), limb(sk, 'Shin' + n, 0.056, 0.038), ((sk['Shin' + n][0] + sk['Shin' + n][1]) / 2 + Vector((0, 0.025, 0.06)), (0.045, 0.045, 0.09))]
    m.blob(body, 'Fabric', S, 0.014, 4, 9000)
    # Boots and gloves.
    for n in 'LR':
        s = 1 if n == 'L' else -1
        a = sk['Foot' + n][0]
        m.blob([(a + Vector((0, 0.005, 0.13)), a, 0.052, 0.047), (a + Vector((0, 0.015, -0.03)), a + Vector((s * 0.004, -0.11, -0.035)), 0.045, 0.043), (a + Vector((s * 0.004, -0.12, -0.04)), (0.045, 0.06, 0.035))], 'Leather', L, 0.011, 3, 1800)
        m.part = 'Foot' + n
        m.slab([(-0.045, 0.06), (-0.045, -0.02), (-0.052, -0.12), (-0.03, -0.185), (0.03, -0.185), (0.052, -0.12), (0.045, -0.02), (0.045, 0.06)], 0.02, 'Leather', '#050506', move(a.x + s * 0.004, a.y, 0.0), 0.004)
        m.part = 'Soft'
        w, e = sk['Hand' + n][:2]
        m.blob(hand_shapes(w, e - w, s, 0.98), 'Leather', L, 0.0065, 2, 2600)
        d = (w - sk['Fore' + n][0]).normalized()
        m.part = 'Fore' + n
        m.lathe([(0.036, -0.055), (0.0405, -0.04), (0.041, 0.0), (0.036, 0.012)], 'Leather', D, tuple(w), rot=[math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()], seg=18)
        m.tint = 1
        m.ring(tuple(w - d * 0.028), 0.0405, 0.0045, 'Fabric', '#ffffff', rot=[math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()], seg=20, sides=6)
        m.tint = 0
        m.part = 'Soft'
        # Pads on knees and elbows.
        kn = sk['Shin' + n][0]
        m.part = 'Shin' + n
        m.ball(kn + Vector((0, -0.045, -0.005)), (0.043, 0.026, 0.06), 'Paint', D, seg=14)
        m.part = 'Soft'
    # Head: a tight hood with a slit, and three-eyed night goggles.
    m.part = 'Head'
    h = z(1.7)
    m.blob([((0, 0.005, h), (0.082, 0.098, 0.115)), ((0, 0.02, h + 0.02), (0.088, 0.098, 0.1)), ((0, -0.035, h - 0.07), (0.055, 0.055, 0.045)), ((0, -0.092, h - 0.012), (0.014, 0.018, 0.024)), ((0, 0.01, h - 0.1), (0, 0.01, h - 0.15), 0.055, 0.062)], 'Fabric', D, 0.011, 4, 3000)
    m.ball((0, -0.066, h + 0.022), (0.061, 0.03, 0.017), 'Skin', '#b98563', seg=18)
    m.box((0, -0.092, h + 0.03), (0.125, 0.03, 0.045), 'Paint', '#23262c', 0.012, 3)
    m.ring((0, 0.008, h + 0.034), 0.096, 0.008, 'Fabric', L, seg=30, sides=6)
    for x, y, r in ((-0.036, -0.12, 0.021), (0.036, -0.12, 0.021), (0, -0.122, 0.015)):
        zz = h + (0.03 if x else 0.056)
        m.cyl((x, y, zz), r, 0.045, 'Paint', '#1a1c21', rot=(90, 0, 0), seg=20, bevel=0.003)
        m.tint = 1
        m.part = 'Glow'
        m.cyl((x, y - 0.0225, zz), r * 0.78, 0.003, 'Glow', '#ffffff', rot=(90, 0, 0), seg=20)
        m.part, m.tint = 'Head', 0
    # Harness, belt and pouches.
    m.part = 'Chest'
    for s in (-1, 1):
        m.tube([(s * 0.05, 0.12, z(1.2)), (s * 0.085, 0.118, z(1.38)), (s * 0.095, 0.045, z(1.525)), (s * 0.09, -0.07, z(1.46)), (s * 0.085, -0.108, z(1.36)), (s * 0.1, -0.07, z(1.2)), (s * 0.115, 0.03, z(1.16))], 0.016, 'Fabric', '#ffffff', seg=8, flat=0.35, smooth_path=4, alpha=1)
    m.box((0, -0.112, z(1.37)), (0.15, 0.012, 0.022), 'Fabric', L, 0.003); m.box((0, -0.119, z(1.37)), (0.035, 0.012, 0.03), 'Metal', STEEL, 0.004)
    m.part = 'Hips'
    m.lathe([(0.143, 0), (0.146, 0.004), (0.146, 0.04), (0.143, 0.044)], 'Leather', L, (0, 0.014, z(1.06)), seg=36, size=(1, 0.74, 1))
    m.box((0, -0.1, z(1.06) + 0.022), (0.05, 0.016, 0.045), 'Metal', STEEL, 0.005)
    for a, w in ((-140, 0.06), (-105, 0.05), (105, 0.05), (140, 0.06), (180, 0.07)):
        q = math.radians(a + 90 - 180)
        p = Vector((math.cos(q) * 0.15, 0.014 + math.sin(q) * 0.115, z(1.06) + 0.012))
        m.box(tuple(p), (w, 0.035, 0.07), 'Leather', D, 0.008, rot=(0, 0, a + 180))
    m.ring((0.15, 0.03, z(0.985)), 0.045, 0.011, 'Fabric', '#8a7b52', rot=(0, 90, 0), seg=20); m.ring((0.158, 0.03, z(0.985)), 0.04, 0.01, 'Fabric', '#9a8a5e', rot=(0, 90, 0), seg=20)
    return m, sk


def Bag():
    """The thief's loot bag, on the back; the origin is where it sits between the shoulder blades."""
    m = Model('Bag')
    m.blob([((0, 0.07, -0.05), (0.13, 0.08, 0.15)), ((0, 0.1, -0.12), (0.135, 0.09, 0.1)), ((0, 0.06, 0.08), (0.1, 0.06, 0.05))], 'Fabric', '#3b3527', 0.015, 5, 1600, rough=0.02)
    m.tube([(-0.09, 0.05, 0.1), (0, 0.075, 0.125), (0.09, 0.05, 0.1)], 0.012, 'Fabric', '#8a7b52', seg=8, smooth_path=3)
    m.box((0, 0.182, -0.1), (0.1, 0.02, 0.09), 'Leather', INK, 0.008)
    for s in (-1, 1):
        m.tube([(s * 0.06, 0.03, 0.115), (s * 0.06, 0.13, 0.08), (s * 0.06, 0.172, -0.02), (s * 0.06, 0.19, -0.1), (s * 0.06, 0.15, -0.19)], 0.012, 'Leather', '#4b2d1a', seg=8, flat=0.4, smooth_path=4)
        m.box((s * 0.06, 0.182, -0.03), (0.03, 0.012, 0.022), 'Metal', BRASS, 0.003)
    return m


def Guard():
    sk = bones(1.88, 0.205, 0.105)
    m = Model('Guard')
    P, V, L = '#23293a', '#15171c', '#0d0e11'
    z = lambda v: v * 1.88 / 1.8
    m.part = 'Soft'
    # Shirt, in the player's colour.
    m.tint = 0.86
    shirt = [((0, 0.012, z(1.37)), (0.205, 0.135, 0.17)), ((0, 0.0, z(1.43)), (0.19, 0.125, 0.1)), ((0, -0.015, z(1.18)), (0.16, 0.128, 0.16)), ((0, -0.02, z(1.13)), (0.145, 0.12, 0.12)), ((0, 0.02, z(1.04)), (0.172, 0.135, 0.09)), ((0, 0.02, z(1.47)), (0, 0.01, z(1.56)), 0.082, 0.074)]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        shirt += [limb(sk, 'Arm' + n, 0.078, 0.062), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0.0)), 0.085), limb(sk, 'Fore' + n, 0.06, 0.046, b=0.95)]
    m.blob(shirt, 'Fabric', '#dfe3ea', 0.017, 4, 6000)
    m.tint = 0
    pants = [((0, 0.02, z(1.0)), (0.17, 0.135, 0.1))]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        pants += [limb(sk, 'Leg' + n, 0.108, 0.076), ((s * 0.1, 0.05, z(0.94)), (0.1, 0.095, 0.1)), limb(sk, 'Shin' + n, 0.074, 0.058)]
    m.blob(pants, 'Fabric', P, 0.017, 4, 4500)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        a = sk['Foot' + n][0]
        m.blob([(a + Vector((0, 0.005, 0.07)), a, 0.062, 0.056), (a + Vector((0, 0.02, -0.035)), a + Vector((s * 0.004, -0.13, -0.04)), 0.052, 0.05), (a + Vector((s * 0.004, -0.145, -0.045)), (0.054, 0.068, 0.042))], 'Leather', L, 0.013, 3, 1500)
        m.part = 'Foot' + n
        m.slab([(-0.052, 0.075), (-0.052, -0.02), (-0.062, -0.14), (-0.036, -0.215), (0.036, -0.215), (0.062, -0.14), (0.052, -0.02), (0.052, 0.075)], 0.026, 'Leather', '#050506', move(a.x + s * 0.004, a.y, 0.0), 0.005)
        m.part = 'Fore' + n
        w, e = sk['Hand' + n][:2]
        d = (w - sk['Fore' + n][0]).normalized()
        rot = [math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()]
        m.lathe([(0.046, -0.04), (0.052, -0.035), (0.052, 0.0), (0.047, 0.005)], 'Fabric', '#dfe3ea', tuple(w - d * 0.012), rot=rot, seg=20, alpha=0.86)
        if s > 0:
            m.lathe([(0.044, 0.0), (0.0455, 0.0), (0.0455, 0.018), (0.044, 0.018)], 'Metal', STEEL, tuple(w - d * 0.004), rot=rot, seg=20)
        m.part = 'Soft'
        m.blob(hand_shapes(w, e - w, s, 1.16), 'Skin', '#c98f6c', 0.0075, 2, 2600)
        # Stripe down the leg.
        m.tube([sk['Leg' + n][0] + Vector((s * 0.104, 0, -0.04)), sk['Leg' + n][1] + Vector((s * 0.078, 0, 0)), sk['Shin' + n][1] + Vector((s * 0.061, 0, 0.03))], 0.011, 'Fabric', GOLD, seg=6, flat=0.3, smooth_path=5)
    # Vest.
    m.part = 'Chest'
    m.lathe([(0.175, 0), (0.192, 0.04), (0.212, 0.16), (0.205, 0.24), (0.16, 0.32), (0.13, 0.345)], 'Fabric', V, (0, 0.0, z(1.17)), seg=40, size=(1, 0.8, 1), wave=lambda a, t: 1.0 if t < 0.6 else 1 - 0.18 * abs(math.cos(a)) ** 4 * (t - 0.6) / 0.4)
    m.part = 'Spine'
    m.lathe([(0.178, 0), (0.183, 0.02), (0.184, 0.12), (0.178, 0.17)], 'Fabric', V, (0, -0.012, z(1.07)), seg=40, size=(1, 0.89, 1))
    m.part = 'Chest'
    for x, w in ((-0.1, 0.07), (0.0, 0.06), (0.1, 0.07)):
        m.box((x, -0.168 + 0.022 * abs(x) * 6, z(1.24)), (w, 0.04, 0.1), 'Fabric', shade(V, 1.5), 0.01, rot=(4, 0, x * -140)); m.box((x, -0.19 + 0.022 * abs(x) * 6, z(1.275)), (w, 0.014, 0.035), 'Fabric', shade(V, 1.1), 0.004, rot=(4, 0, x * -140))
    m.box((0, 0.17, z(1.37)), (0.25, 0.012, 0.075), 'Paint', '#e8ebf0', 0.003, rot=(-3, 0, 0)); m.text('SECURITY', (0, 0.178, z(1.37)), 0.05, 'Paint', INK, 0.002, rot=(90, 0, 180))
    m.slab([(-0.022, 0.018), (-0.022, -0.01), (0, -0.03), (0.022, -0.01), (0.022, 0.018), (0, 0.026)], 0.008, 'Gold', GOLD, at((0.085, -0.163, z(1.41)), (90, 0, 16)), 0.002)
    m.box((-0.105, -0.137, z(1.44)), (0.05, 0.035, 0.085), 'Paint', L, 0.008, rot=(-14, 0, -14)); m.tube([(-0.12, -0.14, z(1.46)), (-0.13, -0.13, z(1.53))], 0.006, 'Paint', L, seg=6); m.ball((-0.088, -0.157, z(1.465)), 0.006, 'Glow', '#40ff70', seg=8)
    m.part = 'Hips'
    m.lathe([(0.182, 0), (0.187, 0.004), (0.187, 0.052), (0.182, 0.056)], 'Leather', L, (0, 0.006, z(1.02)), seg=40, size=(1, 0.86, 1)); m.box((0, -0.16, z(1.02) + 0.028), (0.07, 0.018, 0.056), 'Gold', GOLD, 0.006)
    for a, w, h in ((-60, 0.06, 0.1), (-100, 0.05, 0.13), (60, 0.07, 0.09), (110, 0.05, 0.15), (150, 0.07, 0.08), (-145, 0.07, 0.08)):
        q = math.radians(a - 90)
        m.box((math.cos(q) * 0.195, 0.006 + math.sin(q) * 0.172, z(1.02) + 0.01), (w, 0.045, h), 'Leather', V, 0.009, rot=(0, 0, a))
    for k in (0, 1):
        m.ring((0.17 + 0.012 * k, 0.09 + 0.03 * k, z(0.965)), 0.03, 0.005, 'Metal', STEEL, rot=(20, 80, 0), seg=18)
    for i in range(4):
        m.box((-0.19, 0.03 + i * 0.008, z(0.955) - 0.004 * i), (0.004, 0.012, 0.06), 'Metal', BRASS, 0.001, rot=(i * 9 - 14, 0, 0))
    # Head.
    m.part = 'Head'
    h = z(1.7)
    F, HAIR = '#c98f6c', '#3a2418'
    m.blob([((0, 0.01, h), (0.088, 0.103, 0.12)), ((0, -0.03, h - 0.072), (0.07, 0.068, 0.05)), ((0, 0.015, h - 0.09), (0, 0.02, h - 0.17), 0.07, 0.078), ((0, -0.098, h - 0.004), (0, -0.118, h - 0.034), 0.014, 0.021), ((-0.014, -0.106, h - 0.038), 0.013), ((0.014, -0.106, h - 0.038), 0.013), ((0, -0.082, h - 0.088), (0.034, 0.024, 0.016)),
            ((-0.04, -0.078, h + 0.032), (0.034, 0.024, 0.014)), ((0.04, -0.078, h + 0.032), (0.034, 0.024, 0.014)), ((-0.05, -0.07, h - 0.03), (0.026, 0.026, 0.022)), ((0.05, -0.07, h - 0.03), (0.026, 0.026, 0.022)), ((-0.093, 0.01, h), (0.013, 0.024, 0.036)), ((0.093, 0.01, h), (0.013, 0.024, 0.036))], 'Skin', F, 0.0095, 3, 5500)
    for s in (-1, 1):
        m.ball((s * 0.036, -0.084, h + 0.008), (0.0165, 0.012, 0.011), 'Jewel', '#f4f2ee', seg=14); m.ball((s * 0.035, -0.0945, h + 0.008), (0.0068, 0.004, 0.0068), 'Jewel', '#1a120c', seg=10)
        m.tube([(s * 0.014, -0.105, h + 0.027), (s * 0.04, -0.105, h + 0.034), (s * 0.064, -0.085, h + 0.026)], [0.006, 0.0085, 0.004], 'Fabric', HAIR, seg=7, smooth_path=3)
        m.tube([(s * 0.002, -0.118, h - 0.056), (s * 0.026, -0.112, h - 0.06), (s * 0.05, -0.09, h - 0.078), (s * 0.058, -0.078, h - 0.092)], [0.012, 0.0145, 0.01, 0.003], 'Fabric', HAIR, seg=8, smooth_path=4)
        m.blob([((s * 0.082, 0.02, h + 0.01), (0.014, 0.04, 0.045)), ((s * 0.085, -0.01, h - 0.01), (0.008, 0.014, 0.035))], 'Fabric', HAIR, 0.009, 2, 500)
    m.blob([((0, 0.055, h + 0.0), (0.091, 0.062, 0.08)), ((0, 0.075, h - 0.06), (0.06, 0.035, 0.04))], 'Fabric', HAIR, 0.012, 2, 700)
    m.tube([(-0.02, -0.102, h - 0.078), (0, -0.105, h - 0.076), (0.02, -0.102, h - 0.078)], 0.004, 'Skin', '#8a4a3c', seg=6)
    # Cap.
    m.lathe([(0.099, 0), (0.101, 0.045), (0.108, 0.06), (0.138, 0.095), (0.137, 0.105), (0.1, 0.125), (0, 0.132)], 'Fabric', V, (0, 0.012, h + 0.045), seg=40, size=(1, 1.1, 1), rot=(4, 0, 0))
    m.lathe([(0.1025, 0.0), (0.1035, 0.004), (0.1045, 0.036), (0.103, 0.04)], 'Fabric', '#ffffff', (0, 0.012, h + 0.05), seg=40, size=(1, 1.1, 1), rot=(4, 0, 0), alpha=1)
    m.slab([(math.sin(a) * 0.1, 0.0 - math.cos(a) * 0.105 - 0.055 * math.cos(a) ** 1.0) if abs(a) < 1.3 else (math.sin(a) * 0.1, -math.cos(a) * 0.105) for a in (i * 0.1 for i in range(-14, 15))] + [(math.sin(a) * 0.092, -math.cos(a) * 0.098) for a in (i * 0.1 for i in range(14, -15, -1))], 0.006, 'Jewel', L, at((0, 0.006, h + 0.045), (14, 0, 0)))
    m.slab([(-0.02, 0.012), (-0.016, -0.012), (0, -0.024), (0.016, -0.012), (0.02, 0.012), (0, 0.028)], 0.01, 'Gold', GOLD, at((0, -0.118, h + 0.115), (76, 0, 0)), 0.002)
    return m, sk


def fist(kind, s, gx='y'):
    """A forearm and a fist closed round a bar at the origin. gx: which way the bar runs. The arm leaves towards +y."""
    m = Model('Hand')
    guard = kind == 'guard'
    k = 1.12 if guard else 0.98
    shapes = []
    r = 0.021 if gx == 'y' else 0.02
    if gx == 'y':  # like a torch: knuckles to the outside, thumb along the top
        wrist = Vector((s * 0.02, 0.115, -0.025))
        shapes += [(wrist, Vector((s * 0.034, 0.05, -0.012)), 0.029 * k, 0.031 * k), (Vector((s * 0.034, 0.05, 0.0)), Vector((s * 0.034, -0.03, 0.0)), 0.02 * k, 0.018 * k), (Vector((s * 0.03, 0.045, -0.022)), Vector((s * 0.03, -0.025, -0.02)), 0.018 * k, 0.016 * k)]
        for i in range(4):
            y = 0.045 - i * 0.0225
            pts = [Vector((math.cos(a) * (r + 0.011) * s, y, math.sin(a) * (r + 0.011))) for a in (0.2, -0.9, -2.0, -3.1, -4.0)]
            shapes += [(p, q, 0.0112 * k, 0.0105 * k) for p, q in zip(pts, pts[1:])]
        shapes += [(Vector((s * 0.03, 0.055, 0.012)), Vector((s * 0.014, 0.02, 0.034)), 0.016 * k, 0.0125 * k), (Vector((s * 0.014, 0.02, 0.034)), Vector((s * 0.0, -0.022, 0.035)), 0.0125 * k, 0.0095 * k)]
        elbow = Vector((s * 0.06, 0.42, -0.14))
    else:  # like a pistol: fingers wrap round the front of the grip
        wrist = Vector((s * 0.012, 0.105, -0.055))
        shapes += [(wrist, Vector((s * 0.02, 0.05, -0.04)), 0.029 * k, 0.03 * k), (Vector((s * 0.026, 0.035, -0.015)), Vector((s * 0.026, 0.03, -0.075)), 0.021 * k, 0.019 * k)]
        for i in range(4):
            z = -0.008 - i * 0.0215
            if i == 0:  # on the trigger
                pts = [Vector((s * 0.03, 0.035, z)), Vector((s * 0.031, -0.01, z + 0.004)), Vector((s * 0.018, -0.035, z + 0.004)), Vector((0, -0.028, z + 0.002))]
            else:
                pts = [Vector((s * 0.03, 0.03, z)), Vector((s * 0.031, -0.012, z)), Vector((s * 0.008, -0.03, z)), Vector((-s * 0.018, -0.018, z)), Vector((-s * 0.024, 0.008, z))]
            shapes += [(p, q, 0.0112 * k, 0.0102 * k) for p, q in zip(pts, pts[1:])]
        shapes += [(Vector((s * 0.012, 0.06, -0.01)), Vector((-s * 0.02, 0.03, 0.006)), 0.0155 * k, 0.0125 * k), (Vector((-s * 0.02, 0.03, 0.006)), Vector((-s * 0.026, -0.012, 0.008)), 0.0122 * k, 0.0095 * k)]
        elbow = Vector((s * 0.05, 0.42, -0.17))
    m.blob(shapes, 'Skin' if guard else 'Leather', '#c98f6c' if guard else '#0f1115', 0.0042, 3, 5200)
    d = (elbow - wrist).normalized()
    cuff = wrist + d * 0.02
    rot = [math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()]
    if guard:
        m.blob([(cuff + d * 0.035, elbow, 0.047, 0.062)], 'Fabric', '#dfe3ea', 0.012, 4, 700, alpha=0.86)
        m.lathe([(0.04, 0.0), (0.049, 0.002), (0.05, 0.045), (0.045, 0.05)], 'Fabric', '#dfe3ea', tuple(cuff), rot=rot, seg=28, alpha=0.86); m.ball(tuple(cuff + d * 0.02 + Vector((0, 0, 0.05))), 0.006, 'Paint', '#f5f5f5', seg=10)
    else:
        m.blob([(cuff + d * 0.02, elbow, 0.035, 0.05)], 'Fabric', '#262b35', 0.01, 4, 700)
        m.lathe([(0.033, 0.0), (0.039, 0.003), (0.041, 0.07), (0.036, 0.075)], 'Leather', '#171a21', tuple(cuff - d * 0.02), rot=rot, seg=28); m.ring(tuple(cuff + d * 0.032), 0.041, 0.0045, 'Fabric', '#ffffff', rot=rot, seg=26, sides=6, alpha=1)
    return m


def HandTorch(): return fist('guard', 1, 'y')
def HandPistol(): return fist('guard', -1, 'z')
def HandCutter(): return fist('thief', -1, 'y')


def HandFree():
    """The thief's left hand, open and ready."""
    m = Model('Hand')
    w = Vector((0, 0.1, 0))
    m.blob(hand_shapes(w, Vector((-0.12, -1, 0.12)), 1, 0.98, 0.42), 'Leather', '#0f1115', 0.0045, 2, 4500)
    e = Vector((0.1, 0.42, -0.15))
    d = (e - w).normalized()
    rot = [math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()]
    m.blob([(w + d * 0.04, e, 0.035, 0.05)], 'Fabric', '#262b35', 0.01, 4, 700)
    m.lathe([(0.033, 0.0), (0.039, 0.003), (0.041, 0.07), (0.036, 0.075)], 'Leather', '#171a21', tuple(w + d * 0.0), rot=rot, seg=28); m.ring(tuple(w + d * 0.052), 0.041, 0.0045, 'Fabric', '#ffffff', rot=rot, seg=26, sides=6, alpha=1)
    return m


HANDS = [HandTorch, HandPistol, HandCutter, HandFree]

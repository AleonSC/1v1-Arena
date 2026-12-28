"""Bends the characters' skin and clothes in Blender like the game does, for pictures: Rig.cs once more, and what DenSkin.cs does.

    M = matrices(limbs, long)     limbs: Stance's places, 16 rows or {name: row} of x, y, z and a quaternion in the game's axes. long: how much longer each arm is, slim: how thin the right one
    ob.data = bent(me, own, M)    a mesh out of Kid.fbx or Wear.fbx, if it bends(me). own: where that lies in the file

It needs nothing but Blender: other games' pictures use it too.
"""
import json, math, os
import bpy  # mathutils comes with it
import numpy as np
from mathutils import Matrix, Quaternion, Vector

PLAN = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'layout.json'))); B = PLAN['body']
BONES = PLAN['bones']; LIMBS = BONES[:16]; N = {n: i for i, n in enumerate(BONES)}
ONE = (1.0, 1.0, 1.0)
FLIP = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # the game's axes to Blender's


def about_z(deg): return Quaternion((0, 0, 1), math.radians(deg))


def resting():
    """Where the meshes were made: {bone: (place, turn)} in the game's axes."""
    straight, out = Quaternion(), {}; waist = Vector((0, B['waist'], 0)); neck = waist + Vector((0, B['neck'], 0))
    for n in BONES: out[n] = (Vector(), straight)
    for n in ('Chest', 'Waist'): out[n] = (waist, straight)
    for n in ('Head', 'Neck'): out[n] = (neck, straight)
    for s, way in (('L', -1), ('R', 1)):
        arm, leg = about_z(way * B['armout']), about_z(way * B['legout']); down = lambda q, l: q @ Vector((0, -l, 0))
        shoulder = waist + Vector((way * B['shoulderout'], B['shoulder'], 0)); elbow = shoulder + down(arm, B['arm']); wrist = elbow + down(arm, B['fore'])
        hip = Vector((way * B['hipout'], -B['hipdown'], 0)); knee = hip + down(leg, B['thigh']); ankle = knee + down(leg, B['shin'])
        for names, at, q in (('Arm Shoulder Upper Twist', shoulder, arm), ('Fore Elbow', elbow, arm), ('Hand Wrist', wrist, arm), ('Thigh Groin Leg Roll', hip, leg), ('Shin Knee', knee, leg), ('Foot Ankle', ankle, straight)):
            for n in names.split(): out[n + s] = (at, q)
    return out


REST = resting()
PAIRS = [('Waist', 'Hips', 'Chest'), ('Neck', 'Chest', 'Head')] + [(a + s, b + s, c + s) for s in 'LR' for a, b, c in (('Elbow', 'Arm', 'Fore'), ('Wrist', 'Fore', 'Hand'), ('Knee', 'Thigh', 'Shin'), ('Ankle', 'Shin', 'Foot'))]
ROOTS = [(t, l + s, h + s, w + s, r + s) for s in 'LR' for t, l, h, w, r in (('Chest', 'Arm', 'Shoulder', 'Upper', 'Twist'), ('Hips', 'Thigh', 'Groin', 'Leg', 'Roll'))]


def half(a, b): return a.slerp(b if a.dot(b) >= 0 else -b, 0.5)


def solve(limbs, long=(1, 1), slim=1, stub=False):
    """{bone: (place, turn, size)}, as Rig.Solve has it. stub: and Rig.Unarm after it."""
    if not isinstance(limbs, dict): limbs = dict(zip(LIMBS, limbs))
    out = {n: (Vector(v[:3]), Quaternion((v[6], v[3], v[4], v[5])), ONE) for n, v in limbs.items()}
    if 'Pad' not in out: out['Pad'] = (Vector(), Quaternion(), ONE)
    turn = lambda n: out[n][1] @ REST[n][1].conjugated()
    for bone, a, b in PAIRS: out[bone] = (out[b][0], half(turn(a) @ REST[bone][1], turn(b) @ REST[bone][1]), ONE)
    for trunk, limb, h, w, r in ROOTS:
        at, q, _ = out[limb]; t = out[trunk][1]; rest = REST[limb][1]; down = Vector((0, -1, 0)); swing = (rest @ down).rotation_difference(t.conjugated() @ (q @ down))
        out[h] = (at, t @ half(Quaternion(), swing) @ rest, ONE); out[w] = (at, t @ swing @ rest, ONE); out[r] = (at, half(t @ swing @ rest, q), ONE)
    for s, l, k in zip('LR', long, (1, slim)):
        hand = 0.5 + 0.5 * k; wrist = (k + hand) / 2; size = dict.fromkeys(('Arm', 'Fore', 'Upper', 'Twist'), (k, l, k)); size.update(Shoulder=(hand, 1, hand), Elbow=(k, 1, k), Wrist=(wrist, 1, wrist), Hand=(hand, hand, hand))
        for n, v in size.items(): out[n + s] = (*out[n + s][:2], v)
    for s, x in (('L', -0.004), ('R', 0.004)) if stub else ():
        seam = out['Arm' + s][0] + out['Chest'][1] @ Vector((x, -0.08, 0))
        for n in ('Fore', 'Hand', 'Upper', 'Twist', 'Elbow', 'Wrist', 'Arm'): out[n + s] = (seam, out[n + s][1], (0, 0, 0))
    return out


def matrices(limbs, long=(1, 1), slim=1, stub=False):
    """For every bone, what takes a spot in Blender's axes from where it was made to where it is now."""
    now = solve(limbs, long, slim, stub); all_ = []
    for n in BONES:
        at, q, l = now[n]; r, k = REST[n]
        m = Matrix.Translation(at) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((*l, 1)) @ (Matrix.Translation(r) @ k.to_matrix().to_4x4()).inverted(); all_.append(np.array(FLIP @ m @ FLIP.transposed()))
    return np.array(all_)


def moved(V, W, M, nor=None):
    """Spots, and normals, moved by bones. W: how much each of them does."""
    A = np.einsum('vb,bij->vij', W, M); P = np.einsum('vij,vj->vi', A[:, :3, :3], V) + A[:, :3, 3]
    if nor is None: return P
    q = np.einsum('vij,vj->vi', A[:, :3, :3], nor); return P, q / np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9)


def packed(W):
    """Four numbers for a spot: whole part a bone, the rest its share. Two sets of texture coordinates hold them, and DenSkin.cs reads them."""
    top = np.argsort(-W, axis=1, kind='stable')[:, :4]; return top + np.take_along_axis(W, top, 1) * 0.99


def unpacked(four):
    i = np.floor(four + 1e-4).astype(int); W = np.zeros((len(four), len(BONES))); np.add.at(W, (np.arange(len(four))[:, None], i), np.maximum(four - i, 0)); return W / W.sum(axis=1, keepdims=True)


def bends(me): return len(me.uv_layers) >= 3


def bent(me, own, M):
    """A copy of a mesh from the file, bent. It lies at 0 then."""
    me = me.copy(); n, k = len(me.vertices), len(me.loops); loops = np.empty(k, int); me.loops.foreach_get('vertex_index', loops)
    four = np.empty((k, 4)); uv = np.empty(k * 2, np.float32)
    for i in (0, 1): me.uv_layers[i + 1].data.foreach_get('uv', uv); four[:, i * 2:i * 2 + 2] = uv.reshape(-1, 2)
    each = np.empty((n, 4)); each[loops] = four; W = unpacked(each)
    V = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', V); nor = np.empty(k * 3, np.float32); me.corner_normals.foreach_get('vector', nor); o = np.array(own); t = o[:3, :3]
    V = V.reshape(-1, 3) @ t.T + o[:3, 3]; nor = nor.reshape(-1, 3) @ np.linalg.inv(t); nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9)
    A = np.einsum('vb,bij->vij', W, M); V = np.einsum('vij,vj->vi', A[:, :3, :3], V) + A[:, :3, 3]; nor = np.einsum('vij,vj->vi', A[loops][:, :3, :3], nor); nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9)
    me.vertices.foreach_set('co', V.astype(np.float32).ravel()); me.update(); me.normals_split_custom_set(nor.tolist()); return me

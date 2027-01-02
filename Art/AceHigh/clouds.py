"""Clouds, from real mist: heaps of balls frayed by noise, which Blender's Cycles then follows the light through.

    python3 clouds.py puffs      Puffs0.png, Puffs1.png: four puffs, each lit from six sides in turn, so that the game can put
                                 the sun anywhere. 0 holds the light from the right, the left and above, 1 from below, behind
                                 and in front; alpha is how solid it is.
    python3 clouds.py horizon    Horizon.png: the clouds all the way round, where the sky meets the sea.
"""
from base import *
from PIL import Image
bpy.utils.expose_bundled_modules()
import openvdb


def fray(shape, seed, slope=1.75):
    """Noise as clouds have it: the finer, the fainter. Around 0, about 1 either way."""
    rnd = np.random.default_rng(seed)
    f = np.fft.rfftn(rnd.standard_normal(shape, np.float32), axes=(0, 1, 2))
    k = np.sqrt(sum(np.square(g * s) for g, s in zip(np.meshgrid(*(np.fft.fftfreq(n) for n in shape[:2]), np.fft.rfftfreq(shape[2]), indexing='ij'), (64, 64, 64))))
    f *= 1 / np.maximum(k, 1.6) ** (slope + 0.9)
    v = np.fft.irfftn(f, shape, axes=(0, 1, 2)).astype(np.float32)
    return v / (v.std() * 2.2)


def heap(shape, cell, balls, seed, ragged=0.16, soft=0.10, slope=1.75):
    """How thick the mist is, 0 to 1, in every cell. balls: (x, y, z, r); the grid's middle is at nought."""
    best = np.full(shape, 9.0, np.float32)
    ax = [(np.arange(n) - (n - 1) / 2) * cell for n in shape]
    for x, y, z, r in balls:
        lo = [max(0, int((c - r * 1.7) / cell + (n - 1) / 2)) for c, n in zip((x, y, z), shape)]
        hi = [min(n, int((c + r * 1.7) / cell + (n - 1) / 2) + 2) for c, n in zip((x, y, z), shape)]
        if any(a >= b for a, b in zip(lo, hi)): continue
        gx, gy, gz = np.meshgrid(*(ax[i][lo[i]:hi[i]] for i in range(3)), indexing='ij', sparse=True)
        d = np.sqrt((gx - x) ** 2 + (gy - y) ** 2 + (gz - z) ** 2) - r
        s = tuple(slice(a, b) for a, b in zip(lo, hi))
        best[s] = np.minimum(best[s], d)
    best += fray(shape, seed, slope) * ragged
    return np.clip(-best / soft, 0, 1)


def billows(rnd, c, r, depth, shrink=0.52, count=9, up=0.15):
    """A ball with smaller balls growing out of it, and those have some too."""
    out = [(*c, r)]
    if depth == 0: return out
    for _ in range(count):
        v = rnd.normal(size=3); v /= np.linalg.norm(v); v[2] = v[2] * 0.85 + up; v /= np.linalg.norm(v)
        q = r * shrink * rnd.uniform(0.75, 1.2)
        out += billows(rnd, tuple(np.array(c) + v * r * rnd.uniform(0.72, 0.95)), q, depth - 1, shrink, max(3, count * 2 // 3), up)
    return out


def fill(name, grid, cell, thick):
    g = openvdb.FloatGrid(); g.copyFromArray(grid * thick, tolerance=0.004); g.name = 'density'
    n = grid.shape
    g.transform = openvdb.createLinearTransform([[cell, 0, 0, 0], [0, cell, 0, 0], [0, 0, cell, 0], [-(n[0] - 1) / 2 * cell, -(n[1] - 1) / 2 * cell, -(n[2] - 1) / 2 * cell, 1]])
    path = os.path.join(WORK, name + '.vdb'); openvdb.write(path, [g])
    v = bpy.data.volumes.new(name); v.filepath = path
    m = bpy.data.materials.new('mist'); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out, vol = nt.nodes.new('ShaderNodeOutputMaterial'), nt.nodes.new('ShaderNodeVolumePrincipled')
    vol.inputs['Color'].default_value = (1, 1, 1, 1); vol.inputs['Anisotropy'].default_value = 0.2; vol.inputs['Density'].default_value = 1
    nt.links.new(vol.outputs[0], out.inputs['Volume'])
    v.materials.append(m)
    o = bpy.data.objects.new(name, v); bpy.context.scene.collection.objects.link(o)
    return o


def lamp(energy, wide, color=(1, 1, 1)):
    l = bpy.data.lights.new('s', 'SUN'); l.energy, l.angle, l.color = energy, wide, color
    o = bpy.data.objects.new('s', l); bpy.context.scene.collection.objects.link(o)
    return o


def world(color, power):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True
    b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*color, 1); b.inputs[1].default_value = power


def snap(name, cam, size, samples, bounces, seed=0):
    c = bpy.context.scene.cycles
    bpy.context.scene.render.engine = 'CYCLES'
    c.volume_bounces, c.max_bounces, c.use_adaptive_sampling, c.seed = bounces, bounces + 2, False, seed
    shoot(name, cam, size, samples, True, 'Raw')


def puffs(which, size=256, samples=36):
    for k in which:
        kit.clear()
        rnd = np.random.default_rng(20 + k)
        balls = billows(rnd, (0, 0, -0.03), (0.55, 0.52, 0.58, 0.5)[k], 2, 0.56, 15)
        grid = heap((176,) * 3, 2.4 / 176, balls, 30 + k, 0.13, 0.14)
        fill(f'puff{k}', grid, 2.4 / 176, 14)
        solid = 1 - np.exp(-grid.sum(1) * 2.4 / 176 * 14)  # seen along y
        Image.fromarray((solid.T[::-1] * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC).save(os.path.join(WORK, f'puff{k}.png'))
        cam = eye((0, -10, 0), (0, 0, 0), 10); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.4
        o = lamp(2.7, 0.3); world((0, 0, 0), 0)
        for i, d in enumerate(((1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0), (0, -1, 0))):  # towards the light; the camera looks along +y
            o.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler()
            snap(f'puff{k}_{i}.png', cam, (size, size), samples, 7, i)
        print('puff', k, flush=True)


def gather(size=256):
    a, b = np.zeros((size * 2, size * 2, 4), np.float32), np.zeros((size * 2, size * 2, 4), np.float32)
    yy, xx = np.mgrid[0:size, 0:size] / (size - 1) * 2 - 1
    for k in range(4):
        y, x = (k // 2) * size, (k % 2) * size
        side = [np.asarray(Image.open(os.path.join(WORK, f'puff{k}_{i}.png')).convert('RGBA').resize((size, size)), np.float32) / 255 for i in range(6)]
        alpha = np.asarray(Image.open(os.path.join(WORK, f'puff{k}.png')), np.float32) / 255 * np.clip((1.0 - np.hypot(xx, yy)) / 0.1, 0, 1)
        lum = [s[..., :3].mean(-1) for s in side]
        a[y:y + size, x:x + size] = np.stack([lum[0], lum[1], lum[2], alpha], -1)
        b[y:y + size, x:x + size] = np.stack([lum[3], lum[4], lum[5], alpha], -1)
    top = np.percentile(np.concatenate([a[..., :3].ravel(), b[..., :3].ravel()]), 99.7)
    print('brightest', top)
    for name, v in (('Puffs0', a), ('Puffs1', b)):
        v[..., :3] = np.sqrt(np.clip(v[..., :3] / top, 0, 1))  # rooted, for finer steps in the dark; the shader squares it again
        Image.fromarray((np.clip(v, 0, 1) * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, name + '.png'), optimize=True)


BANKS = 13
STRIP = (4096, 352)  # 360 degrees by 31
PER = STRIP[0] / 360


def banks(which, samples=26):
    """Heaps of cloud as you would see them far off in one direction, with the game's own sun on them."""
    for k in which:
        kit.clear()
        rnd = np.random.default_rng(60 + k)
        cell, shape = 1 / 64, (384, 128, 176)  # 6 wide, 2 deep, 2.75 high
        balls, towers = [], rnd.integers(4, 8)
        for t in range(towers):
            x = rnd.uniform(-2.2, 2.2); big = rnd.uniform(0.35, 1.0) * (1.25 if t == 0 else 0.8)
            for h in range(int(2 + big * 3)):
                r = big * 0.55 * (1 - h * 0.13)
                balls += billows(rnd, (x + rnd.normal(0, 0.12 * big), rnd.uniform(-0.15, 0.15), -0.95 + h * big * 0.42), r, 1, 0.55, 13, 0.25)
        for _ in range(16): balls.append((rnd.uniform(-2.7, 2.7), rnd.uniform(-0.3, 0.3), -1.0 + rnd.uniform(0, 0.12), rnd.uniform(0.12, 0.32)))
        grid = heap(shape, cell, balls, 90 + k, 0.09, 0.09)
        z = (np.arange(shape[2]) - (shape[2] - 1) / 2) * cell
        grid *= np.clip((z + 1.12) / 0.1, 0, 1)[None, None, :]           # flat underneath
        x = np.abs((np.arange(shape[0]) - (shape[0] - 1) / 2) * cell)
        grid *= np.clip((2.95 - x) / 0.3, 0, 1)[:, None, None]
        fill(f'bank{k}', grid, cell, 13)
        solid = 1 - np.exp(-grid.sum(1) * cell * 13)
        cam = eye((0, -10, 0), (0, 0, 0), 10); cam.data.type = 'ORTHO'; cam.data.ortho_scale = shape[0] * cell
        size = (576, 264)
        Image.fromarray((solid.T[::-1] * 255).astype(np.uint8)).resize(size, Image.BICUBIC).save(os.path.join(WORK, f'bank{k}.png'))
        o = lamp(2.3, 0.06, (1, 0.93, 0.8)); world((0.42, 0.62, 1.0), 0.3)
        turn = 2 * math.pi * k / BANKS                                    # Unity's compass: 0 looks along +z, on to +x
        sun = Vector((-SUN.x, SUN.z, -SUN.y))                             # in Unity's axes
        right, ahead = Vector((math.cos(turn), 0, -math.sin(turn))), Vector((math.sin(turn), 0, math.cos(turn)))
        o.rotation_euler = Vector((sun.dot(right), sun.dot(ahead), sun.y)).to_track_quat('Z', 'Y').to_euler()
        snap(f'bankc{k}.png', cam, size, samples, 8, k)
        print('bank', k, flush=True)


def horizon():
    W, H = STRIP
    out = np.zeros((H, W, 4), np.float32)
    rnd = np.random.default_rng(3)
    for far in (1, 0):  # a row farther off, then the nearer one over it
        for k in range(BANKS):
            c = np.asarray(Image.open(os.path.join(WORK, f'bankc{k}.png')).convert('RGB'), np.float32) / 255
            a = np.asarray(Image.open(os.path.join(WORK, f'bank{k}.png')), np.float32)[..., None] / 255
            im = Image.fromarray((np.concatenate([c, a], -1) * 255).astype(np.uint8), 'RGBA')
            size = 0.62 if far else rnd.uniform(0.85, 1.25)
            w, h = int(576 * size), int(264 * size)
            v = np.asarray(im.resize((w, h), Image.LANCZOS), np.float32) / 255
            x = int((k + (0.5 if far else 0) + 0.5) / BANKS * W - w / 2) % W
            low = int(H - 3.0 * PER - (1.2 if far else rnd.uniform(1.5, 4.5)) * PER + 0.13 * h)  # where its foot is, from the top
            for i in range(w):
                y0 = low - h
                s = slice(max(0, y0), min(H, low)); q = v[s.start - y0:s.stop - y0, i]
                col = out[s, (x + i) % W]
                b = q[:, 3:4] * (0.8 if far else 1)
                col[:, :3] = q[:, :3] * b + col[:, :3] * (1 - b)
                col[:, 3:4] = b + col[:, 3:4] * (1 - b)
                out[s, (x + i) % W] = col
    a = out[..., 3:4]
    rgbv = np.where(a > 0.003, out[..., :3] / np.maximum(a, 0.003), 0)
    print('brightest', np.percentile(rgbv[a[..., 0] > 0.6], 99.5))
    rgbv = np.clip(rgbv / np.percentile(rgbv[a[..., 0] > 0.6], 99.5), 0, 1) ** 0.5  # rooted, as the puffs are
    Image.fromarray((np.concatenate([rgbv, a], -1) * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Horizon.png'), optimize=True)


if __name__ == '__main__':
    import time
    t = time.time()
    what, rest = sys.argv[1], [int(v) for v in sys.argv[2:]]
    if what == 'try': puffs([0], 128, 12)
    if what == 'puffs': puffs(rest or range(4)); gather()
    if what == 'horizon': banks(rest or range(BANKS)); horizon()
    if what == 'gather': gather(); horizon()
    print(round(time.time() - t), 's')

"""How the lamps, the shop windows and the signs light the streets, seen from above: Resources/Getaway/Glow.png.
rgb: the light at the height of a car (square root of half of it), with the buildings throwing shadows; alpha: how much sky is seen from there.
It covers 256 metres each way from the middle of town. GetawayLight.cginc reads it."""
from bench import *
from PIL import Image

SIZE, REACH = 1024, 256.0


def baked(lights, steps=40, wide=30.0):
    cell = 2 * REACH / SIZE
    spot = (np.arange(SIZE) + 0.5) * cell - REACH
    solid = np.zeros((SIZE, SIZE), dtype=np.float32)  # [z, x]
    tall = np.zeros((SIZE, SIZE), dtype=np.float32)
    k = lambda v: int(np.clip(round((v + REACH) / cell), 0, SIZE))
    boxes = [(b['mid'], b['half'], b['tall']) for b in CITY['buildings'] + CITY['walls'] if b['tall'] > 3.5]
    for (x, z), (w, d), h in boxes:
        solid[k(z - d):k(z + d), k(x - w):k(x + w)] = 1; tall[k(z - d):k(z + d), k(x - w):k(x + w)] = h
    sum_ = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    n = int(wide / cell)
    for x, y, z, col, strong in lights:
        if abs(x) > REACH + wide or abs(z) > REACH + wide: continue
        a0, a1, b0, b1 = k(x) - n, k(x) + n, k(z) - n, k(z) + n
        a0, b0, a1, b1 = max(a0, 0), max(b0, 0), min(a1, SIZE), min(b1, SIZE)
        if a1 <= a0 or b1 <= b0: continue
        px, pz = np.meshgrid(spot[a0:a1], spot[b0:b1])
        dx, dz = px - x, pz - z
        far = dx * dx + dz * dz
        fall = np.clip(1 - far / (wide * wide), 0, 1) ** 2 / (1 + far * 0.028) * (0.55 + 0.45 * min(1.0, y / 5) / np.sqrt(1 + far / (y * y + 6)))
        seen = np.ones_like(fall)
        for s in range(1, steps):  # on the way there: is anything as tall as the light in between?
            t = s / steps
            i = np.clip(((x + dx * t + REACH) / cell).astype(int), 0, SIZE - 1); j = np.clip(((z + dz * t + REACH) / cell).astype(int), 0, SIZE - 1)
            wall = (solid[j, i] > 0) & (tall[j, i] > 1 + (y - 1) * (1 - t))
            near = np.hypot(dx * t, dz * t) < 1.6  # a sign hangs on its own wall
            seen *= np.where(wall & ~near, 0.72, 1.0)
        for c in range(3): sum_[b0:b1, a0:a1, c] += fall * seen * col[c] ** 1.8 * strong
    # The light in the walls themselves: what is beside them, so that nothing goes dark at the foot of a house.
    def blur(q, r):
        for axis in (0, 1):
            c = np.cumsum(np.pad(q, [(r + 1, r) if a == axis else (0, 0) for a in range(q.ndim)], mode='edge'), axis=axis)
            q = (np.take(c, range(2 * r + 1, c.shape[axis]), axis) - np.take(c, range(0, c.shape[axis] - 2 * r - 1), axis)) / (2 * r + 1)
        return q
    free = 1 - solid
    for r in (2, 4, 8, 16):
        w = blur(free, r); v = blur(sum_ * free[..., None], r) / np.maximum(w, 1e-3)[..., None]
        hole = (free < 0.5) & (w > 0.02); sum_[hole] = v[hole]; free[hole] = 1
    sum_ = blur(sum_, 1)
    sky = 1 - blur(blur(np.clip(tall / 16, 0, 1.4), 9), 9) * 0.85
    near = 1 - blur(blur(solid, 2), 2) * 0.55
    return sum_, np.clip(sky, 0, 1) * np.where(solid > 0.5, 1.0, near)


def save(lights):
    light, sky = baked(lights)
    q = np.dstack([np.sqrt(np.clip(light / 2, 0, 1)), sky]) * 255 + 0.5
    im = Image.fromarray(np.clip(q, 0, 255).astype(np.uint8)[::-1], 'RGBA')  # the top of a picture is north
    im.save(os.path.join(OUT, 'Glow.png'), optimize=True)
    print('Glow.png', [round(float(v), 2) for v in (light.max(), light.mean())], os.path.getsize(os.path.join(OUT, 'Glow.png')) // 1024, 'kB')
    return im


if __name__ == '__main__':
    lights = json.load(open(os.path.join(WORK, 'lights.json')))  # city.py writes it
    im = save(lights); im.convert('RGB').save(os.path.join(WORK, 'glow.png')); im.getchannel('A').save(os.path.join(WORK, 'sky.png'))

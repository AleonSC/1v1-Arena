"""The pictures on the people: a colour picture and a picture of the bumps for each, painted a spot at a time from where the
spot is on the body, so nothing shows where the pieces of the picture meet (pip install xatlas scipy pillow).

A colour picture's alpha says how much of a spot takes the person's own colour for that part (coat, skin and so on: the game
chooses it), so buttons, lips and stitching can keep theirs on a coat or a face.
"""
import numpy as np
import xatlas
from PIL import Image
from scipy import ndimage

# ---------------------------------------------------------------- unwrapping


def unwrap(verts, tris, group, stretch, size):
    """Lays every triangle flat on one square picture. stretch: per group, how much more room than its size it gets.
    Returns, per corner of every triangle, where on the picture it is (0 to 1, y up)."""
    p = verts.copy()
    for i, (g, k) in enumerate(stretch.items()):
        on = np.unique(tris[group == g])
        p[on] = p[on] * k + np.array([0, 0, 10.0 * (i + 1)])
    atlas = xatlas.Atlas()
    atlas.add_mesh(p.astype(np.float32), tris.astype(np.uint32))
    chart, pack = xatlas.ChartOptions(), xatlas.PackOptions()
    chart.max_iterations = 2
    pack.resolution, pack.padding, pack.bilinear = size, 3, True
    atlas.generate(chart, pack)
    vmap, index, uvs = atlas[0]
    assert len(index) == len(tris)
    return uvs[index]


def lay(verts, tris, uv, normals, size):
    """For every spot of the picture that a triangle covers: the triangle, and where on the body it is."""
    tri = np.full((size, size), -1, np.int32); bary = np.zeros((size, size, 3), np.float32)
    xy = uv * size - 0.5
    for t in range(len(tris)):
        a, b, c = xy[t]
        lo = np.floor(np.minimum(np.minimum(a, b), c) - 0.7).astype(int); hi = np.ceil(np.maximum(np.maximum(a, b), c) + 0.7).astype(int)
        lo = np.clip(lo, 0, size - 1); hi = np.clip(hi, 0, size - 1)
        det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9: continue
        xs, ys = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        w1 = ((xs - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (ys - a[1])) / det
        w2 = ((b[0] - a[0]) * (ys - a[1]) - (xs - a[0]) * (b[1] - a[1])) / det
        w0 = 1 - w1 - w2
        edge = 0.9 / max(abs(det) ** 0.5, 1.0)  # half a spot over the edge, so that nothing is missed between triangles
        inside = (w0 >= -edge) & (w1 >= -edge) & (w2 >= -edge)
        strict = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        take = inside & (strict | (tri[ys, xs] < 0))
        tri[ys[take], xs[take]] = t
        bary[ys[take], xs[take]] = np.stack([w0, w1, w2], -1)[take]
    on = tri >= 0
    t = tri[on]; w = bary[on]
    spot = (verts[tris[t]] * w[..., None]).sum(1)
    nor = (normals[t] * w[..., None]).sum(1); nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9)
    return on, t, spot, nor


def axes(verts, tris, uv):
    """Per triangle, which way on the body the picture's right and up go."""
    e1, e2 = verts[tris[:, 1]] - verts[tris[:, 0]], verts[tris[:, 2]] - verts[tris[:, 0]]
    d1, d2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    r = 1 / np.where(np.abs(det) < 1e-14, 1e-14, det)
    t = (e1 * d2[:, 1, None] - e2 * d1[:, 1, None]) * r[:, None]
    b = (e2 * d1[:, 0, None] - e1 * d2[:, 0, None]) * r[:, None]
    t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9); b /= np.maximum(np.linalg.norm(b, axis=1, keepdims=True), 1e-9)
    return t, b


# ---------------------------------------------------------------- noise


def _hash(i, seed):
    h = (i[:, 0] * 374761393 + i[:, 1] * 668265263 + i[:, 2] * 1274126177 + seed * 1442695041) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1103515245) & 0xffffffff
    return ((h ^ (h >> 16)) & 0xffff) / 65535.0


def noise(p, freq, seed=0):
    """-1 to 1, smooth, with about freq bumps to the metre. freq may be three numbers."""
    q = p * np.array(freq, float)
    i = np.floor(q).astype(np.int64); f = q - i; f = f * f * (3 - 2 * f)
    out = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                out = out + w * _hash(i + np.array([dx, dy, dz]), seed)
    return out * 2 - 1


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def line(d, wide, soft=None):
    """1 within wide of a line, fading out over soft. d: distance from it."""
    soft = wide if soft is None else soft
    return 1 - smooth((np.abs(d) - wide) / max(soft, 1e-6))


def near(p, points):
    """How far each spot is from a line through points."""
    out = np.full(len(p), 9.0)
    for a, b in zip(points, points[1:]):
        a, b = np.array(a, float), np.array(b, float); ab = b - a
        t = np.clip((p - a) @ ab / max(ab @ ab, 1e-12), 0, 1)
        out = np.minimum(out, np.linalg.norm(p - a - t[:, None] * ab, axis=1))
    return out


def mix(a, b, t):
    return a + (np.array(b, float) - a) * np.clip(t, 0, 1)[:, None]


class Look:
    """What a painter fills in: colour (as on screen), how much of the person's own colour it takes, and bumps in metres."""

    def __init__(self, n, colour, mask):
        self.rgb = np.tile(np.array(colour, float), (n, 1))
        self.mask = np.full(n, float(mask))

    def shade(self, k): self.rgb *= (k[:, None] if np.ndim(k) else k)

    def put(self, colour, t, mask=0.0):
        """Lays another colour over, t of the way; mask: how much of the person's colour that takes."""
        t = np.clip(t, 0, 1)
        self.rgb = mix(self.rgb, colour, t)
        self.mask = self.mask + (mask - self.mask) * t


def paint(verts, tris, uv, normals, material, painters, size, blur=0.55):
    """material: per triangle, which of the painters. Each painter has colour(p, n) -> Look and height(p) -> metres.
    Returns the two pictures."""
    on, t, spot, nor = lay(verts, tris, uv, normals, size)
    right, up = axes(verts, tris, uv)
    m = material[t]
    rgb = np.zeros((len(t), 3)); mask = np.zeros(len(t)); bump = np.zeros((len(t), 3))
    e = 0.0012
    for i, painter in enumerate(painters):
        sel = m == i
        if not sel.any(): continue
        p, n = spot[sel], nor[sel]
        look = painter.colour(p, n)
        rgb[sel] = look.rgb; mask[sel] = look.mask
        tt, bb = right[t[sel]], up[t[sel]]
        tt = tt - n * (tt * n).sum(1, keepdims=True); tt /= np.maximum(np.linalg.norm(tt, axis=1, keepdims=True), 1e-9)
        bb = bb - n * (bb * n).sum(1, keepdims=True); bb /= np.maximum(np.linalg.norm(bb, axis=1, keepdims=True), 1e-9)
        dx = (painter.height(p + tt * e) - painter.height(p - tt * e)) / (2 * e)
        dy = (painter.height(p + bb * e) - painter.height(p - bb * e)) / (2 * e)
        q = np.stack([-dx, -dy, np.ones(len(p))], 1)
        bump[sel] = q / np.linalg.norm(q, axis=1, keepdims=True)
    colour = np.zeros((size, size, 4)); colour[on, :3] = np.clip(rgb, 0, 1); colour[on, 3] = np.clip(mask, 0, 1)
    bumps = np.zeros((size, size, 3)); bumps[..., 2] = 1; bumps[on] = bump
    # out past the edges, so that smaller copies of the picture don't pull in the empty part
    _, (iy, ix) = ndimage.distance_transform_edt(~on, return_indices=True)
    colour, bumps = colour[iy, ix], bumps[iy, ix]
    # The bumps at half the size, and both in steps of three, which nobody sees and which halves what they weigh.
    bumps = bumps.reshape(size // 2, 2, size // 2, 2, 3).mean((1, 3))
    bumps /= np.maximum(np.linalg.norm(bumps, axis=2, keepdims=True), 1e-9)
    steps = lambda x: np.clip((x * 255 / 3).round() * 3, 0, 255).astype(np.uint8)
    img = steps(colour[::-1]); img[..., 3] = (colour[::-1, :, 3] * 255 + 0.5).astype(np.uint8)
    return Image.fromarray(img, 'RGBA'), Image.fromarray(steps(bumps[::-1] * 0.5 + 0.5), 'RGB')

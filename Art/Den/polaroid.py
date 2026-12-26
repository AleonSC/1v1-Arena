"""The instant camera, the ledge it lives on, the album next to it, a print, and the magnets that hold prints on the fridge.

    python3 export.py Polaroid      the model
    python3 look.py shown           a look at all of it
"""
from base import *

CREAM, DARK = '#efe6d2', '#26262b'
STRIPES = ('#2a8f96', '#4fae5a', '#e8b820', '#e07a1e', '#c0392f')
BODY = (0.132, 0.092, 0.100)          # the camera: across, deep, high
PRINT = (0.144, 0.174, 0.126, 0.0145)  # across, high, the picture's side, and how far that sits above the middle. Album.cs has the same.
ALBUM = (0.205, 0.158, 0.030)


def star(points, outer, inner, first=90.0):
    return [(math.cos(a) * (outer, inner)[i % 2], math.sin(a) * (outer, inner)[i % 2]) for i, a in enumerate(math.radians(first + k * 180 / points) for k in range(points * 2))]


def Camera(m):
    """Its middle at the origin, looking along -y."""
    w, d, h = BODY; f = -d / 2; m.part = 'Camera'
    m.box((0, 0.004, -0.004), (w, d - 0.008, h - 0.008), 'Plastic', CREAM, bevel=0.010, seg=4)
    m.box((0, 0.010, h / 2 - 0.006), (w - 0.030, d - 0.034, 0.018), 'Plastic', CREAM, bevel=0.007, seg=3)
    m.box((0, f + 0.0065, 0.030), (w - 0.010, 0.010, 0.034), 'Plastic', DARK, bevel=0.004, seg=3)  # the dark band with everything that looks out of it
    # Five stripes, from the lens down over its lip.
    for i, c in enumerate(STRIPES):
        x = (i - 2) * 0.0064; m.box((x, f + 0.0035, -0.031), (0.0064, 0.0018, 0.030), 'Paint', c, smooth=1)
    m.lathe([(0, 0.0), (0.0335, 0.0), (0.0335, 0.010), (0.0300, 0.014), (0.0275, 0.014), (0.0265, 0.010), (0.0150, 0.007), (0.0150, 0.0055), (0, 0.0055)], 'Plastic', DARK, c=(0, f + 0.004, 0.003), rot=(90, 0, 0), seg=40)
    m.ring((0, f - 0.0085, 0.003), 0.0300, 0.0014, 'Steel', '#cfd3d6', rot=(90, 0, 0), seg=40, sides=6)
    m.ball((0, f - 0.0005, 0.003), (0.0145, 0.0050, 0.0145), 'Gloss', '#141c2e', seg=24)
    m.ball((-0.0045, f - 0.0050, 0.0075), (0.0030, 0.0008, 0.0022), 'Paint', '#c9d8ee', seg=10)
    m.box((-0.042, f + 0.0012, 0.031), (0.022, 0.0030, 0.018), 'Gloss', '#1b2233', bevel=0.0012, seg=2)  # the window you look through
    m.box((0.043, f + 0.0012, 0.031), (0.030, 0.0030, 0.021), 'Steel', '#dfe3e6', bevel=0.0015, seg=2)
    m.cyl((-0.047, f - 0.0010, -0.006), 0.0088, 0.008, 'Gloss', '#d8321f', rot=(90, 0, 0), seg=24, bevel=0.002)  # the button
    m.cyl((-0.047, f + 0.0025, -0.006), 0.0112, 0.004, 'Steel', '#cfd3d6', rot=(90, 0, 0), seg=24, bevel=0.001)
    m.box((0, f + 0.004, -0.046), (w - 0.004, 0.014, 0.014), 'Plastic', shade(CREAM, 0.90), bevel=0.004, seg=3)  # the lip, and the slot in it
    m.box((0, f - 0.0032, -0.0445), (0.096, 0.0012, 0.0040), 'Paint', '#101012', smooth=1)
    m.box((-0.042, d / 2 - 0.001, 0.031), (0.026, 0.010, 0.022), 'Rubber', DARK, bevel=0.004, seg=3); m.box((-0.042, d / 2 + 0.0042, 0.031), (0.015, 0.0010, 0.011), 'Gloss', '#1b2233', smooth=1)  # where the eye goes
    m.box((0.012, d / 2 - 0.0002, -0.006), (0.080, 0.0020, 0.052), 'Plastic', shade(CREAM, 0.92), bevel=0.0009, seg=1); m.cyl((0.036, d / 2 + 0.0006, 0.032), 0.0085, 0.003, 'Plastic', DARK, rot=(90, 0, 0), seg=20, bevel=0.0008)
    for s in (-1, 1): m.ring((s * (w / 2 + 0.0015), 0.010, 0.024), 0.0052, 0.0013, 'Steel', '#cfd3d6', rot=(0, 90, 0), seg=16, sides=6)
    m.part = 'Bulb'; m.box((0.043, f - 0.0010, 0.031), (0.025, 0.0022, 0.016), 'Glow', '#fff6e2', smooth=1, alpha=0.0)


def Print(m):
    """An empty one, its front along -y. The picture on it is the game's."""
    m.part = 'Print'; w, h, side, up = PRINT
    m.box((0, 0.0009, 0), (w, 0.0018, h), 'Paint', '#f7f4ec', smooth=1)
    m.box((0, 0.0021, up), (side + 0.006, 0.0006, side + 0.006), 'Paint', '#2b2b2f', smooth=1)


def Magnets(m):
    """Their backs at the origin, on whatever they hold; out along -y."""
    def flat(outline, col, deep=0.0055, mat='Plastic', y=0.0, bevel=0.0012): m.slab(outline, deep, mat, col, m=at((0, y, 0), (90, 0, 0)), bevel=bevel)
    m.part = 'Magnet0'; m.lathe([(0, 0), (0.0135, 0), (0.0135, 0.004), (0.0110, 0.0075), (0, 0.0085)], 'Gloss', '#d8321f', rot=(90, 0, 0), seg=28)
    m.part = 'Magnet1'; flat(star(5, 0.0185, 0.0088), '#f2b51d', bevel=0.0018)
    m.part = 'Magnet2'; heart = [(0.0155 * math.sin(t) ** 3, 0.00102 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) + 0.002) for t in np.linspace(0, 2 * math.pi, 41)[:-1]]; flat(heart[::-1], '#e4528f', bevel=0.0007)
    m.part = 'Magnet3'; half = lambda r, k=18: [(math.cos(a) * r, math.sin(a) * r + 0.008) for a in np.linspace(math.pi, 2 * math.pi, k)]  # a slice of melon
    flat(half(0.0200), '#2f8f4a', 0.0050); flat(half(0.0178), '#eef3d8', 0.0056, 'Paint', bevel=0.0); flat(half(0.0162), '#e8433a', 0.0064, 'Paint', bevel=0.0)
    for x, z in ((-0.0085, 0.0035), (-0.0030, 0.0040), (0.0030, 0.0040), (0.0085, 0.0035), (-0.0050, -0.0018), (0.0, -0.0025), (0.0050, -0.0018)): m.ball((x, -0.0064, z), (0.0009, 0.0006, 0.0016), 'Paint', '#1c1512', seg=8)
    m.part = 'Magnet4'; m.lathe([(0, 0), (0.0160, 0), (0.0160, 0.0035), (0.0145, 0.0052), (0, 0.0060)], 'Gloss', '#f7cf2e', rot=(90, 0, 0), seg=32)
    for s in (-1, 1): m.ball((s * 0.0050, -0.0060, 0.0042), (0.0017, 0.0008, 0.0028), 'Paint', '#1c1512', seg=10)
    m.tube([(math.sin(a) * 0.0088, -0.0060, 0.0008 - math.cos(a) * 0.0088) for a in np.linspace(-1.15, 1.15, 11)], 0.0010, 'Paint', '#1c1512', seg=6)
    m.part = 'Magnet5'; flat([(0.004, 0.021), (-0.0105, -0.002), (-0.0015, -0.002), (-0.0055, -0.021), (0.0105, 0.0045), (0.0015, 0.0045)], '#38b6c9', bevel=0.0014)


def Album(m):
    """Closed, standing on its long side: the middle of its foot at the origin, its cover along -y."""
    w, h, d = ALBUM; m.part = 'Album'; red = '#7c2f3a'
    for s in (-1, 1): m.box((0, s * (d / 2 - 0.0016), h / 2), (w, 0.0032, h), 'Cloth', red, bevel=0.0012, seg=2)
    m.box((w / 2 - 0.0016, 0, h / 2), (0.0032, d, h), 'Cloth', shade(red, 0.8), bevel=0.0012, seg=2)  # its spine
    m.box((-0.003, 0, h / 2), (w - 0.010, d - 0.0070, h - 0.010), 'Paint', '#2b2724', smooth=1)
    for k in range(6): m.box((-0.004, -0.0095 + k * 0.0038, h / 2), (w - 0.009, 0.0010, h - 0.009), 'Paint', '#d9ccb0', smooth=1)
    for z in (0.028, h - 0.028): m.cyl((w / 2 - 0.016, -d / 2 - 0.0002, z), 0.0032, 0.0014, 'Steel', '#d8b25a', rot=(90, 0, 0), seg=16)
    m.box((w / 2 - 0.028, -d / 2 - 0.0002, h / 2), (0.0014, 0.0010, h - 0.004), 'Paint', shade(red, 0.6), smooth=1)
    # A print on the cover, held by its corners: a sun over the sea.
    keep, m.place = m.place, m.place @ at((-0.018, -d / 2 - 0.0008, h / 2 + 0.004), (0, -4, 0)); a, b = 0.086, 0.100
    m.box((0, 0, 0), (a, 0.0014, b), 'Paint', '#f7f4ec', smooth=1); m.box((0, -0.0010, 0.020), (0.074, 0.0008, 0.040), 'Paint', '#f29b56', smooth=1); m.box((0, -0.0010, -0.008), (0.074, 0.0008, 0.018), 'Paint', '#2a6f86', smooth=1); m.box((0, -0.0011, -0.020), (0.074, 0.0008, 0.010), 'Paint', '#ecd9a6', smooth=1)
    m.cyl((0.008, -0.0015, 0.013), 0.0125, 0.0008, 'Paint', '#fff0b8', rot=(90, 0, 0), seg=28)
    m.place = keep
    m.tube([(-w / 2 + 0.030, -d / 2 - 0.0012, 0.0), (-w / 2 + 0.030, -d / 2 - 0.0012, h)], 0.0022, 'Cloth', '#e0b24a', seg=6, flat=0.4)


def Ledge(m):
    """Its top at 0 and its back against the wall, at the origin."""
    m.part = 'Ledge'; w, d = 0.60, 0.145
    m.box((0, -d / 2, -0.011), (w, d, 0.022), 'Wood', '#c98f56', bevel=0.004, seg=2)
    m.box((0, -d + 0.004, 0.006), (w - 0.010, 0.006, 0.014), 'Wood', '#c98f56', bevel=0.002, seg=1)  # so that nothing slides off
    for s in (-1, 1):
        x = s * (w / 2 - 0.085); m.box((x, -0.004, -0.058), (0.018, 0.008, 0.078), 'Steel', DARK, bevel=0.0015, seg=1); m.tube([(x, -0.008, -0.090), (x, -0.050, -0.074), (x, -0.094, -0.024)], 0.0045, 'Steel', DARK, seg=8, smooth_path=4)


def Polaroid():
    m = Model('Polaroid')
    for f in (Camera, Print, Magnets, Album, Ledge): f(m)
    return m


def shown():
    """All of it side by side, for look.py."""
    m = Model('Polaroid'); keep = m.place
    for f, x, z in ((Camera, -0.14, 0.05), (Print, 0.04, 0.087), (Album, 0.27, 0)): m.place = keep @ move(x, 0, z); f(m)
    m.place = keep @ move(0.08, 0.06, 0); Ledge(m)
    all_ = Model('All'); Magnets(all_)
    for (part, mat), b in all_.bins.items(): one = Model('One'); one.bins[('Magnet', mat)] = b; m.merge(one, move(-0.18 + int(part[-1]) * 0.055, 0, 0.17))
    m.place = keep
    return m

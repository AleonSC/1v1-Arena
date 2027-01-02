"""The Earth outside the window: python3 earth.py -> Earth.png (longitude across, latitude up; its alpha is how thick the clouds are)

The coasts come from the land mask in the package global-land-mask (pip install global-land-mask), which is made from NOAA's GLOBE,
in the public domain. The colours and the clouds are made up here.
"""
import os
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'LooseEnds')
W, H = 2048, 1024


def mask():
    import global_land_mask
    a = np.load(os.path.join(os.path.dirname(global_land_mask.__file__), 'globe_combined_mask_compressed.npz'))
    sea = a['mask']  # true where there's water, from north to south
    im = Image.fromarray((~sea).astype(np.uint8) * 255)
    return np.asarray(im.resize((W, H), Image.BOX), np.float32) / 255


rand = np.random.default_rng(21)


def noise(scale, octaves=5, warp=None, stretch=1.0):
    """Goes round seamlessly from side to side: read off a ball in a cube of random numbers."""
    lat, lon = np.meshgrid(np.linspace(np.pi / 2, -np.pi / 2, H), np.linspace(-np.pi, np.pi, W, endpoint=False), indexing='ij')
    p = np.stack([np.cos(lat) * np.cos(lon), np.sin(lat) * stretch, np.cos(lat) * np.sin(lon)])
    if warp is not None: p = p + warp
    out, k = np.zeros((H, W), np.float32), 1.0
    for _ in range(octaves):
        cube = rand.random((32, 32, 32)).astype(np.float32)
        out += k * nd.map_coordinates(cube, [(q * scale + 40) % 32 for q in p], order=1, mode='grid-wrap'); scale *= 2.03; k *= 0.52
    out -= out.min(); return out / out.max()


def main():
    land = mask()
    os.makedirs(os.path.join(HERE, 'work'), exist_ok=True)
    Image.fromarray((land * 255).astype(np.uint8)).resize((512, 256)).save(os.path.join(HERE, 'work', 'land.png'))
    lat = np.linspace(90, -90, H)[:, None] * np.ones((1, W)); lon = np.linspace(-180, 180, W)[None] * np.ones((H, 1))
    n, fine = noise(3), noise(14, 4)
    blob = lambda la, lo, a, b: np.exp(-((lat - la) / a) ** 2 - ((lon - lo) / b) ** 2)
    dry = np.clip(1.5 * (blob(22, 8, 11, 34) + blob(24, 46, 10, 14) + blob(-25, 132, 10, 16) + blob(41, 80, 9, 34) + blob(32, 66, 8, 14) + blob(-23, 20, 8, 9) + blob(33, -110, 9, 10) + blob(-24, -69, 14, 5)) + (n - 0.5) * 0.7, 0, 1)
    mix = lambda a, b, t: a + (b - a) * t[..., None]
    c = lambda h: (np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255) ** 2.2
    green = mix(c('2f5a2a') * np.ones((H, W, 1)), c('6f7f3d'), np.clip(fine * 1.3 - 0.2, 0, 1))
    green = mix(green, c('4d5a3c'), np.clip((np.abs(lat) - 45) / 18, 0, 1))
    ground = mix(green, c('c59a63') * (0.75 + 0.5 * fine[..., None]), dry)
    ice = np.clip((np.abs(lat + (n - 0.5) * 16) - np.where(lat > 0, 68, 63)) / 6, 0, 1)
    shelf = np.clip(nd.gaussian_filter(land, 5, mode=('nearest', 'wrap')) * 2.2, 0, 1)
    sea = mix(c('0b2a55') * np.ones((H, W, 1)), c('1d6f95'), shelf * 0.8)
    a = mix(sea, ground, np.clip(land * 1.4 - 0.2, 0, 1)); a = mix(a, c('eef4f8'), ice * np.clip(land + np.clip((np.abs(lat) + (fine - 0.5) * 12 - 74) / 3, 0, 1), 0, 1))
    w = np.stack([noise(2.2, 3), noise(2.6, 3), noise(2.4, 3)]) - 0.5
    cloud = noise(3.4, 6, warp=w * 0.75, stretch=1.9)
    band = 0.10 * np.cos(np.radians(lat * 6)) + 0.05 * np.clip((np.abs(lat) - 40) / 20, 0, 1)
    cloud = np.clip((cloud + band - 0.50) / 0.24, 0, 1) ** 1.3
    print('clouds over', (cloud > 0.3).mean().round(2), 'of it, land', (land > 0.5).mean().round(2))
    rgb = np.clip(a, 0, 1) ** (1 / 2.2)
    im = np.dstack([rgb, cloud])
    Image.fromarray((np.clip(im, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'Earth.png'), optimize=True)
    print(os.path.getsize(os.path.join(OUT, 'Earth.png')) >> 10, 'KB')


if __name__ == '__main__': main()

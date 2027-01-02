"""Four inks on cream paper, like a picture book from a cheap press: works out how much of each makes every colour of the models."""
import itertools
import numpy as np

# As in Resources/EyeSpy/SpyPrint.shader and print.html. Yellow, pink, blue, and a dark one for the lines.
PAPER = np.array((0.973, 0.941, 0.871))
INKS = np.array(((1.00, 0.80, 0.16), (1.00, 0.47, 0.56), (0.18, 0.60, 0.86), (0.19, 0.15, 0.33)))
STEPS = 0, 0.2, 0.4, 0.65, 1.0


def lab(c):
    c = np.asarray(c, float); c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92)
    xyz = c @ np.array(((0.4124, 0.2126, 0.0193), (0.3576, 0.7152, 0.1192), (0.1805, 0.0722, 0.9505))) / (0.9505, 1, 1.089)
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack((116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])), -1)


def printed(d):
    """What dots that cover so much of the paper (n x 4) look like from afar."""
    d = np.asarray(d, float)[..., None]
    return PAPER * np.prod(1 - d * (1 - INKS), axis=-2)


def separate(colours):
    """n x 3 colours to n x 4 amounts of ink. Brighter than they were, with as few inks as will do."""
    mixes = np.array([m for m in itertools.product(STEPS, STEPS, STEPS, (0, 0.2, 0.45, 0.85)) if sum(v > 0 for v in m) <= 3])
    looks = lab(printed(mixes)); cost = (mixes > 0).sum(1) * 1.2 + ((mixes > 0) & (mixes < 1)).sum(1) * 1.6 + (mixes[:, 3] > 0) * 4 + (mixes[:, 3] > 0.5) * 6
    out = []
    for c in np.asarray(colours, float):
        want = lab(c); chroma = np.hypot(*want[1:])
        if chroma > 12: want[1:] *= 1.25
        want[0] = 32 + want[0] * 0.70 if chroma > 12 or want[0] > 30 else 12 + want[0]  # paper is never as dark as a screen
        # The right hue matters most, then how strong it is, and how light it is least of all
        turn = np.abs(looks[:, 1] * want[2] - looks[:, 2] * want[1]) / max(chroma, 6)
        away = np.sqrt(((looks - want) ** 2 * (0.7, 0.55, 0.55)).sum(1) + turn ** 2) + cost + (chroma > 25) * mixes[:, 3] * 30
        out.append(mixes[away.argmin()])
    return np.array(out)

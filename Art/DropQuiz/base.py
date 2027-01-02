"""Drop Quiz's workbench: Heist's (../Heist/kit.py) with this game's own materials and folder.

Everything here is seen as the audience sees it: x is to the right, y goes away from them, z is up, and a front looks along -y.
QuizView.cs turns every model half round, so that a spot (x, y, z) here is at (x, z, y) in the game.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('QUIZ_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

RESOURCES = os.path.dirname(kit.OUT)
kit.OUT = OUT = os.path.join(RESOURCES, 'DropQuiz')
os.makedirs(OUT, exist_ok=True)
os.makedirs(WORK, exist_ok=True)

# (texture, metres per tile, smoothness, metalness), as in the kit. QuizLook.cs goes by the names.
kit.MATERIALS.update({'Flat': ('', 0.0, 0.25, 0.0), 'Shiny': ('', 0.0, 0.7, 0.0), 'Metal': ('', 0.0, 0.7, 0.7), 'Cloth': ('', 0.0, 0.1, 0.0), 'Glow': ('', 0.0, 0.5, 0.0), 'Bulb': ('', 0.0, 0.5, 0.0), 'Face': ('', 0.0, 0.9, 0.0)})

# The studio, in metres. QuizView.cs has the same.
STAND = 1.45           # the middle of each trapdoor is this far from the middle of the stage
EDGE = 0.80            # where the stage's floor begins, behind them
SLIME = -1.35          # how high it is
RIM, NEAR = -1.15, -2.2  # the tank's front wall: its top, and how far in front
HOST = (0.0, 1.05, 0.14)  # where the host stands
BUTTON = (0.0, -0.34, 0.63)  # the top of the button, from the middle of the trapdoor

NIGHT, GRAPE, PLUM, GOLD, CREAM, INK = '#1d1440', '#3a2478', '#5a2f9a', '#ffc637', '#fff1cf', '#171226'
TEAL, PINK, GOO = '#17c3c9', '#ff4f9a', '#7dff3c'


def ngon(r, n, start=0.0):
    return [(math.cos(start + 2 * math.pi * k / n) * r, math.sin(start + 2 * math.pi * k / n) * r) for k in range(n)]


def rounded(w, h, r, seg=5):
    """A rectangle with round corners, anticlockwise, round (0, 0)."""
    out = []
    for cx, cy, a in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        out += [(cx + r * math.cos(math.radians(a + 90 * k / seg)), cy + r * math.sin(math.radians(a + 90 * k / seg))) for k in range(seg + 1)]
    return out


def along(points, step, closed=True):
    """Spots every so often along a line."""
    p = [Vector(q) for q in points] + ([Vector(points[0])] if closed else [])
    whole = sum((b - a).length for a, b in zip(p, p[1:])); n = max(2, round(whole / step))
    out, want, gone = [], 0.0, 0.0
    for a, b in zip(p, p[1:]):
        d = (b - a).length
        while want <= gone + d + 1e-6 and len(out) < n + (0 if closed else 1):
            out.append(a + (b - a) * ((want - gone) / d if d else 0)); want += whole / n
        gone += d
    return out


def bulbs(m, spots, r=0.035, col='#ffd98a', part='Bulbs', out=(0, -1, 0), seg=8):
    """A string of bulbs. Vertex alpha says where on its string each is: that's what the light runs along."""
    d = Vector(out)
    for k, p in enumerate(spots):
        m.ball(Vector(p) + d * r * 0.5, r, 'Bulb', col, seg=seg, part=part, alpha=(k % 12) / 12 + 0.02)

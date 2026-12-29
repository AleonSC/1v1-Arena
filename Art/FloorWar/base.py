"""Floor War's workbench: the living room's (../Den/base.py), so that the toys are made of what the room is made of, and stand in it.

Same axes: z is up, a model's front looks along -y and its right hand is at -x. A spot (x, z) on the floor plan is at (-x, -z) here.
"""
import importlib.util, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('FLOORWAR_WORK', os.path.join(HERE, 'work'))
os.environ['DEN_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Den'))
sys.dont_write_bytecode = True
# Both files are called base.
_ = importlib.util.spec_from_file_location('den', os.path.join(HERE, '..', 'Den', 'base.py'))
den = sys.modules['den'] = importlib.util.module_from_spec(_); _.loader.exec_module(den)
globals().update({k: v for k, v in vars(den).items() if not k.startswith('_') and k not in ('HERE', 'WORK', 'OUT')})

kit.OUT = OUT = os.path.join(os.path.dirname(den.HEIST), 'FloorWar')
os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True)

# The soldiers' plastic. ToyLook.cs knows it by this name.
kit.MATERIALS['Toy'] = ('Smooth', 1.0, 0.62, 0.0)
SIDES = ['#d5302a', '#2f62d8']  # in the pictures only: in the game they take the player's colour

# The same numbers as in Sim/Field.cs and Sim/Rules.cs.
MID, TALL = -0.1, 0.062  # TALL: soldiers are modelled life-size, and this is what makes toys of them
SPOTS = [(MID, 0.38), (MID, -0.60), (MID, -1.55)]
LANE = 0.30


def parts(models):
    """Several models in one file: each gets its name in front of its parts."""
    all_ = Model('All')
    for name, m in models.items():
        for (part, mat), b in m.bins.items():
            all_.bins[((name if part == 'Body' else name + part), mat)] = b
    return all_


def bend(a, c, l1, l2, pole):
    """Where the elbow or the knee is between a and c, towards pole."""
    a, c, pole = Vector(a), Vector(c), Vector(pole)
    d = c - a; far = min(d.length, (l1 + l2) * 0.999); n = d.normalized()
    k = (l1 * l1 - l2 * l2 + far * far) / (2 * far); h = math.sqrt(max(0, l1 * l1 - k * k))
    p = pole - a; p = (p - n * p.dot(n)).normalized()
    return a + n * k + p * h, a + n * far


def away():
    """What of the lobby isn't here (ToyPlace.InTheWay), as DenLook.Moved wants it: names, where each stood, half their sizes. And what goes with the near wall."""
    names, at, half, near = [], [], [], []; limit = [float(v) for v in re.findall(r'< (-?[\d.]+)f', re.search(r'return !p.Hangs.*?;', open(os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Scenarios', 'FloorWar', 'ToyPlace.cs')).read(), re.S).group())]
    for l in open(os.path.join(kit.ROOT, 'Assets', 'Resources', 'Den', 'Props.txt')):
        p = [x.strip() for x in l.split('|')]
        if len(p) < 6: continue
        (x, y, z, turn_, lean), m, h = [[float(v) for v in q.split()] for q in p[2:5]]; t = math.radians(turn_); s, c = math.sin(t), math.cos(t)
        if p[5] == 'near': near.append(p[0]); continue
        mid = (x + m[0] * c + m[2] * s, y + m[1], z - m[0] * s + m[2] * c); s, c = abs(s), abs(c)
        if y > .9 and h[2] < .03 or p[0] == 'Rug' or mid[1] - h[1] >= limit[0] or abs(mid[0] - MID) - (h[0] * c + h[2] * s) >= limit[1] or mid[2] - (h[0] * s + h[2] * c) >= limit[2]: continue
        names.append(p[0]); at.append([*mid, t]); half.append([*h, 0])
    return names, at, half, near

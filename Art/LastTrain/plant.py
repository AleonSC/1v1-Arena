"""Decides what stands where in the desert, and writes it down for the game (TrainLand.Near in TrainLand.cs):

    python3 plant.py

The ground comes in pieces of TILE metres that are all the same, and what stands on it comes round again every LOOP metres.
"""
import re
from base import *
from desert import swell, TILE

LOOP = TILE * 15
FILE = os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Scenarios', 'LastTrain', 'TrainLand.cs')


def ground(x, z):
    """How high the sand is at a spot in the game's axes, counted from the roofs."""
    return RAIL + float(swell(np.array([-x]), np.array([-z]))[0])


def plant():
    rnd = np.random.RandomState(8)
    out = [('Pole', -5.6, -LOOP / 2 + 36 * k + 6, 0, 1) for k in range(10)]
    out += [('Tower', -9.6, 60, 180, 1), ('Skull', 3.3, -20, 200, 1.1), ('Skull', -4.4, 110, 40, 1)]
    taken = [(o[1], o[2]) for o in out]
    # name, how many, how far from the rails at least and at most, how big, how much room
    for name, many, near, far, small, big, room in (('Saguaro', 17, 4.4, 62, 0.75, 1.25, 9), ('Rocks', 14, 4.2, 48, 0.7, 2.0, 6), ('Cactus', 16, 3.4, 30, 0.8, 1.3, 5), ('Brush', 30, 3.0, 36, 0.8, 1.5, 4)):
        while many:
            x = (near + (far - near) * rnd.rand() ** 1.8) * rnd.choice((-1, 1)); z = rnd.uniform(-LOOP / 2, LOOP / 2)
            if min(math.hypot(x - a, (z - b + LOOP / 2) % LOOP - LOOP / 2) for a, b in taken) < room: continue
            if abs(x) < 4.5 and name == 'Saguaro' and x > 0: continue
            taken.append((x, z)); out.append((name, x, z, rnd.uniform(0, 360), rnd.uniform(small, big))); many -= 1
    return out


if __name__ == '__main__':
    rows = [f'            new Prop("{n}", {x:.2f}f, {ground(x, z) - 0.04 * s:.2f}f, {z:.1f}f, {a:.0f}f, {s:.2f}f),' for n, x, z, a, s in plant()]
    with open(FILE) as f: text = f.read()
    text = re.sub(r'(// plant\.py from here\n).*?( *// to here)', lambda m: m.group(1) + '\n'.join(rows) + '\n' + m.group(2), text, flags=re.S)
    with open(FILE, 'w') as f: f.write(text)
    print(len(rows), 'things')

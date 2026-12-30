"""Which map the scripts here work on: SKATE_MAP=fjord python3 light.py build. Without it, the canal.

The bends are read from Sim/Course.cs, and where the sun is and what colour the air has from SkateMood.cs, so that the models, their light
and the game can't tell different stories. What only Blender needs to know is in here.
"""
import math, os, re
SCRIPTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Scripts', 'Scenarios', 'Skate')
NOW = os.environ.get('SKATE_MAP', 'canal').lower()

# dim: the sky lights the ground less than it looks, where lamps have to matter. lamp, bulb: watts. sun: how strong, and its colour. gain: how much
# brighter all of it is packed (light.py pack), which needs no new light.
LIGHT = {
    'canal': dict(dim=0.62, lamp=300, bulb=5.0),
    'fjord': dict(dim=0.85, lamp=230, bulb=4.0, sun=0.30, tint=(0.45, 0.95, 0.95), wide=40, high=50),   # the northern lights themselves, from above
    'harbour': dict(dim=0.62, lamp=40, bulb=1.0, sun=5.2, tint=(1.0, 0.86, 0.66), wide=0.6, gain=1.7),
    'palace': dict(dim=0.70, lamp=170, bulb=3.0, sun=3.4, tint=(1.0, 0.52, 0.30), wide=2.5, high=9),
}[NOW]

number = lambda t: float(t.rstrip('f'))


def _read():
    t = open(os.path.join(SCRIPTS, 'Sim', 'Course.cs')).read()
    found = re.findall(r'new Course\("(\w+)", "([^"]+)", new\[\] \{(.*?)\}', t)
    order = [f[0].lower() for f in found]
    i = order.index(NOW)
    bends = [tuple(number(v) for v in b.split(',')) for b in re.findall(r'\(([^()]*)\)', found[i][2])]
    t = open(os.path.join(SCRIPTS, 'SkateMood.cs')).read()
    mood = re.findall(r'new SkateMood\s*\{(.*?)\n            \}', t, re.S)[i]
    one = lambda n: number(re.search(rf'\b{n} = ([-\d.f]+)', mood)[1])
    three = lambda n: tuple(number(v) for v in re.search(rf'\b{n} = new Vector3\((.*?)\)', mood)[1].split(','))
    return found[i][0], bends, math.radians(one('Sun')), one('High'), three('Cold'), three('Side'), three('Warm')


FOLDER, BENDS, SUN, HIGH, COLD, SIDE, WARM = _read()


def land():
    """The module that builds it. It has Make(), and up(s): how high people on the banks stand."""
    import importlib
    return importlib.import_module(NOW)

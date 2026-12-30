"""What the three looks share: the museum's floor plan, the icons, and what is going on in each of the four moments."""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
PLAN = json.load(open(os.path.join(HERE, '..', '..', 'Art', 'Heist', 'layout.json')))
EAST, NORTH = PLAN['size']
NAMES = ['Ming vase', 'Lost masterpiece', 'Golden idol', 'The Star', 'Crown', "Pharaoh's mask", 'Astrolabe', "Shogun's helmet"]
SHOW = [0, 1, 3, 4, 6, 7]  # the six on show this round
ROOMS = ['Loading bay', 'Lobby', 'Paintings', 'Sculpture hall', 'Rotunda', 'Jewel room', 'Egypt', 'Great hall', 'Armoury']
RED, BLUE = '#ff5c52', '#479eff'  # the players' colours in the game

# Who is where. at: x, z; face: degrees clockwise from north.
MOMENTS = {
    'cut': dict(thief=True, clock='2:04', gone=[3], at=(12.4, 0.9), face=129, seen=3, name='Thief: cutting the glass'),
    'run': dict(thief=True, clock='0:31', gone=[3, 4, 0], at=(3, -9.4), face=204, locked=True, shut=[0], name='Thief: lockdown'),
    'hunt': dict(thief=False, clock='1:37', gone=[3, 6], at=(-3.2, 7.4), face=68, alarm=(3.8, 13.6), name='Guard: alarm'),
    'screens': dict(thief=False, clock='1:12', gone=[3, 6], at=(-0.5, -8.2), face=0, seen=3, name='Guard: security cameras'),
}


def X(x): return (x + EAST + .5) * 10
def Y(z): return (NORTH + .5 - z) * 10


def rough(x, y, r, k=1.0):
    """A circle as somebody draws it in a hurry."""
    p = []
    for i in range(80):
        a = -1.9 + i * 2 * math.pi / 69
        q = r * (1 + .07 * k * math.sin(a * 2 + 1) + .004 * i * k)
        p.append(f'{x + math.cos(a) * q:.1f} {y + math.sin(a) * q * .93:.1f}')
    return 'M' + ' L'.join(p)


def plan(m, wall, thing, gold, me, danger, way, eye, floor='none', wide=5, hand=False, rooms=None, gone='none', extra=''):
    """The floor plan as an SVG, 430 x 330 to a side."""
    s = [f'<rect x="0" y="0" width="430" height="330" fill="{floor}"/>']
    for r, c in (rooms or {}).items():
        x0, z1 = (-EAST, -6, 6)[r % 3], (-6, 6, NORTH)[r // 3]
        w, h = ((15, 12, 15)[r % 3]) * 10, ((10, 12, 10)[r // 3]) * 10
        s.append(f'<rect x="{X(x0):.0f}" y="{Y(z1):.0f}" width="{w}" height="{h}" fill="{c}"/>')
    for f in PLAN['furniture']:
        x, z = X(f['at'][0]), Y(f['at'][1])
        big = {'Dinosaur': (62, 23), 'Desk': (40, 11), 'Screen': (52, 4), 'Partition': (4, 48), 'Sarcophagus': (27, 12), 'Rack': (6, 46), 'Shelf': (44, 10), 'Crates': (24, 24), 'Crate': (15, 15), 'Cannon': (15, 22), 'Counter': (26, 9), 'Forklift': (25, 13), 'Bench': (6, 18)}.get(f['what'])
        if big:
            w, h = big if not (f['what'] == 'Counter' and f['turn'] == 270) else big[::-1]
            s.append(f'<rect x="{x - w / 2:.0f}" y="{z - h / 2:.0f}" width="{w}" height="{h}" fill="{thing}"/>')
        else:
            s.append(f'<circle cx="{x:.0f}" cy="{z:.0f}" r="4.5" fill="{thing}"/>')
    d = []
    for at, across, end in ((-6, 1, NORTH), (6, 1, NORTH), (-6, 0, EAST), (6, 0, EAST)):
        holes = sorted(q['at'][1 if across else 0] for q in PLAN['doors'] if q['across'] == bool(across) and q['at'][0 if across else 1] == at)
        a = -end
        for h in holes + [end + 1.3]:
            b = h - 1.3
            d.append(f'M{X(at):.0f} {Y(a):.0f}V{Y(b):.0f}' if across else f'M{X(a):.0f} {Y(at):.0f}H{X(b):.0f}')
            a = h + 1.3
    s.append(f'<path d="M{X(-EAST):.0f} {Y(-NORTH):.0f}H{X(EAST):.0f}V{Y(NORTH):.0f}H{X(-EAST):.0f}Z{"".join(d)}" fill="none" stroke="{wall}" stroke-width="{wide}"/>')
    for i in m.get('shut', []):
        q = PLAN['doors'][i]; x, y = X(q['at'][0]), Y(q['at'][1])
        s.append(f'<path d="M{x:.0f} {y - 13:.0f}v26" stroke="{danger}" stroke-width="7"/>')
    for i, w in enumerate(PLAN['watchers']):
        x, y, on = X(w['at'][0]), Y(w['at'][1]), m.get('seen') == i
        c = danger if on else eye
        a, b = (math.radians(w['turn'] + k * 25) for k in (-1, 1)); r = 62
        s.append(f'<path d="M{x:.0f} {y:.0f}L{x + math.sin(a) * r:.0f} {y - math.cos(a) * r:.0f}A{r} {r} 0 0 1 {x + math.sin(b) * r:.0f} {y - math.cos(b) * r:.0f}Z" fill="{c}" fill-opacity="{.45 if on else .2}"/><circle cx="{x:.0f}" cy="{y:.0f}" r="5" fill="{c}"/>')
    for i in SHOW:
        x, y = X(PLAN['cases'][i][0]), Y(PLAN['cases'][i][1]); r = 10 if i == 3 else 7
        if i in m['gone']:
            s.append(f'<path d="M{x - r:.0f} {y - r:.0f}l{2 * r} {2 * r}m0 {-2 * r}l{-2 * r} {2 * r}" stroke="{gone}" stroke-width="{4 if hand else 3}" stroke-linecap="round"/>')
        else:
            s.append(f'<path d="{rough(x, y, r + 3)}" fill="none" stroke="{gold}" stroke-width="3.6" stroke-linecap="round"/>' if hand else f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r}" fill="{gold}"/>')
    if m.get('locked'):
        for e in PLAN['exits']:
            x, y = X(e['at'][0]), Y(e['at'][1])
            s.append(f'<rect x="{x - 11:.0f}" y="{y - 11:.0f}" width="22" height="22" rx="{11 if hand else 3}" fill="{way}"/>')
    if m.get('alarm'):
        x, y = X(m['alarm'][0]), Y(m['alarm'][1])
        s.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="26" fill="{danger}" fill-opacity=".3"/><circle cx="{x:.0f}" cy="{y:.0f}" r="12" fill="{danger}"/><path d="M{x:.0f} {y - 7:.0f}v7.5m0 4v1" stroke="#fff" stroke-width="3.4" stroke-linecap="round"/>')
    x, y = X(m['at'][0]), Y(m['at'][1])
    s.append(f'<g transform="translate({x:.0f} {y:.0f}) rotate({m["face"]})"><path d="M0 -19L12 11L0 5L-12 11Z" fill="{me}" stroke="#fff" stroke-width="3" stroke-linejoin="round"/></g>')
    return f'<svg viewBox="0 0 430 330" role="img" aria-label="Floor plan of the museum" style="display:block;width:100%;height:100%">{"".join(s)}{extra}</svg>'


ICONS = {
    'slide': '<circle cx="35" cy="13" r="5"/><path d="M31 20L20 30L5 38M20 30L35 38M27 23L39 27"/>',
    'sneak': '<circle cx="31" cy="11" r="5"/><path d="M27 17L18 27L30 32L24 43M18 27L10 36L5 43M24 20L36 26"/>',
    'smoke': '<path d="M19 28H33V44H19ZM23 28V23H29"/><circle cx="16" cy="13" r="7"/><circle cx="28" cy="10" r="8"/><circle cx="38" cy="16" r="5"/>',
    'power': '<path d="M27 4L11 27H22L19 44L37 19H25Z"/>',
    'dart': '<path d="M12 24H32M32 18L45 24L32 30ZM12 24L6 16M12 24L6 32M19 24L13 16M19 24L13 32"/>',
    'lunge': '<circle cx="36" cy="11" r="5"/><path d="M31 17L20 26L5 23M20 26L27 35L20 44M27 20L43 26"/>',
    'grilles': '<path d="M6 6H42M12 6V42M20 6V42M28 6V42M36 6V42M8 18H40M8 30H40"/>',
    'cameras': '<path d="M5 17L33 8L38 21L10 30ZM20 27V40H6M38 10L45 13L42 21"/>',
    'flash': '<circle cx="24" cy="24" r="7"/><path d="M24 4V11M24 37V44M4 24H11M37 24H44M10 10L15 15M33 33L38 38M38 10L33 15M15 33L10 38"/>',
    'exit': '<circle cx="27" cy="9" r="4.6"/><path d="M24 16L20 27L29 32L27 43M20 27L15 35L5 36M24 16L14 20L11 27M24 16L32 23L39 21"/>',
    'eye': '<path d="M3 24C12 10 36 10 45 24C36 38 12 38 3 24Z"/><circle cx="24" cy="24" r="6.5"/>',
}


def icon(n, size, c, w=3.4):
    return f'<svg viewBox="0 0 48 48" width="{size}" height="{size}" aria-hidden="true" style="display:block;flex:none"><g fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round">{ICONS[n]}</g></svg>'


# name, key, how ready it is, how many are left
THIEF = {
    'cut': [('slide', 'Slide', 'Space', 1, None), ('smoke', 'Smoke', 'R', 1, 2), ('power', 'Cut power', 'Right click', 1, 1), ('sneak', 'Sneak', 'C', 1, None)],
    'run': [('slide', 'Slide', 'Space', .55, None), ('smoke', 'Smoke', 'R', 1, 1), ('power', 'Cut power', 'Right click', 0, 0), ('sneak', 'Sneak', 'C', 1, None)],
}
GUARD = {
    'hunt': [('dart', 'Dart', 'Click', 1, None), ('lunge', 'Lunge', 'Space', 1, None), ('grilles', 'Grilles', 'R', .45, None), ('cameras', 'Cameras', 'Right click', 1, None)],
    'screens': [('dart', 'Dart', 'Click', 1, None), ('lunge', 'Lunge', 'Space', 1, None), ('grilles', 'Grilles', 'R', 1, None), ('cameras', 'Cameras', 'Right click', 1, None)],
}
TOOLS = {**THIEF, **GUARD}
FLASHES = {'cut': 2, 'run': 1}
JOB = {'cut': ('The thief', 'Steal $4M, then get out'), 'run': ('The thief', 'Get out through a green exit'), 'hunt': ('The guard', 'Catch the thief'), 'screens': ('The guard', 'Catch the thief')}


def worth(m): return sum(2 if i == 3 else 1 for i in m['gone'])

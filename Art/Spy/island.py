"""The island: a round board with layers of card for land and hill, and Model-Storage's houses, rides, ships and trees on it.
Units are the game's own: the board is 16 across, a house about 2 high. y is up; places are given as (how far out, how many degrees round):
0 is the harbour in front (+z), 90 is +x."""
import math
import numpy as np
import models

SEA, SAND, LAND, LOW, HIGH = -0.22, -0.10, 0.0, 0.75, 1.5
# Colours of our own, as ink: yellow, pink, green-blue, dark. Slots of the palette that the models leave free.
OWN = {
    'board': (0.0, 0.0, 0.0, 1.0), 'edge': (0.0, 0.0, 0.0, 0.0), 'sea': (0.0, 0.0, 0.45, 0.0), 'deep': (0.0, 0.0, 0.65, 0.0), 'foam': (0.0, 0.0, 0.0, 0.0), 'sand': (0.40, 0.10, 0.0, 0.0),
    'grass': (0.45, 0.0, 0.22, 0.0), 'meadow': (0.65, 0.0, 0.22, 0.0), 'town': (0.12, 0.10, 0.0, 0.0), 'fair': (0.22, 0.25, 0.0, 0.0), 'snow': (0.0, 0.0, 0.0, 0.0),
    'road': (0.0, 0.0, 0.0, 0.32), 'line': (0.0, 0.0, 0.0, 0.0), 'path': (0.40, 0.20, 0.0, 0.0), 'card': (0.65, 0.20, 0.0, 0.0), 'stone': (0.0, 0.0, 0.10, 0.18), 'crop': (0.80, 0.0, 0.45, 0.0), 'wheat': (0.90, 0.10, 0.0, 0.0),
}
FIRST = 200
SLOT = {n: FIRST + i for i, n in enumerate(OWN)}

ground, props = [], []  # (triangles, slot); (model, x, y, z, yaw, scale)
taken = {}


def at(r, deg): a = math.radians(deg); return math.sin(a) * r, math.cos(a) * r


# ---------------------------------------------------------------- layers of card

def wobble(deg, seed, much):
    a = math.radians(deg)
    return much * (math.sin(2 * a + seed) * 0.4 + math.sin(3 * a + seed * 2.3) * 0.35 + math.sin(5 * a + seed * 1.7) * 0.25)


def between(deg, a, b): return (deg - a) % 360 <= (b - a) % 360


def shore(deg):
    """How far out the land goes: all the way, but for the harbour."""
    d = (deg + 180) % 360 - 180
    k = min(1.0, max(0.0, (abs(d) - 22) / 26)); k = k * k * (3 - 2 * k)
    return 4.25 + 3.55 * k + wobble(deg, 1.0, 0.22)


def low(deg): return 3.30 + wobble(deg, 2.2, 0.34)
def high(deg): return 2.12 + wobble(deg, 0.4, 0.20)


def flat(outline, y, slot, inner=None):
    """A flat piece from the middle, or from another outline, to this one."""
    n = len(outline)
    for i in range(n):
        a, b = outline[i], outline[(i + 1) % n]
        if inner is None: ground.append((((0, y, 0), (a[0], y, a[1]), (b[0], y, b[1])), slot))
        else:
            c, d = inner[i], inner[(i + 1) % n]
            ground.append((((c[0], y, c[1]), (a[0], y, a[1]), (b[0], y, b[1])), slot))
            ground.append((((c[0], y, c[1]), (b[0], y, b[1]), (d[0], y, d[1])), slot))


def side(outline, bottom, top, slot):
    n = len(outline)
    for i in range(n):
        a, b = outline[i], outline[(i + 1) % n]
        ground.append((((a[0], bottom, a[1]), (b[0], bottom, b[1]), (b[0], top, b[1])), slot))
        ground.append((((a[0], bottom, a[1]), (b[0], top, b[1]), (a[0], top, a[1])), slot))


def strip(points, wide, y, slot):
    """A road along these."""
    p = np.array(points, float); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]
    n = np.stack((d[:, 1], -d[:, 0]), 1) * wide / 2; l, r = p - n, p + n
    for i in range(len(p) - 1):
        for t in ((l[i], r[i + 1], r[i]), (l[i], l[i + 1], r[i + 1])): ground.append((tuple((v[0], y, v[1]) for v in t), slot))


def ridge(r, a, b, wide, tall, slot):
    """A row of whatever grows there."""
    d = np.linspace(a, b, max(3, int((b - a) / 2.5)))
    for p, q in zip(d, d[1:]):
        for lo, hi, k, m in ((-wide / 2, -wide / 5, 0, tall), (-wide / 5, wide / 5, tall, tall), (wide / 5, wide / 2, tall, 0)):
            c = [(at(r + o, g), y) for g in (p, q) for o, y in ((lo, k), (hi, m))]; c = [(v[0], LAND + y, v[1]) for v, y in c]
            ground.append(((c[0], c[1], c[3]), SLOT[slot])); ground.append(((c[0], c[3], c[2]), SLOT[slot]))
    for g, way in ((a, 1), (b, -1)):
        c = [(at(r + o, g), y) for o, y in ((-wide / 2, 0), (-wide / 5, tall), (wide / 5, tall), (wide / 2, 0))]; c = [(v[0], LAND + y, v[1]) for v, y in c][::way]
        ground.append(((c[0], c[1], c[2]), SLOT[slot])); ground.append(((c[0], c[2], c[3]), SLOT[slot]))


def ring(f, step=5): return [at(f(d) if callable(f) else f, d) for d in range(0, 360, step)]


SECTORS = (('town', 40, 118), ('fair', 118, 196), ('meadow', 196, 262), ('snow', 262, 325))  # and grass for the rest


def terrain():
    side(ring(8.35), -0.95, -0.30, SLOT['board']); flat(ring(8.35), -0.30, SLOT['edge'])
    side(ring(8.05), -0.30, SEA, SLOT['deep']); flat(ring(8.05), SEA, SLOT['sea'])
    beach = lambda d: min(8.0, shore(d) + 0.55 * max(0.0, 1 - abs((d + 180) % 360 - 180) / 46) + 0.12)
    side(ring(beach), SEA, SAND, SLOT['card']); flat(ring(beach), SAND, SLOT['sand'])
    out = ring(shore); side(out, SAND, LAND, SLOT['card'])
    n = len(out)
    for i in range(n):  # each district in a colour of its own
        deg = i * 5 + 2.5
        slot = next((SLOT[s] for s, a, b in SECTORS if between(deg, a, b)), SLOT['grass'])
        a, b = out[i], out[(i + 1) % n]
        ground.append((((0, LAND, 0), (a[0], LAND, a[1]), (b[0], LAND, b[1])), slot))
    side(ring(low), LAND, LOW, SLOT['card']); flat(ring(low), LOW, SLOT['meadow'])
    side(ring(high), LOW, HIGH, SLOT['stone']); flat(ring(high), HIGH, SLOT['grass'])
    # A road round the hill, and lanes out from it
    strip([at(5.05 + wobble(d, 3.1, 0.12), d) for d in range(42, 200, 4)], 0.72, LAND + 0.012, SLOT['road'])
    for d in range(46, 196, 8): strip([at(5.05 + wobble(k, 3.1, 0.12), k) for k in (d, d + 3)], 0.05, LAND + 0.022, SLOT['line'])
    strip([at(5.05 + wobble(d, 3.1, 0.12), d) for d in range(198, 325, 4)], 0.42, LAND + 0.012, SLOT['path'])
    strip([at(r, 82) for r in np.linspace(5.3, 7.6, 6)], 0.62, LAND + 0.010, SLOT['road'])


def height(x, z):
    """Where the ground is."""
    r, deg = math.hypot(x, z), math.degrees(math.atan2(x, z))
    if r < high(deg): return HIGH
    if r < low(deg): return LOW
    if r < shore(deg): return LAND
    return SAND if r < shore(deg) + 0.3 and abs((deg + 180) % 360 - 180) < 46 else SEA


# ---------------------------------------------------------------- what stands on it

def put(name, r, deg, big, yaw=0.0, y=None, by='longest', hide=(), up=0.0):
    """yaw: which way it faces; 0 is straight out from the middle. big: how big to make its longest side (or 'high': its height)."""
    t, _ = models.load(name, hide)
    lo, hi = t.reshape(-1, 3).min(0), t.reshape(-1, 3).max(0); span = hi - lo
    k = big / (span[1] if by == 'high' else span.max())
    x, z = at(r, deg)
    props.append((name, tuple(hide), x, (height(x, z) if y is None else y) - lo[1] * k * 0 + up, z, (deg + yaw) % 360, k))


def many(name, places, big, **more):
    for i, p in enumerate(places): put(name, p[0], p[1], big * (1 + 0.12 * math.sin(i * 2.4)), p[2] if len(p) > 2 else i * 77, **more)


def castle():
    put('castle_keep', 0.0, 0, 3.0, y=HIGH)
    many('tree_oak_small', ((1.95, 150), (1.80, 262), (1.9, 60)), 0.85)
    many('bush_round', ((1.9, 20), (1.75, 205), (1.9, 100), (1.85, 310)), 0.42)
    put('banner_red', 1.72, 338, 0.7); put('banner_blue', 1.72, 22, 0.7)
    # On the ledge below it
    put('church', 2.72, 128, 1.45, 0)
    put('tower_wizard', 2.72, 232, 1.75)
    put('water_source_well', 2.70, 200, 0.55)
    put('siege_catapult', 2.75, 292, 0.75, 20)
    put('tent_royal', 2.72, 325, 0.85)
    put('greek_temple_round', 2.70, 72, 0.95)
    many('tree_pine_medium', ((2.72, 262), (2.95, 250), (2.75, 305), (3.05, 345)), 1.0)
    many('tree_oak_medium', ((2.70, 100), (2.72, 165), (2.65, 45), (2.85, 25)), 0.95)
    many('bush_flower', ((2.95, 215), (2.85, 180), (2.9, 85), (2.95, 10)), 0.4)
    many('fence_stone', ((2.95, 356, 0), (2.93, 350, 0), (2.93, 338, 0)), 0.42)


def harbour():
    put('pirate_ship_galleon', 6.45, 4, 3.3, 78, y=SEA, up=-0.02)
    put('pirate_town_lighthouse', 6.9, -31, 2.7, y=SAND)
    put('boulder_flat', 6.9, -31, 1.7, y=SEA - 0.30); put('boulder_medium', 7.35, -26, 0.7, y=SEA - 0.1); put('boulder_small', 6.4, -26, 0.5, y=SEA - 0.08)
    put('boat_sailboat', 7.35, 21, 1.25, 60, y=SEA)
    put('boat_tug', 5.35, 20, 1.05, -70, y=SEA)
    put('boat_rowboat', 5.1, -12, 0.75, 40, y=SEA)
    put('pirate_town_shipwreck', 7.2, -15, 1.4, 30, y=SEA - 0.05)
    put('boulder_medium', 7.35, 35, 0.8, 180, y=SEA - 0.05)
    for i in range(3): put('pirate_town_dock_straight', 4.35 + i * 0.58, 9, 0.62, 0, y=SEA + 0.02)
    put('pirate_town_tiki_bar', 4.05, -14, 1.0, 0)
    put('pirate_town_beach_umbrella', 4.55, -5, 0.62, y=SAND); put('pirate_town_beach_chair', 4.62, -10, 0.42, 0, y=SAND)
    put('pirate_town_sandcastle', 4.6, -22, 0.40, y=SAND)
    put('pirate_town_hut_stilts', 5.55, -24, 1.15, 0, y=SEA - 0.05)
    put('pirate_town_fish_rack', 4.05, 22, 0.6, 0); put('crate_fish', 4.08, 14, 0.32)
    put('pirate_town_jetty_crane', 4.15, 30, 1.2, 0)
    many('tree_palm_coconut', ((4.05, -24), (4.25, 1), (5.3, -39), (5.0, 37)), 1.35); many('tree_palm_short', ((3.85, 5), (6.2, 41), (6.35, -40)), 0.85)
    many('barrel_wood', ((3.95, 18), (4.12, 26)), 0.26); many('crate_wood', ((3.85, 26), (3.95, 34)), 0.28)
    many('coral_branch', ((6.0, -20), (7.75, 27), (6.6, 25)), 0.4, y=SEA - 0.05)
    many('seaweed', ((7.6, -6), (5.6, 28)), 0.45, y=SEA - 0.1)


def town():
    # The far side of the road, facing it
    put('apartment_brick', 7.05, 47, 2.0, 180, by='high'); put('shop_bakery', 6.75, 60, 1.35, 180); put('skyscraper_stepped', 7.0, 71.5, 3.1, 180, by='high')
    put('public_fire_station', 6.75, 93, 1.65, 180); put('shop_pizza', 6.75, 107, 1.35, 180)
    # The hill's side
    put('shop_books', 4.05, 50, 1.05, 0); put('house_yellow', 4.05, 66, 1.05, 0); put('shop_cafe', 4.05, 82, 1.05, 0); put('house_white', 4.05, 98, 1.05, 0); put('public_police', 4.0, 113, 1.0, 0)
    put('street_water_tower', 7.35, 82.5, 1.5, 0)
    # On the road
    put('bus_double', 5.05, 60, 0.95, 90); put('car_taxi', 5.18, 76, 0.62, 90); put('car_police', 4.92, 90, 0.62, -90); put('truck_fire', 5.15, 101, 0.92, 90); put('car_coupe_pink', 6.35, 82, 0.6, 0); put('truck_garbage', 4.95, 46, 0.8, -90)
    put('traffic_light', 5.52, 86.5, 0.72, 180); put('traffic_stop', 5.5, 77.5, 0.5, 0)
    many('street_lamp_classic', ((5.55, 53, 180), (5.55, 67, 180), (4.55, 74, 0), (5.55, 112, 180), (4.55, 104, 0)), 0.82)
    put('street_bus_stop', 5.62, 60, 0.6, 180); put('street_newsstand', 5.62, 99, 0.42, 180); put('street_mailbox', 4.5, 58, 0.3, 0); put('street_phone_booth', 4.5, 90, 0.52, 0)
    put('street_bench', 5.6, 106, 0.4, 180); put('street_dumpster', 7.5, 60, 0.45, 90); put('street_billboard', 7.55, 100, 1.05, 180)
    many('tree_birch_a', ((7.5, 54), (5.75, 44), (7.45, 113), (3.95, 58), (3.95, 90)), 1.05); many('hedge_ball', ((5.75, 66), (4.3, 74.5), (4.35, 106), (7.6, 89)), 0.5)


def fair():
    put('ride_ferris_wheel', 6.75, 157, 3.5, 0)
    put('circus_tent_big', 6.55, 131, 2.1, 180)
    put('ride_carousel', 4.05, 141, 1.25)
    put('ride_helter_skelter', 6.75, 179, 2.35, 180)
    put('ride_bouncy_castle', 4.05, 178, 1.05, 0)
    put('ride_swing_carousel', 5.95, 193, 1.75)
    put('ride_pirate_swing', 4.02, 160, 1.15, 0)
    put('fair_gate', 5.05, 121, 1.5, 90)
    put('fair_popcorn_cart', 5.62, 146, 0.55, 180); put('fair_fortune_teller', 5.66, 168, 0.6, 180); put('fair_cotton_candy_cart', 4.55, 151, 0.55, 0); put('fair_balloon_cart', 5.6, 139, 0.85, 180)
    put('fair_ring_toss', 7.45, 168, 0.85, 180); put('fair_can_knockdown', 7.5, 146, 0.8, 180); put('fair_ticket_booth', 4.5, 129, 0.62, 0); put('fair_strength_tester', 5.6, 176, 0.85, 180); put('fair_prize_wheel', 4.5, 170, 0.62, 0)
    put('circus_cannon', 7.6, 121, 0.6, 180); put('circus_hoop_fire', 5.6, 125, 0.62, 180); put('ridecar_bumper_blue', 5.05, 135, 0.42, 90); put('ridecar_bumper_yellow', 5.0, 163, 0.42, -80); put('ridecar_bumper_red', 5.1, 185, 0.42, 90)
    many('fair_lamp_fair', ((5.55, 152, 180), (4.55, 135, 0), (4.55, 185, 0), (5.55, 184, 180)), 0.8)
    many('tree_oak_blossom', ((7.6, 187), (7.65, 136), (3.75, 150), (3.75, 170), (7.65, 176)), 0.95)


def farm():
    put('farm_building_barn_red', 6.75, 212, 1.75, 180); put('farm_building_silo', 7.2, 221.5, 1.75)
    put('windmill', 6.9, 244, 2.55, 180, by='high'); put('farm_building_farmhouse', 4.2, 213, 1.15, 0)
    put('farm_building_coop', 4.1, 229, 0.75, 0); put('farm_building_greenhouse', 4.1, 243, 1.0, 0)
    put('machine_tractor_red', 5.0, 220, 0.72, 100); put('machine_harvester', 6.0, 231, 0.95, 70); put('cart_hay', 5.0, 238, 0.7, -80)
    for i in range(5): ridge(5.75 + i * 0.37, 250.5, 261.5, 0.24, 0.12, 'wheat' if i % 2 else 'crop')
    for i in range(3): ridge(7.0 + i * 0.30, 227, 236, 0.20, 0.10, 'crop' if i % 2 else 'wheat')
    ridge(5.4, 206, 216, 0.16, 0.08, 'crop')
    many('farmland_hay_round', ((5.65, 205), (5.75, 213), (6.05, 221)), 0.42); many('farmland_hay_bale', ((5.7, 209), (7.6, 209), (7.55, 214)), 0.32)
    put('farm_building_scarecrow', 5.7, 243, 0.8, 180); put('farm_building_well_pump', 4.4, 221, 0.4); put('farm_building_doghouse', 4.45, 205, 0.4, 0); put('farm_building_pigsty', 4.1, 256, 0.9, 0)
    many('farmland_orchard_apple', ((7.65, 203), (7.7, 250), (3.85, 236), (3.85, 250)), 0.9); many('tree_oak_autumn', ((7.7, 199), (5.55, 249), (3.85, 221)), 0.95)
    many('fence_picket', ((5.45, 226, 0), (5.45, 230.5, 0), (5.45, 235, 0), (5.45, 254, 0), (5.45, 258.5, 0)), 0.42)
    put('cattle_cow', 5.85, 237.5, 0.55, 60); put('farm_sheep', 4.55, 249, 0.38, 100); put('farm_sheep', 4.6, 253, 0.36, -40)


def snow():
    put('christmas_workshop', 6.75, 276, 1.75, 180); put('christmas_ice_rink', 6.25, 293, 1.7)
    put('christmas_igloo', 4.1, 285, 0.95, 0); put('christmas_tree_snowy', 4.05, 302, 1.35)
    put('mountain_snowy', 6.75, 312, 2.75, hide=(21,), y=LAND - 0.13); put('christmas_gingerbread_house', 4.1, 268, 0.9, 0)
    put('christmas_snowman', 5.6, 284, 0.72, 180); put('christmas_snowman', 4.5, 311, 0.6, 0); put('christmas_sleigh', 5.05, 275, 0.85, 90); put('christmas_north_pole', 5.55, 302, 0.75, 180)
    put('christmas_snow_fort', 7.35, 287, 0.85, 180); put('christmas_candy_cane_big', 5.7, 267, 0.6, 180); put('christmas_candy_cane_big', 5.72, 271, 0.6, 180)
    many('tree_pine_snowy', ((7.65, 268), (7.7, 281), (7.65, 298), (5.45, 318), (4.1, 318), (3.85, 293), (3.8, 276), (5.75, 324)), 1.15)
    many('boulder_snowy', ((7.75, 302), (5.6, 309), (3.95, 310)), 0.45); many('bush_snowy', ((4.45, 292), (5.6, 279), (5.5, 296), (4.4, 276)), 0.38)
    put('house_villa', 4.4, 333, 0.9, 0); many('tree_oak_autumn_red', ((5.6, 331), (4.1, 345), (6.6, 325)), 0.95); many('hedge_cone', ((4.75, 326), (4.85, 340)), 0.6)


def build():
    terrain(); castle(); harbour(); town(); fair(); farm(); snow()
    return ground, props

"""The moment all the pictures show, in metres: who stands where, and how. x along the house, z up; floors at 0, 3 and 6."""
from shapely.geometry import LineString, Point
from shapely.ops import unary_union

ROOMS = dict(hall=(0, 0, 6), living=(0, 6, 14), kitchen=(0, 14, 20), bath=(3, 0, 5), parents=(3, 5, 13), bedroom=(3, 13, 20), attic=(6, 0, 20))
DOORS = [(0, 0), (6, 0), (14, 0), (20, 0), (5, 3), (13, 3)]
ROOF = [(-.75, 5.7), (1.5, 8.05), (10, 9.3), (18.5, 8.05), (20.75, 5.7)]
PIVOT, CAN = (11.75, 2.98), (10.5, 1.62)          # the string goes through the floor here; where the can has got to
PIG = (5.2, 6.75)

# joints: hip, chest, head, then left and right elbow, hand, knee, foot
BURGLAR = dict(hip=(8.75, .98), chest=(8.18, 1.42), head=(7.72, 2.0), elbows=[(7.6, 1.05), (8.62, 1.86)], hands=[(7.2, .72), (9.06, 2.2)], knees=[(9.35, 1.42), (9.3, .98)], feet=[(9.82, 1.86), (9.9, .9)], tilt=-38)
KID = dict(hip=(12.55, 3.78), chest=(12.42, 4.36), head=(12.5, 5.06), elbows=[(12.05, 4.2), (12.1, 4.05)], hands=[(11.75, 4.5), (11.76, 4.16)], knees=[(12.2, 3.5), (12.75, 3.45)], feet=[(12.1, 3.12), (12.95, 3.1)], tilt=8)
CARS = [(8.1, .0, 0), (9.0, .0, 1), (9.75, .28, 2), (7.3, .0, 3), (10.35, .0, 4)]
TORCH = (9.55, 2.5)


def outline(j, fat=1.0, head=.46, bites=()):
    """One flat shape out of a figure's joints, as if cut from dough."""
    w = .2 * fat
    limb = lambda *p: LineString(p).buffer(w, 12)
    parts = [LineString([j['hip'], j['chest']]).buffer(.33 * fat, 12), Point(j['head']).buffer(head, 24), LineString([j['chest'], j['head']]).buffer(.16 * fat, 12)]
    parts += [limb(j['chest'], e, h) for e, h in zip(j['elbows'], j['hands'])] + [limb(j['hip'], k, f) for k, f in zip(j['knees'], j['feet'])]
    s = unary_union(parts).buffer(.07, 12).buffer(-.12, 12).buffer(.05, 12)
    for x, z, r in bites: s = s.difference(Point(x, z).buffer(r, 10))
    return max(s.geoms, key=lambda g: g.area) if s.geom_type == 'MultiPolygon' else s

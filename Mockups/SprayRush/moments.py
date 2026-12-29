"""Two moments of one round, the same in every look."""
from scene import *


def paint(city, blobs):
    for x, y, z, r, who in blobs: city.splash((x, y, z), r, who)


# Everybody's tracks over the rest of the town.
TOWN = [(4, 4, 6, 3.0, 0), (9, 8, 6, 2.2, 0), (20, 5, 8, 2.6, 0), (25, 9, 8, 2.2, 1), (38, 38, 6, 3.0, 1), (33, 35, 6, 2.6, 1), (37, 22, 7, 3, 1), (34, 6, 8, 2.8, 1), (4, 16, 7, 2.4, 0), (10, 21, 7, 2.2, 1), (34, 18, 8, 2.4, 0), (24, 39, 8, 2.0, 1)]
MOMENTS = dict(
    # On a roof: red is about to take back a block of blue's; blue is up on the edge across the street.
    roof=dict(eye=(13.45, 33.2, 9.5), yaw=121, pitch=-1, roll=0, me=0, rival=((17.0, 27.0, 10.0), -40, 'stand'), hand=dict(at=(.215, .40, -.20)), sun=(-.42, .52, .62),
              blobs=TOWN + [(19, 31, 10, 1.7, 0), (19.5, 28, 10.5, 2.2, 1), (13, 34, 8, 2.4, 0), (18.5, 33, 8.5, 1.7, 0), (20.5, 35.5, 13, 2.0, 0), (17.5, 25.5, 9.5, 2.4, 1), (13, 24.2, 10, 1.9, 1), (15.8, 24.2, 9.0, 1.2, 1), (16, 21, 6.5, 1.9, 1), (21.5, 21.5, 14.5, 1.9, 1), (18, 23, 11.5, 1.8, 1), (16.5, 27.0, 5.5, 1.7, 0), (22, 27, 6.5, 1.8, 0), (27, 30, 8, 2, 1), (21, 22, 18, .9, 0)]),
    # Running along a hoarding over the clouds: red paints it on the way; blue jumps across ahead.
    wall=dict(eye=(9.45, 28.0, 10.0), yaw=10, pitch=-3, roll=9, me=0, rival=((14.0, 34.0, 9.45), 74, 'leap'), hand=dict(at=(.225, .40, -.20)), sun=(.60, -.40, .60),
              blobs=TOWN + [(8.6, 28.2, 9.4, 1.15, 0), (8.6, 29.6, 10.2, 1.2, 0), (8.6, 31.0, 9.2, 1.0, 1), (9.5, 32, 7.5, 1.5, 1), (12, 34, 7.5, 1.5, 1), (6, 32.5, 8, 1.9, 0), (8.5, 34.2, 11, 1.9, 1), (4, 34.3, 11.5, 1.9, 0), (18, 33.5, 8.2, 2.0, 1), (20.5, 35.5, 13.3, 1.7, 1), (17, 33, 5.0, 1.8, 0), (17, 38.5, 6, 1.6, 1), (17, 36, 3.2, 1.3, 0), (19, 28.5, 10.6, 2.1, 0), (17.5, 26, 9.5, 1.8, 1), (11, 30.5, 4, 1.2, 0), (22, 32, 7, 1.6, 0), (24, 29, 8, 1.6, 1)]))


def setup(name):
    m = MOMENTS[name]; c = City(SEED); paint(c, m['blobs']); return c, m

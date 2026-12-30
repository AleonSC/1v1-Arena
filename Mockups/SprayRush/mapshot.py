"""python3 mapshot.py map over|plan|new|play [scale] [samples]: one picture of a new map."""
import sys, time
import moments, looks
from sites import *

FAR = dict(yard=((-19, -16, 27), (21, 20, 6.5)), docks=((-17, -20, 27), (21, 20, 8)), funfair=((-5, -28, 25), (21, 20, 9.5)), factory=((-14, -23, 28), (21, 20, 9)))
# Where your feet are, what you look at, where the rival is, and paint that matters to the picture: x, y, z, size, whose.
NEAR = {
    ('yard', 'new'): dict(feet=(23.2, 7.6, 11), to=(30, 14.5, 9), rival=((30.5, 14.5, 10), 'stand'), paint=((30.5, 13, 9, 1.8, 1), (30, 21, 9, 2.6, 0), (27, 21, 12, 1.8, 1), (24, 10, 10, 1.6, 0), (36, 12, 9, 2, 0), (28, 18, 5, 1.6, 0))),
    ('yard', 'play'): dict(feet=(12.5, 8.4, 10), to=(15.2, 20.2, 12.4), rival=((9.2, 21.5, 13), 'stand'), clock=27, paint=((12.5, 14.5, 9, 1.8, 0), (15.5, 21, 12.5, 2.2, 1), (12, 27, 9, 2.6, 1), (19, 19, 10, 2.4, 0), (18, 15, 10, 2, 0))),
    ('docks', 'new'): dict(feet=(18.5, 8.6, 8), to=(28, 14.6, 11.8), rival=((27.8, 13.4, 13), 'stand'), paint=((29, 12, 11, 2.0, 0), (33.5, 13, 11, 1.8, 1), (28, 20, 7, 2.6, 0), (34, 9, 14, 1.8, 1), (24, 17, 11, 2.2, 1))),
    ('docks', 'play'): dict(feet=(28.5, 10.5, 19), to=(24.5, 18, 13), rival=((21.5, 18.2, 13), 'stand'), clock=41, paint=((28, 14, 18, 2.0, 0), (24, 18, 12, 2.0, 1), (12, 21, 12, 2.4, 0), (17, 30, 18, 2.4, 1), (29, 13, 12, 1.8, 0), (11, 30, 10, 2.2, 1))),
    ('funfair', 'new'): dict(feet=(24.6, 17.3, 11), to=(32, 6.5, 16), rival=((27.0, 9.4, 14.2), 'leap'), paint=((25, 5, 13, 1.8, 1), (39, 5, 9, 2.4, 0), (27, 4, 22, 2, 0), (36, 5, 23, 2.0, 1), (33, 4, 6, 2.4, 0), (24, 8, 9, 1.6, 0))),
    ('funfair', 'play'): dict(feet=(25.6, 5.7, 21), to=(18.5, 17.5, 11), rival=((22.5, 21.5, 15), 'stand'), clock=12, paint=((20, 17, 11, 2.4, 1), (24, 16, 9, 2.0, 0), (13, 10, 9, 2.2, 0), (9, 37, 20, 3, 1), (16, 9, 9, 2.0, 1), (9, 8, 14, 2.2, 0))),
    ('factory', 'new'): dict(feet=(28.6, 9.6, 8), to=(33.6, 4.6, 12.5), rival=((31.5, 4.5, 14.4), 'leap'), paint=((31, 4, 9, 1.8, 0), (38, 4, 11, 2.4, 1), (37, 4, 20, 2.6, 0), (33, 1, 8, 1.8, 1), (30, 8, 8, 1.5, 0), (34, 4, 13, 1.4, 1))),
    ('factory', 'play'): dict(feet=(35.4, 3.6, 14), to=(23.5, 18.5, 11.4), rival=((21.5, 19.5, 13), 'stand'), clock=33, paint=((22, 19, 11, 2.4, 1), (32, 9, 9, 1.8, 0), (30, 21, 8, 2.4, 0), (20, 12, 9, 2.0, 1), (12, 8, 9, 2.6, 0), (38, 24, 10, 2.4, 1), (31, 4, 9, 1.6, 0)))}


def tracks(m, seed, n=46):
    """A round's worth of paint: each has been busiest near where they began."""
    r = random.Random(seed); top = [(x, y, z) for x, y, z, f in m.surface() if f == 2 and z > 3]; ends = [V((*m.start[:2], 0)), V((SIZE - 1 - m.start[0], SIZE - 1 - m.start[1], 0))]
    for x, y, z in r.sample(top, n):
        a, b = ((V((x, y, 0)) - e).length for e in ends); m.splash((x + r.uniform(-.5, 1.5), y + r.uniform(-.5, 1.5), z + r.uniform(-.6, .8)), r.uniform(1.4, 2.7), 0 if r.random() < 1 / (1 + math.exp((a - b) / 14)) else 1)


def aimed(eye, at):
    d = V(at) - V(eye); return math.degrees(math.atan2(d.x, d.y)), math.degrees(math.asin(d.normalized().z))


if __name__ == '__main__':
    t = time.time(); name, kind = sys.argv[1:3]; scale = float(sys.argv[3]) if len(sys.argv) > 3 else 1; scale *= 1 if kind in ('over', 'plan') else .6; samples = int(sys.argv[4]) if len(sys.argv) > 4 else 32
    s = new(); m = ALL[name](); kind == 'plan' or tracks(m, 11); look = LOOKS[name](); look.wide, look.moment, look.eye, look.city = kind in ('over', 'plan'), kind, None, m
    shot = NEAR.get((name, kind))
    if kind == 'over': eye_, to = FAR[name]; look.FOV, look.FOG = 42, .0016; yaw, pitch = aimed(eye_, to); eye = camera(eye_, yaw, pitch, 0, look.FOV)
    elif kind == 'plan': look.FOV, look.FOG = look.PLANFOV, 0; eye = camera((21.5, 21.5, 142), 0, -90, 0, look.FOV)
    else:
        for x, y, z, r, who in shot.get('paint', ()): m.splash((x, y, z), r, who)
        at = V(shot['feet']) + V((0, 0, 1.6)); yaw, pitch = aimed(at, shot['to']); eye = look.eye = camera(at, yaw, pitch, shot.get('roll', 0))
    if shot: print('feet on', [tuple(int(v) for v in q) for q in (shot['feet'], shot['rival'][0]) if not m.solid(int(q[0]), int(q[1]), int(q[2]) - 1) or any(m.solid(int(q[0]), int(q[1]), int(q[2]) + k) for k in (0, 1))] or 'solid ground')
    look.town(faces(m), f'{name}-{kind}'); look.eye = eye
    if shot: at, pose = shot['rival']; rival(look, 1, at, aimed(at, shot['feet'])[0], dict(stand=STAND, leap=LEAP)[pose])
    if kind == 'play': look.nozzle = hand(look, 0, eye, at=(.215, .40, -.20))
    look.world(m, eye); print('built %.0fs' % (time.time() - t), 'score', m.score(), flush=True)
    im = look.render(f'{W}/{name}-{kind}', scale, samples).convert('RGBA')
    if kind == 'play': looks.CLOCK['play'] = shot['clock']; hit = ray(m, eye); print('aims at', hit and hit[0]); look.jet(im); look.hud(im, m.score(), 0, bool(hit) and m.owner[hit[0]] == 1)
    im.convert('RGB').save(f'{W}/{name}-{kind}.png'); print('done %.0fs' % (time.time() - t), flush=True)

"""The sound of the intro, from the game's own noises: python3 mix.py <folder with heard.json> <folder with the noises> <out.wav>"""
import glob, json, os, sys, wave
import numpy as np

R = 44100
film, noises, out = sys.argv[1:4]
heard = json.load(open(os.path.join(film, 'heard.json')))
n = int(heard['seconds'] * R)
rng = np.random.default_rng(3)


def load(path):
    channels, rate = map(int, os.path.basename(path).split('.')[1:3])
    a = np.fromfile(path, '<f4').reshape(-1, channels)
    if rate != R:
        at = np.arange(int(len(a) * R / rate)) * rate / R
        a = np.stack([np.interp(at, np.arange(len(a)), a[:, c]) for c in range(channels)], 1)
    return a if channels == 2 else np.repeat(a, 2, 1)


bank = {os.path.basename(p).split('.')[0]: load(p) for p in glob.glob(os.path.join(noises, '*.f32'))}
t = np.arange(n) / R
mix = np.zeros((n, 2))


def pitched(a, k):
    return np.stack([np.interp(np.arange(int(len(a) / k)) * k, np.arange(len(a)), a[:, c]) for c in (0, 1)], 1)


def put(name, when, loud=1.0, pan=0.0, pitch=1.0, into=None):
    a = pitched(bank[name], pitch) if pitch != 1 else bank[name]
    i = int(when * R)
    a = a[:max(0, n - i)] * loud * np.array([1 - max(0, pan) * .7, 1 + min(0, pan) * .7])
    (mix if into is None else into)[i:i + len(a)] += a


def looped(name, gain, pitch=1.0):
    a = bank[name]
    at = np.cumsum(np.broadcast_to(pitch, n)) % (len(a) - 1)
    return np.stack([np.interp(at, np.arange(len(a)), a[:, c]) for c in (0, 1)], 1) * gain[:, None]


def ramp(*points):
    return np.interp(t, *zip(*points))


def low(a, hz):
    """One gentle low-pass, whose corner can move."""
    k = 1 - np.exp(-2 * np.pi * np.broadcast_to(hz, len(a)) / R)
    o = np.empty_like(a)
    v = np.zeros(2)
    for i in range(len(a)):
        v = v + k[i] * (a[i] - v)
        o[i] = v
    return o


when = {e['what']: e['when'] for e in reversed(heard['events'])}
music, printed, closed, world, go = when['music'], when['print'], when['closed'], when['world'], when['go']

# The road is laid: a knock for every slab at first, faster and faster until it is a flutter, and a hum that rises with it.
u = np.clip((t - printed) / (closed - printed), 0, 1)
hum = np.sin(2 * np.pi * np.cumsum(55 + 110 * u) / R) + .5 * np.sin(2 * np.pi * np.cumsum(110.6 + 221 * u) / R)
mix += (hum * ramp((0, 0), (printed, 0), (printed + .3, .10), (closed, .16), (closed + .25, 0)))[:, None]
s = printed
while s < closed:
    put('tick', s, .16 + .1 * rng.random(), rng.uniform(-.8, .8), rng.choice([.75, 1, 1.5, 2]))
    s += max(.022 + .03 * rng.random(), .17 * (1 - (s - printed) / 1.4))
put('phasein', printed, .5); put('charge', closed - .55, .5); put('pulse', closed, .42)
# The world, much wider.
put('shimmer', world, .5, 0, .6); put('phasein', world + .35, .35, -.5, .7); put('phasein', world + .8, .35, .5, .55); put('shimmer', world + 1.9, .4, 0, .75); put('phasein', world + 2.2, .3, 0, .5); put('bigboost', world + .1, .28, 0, .7)
# A thump at each cut to more of it.
for e in heard['events']:
    if e['what'] == 'wider': put('pulse', e['when'], .30); put('phasein', e['when'], .25, 0, .6)
s = world
while s < when['grown'] + .3:
    put('tick', s, .10 + .1 * rng.random(), rng.uniform(-1, 1), rng.choice([.5, .75, 1, 1.5]))
    s += .012 + .03 * rng.random()

# Quiet: some wind, and people a long way off. They wake up when the music does.
mix += looped('wind', ramp((0, 0), (when['quiet'] - .05, 0), (when['quiet'] + .15, .10), (music, .09), (music + .2, .05), (go, .05)))
mix += low(looped('crowd', ramp((0, 0), (when['quiet'] - .05, 0), (when['quiet'] + .15, .05), (music, .05), (music + .5, .20), (go, .16), (go + .5, .24))), ramp((0, 700), (music, 700), (music + .3, 9000)))

# The music starts three and a half bars in, so that its tune begins with the first player. Slow motion muffles it.
slow = np.zeros(n)
pace = np.array(heard['pace'])
clock = np.arange(len(pace)) / heard['fps']
speed = np.interp(t, clock, pace)
tune = np.zeros((n, 2))
i, skip = int(music * R), int(5.6 * R)
piece = bank['music'][skip:skip + n - i]
tune[i:i + len(piece)] = piece
muffled = np.where(t > music + 2, np.clip((speed - .15) / .8, 0, 1), 1)
tune = low(tune, 500 + 17000 * muffled ** 2)
mix += tune * (.62 * (.72 + .28 * muffled))[:, None]
put('pulse', music, .5); put('launch', music, .35, 0, .7)

for e in heard['events']:
    w, at, loud, pan = e['what'], e['when'], e['loud'], e['pan']
    if at < 0: continue
    k = np.interp(at, clock, pace)
    big = loud >= 1
    if w == 'gate': put('portal', at, .55 if big else .22, pan)
    if w == 'burst': put('warpout', at, .75 if big else .42, pan, .7 if big else 1.1)
    if w == 'land': put('land', at, .95 * loud, pan, .8 + .2 * k); put('land', at, .5 * loud, -pan, .55)
    if w == 'skid': put('squeal', at, 0)
    if w == 'count': put('ready', at, .8)
    if w == 'go': put('ready', at, .9, 0, 2); put('launch', at, .5)

# Engines: as many recordings as the revs lie between, quieter with distance.
cars = np.array(heard['cars'])  # frame, car, (speed, how far, side, there, gas)
revs, gears = [1900, 3000, 4500, 6300, 8600], [16, 29, 44, 62, 90]
for c in range(8):
    v, far, side, there, gas = (np.interp(t, clock, cars[:, c, k]) for k in range(5))
    turning = 1700 + 5600 * np.clip(v / 58, 0, 1) ** .8
    after = np.clip((t - go) * 3, 0, 1)
    gear = np.digitize(v, gears)
    turning = np.where(t > go, 3200 + 4600 * ((v - np.array([0] + gears)[gear]) / np.diff([0] + gears + [140])[gear]).clip(0, 1), turning)
    loud = there * (.05 + .30 * np.clip(v / 40, 0, 1)) / (1 + (far / 13) ** 1.6) * (1.5 if c == 0 else 1)
    loud *= np.where(t > go, .55, 1)
    bend = .45 + .55 * speed
    for j, r in enumerate(revs):
        share = np.interp(turning, [revs[j - 1] if j else 0, r, revs[j + 1] if j < 4 else 1e5], [0 if j else 1, 1, 0 if j < 4 else 1])
        if share.max() <= 0: continue
        sound = looped(f'pull{r}', loud * share, turning / r * bend)
        mix += sound * np.stack([1 - np.clip(side, 0, 1) * .6, 1 + np.clip(side, -1, 0) * .6], 1)
    # Tyres, while it brakes.
    slide = np.interp(t, clock, np.array(heard['slide'])[:, c])
    mix += looped('squeal', slide * .20 / (1 + (far / 12) ** 1.6), .8 + .3 * speed)

mix = np.tanh(mix * 1.15) * .92
mix[-int(.35 * R):] *= np.linspace(1, 0, int(.35 * R))[:, None]
with wave.open(out, 'wb') as f:
    f.setnchannels(2); f.setsampwidth(2); f.setframerate(R)
    f.writeframes((np.clip(mix, -1, 1) * 32767).astype('<i2').tobytes())
for a in range(0, int(heard['seconds'])): print(a, round(float(np.sqrt((mix[a * R:(a + 1) * R] ** 2).mean())), 3), end='  ')
print('peak', round(float(abs(mix).max()), 2))

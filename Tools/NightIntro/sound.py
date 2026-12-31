"""The intro's sound, made from nothing: weather, a horror score, and what's heard of the two of them. When each thing
happens comes from Intro.cs (cues.json). The trap's snap, the howl, the growl and the heart are the game's own (Sfx.cs).
sound.py <work folder> writes sound.wav there."""
import json, os, sys, wave
import numpy as np

work = sys.argv[1]
c = json.load(open(os.path.join(work, 'cues.json')))
RATE = 44100
N = int(c['end'] * RATE)
rng = np.random.default_rng(7)
dry = np.zeros((N, 2))   # what's near
wet = np.zeros((N, 2))   # what rings out over the yard


def time(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(n):
    return rng.standard_normal(n)


def band(x, low, high, soft=0.3):
    """Keeps low..high Hz, with soft shoulders."""
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    keep = 1 / (1 + (low / np.maximum(f, 1e-3)) ** 6) if low else np.ones_like(f)
    if high:
        keep = keep / (1 + (f / high) ** 6)
    y = np.fft.irfft(np.fft.rfft(x) * keep, len(x))
    return y / max(np.abs(y).max(), 1e-9)


def add(at, sound, gain=1.0, pan=0.0, room=0.0):
    i = int(at * RATE)
    if i >= N:
        return
    s = sound[:N - i] * gain
    pair = np.stack([s * np.sqrt((1 - pan) / 2), s * np.sqrt((1 + pan) / 2)], axis=1) * 1.414
    dry[i:i + len(s)] += pair * (1 - room * 0.6)
    wet[i:i + len(s)] += pair * room


def env(t, fall):
    return np.exp(-t * fall)


def fade(x, inn=0.01, out=0.05):
    n = len(x)
    a, b = max(1, int(inn * RATE)), max(1, int(out * RATE))
    e = np.ones(n)
    e[:a] = np.linspace(0, 1, a)[:n]
    e[-b:] *= np.linspace(1, 0, b)[-n:]
    return x * e


def phase(hz):
    return np.cumsum(hz) / RATE


def saw(hz, t):
    return 2 * (phase(np.broadcast_to(hz, t.shape)) % 1) - 1


def sine(hz, t):
    return np.sin(2 * np.pi * phase(np.broadcast_to(hz, t.shape)))


def note(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def strings(midi, seconds, bright=2500, wobble=5.5, voices=5, bend=0.0):
    t = time(seconds)
    y = 0
    for k in range(voices):
        drift = 1 + 0.004 * (k - voices // 2) + 0.003 * np.sin(2 * np.pi * (wobble + k * 0.31) * t + k * 2.1)
        y = y + saw(note(midi + bend * (t / seconds)) * drift, t)
    return band(y, 60, bright)


# ---------------------------------------------------------------- weather

def wind():
    t = time(c['end'])
    out = []
    for side in range(2):
        low, high = band(noise(N), 80, 420), band(noise(N), 450, 1100)
        a = 0.6 + 0.4 * np.sin(2 * np.pi * 0.11 * t + side * 2)
        b = np.clip(np.sin(2 * np.pi * 0.17 * t + 1 + side), 0, 1) ** 2
        out.append(low * a + 0.45 * high * b)
    y = np.stack(out, axis=1)[:N]
    level = np.interp(t, [0, 0.6, c['strike'], c['face'] - 0.05, c['face'], c['trap'] - 0.02, c['trap'], c['snap'] + 0.3, c['far'], c['pull'], c['title'], c['end'] - 0.2],
                      [0, 0.10, 0.09, 0.09, 0.03, 0.03, 0.015, 0.02, 0.07, 0.10, 0.06, 0])
    dry[:] += y * level[:, None]


def thunder(at, power):
    t = time(3.4)
    crack = band(noise(len(t)), 900, 9000) * (env(t, 16) + 0.5 * env(np.maximum(t - 0.09, 0), 30) * (t > 0.09))
    tear = band(noise(len(t)), 200, 2500) * env(t, 7) * (0.5 + 0.5 * np.abs(np.sin(t * 61) * np.sin(t * 23)))
    roll = band(noise(len(t)), 25, 170) * env(t, 1.3) * (0.55 + 0.45 * np.sin(t * 11 + 3 * np.sin(t * 4.3))) * np.minimum(1, t * 12)
    add(at, fade(crack * 0.55 + tear * 0.4 + roll * 0.85, 0.001, 0.8), power * 0.8, rng.uniform(-0.3, 0.3), 0.35)


# ---------------------------------------------------------------- the game's own

def game_snap():
    t = time(0.5)
    return band(noise(len(t)), 0, 12000) * env(t, 55) + (sine(1240, t) + sine(1870, t) * 0.7 + sine(2930, t) * 0.4) * env(t, 13) * 0.28 + sine(120, t) * env(t, 25) * 0.6


def game_howl(pitch=1.0):
    long = 2.6 / pitch
    t = time(long)
    u = t * pitch
    hz = np.where(u < 0.7, 210 + 220 * u / 0.7, 430 - 180 * np.clip((u - 0.7) / 1.9, 0, 1)) * pitch
    hz = hz * (1 + 0.012 * np.sin(2 * np.pi * 6.2 * t) * np.clip((u - 0.5) * 2, 0, 1))
    y = sine(hz, t) + 0.35 * sine(hz * 2, t) + 0.16 * sine(hz * 3, t) + band(noise(len(t)), 0, 1800) * 0.12
    return y * np.sin(np.pi * np.clip(u / 2.6, 0, 1) ** 0.7) * 0.6


def game_growl(long=0.9):
    t = time(long)
    y = saw(88 - 42 * t / long, t) * 0.5 + band(noise(len(t)), 0, 900) * 0.7
    return y * (0.55 + 0.45 * np.sin(2 * np.pi * 27 * t)) * np.sin(np.pi * (t / long) ** 0.6) * 0.8


def game_heart():
    t = time(0.42)
    second = np.where(t > 0.2, sine(np.clip(60 - 90 * (t - 0.2), 40, 60), t) * env(np.maximum(t - 0.2, 0), 22) * 0.8, 0)
    return sine(68 - 57 * t, t) * env(t, 20) + second


# ---------------------------------------------------------------- the two of them

def step(heavy):
    t = time(0.22)
    y = band(noise(len(t)), 40, 260 if heavy else 700) * env(t, 26 if heavy else 40) + sine((70 if heavy else 120) - 100 * t, t) * env(t, 22) * (1.0 if heavy else 0.4)
    return y + band(noise(len(t)), 1500, 6000) * env(t, 60) * 0.18  # grass and grit


def breath(long, out, low=350, high=2400):
    t = time(long)
    return band(noise(len(t)), low, high if out else high * 0.7) * np.sin(np.pi * t / long) ** (1.3 if out else 2.0)


def pant(begin, end, every, gain, pan=0.0):
    at, out = begin, True
    while at < end - every * 0.5:
        add(at + rng.uniform(-0.02, 0.02), breath(every * 0.82, out), gain * (1.0 if out else 0.7), pan, 0.08)
        at, out = at + every, not out


def footfalls():
    for at, who in c['steps']:
        if who == 'prey':
            if c['face'] <= at < c['hunt']:
                add(at, step(False), 0.34, rng.uniform(-0.25, 0.25), 0.1)
            elif c['hunt'] <= at < c['trap']:
                add(at, step(False), 0.16, rng.uniform(-0.15, 0.15), 0.2)
            elif c['far'] <= at < c['far'] + 2.3:
                add(at, step(False), 0.3, rng.uniform(-0.2, 0.2), 0.15)
        else:
            if c['hunt'] <= at < c['trap']:
                add(at, step(True), 0.6, rng.uniform(-0.3, 0.3), 0.1)
            elif c['trap'] <= at < c['snap'] - 0.04:
                add(at, step(True), 0.2 + 0.5 * (at - c['trap']) / (c['snap'] - c['trap']), 0.35, 0.15)


# ---------------------------------------------------------------- the score

def boom(at, gain, room=0.45):
    t = time(2.6)
    low = sine(30 + 62 * env(t, 6), t) * env(t, 1.7)
    hit = band(noise(len(t)), 30, 900) * env(t, 13)
    add(at, fade(low + hit * 0.7, 0.002, 0.5), gain, 0, room)


def stab(at, notes, long, gain):
    for k, m in enumerate(notes):
        t = time(long)
        y = strings(m, long, 3200, 6.5) * env(t, 2.6)
        add(at, fade(y, 0.004, 0.2), gain, (k / max(1, len(notes) - 1) - 0.5) * 1.2, 0.4)


def build():
    """From the first bolt to the cut: a floor of cellos, then strings that shake and climb, a heart that hurries, and air rushing in."""
    s, b, f = c['strike'], c['build'], c['face']
    long = f - s
    t = time(long)
    floor = strings(26, long, 240, 0.7) + strings(33, long, 320, 0.9) * 0.5 + sine(note(26), t) * 0.8
    add(s, fade(floor * np.interp(t, [0, 1.5, b - s, long], [0, 0.35, 0.55, 1.0]), 0.5, 0.01), 0.2, 0, 0.2)

    long = f - b
    t = time(long)
    swell = (t / long) ** 2.0 * 0.92 + 0.08
    shake = 0.62 + 0.38 * np.sign(np.sin(2 * np.pi * phase(9 + 7 * t / long)))
    shake = np.convolve(shake, np.ones(300) / 300, 'same')
    for k, m in enumerate([50, 51, 57, 63, 68, 74]):
        y = strings(m, long, 1400 + 500 * k, 5 + k * 0.4, 4, bend=7 + k * 0.6)
        start = k * 0.42
        comes = np.clip((t - start) / 1.0, 0, 1)
        add(b, fade(y * swell * shake * comes, 0.05, 0.012), 0.10, (k / 5 - 0.5) * 1.4, 0.3)
    rush = 0
    for i, (lo, hi) in enumerate([(200, 600), (500, 1500), (1200, 3600), (3000, 9000)]):
        rush = rush + band(noise(len(t)), lo, hi) * np.exp(-((t / long * 3.2 - i) ** 2) * 1.4) * (t / long) ** 2.5
    add(b, fade(rush, 0.05, 0.008), 0.34, 0, 0.2)
    at, gap = b, 0.92
    while at < f - 0.12:
        add(at, game_heart(), 0.35 + 0.45 * (at - b) / long, 0, 0.05)
        at, gap = at + gap, max(0.27, gap * 0.82)


def chase():
    """The run: low strings sawing and a drum under them, thicker once it's the monster looking."""
    f, h, tr = c['face'], c['hunt'], c['trap']
    beat = 60 / 152
    line = [38, 38, 39, 38, 38, 38, 41, 39]
    i, at = 0, f
    while at < tr - 0.02:
        m = line[i % 8]
        t = time(beat * 0.48)
        hard = 1.0 if i % 2 == 0 else 0.7
        add(at, fade(strings(m, beat * 0.48, 1100, 6, 6) * env(t, 7), 0.006, 0.03), 0.24 * hard, -0.3, 0.2)
        add(at, fade(strings(m - 12, beat * 0.48, 600, 6, 4) * env(t, 6), 0.006, 0.03), 0.2 * hard, 0.3, 0.15)
        if i % 2 == 0:
            boom(at, 0.17 if at < h else 0.26, 0.2)
        if at >= h and i % 2 == 1:
            add(at + beat * 0.25, fade(strings(m + 24, beat * 0.2, 3500, 7, 4), 0.004, 0.04), 0.07, 0.5, 0.3)
        i, at = i + 1, at + beat * 0.5
    long = tr - h
    t = time(long)
    for k, m in enumerate([62, 63, 69]):
        add(h, fade(strings(m, long, 2600, 6, 4, bend=2) * (0.2 + 0.8 * (t / long) ** 2), 0.3, 0.008), 0.085, (k - 1) * 0.6, 0.3)


def screech(at):
    t = time(0.75)
    hz = 520 + 900 * np.minimum(t * 6, 1) - 500 * t + 70 * np.sin(2 * np.pi * 31 * t)
    y = saw(hz, t) * 0.6 + saw(hz * 1.053, t) * 0.5 + band(noise(len(t)), 1200, 6000) * 0.8
    y = np.tanh(band(y, 300, 5000) * 3) * env(t, 3.2)
    add(at, fade(y, 0.006, 0.1), 0.3, 0.05, 0.35)


def trapped():
    s = c['snap']
    add(s, fade(game_snap(), 0.0005, 0.02), 1.25, 0, 0.3)
    add(s, fade(band(noise(int(0.12 * RATE)), 2000, 12000) * env(time(0.12), 40), 0.0005, 0.02), 0.6)
    t = time(1.8)
    ring = (sine(623, t) + 0.6 * sine(1547, t) + 0.45 * sine(2381, t) + 0.3 * sine(3917, t)) * env(t, 3.2)
    add(s + 0.01, fade(ring, 0.002, 0.2), 0.16, 0.1, 0.5)
    for k in range(34):  # the chain
        at = s + 0.06 + 2.2 * rng.random() ** 1.4
        u = time(0.09)
        add(at, (sine(rng.uniform(1800, 5200), u) + 0.6 * band(noise(len(u)), 3000, 9000)) * env(u, 55), rng.uniform(0.03, 0.1), rng.uniform(-0.3, 0.5), 0.25)
    boom(s, 0.5, 0.3)
    stab(s + 0.02, [61, 62, 68, 73, 74], 1.3, 0.085)
    screech(s + 0.12)
    howl = np.tanh(game_howl(0.82) * 2.6) * 0.7
    add(s + 0.6, fade(howl + band(noise(len(howl)), 100, 600) * np.abs(howl) * 0.5, 0.02, 0.3), 0.62, 0, 0.3)
    for at, g in [(s + 0.35, 0.5), (s + 1.9, 0.4), (s + 2.45, 0.3)]:
        add(at, game_growl(0.7), g, rng.uniform(-0.2, 0.2), 0.2)


def distant():
    """The howl, from the other side of the chapel: mostly what comes back off the walls."""
    far = c['far']
    cry = band(game_howl(0.86), 100, 1100)
    add(far + 1.1, fade(cry, 0.15, 0.3), 0.15, -0.55, 0.95)
    add(far + 1.55, fade(band(cry, 100, 700), 0.2, 0.3), 0.06, 0.5, 1.0)


def ending():
    p, ti, end = c['pull'], c['title'], c['end']
    long = ti - p + 0.2
    t = time(long)
    for k, m in enumerate([38, 45, 50, 53, 57]):
        add(p - 0.2, fade(strings(m, long, 1500, 4.6, 6) * (0.45 + 0.55 * (t / long) ** 1.6), 1.0, 0.012), 0.12, (k / 4 - 0.5) * 1.2, 0.4)
    add(c['far'] + 2.0, fade(strings(86, ti - c['far'] - 2.0, 4000, 5, 3), 1.6, 0.4), 0.035, 0.2, 0.5)  # one thin high note
    boom(ti, 0.85, 0.5)
    long = end - ti
    t = time(long)
    for k, m in enumerate([26, 38, 45, 50, 51, 62, 65]):
        add(ti, fade(strings(m, long, 1700 if m < 60 else 2600, 5, 6) * (0.3 + 0.7 * env(t, 1.0)), 0.008, 1.4), 0.085, (k / 6 - 0.5) * 1.3, 0.45)
    for at, g in [(ti, 0.3), (ti + 2.0, 0.17)]:  # a bell
        u = time(3.0)
        bell = sum(a * sine(146.8 * r, u) * env(u, d) for r, a, d in [(0.5, 0.6, 0.7), (1, 1, 1.0), (1.19, 0.7, 1.3), (1.5, 0.5, 1.6), (2, 0.45, 2.0), (2.74, 0.3, 2.6), (4.07, 0.18, 3.5)])
        add(at, fade(bell, 0.003, 0.5), g, 0.0, 0.6)


wind()
for at, power in c['bolts']:
    thunder(at + 0.02, power)
build()
boom(c['face'], 0.8)
stab(c['face'], [50, 56, 62, 63], 0.9, 0.09)
chase()
boom(c['hunt'], 0.45)
add(c['hunt'] + 0.05, game_growl(1.1), 0.55, 0, 0.15)
add(c['hunt'] + 2.35, game_growl(0.8), 0.4, -0.2, 0.15)
footfalls()
pant(c['face'] + 0.1, c['hunt'], 0.34, 0.2)
pant(c['hunt'], c['trap'], 0.5, 0.15)          # the monster's, lower and slower
for at in np.arange(c['hunt'] + 0.2, c['trap'], 0.42):
    add(at, game_heart(), 0.4)
add(c['trap'] - 0.62, fade(band(noise(int(0.3 * RATE)), 300, 3000) * np.sin(np.pi * time(0.3) / 0.3) ** 2), 0.4, -0.3, 0.2)  # the swipe
trapped()
pant(c['far'] + 0.05, c['far'] + 1.2, 0.36, 0.18)
distant()
for i, at in enumerate(np.arange(c['far'] + 1.7, c['pull'] + 1.2, 0.72)):
    add(at, game_heart(), 0.55 * (1 - i * 0.09))
pant(c['far'] + 2.9, c['pull'] + 0.9, 0.62, 0.09, 0.1)
ending()

# ---------------------------------------------------------------- the room, and the reel

tail = time(2.8)
size = N + len(tail)
out = np.zeros((N, 2))
for side in range(2):
    ir = band(noise(len(tail)), 90, 4200) * env(tail, 2.4)
    ir[:int(0.02 * RATE)] = 0
    ir /= np.sqrt((ir ** 2).sum())
    ring = np.fft.irfft(np.fft.rfft(wet[:, side], size) * np.fft.rfft(ir, size), size)[:N]
    out[:, side] = dry[:, side] + wet[:, side] * 0.45 + ring * 0.62

# The one moment of nearly nothing, just before the jaws shut: the ring of what went before is cut off with it.
t = np.arange(N) / RATE
hush = np.interp(t, [0, c['trap'] - 0.01, c['trap'] + 0.02, c['snap'] - 0.01, c['snap'], c['end']], [1, 1, 0.45, 0.6, 1, 1])
out *= hush[:, None]
out *= np.clip((c['end'] - t) / 0.7, 0, 1)[:, None]

out = np.tanh(out * 1.15)
out *= 0.93 / np.abs(out).max()
with wave.open(os.path.join(work, 'sound.wav'), 'wb') as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(RATE)
    w.writeframes((out * 32767).astype('<i2').tobytes())
print(f'{N / RATE:.1f} s of sound')

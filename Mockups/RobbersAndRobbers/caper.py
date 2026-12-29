"""Robbers and Robbers, as the cartoon that runs behind the titles of a sixties caper. Flat gouache, one colour a room, and an ink line that never quite sits on it."""
from draw import *
PAPER, NIGHT, INK = '#f7e9c6', '#33204a', '#1b1230'
F = 'FontdinerSwanky-Regular'
P1 = {'floor:hall': '#f7dfa0', 'tile': '#f2b544', 'wall:hall': '#e88a2c', 'floor:living': '#7db377', 'wall:living': '#3f8478', 'floor:gallery': '#f6b49c', 'wall:gallery': '#e07a62', 'floor:billiards': '#e8a65a', 'wall:billiards': '#a8583c', 'lawn': '#1f4a55', 'hedge': '#17363f', 'stone': '#35687a', 'path': '#4b8090', 'pot': '#c8703a',
      'trim': '#fff3d6', 'walltop': '#fff3d6', 'wall:outside': '#7a5a94', 'red': '#ec3b2b', 'blue': '#2a6bf0', 'guard': '#4d6b48'}


def draw(which):
    s = clay(which); P = s.pass_; pos = P['pos']; h, w = P['z'].shape; q = Q * 2
    fill = pattern(s, P1); v, out = seen(s, pos); people = folk(s); light = P['rgb'][..., 0]; up = P['nor'][..., 2]
    # Shade: one flat step, toward violet. Night: every colour becomes one of three violets.
    ref = np.where(up > .7, .62, .40); shade = (gaussian_filter(light, 1.2 * Q) < ref) & ~is_(s, 'eye', 'bulb'); f = np.where(shade[..., None], fill * .70 + hexa('#5a2a6a') * .12, fill)
    lum = fill @ np.array([.3, .55, .15], np.float32); n3 = np.where((lum > .72)[..., None], hexa('#6a4a86'), np.where((lum > .45)[..., None], hexa('#4c3268'), hexa('#3c2656'))); n3 = np.where(shade[..., None], n3 * .84, n3)
    f = np.where((v < .25)[..., None] & ~people[..., None], n3, f); f = np.where(out[..., None] & shade[..., None], fill * .74, f)
    win = is_(s, 'window'); f[win] = hexa('#a8d8e8')
    # The torch: a flat yellow slice
    hot = '#ffe14d' if which == 'play' else '#ff8a3c'; sh = shine(s, pos) > .5; k = np.where(is_(s, 'steel', 'gold', 'sack', 'jewel', 'plume', 'rope'), .22, .52)[..., None]; f = np.where((sh & ~people)[..., None], f * (1 - .92 * k) + hexa(hot) * k * np.where(shade, .84, 1)[..., None], f)
    if which == 'title':   # two flat colours and the light of a torch
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); disk = np.hypot(xx - w / 2, (yy - h * .675) * 1.02) < h * .30; bg = np.where(disk[..., None], hexa('#ffd23f'), hexa(NIGHT)); ray = (np.floor((np.arctan2(yy - h * .675, xx - w / 2) + .05) / (math.tau / 28)) % 2 > 0) & ~disk; bg = np.where(ray[..., None], hexa('#402a5c'), bg); gold = is_(s, 'gold')
        f = np.where((people | gold)[..., None], f, np.where((shade & is_(s, 'floor:gallery'))[..., None], bg * .70 + hexa('#5a2a6a') * .10, bg)); v = np.ones_like(v)
    f = warp(f, 1.1 * Q, 26 * Q, 3)
    # Gouache: brush streaks and speckle, stronger in the light
    g = gaussian_filter(np.random.default_rng(2).normal(size=(h, w)).astype(np.float32), (1.2 * Q, 16 * Q)); g /= g.std(); g2 = gaussian_filter(np.random.default_rng(5).normal(size=(h, w)).astype(np.float32), 1.0 * Q); g2 /= g2.std(); f = f * (1 + .030 * g + .022 * g2)[..., None]
    f = np.where((g2 + .5 * g > 3.1)[..., None], f * .6 + hexa(PAPER) * .4, f)
    # Ink, a little off its colour
    e, hard = edges(s); near = {'shove': 1.5, 'title': 2.0}.get(which, 1.0); ln = gaussian_filter(e.astype(np.float32), .75 * Q * near) > .30; big = gaussian_filter((hard & people | hard & maximum_filter(people, 3)).astype(np.float32), 1.5 * Q * near) > .17; ln = ln | big
    ln = warp(ln.astype(np.float32), 1.5 * Q, 20 * Q, 9, 1, (2.6 * q / 2 * near, -2.0 * q / 2 * near)); dry = np.clip(ln * (1.0 - .30 * (noise((h, w), 3 * Q, 12) > 1.3)), 0, 1)
    vv = warp(v, 1.1 * Q, 26 * Q, 3); pp = warp(people.astype(np.float32), 1, 26, 3); ink = np.where(((vv < .25) & (pp < .5))[..., None], hexa('#a98ac8'), hexa(INK)); ink = np.where(((vv > .4) & (vv < .6))[..., None], hexa('#0f2a33'), ink); a = dry * np.where((vv < .25) & (pp < .5), .55, .95); f = f * (1 - a[..., None]) + ink * a[..., None]
    im = pic(half(f)); d = ImageDraw.Draw(im); L = lambda k: int(k * Q)
    # Sounds are brushed rings
    a = arr(im)
    for i, (x, y, R, kind) in enumerate(s.noise):
        for k, m in enumerate(ripples(s, (W, HH), (x, y), R, 3, .055 if kind == 'crash' else .045)):
            m = gaussian_filter(warp(m.astype(np.float32), 1.6 * Q, 30 * Q, 20 + i), .7 * Q) * (noise((HH, W), 5 * Q, i) < 1.0); a = a * (1 - m[..., None] * (1 - .22 * k)) + hexa(PAPER if kind == 'crash' else '#f2b544') * m[..., None] * (1 - .22 * k)
    im = pic(a); d = ImageDraw.Draw(im); r = np.random.default_rng(1)
    def blob(x, y, rx, ry, col, seed=0, n=5, amp=.10, turn=0):
        t = np.linspace(0, math.tau, 90); k = 1 + amp * np.cos(2 * t + seed) + amp * .5 * np.cos(3 * t + seed * 2); pts = [(x + rx * a_ * math.cos(b), y + ry * a_ * math.sin(b)) for a_, b in zip(k, t)]; d.polygon(pts, fill=col)
    def star(x, y, a_, b, n, col, seed=0):
        rr = np.random.default_rng(seed); d.polygon([(x + (a_ if i % 2 == 0 else b) * rr.uniform(.86, 1.12) * math.cos(math.tau * i / n / 2 - 1.5), y + (a_ if i % 2 == 0 else b) * .8 * rr.uniform(.9, 1.1) * math.sin(math.tau * i / n / 2 - 1.5)) for i in range(2 * n)], fill=col)
    if s.arc():
        X, Y = s.look.to(*s.arc()[:2], s.arc()[2])
        for i in range(2, 54, 5): d.line(list(zip(X[i:i + 3], Y[i:i + 3])), fill=PAPER, width=L(5))
        pass
    lx, ly = spot(s, *s.land, .1)
    if which == 'play':
        x, y = lx + 66 * Q, ly - 150 * Q; star(x + 4 * Q, y + 5 * Q, L(94), L(58), 11, INK, 4); star(x, y, L(92), L(56), 11, '#f2b544', 4); text(im, (x, y), 'CRASH!', font(F, 32 * Q), INK, turn=8)
        gx, gy = spot(s, *s.guard_, 3.5); text(im, (gx, gy), '?', font(F, 64 * Q), '#ffe14d', edge=INK, ew=5 * Q, turn=-8); zx, zy = spot(s, 2.6, -4.2, 3.3); [text(im, (zx + i * 20 * Q, zy - i * 22 * Q), 'z', font(F, (24 + 8 * i) * Q), PAPER, edge=INK, ew=3 * Q, turn=12) for i in range(3)]
        for x, y, R, k in s.noise[1:]: a_, b = spot(s, x, y, .9); text(im, (a_, b - (58 if R == 1.0 else 44) * Q), 'tap tap' if R == 1.0 else 'creak', font(F, 21 * Q), '#f2b544')
        # Money, the clock and the tricks: cut paper
        for sd, col, dk, bank, bag in ((0, '#ec3b2b', '#8a1a20', '$12,400', '+ $3,150'), (1, '#2a6bf0', '#153a90', '$9,800', '+ ?')):
            cx = L(178) if sd == 0 else W - L(178); cy = L(74); blob(cx + 6 * Q, cy + 7 * Q, L(150), L(54), INK, 1 + sd); blob(cx, cy, L(150), L(54), col, 1 + sd); m = icon('sack', L(58)); im.paste(dk, (cx - L(118), cy - L(32)), m); text(im, (cx + L(28), cy - L(11)), bank, font(F, 38 * Q), PAPER); text(im, (cx + L(30), cy + L(25)), bag + ('  in the sack' if sd == 0 else ''), font(F, 17 * Q), '#ffe9b0')
        star(W / 2 + 5 * Q, L(66), L(98), L(74), 14, INK, 7); star(W / 2, L(60), L(98), L(74), 14, '#f2b544', 7); text(im, (W / 2, L(52)), '1:47', font(F, 46 * Q), INK); text(im, (W / 2, L(86)), 'owner home', font(F, 15 * Q), INK)
        for i, (ic, name, key, n) in enumerate(TRICKS):
            cx, cy = W / 2 + (i - 1.5) * L(150), HH - L(66); col = ('#f2b544', '#f6b49c', '#b8c44e', '#7fd8c0')[i]; blob(cx + 5 * Q, cy + 6 * Q, L(64), L(48), INK, i * 1.7); blob(cx, cy, L(64), L(48), col, i * 1.7); m = icon(ic, L(50)); im.paste(INK, (int(cx - L(48)), int(cy - L(28))), m); text(im, (cx + L(26), cy - L(8)), f'x{n}', font(F, 26 * Q), INK); text(im, (cx + L(26), cy + L(17)), key if len(key) > 1 else 'key ' + key, font(F, 15 * Q), '#7a3a2a')
    elif which == 'title':
        # COPS is struck out, and the other robber wrote himself in
        f_ = font(F, 112 * Q); base = L(212); text(im, (W / 2 - L(545), base), 'Cops', f_, '#8a6aa8', turn=2); text(im, (W / 2 + L(275), base), 'and Robbers', f_, PAPER, shade=INK, sh=(6 * Q, 8 * Q)); d = ImageDraw.Draw(im)
        for k, (y0, y1) in enumerate(((14, -20), (-8, 12))): t = np.linspace(0, 1, 40); d.line([(W / 2 - L(725) + L(365) * q, base + L(y0 + (y1 - y0) * q + 5 * math.sin(q * 9 + k))) for q in t], fill='#ec3b2b', width=L(13), joint='curve')
        text(im, (W / 2 - L(530), L(88)), 'Robbers', font(F, 122 * Q), '#ec3b2b', turn=6, shade=INK, sh=(6 * Q, 8 * Q)); d = ImageDraw.Draw(im)
    else:
        lx, ly = 1668 * Q, 240 * Q; star(lx + 8 * Q, ly + 9 * Q, L(205), L(135), 13, INK, 6); star(lx, ly, L(203), L(133), 13, '#f2b544', 6); text(im, (lx, ly), 'CLANG!', font(F, 62 * Q), '#ec3b2b', edge=INK, ew=5 * Q, turn=7)
        gx, gy = spot(s, *s.guard_, 2.95); text(im, (gx, gy), '!', font(F, 130 * Q), '#ff6a2c', edge=INK, ew=8 * Q, turn=-10)
    save(im, 'caper', which)


if __name__ == '__main__': [draw(w) for w in (sys.argv[1:] or ['title', 'play', 'shove'])]

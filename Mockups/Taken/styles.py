"""The four styles. Each gets a Shot (ink.py) and gives back a picture."""
import numpy as np
from ink import *

BLUE, RED = '2f8fff', 'e5392f'  # whose is whose, in every style: the alien's and the farmer's


def table(shot, lit, shade=None):
    """A colour for everything, from {material: 'rrggbb'} or {material: ('rrggbb', 'rrggbb')}."""
    a = np.stack([hexed(lit[n][0] if isinstance(lit[n], tuple) else lit[n]) for n in WHAT]); b = np.stack([hexed(lit[n][1] if isinstance(lit[n], tuple) else lit[n]) for n in WHAT])
    return a[shot.what], b[shot.what]


def hud(P, shot, s):
    """What the game says on screen, as captions. s: fonts and colours of the style."""
    f, ink, paper, e, drop, r = s['font'], s['ink'], s['paper'], s.get('edge', 3), s.get('drop'), s.get('rough', 0); k = s.get('size', 1); alien = shot.name == 'fly'; own = s['blue'] if alien else s['red']; on = s.get('on', '#ffffff')
    say = lambda text, at, corner='lt', size=30, bg=None, col=None, **q: P.box(text, f, size * k, at, bg or paper, col or ink, e, corner=corner, drop=drop, rough=r, line=s.get('line', ink), **q)
    m = s.get('margin', 34)
    say('THE ALIEN' if alien else 'THE FARMER', (m, m), size=38, bg=own, col=on, pad=(20, 8)); say('2:14' if alien else '1:08', (960, m), 'ct', 50, pad=(22, 4))
    say(*(('COW ABOARD!  BATTERY +11', (1920 - m, m), 'rt') if alien else ('IT’S OUT!  HIDE, RUN,\nOR STEAL ITS SHIP', (1920 - m, m), 'rt')), size=32, bg=s.get('news', paper))
    if alien:
        w = 460; y = 1080 - m - 34; P.panel((960, y - 4), (w + 190, 62), s.get('strip', paper), s.get('line', ink), e, drop, 0, r); P.words('BATTERY', f, 30 * k, (960 - w / 2 - 78, y - 4), s.get('stripink', ink), anchor='lm'); P.bar((960 - w / 2 + 62, y - 20), (w - 10, 32), .58, s.get('empty', paper), s.get('line', ink), s['blue'], 3, s.get('cells', 0))
        for x, a, b, c in ((m, 'HOLD CLICK', 'beam', 'lb'), (1920 - m, 'SPACE', 'land', 'rb')): say(f'{a}: {b.upper()}', (x, 1080 - m), c, 26)
    else:
        for i, (a, full, b) in enumerate((('RUN', .7, ''), ('TORCH', .55, ''), ('SHOOT', 1, '×2'), ('CROUCH', 1, ''))):
            x = 960 + (i - 1.5) * 168; y = 1080 - m - 40; hot = i == 1; P.panel((x, y), (150, 74), s['red'] if hot else s.get('strip', paper), s.get('line', ink), e, drop, 0, r); c = on if hot else s.get('stripink', ink)
            P.words(a + (' ' + b if b else ''), f, 28 * k, (x, y - 12), c); P.bar((x - 56, y + 14), (112, 10), full, s.get('empty', paper), s.get('line', ink), s.get('fill', ink) if not hot else on, 2)


# ---------------------------------------------------------------- 1. four inks on cheap paper
def newsstand(S):
    u = S.u; fly = S.name == 'fly'
    q4 = lambda *c: tuple(''.join('%02x' % int(round(255 * (1 - int(k) / 4))) for k in v) for v in c)  # an ink in quarters: cyan, magenta, yellow
    col = {n: q4(*v.split()) for n, v in dict(sky='430 430', grass='304 421', soil='012 231', tree='413 431', red='044 242', cream='001 210', tin='210 320', rust='024 232', wood='123 232', hay='014 124', dark='321 443', steel='210 431', hull='100 310', hullshade='320 431', suit='330 441', hide='203 314', skin='022 133',
               denim='310 430', shirt='044 243', cow='000 210', cowdark='332 443', truck='301 421', stone='110 220', alienglow='410 410', lamp='003 003', lens='100 100', eye='444 444', seat='240 341', corn='104 314', gunwood='024 233').items()}
    a, b = table(S, col); L = S.light; n = S.noise(70, 2, octaves=3)
    M, B, Wm, T = L['moon'], L['beam'], L['warm'], L.get('torch', 0 * S.z); lit = step(M + .05 * n, .27, .31); mid = step(M + .05 * n, .60, .64)
    img = mix(b, a, np.maximum(lit * .999, 0)); img = np.where((mid * lit > .5)[..., None], img, mix(img, b, .25 * lit)); img[S.check] = 1
    glow = np.isin(S.what, [ID[q] for q in ('alienglow', 'lamp', 'lens')])
    w = step(Wm + .05 * n, .30, .34); w2 = step(Wm + .06 * n, .85, .95); img = mix(img, a * hexed('ffc040') * .5 + hexed('ffa000') * .5, w); img = mix(img, mix(img, hexed('ffff60'), np.full(img.shape[:2], .5)), w2)
    be = step(B + .05 * n, .5, .56) * (~S.sky); img = mix(img, a * hexed('80f0ff') * .5 + hexed('60e0ff') * .45, be)
    t = step(T, .30, .36) * (~S.sky); img = mix(img, np.clip(a * 1.0 + .12, 0, 1), t); img = np.where(glow[..., None], a, img)
    # the sky: two flat blues, a moon, stars, and energy that crackles round the ship
    h = S.way[..., 2]; band = step(h + .035 * S.noise(240, 6), .20 if fly else .30, .206 if fly else .306); sky = mix(hexed('4080ff'), hexed('0040ff'), band)
    mx, my, mr = (.845, .20, .085) if fly else (.70, .20, .115); disc, d = S.moon(mx, my, mr); sky = mix(sky, hexed('4080ff'), step(1.75 - d, 0, .02) * .999); sky = mix(sky, hexed('ffff80'), disc); st = S.stars(240, .8, 2.6, low=.6) * (d > 1.8); sky = mix(sky, hexed('ffffff'), st)
    img = np.where(S.sky[..., None], sky, img); K = np.zeros((S.H, S.W), np.float32)
    x0, y0 = S.spots[0 if fly else 1]; r = np.hypot((S.xx - x0) / 1.0, (S.yy - y0) * 1.7) / S.W
    # black bubbles where the power is
    rs = np.random.RandomState(12); im = Image.new('L', (S.W, S.H)); dr = ImageDraw.Draw(im); R0 = .155 if fly else .205
    for _ in range(1100):
        q = rs.rand() * 2 * np.pi; g = R0 + abs(rs.randn()) * .028; wob = 1 + .18 * np.sin(q * 5 + 1) + .1 * np.sin(q * 9); X, Y = x0 + g * wob * S.W * np.cos(q), y0 + g * wob * S.W * np.sin(q) * .60; rr = (2 + 19 * rs.rand() ** 1.8) * u * np.clip(1.5 - (g - R0) * 14, .25, 1); dr.ellipse((X - rr, Y - rr, X + rr, Y + rr), fill=255)
    halo = step(R0 * 1.04 * (1 + .10 * S.noise(110, 21)) - r, 0, .002) * S.sky * (d > 1.02); img = mix(img, hexed('80ffff'), halo * .999); halo2 = step(R0 * .72 * (1 + .12 * S.noise(90, 22)) - r, 0, .002) * S.sky * (d > 1.02); img = mix(img, hexed('ffffff'), halo2); K = np.maximum(K, np.asarray(im, np.float32) / 255 * S.sky * (d > 1.05))
    if fly:  # the beam: flat light with rays in it
        X = (S.xx - S.spots[1][0]) / np.maximum(1, (S.yy - S.spots[0][1] - 40 * u)); rays = step(np.cos(X * 95), .15, .3); moo = S.mask('cow', 'cowdark'); img = np.where(moo[..., None], img, mix(img, img * .3 + hexed('40c8ff') * .7, S.beam * .999)); img = mix(img, img * .3 + hexed('ffffff') * .7, S.beam * rays * (~moo) * .999)
    # black: what no light gets to, and pen strokes on the way there
    lum = np.maximum.reduce([M, B * .8, Wm * 1.1, T]); dark = step(.36 - lum - .05 * n, 0, .36); fixed = S.mask('eye'); land = S.mask('grass', 'soil')
    black = step(dark * np.where(land, .55, 1.0) * np.where(S.mask('cream', 'cow', 'hull', 'hay'), .82, 1) + (1 - np.clip(S.ao, 0, 1)) * .5 * (dark > .3), .90, .93)
    pen = S.hatch(38, 8.5, dark * .62 * (dark > .25), 1.6); pen = np.where(land, S.hatch(4, 10, dark * .50, 2.5), pen); K = np.maximum(K, np.maximum(black, pen * (1 - be)) * (~S.sky)); K[fixed] = 1; K[glow] = 0; K = np.where(S.beam, K * .25, K)
    a_, b_, c_ = S.seams(); near = np.clip(5.2 * (6 / np.maximum(S.z, .5)) ** .33, 1.7, 7.5) if fly else np.clip(4.8 * (3 / np.maximum(S.z, .5)) ** .33, 1.6, 6.5); near = nd.minimum_filter(np.where(S.sky, 99, near), int(5 * u) | 1); near = np.where(near > 90, 2, near); brush = 1 + .35 * S.noise(38, 9, octaves=2)
    K = np.maximum.reduce([K, S.stroke(a_, near * brush), S.stroke(b_, near * .55 * brush) * (S.thin(b_) > .75), S.stroke(c_, near * .45) * (S.thin(c_) > .8)])
    e = S.stroke(nd.binary_dilation(S.dome) ^ S.dome, 3.2); img = mix(img, img * .55 + hexed('c0ffff') * .45, S.dome * .999); g = S.dome * step(S.dome_nc[..., 0] * -.6 + S.dome_nc[..., 1] * .7, .72, .76); img = mix(img, hexed('ffffff'), g); K = np.maximum(K * np.where(S.dome, .8, 1) * (1 - g), e)

    K = S.wobble(K, 1.0, 60); P = Page(S); cow = S.spots[1] / u - (62, 12); bub = '#ffffff'; ink = '#14121a'
    hud(P, S, dict(font='Comic', ink=ink, paper='#ffff00', news='#ffffff', blue='#0080ff', red='#ff0000', edge=3, drop=(5, 5, ink), margin=40, strip='#ffffff', empty='#ffffff', cells=14, fill='#ff8000', size=1.04))
    if fly:
        P.sound('VRRRMMMM', 'Bangers', 170, (1290, 345), '#ffff00', ink, 7, turn=9, grow=.55, arc=26, drop=(10, 10, '#ff0000'), jump=6)
        P.balloon('MOOO?!', 'Comic', 42, (500, 330), cow, bub, ink, 4); P.box('MEANWHILE, OVER THE BARN…', 'Comic', 30, (40, 122), '#ffff00', ink, 3, drop=(5, 5, ink))
    else:
        P.sound('KLIK!', 'Bangers', 120, (400, 790), '#ffffff', ink, 6, turn=14, grow=.25, drop=(8, 8, '#ff0000'), jump=5); P.burst((1310, 330), 215, 15, bub, ink, 5, .74, flat=.52, seed=4); P.tail([(1165, 372), (1040, 452), (1200, 405)], bub, bub, 0); P.words('SPECIMEN\nDETECTED!', 'Comic', 44, (1310, 328), ink, slant=.12)
    c, al = P.arrays(); isk = al * (c.max(-1) < .16); img = mix(img, np.where((c.max(-1) < .16)[..., None], 1.0, c), al); K = K * (1 - al) + isk
    # on the press: every colour in quarters, a screen for each ink, none of them quite in place
    cmy = 1 - np.clip(img, 0, 1); q = np.floor(cmy * 4 + .5) / 4; paper = hexed('f3e6c6') * (1 + .018 * S.noise(3, 31, octaves=1) + .022 * S.noise(260, 32))[..., None]; inks = [hexed('10a2e0'), hexed('e6287c'), hexed('ffe312')]; out = paper; move = [(1.6, .8), (-1.2, 1.2), (.4, -1.4)]
    for i, ang in enumerate((15, 75, 0)):
        t = nd.shift(q[..., i], [move[i][1] * u, move[i][0] * u], order=0, mode='nearest'); s = np.where(t > .98, 1, .62 * S.dots(ang, 4.6, t * .82) + .38 * t) * (.95 + .05 * S.noise(2.4, 40 + i, octaves=1)); out = out * (1 - np.clip(s, 0, 1)[..., None] * (1 - inks[i]))
    K = K * (.965 + .03 * S.noise(2.2, 50, octaves=1)); out = out * (1 - np.clip(K, 0, 1)[..., None] * (1 - hexed('17141c')))
    # the page round it
    m, e2 = 15 * u, 4 * u; edge = np.minimum.reduce([S.xx, S.yy, S.W - 1 - S.xx, S.H - 1 - S.yy]) + 1.0 * u * S.noise(120, 60); out = np.where((edge < m)[..., None], paper, np.where((edge < m + e2)[..., None], hexed('17141c') + 0 * out, out)); return S.done(out)


# ---------------------------------------------------------------- 2. a big European album: one thin line, strange flat colours
def album(S):
    u = S.u; fly = S.name == 'fly'
    col = dict(sky=('ffffff', 'ffffff'), grass=('93c6a8', '5c93a0'), soil=('eec79c', 'b88fa2'), tree=('5fa294', '3b6d88'), red=('e8785c', 'a8506c'), cream=('fdf3dc', 'b4bcd6'), tin=('c3d0dc', '8790ba'), rust=('dba583', 'a3788c'), wood=('d2a67c', '8a6a80'), hay=('f6d480', 'cb9a72'),
               dark=('5a6684', '39406a'), steel=('b3c0d0', '747ea6'), hull=('f3ecf0', 'aaa3d0'), hullshade=('a9b0d0', '6a6fa6'), suit=('6d80b4', '444f86'), hide=('c4e2a4', '7cb09c'), skin=('f8c8a4', 'cc8a80'), denim=('7fa4d8', '4d6aa6'), shirt=('e5473a', 'a8304a'), cow=('fffaf0', 'b8bedc'), cowdark=('8a6a70', '5c4a68'),
               truck=('5fb4bc', '3b7898'), stone=('cfcad0', '8f8cac'), alienglow=('2f8fff', '2f8fff'), lamp=('fff3b8', 'fff3b8'), lens=('f4ffff', 'f4ffff'), eye=('1f2440', '1f2440'), seat=('c07aa8', '7f4f88'), corn=('c4cf86', '6f9a80'), gunwood=('d08a5c', '8f5664'))
    a, b = table(S, col); L = S.light; n = S.noise(120, 2, octaves=3); M, B, Wm, T = L['moon'], L['beam'], L['warm'], L.get('torch', 0 * S.z)
    lit = step(M + .03 * n, .26, .29); img = mix(b, a, lit); img[S.check] = hexed('fdf3dc') * .97; grad = smooth(S.yy / S.H + .10 * n, .35, 1.0); land = S.mask('grass', 'soil'); img = np.where(land[..., None], mix(img, img * hexed('ffe9c8'), (1 - grad) * .7), img)
    w = step(Wm + .05 * n, .28, .31); img = mix(img, a * .35 + hexed('ffc36a') * .65, w * .9); w2 = step(Wm + .05 * n, .9, .95); img = mix(img, hexed('ffe7a0') * .7 + a * .3, w2)
    be = step(B + .04 * n, .5, .54) * (~S.sky); img = mix(img, a * .35 + hexed('d6f6fb') * .65, be * .95); t = step(T, .30, .34) * (~S.sky); img = mix(img, np.clip(a * .82 + .20, 0, 1), t); glow = S.mask('alienglow', 'lamp', 'lens', 'eye'); img = np.where(glow[..., None], a, img)
    haze = (1 - np.exp(-np.maximum(S.z - 14, 0) / 60)) * (~S.sky); img = mix(img, hexed('f6c9a6'), haze * .60)
    h = S.way[..., 2]; g = lambda lo, hi: smooth(h, lo, hi); sky = mix(hexed('f9cfa6'), hexed('ec9f94'), g(-.02, .10)); sky = mix(sky, hexed('8f8ab8'), g(.07, .24)); sky = mix(sky, hexed('2f5c8c'), g(.18, .46)); sky = mix(sky, hexed('1d3a68'), g(.40, .70))
    mx, my, mr = (.80, .235, .175) if fly else (.755, .29, .235); disc, d = S.moon(mx, my, mr); crat = 0 * S.z
    for i, (cx, cy, cr) in enumerate(((-.35, -.25, .22), (.25, -.45, .13), (.10, .18, .30), (-.45, .35, .12), (.50, .12, .10), (-.05, -.62, .09), (.38, .52, .14))): q = np.hypot((S.xx - mx * S.W) / (mr * S.H) - cx, (S.yy - my * S.H) / (mr * S.H) - cy); crat = np.maximum(crat, step(cr - q, 0, .012)); 
    mc = mix(hexed('fff3d4'), hexed('f3d3b4'), crat * .9); mc = mix(mc, mc * hexed('d8b8c8'), step((S.xx - mx * S.W) / (mr * S.H) * .8 + (S.yy - my * S.H) / (mr * S.H) * .6 + .04 * n, .52, .54) * .9)
    st = S.stars(520, .6, 2.1, low=.62) * (d > 1.01); sky = mix(sky, hexed('fff6e0'), st); sky = mix(sky, mc, disc); mo, md = S.moon(mx - .17 * (1 if fly else .95), my - .115, mr * .15); sky = mix(sky, hexed('d99aa0'), mo); img = np.where(S.sky[..., None], sky, img)
    # thin lines of one width, short strokes and dots where it's dark
    a_, b_, c_ = S.seams(crease=.84); f = np.clip(1.0 - .45 * step(S.z, 20, 90), .5, 1); tuft = S.id == 50; ln = np.maximum.reduce([S.stroke(a_ & ~tuft, 2.1 * f), S.stroke(a_ & tuft, 1.3) * (S.thin(a_ & tuft, 7, .30) > .62) * .8, S.stroke(b_, 1.5 * f) * S.thin(b_, 9, .30) ** .5 * (S.thin(b_, 9, .3) > .35), S.stroke(c_, 1.4 * f) * (S.thin(c_) > .7)])
    dark = (1 - lit) * (1 - w) * (1 - be) * (1 - t) * (~S.sky) * (~glow); prox = np.exp(-np.maximum(S.z - 10, 0) / 45); breaks = step(S.noise(26, 14, octaves=2), -.35, -.15); hat = S.hatch(52, 6.4, dark * .27 * (.5 + .5 * breaks), 2.2) * (breaks > .3) * prox
    term = step(.12 - np.abs(M - .40), 0, .12) * lit * (1 - w) * (1 - be) * (1 - t) * (~land) * (~S.sky); rs = np.random.RandomState(3); grain = S.big(rs.rand(int(S.H / (2.2 * u)), int(S.W / (2.2 * u))), 1); dot = step(grain, .90, .97) * term * prox
    img = mix(img, hexed('ffffff') * .4 + img * .6, S.dome * .999); sh = S.dome * step(S.dome_nc[..., 0] * -.6 + S.dome_nc[..., 1] * .7, .74, .76); img = mix(img, hexed('ffffff'), sh); ln = np.maximum(ln * np.where(S.dome, .7, 1), S.stroke(nd.binary_dilation(S.dome) ^ S.dome, 1.9))
    if fly:
        img = mix(img, img * .40 + hexed('a4e4fb') * .60, S.beam * .999); X = (S.xx - S.spots[1][0]) / np.maximum(1, (S.yy - S.spots[0][1] - 40 * u)); y = (S.yy - S.spots[0][1]) / u; ring = step(np.cos((y * .10 + X * X * 40) * 1.0), .93, .97); img = mix(img, hexed('ffffff'), S.beam * ring * .55); ln = ln * np.where(S.beam, .75, 1)
        rimm = nd.binary_dilation(S.beam) ^ S.beam; img = mix(img, hexed('2f8fff'), S.stroke(rimm, 1.8) * (1 - ln))
    line = mix(hexed('1e2a4c'), hexed('8a6a86'), haze * .8); img = mix(img, line, np.clip(np.maximum(ln * .96, np.maximum(hat * .55, dot * .7)), 0, 1)); img = S.wobble(img, .8, 90)
    P = Page(S); cow = S.spots[1] / u - (62, 12); ink = '#1e2a4c'; pap = '#fdf6e4'; hud(P, S, dict(font='PatrickHandSC', ink=ink, paper=pap, news='#fbe3b8', blue='#2f8fff', red='#e5473a', edge=1.6, margin=40, size=1.12, strip=pap, empty='#ffffff', fill='#8f8ab8'))
    if fly:
        P.box('NIGHT. THE CORN IS QUIET.\nTHE SKY IS NOT.', 'PatrickHandSC', 32, (40, 124), pap, ink, 1.6); P.sound('wuuuuuuuuum', 'ArchitectsDaughter', 74, (1150, 415), '#fdf6e4', ink, 2.2, turn=-7, grow=.8, arc=-14, tight=1.0); P.balloon('Moo?', 'PatrickHandSC', 42, (530, 325), cow, pap, ink, 1.6, root=18)
    else:
        P.balloon('Specimen…', 'PatrickHandSC', 46, (1225, 352), (1040, 455), pap, ink, 1.6, root=20); P.sound('klik', 'ArchitectsDaughter', 66, (430, 800), '#fdf6e4', ink, 2.0, turn=10, tight=1.0)
    c, al = P.arrays(); img = mix(img, c, al); img = img * (1 + .012 * S.noise(2.5, 70, octaves=1))[..., None] * hexed('fffaf0')
    m, e2 = 15 * u, 2 * u; edge = np.minimum.reduce([S.xx, S.yy, S.W - 1 - S.xx, S.H - 1 - S.yy]); img = np.where((edge < m)[..., None], hexed('fbf5e6'), np.where((edge < m + e2)[..., None], hexed('1e2a4c'), img)); return S.done(img)


# ---------------------------------------------------------------- 3. a British weekly: black and white, and only the players have an ink of their own
def twoinks(S):
    u = S.u; fly = S.name == 'fly'
    val = dict(sky=0, grass=.50, soil=.80, tree=.26, red=.46, cream=1, tin=.74, rust=.55, wood=.55, hay=.88, dark=.20, steel=.52, hull=.95, hullshade=.45, suit=.18, hide=.98, skin=.92, denim=.42, shirt=.5, cow=1, cowdark=.05, truck=.45, stone=.8, alienglow=1, lamp=1, lens=1, eye=0, seat=.3, corn=.6, gunwood=.50)
    v = np.array([val[n] for n in WHAT], np.float32)[S.what]; L = S.light; n = S.noise(60, 2, octaves=3); M, B, Wm, T = L['moon'], L['beam'], L['warm'], L.get('torch', 0 * S.z); land = S.mask('grass', 'soil')
    lum = np.maximum.reduce([M * .98, np.minimum(B, 1.2) * .9, np.minimum(Wm, 1.3) * .95, T * 1.6]) + .05 * n; tone = v ** .8 * np.clip(lum * 1.45, 0, 1.15); tone = np.where(land, tone * .95 + .05, tone); tone = np.where(S.mask('grass') & (tone > .5), np.where(fly, .70, .90), tone); rim = step((1 - np.abs(S.nc[..., 2])), .72, .80) * step(M, .05, .15) * (~land) * (S.z < 40); tone = np.maximum(tone, rim * .55 * (v > .1))
    K = step(.215 - tone, -.004, .004)                                              # solid black
    d1 = step(.60 - tone, 0, .36); K = np.maximum(K, S.hatch(41, 8.0, d1 * .72, 1.5) * (~land)); K = np.maximum(K, S.hatch(-36, 8.0, step(.38 - tone, 0, .16) * .62, 1.5, 5) * (~land))
    K = np.maximum(K, S.hatch(3, 9.5, step(.56 - tone, 0, .40) * .80, 2.8, 7) * land); K = np.maximum(K, S.dots(45, 5.6, np.where((tone > .56) & (tone < .82), .26, 0)))   # a sheet of dots, cut to shape
    fixed = S.mask('eye'); glow = S.mask('alienglow', 'lamp', 'lens'); K[glow] = 0; K[fixed] = 1
    K = np.where(S.sky, 1, K); a_, b_, c_ = S.seams(); near = np.clip((5.6 * (6 / np.maximum(S.z, .5)) ** .36) if fly else (5.0 * (3 / np.maximum(S.z, .5)) ** .36), 1.5, 8); near = nd.minimum_filter(np.where(S.sky, 99, near), int(5 * u) | 1); near = np.where(near > 90, 2, near); brush = 1 + .45 * S.noise(30, 9, octaves=2)
    lines = np.maximum.reduce([S.stroke(a_, near * brush), S.stroke(b_, near * .5 * brush) * (S.thin(b_) > .75), S.stroke(c_, near * .45) * (S.thin(c_) > .8)])
    # against black a thing gets a white edge instead
    dk = nd.uniform_filter(K.astype(np.float32), int(9 * u)); white = S.stroke(a_ & (S.z < 60), 2.0) * step(dk, .74, .80) * (~S.sky); K = np.maximum(K, lines * (1 - white)); K = K * (1 - white * .95)
    mx, my, mr = (.845, .235, .12) if fly else (.72, .22, .15); disc, d = S.moon(mx, my, mr); crat = step(S.noise(95, 77, octaves=3), .42, .46) * step((S.xx - mx * S.W) / (mr * S.H), -1.2, .9); K = np.where(S.sky, 1 - disc * (1 - crat * S.dots(45, 5.6, np.full(K.shape, .45))), K); K = K * (1 - S.stars(330, .8, 2.7, low=.65) * (d > 1.05))
    streak = S.sky * (d > 1.05) * step(S.noise(300, 15, octaves=2) + .9 * np.cos((S.way[..., 2] * 24 + 1.5 * S.noise(420, 16, octaves=2))), 1.15, 1.75); K = np.minimum(K, 1 - S.hatch(2, 7, streak * .40, 3.0, 18) * S.sky * (d > 1.05))
    # one ink: whatever belongs to the alien, or is lit by it
    blue = np.zeros_like(K); be = step(B + .04 * n, .50, .54) * (~S.sky); blue = np.maximum(blue, be); K = np.where((be > .5) & ~fixed & (tone > .12), np.minimum(K, np.maximum(lines, step(.33 - v * np.clip(B, 0, 1), 0, .01))), K); blue = np.maximum(blue, S.mask('alienglow', 'lens') * 1.0)
    halo = np.clip(1 - np.hypot((S.xx - S.spots[0 if fly else 1][0]), (S.yy - S.spots[0 if fly else 1][1]) * 1.6) / ((330 if fly else 470) * u), 0, 1); rays = S.sky * (d > 1.05) * step(np.cos(np.arctan2(S.yy - S.spots[0 if fly else 1][1], S.xx - S.spots[0 if fly else 1][0]) * 46 + 1.2 * S.noise(200, 33, octaves=2)), 1.05 - halo * 1.3, 1.12 - halo * 1.3) * (halo > .02); K = np.where(rays > .5, 0, K); blue = np.maximum(blue, rays)
    if fly:
        X = (S.xx - S.spots[1][0]) / np.maximum(1, (S.yy - S.spots[0][1] - 40 * u)); core = 1 - step(np.cos(X * 52), .80, .86) * (~S.mask('cow', 'cowdark')); blue = np.where(S.beam, core * np.where(S.mask('cow', 'cowdark'), .0, 1), blue); K = np.where(S.beam, np.maximum(lines * .999, np.where(S.mask('cow', 'cowdark'), K, K * (tone < .16) * 0)), K)
    K = np.where(S.dome, K * .85, K); sh = S.dome * step(S.dome_nc[..., 0] * -.6 + S.dome_nc[..., 1] * .7, .70, .74); K = np.maximum(K * (1 - sh), S.stroke(nd.binary_dilation(S.dome) ^ S.dome, 3)); K = np.where((nd.binary_dilation(S.dome, iterations=int(4 * u)) & ~nd.binary_dilation(S.dome, iterations=int(2 * u))) & S.sky, 0, K)
    red = np.zeros_like(K); sm = S.mask('shirt'); red[sm & ~S.check] = 1; K = np.where(sm, lines, K); K = S.wobble(K, 1.1, 60)
    P = Page(S); ink = '#111116'; pap = '#f6f2e6'
    hud(P, S, dict(font='Anton', ink=ink, paper=pap, blue='#1f86f0', red='#e2332a', edge=4, margin=40, size=.98, rough=2.0, strip=ink, stripink=pap, line=ink, empty='#f6f2e6', cells=14, fill=pap))
    if fly:
        P.sound('SKRREEEE', 'BowlbyOne', 132, (1300, 455), '#f6f2e6', ink, 8, turn=-10, grow=-.5, jump=10, second=('#f6f2e6', 5), squash=1.15); P.box('SEVEN MILES FROM TOWN.\nNOBODY HEARD THE COWS.', 'Anton', 27, (40, 122), ink, pap, 2, line=pap, rough=2, gap=1.3); P.burst((585, 372), 122, 11, pap, ink, 5, .72, flat=.62, seed=3); P.words('MOOO!', 'Anton', 44, (585, 370), ink, turn=5)
    else:
        P.sound('KLIK', 'BowlbyOne', 100, (390, 800), '#f6f2e6', ink, 7, turn=12, grow=.3, jump=8, second=('#f6f2e6', 4)); P.panel((1265, 352), (330, 78), pap, ink, 4, rough=9); P.tail([(1130, 372), (1035, 455), (1185, 388)], pap, pap, 0); P.words('SPECIMEN FOUND', 'Anton', 40, (1265, 352), '#1f86f0')
    c, al = P.arrays(); paper = hexed('f1ede0') * (1 + .016 * S.noise(3, 31, octaves=1) + .015 * S.noise(260, 32))[..., None]; bl = nd.shift(blue, [1.5 * u, -1.8 * u], order=0, mode='nearest'); out = mix(paper, paper * hexed('3f9bf5'), np.clip(bl, 0, 1)); out = mix(out, paper * hexed('e2332a'), nd.shift(red, [1.0 * u, 1.2 * u], order=0)); out = mix(out, hexed('111116') * (1 + .5 * S.noise(2.2, 50, octaves=1))[..., None], np.clip(K, 0, 1)); out = mix(out, c, al)
    m, e2 = 15 * u, 5 * u; edge = np.minimum.reduce([S.xx, S.yy, S.W - 1 - S.xx, S.H - 1 - S.yy]) + 1.6 * u * S.noise(90, 60); out = np.where((edge < m)[..., None], paper, np.where((edge < m + e2)[..., None], hexed('111116') + 0 * out, out)); return S.done(out)


# ---------------------------------------------------------------- 4. the painted cover: airbrush, chrome, no lines at all
def cover(S):
    u = S.u; fly = S.name == 'fly'
    col = dict(sky='000000', grass='2f7f78', soil='a8607a', tree='1d5a6a', red='d8243c', cream='ffe6d8', tin='9aa8d8', rust='d8704a', wood='b8704a', hay='ffbe4a', dark='2a2a48', steel='8a9ad0', hull='c8d4f4', hullshade='5a62a8', suit='3a3f7c', hide='a8f08a', skin='ff9a70', denim='4a6ae0', shirt='f0342c', cow='fff0ea', cowdark='3a2440', truck='1fa0c0', stone='a8a0c8', alienglow='2f9fff', lamp='fff2b0', lens='f0ffff', eye='05030c', seat='b02a90', corn='a8c04a', gunwood='c85a34')
    a, _ = table(S, col); a = a.copy(); a[S.check] = hexed('ffe6d8'); a = np.where((S.kind == 9)[..., None], a, np.stack([nd.gaussian_filter(a[..., i], 1.0 * u) for i in range(3)], -1)); L = S.light; soft = lambda q, s: nd.gaussian_filter(q, s * u); M, B, Wm, T = [np.clip(q, 0, 3) for q in (L['moon'], L['beam'], L['warm'], L.get('torch', 0 * S.z))]
    lin = a ** 2.0; up = np.clip(S.n[..., 2] * .5 + .5, 0, 1); amb = mix(hexed('3a0f6a'), hexed('1a2a9a'), up) * .55; light = amb + M[..., None] * hexed('5a8cff') * 1.15 + B[..., None] * hexed('2ab4ff') * 1.5 + Wm[..., None] * hexed('ff7a1a') * 1.5 + np.minimum(T, 1.1)[..., None] * hexed('ffe2b0') * .95
    img = lin * light * (.45 + .55 * np.clip(S.ao, 0, 1))[..., None]; nz = np.clip(S.nc[..., 2], 0, 1); fres = (1 - nz) ** 3; land = S.mask('grass', 'soil'); side = np.clip(S.nc[..., 0] * .8 + .35, 0, 1); own_ = np.where(S.z < 1.35, .22, 1.0)
    img = img + (fres * side * (~land) * (~S.sky) * np.clip(1.2 - S.z / 70, .25, 1) * own_)[..., None] * hexed('ff2a9a') * .95; img = img + (fres * (1 - side) * (~land) * (~S.sky) * np.clip(1.2 - S.z / 70, .2, 1) * own_)[..., None] * hexed('1ac8ff') * .55
    # chrome: a sky, a hard horizon and a desert, wherever it looks
    chrome = S.mask('hull', 'hullshade', 'steel') & (S.alien == 0); r = S.way - 2 * (S.way * S.n).sum(-1, keepdims=True) * S.n; e = r[..., 2] + .06 * np.sin(r[..., 0] * 9); c = mix(hexed('fff6e0'), hexed('4aa8ff'), smooth(e, .02, .35)); c = mix(c, hexed('140a4a'), smooth(e, .35, .95)); g = mix(hexed('2a0a3a'), hexed('ff4a8a'), smooth(-e, .05, .55)); g = mix(g, hexed('4a9aff'), smooth(-e, .50, .95)); c = np.where((e > 0)[..., None], c, g) ** 1.6
    k = np.where(S.mask('hullshade'), .55, .92) * np.where(S.mask('steel'), .5, 1); img = np.where(chrome[..., None], mix(img, c * (.35 + .75 * np.clip(S.ao, 0, 1))[..., None] + B[..., None] * hexed('2ab4ff') * .8, k), img)
    eye = S.mask('eye'); h = S.nc[..., 0] * -.5 + S.nc[..., 1] * .75; img = np.where(eye[..., None], hexed('05030c') + (smooth(h, .55, .80))[..., None] * hexed('b8e8ff') * .9 + (fres)[..., None] * hexed('6a2aff') * .8, img)
    hide = S.mask('hide', 'skin', 'suit'); spec = np.clip((S.nc @ np.array([-.35, .55, .76], np.float32)), 0, 1) ** 26; img = img + (spec * hide * (.15 + np.clip(T + M, 0, 1)))[..., None] * .55
    z = np.maximum(S.z - 12, 0); haze = (1 - np.exp(-z / 55)) * (~S.sky); hz = hexed('8a1f8f') ** 1.5 * .75; img = mix(img, hz, haze * .80)
    # the sky
    el = S.way[..., 2]; sky = mix(hexed('ff7a5a') ** 1.7, hexed('c0248f') ** 1.7, smooth(el, -.03, .10)); sky = mix(sky, hexed('4a1a9a') ** 1.7, smooth(el, .06, .27)); sky = mix(sky, hexed('0a0a38') ** 1.5, smooth(el, .20, .58)); q1, q2 = S.noise(420, 61, octaves=6, rough=.6), S.noise(300, 62, octaves=6, rough=.6); cloud = smooth(q1 + .3 * q2, .05, 1.3)
    sky = sky + (cloud * smooth(el, .05, .3))[..., None] * mix(hexed('ff2aa0'), hexed('1a9aff'), smooth(q2, -.7, .7)) * .42
    mx, my, mr = (.815, .235, .20) if fly else (.755, .27, .25); disc, d = S.moon(mx, my, mr); X, Y = (S.xx - mx * S.W) / (mr * S.H), (S.yy - my * S.H) / (mr * S.H); Z = np.sqrt(np.clip(1 - X * X - Y * Y, 0, 1)); lam = np.clip(-.62 * X - .45 * Y + .64 * Z, 0, 1); tex = .82 + .16 * S.noise(120, 81, octaves=5) + .10 * S.noise(34, 82, octaves=3); mc = (lam ** .9 * tex)[..., None] * mix(hexed('ffb070'), hexed('fff0d0'), lam) * 1.05 + ((1 - Z) ** 3 * np.clip(.6 * X + .5 * Y + .3, 0, 1))[..., None] * hexed('ff2aa0') * .6
    st = S.stars(900, .45, 2.0, low=.7); sky = sky + (st * (d > 1.0) * smooth(el, .04, .25))[..., None] * .95; sky = sky + (np.exp(-np.maximum(d - 1, 0) * 4.0) * (d >= 1))[..., None] * hexed('ff7ab0') * .30; sky = mix(sky, mc + .02, disc); img = np.where(S.sky[..., None], sky, img)
    if fly:
        X = (S.xx - S.spots[1][0]) / np.maximum(1, (S.yy - S.spots[0][1] - 40 * u)); fall = np.clip(1.15 - (S.yy - S.spots[0][1]) / (.78 * S.H), .28, 1); bm = nd.gaussian_filter(S.beam.astype(np.float32), 3 * u); core = np.exp(-(X / .10) ** 2); rays = .8 + .2 * np.cos(X * 70 + .6 * S.noise(300, 90, octaves=2)); inside = S.mask('cow', 'cowdark') * .55; img = img + (bm * fall * (.32 + .75 * core) * rays * (1 - inside))[..., None] * hexed('1aa4ff') ** 1.1 * 1.15 + (bm * core ** 3 * fall ** 2 * (1 - inside))[..., None] * .35
    dm = S.dome_nc; f = (1 - np.clip(dm[..., 2], 0, 1)) ** 2.2; hl = smooth(dm[..., 0] * -.6 + dm[..., 1] * .7, .70, .86); img = np.where(S.dome[..., None], img * .75 + hexed('0a2a4a') * .35 + f[..., None] * mix(hexed('ff4ab0'), hexed('4ad8ff'), smooth(dm[..., 0], -.5, .5)) * .8 + hl[..., None] * .85, img)
    glow = S.mask('alienglow', 'lamp', 'lens'); src = np.where(glow[..., None], a ** 1.5 * np.where(S.mask('lamp'), 1.0, 1.5)[..., None], 0) * (S.z < 60)[..., None]; img = np.where(glow[..., None], np.maximum(img, a ** 1.3 * 1.2), img)
    def bloom(q, s): k2 = max(1, int(u * 2)); sm = q[::k2, ::k2]; sm = np.stack([nd.gaussian_filter(sm[..., i], s * u / k2) for i in range(3)], -1); return np.stack([S.big(sm[..., i]) for i in range(3)], -1)
    img = img + bloom(src, 6) * 1.1 + bloom(src, 24) * 1.0; hot = np.clip(img - .9, 0, 1.2); img = img + bloom(hot, 10) * .30 + bloom(hot, 46) * .30; img = np.maximum(img, 0)
    # star flares, the way an airbrush does them
    rs = np.random.RandomState(8); pts = [(rs.rand() * S.W, rs.rand() * S.H * .34, .5 + rs.rand()) for _ in range(13)] + ([(S.spots[0][0] + s * .105 * S.W, S.spots[0][1] - .005 * S.H + .02 * S.H, 1.7) for s in (-1, 1)] if fly else [])
    for X0, Y0, s in pts:
        xi, yi = int(np.clip(X0, 0, S.W - 1)), int(np.clip(Y0, 0, S.H - 1))
        if s < 1.6 and (not S.sky[yi, xi] or d[yi, xi] < 1.1): continue
        R = int(70 * s * u); y0, y1, x0, x1 = max(0, yi - R), min(S.H, yi + R), max(0, xi - R), min(S.W, xi + R); dx, dy = np.abs(S.xx[y0:y1, x0:x1] - X0) / (s * u), np.abs(S.yy[y0:y1, x0:x1] - Y0) / (s * u); fl = np.exp(-dx / 12 - dy / 1.0) + np.exp(-dy / 12 - dx / 1.0) + .9 * np.exp(-(dx ** 2 + dy ** 2) / 26) + .16 * np.exp(-np.hypot(dx, dy) / 12); img[y0:y1, x0:x1] += fl[..., None] * hexed('e8f4ff')
    img = 1 - np.exp(-img * 1.75); img = np.clip(img, 0, 1) ** (1 / 1.75); g = img.mean(-1, keepdims=True); img = np.clip(g + (img - g) * 1.18, 0, 1); img = img * img * (3 - 2 * img) * .45 + img * .55
    rs = np.random.RandomState(6); spray = nd.gaussian_filter(rs.randn(S.H, S.W).astype(np.float32), .75 * u); spray /= spray.std(); img = img + (spray * .024 * (.6 + .8 * (1 - np.abs(img.mean(-1) * 2 - 1))))[..., None]
    P = Page(S); ink = '#12082a'; pap = '#fff2dc'
    hud(P, S, dict(font='Audiowide', ink='#fff2dc', paper='#2a0f5a', news='#2a0f5a', blue='#1f8fff', red='#f0342c', edge=2.5, margin=36, size=.80, strip='#2a0f5a', stripink='#fff2dc', line='#ff5ab4', empty='#12082a', cells=14, fill='#ffbe4a', drop=(0, 0, ink)))
    if fly: P.sound('VWOOOOM', 'FasterOne', 128, (1300, 420), '#fff2dc', '#ff2a9a', 5, turn=6, grow=.35, drop=(8, 9, ink), second=(ink, 4), tight=.98)
    else: P.sound('SPECIMEN!', 'FasterOne', 84, (1330, 330), '#e8fff0', '#1f8fff', 4, turn=-5, grow=.1, drop=(6, 7, ink), second=(ink, 3), tight=.98)
    c, al = P.arrays(); base = P.im; gl = nd.gaussian_filter(al, 9 * u); img = img * (1 - .35 * gl[..., None]); img = mix(img, c, al)
    # a copy that has been read: rubbed edges, a fold
    edge = np.minimum.reduce([S.xx, S.yy, S.W - 1 - S.xx, S.H - 1 - S.yy]) / u; rub = step(S.noise(26, 91, octaves=5, rough=.75) + .55 - edge / 7, .25, .7); img = mix(img, hexed('e9dcc4'), rub * .85); corner = np.minimum.reduce([np.hypot(S.xx - p * S.W, S.yy - q * S.H) for p in (0, 1) for q in (0, 1)]) / u; img = mix(img, hexed('e9dcc4'), step(S.noise(22, 92, octaves=4) * 9 + 26 - corner, 0, 3) * .9)
    return S.done(img)

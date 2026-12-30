"""Three looks for Heist's HUD, each over the same four moments. looks.page(look, moment, link) gives (fonts, css, html) for 1920 x 1080;
link turns 'cut.jpg' or 'loot-3.png' into an address."""
from parts import *


def at(x, y, w=None, h=None, css='', inner='', cls=''):
    size = (f'width:{w}px;' if w is not None else '') + (f'height:{h}px;' if h is not None else '')
    return f'<div class="{cls}" style="position:absolute;left:{x}px;top:{y}px;{size}{css}">{inner}</div>'


def mid(x, y, inner, css='', cls=''):
    """Centred on x."""
    return f'<div style="position:absolute;left:{x - 700}px;top:{y}px;width:1400px;display:flex;justify-content:center"><div class="{cls}" style="{css}">{inner}</div></div>'


def ring(done, r, w, c, back, hand=False):
    n = 2 * math.pi * r
    s = 2 * (r + w)
    body = f'<circle cx="{s / 2}" cy="{s / 2}" r="{r}" fill="none" stroke="{back}" stroke-width="{w}"/><circle cx="{s / 2}" cy="{s / 2}" r="{r}" fill="none" stroke="{c}" stroke-width="{w}" stroke-dasharray="{n * done:.0f} {n:.0f}" transform="rotate(-90 {s / 2} {s / 2})"/>'
    return at(960 - s / 2, 540 - s / 2, s, s, '', f'<svg viewBox="0 0 {s} {s}" width="{s}" height="{s}" aria-hidden="true">{body}</svg>')


def dot(c='#fff'):
    return at(956, 536, 8, 8, f'border-radius:50%;background:{c};box-shadow:0 0 0 2px rgba(0,0,0,.35)')


def shade(m, k):
    """The view under it all: what the game does to the picture."""
    out = ''
    if k == 'run':  # boots behind and to the right
        out += at(0, 0, 1920, 1080, 'background:radial-gradient(ellipse at 50% 45%,transparent 52%,rgba(150,0,0,.5) 100%)')
        out += at(700, 280, 520, 520, '', '<svg viewBox="0 0 520 520" width="520" height="520" role="img" aria-label="The guard is close, behind you to the right"><path d="M430 390A215 215 0 0 1 300 471" fill="none" stroke="#ff3b2e" stroke-width="20" stroke-linecap="round" stroke-opacity=".9"/></svg>')
    else:
        out += at(0, 0, 1920, 1080, 'background:radial-gradient(ellipse at 50% 45%,transparent 60%,rgba(0,0,0,.5) 100%)')
    return out


def scene(k, link, css=''):
    grey = 'filter:grayscale(.85) contrast(1.05) brightness(1.05);' if k == 'screens' else ''
    return f'<img src="{link(k + ".jpg")}" alt="" style="position:absolute;inset:0;width:1920px;height:1080px;{grey}{css}">'


def corners(x, y, w, h, c, a=34, t=5):
    return at(x, y, w, h, '', f'<svg viewBox="0 0 {w} {h}" width="{w}" height="{h}" aria-hidden="true" style="overflow:visible"><path d="M0 {a}V0H{a}M{w - a} 0H{w}V{a}M{w} {h - a}V{h}H{w - a}M{a} {h}H0V{h - a}" fill="none" stroke="{c}" stroke-width="{t}"/></svg>')


INTRUDER = (893, 436, 158, 190)
ALARM = (706, 500)

# ================================================================ 1: the museum's own labels and signs

LABELS_FONTS = 'family=Familjen+Grotesk:wght@500;600;700&family=Newsreader:ital,wght@1,500'
LABELS_CSS = '''
.L{font-family:"Familjen Grotesk",sans-serif;font-weight:600;color:#171717;line-height:1.12}
.L .card{background:#fbfaf6;box-shadow:0 3px 0 #cfccc2,0 10px 24px rgba(0,0,0,.35)}
.L i{font-family:Newsreader,serif;font-weight:500;color:#4d4b46}
.L .on{color:#fff;text-shadow:0 2px 6px rgba(0,0,0,.75)}
.L .key{display:inline-block;border:2px solid #171717;border-radius:6px;padding:1px 9px 2px;font-size:20px}
'''


def labels(k, link):
    m, T = MOMENTS[k], MOMENTS[k]['thief']
    red, green, ink = '#e23a1f', '#0b8a4a', '#171717'
    me = RED if T else BLUE
    h = [scene(k, link), shade(m, k)]
    role, job = JOB[k]
    h.append(at(40, 34, 600, None, '', f'<div style="font-size:46px;font-weight:700">{role}</div><div style="font-size:26px;margin-top:4px">{job}</div>', 'on'))
    late = k == 'run'
    h.append(mid(960, 0, f'<div style="font-size:58px;font-weight:700;line-height:1;font-variant-numeric:tabular-nums">{m["clock"]}</div><i style="font-size:22px;{"color:#fff" if late else ""}">until the police</i>', f'padding:20px 34px 14px;text-align:center;{"background:" + red + ";color:#fff;box-shadow:0 10px 24px rgba(0,0,0,.35)" if late else ""}', 'card'))
    # The leaflet.
    room = {'cut': 'Jewel room', 'run': 'Lobby', 'hunt': 'Great hall', 'screens': 'Lobby'}[k]
    h.append(at(40, 676, 400, 364, 'padding:16px 18px;box-sizing:border-box', f'<div style="display:flex;align-items:center;gap:10px;font-size:23px;margin-bottom:10px"><span style="width:16px;height:16px;border-radius:50%;background:{me}"></span>You are here: {room.lower() if room != "Egypt" else room}</div><div style="height:279px">{plan(m, ink, "#d9d5ca", "#c08a12", me, red, green, "#5b6b7a", "#f1eee5", 5, gone="#a9a498")}</div>', 'card'))
    # The collection.
    cards = ''
    for i in SHOW:
        if i in m['gone']:
            cards += f'<div class="card" style="width:128px;height:160px;box-sizing:border-box;padding:14px 10px 8px;display:flex;flex-direction:column;justify-content:space-between;background:#f6c9bd;box-shadow:0 3px 0 #d79d8d,0 10px 24px rgba(0,0,0,.35)"><i style="font-size:20px;line-height:1.1;color:#5c1a0d">Temporarily removed</i><span style="font-size:19px;color:#5c1a0d">{NAMES[i]}</span></div>'
        else:
            cards += f'<div class="card" style="width:128px;height:160px;box-sizing:border-box;padding:8px 10px;display:flex;flex-direction:column;justify-content:space-between"><img src="{link(f"loot-{i}.png")}" alt="" style="width:92px;height:92px;align-self:center"><span style="font-size:19px;line-height:1.05">{NAMES[i]}</span></div>'
    h.append(at(468, 880, 830, 160, 'display:flex;gap:8px', cards))
    w = worth(m)
    h.append(at(468, 802, None, None, 'display:flex;align-items:baseline;gap:12px;padding:8px 20px 10px', f'<span style="font-size:50px;font-weight:700;line-height:1">${w}M</span><span style="font-size:26px">{"of $4M" if w < 4 else "is enough"}{"" if T else " stolen"}</span>', 'card'))
    # What they can do, as the signs by the door.
    s = ''
    for n, name, key, ready, left in TOOLS[k]:
        off = ready < 1
        bar = f'<svg viewBox="0 0 100 100" width="100" height="100" style="position:absolute;left:0;top:0" aria-hidden="true"><circle cx="50" cy="50" r="45" fill="none" stroke="{red}" stroke-width="9" {"" if ready == 0 else f"stroke-dasharray={chr(34)}{282.7 * (1 - ready):.0f} 283{chr(34)} transform={chr(34)}rotate(-90 50 50){chr(34)}"}/>{f"<path d={chr(34)}M18 18L82 82{chr(34)} stroke={chr(34)}{red}{chr(34)} stroke-width={chr(34)}9{chr(34)}/>" if ready == 0 else ""}</svg>' if off else ''
        num = f'<span style="position:absolute;right:-6px;top:-6px;min-width:34px;height:34px;line-height:34px;border-radius:17px;background:{ink};color:#fff;font-size:22px;text-align:center">{left}</span>' if left else ''
        s += f'<div style="width:112px;text-align:center"><div style="position:relative;width:100px;height:100px;margin:0 auto;border-radius:50%;background:#fbfaf6;box-shadow:0 6px 18px rgba(0,0,0,.4);display:flex;align-items:center;justify-content:center">{icon(n, 58, "#8f8b80" if off else ink, 3.8)}{bar}{num}</div><div class="on" style="font-size:22px;margin-top:9px;white-space:nowrap">{name}</div><div class="on" style="font-size:19px;opacity:.85;white-space:nowrap">{key}</div></div>'
    h.append(at(1402, 876, 480, None, 'display:flex;gap:10px', s))
    if T:
        f = FLASHES[k]
        h.append(at(1452, 806, 418, None, 'display:flex;justify-content:flex-end;align-items:center;gap:12px;font-size:23px', f'<span>{f} flashbang{"s" if f > 1 else ""} left</span>' + icon('flash', 38, '#fff', 4) * f, 'on'))
    if k == 'cut':
        h += [ring(.62, 48, 9, '#fff', 'rgba(255,255,255,.28)'), dot()]
        h.append(mid(960, 622, f'<div style="font-size:32px;font-weight:700">Crown</div><i style="display:block;font-size:24px;margin:0 0 9px">Worth $1M</i><div style="font-size:21px">Hold <span class="key">Click</span> to cut</div>', 'padding:14px 22px 16px', 'card'))
        h.append(mid(960, 146, f'{icon("eye", 44, red, 4)}<div><div style="font-size:26px">A camera is looking</div><div style="width:270px;height:10px;background:#ddd9ce;margin-top:7px"><div style="width:58%;height:10px;background:{red}"></div></div></div>', 'padding:12px 24px 14px;display:flex;align-items:center;gap:16px', 'card'))
    if k == 'run':
        h.append(dot())
        h.append(mid(960, 140, '<div style="font-size:76px;font-weight:700;line-height:1">The museum is closing</div><div style="font-size:32px;margin-top:8px">Please leave by the nearest green exit</div>', 'text-align:center', 'on'))
        def way(name, far, arrow=''):
            l, r = ('<span style="font-size:36px;line-height:1">&larr;</span>' if arrow == 'l' else ''), ('<span style="font-size:36px;line-height:1">&rarr;</span>' if arrow == 'r' else '')
            return f'{l}{icon("exit", 46, "#fff", 4.2)}<div><div style="font-size:25px;white-space:nowrap">{name}</div><div style="font-size:22px;font-weight:500">{far} m</div></div>{r}'
        g = f'background:{green};color:#fff;padding:10px 18px;display:flex;align-items:center;gap:14px;box-shadow:0 8px 20px rgba(0,0,0,.4)'
        h.append(mid(966, 318, way('Front doors', 7), g))
        h.append(at(40, 470, None, None, g, way('East fire exit', 22, 'l')))
        h.append(f'<div style="position:absolute;right:40px;top:470px;{g}">{way("Loading dock", 24, "r")}</div>')
    if k == 'hunt':
        h.append(dot())
        h.append(at(918, 538, 22, 4, 'background:#fff;opacity:.8') + at(980, 538, 22, 4, 'background:#fff;opacity:.8'))
        h.append(mid(960, 146, '<div style="font-size:42px;font-weight:700;line-height:1">Glass alarm in the great hall</div><i style="display:block;font-size:28px;margin-top:8px;color:#fff">Please do not touch</i>', f'background:{red};color:#fff;padding:18px 34px 20px;text-align:center;box-shadow:0 10px 24px rgba(0,0,0,.35)'))
        h.append(at(ALARM[0] - 60, ALARM[1] - 112, 120, None, 'text-align:center', f'<div style="width:64px;height:64px;line-height:62px;margin:0 auto;border-radius:50%;background:{red};border:4px solid #fff;color:#fff;font-size:44px;font-weight:700">!</div><div class="on" style="font-size:24px;margin-top:6px">9 m</div>'))
    if k == 'screens':
        h.append(mid(960, 146, f'<div style="font-size:32px;font-weight:700">Camera 4</div><div style="font-size:26px">Jewel room</div><span style="width:14px;height:14px;border-radius:50%;background:{red};margin-left:8px"></span><div style="font-size:22px">Live</div>', 'padding:12px 26px 14px;display:flex;align-items:center;gap:14px', 'card'))
        x, y, a, b = INTRUDER
        h.append(corners(x, y, a, b, '#ff5a3d', 36, 6))
        h.append(at(x + a + 22, y + 24, None, None, 'padding:12px 20px 14px;white-space:nowrap', f'<div style="font-size:28px;font-weight:700;color:{red}">Intruder</div><i style="font-size:23px">Not part of the collection</i>', 'card'))
        h.append(mid(960, 716, '<span class="key">Click</span> Next camera &emsp; <span class="key">R</span> Drop the grilles round this room', 'padding:12px 22px 14px;font-size:22px', 'card'))
    return ''.join(h)


# ================================================================ 2: the plan of the job, taped up and scribbled on

PLAN_FONTS = 'family=Caveat+Brush&family=Architects+Daughter'
PLAN_CSS = '''
.P{font-family:"Architects Daughter",cursive;color:#1c2333;line-height:1.12}
.P b{font-family:"Caveat Brush",cursive;font-weight:400}
.P .tape{background:linear-gradient(100deg,rgba(235,222,176,.96),rgba(222,206,154,.96));box-shadow:0 5px 12px rgba(0,0,0,.35);clip-path:polygon(0 0,1% 18%,0 34%,1% 52%,0 70%,1% 86%,0 100%,100% 100%,99% 84%,100% 66%,99% 48%,100% 30%,99% 14%,100% 0)}
.P .paper{box-shadow:0 10px 26px rgba(0,0,0,.45)}
.P .pen{color:#ff4636;text-shadow:0 0 3px #fff,0 0 3px #fff,0 0 10px rgba(255,255,255,.6)}
'''


def taped(k, link):
    m, T = MOMENTS[k], MOMENTS[k]['thief']
    red, green, ink = '#f03826', '#17a558', '#1c2333'
    me = RED if T else BLUE
    h = [scene(k, link), shade(m, k)]
    role, job = JOB[k]
    h.append(at(30, 30, None, None, 'padding:12px 38px 14px 30px;transform:rotate(-1.6deg);transform-origin:0 0', f'<b style="font-size:50px;line-height:1">{role}</b><div style="font-size:25px;margin-top:2px">{job}</div>', 'tape'))
    # The plan: the thief has a blueprint, the guard the one off the office wall.
    if T:
        grid = 'background:#1f57a8 repeating-linear-gradient(0deg,rgba(255,255,255,.1) 0 1px,transparent 1px 22px)'
        p = plan(m, '#eaf3ff', 'rgba(234,243,255,.34)', '#ffd84a', me, '#ff5a45', '#4fe08d', '#9fd0ff', 'none', 4, True, gone='#ff5a45')
        note = '#fff'
    else:
        grid = 'background:#f4f1e6 repeating-linear-gradient(0deg,rgba(60,90,140,.13) 0 1px,transparent 1px 22px)'
        p = plan(m, '#27406e', 'rgba(39,64,110,.25)', '#c98a00', me, red, green, '#4a78b5', 'none', 4, True, gone=red)
        note = '#27406e'
    late = k == 'run'
    h.append(at(36, 640, 470, 404, f'{grid};padding:18px 20px;box-sizing:border-box;transform:rotate(-2.2deg)', f'<div style="display:flex;justify-content:space-between;align-items:center;color:{note};height:52px"><span style="font-size:25px">{"Meridian Museum" if T else "Night watch"}</span><b style="font-size:62px;line-height:1;color:{("#ffd84a" if not late else "#ff6a55") if T else note}">{m["clock"]}</b></div><div style="height:316px">{p}</div>', 'paper'))
    h.append(at(200, 612, 130, 38, 'transform:rotate(-4deg)', '', 'tape'))
    # Snapshots of what's on show.
    s = ''
    for j, i in enumerate(SHOW):
        tilt, up = (-3, 2, -1.5, 3, -2.5, 1.5)[j], (6, 0, 9, 3, 0, 8)[j]
        gone = i in m['gone']
        cross = f'<svg viewBox="0 0 120 120" width="116" height="116" style="position:absolute;left:9px;top:8px" aria-hidden="true"><path d="M10 16C40 42 76 78 110 108M108 12C80 46 44 76 12 110" fill="none" stroke="{red}" stroke-width="10" stroke-linecap="round"/></svg>' if gone else ''
        s += f'<div class="paper" style="position:relative;width:134px;height:170px;margin-top:{up}px;box-sizing:border-box;background:#fdfcf8;padding:9px;transform:rotate({tilt}deg)"><div style="height:106px;background:#39465c;display:flex;align-items:center;justify-content:center"><img src="{link(f"loot-{i}.png")}" alt="" style="width:100px;height:100px;{"filter:grayscale(1) opacity(.5)" if gone else ""}"></div>{cross}<b style="display:block;font-size:21px;line-height:.95;text-align:center;margin-top:6px;{"color:" + red if gone else ""}">{("Got it!" if T else "Gone!") if gone else NAMES[i]}</b></div>'
    h.append(at(540, 868, 846, 190, 'display:flex;gap:6px', s))
    w = worth(m)
    h.append(at(546, 798, None, None, 'padding:6px 30px 8px 22px;transform:rotate(-1deg)', f'<b style="font-size:44px;line-height:1">${w}M {"out of $4M" if w < 4 else "is enough. Go!"}</b>', 'tape'))
    # What they can do.
    s = ''
    for j, (n, name, key, ready, left) in enumerate(TOOLS[k]):
        off = ready < 1
        scrub = f'<svg viewBox="0 0 110 110" width="96" height="78" preserveAspectRatio="none" style="position:absolute;left:7px;top:9px" aria-hidden="true"><path d="M10 30L98 20L14 48L100 42L10 68L98 64L16 90L94 84" fill="none" stroke="{red}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round" {"" if ready == 0 else f"pathLength={chr(34)}100{chr(34)} stroke-dasharray={chr(34)}{100 - ready * 100:.0f} 101{chr(34)}"}/></svg>' if off else ''
        num = f'<b style="position:absolute;right:7px;top:50px;font-size:32px;text-shadow:0 0 4px #fff,0 0 4px #fff;color:{red}">&times;{left}</b>' if left else ''
        s += f'<div style="position:relative;width:110px;height:154px;background:{"#fff3a0" if not T else "#fdfcf8"};transform:rotate({(1.5, -2, 2.5, -1)[j]}deg);text-align:center;padding-top:16px;box-sizing:border-box" class="paper"><div style="display:flex;justify-content:center">{icon(n, 64, "#a9a89e" if off else ink, 3.6)}</div>{scrub}{num}<b style="display:block;font-size:25px;line-height:1;margin-top:6px;white-space:nowrap">{name}</b><div style="font-size:18px;margin-top:3px;white-space:nowrap">{key}</div></div>'
    h.append(at(1422, 884, 470, None, 'display:flex;gap:10px', s))
    if T:
        f = FLASHES[k]
        h.append(f'<div class="tape" style="position:absolute;right:34px;top:806px;padding:7px 24px 8px;display:flex;align-items:center;gap:10px;transform:rotate(1.2deg)"><b style="font-size:29px">{f} flashbang{"s" if f > 1 else ""}</b>{icon("flash", 34, ink, 4) * f}</div>')
    big = 'font-size:96px;line-height:.95;white-space:nowrap'
    if k == 'cut':
        n = 420
        h.append(at(880, 460, 160, 160, '', f'<svg viewBox="-80 -80 160 160" width="160" height="160" role="img" aria-label="Glass 62% cut"><path d="{rough(0, 0, 54)}" fill="none" stroke="rgba(255,255,255,.35)" stroke-width="4" stroke-dasharray="5 9"/><path d="{rough(0, 0, 54)}" pathLength="100" stroke-dasharray="62 101" fill="none" stroke="{red}" stroke-width="10" stroke-linecap="round"/></svg>') + dot())
        h.append(mid(960, 632, '<b style="font-size:38px;line-height:1">Crown, $1M</b><div style="font-size:23px;margin-top:4px">Hold click to cut</div>', 'padding:12px 40px 14px;text-align:center;transform:rotate(-1deg)', 'tape'))
        h.append(mid(960, 60, f'<div style="position:relative;width:104px;height:64px">{icon("eye", 104, ink, 3)}</div><div><b style="font-size:38px;line-height:1">Camera&#39;s looking!</b><div style="width:250px;height:16px;margin-top:8px;border:3px solid {ink};border-radius:9px"><div style="width:58%;height:16px;background:{red};border-radius:6px"></div></div></div>', 'background:#fdfcf8;padding:16px 34px 18px 24px;display:flex;align-items:center;gap:18px;transform:rotate(1deg)', 'paper'))
    if k == 'run':
        h.append(dot())
        h.append(mid(960, 56, f'<b class="pen" style="{big};font-size:128px">Lockdown! Get out!</b>', 'transform:rotate(-2deg)'))
        def way(name, far, turned, w=230):
            return f'<svg viewBox="0 0 90 60" width="96" height="64" style="transform:rotate({turned}deg);flex:none" aria-hidden="true"><path d="M8 32C28 24 48 26 78 30M56 10L80 30L58 50" fill="none" stroke="#0c6e38" stroke-width="10" stroke-linecap="round" stroke-linejoin="round"/></svg><div><b style="font-size:33px;line-height:1;white-space:nowrap">{name}</b><div style="font-size:24px">{far} m</div></div>'
        t = 'padding:10px 30px 12px 22px;display:flex;align-items:center;gap:14px'
        h.append(at(790, 410, 350, 270, '', f'<svg viewBox="0 0 350 270" width="350" height="270" aria-hidden="true"><path d="{rough(175, 148, 112)}" fill="none" stroke="#35d67f" stroke-width="10" stroke-linecap="round"/></svg>'))
        h.append(mid(968, 318, way('Front doors', 7, 90), t + ';transform:rotate(-1deg)', 'tape'))
        h.append(at(28, 450, None, None, t + ';transform:rotate(2deg)', way('East fire exit', 22, 180), 'tape'))
        h.append(f'<div class="tape" style="position:absolute;right:28px;top:450px;{t};transform:rotate(-2deg)">{way("Loading dock", 24, 0)}</div>')
    if k == 'hunt':
        h.append(dot())
        h.append(at(918, 538, 22, 4, 'background:#fff;opacity:.8') + at(980, 538, 22, 4, 'background:#fff;opacity:.8'))
        h.append(mid(960, 40, f'<b style="font-size:62px;line-height:1;color:{red}">Glass alarm!</b><div style="font-size:31px;margin-top:6px">In the great hall</div>', 'background:#ffe96b;padding:26px 44px 30px;text-align:center;transform:rotate(-1.5deg)', 'paper'))
        h.append(at(ALARM[0] - 100, ALARM[1] - 100, 200, 210, '', f'<svg viewBox="-100 -100 200 200" width="200" height="200" style="position:absolute;left:0;top:0" role="img" aria-label="The alarm, 9 metres away"><path d="{rough(0, 0, 62)}" fill="none" stroke="{red}" stroke-width="10" stroke-linecap="round"/></svg>') + at(ALARM[0] - 48, ALARM[1] - 118, None, None, 'padding:4px 24px 6px;transform:rotate(-3deg)', '<b style="font-size:38px;line-height:1">9 m</b>', 'tape'))
    if k == 'screens':
        # A snapshot of what the camera sees.
        h.insert(2, at(0, 0, 1920, 1080, 'box-sizing:border-box;border:26px solid #fdfcf8;box-shadow:inset 0 0 40px rgba(0,0,0,.6)'))
        h.append(mid(960, 0, '<b style="font-size:46px;line-height:1">Camera 4, jewel room</b>', 'background:#fdfcf8;padding:24px 46px 14px'))
        x, y, a, b = INTRUDER
        h.append(at(x - 60, y - 40, a + 120, b + 80, '', f'<svg viewBox="0 0 {a + 120} {b + 80}" width="{a + 120}" height="{b + 80}" style="overflow:visible" aria-hidden="true"><path d="{rough((a + 120) / 2, (b + 80) / 2, 118)}" fill="none" stroke="{red}" stroke-width="11" stroke-linecap="round"/></svg>'))
        h.append(at(x + a + 74, y - 14, None, None, 'transform:rotate(-4deg)', '<b class="pen" style="font-size:66px;line-height:1;white-space:nowrap">That&#39;s them!</b>'))
        h.append(mid(960, 712, '<b style="font-size:30px">Click</b> next camera &emsp; <b style="font-size:30px">R</b> drop the grilles here', 'padding:9px 36px 11px;font-size:24px', 'tape'))
    return ''.join(h)


# ================================================================ 3: the alarm panel from the guard's office

PANEL_FONTS = 'family=Barlow+Condensed:wght@500;600;700'
PANEL_CSS = '''
.C{font-family:"Barlow Condensed",sans-serif;font-weight:600;color:#f3ecd8;line-height:1.1}
.C .steel{background:linear-gradient(180deg,#7d9087 0,#61736b 7%,#53645d 60%,#435149 100%);box-shadow:inset 0 2px 0 rgba(255,255,255,.35),inset 0 -3px 0 rgba(0,0,0,.35),0 -8px 30px rgba(0,0,0,.45)}
.C .well{background:#141a18;box-shadow:inset 0 5px 12px #000,0 1px 0 rgba(255,255,255,.3)}
.C .plate{background:linear-gradient(180deg,#f0e7cd,#dccfa9);color:#22251f;box-shadow:0 6px 16px rgba(0,0,0,.45),inset 0 1px 0 #fff}
.C .lit{text-align:center;display:flex;align-items:center;justify-content:center}
'''
SEGS = {'0': 'abcdef', '1': 'bc', '2': 'abged', '3': 'abgcd', '4': 'fgbc', '5': 'afgcd', '6': 'afgedc', '7': 'abc', '8': 'abcdefg', '9': 'abcdfg'}
BARS = {'a': 'M10 5H46L38 14H18Z', 'b': 'M50 9V46L45 50L41 45V18Z', 'c': 'M50 91V54L45 50L41 55V82Z', 'd': 'M10 95H46L38 86H18Z', 'e': 'M6 91V54L11 50L15 55V82Z', 'f': 'M6 9V46L11 50L15 45V18Z', 'g': 'M15 50L20 45H36L41 50L36 55H20Z'}


def digits(text, high, on, off):
    x, s = 0, ''
    for ch in text:
        if ch == ':':
            s += f'<g transform="translate({x} 0)" fill="{on}"><circle cx="10" cy="33" r="5.5"/><circle cx="10" cy="67" r="5.5"/></g>'; x += 20
        else:
            s += f'<g transform="translate({x} 0)">' + ''.join(f'<path d="{d}" fill="{on if b in SEGS[ch] else off}"/>' for b, d in BARS.items()) + '</g>'; x += 60
    return f'<svg viewBox="0 0 {x} 100" height="{high}" width="{x * high / 100:.0f}" role="img" aria-label="{text}" style="display:block">{s}</svg>'


def lit(w, h, text, c, on, size=24):
    """A window with a bulb behind it."""
    hue = {'red': ('#ff5136', '#ffb39c', '#2c0500'), 'amber': ('#ffb52e', '#ffe9a8', '#2f1c00'), 'green': ('#35d67f', '#c4ffdc', '#00280f'), 'white': ('#e9dfc3', '#fffbec', '#22251f')}[c]
    look = f'background:radial-gradient(circle at 50% 42%,{hue[1]} 0,{hue[0]} 78%);color:{hue[2]};box-shadow:0 0 22px {hue[0]},inset 0 0 0 2px rgba(255,255,255,.35)' if on else 'background:#39443f;color:#c3cbbf;box-shadow:inset 0 2px 5px rgba(0,0,0,.5),inset 0 0 0 1px rgba(255,255,255,.1)'
    return f'<div class="lit" style="width:{w}px;height:{h}px;box-sizing:border-box;font-size:{size}px;{look}">{text}</div>'


def screw(x, y):
    return at(x, y, 18, 18, 'border-radius:50%;background:linear-gradient(135deg,#dfe4dc,#77817a);box-shadow:0 1px 2px rgba(0,0,0,.6)', f'<div style="position:absolute;left:3px;top:8px;width:12px;height:2px;background:#39423d;transform:rotate({(x * 7 + y) % 180}deg)"></div>')


def panel(k, link):
    m, T = MOMENTS[k], MOMENTS[k]['thief']
    me = RED if T else BLUE
    late = k == 'run'
    h = [scene(k, link), shade(m, k)]
    role, job = JOB[k]
    h.append(at(40, 34, None, None, 'padding:10px 24px 12px;border-radius:5px', f'<div style="font-size:42px;font-weight:700;line-height:1">{role}</div><div style="font-size:26px;font-weight:500;margin-top:3px">{job}</div>', 'plate'))
    top = 872
    h.append(at(0, top, 1920, 208, '', '', 'steel'))
    # The map stands up out of the panel.
    h.append(at(28, 744, 426, 336, 'border-radius:12px 12px 0 0', '', 'steel'))
    rooms = {i: '#26322e' for i in range(9)}
    here = {'cut': 5, 'run': 1, 'hunt': 7, 'screens': 5}[k]
    rooms[here] = '#8f2417' if k == 'hunt' else '#4d6158'
    if late:
        rooms = {i: '#54231c' for i in range(9)}
    p = plan(m, '#efe6cc', 'rgba(239,230,204,.28)', '#ffc648', me, '#ff5136', '#35d67f', '#a8c4d6', '#141a18', 5, rooms=rooms, gone='#8a938c')
    h.append(at(46, 762, 390, 300, 'padding:10px;box-sizing:border-box;border-radius:5px', p, 'well'))
    for x, y in ((31, 747), (433, 747), (1890, 880), (1890, 1052)):
        h.append(screw(x, y))
    # The clock.
    h.append(at(478, 896, 236, 106, 'display:flex;align-items:center;justify-content:center;border-radius:5px', digits(m['clock'], 78, '#ff4a2e', '#33110c'), 'well'))
    h.append(at(478, 1012, 236, None, 'text-align:center;font-size:24px', 'Until the police'))
    # What the building has noticed.
    lamps = {'cut': {'Camera': 'amber'}, 'run': {'Grilles': 'red', 'Doors': 'red', 'Camera': 'red', 'Glass': 'red', 'Lasers': 'red', 'Power': 'white'}, 'hunt': {'Glass': 'red', 'Power': 'white'}, 'screens': {'Camera': 'red', 'Power': 'white'}}[k]
    lamps.setdefault('Power', 'white')
    s = ''.join(lit(118, 62, n, lamps.get(n, 'red'), n in lamps, 27) for n in ('Camera', 'Glass', 'Lasers', 'Doors', 'Grilles', 'Power'))
    h.append(at(742, 896, 370, None, 'display:grid;grid-template-columns:repeat(3,118px);gap:8px', s))
    h.append(at(742, 1034, 370, None, 'text-align:center;font-size:24px', 'Alarms'))
    # The money: a bulb for each million.
    w = worth(m)
    s = ''.join(lit(56, 56, f'${i + 1}M', ('green' if w >= 4 else 'amber') if T else 'red', i < w, 25) for i in range(4))
    h.append(at(1140, 896, 250, None, 'display:flex;gap:8px', s))
    h.append(at(1140, 958, 248, None, 'text-align:center;font-size:24px', 'Taken' if T else 'Stolen'))
    if T:
        f = FLASHES[k]
        h.append(at(1140, 1000, 248, None, 'display:flex;justify-content:center;align-items:center;gap:10px;font-size:24px', ''.join(f'<span style="width:30px;height:30px;border-radius:50%;{"background:radial-gradient(circle,#fff 30%,#e9dfc3);box-shadow:0 0 16px #fff6d8" if i < f else "background:#39443f"}"></span>' for i in range(2)) + '<span>Flashbangs</span>'))
    else:
        h.append(at(1140, 1000, 248, None, 'text-align:center;font-size:24px;color:#dfe5d8', f'{6 - len(m["gone"])} still on show'))
    # Push buttons.
    s = ''
    for n, name, key, ready, left in TOOLS[k]:
        up = ready == 1
        pressed = k == 'screens' and n == 'cameras'
        face = '#ffcf5a' if pressed else '#efe5c8'
        fill = f'linear-gradient(0deg,{face} {ready * 100:.0f}%,#3b4641 {ready * 100:.0f}%)' if not up else f'radial-gradient(circle at 50% 40%,#fffdf2 0,{face} 80%)'
        num = f'<span style="position:absolute;right:5px;top:2px;font-size:27px;font-weight:700;color:#22251f">{left}</span>' if left else ''
        s += f'<div style="width:112px;text-align:center"><div style="padding:6px;background:#1a211e;border-radius:9px;box-shadow:0 1px 0 rgba(255,255,255,.3)"><div style="position:relative;height:94px;border-radius:5px;background:{fill};display:flex;align-items:center;justify-content:center;box-shadow:inset 0 -5px 0 rgba(0,0,0,.18){",0 0 18px rgba(255,233,170,.55)" if up else ""}">{icon(n, 62, "#22251f" if up else ("#8f988f" if ready == 0 else "#6b6a55"), 3.8)}{num}</div></div><div style="font-size:26px;margin-top:6px;line-height:1;white-space:nowrap">{name}</div><div style="font-size:21px;font-weight:500;margin-top:2px;color:#e4e8dc;white-space:nowrap">{key}</div></div>'
    h.append(at(1414, 892, 470, None, 'display:flex;gap:8px', s))
    if k == 'cut':
        h += [ring(.62, 50, 9, '#ffb52e', 'rgba(20,26,24,.65)'), dot()]
        h.append(mid(960, 626, 'Cutting the crown, $1M', 'padding:8px 24px 10px;font-size:29px;border-radius:5px', 'plate'))
        # A needle that creeps to the red.
        h.append(mid(960, 0, f'<svg viewBox="0 0 330 150" width="330" height="150" role="img" aria-label="A camera has nearly made you out"><rect width="330" height="150" rx="8" fill="#f0e7cd"/><path d="M45 128A132 132 0 0 1 228 26" fill="none" stroke="#22251f" stroke-width="5"/><path d="M228 26A132 132 0 0 1 285 128" fill="none" stroke="#e23a1f" stroke-width="13"/><path d="M165 140L196 32" stroke="#e23a1f" stroke-width="6" stroke-linecap="round"/><circle cx="165" cy="138" r="13" fill="#22251f"/></svg><div style="font-size:27px;text-align:center;margin-top:8px">A camera is looking</div>', 'padding:14px 20px 12px;border-radius:0 0 14px 14px', 'steel'))
    if late:
        h.append(dot())
        h.append(mid(960, 0, lit(720, 108, 'Lockdown', 'red', True, 88) + '<div style="font-size:32px;text-align:center;margin-top:10px">Get out through a green exit</div>', 'padding:18px 22px 14px;border-radius:0 0 14px 14px', 'steel'))
        def way(name, far, a=''):
            t = f'{"&larr; " if a == "l" else ""}Exit{" &rarr;" if a == "r" else ""}'
            return lit(170, 66, t, 'green', True, 46) + f'<div style="font-size:25px;text-align:center;margin-top:8px;white-space:nowrap">{name}, {far} m</div>'
        st = 'padding:10px 12px;border-radius:8px'
        h.append(mid(966, 306, way('Front doors', 7), st, 'steel'))
        h.append(at(34, 440, 194, None, st + ';box-sizing:border-box', way('East fire exit', 22, 'l'), 'steel'))
        h.append(at(1692, 440, 194, None, st + ';box-sizing:border-box', way('Loading dock', 24, 'r'), 'steel'))
    if k == 'hunt':
        h.append(dot())
        h.append(at(918, 538, 22, 4, 'background:#fff;opacity:.8') + at(980, 538, 22, 4, 'background:#fff;opacity:.8'))
        h.append(mid(960, 0, lit(520, 84, 'Glass alarm', 'red', True, 62) + '<div style="font-size:32px;text-align:center;margin-top:10px">Great hall</div>', 'padding:16px 20px 12px;border-radius:0 0 14px 14px', 'steel'))
        h.append(at(ALARM[0] - 46, ALARM[1] - 124, 92, None, 'padding:8px;box-sizing:border-box;border-radius:8px', lit(76, 64, '!', 'red', True, 58) + '<div style="font-size:25px;text-align:center;margin-top:5px">9 m</div>', 'steel'))
    if k == 'screens':
        h.insert(2, at(0, 0, 1920, 872, 'background:repeating-linear-gradient(0deg,rgba(0,0,0,.2) 0 2px,transparent 2px 6px)'))
        h.append(mid(960, 0, f'<div style="display:flex;gap:8px">{"".join(lit(62, 62, str(i + 1), "amber", i == 3, 36) for i in range(7))}</div><div style="font-size:30px;text-align:center;margin-top:9px">Camera 4, jewel room</div>', 'padding:14px 18px 12px;border-radius:0 0 14px 14px', 'steel'))
        x, y, a, b = INTRUDER
        h.append(corners(x, y, a, b, '#ff5136', 36, 6))
        h.append(at(x - 6, y + b + 14, 170, None, '', lit(170, 46, 'Intruder', 'red', True, 32)))
        h.append(mid(960, 800, 'Click: next camera &emsp; R: drop the grilles round this room', 'padding:7px 24px 9px;font-size:26px;border-radius:5px', 'plate'))
    return ''.join(h)


LOOKS = {'labels': ('L', LABELS_FONTS, LABELS_CSS, labels, 'Museum labels'), 'plan': ('P', PLAN_FONTS, PLAN_CSS, taped, 'The plan'), 'panel': ('C', PANEL_FONTS, PANEL_CSS, panel, 'Alarm panel')}


def page(look, k, link):
    cls, fonts, css, make, _ = LOOKS[look]
    return f'https://fonts.googleapis.com/css2?{fonts}&display=swap', css, f'<div class="{cls}" style="position:relative;width:1920px;height:1080px;overflow:hidden;background:#0b0d12">{make(k, link)}</div>'

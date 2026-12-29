"""One model on its own, printed the way the game prints it: to look at while making it.

    python3 stand.py alien                    work/alien.png: from the front, the side and behind
    python3 stand.py farmer hands crate       several; hands are farmer_hands, what isn't in people.py or ship.py is one of things.py's

FROM="20 5 2.6" is the yaw, how far up, and how many metres off; AT=1 what height it's looked at; RED=1 for the other player's colours.
"""
from yard import *
import re
import inks, press
from PIL import Image


def arrays(p):
    """A Piece as the game would get it."""
    out = []
    for o in p.objects(parent=False)[1]:
        me = o.data; inks.ink(me); me.calc_loop_triangles(); n = len(me.loops)
        def take(src, what, size, kind='f4'): a = np.zeros(n * size, kind); src.foreach_get(what, a); return a.reshape(n, size)
        co = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('co', co); w = np.array(o.matrix_world); co = co.reshape(-1, 3) @ w[:3, :3].T + w[:3, 3]
        v = np.concatenate([co[take(me.loops, 'vertex_index', 1, 'i4')[:, 0]] * [-.01, .01, .01], take(me.corner_normals, 'vector', 3) * [-1, 1, 1], *(take(me.uv_layers[k].data, 'uv', 2) for k in ('UVMap', 'Kind')), take(me.color_attributes['Col'].data, 'color_srgb', 4), np.zeros((n, 4))], 1)
        t = np.empty(len(me.loop_triangles) * 3, 'i4'); me.loop_triangles.foreach_get('loops', t); out.append((v.astype('f4'), t.reshape(-1, 3)[:, ::-1].astype('u4')))
        bpy.data.objects.remove(o)
    return out


def scene():
    """The light of some moment in the game, kept for next time."""
    f = os.path.join(press.WORK, 'stand.txt')
    if not os.path.exists(f):
        press.run(['35.2=alien']); text = open(f'{press.SHOTS}/35.2=alien.txt').read(); open(f, 'w').write(text)
        sky = re.search(r'draw (\S+) TakenSky .*', text); open(f[:-3] + 'mesh', 'wb').write(open(f'{press.SHOTS}/{sky.group(1)}.mesh', 'rb').read())
    return [l for l in open(f).read().splitlines() if l.split(' ')[0] in ('camera', 'globals', 'texture', 'light', 'blit')]


def picture(machine, p, size=(700, 900), yaw=25, up=8, far=3.0, at=1.0, fov=36, team=(0.05, 0.36, 1.0)):
    base_ = scene(); a, b = math.radians(yaw), math.radians(up); eye = np.array([math.sin(a) * math.cos(b) * far, at + math.sin(b) * far, math.cos(a) * math.cos(b) * far]); f = np.array([0, at, 0]) - eye; f /= np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    line = lambda *q: ','.join(f'{x:.6g}' for x in q); lines = ['camera ' + line(0, 0, 1, 1, fov, 0.06, 420, *eye, *r, *u, *f)]
    moon = np.array([math.sin(a - 0.9) * 0.8, 0.62, math.cos(a - 0.9) * 0.8]); moon /= np.linalg.norm(moon); z = -moon; x = np.cross([0, 1, 0], z); x /= np.linalg.norm(x); y = np.cross(z, x)
    for l in base_[1:]:
        q = l.split(' ')
        if q[0] == 'globals': l = re.sub(r'_TakenMoon=[^;]*', '_TakenMoon=' + line(*moon, 35.0), re.sub(r'_TakenLampLook=[^;]*', '_TakenLampLook=' + line(*[0] * 48), re.sub(r'_TakenShip=[^;]*', '_TakenShip=0,60,0,0', re.sub(r'_TakenEyes=[^;]*', '_TakenEyes=1,0,0,0', l))))
        if q[0] == 'light':
            if q[1] != 'Directional': continue
            l = 'light Directional ' + ','.join(q[2].split(',')[:10] + [line(*x, *y, *z)])
        if q[0] == 'texture': l = ' '.join(q[:4]) + ' ' + press.base64.b64encode(bytes([0, 0, 0, 255]) * (int(q[2]) * int(q[3]))).decode()
        if q[0] == 'blit': break
        lines.append(l)
    whole = '100,0,0,0,0,0,100,0,0,-100,0,0'; look = f'_Tint=1,1,1,0;_Team={line(*team, 1)};_More=0,0,0,0'
    for i, (v, t) in enumerate(p):
        word = f'stand{i}'; machine.meshes[word] = machine.ctx.buffer(v.tobytes()), machine.ctx.buffer(t.tobytes()), v, t; lines.append(f'draw {word} TakenSolid 2000 1 1 {whole} {look} -')
    ground = np.zeros((4, 18), 'f4'); ground[:, :3] = [(-.09, -.09, 0), (.09, -.09, 0), (.09, .09, 0), (-.09, .09, 0)]; ground[:, 5] = 1; ground[:, 8] = 11; ground[:, 10:12] = 0.8; ground[:, 13] = 1
    machine.meshes['standground'] = machine.ctx.buffer(ground.tobytes()), machine.ctx.buffer(np.array([0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2], 'u4').tobytes()), ground, None; lines.append(f'draw standground TakenSolid 2000 1 1 {whole} {look} -')
    d = open(os.path.join(press.WORK, 'stand.mesh'), 'rb').read(); n, m = np.frombuffer(d, '<i4', 2); machine.meshes['standsky'] = machine.ctx.buffer(d[8:8 + n * 72]), machine.ctx.buffer(d[8 + n * 72:8 + n * 72 + m * 4]), None, None
    lines.append(f'draw standsky TakenSky 1000 0 0 {whole} - -')
    for l in base_:
        q = l.split(' ')
        if q[0] == 'blit': k = size[1] / 1080; q[2] = f't:{size[0]}:{size[1]}:R8' if q[2] != 'null' else 'null'; q[5] = re.sub(r'_Unit=[^;]*', '_Unit=' + line(k, 1 / k, size[0] / k, size[1] / k), re.sub(r'_Mood=[^;]*', '_Mood=0,0,0,0', re.sub(r'_Edge=[^;]*', '_Edge=0,0,0,0', q[5]))); q[6:] = [x for x in ['_TakenInk=t' if q[2] == 'null' else '']]; lines.append(' '.join(q))
    out = machine.view(*size, lines)[2]
    for k in list(machine.buffers):
        if k[0].startswith('stand'): machine.buffers.pop(k).release()
    return Image.fromarray(out)


def model(name):
    import people, ship, things
    if name in ('alien', 'farmer'): return people.standing(name), 1.12, 4.2
    if name in ('hands', 'alien_hands'):
        q = Piece('h'); h = people.farmer_hands() if name == 'hands' else people.alien_hands()
        for i, k in enumerate(('Open', 'Grip', 'Fist')): q.merge(ship._only(h, 'Hand' + k), Matrix.Translation(G(-0.22 + 0.22 * i, 0.3, 0)))
        return q, 0.3, 0.9
    if name == 'cow': return people.whole(people.cow()), 0.9, 5.0
    if name == 'ship': return ship.shown(ship.ship()), 2.0, 13.0
    p = things.one(name); return p, 0.7, 4.2


if __name__ == '__main__':
    machine = press.Press(False); E = os.environ.get; far = E('FROM')
    for name in sys.argv[1:]:
        kit.clear(); p, at, off = model(name); a = arrays(p); yaw, up, off = [float(x) for x in far.split()] if far else (25, 8, off); print(name, sum(len(t) for _, t in a), 'triangles', flush=True)
        ims = [picture(machine, a, yaw=yaw + k, up=up, far=off, at=float(E('AT', at)), team=(1.0, 0.09, 0.06) if E('RED') else (0.05, 0.36, 1.0)) for k in (0, 75, 180)]
        whole = Image.new('RGB', (sum(i.width for i in ims), ims[0].height)); x = 0
        for i in ims: whole.paste(i, (x, 0)); x += i.width
        whole.save(os.path.join(press.WORK, name + '.png'))

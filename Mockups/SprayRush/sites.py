"""The same black light over the four new maps, each with its own neon, sky and things in the distance."""
from looks import *
from maps import *

MUTED = {RIB: '#5c6c9c', RIB2: '#7a5c8c', RIB3: '#4c807c', CAR: '#4c4a6c', RAIL: '#3a3450', BULB: '#26223c', CLOTH: '#b0a2d4', CLOTH2: '#30264e', BELT: '#262338', PIPE: '#5a6684', VENT: '#242036', CLOCKFACE: '#2a2640', TUBE: '#2c2944'}


class Site(Blacklight):
    STONE = {**Blacklight.STONE, **MUTED}
    SKY, MOON = ('#1a1036', '#3a1d6e', '#4b2480', '#2a1a5e', '#131238', '#0a0a22'), (40, 24)
    GLOW, LAMPS, FOG, PLANFOV = '#ffb84a', (), .006, 20

    def moon(self): return self.MOON

    def more(self, block, side, kind, var, c, e, h):
        def lay(k, colour, shine=0.0):
            nonlocal c, e; k = np.asarray(k, np.float32); c = mix(c, rgb(colour), k); e = e * (1 - k) + shine * k
        box = lambda x0, y0, x1, y1: ((XX > x0) & (XX < x1) & (UP > y0) & (UP < y1)).astype(np.float32); spot = lambda x, y, r: 1 - smooth(r * .85, r, np.hypot(XX - x, UP - y))
        if block in (RIB, RIB2, RIB3):
            r = np.clip(np.sin(XX * 10 * math.pi) * 2, -1, 1) if side else np.clip(np.sin(UP * 6 * math.pi) * 2, -1, 1); c = c * (1 + r * .16)[..., None]; h = h + r * .4
        if block == CAR and side: lay(box(.10, .14, .90, .84), '#15122a'); lay(box(.14, .20, .86, .78), self.LIT[0], .20 if var != 2 else .03); lay(box(.485, .2, .515, .78), '#15122a')
        if block == RAIL and kind == 'top': lay(((UP * 3) % 1 < .4).astype(np.float32), '#241f36'); lay(box(.40, -1, .60, 2), '#8f96c0', .03)
        if block == BULB: [lay(spot(x, y, .12), self.GLOW, .7) for x, y in ((.28, .28), (.72, .28), (.28, .72), (.72, .72))]
        if block == BELT: k = (np.abs(XX - .5) * .8 + UP * 2) % 1 < .16; lay(k, self.EDGE, .10)
        if block == PIPE: k = np.minimum(XX, 1 - XX) < .07; c = np.where(k[..., None], c * .55, c * (1.25 - 1.3 * np.abs(UP - .5))[..., None]); h = h - np.abs(UP - .5)
        if block == VENT and kind == 'top': d = np.hypot(XX - .5, UP - .5); lay(smooth(.46, .40, d), self.GLOW, .9)
        if block == TUBE: lay(spot(.5, .5, .20), self.EDGE, .8)
        if block == CLOCKFACE and side: d = np.hypot(XX - .5, UP - .5); lay(smooth(.46, .44, d), '#fff0c8', .55); lay(np.maximum(box(.47, .5, .53, .86), box(.5, .47, .76, .53)), '#191430')
        return c, e, h

    # ------------------------------------------------------------ round about
    def net(self):
        """What catches you: lime straps, and a rope round the edge."""
        lo, hi, z = -12, SIZE + 12, 1.0; m = simple('strap', '#c8ff2a', .6, 0, 0, .07 if self.wide else .16); vs, ps = [], []
        def strip(a, b, w):
            d = (V(b) - V(a)).normalized(); s = V((-d.y, d.x, 0)) * w; i = len(vs); vs.extend([V(a) - s, V(b) - s, V(b) + s, V(a) + s]); ps.append((i, i + 1, i + 2, i + 3))
        n = (hi - lo) * 2; gap = 1 / .62
        for k in range(1, int(n / gap)):
            q, u = k * gap, hi - lo; p = lambda t: lo + min(max(t, 0), u)
            strip((p(q), p(q - u), z), (p(q - u), p(q), z), .045); strip((p(u - q), p(q - u), z), (p(2 * u - q), p(q), z), .045)
        for a, b in (((lo, lo, z), (hi, lo, z)), ((hi, lo, z), (hi, hi, z)), ((hi, hi, z), (lo, hi, z)), ((lo, hi, z), (lo, lo, z))): strip(a, b, .16)
        me = bpy.data.meshes.new('net'); me.from_pydata(vs, [], ps); me.materials.append(m); link(bpy.data.objects.new('net', me))

    def tower(self, x, y, w, d, h, r, lit, dark, n=None):
        cube((w, d, h), dark, Matrix.Translation((x, y, h / 2 - 1)), 0); out = V((21 - x, 21 - y, 0))
        for _ in range(int(h * .7) if n is None else n):
            ax = 0 if r.random() < abs(out.x) / (abs(out.x) + abs(out.y)) else 1; half = (w / 2, d / 2); p = V((x, y, r.uniform(1, h - 2))); p[ax] += math.copysign(half[ax] + .03, out[ax]); p[1 - ax] += r.uniform(-half[1 - ax] + .6, half[1 - ax] - .6); s = V((.8, .8, .5)); s[ax] = .04; cube(tuple(s), r.choice(lit), Matrix.Translation(p), 0)

    def ring(self, n, near, far, seed=4):
        r = random.Random(seed)
        for i in range(n): a, d = (i + r.uniform(-.35, .35)) * 2 * math.pi / n, r.uniform(near, far); yield r, 21 + math.cos(a) * d, 21 + math.sin(a) * d

    def ground(self): cube((3000, 3000, 1), simple('mist', self.FLOOR, 1, 0, 0), Matrix.Translation((21, 21, -.9)), 0)
    def far(self, dark, lit): pass
    def also(self): pass
    def air(self):
        m = simple('puff', self.FLOOR, 1, 0, 0); r = random.Random(4)
        for i in range(60): a, d = i * 2.399963, 45 + 170 * math.sqrt((i + .5) / 60); s = r.uniform(4, 8) + d * .16; ball((s, s * r.uniform(.7, 1), 1 + d * .02), m, Matrix.Translation((21 + math.cos(a) * d, 21 + math.sin(a) * d, -.7)), 32)

    def world(self, city, eye):
        sky(tuple(zip((-1, -.03, .03, .12, .35, 1), self.SKY)), .8 if self.wide else .7); az, el = map(math.radians, self.MOON); sun((-math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), -math.sin(el) - .45), 1.7 if self.wide else .7, (.60, .66, 1), .6)
        self.ground(); self.air(); self.net(); dark, lit = simple('far', self.DARK, 1), [simple(f'lit{i}', c, 1, 0, 0, .9) for i, c in enumerate((self.LIT[0], self.EDGE, '#ff9a5c'))]; self.far(dark, lit); self.also()
        for x, y, z in self.LAMPS:
            for a, b in ((x, y), (SIZE - x, SIZE - y)): lamp((a, b, z), self.POWER * (2.2 if self.wide else 1), lin(self.LIT[0]), .5)
        if not self.wide: lamp(tuple(eye @ V((-.55, -.1, .45))), 3.2, (.55, .45, 1), .25)


class Yardlook(Site):
    EDGE, LIT, GLOW, DARK, FLOOR, HAZE = '#ff9d1e', ('#ffc46a', '#a8641e'), '#ffb02a', '#1b1838', '#6a68b8', (.040, .026, .11)
    SKY, MOON, POWER = ('#141236', '#2c2468', '#4a2f7c', '#231c58', '#101236', '#080a20'), (118, 22), 24
    LAMPS = ((21, 12, 9.4), (9, 10, 5), (15.5, 22, 5), (4, 33, 10), (21, 3, 3))
    def far(self, dark, lit):
        for r, x, y in self.ring(30, 75, 160): self.tower(x, y, r.uniform(8, 16), r.uniform(8, 16), r.uniform(12, 46), r, lit, dark)


class Dockslook(Site):
    EDGE, LIT, GLOW, DARK, FLOOR, HAZE = '#19ffb0', ('#8affd8', '#1f8a70'), '#8affd8', '#0d2434', '#0a1c2c', (.010, .050, .075)
    SKY, MOON, POWER = ('#06141e', '#0e3f50', '#12586a', '#0c2f48', '#081a34', '#050c1e'), (62, 20), 26
    LAMPS = ((9, 5, 9), (30, 5, 15), (21, 13, 4), (14, 18.5, 11), (31, 20, 16), (39, 6, 11), (24, 12.5, 8.5))
    def ground(self):
        m, t, b = material('water'); b.inputs['Base Color'].default_value = (.004, .014, .022, 1); b.inputs['Roughness'].default_value = .12; n = t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = .9; n.inputs['Detail'].default_value = 3; g = t.nodes.new('ShaderNodeNewGeometry'); t.links.new(g.outputs['Position'], n.inputs['Vector']); p = t.nodes.new('ShaderNodeBump'); p.inputs['Strength'].default_value = .5; p.inputs['Distance'].default_value = .25; t.links.new(n.outputs[0], p.inputs['Height']); t.links.new(p.outputs[0], b.inputs['Normal'])
        cube((3000, 3000, 1), m, Matrix.Translation((21, 21, -.6)), 0)
    def air(self): pass
    def far(self, dark, lit):
        for i, (r, x, y) in enumerate(self.ring(20, 80, 150)):
            if i % 5 == 2:  # another crane
                q = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.atan2(21 - y, 21 - x), 4, 'Z')
                for a in (-6, 6):
                    for b in (-5, 5): cube((1.4, 1.4, 34), dark, q @ Matrix.Translation((a, b, 16)), 0)
                cube((54, 3, 2.4), dark, q @ Matrix.Translation((12, 0, 34)), 0); cube((2, 2, 16), dark, q @ Matrix.Translation((0, 0, 42)), 0); cube((40, 1, 1), dark, q @ Matrix.Translation((18, 0, 42)) @ Matrix.Rotation(math.radians(20), 4, 'Y'), 0); ball(.7, lit[0], q @ Matrix.Translation((0, 0, 50.5)), 10); ball(.7, lit[1], q @ Matrix.Translation((38.5, 0, 35.8)), 10)
            else: self.tower(x, y, r.uniform(14, 30), r.uniform(10, 20), r.uniform(5, 14), r, lit, dark, 12)


class Funfairlook(Site):
    EDGE, LIT, GLOW, DARK, FLOOR, HAZE = '#ff4fe0', ('#ffd84a', '#a0701c'), '#ffd84a', '#24103c', '#8a4ab0', (.075, .018, .11)
    SKY, MOON, POWER = ('#200c38', '#5a1a72', '#7a2488', '#3a1462', '#180e3a', '#0a0820'), (150, 26), 26
    LAMPS = ((6, 6, 11), (33, 5, 9), (21, 11, 9.5), (14, 21, 9.5), (33, 5, 21), (12, 10, 4))
    def far(self, dark, lit):
        for i, (r, x, y) in enumerate(self.ring(26, 80, 160)): s = r.uniform(18, 40); ball((s, s, s * r.uniform(.25, .5)), dark, Matrix.Translation((x * 1.1, y * 1.1, -2)), 32) if i % 2 else self.tower(x, y, r.uniform(6, 10), r.uniform(6, 10), r.uniform(6, 16), r, lit, dark, 8)
        for k in range(3):  # searchlights
            m = simple(f'beam{k}', self.EDGE, 1, 0, 0, .10); a = 1.1 + k * 2.1; p = V((21 + 95 * math.cos(a), 21 + 95 * math.sin(a), 0)); limb(p, p + V((14 * math.sin(k * 5 + 1), 14 * math.cos(k * 3), 90)), .5, 3, m)


class Factorylook(Site):
    EDGE, LIT, GLOW, DARK, FLOOR, HAZE = '#8cff3a', ('#d4ff8a', '#5c8a2a'), '#d8ffb0', '#122420', '#4a7a60', (.022, .055, .036)
    SKY, MOON, POWER = ('#0c1c18', '#1f4a38', '#2f6444', '#16382f', '#0c1c28', '#070c18'), (75, 24), 26
    LAMPS = ((9, 3, 11), (34, 9, 11), (21, 16, 13.5), (15, 14, 4), (6, 22, 5), (24, 7, 4), (38, 7, 17))
    def far(self, dark, lit):
        for i, (r, x, y) in enumerate(self.ring(28, 75, 150)):
            if i % 3 == 0:
                h = r.uniform(34, 60); lathe([(3.4, -1), (2.2, h)], dark, Matrix.Translation((x, y, 0)), 20); ball(.8, lit[2], Matrix.Translation((x, y, h + .6)), 10); m = simple('smoke', '#2c5444', 1, 0, 0)
                for k in range(7): s = 2.6 + k * 1.3; ball((s * 1.3, s, s), m, Matrix.Translation((x + k * 4.4 + r.uniform(-1, 1), y + k * 1.2, h + 2.5 + k * 1.7)), 20)
            else: self.tower(x, y, r.uniform(12, 26), r.uniform(10, 20), r.uniform(8, 20), r, lit, dark, 14)
    def light(self, path, scale, samples):
        c, _ = super().light(path, scale, samples)  # how far off things are is asked again without the steam, or the air gets grainy
        for o in bpy.data.objects:
            if o.type == 'MESH' and o.data.materials and o.data.materials[0].name == 'steam': o.hide_render = True
        return c, super().light(path, scale, 1)[1]
    def also(self):
        """What comes out of the flues."""
        m, t, b = material('steam'); e = lin(self.GLOW); b.inputs['Base Color'].default_value = (*e, 1); b.inputs['Emission Color'].default_value = (*e, 1); b.inputs['Emission Strength'].default_value = .5; b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Specular IOR Level'].default_value = 0; f, q = t.nodes.new('ShaderNodeLayerWeight'), t.nodes.new('ShaderNodeMapRange'); q.interpolation_type = 'SMOOTHSTEP'; q.inputs['From Min'].default_value = .95; q.inputs['From Max'].default_value = 0; q.inputs['To Max'].default_value = .13; t.links.new(f.outputs['Facing'], q.inputs['Value']); t.links.new(q.outputs[0], b.inputs['Alpha']); bpy.context.scene.cycles.transparent_max_bounces = 40; b.inputs['Roughness'].default_value = 1; r = random.Random(2)
        for x, y, z, n in ((31.5, 4.5, 10, 8), (33.5, 9.5, 10, 8), (38.5, 4.5, 24, 5)):
            for a, c in ((x, y), (SIZE - x, SIZE - y)):
                for k in range(n): s = .55 + k * .13; ball((s, s, s * 1.1), m, Matrix.Translation((a + r.uniform(-.2, .2), c + r.uniform(-.2, .2), z + .3 + k * 1.0)), 20)


LOOKS = dict(yard=Yardlook, docks=Dockslook, funfair=Funfairlook, factory=Factorylook)

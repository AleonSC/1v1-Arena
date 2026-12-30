// Three looks for Broadside's HUD, five moments each. SVG in a view of 1600 x 900. The spots of the other ship and of the rungs are those scene.py prints.
const n = a => a.map(v => Math.round(v * 10) / 10).join(' ');
const T = (x, y, s, size, c, o = {}) => `<text x="${x}" y="${y}" font-family="${o.f}" font-size="${size}" fill="${c}" text-anchor="${o.a || 'start'}" ${o.ls ? `letter-spacing="${o.ls}"` : ''} ${o.t ? `transform="${o.t}"` : ''} ${o.x || ''}>${s}</text>`;
const R = (x, y, w, h, c, r = 0, e = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${c}" ${e}/>`;
const P = (pts, c, e = '') => `<polygon points="${n(pts)}" fill="${c}" ${e}/>`;
const O = (x, y, r, c, e = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" ${e}/>`;
const D = (d, c, e = '') => `<path d="${d}" fill="${c}" ${e}/>`;
const L = (d, c, w, e = '') => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${e}/>`;
const G = (t, s, e = '') => `<g transform="${t}" ${e}>${s}</g>`;
const many = (k, f) => Array.from({ length: k }, (_, i) => f(i)).join('');
const on = (cx, cy, r, deg) => [cx + r * Math.sin(deg * Math.PI / 180), cy - r * Math.cos(deg * Math.PI / 180)];
const arc = (cx, cy, r, a, b) => { const p = on(cx, cy, r, a), q = on(cx, cy, r, b); return `M${n(p)} A${r} ${r} 0 ${Math.abs(b - a) > 180 ? 1 : 0} ${b > a ? 1 : 0} ${n(q)}`; };
let ids = 0; const clip = (shape, s) => { const id = 'c' + ids++; return `<clipPath id="${id}">${shape}</clipPath><g clip-path="url(#${id})">${s}</g>`; };
const dice = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const wave = (x0, x1, y, h, len, bottom) => { let d = `M${x0} ${y}`; for (let x = x0; x < x1; x += len) d += ` q${len / 4} ${-h} ${len / 2} 0 t${len / 2} 0`; return bottom === undefined ? d : d + ` L${x1 + len} ${bottom} L${x0} ${bottom}Z`; };
const mix = (a, b, t) => a + (b - a) * t;

const RED = '#ff5c52', BLUE = '#479eff';
const RUNGS = { gun: { 20: 486, 40: 514, 60: 551, 80: 591, 100: 632 }, load: { 40: 472, 60: 509, 80: 549 } };
const few = [{ z: 1.0, y: -.35, s: 1 }], some = [{ z: 1.0, y: -.35, s: 1 }, { z: -2.6, y: .55, s: 1 }], lots = [...some, { z: 4.4, y: -.1, s: 1.3 }, { z: -5.1, y: .1, s: 1 }, { z: .1, y: .7, s: .9 }];
const MOMENTS = {
    wheel: { clock: '2:14', me: { flood: .22, holes: few }, foe: { flood: .31, holes: some }, rudder: .45, sail: .7, want: 1, knots: 11, guns: [1, 1, 1, 0], post: 'wheel', dist: 40, at: [645, 262], keys: [['A', 'D', 'Steer'], ['W', 'S', 'Sail'], ['E', 'Left guns'], ['Space', 'Let go']] },
    gun: { clock: '1:36', me: { flood: .34, holes: some, lasts: 88 }, foe: { flood: .48, holes: some }, rudder: 0, sail: .5, want: .5, knots: 8, guns: [1, 1, 1, 0], post: 2, dist: 44, mark: 521, keys: [['mouse', 'Fire'], ['E', 'Wheel'], ['Space', 'Let go']] },
    load: { clock: '1:35', me: { flood: .35, holes: some, lasts: 86 }, foe: { flood: .49, holes: lots.slice(0, 3) }, rudder: 0, sail: .5, want: .5, knots: 8, guns: [1, 1, .62, 0], post: 2, dist: 44, mark: 480, load: .62, news: ['Hit below the waterline', 1], keys: [['mouse', 'Spam to load faster'], ['E', 'Wheel'], ['Space', 'Let go']] },
    bail: { clock: '0:27', me: { flood: .60, holes: lots, lasts: 14 }, foe: { flood: .71, holes: lots }, rudder: -.3, sail: .5, want: .5, knots: 5, guns: [0, 1, 0, 1], post: 'deck', dist: 51, at: [1195, 262], dip: .7, squall: true, news: ['Holed on the right', 0], keys: [['mouse', 'Let go to throw'], ['E', 'Right guns']] },
    end: { over: true, big: 'Sunk them', why: 'They went down with their ship', me: { flood: .68, holes: lots }, foe: { flood: 1, holes: lots } },
};
const helmSays = r => r === 0 ? 'Straight' : r < 0 ? 'Turning left' : 'Turning right';

// The strip with the score is the arena's own, the same in every game: it stays.
const strip = () => R(541, 15, 518, 53, '#15121f') + R(541, 15, 518, 53, 'none', 0, 'stroke="#0a0810" stroke-width="4"') + T(556, 52, 'YOU', 30, '#ff8078', { f: 'Jersey' }) + T(690, 53, '1', 26, '#fff', { f: 'Press', a: 'end' }) + T(700, 52, '/ 3', 27, '#8f8aa8', { f: 'Jersey' })
    + T(800, 36, 'ROUND', 20, '#8f8aa8', { f: 'Jersey', a: 'middle' }) + T(800, 60, '3', 19, '#ffc740', { f: 'Press', a: 'middle' }) + T(1006, 52, 'BOT', 30, '#7cbcff', { f: 'Jersey' }) + T(956, 53, '1', 26, '#fff', { f: 'Press', a: 'end' }) + T(966, 52, '/ 3', 27, '#8f8aa8', { f: 'Jersey' });

/** A ship from the side, bow to the right, as Hull.cs has it but taller. k: pixels a metre along, h: up. Origin: the waterline amidships. */
const side = (k, h) => {
    const p = (z, y) => `${(z * k).toFixed(1)} ${(-y * h).toFixed(1)}`;
    const hull = `M${p(-7.3, 2.1)} L${p(-3.4, 1.85)} L${p(-3.4, 1.2)} L${p(-1.37, 1.2)} L${p(-1.37, .55)} L${p(-.13, .55)} L${p(-.13, 1.2)} L${p(1.73, 1.2)} L${p(1.73, .55)} L${p(2.97, .55)} L${p(2.97, 1.2)} L${p(3.6, 1.2)} L${p(3.6, 1.5)} L${p(7.7, 1.95)} Q${p(7.0, -.4)} ${p(4.9, -1.25)} L${p(-6.3, -1.25)} Q${p(-7.1, -.6)} ${p(-7.3, 2.1)}Z`;
    return { p, hull, level: f => -mix(-1.2, 1.35, f) * h,
        mast: `M${p(.85, 1)} L${p(.85, 5.7)}`, sprit: `M${p(6.9, 1.7)} L${p(9.9, 2.9)}`, stays: `M${p(.85, 5.6)} L${p(9.8, 2.85)} M${p(.85, 5.6)} L${p(-6.9, 2.1)} M${p(.85, 5.3)} L${p(-1.6, 1.2)} M${p(.85, 5.3)} L${p(-.6, 1.2)}`,
        jib: `M${p(1.5, 5.2)} Q${p(4.9, 3.4)} ${p(9.2, 2.85)} Q${p(5, 2.1)} ${p(1.7, 2.3)} Q${p(2.3, 3.7)} ${p(1.5, 5.2)}Z`,
        main: `M${p(.75, 5.35)} L${p(-1.6, 5.0)} Q${p(-.7, 3.5)} ${p(-2.5, 2.0)} L${p(.6, 2.3)} Q${p(1.5, 3.8)} ${p(.75, 5.35)}Z`,
        flag: `M${p(-7.2, 2)} L${p(-7.35, 4.1)} L${p(-8.0, 3.95)} Q${p(-8.6, 4.25)} ${p(-9.3, 3.9)} L${p(-9.25, 3.1)} Q${p(-8.5, 3.4)} ${p(-7.28, 3.1)}Z`, port: z => p(z, .8) };
};
/** The ship from above, bow up, for the four guns. */
const PLAN = 'M0 -74 C22 -58 31 -30 31 4 L27 66 Q0 74 -27 66 L-31 4 C-31 -30 -22 -58 0 -74Z', GUNS = [[-1, 16], [-1, -22], [1, 16], [1, -22]], SPOT = { wheel: [0, 50], deck: [6, 2], 0: [-9, 16], 1: [-9, -22], 2: [9, 16], 3: [9, -22] };
const CROSS = 'M-1 -.72 L-.72 -1 L0 -.3 L.72 -1 L1 -.72 L.3 0 L1 .72 L.72 1 L0 .3 L-.72 1 L-1 .72 L-.3 0Z';
const mouse = (x, y, line, fill, hot) => D(`M${x - 13} ${y - 5} a13 13 0 0 1 26 0 v11 a13 13 0 0 1 -26 0Z`, fill, `stroke="${line}" stroke-width="2.5"`) + D(`M${x - 11.5} ${y - 5} a11.5 11.5 0 0 1 11.5 -11.5 v12.5 h-11.5Z`, hot) + L(`M${x} ${y - 18} v14 M${x - 13} ${y - 3} h26`, line, 2);
const DROP = 'M0 -1.25 C.5 -.45 .85 0 .85 .45 A.85 .85 0 0 1 -.85 .45 C-.85 0 -.5 -.45 0 -1.25Z';
/** A row of keys with what they do, in the middle of the screen. draw: a key, say: its words. wide: how wide words are. */
const row = (keys, cx, y, wide, gap, key, say) => {
    let x = 0, s = '';
    for (const k of keys) { const what = k[k.length - 1]; for (const c of k.slice(0, -1)) { const w = c === 'mouse' ? 30 : c.length > 1 ? 74 : 38; s += key(x + w / 2, y, c, w); x += w + 5; } x += 7; s += say(x, y, what); x += wide(what) + gap; }
    return [G(`translate(${cx - (x - gap) / 2} 0)`, s), x - gap];
};

// ================================================================================================ 1: the chart
const chart = (() => {
    const F = 'Fell', INK = '#2b1c10', SOFT = '#7a5a36', PAPER = '#ead7a6', WASH = '#3f8f9f', X = '#c22718';
    const t = (x, y, s, size, c = INK, o = {}) => T(x, y, s, size, c, { f: F, ...o });
    const wide = size => s => s.length * size * .455;
    /** A torn piece of the chart. */
    const torn = (x, y, w, h, seed, body = '', o = {}) => {
        const r = dice(seed), pts = [], step = 13, jag = o.jag ?? 5;
        const edge = (x0, y0, x1, y1, off) => { const k = Math.max(2, Math.round(Math.hypot(x1 - x0, y1 - y0) / step)); for (let i = 0; i < k; i++) pts.push(mix(x0, x1, i / k) + (off ? 0 : (r() - .5) * jag), mix(y0, y1, i / k) + (off ? 0 : (r() - .5) * jag)); };
        const cut = o.cut || '';
        edge(x, y, x + w, y, cut.includes('t')); edge(x + w, y, x + w, y + h, cut.includes('r')); edge(x + w, y + h, x, y + h, cut.includes('b')); edge(x, y + h, x, y, cut.includes('l'));
        const shape = P(pts, PAPER);
        return `<g filter="url(#drop)">${P(pts, PAPER)}</g>` + clip(shape, R(x - 9, y - 9, w + 18, h + 18, '#fff', 0, 'filter="url(#paper)"') + (o.lines ? many(9, i => L(`M${x - 20} ${y + h * i / 6 - 60} l${w + 60} ${70 + i * 6}`, '#a9824e', .9, 'opacity=".38"') + L(`M${x + w * i / 6} ${y - 10} l${-90 + i * 8} ${h + 40}`, '#a9824e', .9, 'opacity=".38"')) : '') + P(pts, 'none', 'stroke="#7d5424" stroke-width="13" opacity=".34" filter="url(#soft)"') + P(pts, 'none', 'stroke="#54340f" stroke-width="2.4" opacity=".6"')) + body;
    };
    const ship = (cx, cy, s, tint, flip, k = 19, h = 27) => {
        const q = side(k, h), lv = q.level(s.flood);
        const hatch = many(30, i => L(`M${-8 * k + i * k * .56} ${-2.4 * h} l${-k * .9} ${4 * h}`, INK, .7, 'opacity=".28"'));
        let b = L(q.stays, INK, 1.1) + D(q.main, '#f6ead0', `stroke="${INK}" stroke-width="1.8"`) + D(q.jib, '#f6ead0', `stroke="${INK}" stroke-width="1.8"`) + D(q.flag, tint, `stroke="${INK}" stroke-width="1.6"`) + L(q.mast, INK, 4.5) + L(q.sprit, INK, 3.4);
        b += D(q.hull, '#f1e0b6') + clip(D(q.hull, '#000'), hatch + D(wave(-10 * k, 10 * k, lv, 3, 34, 60), WASH, 'opacity=".9"') + L(wave(-10 * k, 10 * k, lv, 3, 34), INK, 1.6) + many(3, i => L(wave(-10 * k + i * 9, 10 * k, lv + 12 + i * 12, 2, 34), '#123e49', 1, 'opacity=".55"'))) + D(q.hull, 'none', `stroke="${INK}" stroke-width="2.6" stroke-linejoin="round"`);
        b += L(`M${q.p(-7.2, 1.25)} L${q.p(-3.4, 1.0)}`, INK, 1.2) + L(`M${-9.6 * k} ${.3 * h} q14 -7 28 0`, INK, 1.4) + L(`M${7.6 * k} ${.3 * h} q14 -7 28 0`, INK, 1.4);
        for (const o of s.holes) b += G(`translate(${q.p(o.z, o.y)}) scale(${7.5 * o.s})`, D(CROSS, X, 'stroke="#f7e9c4" stroke-width=".42" paint-order="stroke"'));
        return G(`translate(${cx} ${cy}) scale(${flip ? -1 : 1} 1)`, b);
    };
    const vessel = (s, mine, hurt) => {
        const x = mine ? 0 : 1176, w = 424, pc = Math.round(s.flood * 100), c = mine ? '#b3322a' : '#2563a8', cx = mine ? 200 : 1400;
        return torn(mine ? -12 : 1176, 672, 436, 250, mine ? 11 : 23, '', { cut: mine ? 'lb' : 'rb', lines: true, jag: 9 }) + (hurt ? '' : '')
            + ship(cx, 848, s, mine ? RED : BLUE, !mine)
            + (mine ? t(24, 716, 'Your ship', 27, c) + t(404, 715, pc + '%', 48, s.flood > .55 ? X : INK, { a: 'end' }) + (s.lasts ? t(404, 737, `full in ${s.lasts} s`, 21, s.lasts < 15 ? X : SOFT, { a: 'end' }) : '')
                : t(1576, 716, "Bot's ship", 27, c, { a: 'end' }) + t(1198, 715, pc + '%', 48, s.flood > .55 ? X : INK));
    };
    const key = (x, y, c, w) => c === 'mouse' ? mouse(x, y, INK, '#f8edcf', X) : R(x - w / 2, y - 18, w, 36, INK, 6) + R(x - w / 2 + 1.5, y - 18, w - 3, 31, '#f8edcf', 5) + t(x, y + 6, c, c.length > 1 ? 21 : 25, INK, { a: 'middle' });
    const prompt = (m, y) => { const [s, w] = row(m.keys, 800, y, wide(27), 30, key, (x, y, k) => t(x, y + 8, k, 27)); return torn(800 - w / 2 - 28, y - 30, w + 56, 60, 31 + m.keys.length, s, { jag: 6 }); };
    const clock = m => torn(728, 78, 144, 54, 7, t(800, 118, m.clock, 40, m.squall ? X : INK, { a: 'middle' }), { jag: 5 }) + (m.squall ? torn(678, 138, 244, 38, 9, t(800, 164, 'The squall: waves come in', 21, X, { a: 'middle' }), { jag: 4 }) : '');
    /** A compass rose with the ship in it: where the rudder turns it, which guns are loaded, where one stands. */
    const rose = (m, cx = 800, cy = 812) => {
        const r = 72, turn = m.rudder * 62, pt = SPOT[m.post];
        let s = `<g filter="url(#drop)">${O(cx, cy, r + 15, PAPER)}</g>` + clip(O(cx, cy, r + 15, '#000'), R(cx - 95, cy - 95, 190, 190, '#fff', 0, 'filter="url(#paper)"')) + O(cx, cy, r + 13, 'none', `stroke="${INK}" stroke-width="2.4"`) + O(cx, cy, r + 3, 'none', `stroke="${INK}" stroke-width="1.1"`);
        s += many(36, i => { const a = i * 10, p = on(cx, cy, r + 3, a), q = on(cx, cy, r + (i % 3 ? 8 : 12), a); return L(`M${n(p)} L${n(q)}`, INK, i % 3 ? 1 : 1.8); });
        s += many(8, i => G(`translate(${cx} ${cy}) rotate(${i * 45 + 22.5 * 0})`, P([0, -r + 1, 7, -20, 0, 0], i % 2 ? '#d9bd83' : '#c9a767') + P([0, -r + 1, -7, -20, 0, 0], i % 2 ? '#cba868' : '#a98247')));
        s += G(`translate(${cx} ${cy}) scale(.8)`, D(PLAN, '#f6e8c3', `stroke="${INK}" stroke-width="3"`) + L('M-28 40 H28 M-27 -40 H27', INK, 1.6) + O(0, -8, 4.5, INK)
            + GUNS.map(([d, y], i) => { const g = m.guns[i]; return R(d > 0 ? 14 : -40, y - 5.5, 26, 11, '#f6e8c3', 3, `stroke="${INK}" stroke-width="2"`) + (g ? R(d > 0 ? 14 : -14 - 26 * g, y - 5.5, 26 * g, 11, INK, 3) : ''); }).join('') + G(`translate(${pt[0]} ${pt[1]})`, O(0, 0, 7.5, X, 'stroke="#f6e8c3" stroke-width="2.4"')));
        if (m.rudder) { const e = on(cx, cy, r + 24, turn), d = Math.sign(turn); s += L(arc(cx, cy, r + 24, 0, turn), INK, 9) + L(arc(cx, cy, r + 24, 0, turn), X, 5) + G(`translate(${n(e)}) rotate(${turn + 90 * d})`, P([-10, 4, 10, 4, 0, -15], X, `stroke="${INK}" stroke-width="2" stroke-linejoin="round"`)); }
        else s += P([cx - 8, cy - r - 17, cx + 8, cy - r - 17, cx, cy - r - 31], X, `stroke="${INK}" stroke-width="2"`);
        // The sail: how much is set, and how much was asked for.
        const sx = cx + 126, h = 92, y0 = cy - 48;
        s += torn(sx - 30, y0 - 18, 74, 144, 41, L(`M${sx - 18} ${y0} h50`, INK, 5) + D(`M${sx - 14} ${y0 + 2} h42 q7 ${h * m.sail / 2} 0 ${h * m.sail} q-21 9 -42 0 q7 ${-h * m.sail / 2} 0 ${-h * m.sail}Z`, '#fbf3dc', `stroke="${INK}" stroke-width="2"`) + L(`M${sx - 20} ${y0 + h * m.want + 3} h54`, X, 2.6, 'stroke-dasharray="6 5"') + t(sx + 7, y0 + 119, 'Sail', 20, SOFT, { a: 'middle' }), { jag: 5 });
        s += torn(cx - 176, cy - 30, 82, 62, 43, t(cx - 135, cy + 5, m.knots, 34, INK, { a: 'middle' }) + t(cx - 135, cy + 24, 'knots', 19, SOFT, { a: 'middle' }), { jag: 5 });
        return s;
    };
    const news = m => { if (!m.news) return ''; const w = wide(38)(m.news[0]) + 90, y = m.squall ? 224 : 200; return torn(800 - w / 2, y - 36, w, 66, 53, (m.news[1] ? '' : G(`translate(${800 - w / 2 + 32} ${y - 3}) scale(11)`, D(CROSS, X))) + t(800 + (m.news[1] ? 0 : 14), y + 10, m.news[0], 38, m.news[1] ? '#1f5a2c' : X, { a: 'middle' }), { jag: 7 }); };
    const over = (m) => { const [x, y] = m.at; return torn(x - 46, y - 20, 92, 36, 61, t(x, y + 8, `${m.dist} m`, 25, '#2563a8', { a: 'middle' }), { jag: 4 }); };
    /** The shot's way as the dotted line of a treasure map; the cross is where the other ship is. */
    const ladder = (m, name) => {
        const rs = RUNGS[name], x = 800, top = name === 'gun' ? 484 : 444, a = m.load ? .55 : 1;
        const line = (c, w) => L(`M${x} ${top} V${name === 'gun' ? 636 : 566}`, c, w, 'stroke-dasharray="1 12"');
        let s = line(INK, 8) + line('#fff3cf', 5);
        for (const [far, y] of Object.entries(rs)) if (Math.abs(far - m.dist) > 7) s += L(`M${x - 13} ${y} h26`, INK, 6) + L(`M${x - 13} ${y} h26`, '#fff3cf', 3) + t(x + 24, y + 7, far, 21, '#fff3cf', { x: `stroke="${INK}" stroke-width="4" paint-order="stroke"` });
        s = `<g opacity="${a}">${s}</g>` + G(`translate(${x} ${m.mark}) scale(${m.load ? 15 : 19})`, D(CROSS, m.load ? '#b9a27a' : X, `stroke="#fff3cf" stroke-width=".34" paint-order="stroke"`));
        return s + torn(x + 36, m.mark - 19, 78, 38, 67, t(x + 75, m.mark + 9, `${m.dist} m`, 26, m.load ? SOFT : X, { a: 'middle' }), { jag: 4 });
    };
    const loading = m => { const w = 300, x = 700, y = 598; return torn(x - 122, y - 16, w + 146, 50, 71, R(x, y, w, 18, '#f8edcf', 0, `stroke="${INK}" stroke-width="2.4"`) + many(5, i => R(x + i * w / 5, y, w / 5, 9, i % 2 ? 'none' : INK, 0, 'opacity=".16"') + R(x + i * w / 5, y + 9, w / 5, 9, i % 2 ? INK : 'none', 0, 'opacity=".16"')) + R(x + 1, y + 1, w * m.load, 16, X) + t(x - 100, y + 17, 'Loading', 26, INK), { jag: 6 }); };
    const bucket = m => torn(690, 602, 220, 34, 73, R(704, 612, 192, 14, '#f8edcf', 0, `stroke="${INK}" stroke-width="2"`) + R(705, 613, 190 * m.dip, 12, WASH), { jag: 4 });
    const end = m => torn(400, 150, 800, 256, 83, L('M452 330 H1148', INK, 1.4) + L('M452 335 H1148', INK, 3) + t(800, 284, m.big, 138, X, { a: 'middle' }) + t(800, 376, m.why, 36, INK, { a: 'middle' }), { lines: true, jag: 12 }) + vessel(m.me, true) + vessel(m.foe, false);
    const defs = `<filter id="paper" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".011 .016" numOctaves="5" seed="8" result="a"/><feColorMatrix in="a" values=".30 0 0 0 .74  .34 0 0 0 .64  .36 0 0 0 .42  0 0 0 0 1" result="b"/><feTurbulence type="fractalNoise" baseFrequency=".7" numOctaves="2" seed="3"/><feColorMatrix values="0 0 0 0 .3  0 0 0 0 .18  0 0 0 0 .05  .32 0 0 0 -.09"/><feBlend in2="b" mode="multiply"/></filter>`;
    return { defs, draw: (m, name) => m.over ? end(m) : clock(m) + (m.at ? over(m) : '') + (m.mark ? ladder(m, name) : '') + (m.load ? loading(m) : '') + (m.dip ? bucket(m) : '') + vessel(m.me, true) + vessel(m.foe, false) + rose(m) + news(m) + prompt(m, 676) };
})();

// ================================================================================================ 2: brass and oak
const brass = (() => {
    const F = 'Bevan', DARK = '#20130a', GOLD = '#f3cf7c', CREAM = '#fbeccb', HOT = '#ff5a3a';
    const t = (x, y, s, size, c = CREAM, o = {}) => T(x, y, s, size, c, { f: F, ...o });
    const wide = size => s => s.length * size * .575;
    const cut = (x, y, s, size, c, o = {}) => t(x, y, s, size, c, { ...o, x: 'stroke="#160b04" stroke-width="5" paint-order="stroke" stroke-linejoin="round"' }); // letters cut into wood
    const screw = (x, y, r = 5) => O(x, y + 1, r, '#2a1808') + O(x, y, r, 'url(#knob)') + L(`M${x - r * .6} ${y - r * .4} l${r * 1.2} ${r * .8}`, '#4a3010', 1.5);
    const rope = (d, w = 9) => L(d, '#2b1d0e', w + 3) + L(d, '#b08c56', w) + L(d, '#7d5d33', w, 'stroke-dasharray="2.4 7" stroke-linecap="butt"') + L(d, '#dcbc84', w * .28, 'stroke-dasharray="5 4.4" stroke-linecap="butt" opacity=".8"');
    const plank = (x, y, w, h, body = '', bolts = true) => `<g filter="url(#drop)">${R(x, y, w, h, '#4a2c16', 7)}</g>` + clip(R(x, y, w, h, '#000', 7), R(x, y, w, h, '#fff', 0, 'filter="url(#oak)"') + R(x, y, w, 3, '#e0a868', 0, 'opacity=".5"') + R(x, y + h - 5, w, 5, '#140b05', 0, 'opacity=".55"')) + R(x + 1, y + 1, w - 2, h - 2, 'none', 7, 'stroke="#1c0f06" stroke-width="2.4"') + (bolts ? screw(x + 15, y + h / 2) + screw(x + w - 15, y + h / 2) : '') + body;
    const plate = (x, y, w, h, body = '') => `<g filter="url(#drop)">${R(x, y, w, h, 'url(#brass)', 6)}</g>` + R(x + 3.5, y + 3.5, w - 7, h - 7, 'none', 4, 'stroke="#5d3b12" stroke-width="1.6" opacity=".8"') + R(x + 1, y + 1, w - 2, h - 2, 'none', 6, 'stroke="#fff0bd" stroke-width="1.2" opacity=".7"') + body;
    const etched = (x, y, s, size, o = {}) => t(x, y + 1.3, s, size, '#fff0bd', o) + t(x, y, s, size, '#3a220a', o);
    /** A port light, with as much water behind it as there is in the ship. */
    const port = (s, mine) => {
        const r = mine ? 104 : 88, cx = mine ? 132 : 1600 - 116, cy = 900 - r - 26, pc = Math.round(s.flood * 100), bad = s.flood > .55, lv = cy + r - 2 * r * s.flood;
        let b = `<g filter="url(#drop)">${O(cx, cy, r + 20, '#6b4517')}</g>` + O(cx, cy, r + 20, 'url(#brassy)') + O(cx, cy, r + 19, 'none', 'stroke="#fff0bd" stroke-width="1.4" opacity=".7"') + O(cx, cy, r + 3, '#241405');
        b += many(10, i => screw(...on(cx, cy, r + 11, i * 36 + 18), 5.5));
        b += clip(O(cx, cy, r, '#000'), O(cx, cy, r, 'url(#hold)') + many(5, i => R(cx - r + i * 46, cy - r, 3, 2 * r, '#000', 0, 'opacity=".35"')) + many(6, i => L(`M${cx - r} ${cy - r + 20 + i * 36} h${2 * r}`, '#000', 1.6, 'opacity=".28"'))
            + D(wave(cx - r - 40, cx + r, lv - 7, 7, 92, cy + r), bad ? '#a5503c' : '#7cc3cf', 'opacity=".75"') + D(wave(cx - r - 10, cx + r, lv, 7, 92, cy + r), bad ? 'url(#seaBad)' : 'url(#sea)') + L(wave(cx - r - 10, cx + r, lv, 7, 92), '#e9fbff', 2.6, 'opacity=".85"')
            + many(9, i => O(cx - r + 20 + (i * 53) % (2 * r - 30), Math.max(lv + 16, cy + r - 18 - (i * 37) % (2 * r * s.flood + 1)), 2 + i % 3, '#e9fbff', 'opacity=".4"')) + D(`M${cx - r * .75} ${cy - r * .1} A${r * .78} ${r * .78} 0 0 1 ${cx + r * .1} ${cy - r * .78} A${r * .95} ${r * .95} 0 0 0 ${cx - r * .75} ${cy - r * .1}Z`, '#fff', 'opacity=".2"') + O(cx, cy, r, 'none', 'stroke="#000" stroke-width="12" opacity=".3"'));
        b += t(cx, cy + (mine ? 22 : 18), pc + '<tspan font-size=".55em">%</tspan>', mine ? 66 : 54, '#fff', { a: 'middle', x: 'stroke="#10222a" stroke-width="7" paint-order="stroke" stroke-linejoin="round"' });
        // Beside it: whose it is, and a splintered hole for every hole.
        const w = mine ? 236 : 216, x = mine ? cx + r + 6 : cx - r - 6 - w, y = 812, col = mine ? '#ff9b90' : '#93c8ff';
        const holes = s.holes.map((h, i) => { const hx = (mine ? x + 38 : x + 26) + i * 36, k = 9.5 * Math.sqrt(h.s); return G(`translate(${hx} ${y + 54}) scale(${k})`, P(many(9, j => j + ' ').trim().split(' ').flatMap(j => { const q = on(0, 0, j % 2 ? .82 : 1.32, j * 40 + i * 25); return q; }), '#0b0603', 'stroke="#d79a58" stroke-width=".16" stroke-linejoin="round"')) + (h.y < .4 ? G(`translate(${hx} ${y + 55}) scale(5.6)`, D(DROP, '#6fd0ea')) : ''); }).join('');
        const label = plank(x - (mine ? 20 : 0), y, w + 20, 76, cut(mine ? x + 26 : x + w - 14, y + 31, mine ? 'YOUR SHIP' : "BOT'S SHIP", 21, col, { a: mine ? 'start' : 'end' }) + holes, false);
        const lasts = s.lasts ? plate(x + 14, y - 42, 172, 36, etched(x + 100, y - 17, `FULL IN ${s.lasts} s`, 19, { a: 'middle' })) : '';
        return (s.lasts && s.lasts < 15 ? lasts.replace(/url\(#brass\)/, '#d8452c').replace(/#3a220a/g, '#fff3da').replace(/#fff0bd/g, '#7a1c0c') : lasts) + label + b;
    };
    const key = (x, y, c, w) => c === 'mouse' ? mouse(x, y, '#3a220a', '#f0cf86', HOT) : `<g>${R(x - w / 2, y - 18, w, 38, '#3a220a', 7)}${R(x - w / 2 + 1.5, y - 18, w - 3, 33, 'url(#brass)', 6)}</g>` + etched(x, y + 6, c.toUpperCase(), c.length > 1 ? 16 : 21, { a: 'middle' });
    const prompt = m => { const y = 672, [s, w] = row(m.keys, 800, y, wide(22), 28, key, (x, y, k) => cut(x, y + 8, k, 22, CREAM)); return plank(800 - w / 2 - 38, y - 30, w + 76, 60, s); };
    const clock = m => rope('M742 68 V84', 6) + rope('M858 68 V84', 6) + plate(716, 80, 168, 52, G('translate(744 106)', D('M-11 -16 H11 V-13 C11 -5 3 -3 3 0 C3 3 11 5 11 13 V16 H-11 V13 C-11 5 -3 3 -3 0 C-3 -3 -11 -5 -11 -13Z', '#3a220a') + D('M-6.500 -9 H6.500 C5 -4 1 -3 0 0 C-1 -3 -5 -4 -6.500 -9Z M-8 13 C-6 7 6 7 8 13Z', '#f6d98f')) + etched(816, 119, m.clock, 35, { a: 'middle' })) + (m.squall ? plank(646, 138, 308, 38, cut(800, 164, 'SQUALL: WAVES COME IN', 17, GOLD, { a: 'middle' }), false) : '');
    /** The rudder's quadrant, the four guns' muzzles, and the sail on its hoist. */
    const helm = m => {
        const cx = 800, cy = 878, r = 98;
        let s = `<g filter="url(#drop)">${D(`M${cx - r - 14} ${cy + 24} V${cy} A${r + 14} ${r + 14} 0 0 1 ${cx + r + 14} ${cy} V${cy + 24}Z`, 'url(#brass)')}</g>` + D(`M${cx - r} ${cy + 6} V${cy} A${r} ${r} 0 0 1 ${cx + r} ${cy} V${cy + 6}Z`, '#f7ecd0', 'stroke="#4b2e0e" stroke-width="3"');
        s += L(arc(cx, cy, r - 12, -82, -8), '#c43a2b', 11, 'stroke-linecap="butt"') + L(arc(cx, cy, r - 12, 8, 82), '#2f7d4c', 11, 'stroke-linecap="butt"') + many(13, i => { const a = -78 + i * 13, p = on(cx, cy, r - 5, a), q = on(cx, cy, r - (i % 3 ? 14 : 22), a); return L(`M${n(p)} L${n(q)}`, '#2a1808', i % 3 ? 1.6 : 3); });
        s += G(`translate(${cx} ${cy}) rotate(${m.rudder * 78})`, P([-6, 4, 6, 4, 2, -r + 12, -2, -r + 12], '#20130a')) + O(cx, cy, 13, 'url(#knob)', 'stroke="#2a1808" stroke-width="2"') + t(cx - 24, cy - 18, m.knots, 26, '#2a1808', { a: 'end' }) + t(cx + 22, cy - 18, 'kn', 17, '#7a5426');
        s += GUNS.map(([d, y], i) => { const g = m.guns[i], here = m.post === i, x = cx + d * (y > 0 ? 146 : 200), yy = 866; return `<g filter="url(#drop)">${O(x, yy, 23, here ? 'url(#brassy)' : '#33363c')}</g>` + O(x, yy, 18.5, '#17181b', 'stroke="#5d636d" stroke-width="2"') + (g >= 1 ? O(x, yy, 13.5, 'url(#ball)') : g > 0 ? L(arc(x, yy, 20.8, 0, 360 * g), HOT, 5) : ''); }).join('');
        const x = cx + 246, h = 104, y0 = 768;
        s += R(x + 22, y0 - 14, 7, 146, '#5c3a1c', 2) + rope(`M${x + 25} ${y0 - 12} V${y0 + 120}`, 4) + R(x - 8, y0 - 6, 68, 9, '#6d4523', 4, 'stroke="#20130a" stroke-width="1.5"') + D(`M${x - 3} ${y0 + 3} h58 q8 ${h * m.sail / 2} 0 ${h * m.sail} q-29 12 -58 0 q8 ${-h * m.sail / 2} 0 ${-h * m.sail}Z`, 'url(#cloth)', 'stroke="#3b2812" stroke-width="1.6"') + P([x + 78, y0 + 3 + h * m.want - 9, x + 78, y0 + 3 + h * m.want + 9, x + 62, y0 + 3 + h * m.want], GOLD, 'stroke="#20130a" stroke-width="2"');
        return s;
    };
    const news = m => { if (!m.news) return ''; const w = m.news[0].length * 22 + 110, y = m.squall ? 222 : 192; return rope(`M${800 - w / 2 + 34} ${m.squall ? 176 : 132} V${y - 30}`, 6) + rope(`M${800 + w / 2 - 34} ${m.squall ? 176 : 132} V${y - 30}`, 6) + plank(800 - w / 2, y - 32, w, 64, cut(800, y + 12, m.news[0].toUpperCase(), 28, m.news[1] ? '#a6e58c' : HOT, { a: 'middle' })); };
    const over = m => { const [x, y] = m.at; return plate(x - 48, y - 20, 96, 36, etched(x, y + 6, `${m.dist} m`, 21, { a: 'middle' })); };
    const ladder = (m, name) => {
        const x = 800, y1 = name === 'gun' ? 634 : 566, y0 = name === 'gun' ? 478 : 440, c = m.load ? '#d9c79c' : HOT;
        let s = R(x - 3.5, y0, 7, y1 - y0, '#20130a', 3, 'opacity=".75"') + R(x - 2, y0, 4, y1 - y0, 'url(#brassy)', 2);
        for (const [far, y] of Object.entries(RUNGS[name])) if (Math.abs(far - m.dist) > 7) s += R(x - 15, y - 3, 30, 6, '#20130a', 2) + R(x - 14, y - 1.8, 28, 3.6, GOLD, 1) + t(x + 24, y + 7, far, 19, GOLD, { x: 'stroke="#20130a" stroke-width="5" paint-order="stroke"' });
        s += O(x, m.mark, 25, 'none', 'stroke="#20130a" stroke-width="9"') + O(x, m.mark, 25, 'none', 'stroke="url(#brass)" stroke-width="5.5"') + L(`M${x - 25} ${m.mark} h14 M${x + 11} ${m.mark} h14 M${x} ${m.mark - 25} v14 M${x} ${m.mark + 11} v14`, '#20130a', 6) + L(`M${x - 25} ${m.mark} h14 M${x + 11} ${m.mark} h14 M${x} ${m.mark - 25} v14 M${x} ${m.mark + 11} v14`, c, 3) + O(x, m.mark, 3.6, c, 'stroke="#20130a" stroke-width="1.5"');
        return s + plate(x + 38, m.mark - 18, 84, 36, etched(x + 80, m.mark + 8, `${m.dist} m`, 21, { a: 'middle' }));
    };
    const spark = (x, y) => O(x, y, 26, 'url(#glow)') + P(Array.from({ length: 16 }, (_, i) => on(x, y, i % 2 ? 6 : i % 4 ? 13 : 20, i * 22.5)).flat(), '#ffe27a') + O(x, y, 5, '#fff');
    // A slow match burns down to the touch hole.
    const loading = m => { const x0 = 652, x1 = 948, y = 606, x = mix(x0, x1, m.load); return plank(608, 578, 384, 56, L(`M${x0} ${y} H${x}`, '#120b06', 13) + L(`M${x0} ${y} H${x}`, '#5d4a3b', 8, 'stroke-dasharray="3 5" stroke-linecap="butt"') + rope(`M${x} ${y} H${x1}`, 11) + spark(x, y)); };
    const bucket = m => plank(684, 596, 232, 36, R(702, 606, 196, 16, '#120b06', 8) + R(704, 608, 192 * m.dip, 12, '#6fd0ea', 6), false);
    const end = m => rope('M470 68 V150', 9) + rope('M1130 68 V150', 9) + plank(380, 150, 840, 232, R(400, 170, 800, 192, 'none', 8, 'stroke="url(#brass)" stroke-width="5"') + t(800, 286, 'SUNK THEM', 104, '#120a04', { a: 'middle' }) + t(800, 282, 'SUNK THEM', 104, 'url(#gilt)', { a: 'middle' }) + cut(800, 338, m.why, 27, CREAM, { a: 'middle' }), false) + port(m.me, true) + port(m.foe, false);
    const grad = (id, stops, e = 'x1="0" y1="0" x2="0" y2="1"') => `<linearGradient id="${id}" ${e}>${stops.map(([o, c]) => `<stop offset="${o}" stop-color="${c}"/>`).join('')}</linearGradient>`;
    const rad = (id, stops, e = '') => `<radialGradient id="${id}" ${e}>${stops.map(([o, c, a = 1]) => `<stop offset="${o}" stop-color="${c}" stop-opacity="${a}"/>`).join('')}</radialGradient>`;
    const defs = grad('brass', [[0, '#f9e2a0'], [.45, '#d3a04a'], [.55, '#b57f30'], [1, '#e2b665']]) + grad('brassy', [[0, '#fbe7ad'], [.3, '#c08a37'], [.52, '#f0cd80'], [.75, '#8f6122'], [1, '#d9a951']], 'x1="0" y1="0" x2="1" y2="1"') + grad('gilt', [[0, '#fff0b8'], [.5, '#e7b04c'], [.52, '#b97a22'], [1, '#f2cb74']]) + grad('sea', [[0, '#3fa3b8'], [1, '#0d3a4b']]) + grad('seaBad', [[0, '#d2563c'], [1, '#4c1414']]) + grad('hold', [[0, '#4a2d17'], [1, '#1e1108']]) + grad('cloth', [[0, '#fbf1d8'], [1, '#cdb88f']])
        + rad('knob', [[0, '#fff2c4'], [.5, '#cf9b45'], [1, '#7c5118']], 'cx=".35" cy=".3"') + rad('ball', [[0, '#fff2c4'], [.35, '#e0b054'], [1, '#76480f']], 'cx=".36" cy=".3"') + rad('glow', [[0, '#ffb13a', .95], [1, '#ff6a1e', 0]])
        + `<filter id="oak" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".006 .15" numOctaves="4" seed="5"/><feColorMatrix values=".5 0 0 0 -.03  .29 0 0 0 -.03  .15 0 0 0 -.03  0 0 0 0 1"/></filter>`;
    return { defs, draw: (m, name) => m.over ? end(m) : news(m) + clock(m) + (m.at ? over(m) : '') + (m.mark ? ladder(m, name) : '') + (m.load ? loading(m) : '') + (m.dip ? bucket(m) : '') + port(m.me, true) + port(m.foe, false) + helm(m) + prompt(m) };
})();

// ================================================================================================ 3: the black flag
const flag = (() => {
    const F = 'Rocker', CLOTH = '#14110f', BONE = '#efe5cb', DIM = '#a3977d', BLOOD = '#e5301f', SEA = '#2b9cc4';
    const t = (x, y, s, size, c = BONE, o = {}) => T(x, y, s, size, c, { f: F, ...o });
    const wide = size => s => s.length * size * .5;
    /** Torn black sailcloth. rag: how deep the lower edge is torn. */
    const cloth = (x, y, w, h, seed, inside = '', rag = 10) => {
        const r = dice(seed), pts = [];
        const run = (x0, y0, x1, y1, jag, step) => { const k = Math.max(2, Math.round(Math.hypot(x1 - x0, y1 - y0) / step)); for (let i = 0; i < k; i++) pts.push(mix(x0, x1, i / k) + (r() - .5) * jag, mix(y0, y1, i / k) + (r() - .5) * jag); };
        run(x, y, x + w, y, 2, 40); run(x + w, y, x + w - 4, y + h, 4, 16);
        for (let q = x + w - 4; q > x + 14;) { const s = 8 + r() * 26; pts.push(q, y + h - r() * rag, q - s * .4, y + h + r() * rag * .9); q -= s; }
        run(x + 4, y + h, x, y, 4, 16);
        return `<g filter="url(#drop)">${P(pts, CLOTH, 'opacity=".95"')}</g>` + clip(P(pts, '#000'), inside + R(x - 5, y - 5, w + 10, h + 40, '#fff', 0, 'filter="url(#weave)"'));
    };
    const skull = (x, y, s, c = BONE, hole = CLOTH, tilt = 0) => G(`translate(${x} ${y}) rotate(${tilt}) scale(${s})`, D('M0 -1 C.62 -1 .95 -.6 .93 -.12 C.92 .16 .8 .26 .66 .36 L.62 .56 C.5 .62 .46 .6 .44 .74 L.42 .98 Q0 1.12 -.42 .98 L-.44 .74 C-.46 .6 -.5 .62 -.62 .56 L-.66 .36 C-.8 .26 -.92 .16 -.93 -.12 C-.95 -.6 -.62 -1 0 -1Z', c)
        + D('M-.62 -.14 C-.6 -.36 -.2 -.36 -.14 -.1 C-.14 .14 -.3 .24 -.46 .2 C-.6 .16 -.64 .04 -.62 -.14Z M.62 -.14 C.6 -.36 .2 -.36 .14 -.1 C.14 .14 .3 .24 .46 .2 C.6 .16 .64 .04 .62 -.14Z M0 .18 L.12 .44 L0 .38 L-.12 .44Z', hole) + L('M-.22 .66 V1 M0 .66 V1.02 M.22 .66 V1 M-.36 .68 H.36', hole, .07));
    const cutlass = (x, y, s, flip) => G(`translate(${x} ${y}) scale(${flip ? -s : s} ${s})`, D('M-1 .92 C-.3 .5 .5 -.2 .98 -1 C.98 -.3 .1 .72 -.86 1.08Z', BONE) + D('M-1.16 .74 C-.98 .7 -.72 1 -.74 1.22 C-.86 1.3 -1.22 1.02 -1.16 .74Z', BLOOD) + L('M-.96 1.02 L-1.26 1.26', BONE, .13));
    /** One's own flag on the left, the rival's on the right. The sea comes up over the ship on it as the ship fills. */
    const tank = (s, mine) => {
        const x = mine ? 12 : 1076, w = 512, h = 140, k = 15.5, hh = 13.5, q = side(k, hh), cx = mine ? x + 330 : x + w - 330, base = 112, pc = Math.round(s.flood * 100), bad = s.flood > .55;
        const lv = mix(136, 36, s.flood), water = bad ? '#c22a1c' : SEA, tx = mine ? x + 24 : x + w - 24, a = mine ? 'start' : 'end', c = mine ? '#ff7f74' : '#7cbcff';
        const boat = G(`translate(${cx} ${base}) scale(${mine ? 1 : -1} 1)`, L(q.stays, BONE, 1.4) + D(q.main, BONE) + D(q.jib, BONE) + D(q.flag, c) + L(q.mast, BONE, 4) + L(q.sprit, BONE, 3) + D(q.hull, BONE) + D(q.main, 'none', `stroke="${CLOTH}" stroke-width="1.5"`));
        return cloth(x, -6, w, h + 6, mine ? 5 : 19, boat + D(wave(x - 20, x + w, lv, 5, 64, 190), water, 'opacity=".62"') + L(wave(x - 20, x + w, lv, 5, 64), bad ? '#ff9c86' : '#a8e6f7', 2.6) + G(`translate(${cx} ${base}) scale(${mine ? 1 : -1} 1)`, s.holes.map((o, i) => G(`translate(${q.p(o.z, o.y)}) scale(${7.5 * o.s})`, P(Array.from({ length: 14 }, (_, j) => on(0, 0, j % 2 ? .6 : 1.15, j * 25.7 + i * 17)).flat(), CLOTH, `stroke="${bad ? '#ffd9cc' : BLOOD}" stroke-width=".34" stroke-linejoin="round" paint-order="stroke"`))).join('')), 12)
            + t(tx, 80, pc + '%', 60, bad ? '#ff8b78' : BONE, { a, x: `stroke="${CLOTH}" stroke-width="7" paint-order="stroke" stroke-linejoin="round"` }) + t(tx, 26, mine ? 'Your ship' : "Bot's ship", 24, c, { a, x: `stroke="${CLOTH}" stroke-width="5" paint-order="stroke"` })
            + (s.lasts ? t(tx, 107, `Full in ${s.lasts} s`, 24, s.lasts < 15 ? '#fff' : BONE, { a, x: `stroke="${CLOTH}" stroke-width="9" stroke-linejoin="round" paint-order="stroke"` }) : '');
    };
    const key = (x, y, c, w) => c === 'mouse' ? mouse(x, y, BONE, CLOTH, BLOOD) : R(x - w / 2, y - 18, w, 36, BONE, 6) + t(x, y + 9, c, c.length > 1 ? 22 : 27, CLOTH, { a: 'middle' });
    const prompt = m => { const y = 732, [s, w] = row(m.keys, 800, y, wide(26), 28, key, (x, y, k) => t(x, y + 9, k, 26)); return cloth(800 - w / 2 - 30, y - 28, w + 60, 56, 31 + m.keys.length, '', 7) + s; };
    const clock = m => cloth(716, 74, 168, 56, 3, '', 8) + t(800, 119, m.clock, 46, m.squall ? '#ff6a55' : BONE, { a: 'middle' }) + (m.squall ? cloth(664, 138, 272, 36, 13, '', 6) + t(800, 164, 'Squall: waves come in', 24, '#ffb49f', { a: 'middle' }) : '');
    const ball = (x, y, g, here) => O(x, y, 15, CLOTH, `stroke="${BONE}" stroke-width="${here ? 4 : 2.2}"`) + (g >= 1 ? O(x, y, 9.5, BONE) : g > 0 ? L(arc(x, y, 7.5, 0, 360 * g), BLOOD, 6, 'stroke-linecap="butt"') : '') + (here ? P([x - 8, y - 30, x + 8, y - 30, x, y - 20], BLOOD) : '');
    /** The skull hangs on a rope and slides to the side the ship turns to. Two guns on either side; the sail beside them. */
    const helm = m => {
        const cx = 800, y = 818, sx = cx + m.rudder * 84;
        let s = cloth(508, 772, 584, 112, 47, '', 10) + L(`M${cx - 104} ${y} H${cx + 104}`, DIM, 4, 'stroke-dasharray="10 6" stroke-linecap="butt"') + L(`M${cx} ${y - 13} v26 M${cx - 104} ${y - 9} v18 M${cx + 104} ${y - 9} v18`, DIM, 3.4);
        s += (m.rudder ? L(`M${cx} ${y} H${sx}`, BLOOD, 7) : '') + skull(sx, y - 2, 25, BONE, CLOTH, m.rudder * 28) + t(cx, 871, m.rudder === 0 ? 'Straight' : m.rudder < 0 ? 'Turning left' : 'Turning right', 23, DIM, { a: 'middle' });
        s += GUNS.map(([d, gy], i) => ball(cx + d * (gy > 0 ? 136 : 176), y, m.guns[i], m.post === i)).join('') + t(cx - 156, 871, 'Guns', 23, DIM, { a: 'middle' }) + t(cx + 156, 871, 'Guns', 23, DIM, { a: 'middle' });
        s += t(cx - 246, y + 13, m.knots, 40, BONE, { a: 'middle' }) + t(cx - 246, 871, 'Knots', 23, DIM, { a: 'middle' });
        const x = cx + 222, h = 56; s += L(`M${x} 790 h48`, BONE, 5) + D(`M${x + 3} 793 h42 v${h * m.sail} q-6 6 -10.500 0 t-10.500 0 t-10.500 0 t-10.500 0Z`, BONE) + L(`M${x - 6} ${793 + h * m.want + 2} h60`, BLOOD, 3.4) + t(x + 24, 874, 'Sail', 23, DIM, { a: 'middle' });
        return s;
    };
    const news = m => { if (!m.news) return ''; const w = wide(44)(m.news[0]) + 130, y = 212; return cloth(800 - w / 2, y - 34, w, 68, 57, '', 12) + (m.news[1] ? cutlass(800 - w / 2 + 34, y, 17) : skull(800 - w / 2 + 36, y - 1, 20, BLOOD)) + t(822, y + 14, m.news[0], 42, m.news[1] ? BONE : '#ff6a55', { a: 'middle' }); };
    const edged = `stroke="${CLOTH}" stroke-width="6" paint-order="stroke" stroke-linejoin="round"`;
    const over = m => { const [x, y] = m.at; return P([x - 9, y + 8, x + 9, y + 8, x, y + 20], '#7cbcff', edged) + t(x, y, `${m.dist} m`, 30, '#a9d3ff', { a: 'middle', x: edged }); };
    const ladder = (m, name) => {
        const x = 800; let s = '';
        for (const [far, y] of Object.entries({ ...RUNGS[name], ...(name === 'load' ? { 100: 589 } : {}) })) if (Math.abs(far - m.dist) > 7) { const w = 17 - far * .06; s += L(`M${x - w} ${y - 5} L${x} ${y + 4} L${x + w} ${y - 5}`, CLOTH, 8) + L(`M${x - w} ${y - 5} L${x} ${y + 4} L${x + w} ${y - 5}`, BONE, 3.6) + t(x + 26, y + 8, far, 24, BONE, { x: edged }); }
        const c = m.load ? BONE : BLOOD, y = m.mark, r = 30;
        s = `<g opacity="${m.load ? .6 : 1}">${s}</g>`;
        const four = (col, w) => many(4, i => L(arc(x, y, r, i * 90 + 18, i * 90 + 72), col, w));
        if (!m.load) s += four(CLOTH, 10) + four(c, 5.5) + O(x, y, 5, c, `stroke="${CLOTH}" stroke-width="2.4"`);
        // Loading: a fuse burns round the aim, and when it's all the way round the gun is ready.
        else { const e = on(x, y, r, 360 * m.load); s += O(x, y, r, 'none', `stroke="${CLOTH}" stroke-width="12" opacity=".9"`) + O(x, y, r, 'none', `stroke="${DIM}" stroke-width="5" stroke-dasharray="5 4"`) + L(arc(x, y, r, 0, 360 * m.load), BLOOD, 7) + O(...e, 21, 'url(#hot)') + P(Array.from({ length: 16 }, (_, i) => on(...e, i % 2 ? 4.5 : i % 4 ? 10 : 15, i * 22.5)).flat(), '#ffe27a') + O(x, y, 4, BONE, `stroke="${CLOTH}" stroke-width="2.4"`); }
        return s + t(x + 46, y + 11, `${m.dist} m` + (m.load ? '  ·  loading' : ''), 32, m.load ? BONE : '#ff6a55', { x: edged });
    };
    const bucket = m => cloth(688, 640, 224, 38, 77, '', 6) + R(704, 652, 192, 14, 'none', 7, `stroke="${BONE}" stroke-width="2.6"`) + R(707, 655, 186 * m.dip, 8, SEA, 4);
    const end = m => cloth(330, 176, 940, 300, 91, '', 34) + cutlass(494, 340, 92) + cutlass(494, 340, 92, true) + G('translate(494 288)', O(0, -6, 70, CLOTH) + R(-38, 20, 76, 54, CLOTH, 12)) + skull(494, 288, 62) + t(918, 330, m.big, 138, BONE, { a: 'middle' }) + L('M640 360 H1196', BLOOD, 5) + t(918, 412, m.why, 38, '#ff8b78', { a: 'middle' }) + tank(m.me, true) + tank(m.foe, false);
    const defs = `<filter id="weave" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".5 .06" numOctaves="2" seed="4" result="a"/><feColorMatrix values="0 0 0 0 1  0 0 0 0 .93  0 0 0 0 .8  .26 0 0 0 -.09"/></filter><radialGradient id="hot"><stop offset="0" stop-color="#ffb13a" stop-opacity=".95"/><stop offset="1" stop-color="#ff6a1e" stop-opacity="0"/></radialGradient>`;
    return { defs, draw: (m, name) => m.over ? end(m) : tank(m.me, true) + tank(m.foe, false) + clock(m) + (m.at ? over(m) : '') + (m.mark ? ladder(m, name) : '') + (m.dip ? bucket(m) : '') + helm(m) + news(m) + prompt(m) };
})();

module.exports = { MOMENTS, strip, LOOKS: { '1-chart': chart, '2-brass': brass, '3-black-flag': flag } };

// Three looks for what Probable Cause writes over its picture, four moments each. Everything is SVG in a view of 1600 x 900.
const C = { ink: '#0b0c1a', night: '#151a38', dusk: '#232b5c', pale: '#a9b4e6', paleDark: '#5c69b0', cream: '#fff0cf', yellow: '#ffc21a', red: '#e5322d', redDark: '#6a1328', redPale: '#ff6a58', blue: '#2f6bff', blueDark: '#17307e', bluePale: '#6f9cff' };
const F = { dela: 'Dela', bevan: 'Bevan', hand: 'Gochi', plain: 'Outfit', swank: 'Swanky' };
const n = a => a.map(v => Math.round(v * 10) / 10).join(' ');
const T = (x, y, s, size, c, o = {}) => `<text x="${x}" y="${y}" font-family="${o.f || F.dela}" font-size="${size}" fill="${c}" text-anchor="${o.a || 'start'}" ${o.ls ? `letter-spacing="${o.ls}"` : ''} ${o.t ? `transform="${o.t}"` : ''} ${o.x || ''}>${s}</text>`;
const R = (x, y, w, h, c, r = 0, x2 = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${c}" ${x2}/>`;
const P = (pts, c, x = '') => `<polygon points="${n(pts)}" fill="${c}" ${x}/>`;
const O = (x, y, r, c, e = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" ${e}/>`;
const L = (d, c, w, e = '') => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" ${e}/>`;
const G = (t, s) => `<g transform="${t}">${s}</g>`;
const many = (k, f) => Array.from({ length: k }, (_, i) => f(i)).join('');
const on = (cx, cy, r, deg) => [cx + r * Math.sin(deg * Math.PI / 180), cy - r * Math.cos(deg * Math.PI / 180)]; // 0 is up
const arc = (cx, cy, r, a, b) => { const p = on(cx, cy, r, a), q = on(cx, cy, r, b); return `M${n(p)} A${r} ${r} 0 ${b - a > 180 ? 1 : 0} 1 ${n(q)}`; };
const ARROW = [0, -1, .9, .1, .38, .1, .38, .9, -.38, .9, -.38, .1, -.9, .1]; // points up
const arrow = (x, y, s, way, c) => G(`translate(${x} ${y}) rotate(${way * 90}) scale(${s})`, P(ARROW, c));
const heart = (x, y, s, c) => G(`translate(${x} ${y}) scale(${s})`, `<path d="M0 .95 C-1.5 -.1 -1 -1 -.45 -.9 C-.15 -.85 0 -.6 0 -.45 C0 -.6 .15 -.85 .45 -.9 C1 -1 1.5 -.1 0 .95Z" fill="${c}"/>`);
const eye = (x, y, s, c, pupil) => `<path d="M${x - s} ${y} Q${x} ${y - s * 1.1} ${x + s} ${y} Q${x} ${y + s * 1.1} ${x - s} ${y}Z" fill="${c}"/>${O(x, y, s * .36, pupil)}`;
const brick = (x, y, w, h, c, band) => R(x, y, w, h, c, 3) + R(x + w * .42, y, w * .16, h, band) + R(x, y + h * .4, w, h * .2, band);
const CODE = [0, 3, 1, 1, 2, 0], ASK = 'Where are you coming from?', SAY = ['Bingo night', 'The dentist', 'A cheese fair'], KEYS = ['A', 'W', 'D'];

// ------------------------------------------------------------------------------------------ 1: cut out of the poster
const poster = (() => {
    const slab = (x, y, w, h, c, k = .22) => P([x + h * k, y, x + w + h * k, y, x + w - 0, y + h, x, y + h], c);
    const tag = (x, y, w, h, c, s, size, ink, o = {}) => slab(x, y, w, h, c) + T(x + w / 2 + h * .11, y + h / 2 + size * .36, s, size, ink, { a: 'middle', ...o });
    const key = (x, y, s, w = 44) => tag(x, y, w, 44, C.yellow, s, w > 60 ? 19 : 25, C.ink);
    // A police car's lights: they come on from both ends, and when they meet at the clock it's a search.
    const bar = lit => {
        let s = P([500, 0, 1100, 0, 1072, 84, 528, 84], C.ink);
        for (let i = 0; i < 6; i++) { const c = i < lit ? (i < 3 ? C.yellow : C.red) : C.dusk;
            s += P([526 + i * 31, 16, 550 + i * 31, 16, 558 + i * 31, 52, 534 + i * 31, 52], c) + P([1074 - i * 31, 16, 1050 - i * 31, 16, 1042 - i * 31, 52, 1066 - i * 31, 52], c); }
        return s + T(800, 51, '1:48', 42, C.cream, { a: 'middle' }) + T(800, 76, 'SUSPICION', 17, C.pale, { a: 'middle', ls: 3 });
    };
    const role = (s, c) => P([0, 24, 262, 24, 250, 72, 0, 72], c) + T(24, 57, s, 24, C.cream);
    const tool = (x, k, name, note, up) => slab(x, 780, 138, 62, C.ink) + slab(x, 780 + 62 * (1 - up), 138, 62 * up, up < 1 ? C.dusk : C.blueDark) + T(x + 76, 807, name, 21, up < 1 ? C.pale : C.cream, { a: 'middle' }) + T(x + 76, 832, note, 17, up < 1 ? C.pale : C.yellow, { a: 'middle' }) + key(x + (k.length > 1 ? 24 : 44), 848, k, k.length > 1 ? 88 : 44);
    const goods = () => many(8, i => { const x = 30 + i * 50, y = 846;
        return i < 3 ? slab(x, y, 40, 30, C.dusk) + L(`M${x + 14} ${y + 15} l7 8 l13 -17`, C.bluePale, 5) : i < 5 ? slab(x, y, 40, 30, C.yellow) + slab(x + 17, y, 8, 30, C.cream) : slab(x - 4, y - 4, 48, 38, C.red) + slab(x, y, 40, 30, C.yellow) + slab(x + 17, y, 8, 30, C.cream); });
    return {
        driver: bar(3) + role('THE DRIVER', C.red)
            + slab(640, 232, 268, 56, C.yellow) + eye(684, 260, 24, C.ink, C.yellow) + T(722, 269, 'WATCHING', 24, C.ink)
            + P([0, 590, 800, 590, 786, 654, 0, 654], C.blue) + T(30, 635, ASK, 36, C.cream) + P([0, 654, 486, 654, 483, 666, 0, 666], C.yellow) + P([486, 654, 786, 654, 783, 666, 483, 666], C.ink)
            + many(3, i => slab(26 + i * 336, 682, 322, 68, C.cream) + key(44 + i * 336, 694, KEYS[i]) + T(110 + i * 336, 726, SAY[i], 27, C.ink))
            + slab(26, 762, 344, 44, C.ink) + tag(32, 766, 36, 36, C.pale, 'S', 21, C.ink) + T(88, 792, '“Sorry, what?”', 21, C.cream) + T(270, 792, 'ONCE', 18, C.yellow)
            + goods() + slab(442, 838, 226, 44, C.red) + T(464, 869, '3 IN SIGHT', 25, C.cream)
            + tool(1250, 'C', 'COVER', 'HANDS', 1) + tool(1412, 'SPACE', 'LOOK!', '× 2', 1),
        nerves: R(0, 0, 1600, 900, C.redDark, 0, 'opacity=".45"') + P([0, 0, 420, 0, 0, 900], C.redDark, 'opacity=".7"') + P([1600, 0, 1600, 900, 1180, 900], C.redDark, 'opacity=".7"')
            + bar(4) + role('THE DRIVER', C.red)
            + P([680, 176, 1430, 146, 1402, 256, 652, 278], C.red) + T(1040, 243, 'TOO CLOSE', 84, C.cream, { a: 'middle', t: 'rotate(-2 1040 215)' })
            + slab(860, 292, 362, 44, C.ink) + T(1046, 322, '1 MORE THING TO OPEN', 21, C.yellow, { a: 'middle' })
            + O(800, 590, 196, C.redDark) + O(800, 590, 150, C.red) + O(800, 590, 104, C.ink) + heart(800, 596, 76, C.cream) + L(arc(800, 590, 173, -179, 179), C.yellow, 7)
            + slab(630, 802, 132, 52, C.yellow) + T(702, 836, 'CLICK', 26, C.ink, { a: 'middle' }) + slab(772, 802, 246, 52, C.ink) + T(900, 836, 'ON THE BEAT', 25, C.cream, { a: 'middle' })
            + T(1080, 562, 'NERVES', 26, C.cream) + many(8, i => slab(1076 + i * 42, 576, 34, 54, i < 5 ? C.yellow : C.ink)),
        officer: bar(3) + role('THE OFFICER', C.blue)
            + L('M636 398 v-22 h24 M712 376 h24 v22 M736 462 v22 h-24 M660 484 h-24 v-22', C.red, 9)
            + P([404, 376, 622, 376, 610, 420, 404, 420], C.red) + T(416, 407, 'IS THAT…?', 27, C.cream) + many(10, i => slab(420 + i * 19, 428, 14, 20, i < 6 ? C.red : C.ink))
            + slab(500, 566, 600, 66, C.blue) + tag(514, 575, 96, 48, C.yellow, 'CLICK', 21, C.ink) + T(638, 611, '“What’s in the bag?”', 32, C.cream) + O(800, 450, 4, C.cream)
            + P([0, 800, 470, 800, 449, 896, 0, 896], C.ink) + T(28, 834, 'QUESTIONS', 20, C.pale)
            + many(5, i => tag(26 + i * 82, 844, 70, 42, i < 2 ? C.dusk : i == 2 ? C.yellow : C.night, i < 2 ? '' : i + 1, 25, i == 2 ? C.ink : C.paleDark) + (i < 2 ? L(`M${52 + i * 82} 864 l11 12 l20 -24`, C.yellow, 7) : ''))
            + tool(1088, 'SPACE', 'SLAM', 'THE ROOF', 1) + tool(1250, 'R', 'AGAIN!', '9 s', .55) + tool(1412, 'C', 'BEND', 'LOW', 1),
        radio: R(0, 0, 1600, 900, C.ink, 0, 'opacity=".62"') + bar(3) + role('THE OFFICER', C.blue)
            + P([0, 330, 1600, 250, 1600, 620, 0, 660], C.blueDark) + P([0, 330, 1600, 250, 1600, 266, 0, 346], C.bluePale)
            + G('rotate(-2.2 800 460)', T(260, 398, 'ANSWER YOUR RADIO', 60, C.cream) + many(6, i => { const x = 330 + i * 172 + (i > 2 ? 22 : i == 2 ? 11 : 0), big = i == 2;
                return slab(x - (big ? 76 : 62), 512 - (big ? 76 : 60), big ? 136 : 112, big ? 152 : 120, i < 2 ? C.dusk : big ? C.yellow : C.cream) + arrow(x + 8, 512, big ? 50 : 36, CODE[i], i < 2 ? C.bluePale : C.ink); })
                + R(260, 612, 1080, 14, C.ink) + R(260, 612, 640, 14, C.yellow))
            + slab(640, 700, 150, 52, C.yellow) + T(720, 735, 'W A S D', 24, C.ink, { a: 'middle' }) + slab(800, 700, 160, 52, C.ink) + T(886, 735, 'REPEAT', 24, C.cream, { a: 'middle' }),
    };
})();

// ------------------------------------------------------------------------------------------ 2: paperwork
const paper = (() => {
    const PEN = '#1b3a9c', LINE = '#c9b98f', INK = '#24283f', hand = { f: F.hand }, form = { f: F.bevan }, small = { f: F.plain };
    const sheet = (x, y, w, h, c = C.cream) => R(x + 7, y + 9, w, h, C.ink, 2, 'opacity=".55"') + R(x, y, w, h, c, 2);
    const key = (x, y, s, w = 38) => R(x, y, w, 38, C.ink, 6) + T(x + w / 2, y + 26, s, w > 50 ? 17 : 21, C.cream, { ...small, a: 'middle' });
    const scrawl = (x, y, w, h, c) => L(`M${x + 2} ${y + h - 3} L${x + w * .35} ${y + 1} L${x + w * .4} ${y + h - 1} L${x + w * .72} ${y + 2} L${x + w * .75} ${y + h - 2} L${x + w - 1} ${y + 3}`, c, 5, 'stroke-linejoin="round" stroke-linecap="round"');
    const boxes = (x, y, k, full, w, c) => many(k, i => R(x + i * (w + 6), y, w, w, 'none', 0, `stroke="${INK}" stroke-width="2"`) + (i < full ? scrawl(x + i * (w + 6), y, w, w, c(i)) : ''));
    const stub = full => G('rotate(-1 800 50)', sheet(540, -10, 520, 104) + L('M700 -10 V94', LINE, 3, 'stroke-dasharray="4 7"') + T(620, 34, 'TIME', 15, INK, { ...form, a: 'middle' }) + T(620, 78, '1:48', 40, PEN, { ...form, a: 'middle' })
        + T(722, 34, 'SUSPICION', 15, INK, form) + boxes(722, 46, 10, full, 26, i => i < 6 ? PEN : C.red));
    const role = (s, c) => G('rotate(-2 120 46)', R(20, 24, 212, 48, C.ink, 2, 'opacity=".55"') + R(14, 18, 212, 48, c, 2) + T(120, 51, s, 22, C.cream, { ...form, a: 'middle' }));
    const sticky = (x, k, name, note, tilt, off) => G(`rotate(${tilt} ${x + 62} 800)`, sheet(x, 736, 126, 136, off ? '#c9b98f' : C.yellow) + T(x + 63, 784, name, 36, INK, { ...hand, a: 'middle' }) + T(x + 63, 812, note, 22, off ? INK : C.redDark, { ...hand, a: 'middle' }) + key(x + (k.length > 1 ? 25 : 44), 824, k, k.length > 1 ? 76 : 38));
    const stamp = (x, y, w, s, size, tilt, c = C.red) => G(`rotate(${tilt} ${x} ${y})`, R(x - w / 2, y - size * .85, w, size * 1.55, C.cream, 4) + R(x - w / 2 + 6, y - size * .85 + 6, w - 12, size * 1.55 - 12, 'none', 3, `stroke="${c}" stroke-width="5"`) + T(x, y + size * .29, s, size, c, { ...form, a: 'middle' }));
    const goods = () => G('rotate(1 860 830)', sheet(664, 768, 460, 110) + T(684, 800, 'EVIDENCE', 17, INK, form) + T(1104, 802, '3 in sight!', 25, C.red, { ...hand, a: 'end' }) + many(8, i => { const x = 684 + i * 53;
        return (i < 3 ? R(x, 828, 40, 30, 'none', 3, `stroke="${LINE}" stroke-width="3" stroke-dasharray="5 4"`) + L(`M${x + 4} 845 q8 -8 16 0 t16 0`, PEN, 4) : brick(x, 828, 40, 30, C.yellow, '#d18a00'))
            + (i > 4 ? `<ellipse cx="${x + 20}" cy="843" rx="28" ry="23" fill="none" stroke="${C.red}" stroke-width="4" transform="rotate(${i * 9 - 60} ${x + 20} 843)"/>` : ''); }));
    const beat = (x, k = 1) => ` L${x - 34} 720 l10 -14 l10 14 l8 0 l8 ${70 * k} l12 ${-160 * k} l12 ${120 * k} l8 -30 l14 0`;
    return {
        driver: stub(5) + role('THE DRIVER', C.red)
            + G('rotate(4 700 262)', sheet(622, 236, 186, 52) + T(715, 272, 'watching you!', 29, C.red, { ...hand, a: 'middle' })) + L('M616 260 q-24 -4 -40 -26 m-2 20 l2 -22 l20 6', C.cream, 5, 'stroke-linecap="round" stroke-linejoin="round"')
            + G('rotate(-1.6 300 700)', sheet(28, 520, 590, 356) + R(28, 520, 590, 44, C.blueDark, 2) + T(48, 551, 'ROADSIDE INTERVIEW', 21, C.cream, form) + T(598, 551, '3 of 5', 21, C.cream, { ...form, a: 'end' })
                + T(48, 608, ASK, 38, PEN, hand) + R(48, 624, 550, 12, LINE) + R(48, 624, 330, 12, C.red)
                + many(3, i => key(48, 652 + i * 54, KEYS[i]) + R(100, 658 + i * 54, 26, 26, 'none', 0, `stroke="${INK}" stroke-width="3"`) + T(144, 684 + i * 54, SAY[i], 37, INK, hand) + L(`M144 ${696 + i * 54} H598`, LINE, 2))
                + key(48, 818, 'S') + T(100, 846, '“Sorry, what?”', 29, '#6b6450', hand) + T(598, 846, 'once', 25, '#6b6450', { ...hand, a: 'end' }))
            + goods() + sticky(1290, 'C', 'Cover', 'hands down', -3) + sticky(1440, 'SPACE', 'Look!', '2 left', 3),
        nerves: R(0, 0, 1600, 900, C.ink, 0, 'opacity=".42"') + stub(8) + role('THE DRIVER', C.red) + stamp(1000, 246, 430, 'TOO CLOSE', 60, -5)
            + G('rotate(3 330 480)', sheet(230, 456, 250, 54) + T(355, 493, '1 more thing to open', 26, INK, { ...hand, a: 'middle' }))
            + R(0, 588, 1600, 262, C.ink, 0, 'opacity=".55"') + R(0, 576, 1600, 262, C.cream) + many(54, i => L(`M${i * 30} 600 V814`, '#e8b9a0', i % 5 ? 1 : 2.5)) + many(8, i => L(`M0 ${604 + i * 30} H1600`, '#e8b9a0', 1)) + many(54, i => O(i * 30 + 12, 588, 4, C.night) + O(i * 30 + 12, 826, 4, C.night))
            + L('M0 720' + beat(150) + beat(400, .9) + beat(640, 1.2) + ' L800 720', INK, 6, 'stroke-linejoin="round"') + L('M800 720' + beat(890) + beat(1130) + beat(1370) + ' L1600 720', '#c08a78', 5, 'stroke-linejoin="round"')
            + many(3, i => heart(890 + i * 240, 632, 17, C.red))
            + R(748, 584, 104, 246, 'none', 6, `stroke="${C.red}" stroke-width="7"`) + O(800, 720, 11, C.red) + key(757, 518, 'CLICK', 86) + G('rotate(-2 960 520)', sheet(856, 512, 236, 50) + T(974, 547, 'when it’s in the box', 27, INK, { ...hand, a: 'middle' }))
            + sheet(1240, 500, 320, 62) + T(1258, 540, 'NERVES', 18, INK, form) + boxes(1354, 516, 6, 4, 26, () => PEN),
        officer: stub(5) + role('THE OFFICER', C.blue)
            + `<path d="M640 392 C690 350 770 392 748 446 C728 496 640 494 626 446 C616 408 650 372 712 372" fill="none" stroke="${C.red}" stroke-width="9" stroke-linecap="round" stroke-dasharray="265 900"/>`
            + `<path d="M640 392 C690 350 770 392 748 446 C728 496 640 494 626 446 C616 408 650 372 712 372" fill="none" stroke="${C.cream}" stroke-width="3" stroke-dasharray="4 9" opacity=".7"/>`
            + G('rotate(-4 530 420)', sheet(438, 396, 172, 50) + T(524, 431, 'Is that…?!', 32, C.red, { ...hand, a: 'middle' }))
            + G('rotate(-2 260 700)', sheet(34, 552, 500, 330) + many(12, i => O(62 + i * 40, 566, 7, C.ink) + L(`M${62 + i * 40} 566 V538`, C.pale, 5, 'stroke-linecap="round"')) + many(5, i => L(`M34 ${636 + i * 54} H534`, '#b9c4e0', 2)) + L('M92 552 V882', '#e79a90', 2)
                + ['Dale Worthy', 'Goat yoga'].map((s, i) => T(110, 626 + i * 54, s, 34, '#6b6450', hand) + L(`M52 ${616 + i * 54} l10 12 l18 -26`, C.red, 6, 'stroke-linecap="round" stroke-linejoin="round"')).join('')
                + R(96, 694, 434, 48, C.yellow, 0, 'opacity=".75"') + T(63, 734, '3', 34, INK, { ...hand, a: 'middle' }) + T(110, 733, 'What’s in the bag?', 38, PEN, hand) + key(436, 699, 'CLICK', 82) + T(63, 788, '4', 32, '#8a8266', { ...hand, a: 'middle' }) + T(63, 842, '5', 32, '#8a8266', { ...hand, a: 'middle' }))
            + O(800, 450, 4, C.cream) + sticky(1138, 'SPACE', 'Slam', 'the roof', -2) + sticky(1290, 'R', 'Again!', 'wait 9 s', 2, true) + sticky(1440, 'C', 'Bend', 'low', -3),
        radio: R(0, 0, 1600, 900, C.ink, 0, 'opacity=".62"') + stub(5) + role('THE OFFICER', C.blue)
            + G('rotate(-1.5 800 480)', sheet(290, 250, 1020, 440) + R(290, 250, 1020, 70, C.blueDark, 2) + T(320, 300, 'DISPATCH IS CALLING', 36, C.cream, form) + T(1280, 298, 'repeat it back', 32, C.yellow, { ...hand, a: 'end' })
                + many(6, i => { const x = 334 + i * 160, big = i == 2; return R(x, 372, 132, 150, big ? C.yellow : 'none', 2, `stroke="${INK}" stroke-width="${big ? 7 : 3}"`) + arrow(x + 66, 447, big ? 50 : 40, CODE[i], i < 2 ? '#a79c7c' : PEN) + (i < 2 ? L(`M${x + 30} 456 l28 34 l54 -84`, C.red, 11, 'stroke-linecap="round" stroke-linejoin="round"') : ''); })
                + T(334, 588, 'TIME LEFT', 17, INK, form) + R(334, 600, 932, 18, LINE) + R(334, 600, 550, 18, C.red) + key(334, 636, 'W A S D', 100) + L('M290 690 H1310', C.night, 5, 'stroke-dasharray="6 10"')),
    };
})();

// ------------------------------------------------------------------------------------------ 3: part of the car
const dash = (() => {
    const f = { f: F.plain }, sw = { f: F.swank }, CHROME = C.pale, WOOD = '#6b3a17', WOOD2 = '#4b240e';
    const unit = (x, y, w, h, r = 16) => R(x - 6, y - 6, w + 12, h + 12, C.ink, r + 6) + R(x - 3, y - 3, w + 6, h + 6, CHROME, r + 3) + R(x, y, w, h, C.night, r);
    const wood = (x, y, w, h, r = 10) => R(x, y, w, h, WOOD, r) + many(Math.floor(h / 14), i => L(`M${x + 6} ${y + 10 + i * 14} q${w / 4} ${i % 2 ? 6 : -6} ${w / 2} 0 t${w / 2 - 12} 0`, WOOD2, 3));
    const key = (x, y, s, w = 36) => R(x, y, w, 36, C.yellow, 8) + T(x + w / 2, y + 25, s, w > 50 ? 17 : 21, C.ink, { ...f, a: 'middle' });
    const gauge = t => { const x = 800, y = 118, a = -80 + 160 * t, p = on(x, y, 74, a), l = on(x, y, 9, a - 90), r = on(x, y, 9, a + 90);
        return O(x, y - 4, 118, C.ink) + O(x, y - 4, 112, CHROME) + O(x, y - 4, 105, C.ink) + L(arc(x, y, 88, -80, 10), C.cream, 9) + L(arc(x, y, 88, 14, 46), C.yellow, 9) + L(arc(x, y, 88, 50, 80), C.red, 9)
            + many(9, i => { const d = -80 + i * 20; return L(`M${n(on(x, y, 80, d))} L${n(on(x, y, 70, d))}`, C.cream, 3); }) + P([...p, ...l, ...r], C.red) + O(x, y, 13, CHROME)
            + R(752, 144, 96, 42, C.cream, 5) + T(800, 176, '1:48', 32, C.ink, { ...f, a: 'middle' }) + R(734, 216, 132, 32, C.ink, 9) + R(737, 219, 126, 26, C.pale, 7) + T(800, 238, 'Suspicion', 20, C.ink, { ...f, a: 'middle' }); };
    const role = (s, c) => R(22, 20, 208, 50, C.ink, 25) + R(25, 23, 202, 44, CHROME, 22) + R(28, 26, 196, 38, c, 19) + T(126, 53, s, 21, C.cream, { ...sw, a: 'middle' });
    const rocker = (x, k, name, note, lit) => unit(x, 744, 124, 78, 12) + R(x + 6, 750, 112, 66, lit ? C.blueDark : C.dusk, 8) + O(x + 20, 764, 6, lit ? C.yellow : C.redDark) + T(x + 62, 780, name, 23, lit ? C.cream : C.pale, { ...f, a: 'middle' }) + T(x + 62, 805, note, 18, lit ? C.yellow : C.pale, { ...f, a: 'middle' }) + key(x + (k.length > 1 ? 24 : 44), 836, k, k.length > 1 ? 76 : 36);
    const say = (x, y, w, h, to, s, size, c = C.cream) => P([x + 40, y + h * .3, x + 40, y + h * .8, ...to], C.ink, `stroke="${C.ink}" stroke-width="10" stroke-linejoin="round"`) + R(x - 5, y - 5, w + 10, h + 10, C.ink, h / 2 + 5) + R(x, y, w, h, c, h / 2) + P([x + 40, y + h * .3, x + 40, y + h * .8, ...to], c) + T(x + w / 2, y + h / 2 + size * .36, s, size, C.ink, { ...f, a: 'middle' });
    const drum = (x, v, name, c, ink) => R(x, 790, 62, 62, c, 6) + R(x, 790, 62, 12, C.ink, 0, 'opacity=".28"') + R(x, 840, 62, 12, C.ink, 0, 'opacity=".28"') + T(x + 31, 837, v, 44, ink, { ...f, a: 'middle' }) + T(x + 31, 876, name, 18, C.cream, { ...f, a: 'middle' });
    const goods = () => unit(28, 776, 320, 112) + drum(48, 3, 'in sight', C.red, C.cream) + drum(157, 2, 'hidden', C.yellow, C.ink) + drum(266, 3, 'in river', C.blueDark, C.cream);
    return {
        driver: gauge(.47) + role('The Driver', C.red) + say(650, 272, 480, 66, [560, 334], ASK, 30) + eye(790, 372, 24, C.yellow, C.ink) + T(824, 381, 'Watching you', 25, C.yellow, { ...f, x: `stroke="${C.ink}" stroke-width="6" paint-order="stroke"` })
            + goods() + unit(400, 690, 850, 198) + wood(400, 690, 850, 198, 16) + R(424, 706, 802, 42, C.cream, 6) + many(41, i => L(`M${440 + i * 19} 712 v${i % 5 ? 10 : 18}`, C.ink, 2)) + R(902, 702, 7, 50, C.red) + T(440, 745, 'time to answer', 17, C.ink, f)
            + many(3, i => R(424 + i * 270, 764, 262, 60, C.ink, 9) + R(427 + i * 270, 766, 256, 53, C.cream, 8) + key(438 + i * 270, 774, KEYS[i]) + T(580 + i * 270, 802, SAY[i], 27, C.ink, { ...f, a: 'middle' }))
            + key(566, 838, 'S') + T(616, 864, '“Sorry, what?”  Works once', 24, C.cream, f)
            + rocker(1300, 'C', 'Cover', 'hands', true) + rocker(1450, 'SPACE', 'Look!', '2 left', true),
        nerves: R(0, 0, 1600, 900, C.redDark, 0, 'opacity=".4"') + gauge(.78) + role('The Driver', C.red)
            + unit(610, 274, 380, 74, 14) + P([650, 328, 674, 288, 698, 328], C.yellow) + T(674, 324, '!', 28, C.ink, { ...f, a: 'middle' }) + T(836, 326, 'TOO CLOSE', 42, C.redPale, { ...f, a: 'middle' })
            + O(800, 610, 214, C.ink) + O(800, 610, 207, CHROME) + O(800, 610, 196, C.ink) + L(arc(800, 610, 166, -120, -24), C.paleDark, 16) + L(arc(800, 610, 166, 24, 120), C.paleDark, 16) + L(arc(800, 610, 166, -20, 20), C.yellow, 30)
            + many(13, i => L(`M${n(on(800, 610, 150, -120 + i * 20))} L${n(on(800, 610, 136, -120 + i * 20))}`, C.cream, 4)) + P([...on(800, 610, 158, -34), ...on(800, 610, 12, -124), ...on(800, 610, 12, 56)], C.red) + O(800, 610, 66, C.ink) + heart(800, 614, 50, C.redPale)
            + key(690, 736, 'CLICK', 80) + T(782, 762, 'in the yellow', 24, C.cream, f)
            + unit(1080, 560, 300, 100) + T(1104, 594, 'Nerves', 24, C.cream, f) + many(8, i => R(1104 + i * 32, 608, 24, 34, i < 5 ? C.yellow : C.dusk, 4)) + unit(220, 560, 300, 100) + T(370, 600, '1 more thing', 28, C.cream, { ...f, a: 'middle' }) + T(370, 636, 'they can open', 24, C.pale, { ...f, a: 'middle' }),
        officer: gauge(.47) + role('The Officer', C.blue)
            + O(686, 431, 70, 'none', `stroke="${C.ink}" stroke-width="20" opacity=".8"`) + L(arc(686, 431, 70, 0, 200), C.red, 12) + many(24, i => L(`M${n(on(686, 431, 58, i * 15))} L${n(on(686, 431, 50, i * 15))}`, C.cream, 3)) + unit(430, 404, 158, 52, 12) + T(509, 440, 'Is that…?', 29, C.redPale, { ...f, a: 'middle' })
            + O(800, 450, 4, C.cream) + say(570, 560, 490, 64, [540, 660], '', 30) + key(588, 574, 'CLICK', 80) + T(870, 603, 'What’s in the bag?', 32, C.ink, { ...f, a: 'middle' })
            + unit(28, 776, 400, 112) + wood(28, 776, 400, 112, 16) + T(52, 812, 'Questions', 25, C.cream, sw) + many(5, i => O(76 + i * 76, 850, 27, C.ink) + O(76 + i * 76, 850, 23, i < 2 ? C.yellow : i == 2 ? C.cream : C.dusk) + (i < 2 ? L(`M${65 + i * 76} 851 l8 9 l15 -19`, C.ink, 6) : T(76 + i * 76, 859, i + 1, 25, i == 2 ? C.ink : C.pale, { ...f, a: 'middle' })))
            + rocker(1150, 'SPACE', 'Slam', 'the roof', true) + rocker(1300, 'R', 'Again!', '9 s', false) + rocker(1450, 'C', 'Bend', 'low', true),
        radio: R(0, 0, 1600, 900, C.ink, 0, 'opacity=".62"') + gauge(.47) + role('The Officer', C.blue)
            + L('M1330 560 q70 20 60 70 t-40 60 q-40 40 20 70 t60 90 q0 40 20 60', C.ink, 26) + L('M1330 560 q70 20 60 70 t-40 60 q-40 40 20 70 t60 90 q0 40 20 60', CHROME, 14, 'stroke-dasharray="9 5"')
            + unit(270, 284, 1060, 400, 26) + wood(270, 284, 1060, 400, 26) + R(300, 312, 700, 74, C.ink, 10) + T(326, 363, 'ANSWER YOUR RADIO', 42, C.bluePale, f) + R(1026, 312, 274, 74, C.cream, 10) + many(12, i => L(`M${1046 + i * 21} 322 v${i % 3 ? 12 : 22}`, C.ink, 3)) + R(1186, 316, 7, 66, C.red) + T(1046, 376, 'time left', 18, C.ink, f)
            + many(6, i => { const x = 306 + i * 167, big = i == 2; return R(x, 416, 154, 154, C.ink, 18) + R(x + 7, 423, 140, 140, i < 2 ? C.blueDark : big ? C.yellow : C.cream, 13) + arrow(x + 77, 493, big ? 52 : 42, CODE[i], i < 2 ? C.bluePale : C.ink); })
            + key(620, 612, 'W A S D', 110) + T(748, 640, 'repeat the code', 27, C.cream, f),
    };
})();
const LOOKS = { '1-poster': poster, '2-paperwork': paper, '3-dashboard': dash }, BEHIND = { driver: 'driver', nerves: 'driver', officer: 'officer', radio: 'officer' };
if (typeof module != 'undefined') module.exports = { LOOKS, BEHIND };

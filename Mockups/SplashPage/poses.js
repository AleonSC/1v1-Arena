// Key drawings. Angles are absolute: 0 forward, 90 down, -90 up. N is the arm or leg nearest us.
const pose = o => ({ t: 0, b: 8, ht: 0, tw: .75, hw: 1, face: 'set', aN: [110, -20], aF: [60, -40], lN: [118, 122, 8], lF: [46, 100, 0], zN: 1, zF: 1, zlN: 1, zlF: 1, lenN: 1, lenF: 1, legN: 1, legF: 1, rot: 0, ...o });
const H = {
  idle: pose({ t: 10, b: 12, ht: 4, tw: .7, aN: [128, -42], aF: [66, -38], lN: [122, 116, 6], lF: [44, 102, 0] }),
  idle2: pose({ t: 13, b: 14, ht: 5, tw: .7, aN: [132, -36], aF: [70, -34], lN: [126, 113, 6], lF: [39, 106, 0] }),
  dash: pose({ t: 46, b: 8, ht: 22, tw: .5, aN: [172, 196], aF: [160, 184], lN: [140, 172, 70], lF: [28, 118, 20], face: 'grit' }),
  kickWind: pose({ t: 24, b: 14, ht: 4, tw: -.2, aN: [40, -60], aF: [150, 60], lN: [150, 196, 100], lF: [62, 112, 0], face: 'grit' }),
  kick: pose({ t: -34, b: -14, ht: -4, tw: .7, aN: [172, 196], aF: [92, -40], lN: [-10, -16, -52], lF: [84, 104, 0], legN: 1.18, zlN: 1.5, face: 'shout', over: 1 }),
  kickEnd: pose({ t: -8, b: 6, ht: 8, tw: -.6, aN: [60, 120], aF: [170, 130], lN: [58, 84, 20], lF: [108, 104, 4], zlN: 1.15, face: 'grit' }),
  jabWind: pose({ t: 6, b: 6, ht: 6, tw: .9, aN: [160, -10], aF: [70, -40], face: 'grit' }),
  jabN: pose({ t: 26, b: 14, ht: 2, tw: -.85, aN: [-2, -4], aF: [120, -50], lenN: 1.16, zN: 1.55, lN: [146, 136, 34], lF: [34, 100, 0], face: 'shout' }),
  jabF: pose({ t: 20, b: 10, ht: 4, tw: .95, aN: [140, -40], aF: [4, -6], lenF: 1.16, zF: 1.4, lN: [138, 128, 24], lF: [34, 104, 0], face: 'shout' }),
  upWind: pose({ t: 44, b: 22, ht: -4, tw: .2, aN: [118, 92], aF: [40, -20], lN: [92, 158, 40], lF: [12, 122, 0], face: 'grit' }),
  up: pose({ t: -10, b: -20, ht: -24, tw: -.6, aN: [-74, -86], aF: [122, 96], lenN: 1.1, zN: 1.7, lN: [104, 128, 66], lF: [24, 122, 50], face: 'shout' }),
  fall: pose({ t: 12, b: 10, ht: 6, tw: .6, aN: [200, 230], aF: [-20, -50], lN: [84, 130, 40], lF: [40, 112, 30] }),
  axeWind: pose({ t: -14, b: -10, ht: 22, tw: .5, aN: [170, 210], aF: [20, -30], lN: [-66, -84, -120], lF: [100, 150, 60], legN: 1.05, zlN: 1.2, face: 'grit', over: 1 }),
  axe: pose({ t: 22, b: 20, ht: 20, tw: .4, aN: [206, 226], aF: [186, 214], lN: [52, 62, 40], lF: [128, 196, 96], legN: 1.15, zlN: 1.55, face: 'shout', over: 1 }),
  land: pose({ t: 40, b: 20, ht: -10, tw: .5, aN: [196, 214], aF: [60, 84], lN: [96, 168, 50], lF: [8, 120, 0] }),
  charge: pose({ t: 6, b: 14, ht: 10, tw: 1, aN: [170, 14], aF: [36, -24], lN: [138, 112, 4], lF: [34, 100, 0], face: 'grit' }),
  bigPunch: pose({ t: 40, b: 14, ht: -8, tw: -1, aN: [2, 0], aF: [196, 216], lenN: 1.24, zN: 2.6, lN: [152, 150, 40], lF: [18, 96, 0], face: 'shout' }),
  proud: pose({ t: 0, b: -4, ht: -4, tw: .8, aN: [104, 86], aF: [78, 66], lN: [104, 98, 0], lF: [74, 92, 0] }),
};
const G = {
  idle: pose({ t: 20, b: 16, ht: -4, tw: .72, aN: [124, 66], aF: [52, 6], lN: [126, 108, 0], lF: [40, 104, 0] }),
  idle2: pose({ t: 24, b: 18, ht: -4, tw: .72, aN: [120, 72], aF: [56, 12], lN: [130, 105, 0], lF: [35, 108, 0] }),
  head: pose({ t: -26, b: -18, ht: -34, tw: .4, aN: [60, 26], aF: [-6, -34], lN: [118, 106, 0], lF: [58, 84, -18], face: 'hurt' }),
  gut: pose({ t: 40, b: 34, ht: 30, tw: .3, aN: [40, 60], aF: [20, 40], lN: [104, 128, 20], lF: [30, 96, -10], face: 'hurt' }),
  air: pose({ t: -74, b: -22, ht: -100, tw: .3, aN: [30, 60], aF: [-20, 10], lN: [44, 78, 40], lF: [10, 58, 20], face: 'hurt' }),
  fly: pose({ t: 52, b: 26, ht: 40, tw: .3, aN: [-6, 10], aF: [-20, -6], lN: [16, 40, 10], lF: [-6, 14, -20], face: 'hurt' }),
  down: pose({ t: -86, b: -4, ht: -84, tw: .3, aN: [150, 178], aF: [60, 20], lN: [-24, 60, 10], lF: [6, 24, -40], face: 'hurt' }),
  slamWind: pose({ t: -20, b: -14, ht: 4, tw: .5, aN: [-116, -62], aF: [-92, -50], lN: [120, 108, 0], lF: [40, 84, -20], face: 'shout', zN: 1.2 }),
  slam: pose({ t: 44, b: 30, ht: 10, tw: .2, aN: [38, 64], aF: [30, 56], lenN: 1.1, zN: 1.5, zF: 1.3, lN: [140, 120, 20], lF: [20, 104, 0], face: 'shout' }),
};
const NUM = Object.keys(H.idle).filter(k => typeof H.idle[k] === 'number');
function mix(a, b, t) { if (t >= 1) return b; const o = { ...b }; for (const k of NUM) o[k] = lerp(a[k], b[k], t); for (const k of ['aN', 'aF', 'lN', 'lF']) o[k] = b[k].map((v, i) => lerp(a[k][i], v, t)); return o; }

// The 55 colours everything ends up in, and the table that finds the nearest one.
const HEX = {
  floor: '7f838c', ink: '20222a', red: 'a8232f', grey1: '373a44', grey2: '565a66', brown: '5a3a34', black: '0b0a12', night: '1b1830',
  navy: '2c2a4a', rust: '74401f', slate3: '6b7391', skin3: '8a5e50', slate2: '454a6b', maroon: '3a1420', silver: 'c9d2dc', wine: '6e1a2c',
  white: 'fbf7ee', tan: 'c98a42', stone: 'b0a893', umber: '4a2614', steel: '98a3b8', skin2: 'bb8a72', scarlet: 'dd3a3a', leather: 'a3622c',
  violet0: '3b1a66', sand: 'd9cdb0', blue0: '1d2c78', violet1: '6c2fa6', blue1: '2f51c4', gold: 'e6b566', pine: '173a2c', violet2: 'a05ae0',
  butter: 'f7de8c', orange: 'd97516', amber: 'f7a81f', skin0: 'ffe6c4', green0: '1f6b3a', plum: '7a1a5c', teal1: '15648c', green1: '37a046',
  pink1: 'f26cb0', blue2: '5a83f0', teal0: '0e3a56', pink0: 'c23a8c', skin1: 'ffc99a', coral: 'f56a4f', lime: '7bcf4a', yellow: 'ffd23c',
  teal2: '1f94c9', peach: 'ff9d6b', pink2: 'ffb0d2', lime2: 'c5ec6a', ice: 'a6ecf5', sky: '4cc4ee', lilac: 'd49bf5',
};
const NAMES = Object.keys(HEX);
const P = Object.fromEntries(NAMES.map((n, i) => [n, i])); // name -> number
const RGB = NAMES.map(n => [0, 2, 4].map(i => parseInt(HEX[n].substr(i, 2), 16) / 255));

function oklab([r, g, b]) {
  const f = c => c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4;
  r = f(r); g = f(g); b = f(b);
  const l = Math.cbrt(.4122 * r + .5363 * g + .0815 * b), m = Math.cbrt(.2119 * r + .6807 * g + .1074 * b), s = Math.cbrt(.0883 * r + .2817 * g + .63 * b);
  return [.2105 * l + .7936 * m - .0041 * s, 1.978 * l - 2.4286 * m + .4506 * s, .0259 * l + .7828 * m - .8087 * s];
}

/** A cube of N x N x N colours, each already the nearest of the 55. */
function makeLut(N = 40) {
  const lab = RGB.map(oklab), out = new Uint8Array(N ** 3 * 4);
  for (let b = 0, k = 0; b < N; b++) for (let g = 0; g < N; g++) for (let r = 0; r < N; r++, k += 4) {
    const c = oklab([r / (N - 1), g / (N - 1), b / (N - 1)]);
    let best = 0, bd = 9;
    for (let i = 0; i < lab.length; i++) {
      const d = (c[0] - lab[i][0]) ** 2 * 1.1 + ((c[1] - lab[i][1]) ** 2 + (c[2] - lab[i][2]) ** 2) * 1.6;
      if (d < bd) { bd = d; best = i; }
    }
    for (let j = 0; j < 3; j++) out[k + j] = Math.round(RGB[best][j] * 255);
    out[k + 3] = 255;
  }
  return out;
}

/** The same random numbers every time. */
function dice(seed) {
  return () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
}

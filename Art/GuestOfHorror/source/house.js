// The house: rooms, doors, furniture, where things can lie, and the locked cameras. Metres, x to the east and z to the south.
(function (root) {
  const ROOMS = {
    hall: { n: 'Hall', x: 8, z: 10, w: 12, d: 10, h: 5.4 },
    kitchen: { n: 'Kitchen', x: 0, z: 10, w: 8, d: 10, h: 3.3 },
    study: { n: 'Study', x: 20, z: 10, w: 8, d: 10, h: 3.6 },
    west: { n: 'West passage', x: 0, z: 7, w: 14, d: 3, h: 3.2 },
    east: { n: 'East passage', x: 14, z: 7, w: 14, d: 3, h: 3.2 },
    green: { n: 'Greenhouse', x: 0, z: 0, w: 8, d: 7, h: 3.8 },
    sewing: { n: 'Sewing room', x: 8, z: 0, w: 5, d: 7, h: 3, safe: true },
    bedroom: { n: 'Bedroom', x: 13, z: 0, w: 7, d: 7, h: 3.3 },
    nursery: { n: 'Nursery', x: 20, z: 0, w: 8, d: 7, h: 3.2 },
  };
  // a and b are the rooms on either side: a to the north or west, b to the south or east
  const DOORS = [
    { a: 'west', b: 'hall', x: 11, z: 10 }, { a: 'east', b: 'hall', x: 17, z: 10 }, { a: 'kitchen', b: 'hall', x: 8, z: 15, v: 1 }, { a: 'hall', b: 'study', x: 20, z: 15, v: 1 },
    { a: 'west', b: 'kitchen', x: 4, z: 10 }, { a: 'east', b: 'study', x: 24.5, z: 10 }, { a: 'west', b: 'east', x: 14, z: 8.5, v: 1 }, { a: 'green', b: 'west', x: 2.4, z: 7 },
    { a: 'sewing', b: 'west', x: 10.2, z: 7 }, { a: 'bedroom', b: 'east', x: 16.5, z: 7 }, { a: 'nursery', b: 'east', x: 22.2, z: 7 }, { a: 'bedroom', b: 'nursery', x: 20, z: 3.6, v: 1 }, { a: 'green', b: 'sewing', x: 8, z: 3.6, v: 1 },
  ].map((d, i) => ({ id: i, lock: 0, ...d }));
  const EXIT = { x: 14, z: 20, room: 'hall' };
  // kind, x, z, width, depth, height, turn (the front looks 0 south, 1 east, 2 north, 3 west). soft: no one bumps into it
  const F = (k, x, z, w, d, h, r = 0, o = {}) => ({ k, x, z, w, d, h, r, ...o });
  const THINGS = {
    hall: [F('stairs', 14, 12.1, 3.4, 4.2, 2.1), F('column', 10.3, 14.7, .7, .7, 5.4), F('column', 17.7, 14.7, .7, .7, 5.4), F('sofa', 8.75, 18.3, 1, 2, .9, 1), F('vase', 19.3, 12, .8, .8, 1.5), F('clock', 8.5, 11.5, .7, .9, 2.3, 1), F('armor', 19.4, 17.6, .7, .7, 2, 3), F('rug', 14, 16.9, 2.6, 5.6, 0, 0, { soft: 1, t: 'carpet' })],
    kitchen: [F('stove', .55, 13, 1.1, 2.2, 1, 1), F('counter', .45, 16.4, .9, 3.2, .95, 1), F('ktable', 4.5, 15.6, 1.5, 3, .9), F('larder', 7.4, 11.4, 1, 1.4, 2.1, 3), F('sink', 3.6, 19.55, 3, .9, .95, 2), F('meat', 1.6, 18.2, .5, .5, 2.6, 0, { soft: 1 }), F('meat', 6.6, 18.6, .5, .5, 2.6, 0, { soft: 1 }), F('crate', 7.3, 19.3, .9, .9, .8)],
    study: [F('desk', 24.6, 15.4, 2.3, 1.2, .8, 2), F('books', 27.68, 13, .64, 4.2, 2.7, 3), F('books', 27.68, 17.9, .64, 3.2, 2.7, 3), F('books', 22.6, 19.68, 3.6, .64, 2.7, 2), F('globe', 21.1, 11.2, .8, .8, 1.2), F('armchair', 21.1, 18, .95, .95, 1, 1), F('rug', 24.3, 15.6, 4.6, 4, 0, 0, { soft: 1, t: 'persian' })],
    west: [F('console', 7, 7.35, 1.5, .5, .85), F('clock', .5, 8.5, .6, .8, 2.3, 1), F('armor', 13.3, 9.55, .6, .6, 2, 2), F('rug', 7, 8.6, 12, 1.4, 0, 0, { soft: 1, t: 'runner' })],
    east: [F('statue', 27.3, 8.5, .9, .9, 2.1, 3), F('console', 19.5, 7.35, 1.5, .5, .85), F('chair', 20.3, 9.55, .6, .6, 1, 2), F('rug', 20.6, 8.6, 11.6, 1.4, 0, 0, { soft: 1, t: 'runner' })],
    green: [F('bed2', 4.2, 2.9, 3, 1.1, .7), F('bed2', .65, 3, 1.1, 3.6, .7), F('tree', 6.6, 5.5, .9, .9, 3), F('bed2', 4.2, .6, 5, 1, .7), F('pots', 5.2, 6.5, 1.2, .7, .8), F('pots', .7, 6.2, .7, .7, .8)],
    sewing: [F('machine', 12.35, 2.2, .9, 1.7, 1, 3), F('wardrobe', 10.6, .45, 2, .8, 2.1), F('candle', 8.7, 5.9, .5, .5, 1.5), F('armchair', 12.3, 5.4, .95, .95, 1, 3), F('dummy', 8.7, 1, .5, .5, 1.6, 1), F('rug', 10.4, 3.9, 2.4, 2.8, 0, 0, { soft: 1, t: 'persian' })],
    bedroom: [F('bed', 15.6, 1.5, 2.1, 2.7, 1), F('vanity', 18.6, .42, 1.5, .7, .8), F('wardrobe', 13.45, 4.8, .8, 1.9, 2.2, 1), F('chair', 18.6, 1.3, .5, .5, 1, 2), F('chest', 19.4, 6.2, .8, 1.1, .6, 3), F('rug', 16.8, 4.2, 3, 2.4, 0, 0, { soft: 1, t: 'persian' })],
    nursery: [F('cot', 26.9, 1.5, 1.2, 1.9, 1.1), F('horse', 23, 2, .6, 1.3, 1.1, 0), F('dollhouse', 24.3, .5, 1.5, .8, 1.5), F('shelf', 27.65, 4.9, .6, 2, 1.5, 3), F('chest', 25.3, 6.5, 1.3, .7, .6, 2), F('blocks', 24.9, 4, .6, .6, .5), F('rug', 24, 3.8, 3.2, 2.8, 0, 0, { soft: 1, t: 'round' })],
  };
  // where a key, a box of rounds or a tonic can lie: x, z, height
  const SPOTS = {
    green: [[6, 2.9, .1], [2.2, 1.6, .1], [4.2, 4.1, .1]], bedroom: [[17.5, .9, .1], [14.1, 3.3, .1], [18.5, 5.9, .1]], nursery: [[25.7, 1.6, .1], [21, 1, .1], [26.5, 5.9, .1]],
    kitchen: [[6.3, 11.6, .1], [1.5, 15, .1], [5.4, 18.4, .1]], study: [[26.5, 15.4, .1], [22, 12.2, .1], [26.3, 11.2, .1]], sewing: [[11, 1.6, .1]], west: [[12.4, 7.7, .1]], east: [[26.2, 9.4, .1]], hall: [[18.6, 11.2, .1]],
  };
  const KEYROOMS = ['green', 'bedroom', 'nursery', 'kitchen', 'study'], KEYS = ['Brass key', 'Silver key', 'Bone key'];
  // the locked cameras: from, at, field of view, and the piece of floor they're for. The last one in a room takes what's left
  const C = (fx, fy, fz, ax, ay, az, fov, zone) => ({ p: [fx, fy, fz], a: [ax, ay, az], fov, zone });
  const CAMS = {
    hall: [C(14, 4.5, 11.2, 14, .2, 17.6, 62, [10.8, 15.9, 17.2, 20]), C(19.5, 4.2, 19.5, 10.8, .2, 13, 56, [8, 10, 12.2, 20]), C(8.5, 4.4, 19.5, 17, .2, 13.2, 58)],
    kitchen: [C(7.6, 3.05, 12.6, 2.6, 0, 17.6, 66, [0, 14.9, 8, 20]), C(.5, 2.95, 17.6, 5.2, .3, 11.4, 62)],
    study: [C(20.5, 3.1, 19.2, 25.2, .2, 14.2, 64, [20, 10, 28, 14.1]), C(27.1, 3.2, 10.5, 23, .1, 17, 64)],
    west: [C(.5, 2.5, 7.5, 6, .5, 8.7, 54, [2.4, 7, 6.6, 10]), C(9.4, 2.95, 7.25, 13.4, .2, 9, 58, [11.6, 7, 14, 10]), C(13.5, 2.8, 7.4, 8.2, .3, 8.9, 52)],
    east: [C(27.5, 2.6, 9.6, 22, .5, 8.4, 54, [21, 7, 25.4, 10]), C(18.6, 2.95, 7.25, 14.6, .2, 9, 58, [14, 7, 16.6, 10]), C(14.5, 2.9, 9.6, 19, .3, 8.3, 54)],
    green: [C(7.5, 3.4, .5, 3, .1, 4.7, 62, [0, 3.5, 6.5, 7]), C(.5, 3.3, 6.6, 5, .1, 2.5, 66)],
    sewing: [C(12.7, 2.75, .6, 9.7, .2, 4.9, 66, [8, 3.4, 13, 7]), C(12.6, 2.7, 6.6, 9.6, .3, 2.2, 66)],
    bedroom: [C(13.4, 2.95, 6.6, 17.6, .2, 2.6, 62, [14.6, 0, 20, 4]), C(19.6, 2.95, .5, 15.7, .1, 3.9, 68)],
    nursery: [C(27.5, 2.85, 6.6, 23.2, .2, 2.4, 62, [20, 0, 28, 4.1]), C(20.4, 2.85, .5, 24.2, .1, 5, 62)],
  };
  // what each room is made of (for view.js): wall, floor, ceiling, and the lamps: x, y, z, colour, strength, reach
  const LOOK = {
    hall: { wall: 'damask', floor: 'check', top: 'beams', L: [[14, 3.7, 16.4, 0xffb668, 34, 15, 'chandelier'], [8.3, 2.3, 13.3, 0xff9a48, 7, 7, 'sconce', 1], [19.7, 2.3, 13.3, 0xff9a48, 7, 7, 'sconce', 3]], moon: [14, 5, 24, 14, 0, 15], win: [[11, 20, 2], [17, 20, 2]] },
    kitchen: { wall: 'tile', floor: 'slab', top: 'plaster', L: [[4.5, 2.35, 15.4, 0xffc27a, 17, 11, 'lamp'], [.9, 1.15, 13, 0xff5a20, 6, 5, 'fire'], [5.9, 2.6, 10.4, 0x8fb0c8, 3, 5]], moon: [3.4, 4.6, 24, 4, 0, 14], win: [[2.4, 20, 2], [5.4, 20, 2]] },
    study: { wall: 'panel', floor: 'plank', top: 'beams', L: [[24.1, 1.35, 15.3, 0x9be08a, 9, 8, 'desklamp'], [20.3, 2, 12.6, 0xff9a48, 9, 8, 'sconce', 1], [26, 2.9, 18.6, 0xffa050, 7, 8]], win: [] },
    west: { wall: 'stripe', floor: 'plank', top: 'plaster', L: [[2.2, 2, 9.75, 0xff9a48, 4.6, 7, 'sconce', 2], [7, 1.35, 7.35, 0xffb060, 8, 8, 'candles'], [12.4, 2, 9.75, 0xff9a48, 4.6, 7, 'sconce', 2]], win: [] },
    east: { wall: 'stripe', floor: 'plank', top: 'plaster', L: [[15.4, 2, 9.75, 0xff9a48, 4.6, 7, 'sconce', 2], [19.5, 1.35, 7.35, 0xffb060, 8, 8, 'candles'], [26, 2, 9.75, 0xff9a48, 4.6, 7, 'sconce', 2]], win: [] },
    green: { wall: 'brick', floor: 'stone', top: 'glass', L: [[4.2, 2.5, 3.4, 0xffd890, 17, 10, 'lamp'], [7.7, 2, 1.3, 0xff9a48, 5, 6, 'sconce', 3], [.6, 2.4, .6, 0x5f90b0, 8, 8]], moon: [-3, 7.5, 2, 4.5, 0, 4], win: [[2, 0, 0], [4.2, 0, 0], [6.4, 0, 0]] },
    sewing: { wall: 'rose', floor: 'plank', top: 'plaster', L: [[8.7, 1.75, 5.9, 0xffc070, 13, 9, 'candle'], [12.2, 1.5, 2.9, 0xffa858, 5, 5], [10.6, 2.5, 3, 0xffb878, 2, 6]], win: [] },
    bedroom: { wall: 'rose', floor: 'plank', top: 'plaster', L: [[18.6, 1.3, .5, 0xffa858, 8, 8, 'candles'], [13.25, 2, 3.1, 0xff9a48, 7, 7, 'sconce', 1], [17, 2.9, 4.6, 0x8a7aa8, 2, 7]], moon: [17.8, 5.2, -4.5, 17, 0, 4], win: [[17.35, 0, 0]] },
    nursery: { wall: 'stars', floor: 'plank', top: 'plaster', L: [[27.5, 1.75, 4.5, 0xffb878, 4.5, 8, 'candles'], [20.25, 2, 1.9, 0xff9a48, 6, 7, 'sconce', 1], [23.5, 2.8, 4, 0x7890b8, 2, 7]], moon: [22.4, 5.4, -4.5, 23.4, 0, 4], win: [[22, 0, 0], [26.6, 0, 0]] },
  };
  const api = { ROOMS, DOORS, EXIT, THINGS, SPOTS, KEYROOMS, KEYS, CAMS, LOOK };
  if (typeof module !== 'undefined') module.exports = api; else root.HOUSE = api;
})(this);

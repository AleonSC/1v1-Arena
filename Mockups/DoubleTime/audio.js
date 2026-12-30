// Five of the songs are made here, note by note; the sixth is a recording (see Tape). A made song is five little parts per bar, one sixteenth at a time.
'use strict';
const hz = m => 440 * Math.pow(2, (m - 69) / 12);

class Band {
  constructor(ctx) {
    this.c = ctx;
    this.out = ctx.createGain(); this.out.gain.value = .8;
    const comp = ctx.createDynamicsCompressor();
    comp.threshold.value = -14; comp.ratio.value = 5; comp.attack.value = .004; comp.release.value = .16;
    const room = ctx.createGain(); room.gain.value = .75; // headroom, so the loudest hits don't clip
    this.out.connect(comp).connect(room).connect(ctx.destination);
    // the band goes through a tape that can be stopped with a finger; shots and falls don't
    this.tape = ctx.createDelay(1); this.tape.delayTime.value = 0; this.fade = ctx.createGain(); this.tape.connect(this.fade).connect(this.out);
    this.bus = ctx.createGain(); this.bus.connect(this.tape); this.sfx = ctx.createGain(); this.sfx.connect(this.out);
    // room
    const n = ctx.sampleRate * 1.5 | 0, ir = ctx.createBuffer(2, n, ctx.sampleRate);
    for (let k = 0; k < 2; k++) { const d = ir.getChannelData(k); for (let i = 0; i < n; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / n, 3.2); }
    const cv = ctx.createConvolver(); cv.buffer = ir;
    this.wet = ctx.createGain(); this.wet.gain.value = .22; this.wet.connect(cv).connect(this.tape);
    // amp for the electric guitar
    const ws = ctx.createWaveShaper(), cu = new Float32Array(1024);
    for (let i = 0; i < 1024; i++) { const x = i / 512 - 1; cu[i] = Math.tanh(x * 9) * .8; }
    ws.curve = cu; ws.oversample = '2x';
    this.amp = ctx.createGain(); this.amp.gain.value = .5;
    const cab = ctx.createBiquadFilter(); cab.type = 'lowpass'; cab.frequency.value = 3600;
    const hp = ctx.createBiquadFilter(); hp.type = 'highpass'; hp.frequency.value = 90;
    const ag = ctx.createGain(); ag.gain.value = .2;
    this.amp.connect(ws).connect(cab).connect(hp).connect(ag).connect(this.bus); ag.connect(this.wet);
    const m = ctx.sampleRate; this.noise = ctx.createBuffer(1, m, m);
    const d = this.noise.getChannelData(0); for (let i = 0; i < m; i++) d[i] = Math.random() * 2 - 1;
    this.str = {};
  }
  g(t, v, a, d, to = this.bus, wet = 0) {
    const g = this.c.createGain(); g.gain.setValueAtTime(.0001, t); g.gain.linearRampToValueAtTime(v, t + a);
    g.gain.exponentialRampToValueAtTime(.0001, t + a + d); g.connect(to);
    if (wet) { const w = this.c.createGain(); w.gain.value = wet; g.connect(w).connect(this.wet); }
    return g;
  }
  o(type, f, t, d, to, det = 0) { const o = this.c.createOscillator(); o.type = type; o.frequency.setValueAtTime(f, t); o.detune.value = det; o.connect(to); o.start(t); o.stop(t + d); return o; }
  f(type, f, q, to) { const b = this.c.createBiquadFilter(); b.type = type; b.frequency.value = f; b.Q.value = q; b.connect(to); return b; }
  n(t, d, to) { const s = this.c.createBufferSource(); s.buffer = this.noise; s.loop = true; s.connect(to); s.start(t, Math.random() * .8); s.stop(t + d); }
  kick(t, v = .9, a = 150, b = 44, d = .28) { const g = this.g(t, v, .002, d), o = this.o('sine', a, t, d + .05, g); o.frequency.exponentialRampToValueAtTime(b, t + .09); this.n(t, .015, this.f('highpass', 2500, .5, this.g(t, v * .25, .001, .014))); }
  snare(t, v = .5, tone = 190, d = .16) { this.n(t, d + .05, this.f('highpass', 1300, .6, this.g(t, v, .001, d, this.bus, .3))); this.o('triangle', tone, t, .12, this.g(t, v * .7, .001, .08)); }
  hat(t, v = .16, d = .04, f = 8000) { this.n(t, d + .03, this.f('highpass', f, .8, this.g(t, v, .001, d))); }
  ride(t, v = .12) { this.n(t, .4, this.f('bandpass', 7600, 1.4, this.g(t, v, .001, .32))); this.o('square', 5230, t, .3, this.g(t, v * .05, .001, .2)); }
  crash(t, v = .3) { this.n(t, 1.6, this.f('highpass', 4200, .4, this.g(t, v, .002, 1.4, this.bus, .4))); }
  clap(t, v = .3) { for (const k of [0, .011, .024]) this.n(t + k, .12, this.f('bandpass', 1700, 1.2, this.g(t + k, v, .001, .09, this.bus, .4))); }
  timp(t, m, v = .6, d = .9) { const g = this.g(t, v, .002, d, this.bus, .5), o = this.o('sine', hz(m) * 1.25, t, d + .1, g); o.frequency.exponentialRampToValueAtTime(hz(m), t + .05); }
  // plucked string (Karplus-Strong), cooked once per note
  pluck(t, m, v = .4, bright = .5, d = 1.1, wet = .25) {
    const key = m + '/' + bright;
    if (!this.str[key]) {
      const sr = this.c.sampleRate, N = Math.max(2, Math.round(sr / hz(m))), L = sr * 1.4 | 0, b = this.c.createBuffer(1, L, sr), x = b.getChannelData(0);
      let lp = 0; for (let i = 0; i < N; i++) { lp += (Math.random() * 2 - 1 - lp) * (.25 + .75 * bright); x[i] = lp; }
      for (let i = N; i < L; i++) x[i] = (x[i - N] * (.5 + .5 * bright * .6) + (x[i - N - 1] || 0) * (.5 - .5 * bright * .6)) * .9965;
      let pk = 0; for (let i = 0; i < L; i++) pk = Math.max(pk, Math.abs(x[i])); for (let i = 0; i < L; i++) x[i] /= pk;
      this.str[key] = b;
    }
    const s = this.c.createBufferSource(); s.buffer = this.str[key]; s.connect(this.g(t, v, .001, d, this.bus, wet)); s.start(t); s.stop(t + d + .1);
  }
  upright(t, m, v = .6, d = .34) { const g = this.g(t, v, .006, d), l = this.f('lowpass', 620, 1, g); this.o('triangle', hz(m), t, d + .1, l); this.o('sawtooth', hz(m), t, d + .1, this.f('lowpass', 420, 2, this.g(t, v * .5, .004, d * .6))); }
  brass(t, m, d = .22, v = .25, wet = .35) {
    const g = this.g(t, v, .012, d, this.bus, wet), l = this.f('lowpass', 700, 1.4, g);
    l.frequency.setValueAtTime(600, t); l.frequency.linearRampToValueAtTime(3800, t + .035); l.frequency.exponentialRampToValueAtTime(900, t + d);
    this.o('sawtooth', hz(m), t, d + .06, l, -6); this.o('sawtooth', hz(m), t, d + .06, l, 7);
  }
  power(t, m, d = .1, v = .8, mute = true) {
    const g = this.g(t, v, .002, d, this.amp), l = this.f('lowpass', mute ? 700 : 3200, 1, g);
    for (const k of [0, 7, 12]) this.o('sawtooth', hz(m + k), t, d + .05, l, k ? 5 : -4);
  }
  lead(t, m, d = .3, v = .5) { const g = this.g(t, v, .004, d, this.amp, .4), o = this.o('sawtooth', hz(m) * .97, t, d + .06, g); o.frequency.linearRampToValueAtTime(hz(m), t + .03); }
  strings(t, m, d = .3, v = .12, cut = 1800, a = .03) { const g = this.g(t, v, a, d, this.bus, .6), l = this.f('lowpass', cut, .6, g); for (const k of [-9, 0, 8]) this.o('sawtooth', hz(m), t, d + a + .06, l, k); }
  reese(t, m, d = .3, v = .35) { const g = this.g(t, v, .01, d), l = this.f('lowpass', 420, 4, g); l.frequency.setValueAtTime(240, t); l.frequency.linearRampToValueAtTime(900, t + d * .7); this.o('sawtooth', hz(m), t, d + .08, l, -14); this.o('sawtooth', hz(m), t, d + .08, l, 15); this.o('sine', hz(m), t, d + .08, this.g(t, v, .01, d)); }
  stab(t, ms, d = .12, v = .12) { const g = this.g(t, v, .003, d, this.bus, .7), l = this.f('lowpass', 2600, 3, g); for (const m of ms) { this.o('sawtooth', hz(m), t, d + .05, l, -8); this.o('square', hz(m), t, d + .05, l, 8); } }
  // the pitch sinks to nothing in d seconds, then silence until play()
  halt(t, d = .6) { const n = 40, c = Float32Array.from({ length: n }, (_, i) => (i / (n - 1)) ** 2 * d / 2), g = this.fade.gain; this.free(); this.tape.delayTime.setValueCurveAtTime(c, t, d); g.setValueAtTime(1, t); g.setValueAtTime(1, t + d * .7); g.linearRampToValueAtTime(0, t + d); }
  sag(t) { const n = 30, c = Float32Array.from({ length: n }, (_, i) => Math.sin(i / (n - 1) * Math.PI) ** 2 * .045); this.free(); this.tape.delayTime.setValueCurveAtTime(c, t, .5); this.fade.gain.setValueAtTime(1, t); } // a finger on the tape for a moment
  free() { for (const p of [this.tape.delayTime, this.fade.gain]) p.cancelScheduledValues(0); }
  play(t) { this.free(); this.tape.delayTime.setValueAtTime(0, t); this.fade.gain.setValueAtTime(1, t); }
  gun(t, v = .4, low = 90) { this.n(t, .2, this.f('lowpass', 3400, .7, this.g(t, v, .001, .12, this.sfx))); const o = this.o('sine', low * 2.4, t, .2, this.g(t, v * 1.1, .001, .13, this.sfx)); o.frequency.exponentialRampToValueAtTime(low * .5, t + .12); }
  click(t, v = .3, f = 2100) { this.n(t, .05, this.f('bandpass', f, 5, this.g(t, v * 2.4, .001, .03, this.sfx))); this.o('square', f * .4, t, .04, this.g(t, v * .25, .001, .025, this.sfx)); }
  thud(t, v) { const o = this.o('sine', 170, t, .2, this.g(t, v, .002, .15, this.sfx)); o.frequency.exponentialRampToValueAtTime(48, t + .1); this.n(t, .06, this.f('lowpass', 900, .6, this.g(t, v * .7, .001, .05, this.sfx))); }
  fall(t) { [.1, .24, .34, .5].forEach((d, i) => this.thud(t + d, [.8, .5, .55, .3][i])); const g = this.g(t, .1, .01, .4, this.sfx), o = this.o('sawtooth', 420, t, .45, this.f('lowpass', 1500, 2, g)); o.frequency.exponentialRampToValueAtTime(90, t + .4); this.n(t + .12, .4, this.f('bandpass', 900, .8, this.g(t + .12, .2, .05, .3, this.sfx))); }
}

// A recording that follows your legs without changing its pitch. It plays on by itself; once every sixteenth, between two
// hits, it skips or repeats a few milliseconds where the two ends fit together best, so the next hit lands on the beat.
class Tape {
  constructor(B, S) {
    this.B = B; this.S = S; this.p = 60 / S.tempo; this.now = null; const x = S.buf, a = x.getChannelData(0), b = x.getChannelData(1), n = this.n = Math.round(x.sampleRate / 8000), m = this.m = new Float32Array(x.length / n | 0); this.r = x.sampleRate / n;
    for (let i = 0; i < m.length; i++) { let q = 0; for (let k = 0; k < n; k++) q += a[i * n + k] + b[i * n + k]; m[i] = q; }
    this.tone = B.c.createBiquadFilter(); this.tone.type = 'lowpass'; this.tone.Q.value = .4; this.tone.frequency.value = 18000; this.vol = B.c.createGain(); this.vol.gain.value = 1.15; this.tone.connect(this.vol).connect(B.bus);
  }
  grain(t, at, x) { // carry on from second `at` of the recording at moment t
    const c = this.B.c, t0 = Math.max(c.currentTime, t - x), s = c.createBufferSource(), g = c.createGain(); s.buffer = this.S.buf; s.connect(g).connect(this.tone); g.gain.setValueAtTime(0, t0); g.gain.linearRampToValueAtTime(1, t); s.start(t0, Math.max(0, at - (t - t0)));
    if (this.now) this.end(t0, t); this.now = { t, at, s, g };
  }
  end(t0, t) { const { s, g } = this.now; g.gain.setValueAtTime(1, t0); g.gain.linearRampToValueAtTime(0, t); s.stop(t + .01); this.now = null; }
  // the best place to go on within 8 ms of b, coming from a
  fit(a, b) { const { m, r } = this, L = r * .024 | 0, i = Math.round(a * r) - (L >> 1), R = Math.round(r * .008); let best = -9, d = 0; for (let o = -R; o <= R; o++) { const j = Math.round(b * r) + o - (L >> 1); let xy = 0, xx = 1e-6, yy = 1e-6; for (let k = 0; k < L; k++) { const u = m[i + k] || 0, v = m[j + k] || 0; xy += u * v; xx += u * u; yy += v * v; } const q = xy / Math.sqrt(xx * yy) - Math.abs(o) / R * .12; if (q > best) { best = q; d = o; } } return b + d / r; }
  // beat b of the song falls on moment t, and the next sixteenth comes d seconds later
  step(t, b, d, bright) {
    this.tone.frequency.setTargetAtTime(350 * Math.pow(52, bright), t, .12); const at = this.S.sec(b), here = this.now ? this.now.at + t - this.now.t : -9; if (Math.abs(here - at) > .09) return this.grain(t, at, .005);
    const end = at + this.p / 4, miss = end - (here + d); if (Math.abs(miss) < .002) return; const u = d * .55; this.grain(t + u, this.fit(here + u, here + u + miss), .014);
  }
  stop(t) { if (this.now) this.end(t, t + .02); }
}

// step: 0..15 in the bar. m: 'run' | 'aim' | 'reload' | 'count'. k: how fast you're going, 0..4. More speed, more band.
const SONGS = {
  jazz: {
    bpm: [138, 144, 150], swing: 1, half: 1,
    tune: [
      [[0, 72, 1], [4, 68, 1], [8, 72, 1], [10, 75, 2], [12, 77, 1]], [[0, 75, 1], [6, 72, 2], [8, 68, 1], [12, 65, 1], [14, 68, 3]],
      [[0, 70, 1], [4, 73, 1], [6, 70, 3], [8, 77, 1], [12, 75, 1]], [[0, 72, 1], [2, 70, 2], [4, 68, 1], [8, 65, 1]],
      [[0, 65, 1], [2, 68, 2], [4, 71, 1], [8, 73, 1], [10, 71, 3], [12, 68, 1]], [[0, 67, 1], [4, 70, 1], [6, 72, 2], [8, 76, 1], [12, 79, 1]],
      [[0, 80, 1], [4, 77, 1], [8, 72, 1], [10, 75, 3], [12, 77, 1]], [[0, 79, 1], [4, 76, 1], [8, 72, 1], [14, 70, 2]]],
    bass: [[41, 44, 48, 46], [41, 48, 44, 43], [46, 49, 53, 48], [44, 41, 48, 45], [37, 41, 44, 47], [36, 40, 43, 46], [41, 43, 44, 47], [48, 46, 43, 40]],
    chord: [[56, 60, 62, 67], [56, 60, 62, 67], [56, 61, 65, 68], [56, 60, 62, 67], [53, 59, 61, 65], [52, 58, 62, 64], [56, 60, 62, 67], [52, 58, 62, 64]],
    aim: [65, 68, 72, 75, 77, 80, 84],
    lead: (B, t, m, d) => B.brass(t, m, .24, .3),
    step(B, bar, s, t, m, k) {
      const q = s / 4;
      if (m !== 'aim' && s % 4 === 0) B.upright(t, this.bass[bar % 8][q], .62);
      if (m === 'aim' && s % 8 === 0) B.upright(t, this.bass[bar % 8][0], .5, .7);
      if (s % 4 === 0 || s === 6 || s === 14) B.ride(t, m === 'aim' ? .05 : .13);
      if (s === 4 || s === 12) B.hat(t, .16, .03);
      if (m === 'reload') { if (s % 2 === 0) B.snare(t, s % 8 === 6 ? .3 : .1, 220, .07); return; }
      if (m === 'run' && k > 0 && (s === 0 || s === 10)) B.kick(t, .4, 110, 55, .16);
      if (m === 'run' && k > 1 && (s === 6 || s === 14)) B.snare(t, .16, 210, .09);
      if (k > 1 && m === 'run' && (s === 2 || s === 6) && bar % 2 === 0 || m === 'aim' && s === 0) for (const n of this.chord[bar % 8]) B.pluck(t, n + 12, .085, .8, .3);
      if (k > 3 && m === 'run' && s === 14) for (const n of this.chord[(bar + 1) % 8].slice(1)) B.brass(t, n, .12, .07);
    }
  },
  metal: {
    bpm: [152, 160, 168], half: 2,
    tune: [
      [[0, 76, 1], [4, 77, 1], [8, 76, 1], [12, 72, 1], [14, 74, 3]], [[0, 71, 1], [4, 74, 1], [6, 72, 2], [8, 71, 1]],
      [[0, 77, 1], [4, 79, 1], [8, 77, 1], [12, 74, 1]], [[0, 76, 1], [2, 77, 3], [4, 76, 1], [8, 71, 1], [12, 71, 2]],
      [[0, 79, 1], [4, 83, 1], [8, 79, 1], [10, 78, 2], [12, 76, 1]], [[0, 77, 1], [4, 81, 1], [8, 77, 1], [12, 74, 1], [14, 72, 3]],
      [[0, 76, 1], [4, 79, 1], [6, 83, 2], [8, 88, 1], [12, 86, 1]], [[0, 87, 1], [4, 83, 1], [8, 78, 1], [12, 75, 1]]],
    root: [40, 40, 41, 40, 43, 41, 40, 39],
    aim: [64, 67, 71, 72, 76, 79, 83],
    lead: (B, t, m) => B.lead(t, m, .32, .62),
    step(B, bar, s, t, m, k) {
      const r = this.root[bar % 8];
      if (m === 'aim') { if (s % 8 === 0) { B.kick(t, .9); B.power(t, r, s ? .3 : .9, .7, false); } if (s > 7 && bar % 2) B.snare(t, .06 + s * .012, 180, .06); return; }
      if (m === 'reload') { B.kick(t, s % 4 ? .32 : .7, 130, 50, .1); if (s % 8 === 4) B.snare(t, .5); if (s % 4 === 0) B.hat(t, .2, .03); return; }
      if (s === 0 && bar % 4 === 0) B.crash(t, .3);
      if (k > 2 ? s % 2 === 0 || s % 4 === 3 : [0, 3, 6, 8, 11, 14].includes(s)) B.kick(t, .75, 160, 48, .14);
      if (s === 4 || s === 12) B.snare(t, .55, 180, .18);
      if (s % 4 === 0) B.hat(t, .2, k > 1 ? .12 : .04, 6500);
      if ([0, 6, 12].includes(s)) B.power(t, r + (s === 12 ? 1 : 0), .2, .7, false);
      else if (s % 2 === 0 || k > 1) B.power(t, 28 + 12, .055, .6);
    }
  },
  mariachi: {
    bpm: [126, 134, 142], half: 1,
    tune: [
      [[0, 78, 1], [4, 78, 1], [6, 79, 2], [8, 81, 1], [12, 78, 1]], [[0, 76, 1], [4, 76, 1], [6, 78, 2], [8, 79, 1], [12, 76, 1]],
      [[0, 73, 1], [4, 76, 1], [8, 79, 1], [10, 78, 3], [12, 76, 1]], [[0, 78, 1], [4, 74, 1], [8, 74, 1], [14, 76, 3]],
      [[0, 83, 1], [4, 83, 1], [6, 81, 2], [8, 79, 1], [12, 83, 1]], [[0, 81, 1], [4, 78, 1], [8, 81, 1], [10, 83, 3], [12, 81, 1]],
      [[0, 79, 1], [2, 78, 2], [4, 76, 1], [8, 73, 1], [12, 76, 1]], [[0, 74, 1], [4, 78, 1], [8, 74, 1]]],
    ch: ['D', 'A', 'A', 'D', 'G', 'D', 'A', 'D'], C: { D: [38, 45, [62, 66, 69, 74]], A: [45, 40, [61, 64, 67, 73]], G: [43, 38, [62, 67, 71, 74]] },
    aim: [62, 66, 69, 74, 78, 81, 86],
    lead: (B, t, m) => { B.brass(t, m, .26, .22); B.brass(t, m - (m % 12 === 2 || m % 12 === 7 || m % 12 === 9 ? 3 : 4), .26, .13); },
    step(B, bar, s, t, m, k) {
      const [a, b, c] = this.C[this.ch[bar % 8]];
      if (m === 'aim') { if (s % 2 === 0) B.pluck(t, c[(s / 2) % 4], .26, .55, .6); if (s === 0) B.pluck(t, a, .6, .4, 1.2); return; }
      if (m === 'reload') { if (s % 4 === 0) B.clap(t, .3); if (s % 2 === 0) B.hat(t, .1, .05, 5000); if (s % 4 === 2) B.click(t, .2, 1500); if (s === 0) B.pluck(t, a, .6, .4); return; }
      if (s === 0 || s === 8) { B.pluck(t, s ? b : a, .75, .4, .5); B.upright(t, s ? b : a, .4, .2); }
      if (s === 4 || s === 12) c.forEach((n, i) => B.pluck(t + i * .009, n, .2, .7, .22));
      if (k > 1 && (s === 6 || s === 14)) c.forEach((n, i) => B.pluck(t + (3 - i) * .007, n, .13, .8, .14));
      if (k > 0 && s % 2 === 0) B.hat(t, s % 4 ? .1 : .05, .05, 5200);
      if (k > 2 && s % 4 === 0) B.kick(t, .4, 120, 55, .14);
      if (k > 3 && s === 0) B.strings(t, c[3] + 12, .5, .05);
    }
  },
  orchestra: { // In the Hall of the Mountain King, Edvard Grieg, 1875. It speeds up, as it should.
    bpm: [116, 134, 154], half: 1,
    tune: (() => {
      const a = [[0, 71], [2, 73], [4, 74], [6, 76], [8, 78], [10, 74], [12, 78]], e = [[0, 78], [2, 80], [4, 82], [6, 83], [8, 85], [10, 82], [12, 85]];
      const lv = (bar, hard) => bar.map(([s, n]) => [s, n, s % 4 === 0 ? 1 : hard.includes(s) ? 2 : 9]);
      return [lv(a, [10]), lv([[0, 77], [2, 73], [4, 77], [8, 76], [10, 72], [12, 76]], [2]), lv([...a, [14, 83]], [14]), lv([[0, 81], [2, 78], [4, 74], [6, 78], [8, 81]], [6]),
        lv(e, [10]), lv([[0, 86], [2, 82], [4, 86], [8, 85], [10, 82], [12, 85]], [2]), lv(e, [6]), lv([[0, 86], [2, 82], [4, 86], [8, 85]], [2])];
    })(),
    root: [47, 47, 47, 50, 54, 54, 54, 54],
    aim: [71, 74, 78, 83, 86, 90, 95],
    lead: (B, t, m) => { B.pluck(t, m, .42, .6, .5, .5); B.strings(t, m, .16, .13, 3200, .01); B.strings(t, m - 12, .16, .1, 1500, .01); },
    step(B, bar, s, t, m, k) {
      const r = this.root[bar % 8];
      if (m === 'aim') { if (s % 2 === 0) B.timp(t, 35, .12 + s * .018, .25); if (s === 0) for (const n of [0, 7, 12, 15]) B.strings(t, 47 + n, 1.4, .05, 1100, .3); return; }
      if (m === 'reload') { if (s % 4 === 0) B.timp(t, s % 8 ? 42 : 35, .5, .3); if (s % 2 === 0) B.snare(t, .09, 240, .05); return; }
      if (s % 4 === 0) { B.pluck(t, s % 8 ? r + 7 : r, .5, .35, .4, .5); B.upright(t, s % 8 ? r - 5 : r - 12, .3, .16); }
      if (s % 4 === 2) for (const n of [12, 15, 19]) B.pluck(t, r + n, .13, .6, .2, .4);
      if (k > 1 && s % 8 === 0) B.timp(t, 35, .4, .35);
      if (k > 2 && s % 4 === 2) for (const n of [12, 19]) B.brass(t, r + n, .1, .07);
      if (k > 3 && (s === 0 || s === 8)) B.crash(t, .13);
    }
  },
  jungle: {
    bpm: [164, 170, 176], half: 2,
    tune: [
      [[0, 69, 1], [6, 72, 1], [12, 76, 1]], [[0, 74, 1], [6, 72, 1], [10, 69, 2], [14, 67, 2]],
      [[0, 69, 1], [4, 72, 2], [8, 76, 1], [12, 79, 1]], [[0, 81, 1], [6, 79, 1], [12, 76, 1]],
      [[0, 65, 1], [6, 69, 1], [12, 72, 1]], [[0, 67, 1], [4, 71, 2], [8, 74, 1], [14, 71, 3]],
      [[0, 69, 1], [6, 76, 1], [8, 74, 3], [12, 72, 1]], [[0, 76, 1], [4, 74, 1], [8, 72, 1], [12, 71, 1]]],
    root: [33, 33, 33, 33, 29, 31, 33, 28], ch: [[57, 60, 64, 67], [57, 60, 64, 67], [57, 60, 64, 67], [57, 60, 64, 67], [53, 57, 60, 64], [55, 59, 62, 65], [57, 60, 64, 67], [56, 59, 62, 64]],
    aim: [57, 60, 64, 67, 69, 72, 76],
    lead: (B, t, m) => { B.stab(t, [m, m + 12], .16, .1); B.pluck(t, m + 12, .2, .9, .3, .8); },
    step(B, bar, s, t, m, k) {
      const r = this.root[bar % 8];
      if (m === 'aim') { if (s === 0) { B.reese(t, r, 1.3, .3); B.stab(t, this.ch[bar % 8], .5, .05); } if (s % 4 === 0) B.kick(t, .6); if (bar % 2) B.snare(t, .03 + s * .012, 200 + s * 14, .05); return; }
      const kick = bar % 2 ? [0, 10, 11] : [0, 2, 10], sn = bar % 4 === 3 ? [4, 7, 9, 14] : [4, 7, 9, 12];
      if (kick.includes(s)) B.kick(t, .85, 170, 48, .16);
      if (sn.includes(s)) B.snare(t, s === 4 || s === 12 ? .5 : .16, 230, .12);
      if (s % 2 === 0 || k > 2) B.hat(t, s % 4 === 2 ? .16 : .08, .035, 9000);
      if (m === 'reload') return;
      if (s === 0 || s === 6 || (s === 11 && k > 1)) B.reese(t, r + (s === 11 ? 12 : 0), s ? .2 : .42, .34);
      if (k > 1 && (s === 3 || s === 10)) B.stab(t, this.ch[bar % 8], .09, .04);
      if (k > 3 && s === 0 && bar % 4 === 0) B.crash(t, .2);
    }
  },
  // "Sector 7 Loop", a recording. The targets stand on the hits you hear in it. Beats are counted from the start of the whole song
  sector: {
    bpm: [98, 102, 108], half: 1, tempo: 108, aim: [60, 63, 67, 72, 75, 79, 84],
    chart: [[[[8, 60, 1], [12, 65, 1]], [[0, 60, 1], [4, 63, 1], [8, 60, 1]], [[0, 63, 1], [4, 59, 1], [8, 66, 1], [12, 66, 1], [14, 66, 1]], [[0, 63, 1], [4, 61, 1], [8, 62, 1]], [[0, 78, 1], [4, 72, 1], [8, 72, 1], [12, 72, 1]], [[0, 60, 1], [4, 72, 1], [6, 63, 1], [8, 72, 1]], [[0, 81, 1], [4, 81, 1], [8, 74, 1], [12, 74, 1], [14, 66, 1]], [[0, 71, 1], [4, 71, 1], [8, 74, 1]]],
      [[[8, 60, 1], [12, 64, 1], [14, 60, 1]], [[0, 72, 1], [4, 60, 1], [6, 67, 1], [8, 72, 1]], [[0, 59, 1], [4, 66, 1], [8, 71, 1], [10, 66, 1], [12, 59, 1]], [[0, 66, 1], [2, 66, 1], [4, 71, 1], [8, 74, 1]], [[0, 71, 1], [4, 79, 1], [6, 72, 1], [8, 72, 1], [12, 72, 1]], [[0, 72, 1], [2, 60, 1], [4, 72, 1], [8, 72, 1]], [[0, 78, 1], [4, 78, 1], [8, 71, 1], [10, 59, 1], [12, 78, 1]], [[0, 71, 1], [4, 87, 1], [6, 66, 1], [8, 71, 1]]],
      [[[8, 75, 1], [12, 75, 1], [14, 60, 1]], [[0, 75, 1], [2, 67, 1], [4, 72, 1], [6, 60, 1], [8, 74, 1]], [[0, 74, 1], [3, 67, 1], [6, 74, 1], [8, 74, 1], [12, 62, 1], [14, 74, 1]], [[0, 62, 1], [4, 67, 1], [6, 74, 1], [8, 62, 1]], [[0, 60, 1], [2, 65, 1], [4, 68, 1], [6, 77, 1], [8, 77, 1], [10, 65, 1], [12, 75, 1]], [[0, 68, 1], [2, 75, 1], [4, 68, 1], [7, 79, 1]], [[0, 87, 1], [3, 67, 1], [6, 77, 1], [9, 67, 1], [12, 79, 1], [14, 67, 1]], [[0, 67, 1], [2, 75, 1], [5, 67, 1], [8, 79, 1]]]],
    sec: b => .25 + (b < 100 ? b - 11 : b - 97) * 60 / 108,
    // which part of the song belongs to where you are
    part: (m, leg, b) => m === 'run' ? [16, 144, 208][leg] + b : m === 'aim' ? [176, 183][leg] + b : m === 'end' ? 240 + b : [136, 200][leg] + b % 8,
    lead: (B, t, m) => B.stab(t, [m + 12], .09, .07), step() { },
    shot(B, t, v) { // the rail rifle: a crack, a falling charge and a thump
      B.n(t, .1, B.f('highpass', 2600, .7, B.g(t, v * .8, .001, .045, B.sfx))); for (const [type, a, b, k] of [['sawtooth', 2100, 110, .3], ['square', 1050, 70, .16]]) { const o = B.o(type, a, t, .2, B.f('lowpass', 4200, 2, B.g(t, v * k, .001, .13, B.sfx))); o.frequency.exponentialRampToValueAtTime(b, t + .13); }
      const o = B.o('sine', 170, t, .24, B.g(t, v * 1.1, .001, .17, B.sfx)); o.frequency.exponentialRampToValueAtTime(42, t + .13);
    }
  }
};
for (const [k, s] of Object.entries(SONGS)) s.id = k;
if (typeof module !== 'undefined') module.exports = { SONGS };

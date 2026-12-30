// The engine, the wind and the bangs, made on the spot. No music.
const Sound = {
  on: true,
  start() {
    if (this.c) { this.c.resume(); return; } const C = window.AudioContext || window.webkitAudioContext; if (!C) return; const c = this.c = new C(), out = this.out = c.createGain(); out.gain.value = .32; out.connect(c.destination);
    this.low = c.createBiquadFilter(); this.low.type = 'lowpass'; this.eng = c.createGain(); this.eng.gain.value = 0; this.low.connect(this.eng).connect(out);
    this.o = [['sawtooth', 1], ['square', .5], ['sawtooth', 1.507]].map(([type, k]) => { const o = c.createOscillator(); o.type = type; o.k = k; const g = c.createGain(); g.gain.value = k > 1 ? .2 : .34; o.connect(g).connect(this.low); o.start(); return o; });
    const n = this.noise = c.createBuffer(1, c.sampleRate * 2, c.sampleRate), d = n.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    const w = c.createBufferSource(); w.buffer = n; w.loop = true; this.wf = c.createBiquadFilter(); this.wf.type = 'bandpass'; this.wg = c.createGain(); this.wg.gain.value = 0; w.connect(this.wf).connect(this.wg).connect(out); w.start();
  },
  // Past the speed of sound the engine is left behind you and only the wind stays.
  drive(b, live) { const c = this.c; if (!c) return; const t = c.currentTime, f = b.v / TOP, set = (p, v) => p.setTargetAtTime(v, t, .06), past = b.v > SOUND ? .3 : 1, on = live && this.on ? 1 : 0; for (const o of this.o) set(o.frequency, (46 + 190 * f) * o.k); set(this.low.frequency, 260 + 2600 * f * past); set(this.eng.gain, on * (.2 + .12 * f) * past); set(this.wf.frequency, 300 + 2400 * f); set(this.wg.gain, on * f * f * .8); },
  hit(kind) { const c = this.c; if (!c || !this.on) return; const t = c.currentTime, [len, f0, f1, vol, type] = { smash: [.7, 1800, 90, .9, 0], wall: [.35, 3200, 500, .5, 0], boom: [1.6, 420, 30, 1.5, 0], top: [2, 90, 1400, .35, 'sawtooth'], pad: [.3, 420, 1300, .3, 'square'], count: [.14, 520, 520, .3, 'square'], win: [.8, 390, 1170, .3, 'square'] }[kind] || []; if (!len) return;
    const g = c.createGain(); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + len); g.connect(this.out); let n; if (type) { n = c.createOscillator(); n.type = type; n.frequency.setValueAtTime(f0, t); n.frequency.exponentialRampToValueAtTime(f1, t + len); n.connect(g); } else { n = c.createBufferSource(); n.buffer = this.noise; const q = c.createBiquadFilter(); q.type = 'lowpass'; q.frequency.setValueAtTime(f0, t); q.frequency.exponentialRampToValueAtTime(f1, t + len); n.connect(q).connect(g); } n.start(t); n.stop(t + len); },
};

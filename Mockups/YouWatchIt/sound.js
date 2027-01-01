// Every sound, made from nothing. Where it is matters: the steps are all you have while your head is down.
window.Sound = class {
  start() {
    if (this.a) { this.a.resume(); return; } let a; try { a = this.a = new (window.AudioContext || webkitAudioContext)(); } catch { return; }
    const c = a.createDynamicsCompressor(); this.out = a.createGain(); this.out.gain.value = .9; this.out.connect(c); c.connect(a.destination); const n = this.n = a.createBuffer(1, a.sampleRate * 2, a.sampleRate), d = n.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    const w = a.createBuffer(2, a.sampleRate * 1.3, a.sampleRate); for (const k of [0, 1]) { const q = w.getChannelData(k); for (let i = 0; i < q.length; i++) q[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / q.length, 4); } const v = a.createConvolver(), g = a.createGain(); v.buffer = w; g.gain.value = .22; this.room = v; v.connect(g); g.connect(this.out);
    const held = (type, f, to) => { const o = a.createOscillator(), g = a.createGain(); o.type = type; o.frequency.value = f; g.gain.value = 0; o.connect(g); g.connect(to || this.out); o.start(); return { o, g }; }, low = a.createBiquadFilter(); low.type = 'lowpass'; low.frequency.value = 420; low.connect(this.out);
    this.hum = held('sawtooth', 100, low); this.hum.g.gain.value = .012; this.deep = held('sine', 47); this.deep.g.gain.value = .03; this.look = [held('triangle', 622), held('triangle', 659.5)];
  }
  // how hard you're looking at it, 0 to 1, and how near it is when it's after you
  feel(stare, fear, lit) { if (!this.a) return; const t = this.a.currentTime; this.look.forEach((l, i) => { l.g.gain.setTargetAtTime(stare ? .008 + stare * .035 : 0, t, .05); l.o.frequency.setTargetAtTime((i ? 659.5 : 622) * (1 + stare * .5), t, .04); }); this.deep.g.gain.setTargetAtTime(.03 + fear * .16, t, .2); this.deep.o.frequency.setTargetAtTime(47 + fear * 9, t, .3); this.hum.g.gain.setTargetAtTime(lit ? .012 : 0, t, .01); }
  to(v, pan, cut = 20000) { const a = this.a, g = a.createGain(), p = a.createStereoPanner(), f = a.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = cut; g.gain.value = v; p.pan.value = Math.max(-1, Math.min(1, pan)); g.connect(f); f.connect(p); p.connect(this.out); p.connect(this.room); return g; }
  tone(o, f, len, v, type = 'sine', t = 0, f2) { const a = this.a, s = a.createOscillator(), g = a.createGain(), n = a.currentTime + t; s.type = type; s.frequency.setValueAtTime(f, n); if (f2) s.frequency.exponentialRampToValueAtTime(f2, n + len); g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + .004); g.gain.exponentialRampToValueAtTime(.0001, n + len); s.connect(g); g.connect(o); s.start(n); s.stop(n + len + .02); }
  hiss(o, f, q, len, v, t = 0, kind = 'bandpass', up = .004, f2) { const a = this.a, s = a.createBufferSource(), b = a.createBiquadFilter(), g = a.createGain(), n = a.currentTime + t; s.buffer = this.n; s.loop = true; b.type = kind; b.frequency.setValueAtTime(f, n); if (f2) b.frequency.exponentialRampToValueAtTime(f2, n + len); b.Q.value = q; g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + up); g.gain.exponentialRampToValueAtTime(.0001, n + len); s.connect(b); b.connect(g); g.connect(o); s.start(n, Math.random()); s.stop(n + len + .02); }
  play(w, v = 1, pan = 0, cut) {
    if (!this.a || v < .005) return; const o = this.to(v, pan, cut), r = Math.random;
    switch (w) {
      case 'step': { const k = .92 + r() * .16; this.hiss(o, 620, 1.4, .13, .55, 0, 'bandpass', .05, 380); this.tone(o, 128 * k, .16, 1, 'sine', .09, 66); this.tone(o, 410 * k, .05, .5, 'triangle', .09, 240); this.hiss(o, 1500, 1.5, .035, 1, .09); this.tone(o, 232 * k, .07, .35, 'triangle', .15, 180); break; }
      case 'work': this.hiss(o, 3200 + r() * 1800, 6, .03, .5); if (r() < .5) this.tone(o, 2300 + r() * 900, .05, .05, 'triangle'); break;
      case 'pin': this.hiss(o, 2600, 3, .035, 1.1); this.tone(o, 1560, .28, .20, 'triangle', .015); this.tone(o, 2350, .2, .12, 'triangle', .03); this.tone(o, 190, .07, .6, 'square', .01, 120); break;
      case 'slip': this.hiss(o, 1500, 2, .06, .6); this.tone(o, 520, .12, .18, 'triangle', 0, 210); break;
      case 'cloth': this.hiss(o, 900, .7, .22, .30, 0, 'bandpass', .09, 500); break;
      case 'creak': for (let i = 0; i < 9; i++) this.tone(o, 165 + i * 11 + r() * 30, .07, .16, 'sawtooth', i * .045 + r() * .015); this.hiss(o, 700, 2, .3, .2, 0, 'bandpass', .1); break;
      case 'zap': this.hiss(o, 3800, 2, .05, .7); this.hiss(o, 5200, 3, .03, .5, .07); this.tone(o, 100, .09, .25, 'square'); break;
      case 'tick': this.hiss(o, 2100, 9, .022, 1); break;
      case 'heart': this.tone(o, 62, .14, 1, 'sine', 0, 42); this.tone(o, 56, .16, .7, 'sine', .19, 38); break;
      case 'grab': for (const f of [233, 247, 349, 370, 523, 740, 784]) this.tone(o, f, 1.5, .30, 'sawtooth', r() * .015, f * 1.05); this.hiss(o, 2200, .6, .9, 1.6, 0, 'bandpass', .004, 500); this.tone(o, 78, 1.3, 1.4, 'sine', 0, 30); this.hiss(o, 700, .5, 1.3, .9, .5, 'bandpass', .2, 260); break;
      case 'caught': this.tone(o, 420, .5, .5, 'sawtooth', 0, 190); this.hiss(o, 1000, .8, .7, 1.1, .05, 'bandpass', .05, 400); this.tone(o, 90, .5, 1, 'sine', .05, 42); break;
      case 'open': this.hiss(o, 2000, 2, .05, 1.2); this.tone(o, 840, .5, .3, 'triangle'); this.tone(o, 1270, .4, .2, 'triangle', .02); for (let i = 0; i < 10; i++) this.tone(o, 1800 + r() * 1700, .07, .14, 'triangle', .14 + i * .045 + r() * .02); this.hiss(o, 500, 1, .2, .9, .62, 'lowpass'); break;
      case 'win': [[659, 0], [784, .16], [988, .32], [784, .48], [1319, .64]].forEach(([f, t]) => { this.tone(o, f, 1.3, .13, 'sine', t); this.tone(o, f * 4, .35, .03, 'sine', t); }); break;
      case 'lose': [[659, 0], [622, .24], [554, .50], [466, .82]].forEach(([f, t]) => { this.tone(o, f, 1.6, .13, 'sine', t); this.tone(o, f * 4.02, .35, .03, 'sine', t); }); break;
    }
  }
};

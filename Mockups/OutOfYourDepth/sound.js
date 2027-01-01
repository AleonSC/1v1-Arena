// Every sound, made from nothing, as heard through the hull by whoever plays.
window.Sound = class {
  start() { if (this.a) { this.a.resume(); return; } try { const a = this.a = new (window.AudioContext || webkitAudioContext)(), c = a.createDynamicsCompressor(); this.out = a.createGain(); this.out.gain.value = .8; this.out.connect(c); c.connect(a.destination); const n = a.createBuffer(1, a.sampleRate * 2, a.sampleRate), d = n.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1; this.n = n;
      const w = a.createBuffer(2, a.sampleRate * 3, a.sampleRate); for (const k of [0, 1]) { const q = w.getChannelData(k); for (let i = 0; i < q.length; i++) q[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / q.length, 3); } const v = a.createConvolver(), g = a.createGain(); v.buffer = w; g.gain.value = .5; v.connect(g); g.connect(this.out); this.hall = v;
      const hum = (f, type) => { const o = a.createOscillator(), b = a.createBiquadFilter(), g = a.createGain(); o.type = type; o.frequency.value = f; b.type = 'lowpass'; b.frequency.value = 260; g.gain.value = 0; o.connect(b); b.connect(g); g.connect(this.out); o.start(); return { o, g }; }; this.motor = [hum(38, 'sawtooth'), hum(57.3, 'square')]; const s = a.createBufferSource(), b = a.createBiquadFilter(), q = a.createGain(); s.buffer = n; s.loop = true; b.type = 'lowpass'; b.frequency.value = 150; q.gain.value = .22; s.connect(b); b.connect(q); q.connect(this.out); s.start(); } catch (e) { this.a = null; } }
  engine(v, on) { if (!this.a) return; const t = this.a.currentTime, k = on ? Math.min(1, Math.abs(v) / 7.4) : 0; this.motor.forEach((m, i) => { m.o.frequency.setTargetAtTime((i ? 57.3 : 38) * (.7 + k * .9), t, .15); m.g.gain.setTargetAtTime(k * (i ? .035 : .10), t, .15); }); }
  to(v, pan) { const a = this.a, g = a.createGain(), p = a.createStereoPanner(); g.gain.value = v; p.pan.value = Math.max(-1, Math.min(1, pan)); g.connect(p); p.connect(this.out); p.connect(this.hall); return g; }
  tone(o, f, len, v, type = 'sine', t = 0, f2) { const a = this.a, s = a.createOscillator(), g = a.createGain(), n = a.currentTime + t; s.type = type; s.frequency.setValueAtTime(f, n); if (f2) s.frequency.exponentialRampToValueAtTime(f2, n + len); g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + Math.min(.012, len / 4)); g.gain.exponentialRampToValueAtTime(.0008, n + len); s.connect(g); g.connect(o); s.start(n); s.stop(n + len + .05); }
  hiss(o, f, q, len, v, t = 0, kind = 'bandpass', up = .004, f2) { const a = this.a, s = a.createBufferSource(), b = a.createBiquadFilter(), g = a.createGain(), n = a.currentTime + t; s.buffer = this.n; s.loop = true; b.type = kind; b.frequency.setValueAtTime(f, n); if (f2) b.frequency.exponentialRampToValueAtTime(f2, n + len); b.Q.value = q; g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + up); g.gain.exponentialRampToValueAtTime(.0008, n + len); s.connect(b); b.connect(g); g.connect(o); s.start(n, Math.random()); s.stop(n + len + .05); }
  play(w, v = 1, pan = 0) {
    if (!this.a || v < .01) return; const o = this.to(v, pan);
    switch (w) {
      case 'ping': this.tone(o, 1180, 1.9, .42, 'sine', 0, 1150); this.tone(o, 2360, .7, .08); break;
      case 'echo': this.tone(o, 1180, .5, .10, 'sine', 0, 1150); break;
      case 'quack': this.hiss(o, 900, 5, .16, 1.5, 0, 'bandpass', .01, 620); this.tone(o, 330, .17, .32, 'sawtooth', 0, 205); this.tone(o, 660, .15, .16, 'square', 0, 420); break;
      case 'hiccup': this.tone(o, 260, .13, .35, 'sawtooth', 0, 520); this.tone(o, 330, .13, .25, 'sawtooth', .12, 200); break;
      case 'clank': for (const [f, k] of [[523, .3], [1310, .2], [2170, .12], [3100, .06]]) this.tone(o, f, .5, k, 'triangle'); this.hiss(o, 1900, 2, .06, .9); break;
      case 'launch': this.hiss(o, 500, .8, .9, 1.2, 0, 'bandpass', .03, 1800); this.tone(o, 90, .3, .7, 'sine', 0, 45); break;
      case 'plop': this.tone(o, 220, .14, .6, 'sine', 0, 620); break;
      case 'boom': this.tone(o, 72, 1.2, 1.3, 'sine', 0, 26); this.hiss(o, 420, .5, 1.1, 1.6, 0, 'lowpass', .005, 90); break;
      case 'bump': this.tone(o, 105, .35, .9, 'triangle', 0, 60); this.hiss(o, 700, 2, .3, .5); this.tone(o, 340, .7, .12, 'sawtooth', .05, 250); break;
      case 'thud': this.tone(o, 64, .5, 1, 'sine', 0, 38); break;
      case 'groan': this.tone(o, 62, 2.6, .5, 'sawtooth', 0, 41); this.tone(o, 93, 2.4, .25, 'sawtooth', .1, 58); this.hiss(o, 170, 3, 2.4, .9, 0, 'bandpass', .5); break;
      case 'snore': this.hiss(o, 150, 2.5, 1.7, 1.3, 0, 'bandpass', .9, 95); this.tone(o, 48, 1.6, .35, 'sawtooth', 0, 36); this.hiss(o, 420, 1.2, 1.5, .25, 1.9, 'bandpass', .5); break;
      case 'roar': this.tone(o, 46, 2.4, 1.2, 'square', 0, 24); this.tone(o, 96, 1.9, .9, 'sawtooth', 0, 36); this.tone(o, 143, 1.3, .5, 'sawtooth', 0, 55); this.hiss(o, 480, .7, 1.4, 1.4, 0, 'bandpass', .08, 160); break;
      case 'bite': this.hiss(o, 1500, 1, .14, 1.8); this.tone(o, 120, .5, 1.1, 'square', 0, 44); this.hiss(o, 300, .7, .8, 1.3, .05); break;
      case 'snap': this.hiss(o, 1300, 1.5, .10, 1.2); this.tone(o, 150, .2, .6, 'triangle', 0, 70); break;
      case 'take': for (const [f, t] of [[523, 0], [659, .09], [784, .18], [1047, .27]]) this.tone(o, f, .5, .18, 'triangle', t); break;
      case 'load': this.tone(o, 180, .1, .5, 'square'); this.hiss(o, 1800, 3, .07, 1, .1); break;
      case 'lever': this.hiss(o, 2200, 2, .04, .8); this.tone(o, 210, .06, .4, 'square'); break;
      case 'click': this.hiss(o, 2600, 3, .03, .5); break;
      case 'empty': this.tone(o, 130, .12, .3, 'square'); this.tone(o, 110, .16, .3, 'square', .14); break;
      case 'creak': for (let i = 0; i < 12; i++) this.tone(o, 110 + i * 7 + Math.random() * 25, .09, .12, 'sawtooth', i * .07 + Math.random() * .02); break;
      case 'heart': this.tone(o, 62, .14, 1, 'sine', 0, 42); this.tone(o, 56, .16, .7, 'sine', .2, 38); break;
      case 'alarm': for (const t of [0, .35, .7]) this.tone(o, 620, .22, .16, 'square', t, 480); break;
      case 'win': [523, 659, 784, 1047, 1319].forEach((f, i) => this.tone(o, f, .9, .2, 'triangle', i * .11)); break;
      case 'lose': [330, 311, 294, 233].forEach((f, i) => this.tone(o, f, .8, .2, 'triangle', i * .2)); break;
    }
  }
};

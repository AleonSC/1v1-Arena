// Every sound, made from nothing. A scrape behind you or a creak over your head is all the warning you get.
window.Sound = class {
  start() {
    if (this.a) { this.a.resume(); return; } let a; try { a = this.a = new (window.AudioContext || webkitAudioContext)(); } catch { return; }
    const c = a.createDynamicsCompressor(); this.out = a.createGain(); this.out.gain.value = .9; this.out.connect(c); c.connect(a.destination); const n = this.n = a.createBuffer(1, a.sampleRate * 2, a.sampleRate), d = n.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    const w = a.createBuffer(2, a.sampleRate * 1.1, a.sampleRate); for (const k of [0, 1]) { const q = w.getChannelData(k); for (let i = 0; i < q.length; i++) q[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / q.length, 4); } const v = a.createConvolver(), g = a.createGain(); v.buffer = w; g.gain.value = .2; this.room = v; v.connect(g); g.connect(this.out);
    const held = (type, f) => { const o = a.createOscillator(), g = a.createGain(); o.type = type; o.frequency.value = f; g.gain.value = 0; o.connect(g); g.connect(this.out); o.start(); return { o, g }; }, rain = a.createBufferSource(), f = a.createBiquadFilter(), rg = this.rain = a.createGain(); rain.buffer = n; rain.loop = true; f.type = 'bandpass'; f.frequency.value = 2400; f.Q.value = .5; rg.gain.value = .012; rain.connect(f); f.connect(rg); rg.connect(this.out); rain.start();
    this.deep = held('sine', 47); this.toast = held('sawtooth', 100); this.chill = [held('sine', 622), held('sine', 631)];
  }
  // how bad it is (0 to 1), whether the toaster's humming, and whether you're Death
  feel(fear, toast, death) { if (!this.a) return; const t = this.a.currentTime; this.deep.g.gain.setTargetAtTime(.02 + fear * .15 + death * .05, t, .2); this.deep.o.frequency.setTargetAtTime(47 + fear * 9, t, .3); this.toast.g.gain.setTargetAtTime(toast * .012, t, .05); this.chill.forEach(c => c.g.gain.setTargetAtTime(death * .006, t, .4)); }
  to(v, pan, cut = 20000) { const a = this.a, g = a.createGain(), p = a.createStereoPanner(), f = a.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = cut; g.gain.value = v; p.pan.value = Math.max(-1, Math.min(1, pan)); g.connect(f); f.connect(p); p.connect(this.out); p.connect(this.room); return g; }
  tone(o, f, len, v, type = 'sine', t = 0, f2) { const a = this.a, s = a.createOscillator(), g = a.createGain(), n = a.currentTime + t; s.type = type; s.frequency.setValueAtTime(f, n); if (f2) s.frequency.exponentialRampToValueAtTime(f2, n + len); g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + .004); g.gain.exponentialRampToValueAtTime(.0001, n + len); s.connect(g); g.connect(o); s.start(n); s.stop(n + len + .02); }
  hiss(o, f, q, len, v, t = 0, kind = 'bandpass', up = .004, f2) { const a = this.a, s = a.createBufferSource(), b = a.createBiquadFilter(), g = a.createGain(), n = a.currentTime + t; s.buffer = this.n; s.loop = true; b.type = kind; b.frequency.setValueAtTime(f, n); if (f2) b.frequency.exponentialRampToValueAtTime(f2, n + len); b.Q.value = q; g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + up); g.gain.exponentialRampToValueAtTime(.0001, n + len); s.connect(b); b.connect(g); g.connect(o); s.start(n, Math.random()); s.stop(n + len + .02); }
  play(w, v = 1, pan = 0, cut) {
    if (!this.a || v < .005) return; const o = this.to(v, pan, cut), r = Math.random, k = .93 + r() * .14;
    switch (w) {
      case 'step': this.tone(o, 120 * k, .13, .9, 'sine', 0, 62); this.hiss(o, 1300, 1.3, .04, .7); this.tone(o, 380 * k, .04, .3, 'triangle', 0, 240); break;
      case 'bath': this.hiss(o, 4200 * k, 1.6, .10, .35, 0, 'bandpass', .04); this.hiss(o, 3300 * k, 1.6, .09, .3, .12, 'bandpass', .03); break;
      case 'bed': this.hiss(o, 1100 * k, .8, .2, .3, 0, 'bandpass', .08, 600); break;
      case 'kitchen': this.hiss(o, 2600 * k, 2, .13, .3, 0, 'bandpass', .03, 1700); break;
      case 'hall': for (let i = 0; i < 5; i++) this.tone(o, 2500 + r() * 2600, .09, .10, 'triangle', r() * .12); break;
      case 'cloth': this.hiss(o, 900, .7, .22, .3, 0, 'bandpass', .09, 500); break;
      case 'scrape': for (let i = 0; i < 7; i++) this.hiss(o, 800 * k + i * 60, 5, .07, .8, i * .05 + r() * .02, 'bandpass', .02); this.tone(o, 190 * k, .3, .2, 'sawtooth', 0, 150); this.tone(o, 150, .1, .5, 'sine', .38, 80); break;
      case 'creak': for (let i = 0; i < 9; i++) this.tone(o, 165 + i * 13 + r() * 30, .07, .16, 'sawtooth', i * .045 + r() * .015); this.hiss(o, 700, 2, .3, .2, 0, 'bandpass', .1); break;
      case 'set': this.tone(o, 210 * k, .1, .7, 'sine', 0, 120); this.hiss(o, 1800, 2, .04, .8); this.tone(o, 620, .12, .2, 'triangle', .02); break;
      case 'done': this.tone(o, 1319, 1.1, .2, 'sine'); this.tone(o, 1976, .9, .12, 'sine', .07); break;
      case 'drift': this.hiss(o, 420, 1.2, 1.3, .6, 0, 'bandpass', .5, 900); this.tone(o, 90, 1.2, .3, 'sine', 0, 60); break;
      case 'no': this.tone(o, 196, .16, .4, 'triangle', 0, 160); break;
      case 'heart': this.tone(o, 62, .14, 1, 'sine', 0, 42); this.tone(o, 56, .16, .7, 'sine', .19, 38); break;
      case 'sting': for (const f of [233, 247, 349, 370, 523, 740]) this.tone(o, f, .9, .2, 'sawtooth', r() * .015, f * 1.06); this.hiss(o, 2200, .6, .7, .8, 0, 'bandpass', .3, 900); break;
      case 'dong': for (const t of [0, .9, 1.8]) for (const [f, a] of [[196, .6], [392, .3], [523, .2], [784, .1]]) this.tone(o, f, 1.8, a, 'sine', t); break;
      case 'door': this.hiss(o, 2000, 2, .05, 1.2); this.tone(o, 840, .4, .3, 'triangle'); this.hiss(o, 500, 1, .4, .8, .15, 'lowpass', .1); for (let i = 0; i < 9; i++) { const t = .7 + r() * 1.6, f = 2600 + r() * 1400; this.tone(o, f, .07, .07, 'sine', t, f * 1.3); this.tone(o, f * 1.1, .06, .06, 'sine', t + .09, f * .9); } break;
      case 'win': [[659, 0], [784, .16], [988, .32], [1319, .5]].forEach(([f, t]) => { this.tone(o, f, 1.3, .13, 'sine', t); this.tone(o, f * 4, .35, .03, 'sine', t); }); break;
      case 'lose': [[659, 0], [622, .24], [554, .50], [466, .82]].forEach(([f, t]) => { this.tone(o, f, 1.6, .13, 'sine', t); this.tone(o, f * 4.02, .35, .03, 'sine', t); }); break;
      // how it ends
      case 'soap': this.tone(o, 500, .35, .5, 'sine', 0, 1500); this.tone(o, 80, .5, 1.5, 'sine', .38, 35); this.hiss(o, 500, 1, .2, 1.3, .38, 'lowpass'); break;
      case 'dryer': for (let i = 0; i < 14; i++) this.hiss(o, 2500 + r() * 4500, 2, .05, 1, i * .06 + r() * .03); this.tone(o, 100, .9, .5, 'square'); this.tone(o, 50, 1, .5, 'sawtooth'); break;
      case 'stove': case 'lamp': this.hiss(o, 300, .7, 1.4, 2, 0, 'lowpass', .12, 1400); for (let i = 0; i < 16; i++) this.hiss(o, 2500 + r() * 2500, 3, .02, .8, r() * 1.2); this.tone(o, 60, .8, .8, 'sine', 0, 36); break;
      case 'fan': for (let i = 0; i < 9; i++) this.hiss(o, 700, 1.2, .07, 1.2, i * .05, 'bandpass', .02); this.smash(o, .45); break;
      case 'knives': case 'sword': this.hiss(o, 5200, 2, .2, .8, 0, 'bandpass', .05); for (const f of [2100, 3370, 4720]) this.tone(o, f, .7, .2, 'triangle', .12 + r() * .1); this.tone(o, 110, .25, 1.2, 'sine', .16, 50); break;
      case 'clock': this.smash(o, .1); for (const f of [196, 277, 415, 587]) this.tone(o, f, 2.2, .3, 'sine', .12 + r() * .05); break;
      case 'skate': for (let i = 0; i < 7; i++) { this.tone(o, 150 + r() * 60, .12, 1, 'sine', .1 + i * .13, 60); this.hiss(o, 900, 1, .06, .8, .1 + i * .13); } break;
      default: this.smash(o, .05);
    }
  }
  smash(o, t) { this.tone(o, 90, .6, 1.6, 'sine', t, 30); this.hiss(o, 600, .6, .5, 1.8, t, 'lowpass'); for (let i = 0; i < 9; i++) this.tone(o, 900 + Math.random() * 2600, .12, .12, 'triangle', t + .04 + Math.random() * .4); }
};

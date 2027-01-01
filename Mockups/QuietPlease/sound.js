// Every sound, made from nothing. Each comes from where it is made, as heard by whoever plays.
window.Sound = class {
  constructor() { this.on = true; }
  start() { if (!this.a) { try { const a = this.a = new (window.AudioContext || webkitAudioContext)(), c = a.createDynamicsCompressor(); this.out = a.createGain(); this.out.gain.value = .8; this.out.connect(c); c.connect(a.destination); const n = a.createBuffer(1, a.sampleRate, a.sampleRate), d = n.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1; this.n = n; const e = a.createBuffer(2, a.sampleRate * 1.8, a.sampleRate); for (let k = 0; k < 2; k++) { const q = e.getChannelData(k); for (let i = 0; i < q.length; i++) q[i] = (Math.random() * 2 - 1) * (1 - i / q.length) ** 3.2; } const r = a.createConvolver(); r.buffer = e; const w = a.createGain(); w.gain.value = .28; r.connect(w); w.connect(this.out); this.hall = r; } catch (e) { this.a = null; } } if (this.a && this.a.state === 'suspended') this.a.resume(); }
  to(v, pan) { const a = this.a, g = a.createGain(), p = a.createStereoPanner(); g.gain.value = v; p.pan.value = Math.max(-1, Math.min(1, pan)); g.connect(p); p.connect(this.out); p.connect(this.hall); return g; }
  tone(o, f, len, v, type = 'sine', t = 0, f2) { const a = this.a, s = a.createOscillator(), g = a.createGain(), n = a.currentTime + t; s.type = type; s.frequency.setValueAtTime(f, n); if (f2) s.frequency.exponentialRampToValueAtTime(f2, n + len); g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + .004); g.gain.exponentialRampToValueAtTime(.0004, n + len); s.connect(g); g.connect(o); s.start(n); s.stop(n + len + .02); }
  hiss(o, f, q, len, v, t = 0, kind = 'bandpass', up = .004) { const a = this.a, s = a.createBufferSource(), b = a.createBiquadFilter(), g = a.createGain(), n = a.currentTime + t; s.buffer = this.n; s.loop = true; b.type = kind; b.frequency.value = f; b.Q.value = q; g.gain.setValueAtTime(0, n); g.gain.linearRampToValueAtTime(v, n + up); g.gain.exponentialRampToValueAtTime(.0004, n + len); s.connect(b); b.connect(g); g.connect(o); s.start(n, Math.random() * .5); s.stop(n + len + .02); }
  play(w, v, pan) {
    if (!this.a || !this.on || v < .01) return; const o = this.to(v, pan);
    switch (w) {
      case 'ding': for (const [f, k] of [[2093, .3], [4200, .16], [5610, .1], [7900, .05]]) this.tone(o, f, 1.1, k); break;
      case 'ring': for (let i = 0; i < 4; i++) { this.tone(o, 2450, .08, .22, 'square', i * .075); this.tone(o, 3120, .08, .14, 'square', i * .075 + .03); } break;
      case 'clack': this.hiss(o, 2600, 2, .05, 1.2); this.hiss(o, 900, 3, .09, 1, .045); this.tone(o, 310, .07, .5, 'square'); break;
      case 'fft': this.hiss(o, 3000, .8, .22, .5, 0, 'bandpass', .03); break;
      case 'tap': this.hiss(o, 420, 1.4, .07, .7); this.tone(o, 120, .06, .35); break;
      case 'stomp': this.hiss(o, 300, 1, .13, 1.3); this.tone(o, 86, .13, .9, 'sine', 0, 50); break;
      case 'creak': for (let i = 0; i < 9; i++) this.tone(o, 190 + i * 16 + Math.random() * 40, .05, .22, 'sawtooth', i * .045 + Math.random() * .01); break;
      case 'hh': this.hiss(o, 1100, .7, .5, .16, 0, 'bandpass', .18); this.hiss(o, 750, .7, .5, .12, .65, 'bandpass', .15); break;
      case 'gasp': this.hiss(o, 1500, .8, .5, .9, 0, 'bandpass', .28); this.hiss(o, 800, .8, .6, .6, .55, 'bandpass', .1); break;
      case 'slip': this.hiss(o, 1900, .7, .3, .5, 0, 'bandpass', .12); this.tone(o, 170, .09, .3, 'sine', .24); break;
      case 'stamp': this.tone(o, 96, .16, 1.1, 'sine', 0, 48); this.hiss(o, 700, 1, .07, 1); break;
      case 'tick': this.tone(o, 1250, .03, .25, 'square'); break; case 'tock': this.tone(o, 900, .035, .25, 'square'); break;
      case 'jingle': for (let i = 0; i < 4; i++) this.tone(o, 3600 + Math.random() * 2600, .14, .07, 'sine', i * .055 + Math.random() * .03); this.hiss(o, 260, .8, .5, .35, 0, 'bandpass', .2); break;
      case 'hmm': this.tone(o, 176, .7, .16, 'triangle', 0, 150); break;
      case 'shhh': this.hiss(o, 5200, .6, 1.7, 1.5, 0, 'bandpass', .12); this.hiss(o, 3100, .8, 1.6, .9, 0, 'bandpass', .1); break;
      case 'here': for (let i = 0; i < 3; i++) this.hiss(o, 2400 + i * 900, 3, .12, .35, i * .1, 'bandpass', .04); break;
      case 'type': this.hiss(o, 2800, 3, .025, .25); this.tone(o, 480, .02, .1, 'square'); break;
      case 'heart': this.tone(o, 62, .14, 1, 'sine', 0, 42); this.tone(o, 56, .16, .7, 'sine', .2, 38); break;
      case 'sting': for (const f of [233, 247, 349, 370]) this.tone(o, f, 1.1, .14, 'sawtooth', 0, f * 1.06); break;
    }
  }
};

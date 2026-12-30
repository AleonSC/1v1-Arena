// Every sound is made here: shoes, scrapes, the tape deck, and a beat from the boombox.
const Sound = (() => {
let a, out, beat, hiss, noise, on = true, timer;
const start = () => {
  if (a) { a.resume(); return; }
  try { a = new (window.AudioContext || window.webkitAudioContext)(); } catch { return; }
  out = a.createDynamicsCompressor(); const m = a.createGain(); m.gain.value = 0.8; out.connect(m).connect(a.destination); start.main = m;
  noise = a.createBuffer(1, a.sampleRate * 2, a.sampleRate); const d = noise.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  beat = a.createGain(); beat.gain.value = 0.3; const lp = a.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 3400; beat.connect(lp).connect(out);
  const s = a.createBufferSource(); s.buffer = noise; s.loop = true; const f = a.createBiquadFilter(); f.type = 'highpass'; f.frequency.value = 4200; hiss = a.createGain(); hiss.gain.value = 0.006; s.connect(f).connect(hiss).connect(out); s.start();
  let step = 0, next = a.currentTime + 0.1; const S = 60 / 92 / 4;
  timer = setInterval(() => { if (document.hidden) { next = Math.max(next, a.currentTime + 0.05); return; } while (next < a.currentTime + 0.2) { bar(step++, next + (step % 2 ? 0 : S * 0.16), S); next += S; } }, 60);
};
const env = (g, t, v, len) => { g.gain.setValueAtTime(v, t); g.gain.exponentialRampToValueAtTime(0.0005, t + len); };
const puff = (t, v, len, type, freq, to = out, q = 1, end) => { if (!a) return; const s = a.createBufferSource(), f = a.createBiquadFilter(), g = a.createGain(); s.buffer = noise; f.type = type; f.Q.value = q; f.frequency.setValueAtTime(freq, t); if (end) f.frequency.exponentialRampToValueAtTime(end, t + len); env(g, t, v, len); s.connect(f).connect(g).connect(to); s.start(t, Math.random()); s.stop(t + len); };
const tone = (t, v, len, freq, type = 'sine', to = out, end) => { if (!a) return; const o = a.createOscillator(), g = a.createGain(); o.type = type; o.frequency.setValueAtTime(freq, t); if (end) o.frequency.exponentialRampToValueAtTime(end, t + len); env(g, t, v, len); o.connect(g).connect(to); o.start(t); o.stop(t + len); };
const hz = n => 440 * 2 ** ((n - 69) / 12);
function bar(i, t, S) {
  const s = i % 16, b = Math.floor(i / 16) % 4;
  if ([0, 7, 10].includes(s) || b === 3 && s === 14) tone(t, 0.9, 0.22, 120, 'sine', beat, 42);
  if (s === 4 || s === 12) { puff(t, 0.55, 0.16, 'bandpass', 1900, beat, 0.7); tone(t, 0.3, 0.09, 210, 'triangle', beat, 140); }
  if (s % 2 === 0) puff(t, s % 4 === 2 ? 0.2 : 0.12, 0.04, 'highpass', 8000, beat);
  const root = [38, 38, 43, 41][b]; const n = { 0: 0, 3: 0, 6: 12, 7: 10, 10: 0, 13: 7 }[s]; if (n !== undefined) tone(t, 0.42, S * 2, hz(root + n), 'triangle', beat);
  if (s === 0 || s === 6) for (const c of [[62, 65, 69, 72], [62, 65, 69, 72], [62, 65, 67, 70], [60, 65, 69, 72]][b]) { tone(t, 0.055, s ? 0.5 : 0.85, hz(c), 'sine', beat); tone(t, 0.016, 0.2, hz(c + 12), 'triangle', beat); }
}
const at = () => a ? a.currentTime : 0;
const play = {
  step: v => puff(at(), 0.12 * v, 0.06, 'bandpass', 700 + Math.random() * 500, out, 0.9),
  jump: () => { puff(at(), 0.16, 0.14, 'bandpass', 500, out, 0.8, 1500); }, land: v => { puff(at(), 0.3 * v, 0.12, 'lowpass', 420); tone(at(), 0.3 * v, 0.1, 95, 'sine', out, 50); },
  Slide: () => puff(at(), 0.25, 0.6, 'bandpass', 2600, out, 0.6, 900), Rail: () => { puff(at(), 0.3, 0.7, 'bandpass', 3600, out, 6, 3000); tone(at(), 0.1, 0.4, 880, 'triangle'); }, 'Wall run': () => { for (let i = 0; i < 4; i++) puff(at() + i * 0.09, 0.2, 0.05, 'bandpass', 900); }, 'Wall kick': () => { puff(at(), 0.4, 0.09, 'lowpass', 900); puff(at() + 0.03, 0.2, 0.25, 'bandpass', 600, out, 1, 1800); },
  Vault: () => { puff(at(), 0.3, 0.05, 'lowpass', 1200); puff(at() + 0.05, 0.16, 0.25, 'bandpass', 800, out, 1, 1600); }, Climb: () => { puff(at(), 0.28, 0.06, 'lowpass', 900); puff(at() + 0.12, 0.16, 0.2, 'bandpass', 1200); }, Roll: () => { puff(at(), 0.3, 0.35, 'lowpass', 600); },
  flip: () => puff(at(), 0.22, 0.42, 'bandpass', 420, out, 1.4, 1700), Bail: () => { puff(at(), 0.6, 0.2, 'lowpass', 500); tone(at(), 0.5, 0.2, 110, 'sine', out, 40); puff(at() + 0.18, 0.3, 0.25, 'lowpass', 700); },
  beep: hi => tone(at(), 0.12, hi ? 0.35 : 0.12, hi ? 1760 : 1175, 'square'), Perfect: () => { [0, 7, 12].forEach((n, i) => tone(at() + i * 0.05, 0.13, 0.22, hz(81 + n), 'triangle')); }, Good: () => { [0, 7].forEach((n, i) => tone(at() + i * 0.05, 0.11, 0.18, hz(76 + n), 'triangle')); }, Sloppy: () => tone(at(), 0.1, 0.16, hz(67), 'triangle'), Missed: () => tone(at(), 0.1, 0.28, 190, 'sawtooth', out, 95),
  clunk: () => { puff(at(), 0.5, 0.05, 'lowpass', 1500); tone(at(), 0.4, 0.08, 140, 'square', out, 70); puff(at() + 0.13, 0.35, 0.04, 'bandpass', 2300); }, rewind: () => { for (let i = 0; i < 5; i++) tone(at() + i * 0.07, 0.035, 0.1, 500 + i * 240, 'sawtooth', out, 700 + i * 300); puff(at(), 0.2, 0.45, 'highpass', 3000); },
  letter: () => { puff(at(), 0.6, 0.12, 'lowpass', 900); tone(at(), 0.5, 0.3, 130, 'square', out, 60); }, win: () => [0, 4, 7, 12, 16].forEach((n, i) => tone(at() + i * 0.09, 0.14, 0.4, hz(72 + n), 'triangle')),
};
return { start, play: (n, v) => { if (a && on && play[n]) play[n](v); }, flip() { on = !on; if (start.main) start.main.gain.value = on ? 0.8 : 0; return on; }, wear(w) { if (hiss) hiss.gain.setTargetAtTime(0.006 + 0.014 * w, at(), 0.3); }, music(v) { if (beat) beat.gain.setTargetAtTime(v, at(), 0.4); } };
})();

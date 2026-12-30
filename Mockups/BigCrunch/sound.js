// A low hum for each hole, and a few noises. Starts with the first click.
(function (out) {
let A, master, hum = [], noise, on = true;
function start() {
  if (A) return; const C = window.AudioContext || window.webkitAudioContext; if (!C) return; A = new C(); master = A.createGain(); master.gain.value = on ? .5 : 0; master.connect(A.destination);
  noise = A.createBuffer(1, A.sampleRate * 2, A.sampleRate); const d = noise.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  for (const f of [41, 49]) { const o = A.createOscillator(), g = A.createGain(); o.type = 'triangle'; o.frequency.value = f; g.gain.value = 0; o.connect(g).connect(master); o.start(); hum.push([o, g, f]); }
}
function hiss(t, f0, f1, v, q) { if (!A) return; const s = A.createBufferSource(), b = A.createBiquadFilter(), g = A.createGain(), n = A.currentTime; s.buffer = noise; b.type = 'bandpass'; b.Q.value = q || 1.2; b.frequency.setValueAtTime(f0, n); b.frequency.exponentialRampToValueAtTime(f1, n + t); g.gain.setValueAtTime(v, n); g.gain.exponentialRampToValueAtTime(.001, n + t); s.connect(b).connect(g).connect(master); s.start(n, Math.random(), t); }
function tone(f, t, v, type, to) { if (!A) return; const o = A.createOscillator(), g = A.createGain(), n = A.currentTime; o.type = type || 'sine'; o.frequency.setValueAtTime(f, n); if (to) o.frequency.exponentialRampToValueAtTime(to, n + t); g.gain.setValueAtTime(.0001, n); g.gain.exponentialRampToValueAtTime(v, n + .02); g.gain.exponentialRampToValueAtTime(.0001, n + t); o.connect(g).connect(master); o.start(); o.stop(n + t); }
out.Sound = { start, mute() { on = !on; if (master) master.gain.value = on ? .5 : 0; return on; },
  tick(sim) { if (A) hum.forEach(([o, g, f], i) => { const q = sim.G[i]; o.frequency.setTargetAtTime(f + q.m * .5, A.currentTime, .2); g.gain.setTargetAtTime(sim.over ? 0 : .03 + q.m * .0012 + q.pulse * .1, A.currentTime, .1); }); },
  event(e, sim) { if (e.t === 'throw') hiss(.5, 500, 2600, .3); if (e.t === 'cast') { const g = BC.POWERS[e.k].good; [0, 4, 7, 12].forEach((s, i) => setTimeout(() => tone((g ? 330 : 165) * 2 ** ((g ? s : -s * .5) / 12), .9, .12, g ? 'sine' : 'sawtooth'), i * 60)); } if (e.t === 'merge') { tone(120, 1.2, .5, 'sine', 28); hiss(.9, 900, 80, .4, .6); } if (e.t === 'over') tone(200, 3, .5, 'sine', 22); } };
})(window);

// Turns a treehouse round, or lets you look about inside. The light is painted on (model.py), so nothing here has to shine.
class View {
  constructor(canvas) {
    this.r = new THREE.WebGLRenderer({ canvas, antialias: true }); this.r.setPixelRatio(Math.min(devicePixelRatio || 1, 2));
    this.s = new THREE.Scene(); this.c = new THREE.PerspectiveCamera(42, 1, 0.05, 120); this.made = {}; this.el = canvas; this.on = false; this.inside = false; this.still = matchMedia('(prefers-reduced-motion: reduce)').matches; this.touched = false;
    this.sky(); this.reset(); this.hands();
    this.size = new ResizeObserver(() => this.fit()); this.size.observe(canvas); this.last = 0; const tick = t => { requestAnimationFrame(tick); if (this.on) this.draw(Math.min(0.05, (t - this.last) / 1000)); this.last = t }; requestAnimationFrame(tick);
  }
  sky() { // dusk, as over the game's yard, with some stars
    const g = new THREE.SphereGeometry(60, 32, 24), p = g.attributes.position, c = [], mix = [[-1, 0x171029], [0.0, 0x4a2c5e], [0.10, 0xb0526a], [0.17, 0x8a4a86], [0.42, 0x40327a], [1, 0x171b48]].map(([h, k]) => [h, new THREE.Color(k)]), q = new THREE.Color();
    for (let i = 0; i < p.count; i++) { const h = p.getY(i) / 60; let k = mix.findIndex(m => m[0] >= h); k = Math.max(1, k); const [a, b] = [mix[k - 1], mix[k]]; q.copy(a[1]).lerp(b[1], (h - a[0]) / (b[0] - a[0])); c.push(q.r, q.g, q.b) }
    g.setAttribute('color', new THREE.Float32BufferAttribute(c, 3)); this.s.add(new THREE.Mesh(g, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide, depthWrite: false })));
    const s = []; for (let i = 0; i < 420; i++) { const a = i * 2.39996, h = 0.28 + 0.72 * ((i * 0.618) % 1), w = Math.sqrt(1 - h * h); s.push(55 * w * Math.cos(a), 55 * h, 55 * w * Math.sin(a)) }
    const d = new THREE.BufferGeometry(); d.setAttribute('position', new THREE.Float32BufferAttribute(s, 3)); this.s.add(new THREE.Points(d, new THREE.PointsMaterial({ color: 0xdcd6ff, size: 1.6, sizeAttenuation: false })));
  }
  bytes(b, T) { const s = atob(b), a = new Uint8Array(s.length); for (let i = 0; i < a.length; i++) a[i] = s.charCodeAt(i); return new T(a.buffer) }
  async show(name, spot) {
    if (!this.made[name]) {
      const m = self.MODELS[name], g = new THREE.BufferGeometry(), l = new THREE.BufferGeometry(), k = 32767 / 3000;
      g.setAttribute('position', new THREE.BufferAttribute(this.bytes(m.p, Int16Array), 3, true)); g.setAttribute('uv', new THREE.BufferAttribute(this.bytes(m.u, Uint16Array), 2, true)); g.setIndex(new THREE.BufferAttribute(this.bytes(m.f, Uint32Array), 1));
      l.setAttribute('position', new THREE.BufferAttribute(this.bytes(m.q, Int16Array), 3, true)); l.setAttribute('color', new THREE.BufferAttribute(this.bytes(m.c, Uint8Array), 3, true));
      const t = await new Promise((yes, no) => new THREE.TextureLoader().load(m.pic, yes, undefined, no)); t.anisotropy = this.r.capabilities.getMaxAnisotropy();
      const o = this.made[name] = new THREE.Group(); o.add(new THREE.Mesh(g, new THREE.MeshBasicMaterial({ map: t, side: THREE.DoubleSide })), new THREE.Mesh(l, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.DoubleSide }))); o.scale.setScalar(k); o.children.forEach(c => c.frustumCulled = false); this.s.add(o); delete self.MODELS[name];
    }
    for (const n in this.made) this.made[n].visible = n == name; this.spot = spot; if (this.inside) this.enter(true); this.fit();
  }
  reset() { this.a = -0.42; this.b = 0.13; this.far = 12.6; this.mid = new THREE.Vector3(0, 2.95, 0.3) }
  enter(yes) { this.inside = yes; this.touched = false; if (yes) { this.la = this.spot.turn; this.lb = this.spot.down; this.wide = 72 } else this.reset() }
  fit() { const w = this.el.clientWidth, h = this.el.clientHeight; if (!w || !h) return; this.r.setSize(w, h, false); this.c.aspect = w / h; this.dirty = true }
  hands() {
    const at = new Map(); let gap = 0; const e = this.el, k = () => { const [p, q] = [...at.values()]; return Math.hypot(p.x - q.x, p.y - q.y) };
    e.addEventListener('pointerdown', v => { e.setPointerCapture(v.pointerId); at.set(v.pointerId, { x: v.clientX, y: v.clientY }); this.touched = true; if (at.size == 2) gap = k() });
    e.addEventListener('pointermove', v => { const o = at.get(v.pointerId); if (!o) return; const dx = v.clientX - o.x, dy = v.clientY - o.y; o.x = v.clientX; o.y = v.clientY; if (at.size == 2) { const n = k(); this.zoom(gap / n); gap = n } else this.drag(dx, dy) });
    for (const n of ['pointerup', 'pointercancel']) e.addEventListener(n, v => at.delete(v.pointerId));
    e.addEventListener('wheel', v => { v.preventDefault(); this.touched = true; this.zoom(Math.exp(v.deltaY * 0.0011)) }, { passive: false });
    e.addEventListener('keydown', v => { const m = { ArrowLeft: [-40, 0], ArrowRight: [40, 0], ArrowUp: [0, -30], ArrowDown: [0, 30] }[v.key]; if (m) { v.preventDefault(); this.touched = true; this.drag(...m) } else if ('+=-'.includes(v.key)) { this.touched = true; this.zoom(v.key == '-' ? 1.12 : 0.89) } });
  }
  drag(x, y) { if (this.inside) { this.la += x * 0.004; this.lb = Math.max(-1.3, Math.min(1.3, this.lb + y * 0.004)) } else { this.a -= x * 0.007; this.b = Math.max(-0.16, Math.min(1.35, this.b + y * 0.006)) } }
  zoom(k) { if (this.inside) this.wide = Math.max(35, Math.min(95, this.wide * k)); else this.far = Math.max(2.6, Math.min(17, this.far * k)) }
  draw(dt) {
    if (!this.touched && !this.still && !this.inside) this.a += dt * 0.16;
    const c = this.c;
    if (this.inside) { const [x, y, z] = this.spot.eye; c.fov = this.wide; c.position.set(x, y, z); c.lookAt(x + Math.sin(this.la) * Math.cos(this.lb), y + Math.sin(this.lb), z - Math.cos(this.la) * Math.cos(this.lb)) }
    else { const tall = Math.max(1, 1.05 / c.aspect), f = this.far * tall; c.fov = 42; c.position.set(this.mid.x + f * Math.sin(this.a) * Math.cos(this.b), Math.max(0.15, this.mid.y + f * Math.sin(this.b)), this.mid.z + f * Math.cos(this.a) * Math.cos(this.b)); c.lookAt(this.mid) }
    c.updateProjectionMatrix(); this.r.render(this.s, c);
  }
}

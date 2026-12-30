// A kid in baggy clothes, posed from what the simulation says they're doing.
const Figure = (() => {
const T = THREE, Thigh = 0.43, Shin = 0.42, Sole = 0.09, Hip = Thigh + Shin + Sole;
const { sin, cos, max, min, PI, abs } = Math;

const Outfits = [
  { skin: 0xd99a72, hat: 0xe0322b, top: 0xf2ede0, print: 0xe0322b, sleeve: 0x25262c, jeans: 0x4a6696, shoe: 0x1c1c20, hair: 0x2c1a12, beanie: true },
  { skin: 0x9a6242, hat: 0xf4c430, top: 0x0f9a8c, print: 0xf4c430, sleeve: 0x0f9a8c, jeans: 0xb79a6b, shoe: 0xf4efe4, hair: 0x15100e, beanie: false },
];

const ghostTime = { value: 0 };
function ghostStuff(color) {
  return new T.ShaderMaterial({
    transparent: true, depthWrite: true, uniforms: { uT: ghostTime, uTint: { value: new T.Color(color) }, uShow: { value: 1 } },
    vertexShader: `uniform float uT,uShow; varying vec3 vN; varying vec3 vV;
      float h(float n){return fract(sin(n*91.7)*4375.5);}
      void main(){ vec4 p=modelViewMatrix*vec4(position,1.); vN=normalize(normalMatrix*normal); vV=normalize(-p.xyz);
      vec4 w=modelMatrix*vec4(position,1.); float slice=floor(w.y*9.+uT*7.); float j=step(.8,h(slice+floor(uT*14.)))*(h(slice*3.1)-.5);
      p.x+=j*.35*(1.4-uShow); gl_Position=projectionMatrix*p; }`,
    fragmentShader: `uniform float uT,uShow; uniform vec3 uTint; varying vec3 vN; varying vec3 vV;
      float h(vec2 n){return fract(sin(dot(n,vec2(12.9,78.2)))*43758.5);}
      void main(){ float rim=pow(1.-abs(dot(vN,vV)),1.5); float line=step(.35,fract(gl_FragCoord.y*.25-uT*3.));
      if(h(floor(gl_FragCoord.xy*.5)+floor(uT*20.))>uShow*1.15) discard;
      gl_FragColor=vec4(mix(uTint*.75,vec3(1.),rim*.9)*(.75+.4*line),(.5+.5*rim)*(.55+.45*line)); }` });
}

class Figure {
  constructor(who, ghost) {
    const o = Outfits[who], mats = {};
    const g = ghost ? ghostStuff(who ? 0x19e0cf : 0xff5a3c) : null;
    this.ghost = g;
    const m = c => g || (mats[c] ||= new T.MeshLambertMaterial({ color: c }));
    const part = (geo, c, to, x = 0, y = 0, z = 0) => { const a = new T.Mesh(geo, m(c)); a.position.set(x, y, z); a.castShadow = !ghost; to.add(a); return a; };
    const joint = (to, x, y, z) => { const j = new T.Group(); j.position.set(x, y, z); j.rotation.order = 'YZX'; to.add(j); return j; };
    const cap = (r, l) => new T.CapsuleGeometry(r, l, 4, 10), ball = (r) => new T.SphereGeometry(r, 14, 10);
    this.root = new T.Group();
    this.pivot = joint(this.root, 0, Hip, 0); this.pivot.rotation.order = 'YXZ';
    this.body = joint(this.pivot, 0, 0, 0);
    // Trousers' seat, shirt, neck.
    part(ball(0.17), o.jeans, this.body, 0, 0.0, 0).scale.set(1.08, 0.85, 0.85);
    this.chest = joint(this.body, 0, 0.06, 0);
    const shirt = new T.LatheGeometry([[0, -0.12], [0.215, -0.13], [0.222, -0.1], [0.205, 0.1], [0.215, 0.3], [0.19, 0.4], [0.1, 0.46], [0, 0.47]].map(p => new T.Vector2(...p)), 16);
    part(shirt, o.top, this.chest).scale.z = 0.72;
    const print = part(new T.PlaneGeometry(0.2, 0.17), o.print, this.chest, 0, 0.22, 0.158); print.castShadow = false;
    const back = part(new T.PlaneGeometry(0.24, 0.22), o.print, this.chest, 0, 0.22, -0.158); back.rotation.y = PI; back.castShadow = false;
    if (!o.beanie) part(new T.TorusGeometry(0.1, 0.055, 8, 14), o.top, this.chest, 0, 0.42, -0.07).rotation.x = 1.2;      // hood
    part(cap(0.055, 0.06), o.skin, this.chest, 0, 0.5, 0);
    // Head.
    this.head = joint(this.chest, 0, 0.55, 0);
    part(ball(0.135), o.skin, this.head, 0, 0.11, 0.005).scale.set(0.92, 1.08, 0.98);
    part(ball(0.03), o.skin, this.head, 0, 0.09, 0.14);
    for (const s of [-1, 1]) { part(ball(0.03), o.skin, this.head, s * 0.125, 0.1, 0); if (!ghost) { part(ball(0.017), 0x15100e, this.head, s * 0.05, 0.125, 0.122); } }
    if (o.beanie) {
      const cone = new T.SphereGeometry(0.146, 16, 10, 0, PI * 2, 0, PI * 0.52);
      part(cone, o.hat, this.head, 0, 0.145, -0.012).scale.set(1, 1.05, 1.03);
      part(new T.TorusGeometry(0.137, 0.024, 8, 18), o.hat, this.head, 0, 0.155, -0.008).rotation.x = PI / 2 - 0.12;
      part(ball(0.125), o.hair, this.head, 0, 0.07, -0.035);
    } else {
      part(ball(0.143), o.hair, this.head, 0, 0.115, -0.02).scale.set(0.98, 1.02, 0.95);
      part(new T.SphereGeometry(0.15, 16, 8, 0, PI * 2, 0, PI * 0.46), o.hat, this.head, 0, 0.14, -0.005);
      const peak = part(new T.CylinderGeometry(0.11, 0.11, 0.016, 16, 1, false, -PI / 2, PI), o.hat, this.head, 0, 0.15, -0.11); peak.scale.z = 1.1; peak.rotation.y = PI; peak.rotation.x = 0.12;   // worn backwards
    }
    // Arms and legs: [upper, lower].
    this.arm = [1, -1].map(s => {
      const up = joint(this.chest, s * 0.215, 0.36, 0);
      part(cap(0.075, 0.13), o.top, up, 0, -0.1, 0); part(cap(0.05, 0.16), o.sleeve, up, 0, -0.17, 0);
      const lo = joint(up, 0, -0.28, 0);
      part(cap(0.046, 0.17), o.beanie ? o.sleeve : o.skin, lo, 0, -0.1, 0); part(ball(0.056), o.skin, lo, 0, -0.26, 0.005);
      return { up, lo, s };
    });
    this.leg = [1, -1].map(s => {
      const up = joint(this.body, s * 0.1, -0.02, 0);
      part(cap(0.108, 0.24), o.jeans, up, 0, -0.2, 0);
      const lo = joint(up, 0, -Thigh, 0);
      const flare = new T.CylinderGeometry(0.1, 0.13, 0.4, 12); part(flare, o.jeans, lo, 0, -0.17, 0); part(ball(0.1), o.jeans, lo, 0, 0.02, 0);
      const shoe = part(cap(0.068, 0.15), o.shoe, lo, 0, -Shin - 0.015, 0.055); shoe.rotation.x = PI / 2; shoe.scale.set(1.05, 1, 0.92);
      const sole = part(new T.BoxGeometry(0.13, 0.03, 0.28), 0xf6f1e6, lo, 0, -Shin - 0.075, 0.055);
      return { up, lo, s };
    });
    this.now = null; this.clock = Math.random() * 9;
  }
  set show(v) { this.root.visible = v > 0.02; if (this.ghost) this.ghost.uniforms.uShow.value = v; }

  // f: a frame from the simulation.
  pose(f, dt) {
    this.clock += dt;
    // Lean, tilt, twist of the body; chest; head; arms [forward, out, elbow]; legs [forward, out, knee].
    const p = { lean: 0, tilt: 0, turn: 0, chest: 0, twist: 0, look: 0, a0: [0, 0.12, 0.25], a1: [0, 0.12, 0.25], l0: [0, 0.05, 0.05], l1: [0, 0.05, 0.05], lift: 0, plant: true, fast: 18 };
    const s = f.stride, k = min(1, f.speed / 7), mt = f.mt;
    const legs = (amp, knee) => { p.l0 = [sin(s) * amp + 0.15 * amp, 0.03, max(0.12, (0.55 - 0.75 * cos(s + 0.4)) * knee)]; p.l1 = [-sin(s) * amp + 0.15 * amp, 0.03, max(0.12, (0.55 + 0.75 * cos(s + 0.4)) * knee)]; };
    if (f.mode === 'run') {
      if (k < 0.08) {
        const b = sin(this.clock * 2.2); p.a0 = [0.05, 0.16 + b * 0.02, 0.35]; p.a1 = [0.02, 0.16 + b * 0.02, 0.3]; p.l0 = [0.12, 0.12, 0.16]; p.l1 = [-0.05, 0.12, 0.12]; p.chest = 0.05 + b * 0.015; p.look = sin(this.clock * 0.7) * 0.3; p.fast = 9;
      } else {
        legs(0.95 * k, 1.05 * k); p.lean = 0.24 * k; p.chest = 0.08; p.twist = sin(s) * 0.22 * k;
        p.a0 = [-sin(s) * 0.95 * k, 0.14, 1.1 * k + 0.25]; p.a1 = [sin(s) * 0.95 * k, 0.14, 1.1 * k + 0.25];
        p.lift = abs(cos(s)) * 0.06 * k;
        if (mt < 0.14) p.lift -= 0.08;
      }
    } else if (f.mode === 'air') {
      p.plant = false;
      const up = f.vy > 0 ? 1 : max(0, 1 + f.vy / 6);
      p.lean = 0.1 + 0.1 * up;
      p.l0 = [0.95 * up + 0.35, 0.1, 1.1 * up + 0.35]; p.l1 = [-0.35 * up + 0.05, 0.12, 0.9 * up + 0.3];
      p.a0 = [0.5 - up * 0.9, 0.95 - 0.3 * up, 0.4]; p.a1 = [0.5 + up * 0.7, 0.95 - 0.3 * up, 0.4];
    } else if (f.mode === 'wall') {
      p.plant = false; legs(1, 1.05); p.tilt = 0.5 * f.side; p.lean = 0.12; p.turn = -0.12 * f.side;
      const near = [0.35, 1.35, 0.35], far = [-0.2 + sin(s) * 0.4, 0.95, 0.7]; p.a0 = f.side > 0 ? near : far; p.a1 = f.side > 0 ? far : near;
    } else if (f.mode === 'up') {
      p.plant = false; legs(0.8, 1.2); p.l0[0] += 0.7; p.l1[0] += 0.7; p.lean = -0.12;
      p.a0 = [2.5 + sin(s) * 0.4, 0.15, 0.4]; p.a1 = [2.5 - sin(s) * 0.4, 0.15, 0.4];
    } else if (f.mode === 'mantle') {
      p.plant = false; const q = min(1, mt / f.dur), push = max(0, (q - 0.35) / 0.65);
      p.a0 = p.a1 = [2.9 - 2.7 * push, 0.18, 0.15 + sin(push * PI) * 1.1]; p.lean = 0.5 * sin(push * PI);
      p.l0 = [0.3 + 1.4 * push * (1 - max(0, q - 0.85) * 5), 0.1, 0.4 + 1.5 * sin(push * PI)]; p.l1 = [0.1, 0.05, 0.5]; p.fast = 26;
    } else if (f.mode === 'vault') {
      p.plant = false; const q = min(1, mt / f.dur), mid = sin(q * PI);
      p.lean = 0.3 * mid + 0.1; p.tilt = -0.75 * mid; p.lift = -0.18 * mid;
      p.a0 = [0.2, 1.3 * mid + 0.2, 0.5]; p.a1 = [0.5 - q * 0.9, 0.12, 0.05];       // the right hand on it
      p.l0 = [1.2 * mid + 0.2, 0.85 * mid, 0.5 * mid + 0.2]; p.l1 = [1.35 * mid, -0.55 * mid, 0.8 * mid + 0.2]; p.fast = 24;
    } else if (f.mode === 'slide') {
      p.plant = false; p.lean = -0.95; p.lift = -0.7; p.chest = 0.5; p.turn = 0.2;
      p.l0 = [1.65 - 0.95, 0.1, 0.06]; p.l1 = [1.5 - 0.95 + 0.7, 0.15, 1.75]; p.a0 = [0.9, 0.7, 0.4]; p.a1 = [-0.9, 0.5, 0.25]; p.l0[0] = 0.55; p.fast = 22;
    } else if (f.mode === 'roll') {
      p.plant = false; const q = min(1, mt / 0.5); this.pitch = q * PI * 2; p.lift = -0.5 * sin(min(1, q * 1.15) * PI) ** 0.5;
      p.chest = 0.8; p.l0 = [2, 0.1, 2.2]; p.l1 = [1.9, 0.1, 2.2]; p.a0 = p.a1 = [1.3, 0.2, 1.4]; p.fast = 30;
    } else if (f.mode === 'rail') {
      p.turn = 1.25; p.l0 = [0.55, 0.42, 1]; p.l1 = [0.55, 0.42, 1]; p.lean = 0.12; p.chest = 0.25; p.look = -1.1;
      const w = sin(this.clock * 9) * 0.2; p.a0 = [0.2, 1.35 + w, 0.35]; p.a1 = [0.2, 1.35 - w, 0.35];
    } else if (f.mode === 'bail') {
      p.plant = false; const q = min(1, mt / 0.35), up = max(0, (mt - 0.75) / 0.35);
      p.lean = 1.45 * q * (1 - up); p.lift = -0.74 * q * (1 - up); p.a0 = [2.6 * q, 0.7, 0.3]; p.a1 = [2.2 * q, 0.9, 0.6]; p.l0 = [-0.1, 0.3, 0.3 + 0.6 * sin(mt * 9) * q * (1 - up)]; p.l1 = [0.35 * q, 0.35, 0.9 * q];
    }
    let pitch = 0, spin = 0;
    if (f.mode === 'roll') pitch = this.pitch;
    if (f.flip >= 0) {
      const q = f.flip, e = q * q * (3 - 2 * q), tuck = sin(min(1, q * 1.1) * PI);
      if (f.flipKind === 'Side flip') spin = e * PI * 2 * (f.side || 1); else pitch = e * PI * 2 * (f.flipKind === 'Back flip' ? -1 : 1);
      p.lean = 0; p.chest = 0.5 * tuck; p.lift = 0.12 * tuck; p.fast = 26;
      p.l0 = [2 * tuck + 0.1, 0.12, 2 * tuck + 0.1]; p.l1 = [1.8 * tuck, 0.12, 1.9 * tuck + 0.1]; p.a0 = p.a1 = [1.2 * tuck, 0.35, 1.2 * tuck + 0.2];
      if (spin) { p.l0 = [0.4, 0.5, 0.5]; p.l1 = [0.4, 0.5, 0.9]; p.a0 = p.a1 = [0.3, 1.2, 0.4]; }
    }
    // Ease into it.
    const to = [p.lean, p.tilt, p.turn, p.chest, p.twist, p.look, p.lift, ...p.a0, ...p.a1, ...p.l0, ...p.l1];
    if (!this.now) this.now = to; else { const q = 1 - Math.exp(-p.fast * dt); this.now = this.now.map((v, i) => v + (to[i] - v) * q); }
    const n = this.now;
    this.pivot.rotation.set(n[0] + pitch, n[2], n[1] + spin);
    this.chest.rotation.set(n[3], n[4], 0); this.head.rotation.set(-n[0] * 0.7 - n[3] * 0.7, n[5] - n[4], 0);
    this.arm.forEach((a, i) => { const o = 7 + i * 3; a.up.rotation.set(-n[o], 0, a.s * n[o + 1]); a.lo.rotation.x = -n[o + 2]; });
    this.leg.forEach((l, i) => { const o = 13 + i * 3; l.up.rotation.set(-n[o], 0, l.s * n[o + 1]); l.lo.rotation.x = n[o + 2]; });
    // Feet on the ground: the hips sit as high as the straighter leg allows.
    let hip = Hip;
    if (p.plant) hip = Sole + max(...[13, 16].map(o => Thigh * cos(n[o]) + Shin * cos(n[o] - n[o + 2])));
    this.hip = (this.hip ?? Hip) + (hip - (this.hip ?? Hip)) * (1 - Math.exp(-30 * dt));
    this.pivot.position.y = this.hip + n[6];
    this.root.position.set(f.x, f.y, f.z);
    this.root.rotation.y = f.yaw;
  }
}
Figure.time = ghostTime;
Figure.Outfits = Outfits;
return Figure;
})();

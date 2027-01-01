// What you see. Everything is a picture already (play.py made them): the room all round you, and the lock with your head down.
window.View = class {
  constructor(canvas) {
    this.c = canvas; const g = this.g = canvas.getContext('webgl', { antialias: false, alpha: false, preserveDrawingBuffer: true }); this.pano = document.createElement('canvas'); this.pano.width = PICTURES.size[0]; this.pano.height = PICTURES.size[1]; this.p = this.pano.getContext('2d'); this.tex = {}; this.shown = '';
    const s = (k, t) => { const o = g.createShader(k); g.shaderSource(o, t); g.compileShader(o); if (!g.getShaderParameter(o, g.COMPILE_STATUS)) console.error(g.getShaderInfoLog(o)); return o; }, q = this.prog = g.createProgram();
    g.attachShader(q, s(g.VERTEX_SHADER, 'attribute vec2 a;varying vec2 v;void main(){v=a;gl_Position=vec4(a,0.,1.);}')); g.attachShader(q, s(g.FRAGMENT_SHADER, `precision highp float;varying vec2 v;uniform sampler2D room,a,b,near,base;uniform vec4 cam;uniform vec3 area;uniform vec4 look;uniform vec4 flat_;uniform vec4 light;uniform vec3 lid;
vec3 lin(vec3 c){return pow(c,vec3(2.2));}
vec3 up(vec2 p){float y=cam.x,x=cam.y;vec3 d=normalize(vec3(p.x*cam.z*area.z,1.,p.y*cam.z));float c=cos(look.x),s=sin(look.x);d.xz=vec2(d.x*c-d.z*s,d.x*s+d.z*c);c=cos(x);s=sin(x);d.yz=vec2(d.y*c-d.z*s,d.y*s+d.z*c);float lon=atan(d.x,d.y)+y,lat=asin(d.z);return lin(texture2D(room,clamp(vec2(lon/area.x*.5+.5,(lat-cam.w)/area.y),.001,.999)).rgb);}
vec3 down(vec2 p){p.x*=area.z/1.7778;p=(p/max(1.,area.z/1.7778))/flat_.x+vec2(0.,flat_.y);p=clamp(p*.5+.5,.001,.999);vec3 A=lin(texture2D(a,p).rgb),B=lin(texture2D(b,p).rgb),c=mix(A,B,flat_.z);if(flat_.w>0.){vec3 N=lin(texture2D(near,p).rgb);vec3 k=clamp((N+.002)/(lin(texture2D(base,p).rgb)+.002),0.,5.);c=mix(c,c*k,flat_.w);}return c;}
float h(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
void main(){vec2 p=v;vec3 c=vec3(0.);float n=look.z>.001?9.:1.;for(float i=0.;i<9.;i++){if(i>=n)break;vec2 q=p+vec2(0.,(i-(n-1.)*.5)/9.*look.z);if(look.y<1.)c+=up(q)*(1.-look.y);if(look.y>0.)c+=down(q)*look.y;}c/=n;
float e=dot(p*vec2(.5,.45),p*vec2(.5,.45));c*=1.-e*(1.15+light.z);c=mix(c,c*vec3(.35,.5,1.),clamp(1.-light.x,0.,1.))*light.x;c=mix(c,vec3(dot(c,vec3(.3,.59,.11)))*vec3(1.3,.72,.6),light.z*.5*smoothstep(.1,.5,e));
float lidy=abs(p.y+p.x*p.x*.08*sign(p.y));c*=1.-smoothstep(1.-lid.x*1.15,1.06-lid.x*1.1,lidy)*step(.001,lid.x);
c=pow(max(c,0.),vec3(1./2.2));c+=(h(floor(gl_FragCoord.xy/lid.z)+fract(light.w)*97.)-.5)*.045;gl_FragColor=vec4(c*light.y,1.);}`));
    g.linkProgram(q); g.useProgram(q); const b = g.createBuffer(); g.bindBuffer(g.ARRAY_BUFFER, b); g.bufferData(g.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), g.STATIC_DRAW); const l = g.getAttribLocation(q, 'a'); g.enableVertexAttribArray(l); g.vertexAttribPointer(l, 2, g.FLOAT, false, 0, 0);
    this.u = {}; ['room', 'a', 'b', 'near', 'base', 'cam', 'area', 'look', 'flat_', 'light', 'lid'].forEach(n => this.u[n] = g.getUniformLocation(q, n)); ['room', 'a', 'b', 'near', 'base'].forEach((n, i) => g.uniform1i(this.u[n], i)); g.pixelStorei(g.UNPACK_FLIP_Y_WEBGL, true); this.fit();
  }
  async load(say) { this.im = {}; const all = Object.entries(PICTURES.all); let n = 0; await Promise.all(all.map(async ([k, p]) => { const i = new Image(); i.src = 'data:image/webp;base64,' + p.data; await i.decode(); this.im[k] = i; say(++n / all.length); })); PICTURES.all = Object.fromEntries(all.map(([k, p]) => [k, { box: p.box }])); for (const k in this.im) if (/^(down|grab)/.test(k)) this.tex[k] = this.up(this.im[k]); this.place = {}; }
  up(src, t) { const g = this.g; if (!t) { t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); for (const [k, v] of [[g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE], [g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE], [g.TEXTURE_MIN_FILTER, g.LINEAR], [g.TEXTURE_MAG_FILTER, g.LINEAR]]) g.texParameteri(g.TEXTURE_2D, k, v); } g.activeTexture(g.TEXTURE0); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGB, g.RGB, g.UNSIGNED_BYTE, src); return t; }
  fit() { const d = Math.min(1, 1920 / innerWidth) * Math.min(devicePixelRatio || 1, 1920 / Math.max(innerWidth, 1) > 1 ? 1.5 : 1); this.c.width = Math.round(innerWidth * d); this.c.height = Math.round(innerHeight * d); this.g.viewport(0, 0, this.c.width, this.c.height); }
  // where it stands (0 for nowhere), whom it faces, and what your rival is up to: pick, watch, gone (a dummy now) or out
  room(at, to, rival) {
    const it = at === 'start' ? 'start' : at > 0 && at < 20 ? `it${to}-${String(at).padStart(2, '0')}` : '', w = it + 'w', key = it + rival; if (key === this.shown) return; this.shown = key; const put = n => { const b = PICTURES.all[n].box; this.p.drawImage(this.im[n], b[0], b[1]); };
    this.p.drawImage(this.im.room, 0, 0); if (rival !== 'pick') put(rival); if (it) put(rival === 'watch' && this.im[w] ? w : it); this.tex.room = this.up(this.pano, this.tex.room);
  }
  draw(o) {
    const g = this.g, u = this.u, bind = (i, t) => { g.activeTexture(g.TEXTURE0 + i); g.bindTexture(g.TEXTURE_2D, t); }, D = Math.PI / 180, [l0, l1] = PICTURES.lat, asp = this.c.width / this.c.height; bind(0, this.tex.room); bind(1, this.tex[o.a]); bind(2, this.tex[o.b || o.a]); bind(3, this.tex[o.near || o.a]); bind(4, this.tex['down-w0']);
    this.cam = { yaw: o.yaw, pitch: o.pitch, fov: o.fov, asp }; g.uniform4f(u.cam, o.yaw, o.pitch, Math.tan(o.fov / 2), l0 * D); g.uniform3f(u.area, PICTURES.lon * D, (l1 - l0) * D, asp); g.uniform4f(u.look, o.roll || 0, o.mix, o.blur || 0, 0); g.uniform4f(u.flat_, o.zoom || 1, o.shift || 0, o.ab || 0, o.near ? 1 : 0); g.uniform4f(u.light, o.lit, o.fade ?? 1, o.fear || 0, o.t % 1); g.uniform3f(u.lid, o.lid || 0, 0, Math.max(1, this.c.width / 1600)); g.drawArrays(g.TRIANGLES, 0, 3);
  }
  // where a point in the room is on the screen, 0 to 1
  spot(x, y, z) { const c = this.cam, d = [x, y, z - 1.56], cy = Math.cos(c.yaw), sy = Math.sin(c.yaw), X = d[0] * cy - d[1] * sy, Y = d[0] * sy + d[1] * cy, cp = Math.cos(c.pitch), sp = Math.sin(c.pitch), F = Y * cp + d[2] * sp, Z = -Y * sp + d[2] * cp, k = Math.tan(c.fov / 2); return [X / F / k / c.asp * .5 + .5, .5 - Z / F / k * .5]; }
};

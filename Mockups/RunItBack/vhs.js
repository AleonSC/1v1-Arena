// The picture as the camcorder has it: fisheye, tape noise, and the camera's own lettering.
const Vhs = (() => {
const T = THREE;
class Deck {
  constructor(canvas) {
    this.r = new T.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance' });
    this.r.shadowMap.enabled = true; this.r.shadowMap.type = T.PCFSoftShadowMap;
    this.target = new T.WebGLRenderTarget(4, 4, { type: T.HalfFloatType, samples: 4 });
    this.osd = document.createElement('canvas'); this.g = this.osd.getContext('2d');
    this.osdTex = new T.CanvasTexture(this.osd); this.osdTex.generateMipmaps = false; this.osdTex.minFilter = T.LinearFilter;
    this.u = { tPic: { value: this.target.texture }, tOsd: { value: this.osdTex }, uT: { value: 0 }, uWear: { value: 0 }, uGlitch: { value: 0 }, uFast: { value: 0 }, uSize: { value: new T.Vector2() }, uFish: { value: 0.3 } };
    this.quad = new T.Mesh(new T.PlaneGeometry(2, 2), new T.ShaderMaterial({ uniforms: this.u, depthTest: false, vertexShader: 'varying vec2 v; void main(){ v=uv; gl_Position=vec4(position.xy,0.,1.); }', fragmentShader: `
      varying vec2 v; uniform sampler2D tPic,tOsd; uniform float uT,uWear,uGlitch,uFast,uFish; uniform vec2 uSize;
      float h(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
      float n(float x){ float i=floor(x),f=fract(x); f=f*f*(3.-2.*f); return mix(h(vec2(i,1.7)),h(vec2(i+1.,1.7)),f); }
      vec2 lens(vec2 uv){ vec2 p=uv*2.-1.; float k=uFish; return p*(1.+k*dot(p,p)*.5)/(1.+k*.5)*.5+.5; }
      vec3 grade(vec3 c){ c=c*1.02; c=(c*(2.51*c+.03))/(c*(2.43*c+.59)+.14); c=pow(clamp(c,0.,1.),vec3(1./2.2)); return c; }
      vec3 pic(vec2 uv){ return grade(texture2D(tPic,clamp(uv,.001,.999)).rgb); }
      const mat3 toY=mat3(.299,.596,.211, .587,-.274,-.523, .114,-.322,.312);
      const mat3 toR=mat3(1.,1.,1., .956,-.272,-1.106, .621,-.647,1.703);
      void main(){
        vec2 uv=v; float lines=uSize.y, line=floor(uv.y*lines), px=1./uSize.x, w=uWear, t=floor(uT*30.);
        // Wobble, a tracking band that crawls up, torn lines when it's cut.
        float wob=(n(uv.y*38.+uT*3.)-.5)*.0016*(1.+w*3.)+(h(vec2(line,t))-.5)*.0011*(1.+w*2.);
        float at=fract(uT*.085+.3*n(uT*.4)), band=exp(-pow((uv.y-at)*(14.-6.*w),2.))*w;
        wob+=band*(h(vec2(line*.37,t))-.5)*.05;
        float fastBand=uFast*(smoothstep(.035,.0,abs(uv.y-.22-.02*sin(uT*9.)))+smoothstep(.035,.0,abs(uv.y-.72+.02*sin(uT*7.))));
        wob+=fastBand*(h(vec2(line,t))-.5)*.09;
        float tear=uGlitch*step(.45,n(uv.y*9.+t*3.)); wob+=tear*(n(uv.y*30.+t*7.)-.5)*.3*uGlitch;
        float foot=smoothstep(.022,.0,uv.y); wob+=foot*(.02+.03*h(vec2(line,t)));
        uv.x+=wob; uv.y+=uGlitch*uGlitch*(n(t*1.7)-.5)*.14;
        vec2 q=lens(uv);
        // Brightness is sharp-ish, colour smears to the right.
        vec3 a=pic(q); float y=dot(a,vec3(.299,.587,.114));
        float yl=dot(pic(q-vec2(px*1.7,0.)),vec3(.299,.587,.114)), yr=dot(pic(q+vec2(px*1.7,0.)),vec3(.299,.587,.114));
        y+= (y-(yl+yr)*.5)*.75;
        vec3 smear=vec3(0.); float sum=0.; for(int i=0;i<7;i++){ float o=float(i)-1.6; float k=1.-abs(o-1.4)*.16; smear+=(toY*pic(q-vec2(o*px*(1.9+w*2.2),-px*.8)))*k; sum+=k; } smear/=sum;
        vec3 c=toR*vec3(y,smear.yz*(1.28-.35*w)+vec2(.008,-.004));
        // The lettering is on the tape too.
        vec2 ou=v+vec2(clamp(wob,-.12,.12)*mix(.9,.22,w*(1.-uGlitch)),0.); vec4 o=texture2D(tOsd,ou), ob=texture2D(tOsd,ou+vec2(px*2.2,0.)); float sh=texture2D(tOsd,ou+vec2(-px*2.5,px*2.5)).a;
        c=mix(c,vec3(0.),max(sh-o.a,0.)*.55); c=mix(c,o.rgb/max(o.a,.001),o.a*.96); c+=vec3(.25,.02,-.02)*(ob.a-o.a)*.35;
        // Corners of the lens.
        vec2 e=abs(q*2.-1.); float edge=max(e.x,e.y); vec2 p=v*2.-1.; float osd=o.a;
        c*=mix(smoothstep(1.012,.985,edge),1.,osd); c*=mix(1.-.42*pow(dot(p,p)*.5,1.6),1.,osd);
        // Grain, dropouts, scan lines.
        float g=h(vec2(floor(v.x*uSize.x*.6),line)+t*.137)-.5; c+=g*(.055+.09*w+uGlitch*.25);
        float drop=step(1.-(.0009+.007*w+.03*uGlitch+.05*fastBand+.05*band),h(vec2(floor(v.x*26.+h(vec2(line,t))*26.),line+t*1.3))); c=mix(c,vec3(.95),drop*.75);
        c+=band*.10+fastBand*(h(vec2(floor(v.x*200.),line+t))*.55); c+=foot*(h(vec2(floor(v.x*160.),line+t))-.3)*.6;
        c*=.955+.045*sin(v.y*lines*3.14159);
        c=mix(vec3(.035,.03,.05),vec3(1.,.985,.95),c);
        gl_FragColor=vec4(c,1.);
      }` }));
    this.flat = new T.Scene(); this.flat.add(this.quad); this.eye = new T.Camera(); this.glitch = 0;
  }
  size(w, h) {
    const lines = Math.min(620, Math.max(420, h)), dpr = Math.min(devicePixelRatio || 1, 1.5);
    this.r.setPixelRatio(dpr); this.r.setSize(w, h, false);
    this.target.setSize(Math.round(lines * w / h), Math.round(lines));
    this.u.uSize.value.set(this.target.width, lines);
    const ow = Math.round(720 * w / h); this.osd.width = Math.max(ow, 420); this.osd.height = 720; this.osdTex.dispose();
    this.w = this.osd.width; this.h = 720;
  }
  cut(k = 1) { this.glitch = Math.max(this.glitch, k); }
  draw(scene, cam, dt) {
    this.glitch = Math.max(0, this.glitch - dt * 2.6);
    this.u.uT.value += dt; this.u.uGlitch.value = this.glitch; this.osdTex.needsUpdate = true;
    this.r.setRenderTarget(this.target); this.r.render(scene, cam);
    this.r.setRenderTarget(null); this.r.render(this.flat, this.eye);
  }
}
return { Deck };
})();

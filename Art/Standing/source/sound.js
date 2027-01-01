// Every sound is made here, from noise and a few oscillators.
class Snd{
  constructor(){this.on=false;this.vol=.8}
  start(){if(this.on){this.x.resume?.().catch?.(()=>{});return}const A=window.AudioContext||window.webkitAudioContext;if(!A)return;try{const x=this.x=new A();this.on=true;const c=this.out=x.createDynamicsCompressor();c.threshold.value=-14;c.ratio.value=5;this.master=x.createGain();this.master.gain.value=this.vol;c.connect(this.master);this.master.connect(x.destination);
      this.ears=x.createBiquadFilter();this.ears.type='lowpass';this.ears.frequency.value=19000;this.ears.connect(c); // suppression and flashbangs close this down
      const n=x.sampleRate*2,b=this.noise=x.createBuffer(1,n,x.sampleRate),d=b.getChannelData(0);for(let i=0;i<n;i++)d[i]=Math.random()*2-1;
      const L=x.sampleRate*1.7|0,ir=x.createBuffer(2,L,x.sampleRate);for(let k=0;k<2;k++){const q=ir.getChannelData(k);let v=0;for(let i=0;i<L;i++){const t=i/L;v+=(Math.random()*2-1-v)*(.5-.42*t);q[i]=v*(1-t)**3.2*(i<900?i/900*.4:1)}}this.verb=x.createConvolver();this.verb.buffer=ir;const vg=x.createGain();vg.gain.value=.85;this.verb.connect(vg);vg.connect(this.ears);
      const w=x.createBufferSource();w.buffer=b;w.loop=true;const f=x.createBiquadFilter();f.type='lowpass';f.frequency.value=230;const g=x.createGain();g.gain.value=.16;w.connect(f);f.connect(g);g.connect(this.ears);w.start();const lfo=x.createOscillator(),lg=x.createGain();lfo.frequency.value=.11;lg.gain.value=.07;lfo.connect(lg);lg.connect(g.gain);lfo.start()}catch(e){this.on=false}}
  setVol(v){this.vol=v;if(this.on)this.master.gain.value=v}
  dull(k){if(this.on)this.ears.frequency.setTargetAtTime(19000*Math.exp(-3.3*k),this.x.currentTime,.05)}
  // where a sound comes from: how loud, which ear, how muffled
  put(at){const e=this.ear;if(!at||!e)return{g:1,p:0,d:0};const x=at.x-e.x,z=at.z-e.z,d=hypot(x,z,(at.y||0)-(e.y||0));return{g:1/(1+(d/13)**1.5),p:d<.8?0:clamp((x*cos(e.yaw)-z*sin(e.yaw))/d,-1,1)*.8,d}}
  bus(s,wet,dry){const x=this.x,g=x.createGain();g.gain.value=s.g;let o=g;if(x.createStereoPanner){const p=x.createStereoPanner();p.pan.value=s.p;g.connect(p);o=p}o.connect(dry||this.ears);if(wet){const w=x.createGain();w.gain.value=wet;o.connect(w);w.connect(this.verb)}return g}
  hiss(to,o){const x=this.x,t=x.currentTime+(o.at||0),s=x.createBufferSource(),f=x.createBiquadFilter(),g=x.createGain();s.buffer=this.noise;s.playbackRate.value=o.rate||1;f.type=o.type||'lowpass';f.frequency.setValueAtTime(o.f,t);if(o.f2)f.frequency.exponentialRampToValueAtTime(o.f2,t+o.len);f.Q.value=o.q||.7;g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(o.v,t+(o.rise||.001));g.gain.exponentialRampToValueAtTime(.0004,t+o.len);s.connect(f);f.connect(g);g.connect(to);s.start(t,Math.random()*1.5);s.stop(t+o.len+.02)}
  tone(to,o){const x=this.x,t=x.currentTime+(o.at||0),s=x.createOscillator(),g=x.createGain();s.type=o.type||'sine';s.frequency.setValueAtTime(o.f,t);if(o.f2)s.frequency.exponentialRampToValueAtTime(o.f2,t+o.len);g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(o.v,t+(o.rise||.002));g.gain.exponentialRampToValueAtTime(.0004,t+o.len);s.connect(g);g.connect(to);s.start(t);s.stop(t+o.len+.02)}
  gun(id,at){if(!this.on)return;const s=this.put(at),far=min(1,s.d/45),D={ar:[2600,.16,120,.8],smg:[3400,.1,170,.6],sniper:[1800,.42,75,1.15],pistol:[3000,.13,160,.65],shotgun:[1500,.34,70,1.1]}[id];if(!D){const b=this.bus(s,.1);this.tone(b,{f:190,f2:70,len:.09,v:.35,type:'triangle'});this.hiss(b,{type:'bandpass',f:1900,len:.06,v:.3});return}
    const b=this.bus(s,.35+far*.9),[f,l,t,v]=D;this.hiss(b,{f:f*(1-far*.65)*(.94+Math.random()*.12),f2:260,len:l,v:v*.95});this.hiss(b,{type:'highpass',f:3800,len:.028,v:v*.55*(1-far)});this.tone(b,{f:t*1.7,f2:t*.42,len:l*.8,v:v*.8});if(id==='sniper'||id==='shotgun')this.hiss(b,{f:420,f2:80,len:.9,v:.35});if(!at){this.hiss(b,{type:'bandpass',f:5200,q:3,len:.03,v:.09,at:.045})}}
  crack(at,k){if(!this.on)return;const s=this.put(at),b=this.bus({g:.45+.5*k,p:s.p},.12,this.out);this.hiss(b,{type:'highpass',f:2600,len:.035,v:.55});this.hiss(b,{type:'bandpass',f:4200,f2:900,q:5,len:.17,v:.42,at:.012})}
  boom(at){if(!this.on)return;const s=this.put(at),b=this.bus({g:min(1,s.g*1.6),p:s.p*.6},.7);this.hiss(b,{f:1600,f2:70,len:1.2,v:1.3});this.tone(b,{f:95,f2:26,len:.8,v:1.3});for(let i=0;i<6;i++)this.hiss(b,{type:'bandpass',f:1200+Math.random()*2600,q:4,len:.05,v:.1,at:.35+Math.random()*.7})}
  bang(at){if(!this.on)return;const b=this.bus(this.put(at),.6);this.hiss(b,{type:'highpass',f:900,len:.2,v:1.2});this.tone(b,{f:300,f2:60,len:.2,v:.8})}
  ring(k){if(!this.on)return;this.tone(this.out,{f:3650,len:1.1*k,v:.075,rise:.03});this.tone(this.out,{f:3520,len:.9*k,v:.04,rise:.03})}
  far(){if(!this.on)return;const b=this.bus({g:.5,p:Math.random()*1.6-.8},.9);for(let i=0;i<1+Math.random()*3;i++){this.hiss(b,{f:170,f2:50,len:1.4,v:.6,at:i*.35+Math.random()*.2,rise:.04})}}
  step(at,k){if(!this.on)return;const s=this.put(at),b=this.bus({g:s.g*(at?1.25:.55)*k,p:s.p});this.hiss(b,{f:520+Math.random()*250,f2:120,len:.085,v:.34});this.hiss(b,{type:'bandpass',f:2300+Math.random()*1400,q:1.4,len:.05,v:.075,at:.015})}
  slide(at){if(!this.on)return;const b=this.bus(this.put(at));this.hiss(b,{type:'bandpass',f:900,f2:420,q:.8,len:.62,v:.38,rise:.05})}
  thud(at,k=1){if(!this.on)return;const b=this.bus(this.put(at));this.tone(b,{f:110,f2:42,len:.16,v:.55*k});this.hiss(b,{f:700,f2:140,len:.13,v:.4*k})}
  cloth(at){if(!this.on)return;const b=this.bus(this.put(at));this.hiss(b,{type:'bandpass',f:1300,f2:600,q:.7,len:.18,v:.16,rise:.04})}
  punch(at){if(!this.on)return;const b=this.bus(this.put(at),.15);this.tone(b,{f:190,f2:50,len:.12,v:.8});this.hiss(b,{f:1500,f2:250,len:.09,v:.65})}
  metal(at,f=900,v=.3){if(!this.on)return;const b=this.bus(this.put(at),.2);for(const m of[1,1.51,2.37,3.1])this.tone(b,{f:f*m*(1+Math.random()*.03),len:.2/m+.05,v:v/m,type:'triangle'})}
  tick(at,f=2400,v=.2,d=0){if(!this.on)return;const b=this.bus(this.put(at));this.hiss(b,{type:'bandpass',f,q:5,len:.035,v,at:d});this.tone(b,{f:f*.32,len:.025,v:v*.5,type:'square',at:d})}
  reload(at,len){for(const[d,f]of[[.12,1500],[.42,1900],[.8,2700],[.87,2000]])this.tick(at,f,.34,d*len)}
  hit(head){if(!this.on)return;this.tone(this.out,{f:head?1500:900,f2:head?1100:640,len:.07,v:.14,type:'triangle'});this.hiss(this.out,{type:'bandpass',f:2600,q:2,len:.03,v:.16})}
  hurt(){if(!this.on)return;this.tone(this.out,{f:120,f2:48,len:.17,v:.6});this.hiss(this.out,{f:900,f2:200,len:.1,v:.4})}
  puff(at){if(!this.on)return;const b=this.bus(this.put(at));this.hiss(b,{type:'bandpass',f:2600,f2:900,q:.6,len:1.7,v:.3,rise:.03})}
  zip(at){if(!this.on)return;const b=this.bus(this.put(at));this.tone(b,{f:240,f2:90,len:.08,v:.5});this.hiss(b,{type:'bandpass',f:1400,f2:3600,q:3,len:.5,v:.2,at:.05});this.tick(at,1700,.5,.12)}
  beat(){if(!this.on)return;this.tone(this.out,{f:62,f2:40,len:.13,v:.5});this.tone(this.out,{f:56,f2:38,len:.12,v:.35,at:.17})}
  flare(){if(!this.on)return;const b=this.bus({g:.7,p:0},.6);this.hiss(b,{type:'bandpass',f:500,f2:3200,q:2,len:1.1,v:.4,rise:.05});this.tone(b,{f:150,f2:60,len:.2,v:.6,at:1.05})}
  bell(win){if(!this.on)return;const b=this.bus({g:.5,p:0},.9);for(const[m,v]of[[1,.35],[2.01,.2],[2.98,.14],[4.2,.07]])this.tone(b,{f:(win?196:131)*m,len:2.6/m+.3,v})}
}

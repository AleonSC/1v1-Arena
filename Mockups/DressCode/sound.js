'use strict';
// All sound is made here, nothing is loaded.
class Sound{
 constructor(){this.on=true}
 wake(){if(this.x){this.x.resume?.();return}const C=self.AudioContext||self.webkitAudioContext;if(!C)return;const x=this.x=new C();this.out=x.createGain();this.out.gain.value=this.on?.55:0;const c=x.createDynamicsCompressor();c.threshold.value=-16;this.out.connect(c).connect(x.destination);const n=this.nb=x.createBuffer(1,x.sampleRate,x.sampleRate),d=n.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1;
  // a short digital room
  const L=x.sampleRate*1.6|0,ir=x.createBuffer(2,L,x.sampleRate);for(let k=0;k<2;k++){const e=ir.getChannelData(k);for(let i=0;i<L;i++)e[i]=(Math.random()*2-1)*(1-i/L)**3.2}this.rv=x.createConvolver();this.rv.buffer=ir;const g=x.createGain();g.gain.value=.22;this.rv.connect(g).connect(this.out);this.beat=0;this.next=x.currentTime+.1}
 mute(m){this.on=!m;if(this.out)this.out.gain.value=m?0:.55}
 env(t,a,d,v){const g=this.x.createGain();g.gain.setValueAtTime(.0001,t);g.gain.linearRampToValueAtTime(v,t+a);g.gain.exponentialRampToValueAtTime(.0001,t+a+d);g.connect(this.out);g.connect(this.rv);return g}
 tone(type,f0,f1,d,v,t=this.x.currentTime){const o=this.x.createOscillator();o.type=type;o.frequency.setValueAtTime(f0,t);o.frequency.exponentialRampToValueAtTime(Math.max(20,f1),t+d);o.connect(this.env(t,.003,d,v));o.start(t);o.stop(t+d+.05)}
 noise(type,f0,f1,d,v,q=1,a=.004,t=this.x.currentTime){const s=this.x.createBufferSource(),f=this.x.createBiquadFilter();s.buffer=this.nb;s.loop=true;f.type=type;f.Q.value=q;f.frequency.setValueAtTime(f0,t);f.frequency.exponentialRampToValueAtTime(f1,t+a+d);s.connect(f).connect(this.env(t,a,d,v));s.start(t,Math.random()*.5);s.stop(t+a+d+.05)}
 play(e){if(!this.x||!this.on)return;const r=.94+Math.random()*.12;switch(e.k){
  case'swing':this.noise('bandpass',(e.heavy?500:900)*r,(e.heavy?1500:2400)*r,e.heavy?.16:.09,e.heavy?.32:.2,1.4,e.heavy?.06:.03);break;
  case'hit':{const b=e.big||0;this.tone('sine',(b?150:210)*r,42,b?.26:.14,b?.95:.6);this.noise('lowpass',b?2600:3400,300,b?.16:.08,b?.7:.5);this.tone('square',880*r,220,.05,.07);if(b>1)this.tone('sine',90,28,.7,.9);break}
  case'block':this.tone('triangle',320*r,120,.09,.5);this.noise('bandpass',1800,900,.06,.35,2);break;
  case'parry':for(const[f,v]of[[1320,.28],[1980,.2],[2970,.13],[4400,.08]])this.tone('sine',f*r,f*r*.995,.55,v);this.noise('highpass',5000,7000,.07,.35);this.tone('sine',240,70,.12,.5);break;
  case'avoid':this.noise('bandpass',2600*r,500,.28,.38,2.2,.03);this.tone('sine',e.late?620:480,e.late?1240:800,.22,e.late?.2:.1);if(e.late)this.tone('sine',930,1860,.4,.12);break;
  case'move':case'dodge':case'slip':this.noise('bandpass',700*r,1700,.13,.2,1.2,.03);break;
  case'break':case'crush':this.noise('highpass',2400,6500,.5,.5);for(let i=0;i<7;i++)this.tone('triangle',1400+Math.random()*3200,900+Math.random()*1500,.25,.09,this.x.currentTime+i*.028);this.tone('sine',120,34,.6,.9);break;
  case'fall':for(let i=0;i<16;i++)this.tone('square',1200-i*60+Math.random()*200,300,.04,.05,this.x.currentTime+.3+i*.05);break;
  case'rise':this.tone('sawtooth',55,220,1.1,.12);break;case'wave':this.tone('sine',160,36,.9,1);this.noise('lowpass',3000,150,.6,.5);break;
  case'focus':this.tone('sine',400,70,.7,.5);break;case'edge':this.tone('triangle',500,90,.3,.5);break}}
 // drums and a low line under the fight
 music(live,hot){if(!this.x||!this.on)return;const x=this.x,b=60/104/4;if(this.next<x.currentTime-.3)this.next=x.currentTime+.05;while(this.next<x.currentTime+.12){const i=this.beat++%32,t=this.next;this.next+=b;if(!live)continue;const T=(f,v)=>{this.tone('sine',f,f*.45,.24,v,t)};if([0,6,10,16,22,26,28].includes(i))T(105,.34);if(hot&&[3,13,19,29,31].includes(i))T(165,.2);if(i%8===4)this.noise('bandpass',1500,1100,.06,.10,1.5,.002,t);if(i%2===0)this.noise('highpass',8000,9000,.025,hot?.045:.022,1,.002,t);if([0,3,8,11,16,19,24,30].includes(i))this.tone('triangle',[55,55,65.4,55,73.4,55,49,58.3][[0,3,8,11,16,19,24,30].indexOf(i)],50,.2,.24,t)}}
}

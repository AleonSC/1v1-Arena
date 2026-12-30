// The avenue: blocks of 64 m with an 18 m side street between them, made from their number so that it never ends.
const CITY={block:64,gap:18,pitch:82,half:15};
const b64=(s,T)=>{const b=atob(s),u=new Uint8Array(b.length);for(let i=0;i<b.length;i++)u[i]=b.charCodeAt(i);return new T(u.buffer)};
class City{
  constructor(seed,style){this.seed=seed;this.style=style;this.lots={}}
  lot(n,side){const k=n+'/'+side;if(this.lots[k])return this.lots[k];const r=rnd(this.seed*131+n*977+(side>0?13:0)),S=this.style,o=[];let z=n*CITY.pitch,end=z+CITY.block;
    while(z<end-1){let w=Math.min(end-z,17+r()*15);if(end-z-w<13)w=end-z;const tall=r();o.push({z0:z,z1:z+w,h:S.low+tall*tall*(S.high-S.low),seed:r(),kind:Math.floor(r()*S.kinds),set:r(),top:Math.floor(r()*6),r:r()});z+=w}
    if(Object.keys(this.lots).length>200)this.lots={};return this.lots[k]=o}
  // where a line can hold: the front of a building near z
  hold(side,z,y){const n=Math.floor(z/CITY.pitch);let best=null;for(const m of[n,n+1,n-1])for(const l of this.lot(m,side)){const zz=clamp(z,l.z0+1,l.z1-1),d=Math.abs(zz-z)+Math.max(0,y-l.h+1)*.6;if(!best||d<best.d)best={d,z:zz,y:Math.min(y,l.h-.5)}}return best}
  build(n){const S=this.style,P=[],N=[],C=[],U=[],I=[],X=[],props=[];
    const quad=(a,b,c,d,nn,col,uv,info)=>{const i=P.length/3;for(const v of[a,b,c,d]){P.push(...v);N.push(...nn);C.push(...col);X.push(...info)}for(const v of uv)U.push(...v);I.push(i,i+1,i+2,i,i+2,i+3)};
    const box=(x0,x1,y0,y1,z0,z1,col,info,under)=>{const w=x1-x0,d=z1-z0,h=y1-y0,i=[info[0],info[1],info[2],h],t=[5,info[1],0,h];
      quad([x1,y0,z1],[x1,y0,z0],[x1,y1,z0],[x1,y1,z1],[1,0,0],col,[[0,0],[d,0],[d,h],[0,h]],i);quad([x0,y0,z0],[x0,y0,z1],[x0,y1,z1],[x0,y1,z0],[-1,0,0],col,[[0,0],[d,0],[d,h],[0,h]],i);
      quad([x0,y0,z1],[x1,y0,z1],[x1,y1,z1],[x0,y1,z1],[0,0,1],col,[[0,0],[w,0],[w,h],[0,h]],i);quad([x1,y0,z0],[x0,y0,z0],[x0,y1,z0],[x1,y1,z0],[0,0,-1],col,[[0,0],[w,0],[w,h],[0,h]],i);
      quad([x0,y1,z1],[x1,y1,z1],[x1,y1,z0],[x0,y1,z0],[0,1,0],col,[[0,0],[w,0],[w,d],[0,d]],t);if(under)quad([x0,y0,z0],[x1,y0,z0],[x1,y0,z1],[x0,y0,z1],[0,-1,0],col,[[0,0],[w,0],[w,d],[0,d]],t)};
    const Z=n*CITY.pitch,r=rnd(this.seed*17+n*331);
    quad([260,0,Z-CITY.gap],[-260,0,Z-CITY.gap],[-260,0,Z+CITY.block],[260,0,Z+CITY.block],[0,1,0],[128,128,128],[[260,Z-CITY.gap],[-260,Z-CITY.gap],[-260,Z+CITY.block],[260,Z+CITY.block]],[2,0,0,0]);
    for(const s of[1,-1]){
      for(const l of this.lot(n,s)){const f=s*CITY.half,deep=24,col=S.wall(l),tr=S.trim(l,col),inf=[1,l.seed*99,l.kind,0],bx=(a,b,y0,y1,z0,z1,c,i,u)=>box(Math.min(f+s*a,f+s*b),Math.max(f+s*a,f+s*b),y0,y1,z0,z1,c,i,u),st=[5,l.seed*99,0,0];
        let y=0;const steps=S.steps(l);steps.forEach((q,i)=>{bx(q[0],deep-q[0]*.5,y,q[1],l.z0+q[0]*.6,l.z1-q[0]*.6,col,inf);S.ledge(bx,l,q,tr,st);y=q[1]});
        S.dress({l,f,s,bx,tr,st,col,inf,r,top:steps[steps.length-1],props,quad,box});
        // roof
        const t=steps[steps.length-1],mz=(l.z0+l.z1)/2,X0=f+s*(t[0]+5);bx(t[0]+7,t[0]+12,t[1],t[1]+3.2,mz-3,mz+3,tr,st);
        if(S.roof)S.roof(props,l,X0,t[1],mz,s,r)}
      // the second and third row, for the skyline
      for(let k=0;k<3;k++){const w=20+r()*14,z=Z-6+k*27,x=42+r()*12,h=S.back[0]+r()*r()*(S.back[1]-S.back[0]),l={seed:r(),kind:Math.floor(r()*S.kinds),set:r(),z0:z,z1:z+w,h,r:r()},col=S.wall(l);const c=s*(x+w/2);box(c-w/2,c+w/2,0,h,z,z+w,col,[1,l.seed*99,l.kind,0]);if(r()<.6)box(c-w/3,c+w/3,h,h+8+r()*22,z+w*.17,z+w*.83,col,[1,l.seed*99,l.kind,0]);if(S.back2)S.back2(props,c,h,z+w/2,r)}
      for(let k=0;k<4;k++)if(S.lamp)props.push([S.lamp,s*(CITY.half-3.6),0,Z+6+k*17,s>0?Math.PI:0,1.15]);
      if(S.tree)for(let k=0;k<5;k++)props.push(['tree',s*(CITY.half-2.4),0,Z+3+k*13+r()*3,r()*6,.8+r()*.5])}
    if(S.street)S.street(props,Z,r,n);
    const g=new THREE.BufferGeometry(),at=(k,a,T,z,nn)=>g.setAttribute(k,new THREE.BufferAttribute(new T(a),z,nn));at('position',P,Float32Array,3);at('normal',N,Float32Array,3);at('col',C.flatMap((c,i)=>i%3==2?[c,0]:[c]),Uint8Array,4,true);at('uv',U,Float32Array,2);at('info',X,Float32Array,4);g.setIndex(I);g.boundingSphere=new THREE.Sphere(new THREE.Vector3(0,60,Z+30),320);
    return{g,props}}
}
const hex=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));
const propGeo=n=>{const d=PROPS_DATA[n],g=new THREE.BufferGeometry(),p=Float32Array.from(b64(d.p,Int16Array),v=>v*d.s);g.setAttribute('position',new THREE.BufferAttribute(p,3));g.setAttribute('normal',new THREE.BufferAttribute(b64(d.n,Int8Array),3,true));g.setAttribute('col',new THREE.BufferAttribute(b64(d.c,Uint8Array),4,true));g.setIndex(new THREE.BufferAttribute(b64(d.i,Uint16Array),1));return g};
const treeGeo=round=>{const G=[],r=rnd(4);const put=(g,c)=>{if(g.index)g=g.toNonIndexed();const n=g.attributes.position.count,a=new Uint8Array(n*4);for(let i=0;i<n;i++)a.set([...c,0],i*4);G.push([g,a])};
  put(new THREE.CylinderGeometry(.13,.2,3,7).translate(0,1.5,0),round?[150,96,60]:[104,74,56]);
  const blobs=round?[[0,4.6,0,2.1]]:[[0,4.6,0,1.7],[1.1,4.1,.3,1.2],[-1,4.2,-.4,1.3],[.2,4,1.1,1.2],[-.2,5.6,-.2,1.2],[.1,4.1,-1.1,1.2]];
  for(const[x,y,z,s]of blobs){const g=new THREE.IcosahedronGeometry(s,round?4:3),p=g.attributes.position;if(!round)for(let i=0;i<p.count;i++){const a=p.getX(i),b=p.getY(i),c=p.getZ(i),k=1+.09*Math.sin(a*7+x*9)*Math.sin(b*6+1)*Math.sin(c*7+z*3);p.setXYZ(i,a*k,b*k*.92,c*k)}if(!round)g.computeVertexNormals();put(g.translate(x,y,z),[86,160,72])}
  let n=0;for(const[g]of G)n+=g.attributes.position.count;const P=new Float32Array(n*3),N=new Float32Array(n*3),C=new Uint8Array(n*4);let o=0;for(const[g,a]of G){P.set(g.attributes.position.array,o*3);N.set(g.attributes.normal.array,o*3);C.set(a,o*4);o+=g.attributes.position.count}
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.BufferAttribute(P,3));g.setAttribute('normal',new THREE.BufferAttribute(N,3));g.setAttribute('col',new THREE.BufferAttribute(C,4,true));return g};

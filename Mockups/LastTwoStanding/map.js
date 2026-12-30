// The street: what is solid, and what to draw there. Everything but the tank is placed twice, turned half a circle, so both ends are equal.
const HALF={x:24,z:30};
const rng=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const solids=[],looks=[];
let M=1;
function solid(x0,y0,z0,x1,y1,z1){const s={x0:Math.min(x0*M,x1*M),x1:Math.max(x0*M,x1*M),y0,y1,z0:Math.min(z0*M,z1*M),z1:Math.max(z0*M,z1*M)};solids.push(s);return s}
function box(x0,y0,z0,x1,y1,z1,mat,col){looks.push({k:'box',...solid(x0,y0,z0,x1,y1,z1),mat,col})}
const prop=(k,x,z,o={})=>looks.push({k,x:x*M,z:z*M,turn:M<0?Math.PI:0,...o});
// A wall along an axis, from a to b. Holes are [from, to, bottom, top].
function wall(ax,at,a,b,y0,y1,holes=[],col='#c9b08c',mat='plaster',t=.36){
  const put=(u,v,p,q)=>{if(v-u<.01||q-p<.01)return;ax==='x'?box(u,p,at-t/2,v,q,at+t/2,mat,col):box(at-t/2,p,u,at+t/2,q,v,mat,col)};
  const cuts=[...new Set([a,b,...holes.flatMap(h=>[h[0],h[1]])])].filter(v=>v>=a&&v<=b).sort((p,q)=>p-q);
  let run=null;const flush=()=>{if(run){put(run[0],run[1],y0,y1);run=null}};
  for(let i=0;i+1<cuts.length;i++){const u=cuts[i],v=cuts[i+1],hs=holes.filter(h=>h[0]<=u&&h[1]>=v).sort((p,q)=>p[2]-q[2]);
    if(!hs.length){if(run)run[1]=v;else run=[u,v];continue}
    flush();let y=y0;for(const h of hs){put(u,v,y,h[2]);y=h[3]}put(u,v,y,y1)}
  flush();
  for(const h of holes)if(h[2]>y0+.1&&h[3]<=y1)looks.push({k:'frame',ax,at:at*M,a:h[0]*M,b:h[1]*M,y0:h[2],y1:h[3],t});
  looks.push({k:'jag',ax,at:at*M,a:Math.min(a*M,b*M),b:Math.max(a*M,b*M),y:y1,t,col,mat});
}
function half(){
  // two-storey ruin, on the left
  const c='#c7a27e',X0=-22,X1=-12,Z0=5,Z1=16;
  wall('z',X1,Z0,Z1,0,3,[[6.2,7.8,1,2.35],[9.2,10.8,0,2.4],[12.4,14.2,1,2.35]],c);
  wall('z',X1,Z0,9,3,5.9,[[6.2,7.8,4.25,5.5]],c);wall('z',X1,9,12,3,4.2,[],c,'brick');wall('z',X1,12,Z1,3,5.2,[[12.8,14.4,4.25,5.2]],c);
  wall('x',Z0,X0,X1,0,3,[[-20.4,-18.8,1,2.35],[-16,-14.4,0,2.4]],c);wall('x',Z0,X0,-17,3,5.9,[[-20.4,-18.8,4.25,5.5]],c);wall('x',Z0,-17,X1,3,3.9,[],c,'brick');
  wall('x',Z1,X0,X1,0,3,[[-19,-17.4,0,2.4],[-15.6,-14,1,2.35]],c);wall('x',Z1,X0,-16,3,6.4,[[-20.2,-18.6,4.25,5.5]],c);
  wall('z',X0,Z0,Z1,0,6.4,[],c,'brick');
  for(let i=0;i<8;i++)box(-21.8,0,8+i*.65,-19.9,.4*(i+1),8.65+i*.65,'concrete','#8f8a80');
  box(-19.7,3,5.2,-12.2,3.22,15.8,'concrete','#9a9184');box(-21.8,3,5.2,-19.7,3.22,7.9,'concrete','#9a9184');box(-21.8,3,13.2,-19.7,3.22,15.8,'concrete','#9a9184');
  box(-14.6,0,7.4,-13.2,.8,8.6,'wood','#7b5a3c');
  // one-storey shop, on the right; its roof is a perch
  const d='#8f9a94';
  wall('z',11,9,19,0,3,[[10.2,13.4,.95,2.35],[15.4,17,0,2.4]],d);wall('x',9,11,20,0,3,[[13,14.6,0,2.4],[16.6,18.4,1,2.35]],d);wall('x',19,11,20,0,3,[[14,15.6,1,2.35],[17,18.6,0,2.4]],d);wall('z',20,9,19,0,3,[[12.6,14.2,1,2.35]],d,'brick');
  box(10.8,3,8.8,20.2,3.2,14.2,'concrete','#8c8b84');box(10.8,3,14.2,16,3.2,19.2,'concrete','#8c8b84');wall('z',11,9,14,3.2,4.1,[],d);
  box(13,0,11.4,17,.95,12.1,'wood','#6d4c33');
  // beside the shop: a way up
  solid(20.7,0,14.6,22.1,1.25,16);prop('crate',21.4,15.3,{s:1.4,h:1.25});solid(20.7,0,16,22.1,2.1,17.4);prop('crate',21.4,16.7,{s:1.4,h:2.1});
  // the street
  solid(-8.1,0,.4,-5.6,2.6,6.5);prop('container',-6.85,3.45,{w:2.5,h:2.6,l:6.1});
  solid(-7.7,0,6.7,-6.3,1.2,8.1);prop('crate',-7,7.4,{s:1.4,h:1.2});
  solid(4.15,0,9.95,6.45,2.6,19.05);prop('bus',5.3,14.5);
  solid(-4.4,0,9,-.6,1.05,9.75);prop('sandbags',-2.5,9.375,{w:3.8});
  solid(-5.2,0,14,-3.3,.9,18.2);solid(-5.05,.9,14.9,-3.45,1.42,17.1);prop('car',-4.25,16.1);
  solid(0,0,13.6,2.6,.95,14.2);prop('barrier',1.3,13.9,{w:2.6});
  solid(-9.6,0,18.6,-9,.95,21.2);prop('barrier',-9.3,19.9,{w:2.6,side:1});
  wall('x',6.4,.8,5.4,0,2.7,[[2.2,3.8,1,2.2]],'#b9826a','brick');
  wall('x',23.6,-7,-1.6,0,2.4,[[-5.2,-3.6,1,2.05]],'#b9826a','brick');
  solid(3,0,22.6,7,1.05,23.35);prop('sandbags',5,22.975,{w:4});
  solid(11.4,0,22.6,13,1.3,24.2);prop('crate',12.2,23.4,{s:1.6,h:1.3});solid(-15,0,20.6,-13.4,1.3,22.2);prop('crate',-14.2,21.4,{s:1.6,h:1.3});
  // rubble heaps you can run over
  for(const[x,z,r]of[[-17,0,2.4],[14.5,4,1.9]]){for(let i=0;i<3;i++){const q=r-i*.7;solid(x-q,0,z-q*.8,x+q,.4*(i+1),z+q*.8)}prop('heap',x,z,{r})}
  prop('hedgehog',-1.6,20.6);solid(-2.2,0,20,-1,1.1,21.2);prop('hedgehog',9,3.4);solid(8.4,0,2.8,9.6,1.1,4);
  prop('lamp',9.2,21);prop('lamp',-10.6,11.5,{down:1});
for(const[x,z,k,q,a]of[[-10.4,3.4,'trash',1,.4],[10,16.6,'trash',.9,2],[2.9,26.6,'tyres',1,1],[-11.2,24.4,'barrel',1,0],[-10.5,24.9,'barrel',1,1],[7.4,20.4,'barrel',1,0],[-19.4,19,'rubble',.8,1],[9.9,8.2,'bits',1.2,0],[-1,6.9,'bits',1.3,2],[-11.2,8.3,'bits',1.5,1],[2,18,'bits',1.1,4],[19,24,'rubble',.9,3],[-6.6,20,'bits',1.4,2.4],[17.6,6.2,'bits',1.6,.4],[-22.6,24,'tree',1,0],[22.6,8,'tree',.9,2]])prop('thing',x,z,{m:k,s:q,a});
  for(const[x,z,w,d,h]of[[-11.2,24.4,.6,.6,.88],[-10.5,24.9,.6,.6,.88],[7.4,20.4,.6,.6,.88],[-22.6,24,.4,.4,3],[22.6,8,.4,.4,3],[-19.4,19,1.8,1.8,.8],[19,24,2,2,.8]])solid(x-w/2,0,z-d/2,x+w/2,h,z+d/2);
  prop('wire',-19,26.6);prop('wire',16.5,27.6);
  prop('fire',-4.2,17.4,{y:.9});prop('fire',5.4,11,{y:2.6});
}
for(M of[1,-1])half();M=1;
solid(-1.8,0,-3.4,1.8,1.35,3.4);solid(-1.25,1.35,-1.4,1.25,2.15,1.5);prop('tank',0,0);
for(const s of[1,-1]){solids.push({x0:Math.min(s*24,s*26),x1:Math.max(s*24,s*26),y0:0,y1:12,z0:-32,z1:32,edge:1},{x0:-26,x1:26,y0:0,y1:12,z0:Math.min(s*30,s*32),z1:Math.max(s*30,s*32),edge:1})}
const SPAWN=[[[-2,27.4],[9,27.4],[-12,27.4]],[[2,-27.4],[-9,-27.4],[12,-27.4]]];

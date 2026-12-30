// A soldier's body: every joint is worked out from what the player is doing, then the bones follow.
const V3=(x=0,y=0,z=0)=>new THREE.Vector3(x,y,z),UP=V3(0,1,0),ID=new THREE.Quaternion(),qx=a=>new THREE.Quaternion().setFromAxisAngle(V3(1,0,0),a),euler=(x,y,z)=>new THREE.Quaternion().setFromEuler(new THREE.Euler(x,y,z,'YXZ')),lean=v=>new THREE.Quaternion().setFromUnitVectors(UP,v.clone().normalize());
const mix=(a,b,t)=>a+(b-a)*t,ease=t=>t*t*(3-2*t);
const HOLD={ar:{fore:[-.02,-.035,-.3],at:[.1,-.13,-.27],scale:1},sniper:{fore:[-.02,-.05,-.36],at:[.1,-.12,-.22],scale:1},smg:{fore:[-.02,-.06,-.2],at:[.08,-.12,-.36],scale:1},pistol:{fore:[-.045,-.06,.055],at:[.02,-.07,-.47],scale:1,small:1},shotgun:{fore:[-.02,-.05,-.22],at:[.05,-.14,-.4],scale:1},crossbow:{fore:[-.02,.03,-.16],at:[.08,-.2,-.36],scale:1},hookgun:{fore:[0,0,0],at:[0,0,0],scale:1}};
function limb(a,b,hinge){const y=b.clone().sub(a).normalize(),z=hinge.clone().cross(y).normalize(),x=y.clone().cross(z);return new THREE.Matrix4().makeBasis(x,y,z).setPosition(a)}
function reach(a,goal,l1,l2,pole){const d=goal.clone().sub(a),L=clamp(d.length(),abs(l1-l2)+.02,l1+l2-.004);d.normalize();const p=pole.clone().addScaledVector(d,-pole.dot(d));if(p.lengthSq()<1e-5)p.set(d.y,-d.x,.01);p.normalize();const x=(l1*l1-l2*l2+L*L)/(2*L),h=Math.sqrt(max(0,l1*l1-x*x));return{mid:a.clone().addScaledVector(d,x).addScaledVector(p,h),end:a.clone().addScaledVector(d,L),hinge:p.clone().cross(d)}}

class Soldier{
  constructor(art,look){
    this.root=new THREE.Group();const g=art.geo(look),J=art.joints,j=(n,s)=>V3(-J[n][0]*s,J[n][1],J[n][2]);
    this.mat=art.soldierMat(look);this.mesh=new THREE.SkinnedMesh(g.all,this.mat);this.mesh.frustumCulled=false;this.mesh.castShadow=true;this.mesh.receiveShadow=true;
    this.bones=[...Array(15)].map(()=>{const b=new THREE.Bone();b.matrixAutoUpdate=false;this.mesh.add(b);return b});this.mesh.bind(new THREE.Skeleton(this.bones,this.bones.map(()=>new THREE.Matrix4())),new THREE.Matrix4());this.root.add(this.mesh);
    this.L={};for(const s of[-1,1]){const arm=['LU','LF','LH'].map(n=>j(n,s)),leg=['LT','LS','LB'].map(n=>j(n,s)),h=(a)=>{const d=a[2].clone().sub(a[0]),m=a[0].clone().addScaledVector(d,.5),p=a[1].clone().sub(m);return p.cross(d)};
      const hg=h(arm),lg=h(leg);this.L[s]={sh:arm[0],hip:leg[0],a1:arm[1].distanceTo(arm[0]),a2:arm[2].distanceTo(arm[1]),l1:leg[1].distanceTo(leg[0]),l2:leg[2].distanceTo(leg[1]),inv:[limb(arm[0],arm[1],hg).invert(),limb(arm[1],arm[2],hg).invert(),limb(leg[0],leg[1],lg).invert(),limb(leg[1],leg[2],lg).invert()],shin:leg[1].clone().sub(leg[2]).normalize(),foot:leg[2]}}
    this.guns={};this.slung=new THREE.Group();this.root.add(this.slung);
    this.shield=art.mesh('shield');this.shield.visible=false;this.root.add(this.shield);this.launcher=art.mesh('hookgun');this.launcher.visible=false;this.root.add(this.launcher);this.nade=null;this.art=art;
    this.off={};this.shown={};this.key='';this.k=0;this.aimW=1;this.portW=0;this.fired=0;this.hurt=0;this.muzzle=V3();this.left=V3();this.cough=0}
  gun(id){if(!this.guns[id]){const m=this.guns[id]=this.art.mesh(id);this.root.add(m);m.userData.tip=V3(0,id==='ar'?.1:id==='crossbow'?.1:.02,this.art.models[id].lo[2]-.02);const H=HOLD[id];if(H&&!H.small&&!H.set){H.set=1;const r=this.art.raw(id);let lo=9;for(let i=0;i<r.n;i++)if(abs(r.P[3*i+2]-H.fore[2])<.045&&abs(r.P[3*i])<.05)lo=min(lo,r.P[3*i+1]);if(lo<9)H.fore[1]=lo-.012}}return this.guns[id]}
  // the shown value starts where the last pose left off, and settles on the new one
  soft(n,v){const o=this.off[n];if(o&&this.k>.002)v=v.clone().addScaledVector(o,this.k);this.shown[n]=v.clone();return v}
  pose(p,dt,clock,calm){
    const yaw=p.yaw,cy=cos(yaw),sy=sin(yaw),loc=(x,z)=>[x*cy-z*sy,x*sy+z*cy];this.root.position.set(p.x,p.y-(this.liftY||0),p.z);this.root.rotation.y=yaw;
    const a=p.act,kind=p.dead?'dead':a?a.k:p.ground?'on':'air',id=p.guns[p.slot].id,punchy=id==='fists'||p.punch,key=kind+(p.punch?'!':'')+(p.shield?'s':'')+(p.load>0?'r':'')+(p.ready>=0?'t':'')+(p.busy>0?'b':'')+id;
    if(key!==this.key){this.key=key;for(const n in this.shown)this.off[n]=null;this.last=this.shown;this.shown={};this.k=1;this.fresh=true;this.t0=0}
    this.k*=Math.exp(-dt*(kind==='dead'?7:15));this.t0+=dt;const soft=(n,v)=>{if(this.fresh)this.off[n]=this.last?.[n]?this.last[n].clone().sub(v):null;return this.soft(n,v)};
    const sp=hypot(p.vx,p.vz),[lx,lz]=loc(p.vx,p.vz),dx=sp>.1?lx/sp:0,dz=sp>.1?lz/sp:-1,m=min(1,sp/2.6),ph=p.step*PI,pitch=p.pitch,cr=clamp((1.8-p.h)/.6,0,1),[ax,az]=a?loc(a.dx,a.dz):[0,-1],breathe=sin(clock*1.9+p.i)*.5+.5;
    this.fired=max(0,this.fired-dt);const want=p.aim||this.fired>0||p.ready>=0,fast=p.fast&&!want&&!p.load;this.aimW+=((want||p.slot===1?1:0)-this.aimW)*min(1,dt*14);this.portW+=((fast?1:0)-this.portW)*min(1,dt*11);
    let pel=V3(0,.955,0),U=V3(0,1,-.09),F={},lift={},wF=.3,twist=-.42;
    // legs and trunk
    const A=.15+sp*.047;for(const s of[-1,1]){const f=ph+(s>0?PI:0),c=cos(f)*A,up=max(0,-sin(f));F[s]=V3(mix(s*.15,s*.085+dx*c,m),.1+up*(.07+sp*.03)*m,mix(s<0?-.15:.16,dz*c,m))}
    pel.y+=-.32*cr-.035*m+abs(sin(ph))*.045*m-.01*breathe*(1-m)-(p.aim?.03:0);pel.z=.03*cr;const ln=.03+sp*(p.fast?.03:.016);U.x+=dx*ln;U.z+=dz*ln-.16*cr-(p.aim?.06:0);
    if(kind==='air'){const v=clamp(p.vy/7,-1,1);F[-1]=V3(-.12+dx*.1,.38+v*.08,dz*.24-.05);F[1]=V3(.12-dx*.08,.24-v*.08,.26-dz*.05);pel.y=.98;U.x=dx*.12;U.z=-.16;wF=.7}
    if(kind==='slide'){const u=min(1,a.t*9);pel.set(-ax*.08,.27,-az*.08);U.set(-ax*.62,.8,-az*.62);const r=[-az,ax];for(const s of[-1,1]){const b=s>0?.38:.8;F[s]=V3(ax*b+s*.13*abs(az)+r[0]*0,s>0?.12:.16,az*b+s*.13*abs(ax))}wF=.9;twist=-.2}
    if(kind==='dive'||kind==='prone'){const g=kind==='prone',y=g?.21:.42;pel.set(-ax*.1,y,-az*.1);U.set(ax,g?.16:.24+p.vy*.03,az);for(const s of[-1,1])F[s]=V3(-ax*.88+s*.12*abs(az),y-.03+(g?0:.1*s),-az*.88+s*.12*abs(ax));if(g&&a.t>.3){const u=ease((a.t-.3)/.12);pel.y=mix(y,.55,u);U.lerp(V3(0,1,-.3),u*.7);F[1].lerp(V3(.14,.1,.1),u)}wF=1;twist=0}
    if(kind==='vault'||kind==='mantle'){const u=min(1,a.t/a.len),w=sin(u*PI);if(kind==='vault'){pel.set(.1*w,.86-.1*w,0);U.set(ax*.35-.35*w,1,az*.45);F[-1]=V3(-.2,.42*w+.2,az*.34);F[1]=V3(.34,.5*w+.14,az*.1+.08)}else{pel.set(0,.8,-az*.1);U.set(ax*.35*u,1,az*(.1+.5*u));F[-1]=V3(-.12,.2+.35*u,az*.22);F[1]=V3(.12,.12+.1*u,-az*.1)}wF=.4;twist=0}
    if(kind==='climb'){const c=p.step*PI*1.1;pel.set(ax*.02,.93,az*.02);U.set(ax*.1,1,az*.1);for(const s of[-1,1]){const w=.5+.5*sin(c+(s>0?PI:0));F[s]=V3(s*.13+ax*.24,.12+w*.42,az*.24)}wF=.2;twist=0}
    if(kind==='hook'){pel.set(0,.95,0);U.set(ax*.45,1,az*.55);F[-1]=V3(-.1-ax*.3,.16,-az*.34);F[1]=V3(.12-ax*.15,.3,-az*.12);wF=.8;twist=.15}
    if(kind==='dead'){const f=p.fall||{x:0,z:1},[fx,fz]=loc(f.x,f.z),n=hypot(fx,fz)||1,u=min(1,p.deadT/.5),e=u*u;pel.set(fx/n*.25*e,mix(.8,.17,e),fz/n*.25*e);U.set(fx/n*e*1.4,max(.02,1-e),fz/n*e*1.4);for(const s of[-1,1])F[s]=V3(s*.17-fx/n*(.55-.2*(s>0))*e,.1+.03*e,-fz/n*(.55-.2*(s>0))*e);wF=.8;twist=.2}
    if(p.punch&&kind==='on'){U.z-=.12;twist=p.punch.n===2?.5*sin(min(1,p.punch.t/.2)*PI):-.7*sin(min(1,p.punch.t/.2)*PI)}else if(punchy&&kind==='on')twist=-.25;if(p.shield)twist=.25;
    this.hurt=max(0,this.hurt-dt*4);U.z+=this.hurt*.18;
    pel=soft('pel',pel);U=soft('U',U.normalize());F[-1]=soft('f0',F[-1]);F[1]=soft('f1',F[1]);const tw=soft('tw',V3(twist)).x;
    const Q=lean(U).multiply(new THREE.Quaternion().setFromAxisAngle(UP,tw));if(kind!=='dead')Q.multiply(qx(clamp(pitch,-.9,.9)*.42));const Qh=ID.clone().slerp(lean(U),.55),chest=pel.clone().add(V3(0,.105,0).applyQuaternion(Qh)),at=(v)=>v.clone().sub(V3(0,1.1,0)).applyQuaternion(Q).add(chest),
      B=(i,q,pos,bind)=>this.bones[i].matrix.compose(pos.clone().sub(bind.clone().applyQuaternion(q)),q,V3(1,1,1));
    B(0,Qh,pel,V3(0,.96,0));B(1,Q,chest,V3(0,1.1,0));
    const Qa=qx(kind==='dead'?0:pitch),neck=at(V3(0,1.515,.005)),face=ID.clone().slerp(Qa,.85);if(kind==='dead')face.copy(lean(U));else face.slerp(lean(U),kind==='dive'||kind==='slide'?.25:.15);B(2,face,neck,V3(0,1.56,0));
    // hands and what is in them
    const mid=at(V3(0,1.45,0)),H=HOLD[id],shR=at(this.L[1].sh),shL=at(this.L[-1].sh);let gp=null,gq=null,R=null,Lh=null,roll=0;const kick=p.kick||0;
    if(H){const aim=V3(...H.at).applyQuaternion(Qa).add(mid).add(V3(0,p.aim?.05:0,0)),low=V3(.13,-.27,-.27).add(mid),port=V3(.05,-.3,-.25).add(mid);const w=this.aimW,q=this.portW;gp=low.lerp(aim,w).lerp(port,q*(H.small?.6:1));gq=euler(mix(pitch*.5-.16,pitch,w),mix(.12,0,w),0).slerp(euler(.45,1.0,.15),q*(H.small?.35:1));
      const big=id==='sniper'||id==='shotgun'?1.8:1;gp.add(V3(0,.01*kick,.055*kick*big).applyQuaternion(Qa));gq.multiply(qx(.06*kick*big));if(p.load>0)gq.multiply(euler(.28,0,-.45*sin(min(1,this.t0*4)*PI/2)));if(p.swap>0)gp.y-=p.swap*1.1;
      R=V3(.028,-.05,.082).applyQuaternion(gq).add(gp);Lh=V3(...H.fore).add(V3(-.015,H.small?-.03:-.012,.085)).applyQuaternion(gq).add(gp);if(p.load>0){const u=(sin(this.t0*7)+1)/2;Lh.lerp(at(V3(-.1,1.12,-.26)),u*.85)}roll=H.small?-.5:-1.35}
    if(punchy){const g=s=>V3(s*.15,.06-(p.fast?.22:0),-.3).applyQuaternion(Qa).add(mid);const sw=p.fast?sin(ph)*.18:0;Lh=g(-1);R=g(1);Lh.z+=sw;R.z-=sw;if(p.slot===2&&p.aim){Lh.add(V3(.07,.14,.04));R.add(V3(-.07,.14,.04))}
      if(p.punch){const u=p.punch.t,e=u<.11?ease(u/.11):max(0,1-(u-.11)/.2),t=V3(0,p.punch.n===3?.18:.08,-.66).applyQuaternion(Qa).add(mid);(p.punch.n===2?Lh:R).lerp(t,e)}if(p.slot<2){gp=null}}
    let elbow=V3(0,-1,.35),elbowR=V3(.5,-1,.25),elbowL=V3(-.5,-1,.2);
    if(p.shield&&kind!=='dead'){Lh=V3(-.1,-.1,-.36).applyQuaternion(ID.clone().slerp(Qa,.6)).add(mid);if(H){gp=V3(.2,-.05,-.42).applyQuaternion(Qa).add(mid);gq=Qa.clone();R=V3(.005,-.045,.07).applyQuaternion(gq).add(gp)}}
    if(p.ready>=0||p.busy>.02&&p.threw!==undefined&&kind!=='dead'&&!p.shield&&p.ready<0&&this.lobbed>0){const u=p.ready>=0?0:1-p.busy/.34;Lh=V3(-.24,mix(.24,.02,u),mix(.12,-.5,min(1,u*2.2))).applyQuaternion(Qa).add(mid);elbowL=V3(-1,-.1,.4)}
    if(this.lobbed>0)this.lobbed-=dt;
    if(kind==='climb'){const c=p.step*PI*1.1;for(const s of[-1,1]){const w=.5+.5*sin(c+(s>0?0:PI)),h=V3(s*.17+ax*.36,1.42+w*.42,az*.36);s<0?Lh=h:R=h}gp=null}
    if(kind==='mantle'){const u=min(1,a.t/a.len),y=mix(1.75,.75,ease(min(1,u*1.4)));Lh=V3(-.2+ax*.36,y,az*.38);R=V3(.2+ax*.36,y,az*.38);gp=null}
    if(kind==='vault'){Lh=V3(-.36+ax*.12,.66,az*.18);elbowL=V3(-1,0,.4)}
    if(kind==='hook'){const t=V3(a.to.x-p.x,a.to.y-p.y,a.to.z-p.z),[hx,hz]=loc(t.x,t.z);Lh=shL.clone().add(V3(hx,t.y-1.4,hz).normalize().multiplyScalar(.52))}
    if(kind==='dead'){Lh=at(V3(-.52,1.3,-.05));R=at(V3(.5,1.62,-.08));Lh.y=max(.06,Lh.y);R.y=max(.06,R.y);gp=null}
    if(kind==='dive'&&!H){R.add(V3(0,0,-.2))}
    if(punchy||p.shield||p.ready>=0||this.lobbed>0||/climb|mantle|vault|hook|dead/.test(kind))roll=0;
    Lh=soft('l',Lh);R=soft('r',R);
    for(const n in this.guns)this.guns[n].visible=false;const inHand=gp&&H&&kind!=='mantle';if(H&&kind!=='dead'){const g=this.gun(id);g.visible=!!inHand;if(inHand){gp=soft('g',gp);if(this.fresh)this.gq0=this.gqS?this.gqS.clone():null;if(this.gq0)gq.slerp(this.gq0,this.k);this.gqS=gq.clone();g.position.copy(gp);g.quaternion.copy(gq)}}
    if(p.guns[0].id&&(p.slot!==0||!inHand)){const g=this.gun(p.guns[0].id);if(kind!=='dead'||p.slot!==0){g.visible=true;g.position.copy(at(V3(.1,1.2,.235)));g.quaternion.copy(Q).multiply(euler(1.4,PI,0));g.quaternion.premultiply(Q.clone().multiply(new THREE.Quaternion().setFromAxisAngle(V3(0,0,1),-.55)).multiply(Q.clone().invert()))}}
    if(kind==='dead'&&p.slot<2){const g=this.gun(id);g.visible=true;const u=min(1,p.deadT/.4);g.position.set(.45,mix(1,.05,u*u),-.35);g.quaternion.copy(euler(0,.8,1.5*u))}
    // joints to bones
    const arm=(s,goal,pole)=>{const l=this.L[s],sh=s>0?shR:shL,k=reach(sh,goal,l.a1,l.a2,pole),i=s>0?6:3;this.bones[i].matrix.multiplyMatrices(limb(sh,k.mid,k.hinge),l.inv[0]);this.bones[i+1].matrix.multiplyMatrices(limb(k.mid,k.end,k.hinge),l.inv[1]);const w=s<0?roll:0;if(w){const a=k.end.clone().sub(k.mid).normalize();this.bones[i+2].matrix.multiplyMatrices(limb(k.mid,k.end,k.hinge.clone().applyAxisAngle(a,w)),l.inv[1])}else this.bones[i+2].matrix.copy(this.bones[i+1].matrix);return k.end};
    const hl=arm(-1,Lh,elbowL);arm(1,R,elbowR);
    const front=V3(0,0,-1).applyQuaternion(Qh);for(const s of[-1,1]){const l=this.L[s],hip=l.hip.clone().sub(V3(0,.96,0)).applyQuaternion(Qh).add(pel),pole=front.clone().add(V3(s*.18,kind==='slide'?1.4:0,0)),k=reach(hip,F[s],l.l1,l.l2,pole),i=s>0?12:9;
      this.bones[i].matrix.multiplyMatrices(limb(hip,k.mid,k.hinge),l.inv[2]);this.bones[i+1].matrix.multiplyMatrices(limb(k.mid,k.end,k.hinge),l.inv[3]);const q=ID.clone().slerp(new THREE.Quaternion().setFromUnitVectors(l.shin,k.mid.clone().sub(k.end).normalize()),wF);this.bones[i+2].matrix.compose(k.end.clone().sub(l.foot.clone().applyQuaternion(q)),q,V3(1,1,1))}
    this.shield.visible=!!p.shield;if(p.shield){this.shield.position.copy(hl).add(V3(.04,.02,-.16).applyQuaternion(Qa));this.shield.quaternion.copy(ID.clone().slerp(Qa,.7))}
    this.launcher.visible=kind==='hook';if(kind==='hook'){this.launcher.position.copy(hl);const t=V3(a.to.x-p.x,a.to.y-p.y,a.to.z-p.z),[hx,hz]=loc(t.x,t.z),d=V3(hx,t.y-1.4,hz).normalize();this.launcher.quaternion.setFromUnitVectors(V3(0,0,-1),d)}
    const nk=p.ready>=0?p.gad[p.ready].id:null;if(this.nade&&this.nade.userData.id!==nk){this.root.remove(this.nade);this.nade=null}if(nk&&!this.nade){this.nade=this.art.mesh(nk);this.nade.userData.id=nk;this.root.add(this.nade)}if(this.nade)this.nade.position.copy(hl).add(V3(0,.06,-.05));
    this.root.updateMatrixWorld(true);this.left.copy(hl).applyMatrix4(this.root.matrixWorld);const g=this.guns[id];if(inHand&&g)this.muzzle.copy(g.userData.tip).applyMatrix4(g.matrixWorld);else this.muzzle.set(p.x,p.y+1.3,p.z);this.fresh=false}
  show(v){this.root.visible=v}
}

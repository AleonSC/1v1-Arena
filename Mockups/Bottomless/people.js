// The two players, modelled anew for each look. 0 is blue (you), 1 is red (your rival).
// All stand on the same joints, so one set of moves drives them. Built facing away from you: their face is at -z, their back at +z.
const PEOPLE={
opart:{names:['Hypno','Checker'],trail:[.17,4.6]},
glass:{names:['Azure angel','Ruby angel'],trail:[.10,5.2]},
throat:{names:['Blue raspberry','Cherry'],trail:[.13,3.2]},
rabbit:{names:['Alice','White Rabbit'],trail:[.15,4.2]},
shaft:{names:['Diver','Welder'],trail:[.045,6]}};

function person(view,key,i){
  const T=THREE,V=(x,y)=>new T.Vector2(x,y),mats=[],PI=Math.PI;
  const root=new T.Group(),body=new T.Group(),head=new T.Group(),J={},extra=[];root.add(body);body.add(head);
  // m(colour, how): how = {mode, pat, col2, k, emit}. See solidMat in view.js
  const m=(c,o={})=>{const x=view.solidMat(c,o);mats.push(x);return x};
  const ink=view.inkMat();let line=0;
  const add=(par,geo,mat,p=[0,0,0],r,s)=>{if(mat.defines.GLASS!==undefined)geo=facets(geo);const o=new T.Mesh(geo,mat);o.position.set(...p);if(r)o.rotation.set(...r);if(s)o.scale.set(...s);par.add(o);
    if(line&&mat.side!==T.DoubleSide){let hg=geo;if(geo.attributes.bary){hg=geo.clone();const P=hg.attributes.position,v=new T.Vector3();for(let q=0;q<P.count;q++){v.fromBufferAttribute(P,q).normalize();hg.attributes.normal.setXYZ(q,v.x,v.y,v.z)}}const h=new T.Mesh(hg,ink);h.position.copy(o.position);h.rotation.copy(o.rotation);h.scale.copy(o.scale);par.add(h)}return o};
  const facets=g=>{g=g.index?g.toNonIndexed():g;const P=g.attributes.position,n=P.count,b=new Float32Array(n*3),c=new Float32Array(n*3);for(let k=0;k<n;k+=3)for(let j=0;j<3;j++){b[(k+j)*3+j]=1;for(let a=0;a<3;a++)c[(k+j)*3+a]=(P.array[k*3+a]+P.array[k*3+3+a]+P.array[k*3+6+a])/3}
    g.setAttribute('bary',new T.BufferAttribute(b,3));g.setAttribute('cen',new T.BufferAttribute(c,3));g.computeVertexNormals();return g};
  const S=(r,a=30,b=22)=>new T.SphereGeometry(r,a,b),cap=(r,l)=>new T.CapsuleGeometry(r,l,8,18),cyl=(a,b,h,n=20,open=false)=>new T.CylinderGeometry(a,b,h,n,1,open),tor=(r,t,n=28)=>new T.TorusGeometry(r,t,10,n),lat=(ps,n=36)=>new T.LatheGeometry(ps.map(p=>V(...p)),n);
  // joints: shoulder, elbow, hip, knee. l = how long the upper part is
  const frame=(sh,hip,la,ll)=>{for(const s of[-1,1]){const g=(par,x,y,z=0)=>{const j=new T.Group();j.position.set(x,y,z);par.add(j);return j};
    const ua=g(body,s*sh[0],sh[1]),fa=g(ua,0,la),ul=g(body,s*hip[0],hip[1]),lo=g(ul,0,ll);J[s<0?'l':'r']={ua,fa,ul,ll:lo,s}}return[J.l,J.r]};
  const BLUE=[.03,.17,.92],RED=[.88,.035,.03],own=i?RED:BLUE,W=[.9,.9,.88],K=[.012,.012,.016];
  let trail=own,trailOpt={rim:0};

  if(key==='opart'){ // shop-window dummies, wrapped in a pattern of their own
    line=1;const pt=i?{pat:3,k:2.6}:{pat:2,k:3.4},suit=m(own,{mode:1,col2:W,...pt}),limbs=m(own,{mode:1,col2:W,pat:i?3:2,k:i?2.9:4.2}),face=m(own,{mode:1,col2:W,pat:i?4:1,k:i?3:5.2}),plain=m(own,{mode:1}),white=m(W,{mode:1});
    add(body,lat([[0,-.98],[.2,-.95],[.36,-.78],[.36,-.6],[.25,-.28],[.27,-.08],[.42,.22],[.44,.4],[.3,.56],[.12,.62],[.1,.8],[0,.82]]),suit,[0,0,0],null,[1.08,1,.78]);
    head.position.set(0,1.14,0);add(head,S(.44,40,30),face,[0,.05,0],null,[.88,1.14,.98]);
    for(const j of frame([.45,.38],[.21,-.8],.62,.8)){
      add(j.ua,S(.15),plain);add(j.ua,cyl(.095,.125,.6),limbs,[0,.31,0]);add(j.fa,S(.115),white);add(j.fa,cyl(.07,.10,.56),limbs,[0,.3,0]);add(j.fa,cap(.095,.18),plain,[0,.7,0],null,[1,1,.6]);
      add(j.ul,S(.19),plain);add(j.ul,cyl(.125,.18,.76),limbs,[0,.4,0]);add(j.ll,S(.14),white);add(j.ll,cyl(.075,.125,.76),limbs,[0,.4,0]);add(j.ll,cap(.105,.3),plain,[0,.86,-.1],[PI/2-.5,0,0])}
    trailOpt={mode:1,col2:W,pat:5,k:2.2};root.scale.setScalar(1.0)}

  else if(key==='glass'){ // angels, cut from the windows
    line=1;    const g=(c,k=1)=>m(c,{mode:2,k}),robe=g(own.map((c,n)=>c*.9+(i?[0,.02,.01]:[0,.03,0])[n])),robe2=g(i?[.95,.28,.03]:[.03,.45,.75]),skin=g([.95,.60,.34]),hair=g(i?[.40,.07,.02]:[.95,.62,.08]),gold=m([.95,.62,.16],{k:1}),pale=g(i?[1,.72,.35]:[.55,.85,1]);
    add(body,cyl(.25,.40,.95,7),robe,[0,.02,0],null,[1.1,1,.85]);add(body,cyl(.40,.78,1.0,9,true),robe,[0,-.92,0],null,[1,1,.9]).material.side=T.DoubleSide;add(body,cyl(.79,.84,.16,9,true),gold,[0,-1.45,0],null,[1,1,.9]);add(body,tor(.40,.05,9),gold,[0,-.43,0],[PI/2,0,0],[1,.86,1]);add(body,new T.OctahedronGeometry(.16),robe2,[0,.18,-.33],null,[1,1.5,.6]);
    head.position.set(0,.98,-.02);add(head,new T.IcosahedronGeometry(.42,1),skin,[0,0,-.03],null,[.95,1.05,.95]);add(head,new T.IcosahedronGeometry(.48,1),hair,[0,.07,.08],null,[1,1,.95]);
    for(const s of[-1,1]){add(head,new T.OctahedronGeometry(.055),m(K),[s*.15,.02,-.44],null,[1,1.5,.5]);if(!i)add(head,new T.OctahedronGeometry(.2),hair,[s*.36,-.3,.12],[0,0,s*.3],[.8,1.9,.8])}
    // halo: a small rose window
    const halo=new T.Group();halo.position.set(0,.12,.34);head.add(halo);add(halo,tor(.78,.045,32),gold);add(halo,tor(.5,.025,32),gold);for(let a=0;a<12;a++){const q=a/12*PI*2;add(halo,new T.OctahedronGeometry(.13),a%2?robe2:pale,[Math.cos(q)*.64,Math.sin(q)*.64,0],[0,0,q],[.9,1.05,.25])}
    for(const j of frame([.36,.34],[.2,-.95],.48,.5)){add(j.ua,cyl(.20,.15,.55,6),robe,[0,.22,0]);add(j.fa,cyl(.30,.15,.5,7,true),robe,[0,.2,0]).material.side=T.DoubleSide;add(j.fa,cyl(.305,.30,.07,7),gold,[0,.46,0]);add(j.fa,cyl(.08,.09,.3,6),skin,[0,.55,0]);add(j.fa,new T.IcosahedronGeometry(.13,0),skin,[0,.74,0]);
      add(j.ul,cyl(.10,.13,.55,6),skin,[0,.28,0]);add(j.ll,cyl(.075,.10,.5,6),skin,[0,.24,0]);add(j.ll,new T.IcosahedronGeometry(.14,0),skin,[0,.55,-.07],null,[.8,.8,1.6]);
      // wings, swept back
      const w=new T.Group();w.position.set(j.s*.2,.32,.34);body.add(w);extra.push({o:w,s:j.s});
      for(let f=0;f<7;f++){const p=new T.Group();p.rotation.z=-j.s*(.25+f*.27);p.position.z=f*.03;w.add(p);const L=1.75-Math.abs(f-2)*.17;add(p,new T.OctahedronGeometry(.5),[pale,robe2,robe][Math.min(2,f>>1)],[0,.35+L*.42,0],null,[.36,L,.10]);if(f<5)add(p,new T.OctahedronGeometry(.5),[robe2,robe,pale][f%3],[0,.38,.07],null,[.36,.72,.12])}
      add(w,new T.OctahedronGeometry(.2),gold,[0,.05,.08],null,[1,1,.5])}
    trail=i?[1,.45,.10]:[.25,.65,1];trailOpt={rim:0,emit:.6};root.scale.setScalar(1.05)}

  else if(key==='throat'){ // gummy bears: what else would you swallow whole
    const g=m(i?[.86,.025,.045]:[.02,.20,.92],{mode:3}),k=m(K);
    add(body,S(.64,40,30),g,[0,-.2,0],null,[1,1.16,.88]);add(body,S(.44,36,26),g,[0,-.22,-.24],null,[1,1.12,.95]);add(body,S(.17),g,[0,-.62,.55]);
    head.position.set(0,.74,-.02);add(head,S(.55,40,30),g,[0,.06,0],null,[1.06,.95,.95]);add(head,S(.27),g,[0,-.08,-.44],null,[1.15,.85,.9]);add(head,S(.085),k,[0,.03,-.69],null,[1.3,.8,.7]);
    for(const s of[-1,1]){add(head,S(.225),g,[s*.42,.46,.02],null,[1,1,.65]);add(head,S(.13),g,[s*.42,.46,-.12],null,[1,1,.6]);add(head,S(.07),k,[s*.21,.14,-.49],null,[1,1.2,.6]);add(head,S(.022),m(W,{emit:1}),[s*.21-.02,.18,-.535])}
    for(const j of frame([.46,.18],[.34,-.72],.30,.32)){add(j.ua,cap(.215,.34),g,[0,.2,0]);add(j.fa,S(.235),g,[0,.16,0]);add(j.ul,cap(.265,.26),g,[0,.18,0]);add(j.ll,S(.30),g,[0,.12,-.05],null,[1,.95,1.15]);add(j.ll,S(.17),g,[0,.32,-.08],null,[1,.6,1])}
    trail=i?[1,.55,.6]:[.45,.75,1];trailOpt={rim:0,pat:5,k:1.6,col2:W};root.scale.setScalar(1.18)}

  else if(key==='rabbit'&&!i){ // the girl in the blue dress
    line=1;const dress=m([.09,.30,.78]),ds=m([.09,.30,.78]),white=m([.93,.90,.84]),ws=m([.93,.90,.84]),skin=m([.95,.62,.45]),hair=m([.92,.58,.13]),black=m(K),sock=m([.92,.90,.85],{pat:2,k:5,col2:[.05,.10,.30]}),blush=m([.92,.36,.30]);ds.side=ws.side=T.DoubleSide;
    add(body,cap(.29,.34),dress,[0,.08,0],null,[1.1,1,.85]);add(body,lat([[.27,-.2],[.42,-.34],[.70,-.62],[.92,-.98],[.95,-1.04],[.90,-1.02]]),ds);add(body,lat([[.3,-.3],[.62,-.66],[.86,-1.06],[.90,-1.15],[.84,-1.12]]),ws);
    add(body,S(.3),white,[0,.10,-.12],null,[.85,1.15,.6]);add(body,lat([[.29,-.2],[.44,-.33],[.72,-.62],[.86,-.86]].map(([x,y])=>[x+.025,y]),24).clone(),ws,[0,0,-.03],null,[.62,1,1.02]);add(body,tor(.31,.055),white,[0,-.2,0],[PI/2,0,0],[1.06,.86,1]);
    for(const s of[-1,1]){add(body,S(.24),white,[s*.27,-.16,.40],[0,0,s*.5],[1.25,.75,.4]);add(body,cap(.085,.62),white,[s*.17,-.58,.62],[-.55,0,s*.22],[1,1,.4])}add(body,S(.1),white,[0,-.17,.43]);
    add(body,tor(.17,.06),white,[0,.47,0],[PI/2,0,0]);
    head.position.set(0,.93,-.02);add(head,S(.47,36,28),skin,[0,0,-.05],null,[1,.98,.96]);add(head,S(.52,36,28),hair,[0,.07,.07],null,[1.02,1,.98]);
    for(let a=0;a<9;a++){const f=(a-4)/4;add(head,cap(.15-.02*Math.abs(f),.62),hair,[f*.40,-.22+.05*Math.abs(f),.36-.16*f*f],[-.75+(a%2)*.22,0,f*.42],[1,1.1,.9])}
    for(const s of[-1,1])add(head,cap(.09,.22),hair,[s*.40,-.05,-.22],[0,0,s*.12]);for(let a=0;a<5;a++)add(head,S(.13),hair,[(a-2)*.15,.33-Math.abs(a-2)*.035,-.35],[0,0,(a-2)*-.3],[.9,1.15,.7]);
    add(head,new T.TorusGeometry(.55,.045,8,30,PI),black,[0,.06,.02]);for(const s of[-1,1])add(head,S(.17),black,[s*.17,.66,.03],[0,0,s*.45],[1.15,.7,.5]);
    line=0;for(const s of[-1,1]){add(head,S(.085),white,[s*.17,.0,-.455],null,[.9,1.25,.45]);add(head,S(.055),m([.04,.16,.45]),[s*.165,-.01,-.495],null,[.95,1.3,.4]);add(head,S(.075),blush,[s*.29,-.13,-.392],[0,s*.62,0],[1,.6,.2])}add(head,S(.035),blush,[0,-.08,-.53]);add(head,S(.045),m([.55,.06,.07]),[0,-.2,-.478],null,[1.3,.6,.4]);line=1;
    for(const j of frame([.33,.28],[.17,-.62],.42,.62)){add(j.ua,S(.21),dress,[0,.08,0],null,[1,1,1]);add(j.ua,tor(.14,.05),white,[0,.24,0],[PI/2,0,0]);add(j.ua,cap(.095,.3),skin,[0,.28,0]);add(j.fa,cap(.085,.34),skin,[0,.2,0]);add(j.fa,S(.12),skin,[0,.48,0],null,[1,1.1,.75]);
      add(j.ul,cap(.125,.5),sock,[0,.32,0]);add(j.ll,cap(.11,.42),sock,[0,.28,0]);add(j.ll,S(.17),black,[0,.62,-.08],null,[.85,.75,1.45]);add(j.ll,tor(.115,.03),black,[0,.50,0],[PI/2,0,0])}
    trail=[.10,.32,.85];root.scale.setScalar(1.12)}

  else if(key==='rabbit'){ // and the one who is late
    line=1;const fur=m([.88,.85,.80]),coat=m([.72,.03,.045]),cs=m([.72,.03,.045]),pink=m([.90,.42,.40]),gold=m([.95,.60,.14]),check=m([.92,.74,.30],{pat:3,k:4.5,col2:[.35,.14,.03]}),black=m(K),white=m(W);cs.side=T.DoubleSide;
    add(body,cap(.40,.42),coat,[0,-.05,0],null,[1.08,1,.9]);add(body,S(.36),check,[0,-.10,-.14],null,[.82,1.35,.86]);add(body,S(.40),fur,[0,-.52,0],null,[1,.7,.86]);add(body,S(.21),fur,[0,-.66,.40]);
    for(const s of[-1,1]){add(body,cap(.17,.70),coat,[s*.20,-.78,.42],[-.42,0,s*.13],[1,1,.32]);add(body,S(.05),gold,[s*.15,-.33,.40]);add(body,cap(.075,.4),cs===0?coat:coat,[s*.20,.16,-.33],[0,0,-s*.35],[1,1,.6]);add(body,S(.13),white,[s*.13,.40,-.33],[0,0,s*.4],[1.25,.75,.5])}
    for(let a=0;a<3;a++)add(body,S(.04),gold,[0,.02-.2*a,-.46]);add(body,tor(.24,.085),white,[0,.45,0],[PI/2,0,0]);
    head.position.set(0,.92,-.02);add(head,S(.46,36,28),fur,[0,0,0],null,[1,1,1]);add(head,S(.24),fur,[0,-.13,-.34],null,[1.15,.8,.85]);for(const s of[-1,1]){add(head,S(.15),fur,[s*.13,-.14,-.46],null,[1,.8,.8]);add(head,S(.18),fur,[s*.33,-.12,-.22]);add(head,S(.075),black,[s*.20,.09,-.42],null,[.9,1.3,.5]);add(head,S(.022),m(W,{emit:1}),[s*.19,.14,-.46]);
      const e=new T.Group();e.position.set(s*.17,.36,.06);head.add(e);extra.push({o:e,s,ear:1});add(e,cap(.135,.80),fur,[0,.48,0],null,[1,1,.55]);add(e,cap(.08,.66),pink,[0,.48,-.05],null,[1,1,.35])}
    add(head,S(.055),pink,[0,-.05,-.585],null,[1.3,.8,.7]);add(head,new T.BoxGeometry(.11,.12,.04),white,[0,-.27,-.50]);add(head,tor(.12,.018),gold,[-.20,.09,-.455]);
    for(const j of frame([.42,.24],[.24,-.62],.46,.52)){add(j.ua,cap(.16,.36),coat,[0,.2,0]);add(j.fa,cap(.15,.24),coat,[0,.17,0]);add(j.fa,tor(.145,.05),white,[0,.36,0],[PI/2,0,0]);add(j.fa,S(.16),fur,[0,.5,0]);
      add(j.ul,cap(.20,.36),fur,[0,.24,0]);add(j.ll,cap(.13,.30),fur,[0,.22,0]);add(j.ll,cap(.14,.46),fur,[0,.5,-.16],[PI/2,0,0],[1,1,.75]);
      if(j.s>0){const w=new T.Group();w.position.set(0,.74,0);j.fa.add(w);add(w,cyl(.25,.25,.09,30),gold,[0,0,0],[PI/2,0,0]);add(w,cyl(.2,.2,.1,30),white,[0,0,0],[PI/2,0,0]);for(const z of[-.056,.056]){add(w,new T.BoxGeometry(.025,.14,.012),black,[0,.06,z]);add(w,new T.BoxGeometry(.11,.025,.012),black,[.05,0,z])}add(w,tor(.05,.02,14),gold,[0,-.29,0])}}
    trail=[.80,.04,.05];root.scale.setScalar(1.12)}

  else{ // shaft crew
    const suit=m(i?[.62,.035,.02]:[.025,.13,.50]),dark=m([.035,.038,.042]),steel=m([.42,.45,.47],{k:1}),vis=m([.88,.95,.12],{emit:.35}),helm=m(i?[.16,.17,.18]:[.90,.52,.03]),glow=m(i?[1,.32,.06]:[.35,.9,1],{emit:1.6}),red=m([1,.05,.02],{emit:1.8}),lamp=m([1,.93,.72],{emit:2.2});
    add(body,cap(.40,.46),suit,[0,-.05,0],null,[1.12,1,.86]);add(body,S(.41),suit,[0,-.50,0],null,[1.04,.7,.88]);add(body,tor(.425,.05),dark,[0,-.38,0],[PI/2,0,0],[1.08,.86,1]);add(body,tor(.425,.055),vis,[0,-.12,0],[PI/2,0,0],[1.09,.87,.9]);
    for(const s of[-1,1]){add(body,cap(.055,.62),vis,[s*.24,.13,.0],[0,0,0],[1,1,6.6]);add(body,new T.BoxGeometry(.18,.2,.12),dark,[s*.34,-.40,-.30],[0,s*.5,0])}
    head.position.set(0,.93,0);add(body,tor(.24,.09),dark,[0,.46,0],[PI/2,0,0]);
    if(!i){ // twin tanks and a respirator
      for(const s of[-1,1]){add(body,cap(.175,.58),steel,[s*.20,-.02,.50]);add(body,tor(.18,.03),vis,[s*.20,.12,.50],[PI/2,0,0]);add(body,cyl(.05,.05,.16,12),dark,[s*.20,.50,.50]);add(head,new T.TorusGeometry(.34,.05,8,18,PI*.8),dark,[s*.17,-.40,.16],[0,PI/2,-.4])}
      add(body,new T.BoxGeometry(.5,.12,.2),dark,[0,-.02,.42]);add(body,S(.06),red,[0,.36,.55]);
      add(head,S(.45,34,26),dark,[0,-.02,0],null,[1,1,1]);add(head,S(.50,36,18),helm,[0,.12,.02],null,[1.02,.92,1.06]);add(head,cyl(.56,.58,.05,32),helm,[0,.08,-.03],null,[1,1,1.08]);add(head,cap(.07,.62),helm,[0,.55,.02],[PI/2,0,0],[1.3,1,.8]);add(head,S(.13),dark,[0,.36,-.46]);add(head,S(.105),lamp,[0,.36,-.52]);
      for(const s of[-1,1]){add(head,cyl(.15,.15,.10,22),dark,[s*.18,-.04,-.42],[PI/2,0,0]);add(head,cyl(.115,.115,.12,22),glow,[s*.18,-.04,-.43],[PI/2,0,0]);add(head,cyl(.12,.10,.2,18),steel,[s*.24,-.30,-.38],[PI/2,0,s*-.5])}add(head,S(.17),dark,[0,-.27,-.40])}
    else{ // a pack, a coil of cable and a welding mask
      add(body,new T.BoxGeometry(.62,.72,.3),dark,[0,.0,.48]);add(body,new T.BoxGeometry(.5,.18,.34),steel,[0,.22,.48]);add(body,S(.05),red,[.18,.42,.6]);for(let a=0;a<4;a++)add(body,tor(.24,.042),m([.95,.42,.02]),[0,-.10,.64+a*.035]);
      add(head,S(.47,34,26),helm,[0,.03,.03],null,[1,1.02,1]);add(head,tor(.47,.045),vis,[0,.12,.03],[PI/2,0,0]);add(head,cyl(.47,.34,.86,8),suit,[0,-.08,-.17],[0,PI/8,0],[1,1,.86]);add(head,new T.BoxGeometry(.54,.24,.10),dark,[0,.06,-.55]);add(head,new T.BoxGeometry(.44,.15,.12),glow,[0,.06,-.56]);for(const s of[-1,1])add(head,cyl(.10,.10,.12,16),steel,[s*.48,.03,.02],[0,0,PI/2])}
    for(const j of frame([.46,.26],[.24,-.66],.48,.60)){add(j.ua,S(.21),dark,[0,.03,0]);add(j.ua,cap(.165,.36),suit,[0,.24,0]);add(j.fa,cap(.155,.26),suit,[0,.17,0]);add(j.fa,tor(.16,.035),vis,[0,.18,0],[PI/2,0,0]);add(j.fa,cyl(.19,.16,.16),dark,[0,.38,0]);add(j.fa,S(.18),dark,[0,.54,0],null,[1,1.05,.8]);
      add(j.ul,cap(.21,.42),suit,[0,.28,0]);add(j.ll,S(.19),dark,[0,.02,-.08]);add(j.ll,cap(.185,.34),suit,[0,.22,0]);add(j.ll,tor(.19,.04),vis,[0,.22,0],[PI/2,0,0]);add(j.ll,cyl(.22,.20,.24),dark,[0,.48,0]);add(j.ll,S(.22),dark,[0,.68,-.13],null,[.95,.7,1.5]);add(j.ll,new T.BoxGeometry(.38,.07,.62),steel,[0,.80,-.13])}
    trail=[.95,.42,.03];root.scale.setScalar(1.12)}

  view.put(root,0);
  const n=20,sg=new T.BufferGeometry(),ps=new Float32Array(n*2*3),uv=new Float32Array(n*2*3),id=[];for(let k=0;k<n;k++)for(const e of[0,1])uv[(k*2+e)*3+1]=k/3;for(let k=0;k<n-1;k++)id.push(k*2,k*2+1,k*2+2,k*2+1,k*2+3,k*2+2);
  sg.setAttribute('position',new T.BufferAttribute(ps,3));sg.setAttribute('normal',new T.BufferAttribute(new Float32Array(n*6),3));sg.setAttribute('along',new T.BufferAttribute(uv,3));sg.setIndex(id);
  const sm=m(trail,{...trailOpt,ribbon:1});sm.side=T.DoubleSide;const scarf=new T.Mesh(sg,sm);scarf.frustumCulled=false;root.userData.g.add(scarf);
  return{root,body,head,J,mats,scarf,n,extra,trail:PEOPLE[key].trail,lx:0,ly:0,ph:i*2}
}

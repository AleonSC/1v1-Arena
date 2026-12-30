# Makes models.json and models.bin: guns, wrecks, rubble and both soldiers, from the Model-Storage repo (with its Git LFS files).
#   pip install bpy==5.3.1 numpy pillow
#   python make_models.py <Model-Storage> <folder>   then   python make_textures.py <Model-Storage> <folder>
import bpy,re,os,glob,sys
STORE,OUT=sys.argv[1].rstrip('/')+'/',sys.argv[2].rstrip('/')+'/';B=STORE+'Assets/Models/'
guid={}
for m in glob.glob(B+'RE4R/**/*.meta',recursive=True):
    t=open(m).read(300);g=re.search(r'guid: (\w+)',t)
    if g:guid[g[1]]=m[:-5]
def mats(folder):
    r={}
    for f in glob.glob(folder+'/Materials/*.mat'):
        t=open(f).read();c=re.search(r'_BaseColor: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)',t);b=re.search(r'_BaseMap:\s+m_Texture: \{fileID: \d+(?:, guid: (\w+))?',t);n=re.search(r'_BumpMap:\s+m_Texture: \{fileID: \d+(?:, guid: (\w+))?',t)
        r[os.path.basename(f)[:-4]]=(tuple(map(float,c.groups())) if c else (1,1,1),guid.get(b[1]) if b else None,guid.get(n[1]) if n else None)
    return r
import struct,json,math,random
import bmesh,numpy as np
from mathutils import Vector,Matrix
R=B+'RE4R/';C=B+'Custom Story Maker/'
out=bytearray();man={}
def reset():bpy.ops.wm.read_factory_settings(use_empty=True)
def fbx(p):bpy.ops.import_scene.fbx(filepath=p);return [o for o in bpy.data.objects if o.type=='MESH']
avg={}
def tint(tex):
    if not tex:return (1,1,1)
    if tex not in avg:
        i=bpy.data.images.load(tex);a=np.empty(len(i.pixels),dtype=np.float32);i.pixels.foreach_get(a);avg[tex]=tuple(a.reshape(-1,i.channels)[:,:3].mean(0))
    return avg[tex]
def klass(n,b):
    n=n.lower()
    if b and '526a3c07' in b or any(k in n for k in('wood','crate','bark','d9b98a','plank')):return 'wood'
    if any(k in n for k in('sack','cloth','bag','fletch')):return 'cloth'
    if any(k in n for k in('concrete','soil','rock','plain','stone')):return 'concrete'
    return 'metal'
def grab(o,colour,cls,deps,uvs=None):
    """triangles of an object: list of (class, verts[pos,nor,col,uv])"""
    me=o.evaluated_get(deps).to_mesh();me.calc_loop_triangles();mw=o.matrix_world;nm=mw.to_3x3().inverted().transposed();flip=mw.determinant()<0
    cn=me.corner_normals;uv=me.uv_layers[0].data if me.uv_layers else None;res=[]
    for t in me.loop_triangles:
        mt=o.data.materials[t.material_index] if o.data.materials else None;n=mt.name if mt else '';c=colour(n);k=cls(n);L=list(t.loops);V=list(t.vertices)
        if flip:L.reverse();V.reverse()
        res.append((k,[((mw@me.vertices[v].co)[:],(nm@cn[l].vector).normalized()[:],c,uv[l].uv[:] if uv else (0,0),o,v) for l,v in zip(L,V)]))
    return res
def to3(p):return(-p[0],p[2],p[1])
def write(name,tris,scale=1,skin=None,world=None,uvscale=1.0,ownuv=()):
    by={};
    for k,t in tris:by.setdefault(k,[]).append(t)
    pos=[];nor=[];col=[];uv=[];idx=[];sk=[];groups=[];seen={}
    for k,ts in by.items():
        st=len(idx)
        for t in ts:
            P=[world@Vector(v[0]) if world else Vector(v[0]) for v in t];N=[(world.to_3x3()@Vector(v[1])).normalized() if world else Vector(v[1]) for v in t]
            fn=(P[1]-P[0]).cross(P[2]-P[0]);ax=max(range(3),key=lambda i:abs(fn[i]))
            for p,n,v in zip(P,N,t):
                q=to3([a*scale for a in p]);m=to3(n)
                if skin is not None or k in ownuv:u=v[3]
                else:
                    w=[a*scale*uvscale for a in p];u=(w[1],w[2]) if ax==0 else (w[0],w[2]) if ax==1 else (w[0],w[1])
                s=skin(v,p) if skin else None
                key=(k,*[round(a,5) for a in q],*[round(a,2) for a in m],*v[2],round(u[0],4),round(u[1],4))
                i=seen.get(key)
                if i is None:
                    i=seen[key]=len(pos);pos.append(q);nor.append(m);col.append(v[2]);uv.append(u)
                    if s:sk.append(s)
                idx.append(i)
        groups.append([k,st,len(idx)-st])
    pa=np.array(pos,np.float32);lo=pa.min(0);hi=pa.max(0);S=float(max(1e-6,np.abs(pa).max()))
    def put(a):
        while len(out)%4:out.append(0)
        o=len(out);out.extend(a.tobytes());return o
    e={'n':len(pos),'i':len(idx),'s':S,'lo':[round(float(x),3) for x in lo],'hi':[round(float(x),3) for x in hi],'g':groups,
       'p':put(np.round(pa/S*32767).astype('<i2')),'N':put(np.round(np.clip(np.array(nor),-1,1)*127).astype(np.int8)),'c':put(np.round(np.clip(np.array(col),0,1)*255).astype(np.uint8)),'u':put(np.array(uv,'<f4')),'x':put(np.array(idx,'<u2' if len(pos)<65536 else '<u4'))}
    if sk:
        e['b']=put(np.array([[a for a,_ in s] for s in sk],np.uint8));e['w']=put(np.array([[round(b*255) for _,b in s] for s in sk],np.uint8))
    man[name]=e;print(name,'verts',len(pos),'tris',len(idx)//3,'lo',e['lo'],'hi',e['hi'],[g[0] for g in groups])
def dec(o,n):
    t=sum(len(p.vertices)-2 for p in o.data.polygons)
    if t>n:m=o.modifiers.new('d','DECIMATE');m.ratio=n/t
def take(name,path,scale=1,tris=None,rot=None,mix=None,cut=None,own=None,uvscale=1,only=None,shift=None,centre=False,base=False):
    reset();ms=fbx(path);folder=os.path.dirname(path);M=mats(folder)
    if only:ms=[m for m in ms if only(m)]
    if tris:
        tot=sum(sum(len(p.vertices)-2 for p in m.data.polygons) for m in ms)
        for m in ms:dec(m,max(12,int(tris*sum(len(p.vertices)-2 for p in m.data.polygons)/tot)))
    if cut:
        for m in ms:
            bm=bmesh.new();bm.from_mesh(m.data);bm.transform(m.matrix_world);m.matrix_world=Matrix()
            for co,no in cut:
                g=bm.verts[:]+bm.edges[:]+bm.faces[:];r=bmesh.ops.bisect_plane(bm,geom=g,plane_co=co,plane_no=no,clear_outer=True);ed=[e for e in r['geom_cut'] if isinstance(e,bmesh.types.BMEdge)]
                if ed:bmesh.ops.holes_fill(bm,edges=ed)
            bm.to_mesh(m.data);bm.free()
    bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
    def colour(n):
        c,b,_=M.get(n,((.5,.5,.5),None,None));t=tint(b) if b and not own else (1,1,1);c=tuple(min(1,a*x) for a,x in zip(c,t));return mix(n,c) if mix else c
    T=[]
    for m in ms:T+=grab(m,colour,(lambda n:own) if own else (lambda n:klass(n,(M.get(n) or (0,0,0))[2])),deps)
    W=Matrix.Rotation(math.radians(rot or 0),4,'Z')
    if shift:W=Matrix.Translation(shift)@W
    if centre or base:
        P=[W@Vector(v[0]) for _,t in T for v in t];lo=[min(p[i] for p in P) for i in range(3)];hi=[max(p[i] for p in P) for i in range(3)];W=Matrix.Translation((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2] if base else -(lo[2]+hi[2])/2))@W
    write(name,T,scale,world=W,uvscale=uvscale,ownuv=(own,) if own else ())
def mixer(f,g):return lambda n,c:tuple(a*(1-f)+b*f for a,b in zip(c,g))
def dull(k,add=(0,0,0)):
    def f(n,c):l=.3*c[0]+.59*c[1]+.11*c[2];return tuple(max(0,min(1,(l+(a-l)*k)+d)) for a,d in zip(c,add))
    return f
# ---- guns: grip at the origin, muzzle along -z
take('ar',C+'Rifle/Rifle.fbx',scale=.95,rot=90,mix=lambda n,c:(.13,.135,.13) if 'Glow' in n else tuple(a*.8+.03 for a in c),uvscale=2,tris=2600)
take('sniper',R+'Sniper rifle M1903/Sniper rifle M1903.fbx',mix=lambda n,c:(.1,.12,.13) if n=='Glow' else dull(.8)(n,c),uvscale=2)
take('smg',R+'Machine pistol TMP/Machine pistol TMP.fbx',scale=1.35,uvscale=2)
take('pistol',R+'Pistol SG-09 R/Pistol SG-09 R.fbx',scale=1.1,uvscale=2,tris=900,mix=lambda n,c:tuple(min(a,.42) for a in c))
take('shotgun',R+'Shotgun W-870/Shotgun W-870.fbx',scale=1.05,uvscale=2,cut=[((0,-.4,0),(0,-1,0)),((0,.085,0),(0,1,0))])
take('crossbow',C+'Crossbow/Crossbow.fbx',scale=.95,rot=90,uvscale=2,tris=2200,mix=dull(.55,(-.06,-.06,-.06)))
take('flash',R+'Flash grenade/Flash grenade.fbx',scale=1.5,centre=True)
take('smoke',R+'Incendiary grenade/Incendiary grenade.fbx',scale=1.5,centre=True,mix=lambda n,c:(.62,.6,.55) if 'band' in n else (.3,.32,.31) if 'body' in n else c)
take('frag',R+'Hand grenade/Hand grenade.fbx',scale=1.6,centre=True)
# ---- the street
take('bus',R+'Abandoned bus/Abandoned bus.fbx',scale=.85,own='bus',base=True,tris=6500)
take('barrier',R+'Concrete barrier/Concrete barrier.fbx',own='barrier',base=True)
take('car',R+'Saloon car 1/Saloon car 1.fbx',base=True,mix=lambda n,c:{'Auto glass':(.05,.055,.06),'Car paint 1':(.36,.27,.21),'Chrome':(.3,.28,.26),'Paper':(.4,.38,.33),'Headlamp':(.2,.2,.19)}.get(n,(.07,.065,.06)))
take('sandbags',R+'Sandbags/Sandbags.fbx',base=True,tris=1900,mix=lambda n,c:(.47,.42,.33))
take('crate',R+'Wooden crate/Wooden crate.fbx',base=True,mix=lambda n,c:(.4,.33,.25))
take('barrel',R+'Oil barrel/Oil barrel.fbx',base=True,mix=lambda n,c:(.33,.2,.14))
take('trash',R+'Rubbish heap/Rubbish heap.fbx',base=True,tris=900,mix=dull(.5))
take('tree',R+'Bare street tree 1/Bare street tree 1.fbx',tris=1700,scale=1.15,mix=lambda n,c:(.17,.15,.13))
take('lamp',R+'Street lamp/Street lamp.fbx',mix=lambda n,c:(.16,.17,.17))
take('tower',R+'Bell tower/Bell tower.fbx',tris=1800,mix=lambda n,c:tuple(min(.5,a)*.8 for a in dull(.3)(n,c)))
def pack(name,path,scale,mix,cls,uvscale=1):
    reset();bpy.ops.import_scene.gltf(filepath=path);ms=[o for o in bpy.data.objects if o.type=='MESH'];im=[i for i in bpy.data.images if i.size[0]][0];w,h=im.size;px=np.array(im.pixels[:],np.float32).reshape(h,w,-1)
    bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();T=[]
    for m in ms:
        for k,t in grab(m,lambda n:(1,1,1),lambda n:cls,deps):
            u=t[0][3];c=px[min(h-1,int(u[1]%1*h)),min(w-1,int(u[0]%1*w))][:3];c=mix(tuple(float(x) for x in c));T.append((k,[(v[0],v[1],c,v[3],v[4],v[5]) for v in t]))
    write(name,T,scale,uvscale=uvscale)
pack('tank',STORE+'packs/vehicles/tank_ww.glb',1.17,lambda c:tuple(a*.55+b*.45 for a,b in zip(dull(.35)('',c),(.21,.18,.15))),'metal')
pack('rubble',STORE+'packs/wasteland/ruin_rubble_big.glb',1,lambda c:tuple(a*.62 for a in dull(.6)('',c)),'concrete')
pack('bits',STORE+'packs/wasteland/ruin_rubble_small.glb',1,lambda c:tuple(a*.6 for a in dull(.6)('',c)),'concrete')
pack('wire',STORE+'packs/wasteland/ruin_barbed_wire.glb',1,lambda c:tuple(a*.4 for a in dull(.5)('',c)),'metal')
pack('tyres',STORE+'packs/wasteland/survival_tire_pile.glb',1,lambda c:(.07,.07,.07),'cloth')
# ---- two things made here: the hook launcher and the arm shield, plus the soldier's kit
reset()
objs=[]
def obj(bm,name='o',smooth=True,mw=None):
    me=bpy.data.meshes.new(name);bm.to_mesh(me);bm.free();o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o)
    for p in me.polygons:p.use_smooth=smooth
    if mw:o.matrix_world=mw
    return o
def place(at=(0,0,0),rot=(0,0,0)):return Matrix.Translation(at)@Matrix.Rotation(math.radians(rot[2]),4,'Z')@Matrix.Rotation(math.radians(rot[1]),4,'Y')@Matrix.Rotation(math.radians(rot[0]),4,'X')
def add(o,cls,col,bone=None):objs.append((o,cls,col,bone));return o
def bx(s,at,cls,col,bone=None,rot=(0,0,0),bev=.012,seg=2):
    bm=bmesh.new();bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Diagonal((*s,1)))
    if bev:bmesh.ops.bevel(bm,geom=bm.edges[:],offset=min(bev,min(s)*.45),segments=seg,affect='EDGES',profile=.6)
    o=obj(bm,mw=place(at,rot));return add(o,cls,col,bone)
def cy(r,h,at,cls,col,bone=None,rot=(0,0,0),r2=None,n=14):
    bm=bmesh.new();bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=h);o=obj(bm,mw=place(at,rot),smooth=True)
    for p in o.data.polygons:p.use_smooth=len(p.vertices)<5
    return add(o,cls,col,bone)
def ball(r,at,cls,col,bone=None,rot=(0,0,0),keep=None,u=18,v=12):
    bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=u,v_segments=v,radius=1);
    for w in bm.verts:w.co=Vector((w.co.x*r[0],w.co.y*r[1],w.co.z*r[2]))
    if keep:bmesh.ops.delete(bm,geom=[w for w in bm.verts if not keep(w.co)],context='VERTS')
    return add(obj(bm,mw=place(at,rot)),cls,col,bone)
def loft(rings,cls,col,bone=None,n=22,cap=True,noise=0,seed=1):
    rnd=random.Random(seed);bm=bmesh.new();L=[]
    for z,cx,cyy,rx,ry,p in rings:
        r=[]
        for i in range(n):
            a=2*math.pi*i/n;c,s=math.cos(a),math.sin(a);q=1+noise*(rnd.random()-.5);r.append(bm.verts.new((cx+rx*q*math.copysign(abs(c)**(2/p),c),cyy+ry*q*math.copysign(abs(s)**(2/p),s),z)))
        L.append(r)
    for a,b in zip(L,L[1:]):
        for i in range(n):bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]))
    if cap:bm.faces.new(L[0][::-1]);bm.faces.new(L[-1])
    return add(obj(bm),cls,col,bone)
def flush(name,skin=None,uv=None,extra=()):
    bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();T=list(extra)
    for o,cls,col,bone in objs:
        o['bone']=-1 if bone is None else (bone if isinstance(bone,int) else -2);o['fn']=objs.index((o,cls,col,bone))
        for k,t in grab(o,lambda n:col,lambda n:cls,deps):
            if uv:
                P=[Vector(v[0]) for v in t];f=(P[1]-P[0]).cross(P[2]-P[0]);ax=max(range(3),key=lambda i:abs(f[i]));t=[(v[0],v[1],v[2],uv(cls,v[0],ax),v[4],v[5]) for v in t]
            T.append((k if not uv else 'cloth',t))
    write(name,T,1,skin=skin,uvscale=1 if skin else 2);objs.clear()
D=(.12,.12,.12);G=(.24,.25,.22)
cy(.03,.24,(0,-.1,.03),'metal',G,rot=(90,0,0));bx((.035,.06,.12),(0,.03,-.05),'metal',D,rot=(-14,0,0));cy(.05,.05,(0,-.02,-.01),'cloth',(.3,.27,.2),rot=(0,90,0));cy(.012,.14,(0,-.27,.03),'metal',(.4,.38,.35),rot=(90,0,0))
flush('hookgun')
cy(.014,.16,(0,.0,0),'metal',(.4,.38,.35),rot=(90,0,0))
for a in(0,120,240):
    bx((.014,.09,.014),(math.cos(math.radians(a))*.035,-.075,math.sin(math.radians(a))*.035),'metal',(.4,.38,.35),rot=(0,0,0),bev=.004);bx((.014,.05,.014),(math.cos(math.radians(a))*.055,-.03,math.sin(math.radians(a))*.055),'metal',(.36,.34,.3),bev=.004)
flush('hook')
bm=bmesh.new();NX,NZ=10,12;g=[[None]*(NZ+1) for _ in range(NX+1)];rnd=random.Random(4)
for i in range(NX+1):
    for j in range(NZ+1):
        x=(i/NX-.5)*.5;z=(j/NZ-.5)*.82;tap=1-.22*max(0,(abs(z)-.28)/.13);g[i][j]=bm.verts.new((x*tap,x*x*.9+rnd.random()*.006,z))
for i in range(NX):
    for j in range(NZ):
        if j==9 and 3<=i<7:continue
        bm.faces.new((g[i][j],g[i+1][j],g[i+1][j+1],g[i][j+1]))
o=obj(bm);m=o.modifiers.new('s','SOLIDIFY');m.thickness=.018;add(o,'metal',(.2,.205,.2));bx((.22,.012,.075),(0,.004,.24),'metal',(.09,.11,.12),bev=.004);bx((.4,.02,.03),(0,.02,.33),'metal',G,bev=.006);bx((.4,.02,.03),(0,.02,-.3),'metal',G,bev=.006);bx((.05,.05,.22),(0,.05,-.05),'cloth',(.12,.11,.1))
for x in(-.2,.2):
    for z in(-.3,-.1,.1,.3):cy(.009,.02,(x,.035-.012,z),'metal',(.35,.33,.3),rot=(90,0,0),n=8)
flush('shield')
# ---- the soldier: limbs from the Survivor, the rest made here
BN=['hips','chest','head','LU','LF','LH','RU','RF','RH','LT','LS','LB','RT','RS','RB']
REG={'trouser':(0,0,384,768),'sleeve':(384,0,384,768),'boot':(768,0,256,256),'camo':(768,256,256,256),'web':(768,512,256,256),'hand':(0,768,512,256),'hard':(512,768,256,256),'plain':(768,768,256,256)}
def region(r,u,v):
    x,y,w,h=REG[r];p=3;u=min(1,max(0,u));v=min(1,max(0,v));return((x+p+u*(w-2*p))/1024,1-(y+p+(1-v)*(h-2*p))/1024)
def soldier(name,rival):
    reset();objs.clear();ms=fbx(R+'Survivor/Survivor.fbx');bpy.context.view_layer.update()
    lim=[m for m in ms if m.name.startswith('Skin')]
    for m in ms:
        if m not in lim:bpy.data.objects.remove(m)
    MP={'Upper':3,'Fore':4,'Twist':4,'Hand':5,'Digit':5,'Thigh':9,'Shin':10,'Foot':11};W={};extra=[]
    for m in lim:
        ob=m;right=(ob.matrix_world@Vector(ob.bound_box[0])).x<0
        names=[g.name for g in ob.vertex_groups];bn=[MP[n.split('.')[0]]+(3 if right else 0) for n in names]
        for md in list(ob.modifiers):ob.modifiers.remove(md)
        arm=len(ob.data.polygons)>25000;dec(ob,3000 if arm else 2300)
        bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();me=ob.evaluated_get(deps).to_mesh();ws=[]
        for v in me.vertices:
            d={}
            for g in v.groups:d[bn[g.group]]=d.get(bn[g.group],0)+g.weight
            s=sorted(d.items(),key=lambda a:-a[1])[:2];t=sum(x for _,x in s) or 1;s=[(b,x/t) for b,x in s];ws.append((s+[(s[0][0] if s else 0,0)]*2)[:2])
        W[ob.name]=ws;M={'Lit base 6':'hand','Lit base 7':'sleeve','Lit base 8':'trouser','Lit base 9':'boot'}
        for k,t in grab(ob,lambda n:(1,1,1),lambda n:M[n],deps):extra.append(('cloth',[(v[0],v[1],v[2],region(k,*v[3]),v[4],v[5]) for v in t]))
    O=(1,1,1);web=(.62,.56,.42) if not rival else (.3,.31,.33);dk=(.2,.2,.19);scarf=(.56,.12,.09) if not rival else (.17,.3,.47);skin=(.62,.46,.37)
    waist=lambda z:[(0,1-min(1,max(0,(z-1.06)/.14))),(1,min(1,max(0,(z-1.06)/.14)))]
    loft([(.84,0,.012,.05,.07,2),(.88,0,.01,.13,.105,2.2),(.95,0,.008,.172,.122,2.4),(1.03,0,.004,.17,.118,2.4),(1.1,0,0,.162,.112,2.3),(1.18,0,0,.172,.115,2.3),(1.28,0,0,.192,.128,2.4),(1.38,0,0,.202,.132,2.5),(1.46,0,.004,.182,.118,2.4),(1.51,0,.008,.125,.09,2.2),(1.55,0,.006,.075,.072,2),(1.6,0,0,.06,.062,2)],'camo',O,waist,noise=.02)
    for s in(-1,1):
        ball((.088,.085,.1),(s*.212,0,1.452),'camo',O,(lambda S:lambda z:[(3 if S>0 else 6,.55),(1,.45)])(s));bx((.05,.2,.035),(s*.1,0,1.5),'web',web,1,rot=(0,s*18,0))
        ball((.062,.035,.075),(s*.128,-.088,.515),'hard',dk,10 if s>0 else 13);bx((.13,.02,.022),(s*.128,-.03,.5),'web',dk,10 if s>0 else 13,bev=.006)
    # plate carrier, pouches, belt
    loft([(1.13,0,0,.182,.14,4),(1.16,0,0,.192,.152,4),(1.38,0,0,.2,.158,4),(1.44,0,.002,.17,.146,3.4)],'web',web,1,noise=.006)
    bx((.27,.045,.27),(0,-.158,1.3),'web',web,1,bev=.02);bx((.28,.045,.3),(0,.158,1.3),'web',web,1,bev=.02)
    for i,x in enumerate((-.09,0,.09)):bx((.078,.05,.135),(x,-.198,1.225),'web',tuple(a*(.85+.1*i) for a in web),1,bev=.012);bx((.07,.054,.03),(x,-.2,1.29),'web',tuple(a*.7 for a in web),1,bev=.008)
    bx((.055,.035,.1),(.1,-.19,1.4),'hard',dk,1);cy(.004,.2,(.118,-.18,1.53),'plain',dk,1,n=6);bx((.07,.035,.06),(-.09,-.185,1.4),'web',tuple(a*.8 for a in web),1)
    loft([(1.015,0,.004,.182,.13,2.6),(1.02,0,.004,.186,.134,2.6),(1.06,0,.004,.186,.134,2.6),(1.065,0,.004,.182,.13,2.6)],'web',dk,0)
    for x,y,rz in((.165,.05,70),(-.165,.06,-70),(.09,.125,0),(-.08,.13,0),(.17,-.05,80)):bx((.085,.05,.1),(x,y,1.01),'web',tuple(a*.8 for a in web),0,rot=(0,0,rz),bev=.014)
    bx((.045,.12,.2),(-.2,.0,.84),'hard',dk,12,bev=.014);bx((.03,.05,.09),(-.205,.045,.95),'plain',(.1,.1,.1),12,rot=(-15,0,0));bx((.19,.16,.02),(-.115,0,.88),'web',dk,12,bev=.006)
    # neck cloth, in the side's colour, and an armband of it
    loft([(1.47,0,.0,.135,.115,2.1),(1.5,0,-.012,.15,.132,2),(1.535,0,-.012,.14,.128,2),(1.56,0,-.01,.118,.118,2),(1.6,0,-.012,.1,.108,2),(1.625,0,-.012,.082,.095,2)],'camo',scarf,1,noise=.1,seed=3,cap=False)
    bx((.13,.028,.17),(.03,-.15,1.44),'camo',scarf,1,rot=(10,8,0),bev=.012)
    loft([(1.3,.262,.01,.064,.066,2),(1.31,.262,.01,.068,.07,2),(1.355,.253,.008,.07,.072,2),(1.365,.252,.008,.066,.068,2)],'camo',scarf,3,cap=False,n=16)
    if not rival:
        bx((.3,.17,.36),(0,.265,1.31),'camo',O,1,bev=.05,seg=3);bx((.22,.07,.18),(0,.365,1.25),'camo',(.9,.9,.9),1,bev=.03);cy(.062,.36,(0,.275,1.545),'web',(.5,.46,.36),1,rot=(0,90,0));
        for x in(-.1,.1):bx((.025,.19,.4),(x,.27,1.33),'web',dk,1,bev=.006)
        ball((.083,.103,.125),(0,-.012,1.7),'camo',(.33,.31,.27),2);bx((.135,.02,.036),(0,-.103,1.715),'plain',skin,2,bev=.01);ball((.02,.025,.028),(0,-.112,1.675),'camo',(.33,.31,.27),2)
        ball((.128,.152,.125),(0,.008,1.735),'camo',(.94,.93,.88),2,keep=lambda c:c.z>-.012);loft([(1.728,0,.008,.129,.153,2),(1.722,0,.008,.138,.162,2),(1.714,0,.008,.136,.16,2),(1.712,0,.008,.12,.145,2)],'hard',(.4,.4,.32),2,cap=False)
        for s in(-1,1):ball((.018,.045,.05),(s*.118,.012,1.69),'hard',dk,2);bx((.01,.016,.1),(s*.095,-.03,1.645),'web',dk,2,rot=(0,s*-12,0),bev=.003)
        bx((.16,.045,.052),(0,-.15,1.782),'hard',dk,2,rot=(-18,0,0),bev=.018,seg=3);bx((.145,.02,.036),(0,-.172,1.788),'plain',(.16,.12,.07),2,rot=(-18,0,0),bev=.012);loft([(1.755,0,.008,.13,.156,2),(1.785,0,.008,.126,.15,2)],'web',dk,2,cap=False)
    else:
        bx((.17,.09,.3),(-.06,.225,1.3),'web',web,1,bev=.03);cy(.055,.3,(.1,.215,1.3),'hard',(.32,.34,.33),1);cy(.058,.03,(.1,.215,1.42),'plain',dk,1)
        ball((.112,.135,.15),(0,.012,1.715),'camo',(.62,.62,.62),2,keep=lambda c:not(c.y<-.07 and c.z<.085));loft([(1.5,0,.02,.16,.13,2),(1.56,0,.02,.13,.13,2),(1.62,0,.02,.112,.128,2)],'camo',(.62,.62,.62),2,noise=.05,cap=False)
        ball((.082,.1,.118),(0,-.02,1.7),'hard',(.13,.13,.13),2);cy(.034,.04,(0,-.13,1.65),'hard',(.12,.12,.12),2,rot=(90,0,0));cy(.045,.055,(.062,-.115,1.628),'hard',(.3,.31,.28),2,rot=(80,0,38))
        for s in(-1,1):cy(.034,.03,(s*.04,-.107,1.725),'hard',(.2,.2,.19),2,rot=(82,0,s*16),n=18);cy(.028,.034,(s*.04,-.109,1.7255),'plain',(.42,.24,.1),2,rot=(82,0,s*16),n=18)
        ball((.122,.146,.11),(0,.018,1.755),'hard',(.36,.37,.38),2,keep=lambda c:c.z>.0)
    fn=[x[3] for x in objs]
    def skinf(v,p):
        o=v[4]
        if o.name in W:return W[o.name][v[5]]
        b=fn[o['fn']];return [(b,1),(b,0)] if isinstance(b,int) else b(v[0][2])
    def uvf(cls,p,ax):
        u=(p[1],p[2]) if ax==0 else (p[0],p[2]) if ax==1 else (p[0],p[1]);k=1.5;return region(cls,(u[0]+.36)*k%1.0001 if 0 else min(1,max(0,(u[0]+.36)/.72)),(u[1]-.8)/1.05 if ax!=2 else (u[1]+.36)/.72)
    flush(name,skin=skinf,uv=uvf,extra=extra)
soldier('you',False);soldier('rival',True)
J={k:to3(v) for k,v in {'LU':(.227,-.002,1.475),'LF':(.273,.018,1.189),'LH':(.313,-.056,.933),'LT':(.105,0,.96),'LS':(.128,-.03,.523),'LB':(.15,.043,.103)}.items()}
json.dump({'models':man,'joints':J},open(OUT+'models.json','w'),separators=(',',':'));open(OUT+'models.bin','wb').write(out);print('bytes',len(out))

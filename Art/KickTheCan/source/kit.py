import bpy, math, random, contextlib, os
from mathutils import Matrix, Vector, Euler
F=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../Assets/Resources/Fonts/')
W=[Matrix()]; N=[0]; TAG=['']; HOLD=[False]
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True); W[:]=[Matrix()]; N[0]=0; MATS.clear()
@contextlib.contextmanager
def at(loc=(0,0,0),rot=(0,0,0),s=1):
    W.append(W[-1]@Matrix.LocRotScale(Vector(loc),Euler([math.radians(a) for a in rot]),Vector((s,s,s)) if not hasattr(s,'__len__') else Vector(s)))
    try: yield
    finally: W.pop()
@contextlib.contextmanager
def one():
    N[0]+=1; HOLD[0]=True
    try: yield
    finally: HOLD[0]=False
def add(data,m,loc=(0,0,0),rot=(0,0,0),s=(1,1,1),smooth=None,bevel=0,seg=3):
    o=bpy.data.objects.new('o',data); bpy.context.scene.collection.objects.link(o)
    o.matrix_world=W[-1]@Matrix.LocRotScale(Vector(loc),Euler([math.radians(a) for a in rot]),Vector(s))
    if m is not None and not data.materials:
        for x in (m if isinstance(m,(list,tuple)) else [m]): data.materials.append(x)
    N[0]+=0 if HOLD[0] else 1; o.pass_index=N[0]+{'':0,'bg':10000,'mid':5000}[TAG[0]]
    if isinstance(data,bpy.types.Mesh) and smooth: data.shade_smooth()
    if bevel:
        b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=.6
        if isinstance(data,bpy.types.Mesh): data.shade_smooth(); 
        w=o.modifiers.new('w','WEIGHTED_NORMAL'); w.keep_sharp=False
    return o
def mesh(v,f): 
    m=bpy.data.meshes.new('m'); m.from_pydata(v,[],f); m.update(); return m
def box(loc,size,m,bevel=.006,rot=(0,0,0)):
    x,y,z=[a/2 for a in size]
    v=[(a*x,b*y,c*z) for a in(-1,1) for b in(-1,1) for c in(-1,1)]
    f=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    return add(mesh(v,f),m,loc,rot,bevel=min(bevel,min(x,y,z)*.8))
def lathe(prof,m,loc=(0,0,0),rot=(0,0,0),n=40,s=(1,1,1),smooth=True,bevel=0):
    v=[];f=[]
    for r,z in prof:
        for i in range(n): a=i/n*math.tau; v.append((max(r,1e-5)*math.cos(a),max(r,1e-5)*math.sin(a),z))
    for j in range(len(prof)-1):
        for i in range(n): k=(i+1)%n; f.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
    f.append(tuple(range(n))[::-1]); f.append(tuple((len(prof)-1)*n+i for i in range(n)))
    return add(mesh(v,f),m,loc,rot,s,smooth=smooth,bevel=bevel)
def cyl(a,b,r,m,r2=None,n=28,bevel=.004):
    a,b=Vector(a),Vector(b); d=b-a; r2=r if r2 is None else r2
    q=d.to_track_quat('Z','Y').to_euler()
    return lathe([(r,0),(r2,d.length)],m,a,[math.degrees(x) for x in q],n=n,smooth=False,bevel=bevel)
def ball(loc,r,m,s=(1,1,1),rot=(0,0,0),n=32):
    p=[(r*math.sin(i/20*math.pi),-r*math.cos(i/20*math.pi)) for i in range(21)]
    return lathe(p,m,loc,rot,n=n,s=s)
def torus(loc,R,r,m,rot=(0,0,0),n=48,k=12,arc=1.0):
    v=[];f=[]; N_=n if arc==1 else n+1
    for i in range(N_):
        a=i/n*math.tau*arc
        for j in range(k): b=j/k*math.tau; v.append(((R+r*math.cos(b))*math.cos(a),(R+r*math.cos(b))*math.sin(a),r*math.sin(b)))
    for i in range(n):
        if arc!=1 and i>=n: break
        for j in range(k): f.append((i*k+j,(i+1)%N_*k+j,(i+1)%N_*k+(j+1)%k,i*k+(j+1)%k))
    return add(mesh(v,f),m,loc,rot,smooth=True)
def tube(pts,r,m,radii=None,res=12):
    c=bpy.data.curves.new('c','CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=6; c.resolution_u=res; c.use_fill_caps=True
    s=c.splines.new('BEZIER'); s.bezier_points.add(len(pts)-1)
    for i,p in enumerate(pts):
        b=s.bezier_points[i]; b.co=p; b.handle_left_type=b.handle_right_type='AUTO'
        if radii: b.radius=radii[i]
    return add(c,m)
def poly(pts,depth,m,loc=(0,0,0),rot=(0,0,0),bevel=0,side=None,holes=()):
    """A shape in x and z, facing -y, with its front at loc and going back by depth."""
    c=bpy.data.curves.new('p','CURVE'); c.dimensions='2D'; c.fill_mode='BOTH'; c.extrude=depth/2-bevel; c.bevel_depth=bevel; c.bevel_resolution=2
    for q in (pts,)+tuple(holes):
        s=c.splines.new('POLY'); s.points.add(len(q)-1); s.use_cyclic_u=True
        for i,p in enumerate(q): s.points[i].co=(p[0],p[1],0,1)
    o=bpy.data.objects.new('t',c); bpy.context.scene.collection.objects.link(o); dg=bpy.context.evaluated_depsgraph_get(); d=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o)
    d.materials.clear(); d.materials.append(m)
    if side is not None:
        d.materials.append(side)
        for p in d.polygons: p.material_index=0 if abs(p.normal.z)>.9 else 1
    d.transform(Matrix.Rotation(math.pi/2,4,'X')@Matrix.Translation((0,0,-depth/2)))
    return add(d,None,loc,rot)
def text(s,size,m,loc,rot=(0,0,0),font='Bangers-Regular.ttf',depth=.02,bevel=0,side=None,gap=1,offset=0):
    c=bpy.data.curves.new('t','FONT'); c.body=s; c.size=size; c.font=bpy.data.fonts.load(F+font,check_existing=True); c.align_x='CENTER'; c.align_y='CENTER'; c.extrude=depth/2; c.bevel_depth=bevel; c.space_character=gap; c.offset=offset
    o=bpy.data.objects.new('t',c); bpy.context.scene.collection.objects.link(o); dg=bpy.context.evaluated_depsgraph_get(); d=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o)
    d.materials.clear(); d.materials.append(m)
    if side is not None:
        d.materials.append(side)
        for p in d.polygons: p.material_index=0 if abs(p.normal.z)>.9 else 1
    d.transform(Matrix.Rotation(math.pi/2,4,'X'))
    return add(d,None,loc,rot)
def circle(r,n=40,sx=1,sz=1,a0=0,a1=360,c=(0,0)): return [(c[0]+r*sx*math.cos(math.radians(a0+(a1-a0)*i/(n if a1-a0==360 else n-1))),c[1]+r*sz*math.sin(math.radians(a0+(a1-a0)*i/(n if a1-a0==360 else n-1)))) for i in range(n)]
def star(R,r,n,jit=0,rnd=random): return [((R if i%2==0 else r)*(1+rnd.uniform(-jit,jit))*math.sin(i*math.pi/n),(R if i%2==0 else r)*(1+rnd.uniform(-jit,jit))*math.cos(i*math.pi/n)) for i in range(2*n)]
def rect(w,h,c=(0,0)): return [(c[0]-w/2,c[1]-h/2),(c[0]+w/2,c[1]-h/2),(c[0]+w/2,c[1]+h/2),(c[0]-w/2,c[1]+h/2)]
def lin(h):
    if not isinstance(h,str): return tuple(h)
    v=[int(h[i:i+2],16)/255 for i in(0,2,4)]; return tuple(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in v)
MATS={}
def mat(col,rough=.5,metal=0,coat=0,glow=0,bump=0,scale=60,wear=0,sheen=0,sub=0,var=0):
    k=(col,rough,metal,coat,glow,bump,scale,wear,sheen,sub,var)
    if k in MATS: return MATS[k]
    m=bpy.data.materials.new('m'); m.use_nodes=True; t=m.node_tree; L=t.links; nd=t.nodes
    if not any(x.type=='BSDF_PRINCIPLED' for x in nd):
        nd.clear(); b=nd.new('ShaderNodeBsdfPrincipled'); out=nd.new('ShaderNodeOutputMaterial'); L.new(b.outputs[0],out.inputs[0])
    b=[x for x in nd if x.type=='BSDF_PRINCIPLED'][0]; c=lin(col); I=b.inputs
    I['Base Color'].default_value=(*c,1); I['Roughness'].default_value=rough; I['Metallic'].default_value=metal; I['Coat Weight'].default_value=coat; I['Coat Roughness'].default_value=.08
    if sheen: I['Sheen Weight'].default_value=sheen
    if sub: I['Subsurface Weight'].default_value=sub; I['Subsurface Radius'].default_value=(.05,.03,.02)
    if glow: I['Emission Color'].default_value=(*c,1); I['Emission Strength'].default_value=glow
    if bump or wear or var:
        tc=nd.new('ShaderNodeNewGeometry')
        n=nd.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=scale; n.inputs['Detail'].default_value=6; L.new(tc.outputs['Position'],n.inputs['Vector'])
        if bump: bp=nd.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.004; L.new(n.outputs[0],bp.inputs['Height']); L.new(bp.outputs[0],I['Normal'])
        if var:
            r=nd.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value=.3; r.inputs['From Max'].default_value=.7; r.inputs['To Min'].default_value=1-var; r.inputs['To Max'].default_value=1+var; L.new(n.outputs[0],r.inputs[0])
            h=nd.new('ShaderNodeHueSaturation'); h.inputs['Color'].default_value=(*c,1); L.new(r.outputs[0],h.inputs['Value']); L.new(h.outputs[0],I['Base Color'])
        if wear:
            n2=nd.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=9; n2.inputs['Detail'].default_value=12; n2.inputs['Roughness'].default_value=.72; L.new(tc.outputs['Position'],n2.inputs['Vector'])
            edge=nd.new('ShaderNodeBevel'); edge.inputs['Radius'].default_value=.018; edge.samples=4
            dot=nd.new('ShaderNodeVectorMath'); dot.operation='DOT_PRODUCT'; L.new(edge.outputs[0],dot.inputs[0]); L.new(tc.outputs['Normal'],dot.inputs[1])
            e=nd.new('ShaderNodeMapRange'); e.inputs['From Min'].default_value=1; e.inputs['From Max'].default_value=.8; L.new(dot.outputs['Value'],e.inputs[0])
            ad=nd.new('ShaderNodeMath'); ad.operation='MULTIPLY_ADD'; L.new(e.outputs[0],ad.inputs[0]); ad.inputs[1].default_value=.22; L.new(n2.outputs[0],ad.inputs[2])
            st=nd.new('ShaderNodeMapRange'); st.inputs['From Min'].default_value=.71-wear*.05; st.inputs['From Max'].default_value=.73-wear*.05; L.new(ad.outputs[0],st.inputs[0])
            mx=nd.new('ShaderNodeMix'); mx.data_type='RGBA'; L.new(st.outputs[0],mx.inputs[0]); mx.inputs[6].default_value=(*c,1); mx.inputs[7].default_value=(.42,.40,.37,1); L.new(mx.outputs[2],I['Base Color'])
            m2=nd.new('ShaderNodeMapRange'); L.new(st.outputs[0],m2.inputs[0]); m2.inputs['To Min'].default_value=metal; m2.inputs['To Max'].default_value=1; L.new(m2.outputs[0],I['Metallic'])
    MATS[k]=m; return m
def lamp(kind,loc,e,col='ffffff',size=.1,to=None,angle=None):
    l=bpy.data.lights.new('l',kind); l.energy=e; l.color=lin(col)
    if kind=='SUN': l.angle=math.radians(angle or 1)
    elif kind=='AREA': l.size=size
    else: l.shadow_soft_size=size
    if kind=='SPOT' and angle: l.spot_size=math.radians(angle); l.spot_blend=.6
    o=bpy.data.objects.new('l',l); o.location=loc; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler=(Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    return o
def camera(loc,to,fov):
    c=bpy.data.cameras.new('c'); c.angle=math.radians(fov); o=bpy.data.objects.new('c',c); o.location=loc; o.rotation_euler=(Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera=o
    bpy.context.view_layer.update(); return o
def world(col,strength=1,top=None):
    w=bpy.data.worlds.new('w'); bpy.context.scene.world=w; w.use_nodes=True; nd=w.node_tree.nodes; L=w.node_tree.links; nd.clear(); b=nd.new('ShaderNodeBackground'); o=nd.new('ShaderNodeOutputWorld'); L.new(b.outputs[0],o.inputs[0]); b.inputs[0].default_value=(*lin(col),1); b.inputs[1].default_value=strength
    if top:
        g=nd.new('ShaderNodeNewGeometry'); s=nd.new('ShaderNodeSeparateXYZ'); L.new(g.outputs['Incoming'],s.inputs[0]); r=nd.new('ShaderNodeValToRGB'); mr=nd.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value=0; mr.inputs['From Max'].default_value=-.5; L.new(s.outputs[2],mr.inputs[0]); L.new(mr.outputs[0],r.inputs[0])
        e=r.color_ramp.elements; e[0].color=(*lin(col),1); e[1].color=(*lin(top[-1]),1)
        for i,t in enumerate(top[:-1]): x=e.new((i+1)/len(top)); x.color=(*lin(t),1)
        L.new(r.outputs[0],b.inputs[0])
def render(path,size,samples,denoise=True,view='AgX',look=None,exposure=0,exr=False):
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=samples; s.cycles.use_denoising=denoise; s.cycles.max_bounces=6; s.cycles.device='CPU'; s.render.resolution_x,s.render.resolution_y=size; s.render.resolution_percentage=100; s.view_settings.view_transform=view; s.view_settings.exposure=exposure
    if look: s.view_settings.look=look
    s.render.filepath=path
    if exr:
        try: s.render.image_settings.media_type='MULTI_LAYER_IMAGE'
        except Exception: pass
        s.render.image_settings.file_format='OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth='32'
    else:
        try: s.render.image_settings.media_type='IMAGE'
        except Exception: pass
        s.render.image_settings.file_format='PNG'
    bpy.ops.render.render(write_still=True)
def project(p,size):
    from bpy_extras.object_utils import world_to_camera_view as f
    v=f(bpy.context.scene,bpy.context.scene.camera,Vector(p)); return v.x*size[0],(1-v.y)*size[1]

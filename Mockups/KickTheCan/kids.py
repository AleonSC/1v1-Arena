"""The two kids, the can, the dog and the street. Every style brings its own material: STYLE[0](color)."""
import sys, os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'../Carnival'))
from kit import *
STYLE=[mat]
def M(c,**k): return STYLE[0](c,**k)
def clay(c,k=1,rough=.52):
    key=('clay',c,k,rough)
    if key in MATS: return MATS[key]
    m=bpy.data.materials.new('clay'); m.use_nodes=True; t=m.node_tree; nd=t.nodes; L=t.links; nd.clear()
    b=nd.new('ShaderNodeBsdfPrincipled'); o=nd.new('ShaderNodeOutputMaterial'); L.new(b.outputs[0],o.inputs[0]); I=b.inputs
    I['Roughness'].default_value=rough; I['Subsurface Weight'].default_value=.12; I['Subsurface Radius'].default_value=(.04,.025,.02)
    g=nd.new('ShaderNodeTexCoord'); P=g.outputs['Object']
    lo=nd.new('ShaderNodeTexNoise'); lo.inputs['Scale'].default_value=7; lo.inputs['Detail'].default_value=2; L.new(P,lo.inputs['Vector'])
    pr=nd.new('ShaderNodeTexWave'); pr.wave_type='RINGS'; pr.inputs['Scale'].default_value=17; pr.inputs['Distortion'].default_value=9; pr.inputs['Detail Scale'].default_value=1.1; L.new(P,pr.inputs['Vector'])
    pa=nd.new('ShaderNodeTexNoise'); pa.inputs['Scale'].default_value=4.5; L.new(P,pa.inputs['Vector']); r=nd.new('ShaderNodeMapRange'); r.inputs[1].default_value=.52; r.inputs[2].default_value=.62; L.new(pa.outputs[0],r.inputs[0])
    mu=nd.new('ShaderNodeMath'); mu.operation='MULTIPLY'; L.new(pr.outputs[1],mu.inputs[0]); L.new(r.outputs[0],mu.inputs[1])
    b1=nd.new('ShaderNodeBump'); b1.inputs['Strength'].default_value=.55*k; b1.inputs['Distance'].default_value=.05; L.new(lo.outputs[0],b1.inputs['Height'])
    b2=nd.new('ShaderNodeBump'); b2.inputs['Strength'].default_value=.35*k; b2.inputs['Distance'].default_value=.004; L.new(mu.outputs[0],b2.inputs['Height']); L.new(b1.outputs[0],b2.inputs['Normal']); L.new(b2.outputs[0],I['Normal'])
    h=nd.new('ShaderNodeHueSaturation'); h.inputs['Color'].default_value=(*lin(c),1); v=nd.new('ShaderNodeMapRange'); v.inputs[1].default_value=.3; v.inputs[2].default_value=.7; v.inputs[3].default_value=.86; v.inputs[4].default_value=1.12; L.new(lo.outputs[0],v.inputs[0]); L.new(v.outputs[0],h.inputs['Value']); L.new(h.outputs[0],I['Base Color'])
    MATS[key]=m; return m
def shoe(p,rot,c,s=1):
    with at(p,rot,s):
        ball((0,.06,.0),.1,M(c),(.82,1.5,.72)); ball((0,-.04,.045),.085,M(c),(.85,1.05,1.0))
        lathe([(.088,0),(.094,.018),(.088,.036)],M('f2ecdf'),(0,.045,-.082),(0,0,0),s=(.92,1.75,1)); ball((0,.165,-.02),.066,M('f2ecdf'),(1.05,.7,.75))
        for i in range(7): y=-.075+i*.04; box((0,y,-.084),(.15*math.sqrt(max(.1,1-((y-.045)/.17)**2)),.02,.016),M(c),.005)
        for i in range(3): tube([(-.04,.05+i*.035,.066-i*.012),(0,.052+i*.035,.082-i*.013),(.04,.05+i*.035,.066-i*.012)],.0085,M('f7f3ea'))
def kid(loc,yaw,legs,arms,shirt,pants,skin,hair,hat,sole,hip=.56,lean=(0,0),turn=(0,0,0),face='grin',hr=.27,s=1,fat=1,look=(0,0)):
    """Faces +y. legs: (knee, ankle, (pitch,roll,yaw)); arms: (elbow, hand) from the hip."""
    S=M(skin); C=M(shirt); W_=M('f6f1e6'); K=M('17120f')
    with at(loc,(0,0,yaw),s):
        for i,(kn,an,ro) in enumerate(legs):
            q=i*2-1; h=(q*.085,0,hip-.02); k_=Vector(kn); a_=Vector(an); mid=k_.lerp(a_,.5)
            tube([h,kn,an],.052*fat,S); hv=Vector(h); tube([h,tuple(hv.lerp(k_,.5)),tuple(hv.lerp(k_,.92))],.088*fat,M(pants),radii=[1,1.02,1.12])
            tube([tuple(k_.lerp(a_,.55)),tuple(k_.lerp(a_,.8)),an],.06*fat,W_); u=(k_-a_).normalized(); e=u.to_track_quat('Z','Y').to_euler(); torus(tuple(k_.lerp(a_,.62)),.056*fat,.012,C,tuple(math.degrees(x) for x in e))
            shoe(an,ro,sole,1.12)
        with at((0,0,hip),(-lean[0],lean[1],0)):
            lathe([(.07,-.12),(.17,-.1),(.2,-.02),(.195,.03)],M(pants),s=(1,.85,1))
            lathe([(.12,-.03),(.205,.0),(.212,.08),(.2,.2),(.165,.34),(.09,.42),(.06,.44)],C,s=(1,.82,1)); torus((0,0,.43),.075,.022,W_)
            cyl((0,0,.4),(0,0,.52),.055,S)
            for i,(el,ha) in enumerate(arms):
                q=i*2-1; sh=Vector((q*.15,0,.34)); el=Vector(el); ha=Vector(ha)
                tube([tuple(sh),tuple(el),tuple(ha)],.043*fat,S); tube([tuple(sh),tuple(sh.lerp(el,.5)),tuple(sh.lerp(el,.8))],.075*fat,C,radii=[1,1.05,1.12]); ball(tuple(sh),.08*fat,C)
                ball(tuple(ha),.066*fat,S,(1,1,.95)); d=(ha-el).normalized()
                for f in (-1,0,1): p=ha+d*.055+Vector((0,0,f*.034)); ball(tuple(p),.027*fat,S)
            with at((0,0,.44+hr*.95),turn): head(hr,S,skin,hair,hat,shirt,face,look)
def head(r,S,skin,hair,hat,col,face,look):
    H=M(hair); K=M('17120f'); W_=M('fbf8f0'); C=M(col)
    with at(s=r/.27):
        ball((0,0,0),.27,S,(1,.97,.96)); [ball((q*.268,-.01,-.02),.06,S,(.5,1,1.1)) for q in (-1,1)]
        lathe([(.28*math.sin(math.radians(a)),.28*math.cos(math.radians(a))) for a in range(118,-1,-8)],H,(0,-.03,.015),(26,0,0))
        if hat=='cap':   # back to front
            lathe([(.293*math.sin(math.radians(a)),.27*math.cos(math.radians(a))) for a in range(90,-1,-6)],C,(0,-.01,.07),(8,0,0)); poly(circle(.21,24,1,.85,0,180),.03,C,(0,-.2,.085),(-90,0,180),bevel=.008); ball((0,-.03,.345),.03,C)
            for i in range(4): ball((-.1+i*.065,.236,.098),.036,H,(1,.7,1.1),(0,-18,0))
        if hat=='beanie':
            lathe([(.298*math.sin(math.radians(a)),.29*math.cos(math.radians(a))) for a in range(90,-1,-6)],C,(0,-.01,.07),(7,0,0)); torus((0,.0,.085),.28,.036,W_,(-7,0,0)); ball((0,-.05,.4),.07,W_)
            for i in range(5): ball((-.15+i*.075,.2-abs(i-2)*.012,.05),.045,H,(1,.7,1.2))
        lx,lz=look
        for q in (-1,1):
            ball((q*.092,.215,.0),.07,W_,(.92,.55,1.15)); ball((q*.092+lx*.028,.25,lz*.028),.03,K,(1,.45,1.15)); ball((q*.092+lx*.028+.01,.263,lz*.028+.013),.008,W_)
            up=.03 if face!='sly' else 0; tube([(q*.15,.215,.09+up+(.03 if face=='sly' else 0)),(q*.095,.24,.105+up),(q*.04,.25,.085+up-(.02 if face=='sly' else 0))],.014,H)
        ball((0,.275,-.055),.032,S,(1.1,1,.9))
        if face=='grin':
            lathe([(.001,-.02),(.085,-.01),(.09,.005),(.001,.02)],M('5a1512'),(0,.232,-.13),(-70,0,0),s=(1,.62,1)); box((0,.252,-.105),(.12,.02,.026),W_,.008,(20,0,0)); ball((0,.24,-.158),.035,M('e0655a'),(1.1,.5,.6))
        elif face=='sly': tube([(-.1,.225,-.105),(-.02,.258,-.13),(.07,.24,-.105),(.115,.215,-.07)],.014,M('5a1512'))
        elif face=='oh': ball((0,.24,-.135),.045,M('5a1512'),(1,.4,1.2))
        for q in (-1,1): ball((q*.155,.185,-.075),.04,M('e88a78') ,(1,.35,.7),(0,0,-q*38))
def canmesh(r,h,m,dent=(),n=96,k=24):
    v=[];f=[];uv=[]
    for j in range(k+1):
        for i in range(n+1):
            a=i/n*math.tau; z=j/k*h; R=r
            for (da,dz,dr,dd) in dent:
                x=((a-da+math.pi)%math.tau-math.pi)*r; q=math.hypot(x,z-dz)/dr
                if q<1: R-=dd*(1-q*q)**2
            v.append((R*math.cos(a),R*math.sin(a),z)); uv.append((i/n,j/k))
    for j in range(k):
        for i in range(n): f.append((j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i))
    d=mesh(v,f); l=d.uv_layers.new()
    for p in d.polygons:
        for li in p.loop_indices: l.data[li].uv=uv[d.loops[li].vertex_index]
    return add(d,m,smooth=True)
def image(path,rough=.4,metal=0,coat=0,bump=None):
    m=bpy.data.materials.new('i'); m.use_nodes=True; t=m.node_tree; nd=t.nodes; L=t.links; nd.clear(); b=nd.new('ShaderNodeBsdfPrincipled'); o=nd.new('ShaderNodeOutputMaterial'); L.new(b.outputs[0],o.inputs[0])
    i=nd.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(os.path.abspath(path)); L.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; b.inputs['Coat Weight'].default_value=coat
    if bump:
        j=nd.new('ShaderNodeTexImage'); j.image=bpy.data.images.load(os.path.abspath(bump)); j.image.colorspace_settings.name='Non-Color'; p=nd.new('ShaderNodeBump'); p.inputs['Strength'].default_value=.9; p.inputs['Distance'].default_value=.012; L.new(j.outputs[0],p.inputs['Height']); L.new(p.outputs[0],b.inputs['Normal'])
    return m
def label(path,name='BEANS'):
    from PIL import Image, ImageDraw, ImageFont
    im=Image.new('RGB',(2048,700),(62,142,72)); d=ImageDraw.Draw(im); d.rectangle((0,0,2048,90),fill=(246,232,196)); d.rectangle((0,610,2048,700),fill=(246,232,196)); d.rectangle((0,90,2048,106),fill=(232,168,40)); d.rectangle((0,594,2048,610),fill=(232,168,40))
    f=ImageFont.truetype(F+'Bangers-Regular.ttf',250); g=ImageFont.truetype(F+'Bangers-Regular.ttf',62)
    for x in (341,1024,1707):
        d.ellipse((x-300,175,x+300,525),fill=(250,240,212)); d.ellipse((x-280,190,x+280,510),outline=(232,168,40),width=8); d.text((x,345),name,font=f,fill=(48,40,30),anchor='mm'); d.text((x,50),'NET WT. 15 OZ',font=g,fill=(62,142,72),anchor='mm')
    im.save(path)
def can(r,h,m,metal,dent=((-1.2,.5,.6,.16),),lid=True):
    canmesh(r,h,m,[(a,z*h,q*h,d*r) for a,z,q,d in dent])
    for z in (0,h): torus((0,0,z),r*1.01,r*.055,metal)
    lathe([(r*.98,h*.97),(r*.9,h*.965),(r*.88,h*.98),(r*.5,h*.98),(r*.48,h*.97)],metal); lathe([(r*.98,h*.0),(r*.98,h*.03)],metal)
def peel(loc,yaw=0,s=1,c='f6c927'):
    with at(loc,(0,0,yaw),s):
        cyl((0,0,.14),(.012,0,.2),.018,M('7a5a1e')); ball((0,0,.12),.045,M(c),(1,1,1.1))
        for i in range(4):
            a=i*math.pi/2+.35; x,y=math.cos(a),math.sin(a); tube([(0,0,.13),(x*.09,y*.09,.1),(x*.17,y*.17,.028),(x*.27,y*.27,.022)],.036,M(c),radii=[1,1.15,1.05,.45]); tube([(x*.07,y*.07,.085),(x*.15,y*.15,.012),(x*.24,y*.24,.008)],.03,M('fff0b8'),radii=[1,1,.4])
def dog(loc,yaw,s=1,c='c98a4b'):
    A,B=M(c),M('f4e6cd'); K=M('17120f')
    with at(loc,(0,0,yaw),s):
        tube([(0,-.28,.42),(0,0,.40),(0,.27,.47)],.15,A,radii=[.95,.9,1.1]); ball((0,.2,.36),.12,B,(.8,1,.8))
        for x,y,fy,fz in ((-.09,.26,.56,.2),(.09,.26,.62,.3),(-.09,-.3,-.58,.12),(.09,-.3,-.5,.05)): tube([(x,y,.36),(x,(y+fy)/2,(.36+fz)/2-.02),(x,fy,fz)],.05,A,radii=[1.2,.9,.9]); ball((x,fy+.02,fz),.06,B,(.9,1.25,.8))
        tube([(0,-.38,.5),(0,-.5,.66),(0,-.46,.84)],.045,A,radii=[1,1,.6])
        with at((0,.44,.7),(6,0,0)):
            ball((0,0,0),.2,A,(1,1,.95)); ball((0,.17,-.05),.115,B,(1,1.2,.8)); ball((0,.31,-.0),.04,K,(1.2,.8,.9)); ball((0,.2,-.125),.075,M('5a1512'),(.8,1.2,.45)); tube([(0,.2,-.14),(.03,.27,-.18),(.07,.27,-.26)],.03,M('ee7a78'))
            for q in (-1,1): ball((q*.075,.165,.075),.05,M('fbf8f0'),(1,.6,1.1)); ball((q*.07,.195,.078),.024,K,(1,.5,1)); tube([(q*.13,-.03,.13),(q*.25,-.08,.16),(q*.31,-.14,.05)],.055,M('8a5528'),radii=[.9,1.1,.8])
            torus((0,-.07,-.16),.13,.026,M('3e8e48'),(28,0,0))
def house(x,y,yaw,wall,roof,w=3,d=2.4,h=1.7,door='b5533c',s=1,lit=True,garage=False):
    W_=M('f7efdd')
    with at((x,y,0),(0,0,yaw),s):
        box((0,0,h/2),(w,d,h),M(wall),.05)
        g=add(mesh([(-w/2,-d/2,h),(w/2,-d/2,h),(0,-d/2,h+w*.36),(-w/2,d/2,h),(w/2,d/2,h),(0,d/2,h+w*.36)],[(0,1,2),(4,3,5),(0,2,5,3),(1,4,5,2),(0,3,4,1)]),M(wall))
        L=math.hypot(w/2+.25,(w/2+.25)*.72); a=math.degrees(math.atan(.72))
        for q in (-1,1): box((q*(w/2+.25)/2,-.05,h+w*.36-(w/2+.25)*.36+.05),(L,d+.35,.12),M(roof),.04,(0,q*a,0))
        gl=mat('ffd27a',.4,glow=2.2) if lit else M('9fc6d8')
        def win(X,Z,ww=.55,hh=.6):
            box((X,-d/2-.02,Z),(ww+.14,.07,hh+.14),W_,.02); box((X,-d/2-.05,Z),(ww,.03,hh),gl,.005); box((X,-d/2-.07,Z),(.04,.03,hh),W_,.005); box((X,-d/2-.07,Z),(ww,.03,.04),W_,.005)
        if garage: box((w*.2,-d/2-.02,.55),(w*.48,.07,1.1),W_,.02); [box((w*.2,-d/2-.06,.16+i*.26),(w*.45,.03,.22),M('e4dac4'),.015) for i in range(4)]; DX=-w*.3
        else: DX=0; win(-w*.3,h*.52); win(w*.3,h*.52)
        box((DX,-d/2-.02,.5),(.56,.07,1.02),W_,.02); box((DX,-d/2-.05,.49),(.44,.05,.94),M(door),.02); ball((DX+.15,-d/2-.09,.48),.03,M('f0c23c')); box((DX,-d/2-.2,.05),(.8,.4,.1),M('b9b1a3'),.02)
        win(0,h+w*.13,.4,.4)
        box((w*.28,.3,h+w*.3),(.28,.28,.8),M('a8573f'),.02)
def tree(x,y,s=1,c='4f9a45',rnd=random):
    with at((x,y,0),s=s):
        tube([(0,0,0),(.04,0,.7),(0,0,1.4)],.11,M('7a5233'),radii=[1.3,.9,.8])
        for i in range(9): a=i*2.4; r=.45*math.sqrt(i/9); ball((r*math.cos(a)*1.2,r*math.sin(a)*1.2,1.75+rnd.uniform(-.25,.45)*(1-r)),.42*rnd.uniform(.85,1.1),M(c))
def fence(x0,x1,y,c='f7efdd'):
    n=int((x1-x0)/.2)
    for i in range(n): X=x0+i*.2; poly([(-.065,0),(.065,0),(.065,.5),(0,.6),(-.065,.5)],.035,M(c),(X,y,0),(0,(i*37%7-3)*.8,0),bevel=.006)
    for z in (.16,.4): box(((x0+x1)/2,y+.04,z),(x1-x0,.03,.05),M(c),.008)
def bin_(x,y,s=1,c='8d9a9c'):
    with at((x,y,0),s=s):
        lathe([(.2,0),(.25,.62),(.26,.64)],M(c)); [torus((0,0,z),.212+.05*z,.014,M(c)) for z in (.12,.3,.48)]; lathe([(.275,0),(.27,.04),(.12,.12),(.001,.13)],M(c),(0,.02,.65),(7,0,0)); torus((0,.02,.79),.05,.013,M(c),(90,0,0))
RED,BLUE='d8261c','1f55d0'
KICK=[((-.09,.07,.3),(-.1,-.02,.09),(0,0,8)),((.09,.30,.56),(.09,.60,.66),(38,0,0))]

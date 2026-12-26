from common import *
import kit, sys, json
def G(v): return mat((v,v,v),1)
PAL={}
def start(seed=7):
    clear(); PAL.update(RED=mat((.80,.03,.02),1),BLUE=mat((.02,.13,.75),1)); return random.Random(seed)
@contextlib.contextmanager
def tag(t):
    o=TAG[0]; TAG[0]=t
    try: yield
    finally: TAG[0]=o
def say(*a,**k):
    kit.HOLD[0]=True; text(*a,**k); kit.HOLD[0]=False
def tris(p,q=(0,0,1)):
    e=Vector(p).to_track_quat('Y','Z').to_euler(); return tuple(math.degrees(x) for x in e)
def glove(p,r=.078,up=(0,0,1),open_=True):
    """A white glove at p. up: where the fingers point."""
    u=Vector(up).normalized(); e=u.to_track_quat('Z','Y').to_euler()
    with at(p,tuple(math.degrees(x) for x in e)):
        with one():
            ball((0,0,0),r,G(.9),(1.05,.7,1))
            for k in (-1,0,1): ball((k*r*.72,0,r*(1.05 if open_ else .55)),r*.40,G(.9),(.95,1,1.9 if open_ else 1.1),(0,k*22,0))
            ball((-r*1.05,0,r*.1),r*.38,G(.9),(1,1,1.6),(0,-62,0)); torus((0,0,-r*.95),r*.62,r*.24,G(.9))
def pistol(p,aim,s=1.5,side=1):
    with at(p,tris(aim)):
        with one():
            ball((0,-.13,-.045),.082,G(.9),(.95,1.1,1.1)); ball((side*.05,-.06,.035),.034,G(.9),(.8,1.7,.8))
            for f in range(3): ball((side*-.028,-.085,-.02-f*.048),.038,G(.9),(1.35,1.2,.72))
            torus((0,-.2,-.10),.06,.022,G(.9),(-62,0,0))
        with at(s=s): gun(G(.36),G(.012),G(.012),G(.58),fat=1.4)
        return tuple(W[-1]@Vector((0,.40*s,.06*s)))
def bang(p,aim,R=.26,rnd=random):
    """A muzzle flash, turned to the camera."""
    c=bpy.context.scene.camera; e=((c.location-Vector(p)).to_track_quat('-Y','Z').to_euler())
    with at(p,tuple(math.degrees(x) for x in e)): poly(star(R,R*.42,8,.22,rnd),.006,G(.012),(0,.03,0)); poly(star(R*.85,R*.36,8,.2,rnd),.006,G(.9),(0,0,0))
def board(p,fn,s=1,roll=0):
    """Something flat, turned to the camera."""
    c=bpy.context.scene.camera; e=((c.location-Vector(p)).to_track_quat('-Y','Z').to_euler())
    with at(p,tuple(math.degrees(x) for x in e),s):
        with at(rot=(0,roll,0)): fn()
def head(c,hat,face,skin=.82,hair=.012):
    K,WH,S=G(.012),G(.9),G(skin)
    with one():
        ball((0,0,0),.25,S,(1,1,.95)); ball((0,.09,-.08),.2,S,(1.12,1,.75))
        for q in (-1,1): ball((q*.255,-.01,-.02),.07,S,(.45,1,1))
    if hat!='bald': lathe([(.252*math.sin(math.radians(a)),.252*math.cos(math.radians(a))) for a in range(128,0,-8)],G(hair),(0,-.035,.02),(14,0,0))
    if hat in ('cap','prop'):
        with one(): lathe([(.268*math.sin(math.radians(a)),.25*math.cos(math.radians(a))) for a in range(90,-1,-6)],c,(0,-.005,.06),(6,0,0)); poly(circle(.22,24,1,.8,0,180),.026,c,(0,.17,.115),(-76,0,0))
        ball((0,.01,.32),.032,K)
        if hat=='prop':
            cyl((0,.01,.33),(0,.01,.4),.01,K)
            with one(): [ball((q*.09,.01,.4),.09,WH,(1,.35,.16)) for q in (-1,1)]
    if hat=='boater':
        with one(): lathe([(.34,0),(.34,.025)],G(.6),(0,0,.17)); lathe([(.21,0),(.21,.15)],G(.6),(0,0,.19))
        lathe([(.216,0),(.216,.05)],K,(0,0,.2))
    if hat=='bowler':
        with one(): lathe([(.31,0),(.33,.03),(.31,.045)],G(.05),(0,0,.13)); ball((0,0,.17),.225,G(.05),(1,1,1.05))
        lathe([(.232,0),(.232,.045)],G(.6),(0,0,.18))
    if hat=='bow':
        with one(): [ball((q*.1,0,.29),.09,G(.6),(1.2,.6,.8),(0,q*18,0)) for q in (-1,1)]; ball((0,-.01,.28),.045,G(.6))
    if hat=='bun': ball((0,-.05,.31),.12,G(.7)); 
    e=1.15 if face=='scream' else 1
    for q in (-1,1):
        ball((q*.085,.222,.01),.07*e,WH,(.9,.4,1.35)); poly([(0,0)]+circle(.04 if face=='scream' else .045,22,.85,1.2,20,340),.004,K,(q*.082,.262,.01),(0,0,180-q*8))
        if face=='scream': tube([(q*.14,.2,.11),(q*.09,.225,.15),(q*.035,.235,.135)],.011,K)
    ball((0,.3,-.045),.042,K,(1.2,1,.9))
    if face=='scream':
        ball((0,.235,-.15),.1,K,(.85,.5,1.05)); ball((0,.275,-.195),.05,G(.45),(1,.4,.6)); box((0,.284,-.075),(.09,.012,.03),WH,.004)
    elif face=='grin': tube([(-.15,.2,-.09),(-.07,.262,-.145),(.07,.262,-.145),(.15,.2,-.09)],.012,K)
    else: tube([(-.1,.24,-.13),(0,.27,-.14),(.1,.24,-.13)],.011,K)
def stride(a,hip=.5,w=.1):
    """Legs of somebody who runs. a: which one is in front, -1 to 1."""
    o=[]
    for s in (-1,1):
        q=a*s
        o.append(((s*w,.20*q+.06,hip-.23),(s*w,.38*q,.09 if q>0 else .30),(18 if q>0 else -62)))
    return o
def person(loc,yaw=0,legs=None,arms=None,lean=(0,0),c=None,hat='cap',face='flat',hip=.5,s=1,skirt=0,turn=(0,0,0),gunhand=None,pants=.012,skin=.82,hair=.012,side=1,tie=True):
    """yaw 0: looks along +y. legs: [(knee, foot, pitch)] left and right, arms: [(elbow, hand, fingers)] from the hips. gunhand: 0 or 1, and arms[gunhand][2] is where it aims."""
    c=c or G(.4); K=G(pants); tip=None
    with at(loc,(0,0,yaw),s):
        legs=legs or stride(.0,hip)
        for i,(kn,ft,p) in enumerate(legs):
            q=i*2-1
            tube([(q*.09,0,hip-.02),kn,(ft[0],ft[1],ft[2]+.03)],.043,K)
            with at(ft,(p,0,-q*8)):
                with one(): ball((0,.05,-.005),.1,G(.07) if not c in PAL.values() else G(.62),(.85,1.65,.72)); ball((0,-.06,.02),.07,G(.07) if not c in PAL.values() else G(.62),(.95,1,1))
        with at((0,0,hip),(-lean[0],lean[1],0)):
            with one():
                if skirt: lathe([(.33,-.24),(.30,-.2),(.2,.05),(.17,.3),(.13,.45),(.06,.54)],c)
                else: lathe([(.09,-.1),(.19,-.04),(.235,.1),(.215,.28),(.16,.44),(.08,.53),(.06,.55)],c,s=(1,.88,1))
            if not skirt: lathe([(.07,-.14),(.17,-.11),(.225,.0),(.23,.03)],K,s=(1.02,.9,1))
            if tie: torus((0,0,.51),.095,.032,G(.9))
            with at((0,0,.79),turn): head(c,hat,face,skin,hair)
            arms=arms or [((-.3,.05,.3),(-.36,.12,.1),(0,0,-1)),((.3,.05,.3),(.36,.12,.1),(0,0,-1))]
            for i,(el,ha,fi) in enumerate(arms):
                q=i*2-1; sh=Vector((q*.16,0,.42)); d=(Vector(el)-sh); d=d.normalized()
                with one(): ball(tuple(sh),.082,c); cyl(tuple(sh),tuple(sh+d*.13),.075,c,.088)
                g=gunhand==i
                if g:
                    f=Vector(fi).normalized(); e=f.to_track_quat('Y','Z'); back=e@Vector((0,-.23,-.12)); w=Vector(ha)+back
                else: w=Vector(ha)-Vector(fi).normalized()*.07
                tube([tuple(sh+d*.08),el,tuple(w)],.034,G(.012))
                if g: tip=pistol(ha,fi,1.45,-q)
                else: glove(ha,.082,fi)
    return tip
def tent(x,y,R,h,a,b,z0=1.7,sag=0,flag=True,z=0,cone=True,n=16):
    with at((x,y,z)):
        for i in range(n):
            a0,a1=i/n*math.tau,(i+1)/n*math.tau; pt=lambda a_,r,q:(r*math.cos(a_),r*math.sin(a_),q); ring=[(R,z0),(R*.62,z0+(h-z0)*(.26-sag)),(R*.28,z0+(h-z0)*(.62-sag)),(.03,h)]
            v=[pt(a_,r,q) for r,q in ring for a_ in (a0,a1)]; f=[(2*k,2*k+1,2*k+3,2*k+2) for k in range(len(ring)-1)]; c=a if i%2 else b
            with one():
                add(mesh(v,f),c); add(mesh([pt(a0,R*.94,0),pt(a1,R*.94,0),pt(a1,R*.94,z0),pt(a0,R*.94,z0)],[(0,1,2,3)]),c)
                m=(a0+a1)/2; w=R*math.sin(math.pi/n)
                poly(circle(w,14,1,.9,180,360),.02,c,(R*math.cos(math.pi/n)*math.cos(m),R*math.cos(math.pi/n)*math.sin(m),z0+.02),(0,0,math.degrees(m)+90))
        if flag: cyl((0,0,h-.05),(0,0,h+.75),.03,G(.05)); poly([(0,0),(.6,.17),(0,.34)],.012,G(.12),(0,0,h+.38))
def sign(s,w,loc,rot=(0,0,0),size=.36,k=1):
    with at(loc,rot,k):
        poly([(-w/2-.22,-.2),(-w/2-.06,0),(-w/2-.22,.2),(w/2+.22,.2),(w/2+.06,0),(w/2+.22,-.2)],.05,G(.36)); poly(rect(w,.36),.02,G(.9),(0,-.025,0)); say(s,size,G(.012),(0,-.05,-.005),depth=.02)
def booth(x,y,yaw,w,name,inside=None,depth=1.6,h=2.5):
    with at((x,y,0),(0,0,yaw)):
        box((0,depth,1.5),(w,.06,3.0),G(.085),.0); n=int(w/.33)
        for i in range(n): box((-w/2+w/n*(i+.5),-.2,.44),(w/n,.03,.88),G(.2) if i%2 else G(.9),.004)
        box((0,-.1,.93),(w+.15,.5,.08),G(.58),.02)
        for s in (-1,1):
            box((s*w/2,depth/2,1.5),(.03,depth,3.0),G(.2),0)
            for i in range(9): lathe([(.08,0),(.08,.28)],G(.012) if i%2 else G(.9),(s*w/2,-.1,.28*i),n=20)
        A0,A1=(-.35,h),(.55,h+.6); ang=math.degrees(math.atan2(A1[1]-A0[1],A1[0]-A0[0])); L=math.hypot(A1[1]-A0[1],A1[0]-A0[0]); n=int(w/.4)|1; st=(w+.4)/n
        for i in range(n):
            X=-w/2-.2+st*(i+.5); c=G(.07) if i%2==0 else G(.9)
            with one(): box((X,(A0[0]+A1[0])/2,(A0[1]+A1[1])/2),(st*.995,L,.03),c,0,(ang,0,0)); poly(circle(st/2,20,1,.8,180,360),.025,c,(X,A0[0]-.02,A0[1]))
        sign(name,len(name)*.2+.3,(0,-.48,h+.42),(-8,-1.5,0),k=1.25)
        if inside: inside()
def ferris(x,y,z,R,yaw=-20):
    with at((x,y,z),(0,0,yaw)):
        torus((0,0,0),R,R*.028,G(.2),(90,0,0),n=72); torus((0,0,0),R*.7,R*.016,G(.26),(90,0,0),n=72)
        for i in range(12): a=i/12*math.tau; cyl((0,0,0),(R*math.cos(a),0,R*math.sin(a)),R*.011,G(.26)); lathe([(R*.04,-R*.12),(R*.11,-R*.09),(R*.12,0)],G(.25 if i%2 else .6),(R*math.cos(a),0,R*math.sin(a)-R*.06))
        ball((0,-.1,0),R*.11,G(.7))
        for q in (-1,1): cyl((0,-.4,0),(q*R*.55,-.4,-z),R*.04,G(.18))
def clouds(L):
    for x,y,z,r in L: 
        with one(): ball((x,y,z),r,G(.86),(1.3,.3,.7)); ball((x+r*1.1,y,z-r*.2),r*.7,G(.86),(1.3,.3,.7)); ball((x-r*1.1,y,z-r*.25),r*.6,G(.86),(1.3,.3,.7))
def bunting(a,b,n,sag,k=1):
    a,b=Vector(a),Vector(b); f=lambda t:a.lerp(b,t)-Vector((0,0,sag*4*t*(1-t))); tube([f(i/12) for i in range(13)],.012*k,G(.02)); d=(b-a); y=math.degrees(math.atan2(d.y,d.x))
    for i in range(n): p=f((i+.5)/n); poly([(-.13*k,0),(.13*k,0),(0,-.3*k)],.01,G(.9) if i%2 else G(.07),tuple(p),(0,0,y))
def ghost(p,s=1):
    def f():
        with one(): lathe(balloon_profile(.12),G(.9))
        torus((0,0,.17),.07,.012,G(.6),(20,0,0))
        for q in (-1,1):
            with one(): [ball((q*(.15+f_*.028),.02,.05-f_*.035),.05-f_*.006,G(.9),(1.35,.3,.6),(0,q*(-24+f_*12),0)) for f_ in range(3)]
            for a in (45,-45): box((q*.038,-.118,.03),(.045,.006,.011),G(.012),0,(0,a,0))
        tube([(-.03,-.118,-.035),(0,-.122,-.047),(.03,-.118,-.035)],.006,G(.012))
    board(p,f,s,10)
def photo(name,cam=None,q=1.0,size=(1600,900),sun=(1.1,1.9,3.6)):
    size=(int(size[0]*q)//2*2,int(size[1]*q)//2*2); world((1,1,1),.55); lamp('SUN',(0,0,5),2.6,to=tuple(Vector((0,0,5))+Vector(sun)-Vector((0,0,5))),angle=3)
    s=bpy.context.scene; vl=bpy.context.view_layer
    for n in ('normal','z','object_index','diffuse_color'): setattr(vl,'use_pass_'+n,True)
    s.cycles.filter_width=.01; s.cycles.pixel_filter_type='BOX'; render(name+'_a.exr',(size[0]*2,size[1]*2),1,denoise=False,exr=True)
    for n in ('normal','z','object_index','diffuse_color'): setattr(vl,'use_pass_'+n,False)
    vl.material_override=mat((.8,.8,.8),1); s.cycles.filter_width=1.5; s.cycles.max_bounces=2; render(name+'_l.exr',size,16 if q>=1 else 8,exr=True)

from common import *
import kit, sys
rnd=random.Random(7); clear()
def G(v): return mat((v,v,v),1)          # greys, as albedo
RED,BLUE=mat((.80,.03,.02),1),mat((.02,.13,.75),1)
K,D,M,S,L,WH=G(.012),G(.07),G(.2),G(.36),G(.58),G(.9)
W_=1.95
def say(*a,**k):
    kit.HOLD[0]=True; text(*a,**k); kit.HOLD[0]=False
# --- painted behind: no ink
TAG[0]='bg'
box((0,4,-.02),(60,40,.04),G(.33),0)
for x,y,h,a,b,R in ((-8.4,10.5,4.6,.30,.62,2.3),(-5.2,13,3.6,.4,.7,2.1),(5.2,14,3.4,.35,.66,2.1),(-11.5,15,4,.42,.6,2.3)):
    for i in range(16):
        a0,a1=i/16*math.tau,(i+1)/16*math.tau; pt=lambda a_,r,z:(x+r*math.cos(a_),y+r*math.sin(a_),z)
        add(mesh([pt(a0,R,1.7),pt(a1,R,1.7),pt(a1,.6,h-.9),pt(a0,.6,h-.9),pt(a0,.02,h),pt(a1,.02,h),pt(a0,R*.94,0),pt(a1,R*.94,0),pt(a1,R*.94,1.7),pt(a0,R*.94,1.7)],[(0,1,2,3),(3,2,5,4),(6,7,8,9)]),G(a if i%2 else b))
    cyl((x,y,h),(x,y,h+.6),.04,G(.2)); poly([(0,0),(.6,.15),(0,.3)],.01,G(.2),(x,y,h+.33))
with at((9.4,11.5,4.0),(0,0,-20)):
    torus((0,0,0),3.2,.09,G(.22),(90,0,0),n=72); torus((0,0,0),2.2,.05,G(.28),(90,0,0),n=72)
    for i in range(12):
        a=i/12*math.tau; cyl((0,0,0),(3.2*math.cos(a),0,3.2*math.sin(a)),.035,G(.28)); lathe([(.12,-.4),(.36,-.3),(.4,0)],G(.25 if i%2 else .6),(3.2*math.cos(a),0,3.2*math.sin(a)-.2))
    ball((0,-.1,0),.35,G(.7))
    for q in (-1,1): cyl((0,-.4,0),(q*1.8,-.4,-4.2),.13,G(.2))
for x,y,z,r in ((-6,20,8.4,1.2),(-4.8,20,8.0,1.0),(-7.3,20,8.0,.9),(7,20,9.6,1.0),(8.1,20,9.3,.8)): ball((x,y,z),r,G(.86),(1.2,.3,.8))
# --- midway: thin ink
TAG[0]='mid'
with at((-4.1,3.2,0),(0,-2,0)):
    box((0,0,1.72),(.62,.12,3.44),L,.05); box((0,-.07,1.7),(.15,.03,3.2),D,.02)
    for i in range(7): say(str(100*(i+1)),.15,K,(.2,-.075,.5+i*.4),depth=.01); box((-.2,-.075,.5+i*.4),(.12,.02,.04),K,0)
    lathe([(.36,0),(.3,.06),(.2,.24),(.09,.33)],S,(0,-.05,3.36))
    with one():
        for q in (-1,1): ball((q*.09,-.33,3.53),.055,WH,(.8,.4,1.2))
    for q in (-1,1): ball((q*.085,-.36,3.52),.024,K,(.8,.4,1.3))
with at((4.15,3.2,0),(0,2,0)):
    cyl((0,.3,0),(0,.3,3.2),.06,M); poly(rect(1.1,.8),.05,WH,(0,.1,3.15),bevel=.02); poly(rect(.42,.32),.02,K,(0,.08,3.05),holes=(rect(.34,.24),)); torus((0,-.14,2.88),.2,.022,D)
    for i in range(12): a=i/12*math.tau; cyl((.2*math.cos(a),-.14+.2*math.sin(a),2.88),(.12*math.cos(a+.4),-.14+.12*math.sin(a+.4),2.55),.008,WH,bevel=0)
# --- the booth
TAG[0]=''
with one(): box((0,1.62,1.9),(3.6,.06,1.76),G(.085),.02)
box((0,1.585,2.8),(3.7,.07,.07),S,.02); box((0,1.585,1.02),(3.7,.07,.07),S,.02)
for s in (-1,1):
    for i in range(6): box((s*2.02,-.1+i*.32,1.7),(.03,.315,2.1),M if i%2 else L,.004)
    for k,z in enumerate((1.45,2.12)):
        box((s*1.88,.95,z-.03),(.36,1.2,.035),D,.01)
        for j in range(3):
            c=[L,M,S,D,L,S][(j+k*3+(s>0)*2)%6]
            with at((s*1.87,.55+j*.4,z),(0,0,-s*28),1.05):
                with one():
                    ball((0,0,.15),.13,c,(1,.9,1.05)); ball((0,0,.37),.12,c)
                    for q in (-1,1): ball((q*.095,0,.47),.05,c); ball((q*.12,-.03,.2),.05,c); ball((q*.07,-.09,.05),.055,c)
                ball((0,-.1,.34),.055,WH); ball((0,-.15,.36),.02,K)
                for q in (-1,1): ball((q*.042,-.112,.415),.024,WH,(.8,.5,1.3)); ball((q*.04,-.124,.41),.011,K,(.8,.5,1.5))
for s in (-1,1):
    with at((s*W_,-.42,0),(0,s*1.2,0)):
        for i in range(11): lathe([(.085,0),(.085,.26)],K if i%2 else WH,(0,0,.26*i))
        ball((0,0,2.93),.12,S)
box((0,-.42,.93),(4.1,.5,.08),L,.03)
for i in range(12): box((-1.8+i*.327,-.62,.44),(.322,.03,.9),M if i%2 else WH,.006,(0,rnd.uniform(-1,1),0))
A0,A1=(-.62,2.5),(.32,3.12); ang=math.degrees(math.atan2(A1[1]-A0[1],A1[0]-A0[0])); Lg=math.hypot(A1[1]-A0[1],A1[0]-A0[0])
for i in range(11):
    x=-2.05+i*.41; c=D if i%2==0 else WH
    with one():
        box((x,(A0[0]+A1[0])/2,(A0[1]+A1[1])/2),(.408,Lg,.03),c,0,(ang,0,0))
        poly(circle(.204,24,1,-.0+.72+rnd.uniform(-.07,.07),180,360)+[(.204,.05),(-.204,.05)],.025,c,(x,A0[0]-.02,A0[1]-.04))
with at((0,-.74,2.815),(-8,-1.5,0),.92):
    poly([(-.98,-.22),(-.82,0),(-.98,.22),(.98,.22),(.82,0),(.98,-.22)],.05,S); poly(rect(1.56,.36),.02,WH,(0,-.025,0)); 
    for i,(ch,dz,r) in enumerate(zip("POP 'EM",(0,.02,-.01,0,.02,.0,.015),(-6,4,-3,0,5,-4,5))):
        if ch!=' ': say(ch,.44,K,(-.45+i*.15,-.05,dz-.005),(0,r,0),depth=.02)
for s,c,n in ((-1,RED,'120'),(1,BLUE,'90')):
    with at((s*1.4,-.74,2.77),(-8,s*4,0)):
        poly(rect(.64,.4),.05,c); poly(rect(.51,.28),.02,WH,(0,-.025,0)); say(n,.3,K,(0,-.05,-.005),depth=.01)
# --- balloons: they know
def eye(x,z,r,look,y=-.0,pie=40,wide=1.35):
    ball((x,y,z),r,WH,(1,.35,wide)); a=math.degrees(math.atan2(look[1],look[0]))
    d=.33*r; poly([(0,0)]+circle(r*.62,22,.85,1.15,pie-20,360-20),.004,K,(x+look[0]*d,y-.36*r-.008,z+look[1]*d*1.2),(0,-35,0))
def ink(r,m,x,z,y=1.56):
    pts=[]
    lob=[(rnd.uniform(0,6.28),rnd.uniform(.25,.75),rnd.uniform(9,30)) for _ in range(9)]
    for i in range(90): a=i/90*math.tau; q=r*(.86+max(h*math.exp(k*(math.cos(a-b)-1)) for b,h,k in lob)); pts.append((q*math.cos(a),q*math.sin(a)))
    with one():
        poly(pts,.006,m,(x,y,z))
        for k in range(6): a=rnd.uniform(0,6.28); q=r*rnd.uniform(1.4,1.9); poly(circle(r*rnd.uniform(.08,.2),14),.006,m,(x+q*math.cos(a),y,z+q*math.sin(a)))
        poly([(-.02,0),(.02,0),(.012,-r*1.9),(-.012,-r*1.9)],.006,m,(x+r*.3,y,z))
    poly(circle(.028,18),.004,K,(x,y-.01,z))
P=None; tones=[.62,.3,.8,.42,.72,.24,.52]
for r,c,x,z in grid():
    if (r,c)==NOW: P=(x,1.38,z); continue
    if (r,c) in GONE: ink(.115,RED if GONE[r,c]==0 else BLUE,x,z); continue
    R=.185
    with at((x,1.38,z+.01),(rnd.uniform(-3,3),rnd.uniform(-9,9),0)):
        with one(): lathe(balloon_profile(R),G(tones[(c*3+r*2)%7]))
        poly(circle(.028,16,.7,1.5),.004,WH,(-R*.55,-R*.68,R*.55),(0,30,0))
        near=Vector((P[0]-x if P else 0,.0,(P[2] if P else 2.4)-z)); 
        look=Vector((0-x if abs(x)>.3 else (.3 if x<0 else -.3),0,1.2-z)).normalized() if (r+c)%3 else near.normalized() if near.length else Vector((0,0,-1)); lk=(look.x,look.z)
        for q in (-1,1): eye(q*.058,.045,.056,lk,-R*.93)
        k=(r*7+c)%4
        if k==0: poly(circle(.045,24,.8,1.15),.004,K,(0,-R*.99,-.075)); poly(circle(.024,18,1,.7),.004,L,(0,-R*1.03,-.1))
        elif k==1: poly([(-.075,-.018),(-.05,.018),(-.025,-.01),(0,.018),(.025,-.01),(.05,.018),(.075,-.018),(.05,-.0),(.025,-.03),(0,-.002),(-.025,-.03),(-.05,-.0)],.004,K,(0,-R*.99,-.08))
        elif k==2: poly(circle(.075,24,1,.55),.004,K,(0,-R*.98,-.082)); poly(rect(.115,.026),.004,WH,(0,-R*1.02,-.07))
        else: poly(circle(.06,24,1,.9,0,180),.004,K,(0,-R*.99,-.105)); 
        for q in (-1,1): tube([(q*.09,-R*.9,.145),(q*.06,-R*.92,.158),(q*.025,-R*.93,.15+.0)],.007,K)
    for d in range(2):
        if (c+r)%2: poly([(0,.05),(.018,.0),(0,-.018),(-.018,0)],.004,WH,(x+(d*2-1)*.225,1.3,z+.13+.03*d),(0,(d*2-1)*35,0))
with at(P):
    poly(star(.36,.17,10,.14,rnd),.012,D,(0,.05,0)); poly(star(.32,.155,10,.12,rnd),.012,WH,(0,.02,0)); say('POP!',.21,K,(0,-.02,0),(0,-9,0),depth=.01)
    for k in range(8): a=k/8*math.tau+.2; q=.4; poly([(-.035,-.02),(.045,-.015),(.0,.05)],.008,L,(q*math.cos(a),-.05,q*math.sin(a)),(0,math.degrees(a)*2,0))
# one of them, on its way up
with at((.72,1.0,2.28),(0,10,0),.92):
    with one(): lathe(balloon_profile(.12),WH)
    torus((0,0,.17),.07,.012,L,(20,0,0))
    for q in (-1,1):
        with one(): 
            for f in range(3): ball((q*(.15+f*.028),.02,.05-f*.035),.05-f*.006,WH,(1.35,.3,.6),(0,q*(-24+f*12),0))
        for a in (45,-45): box((q*.038,-.118,.03),(.045,.006,.011),K,0,(0,a,0))
    tube([(-.03,-.118,-.035),(0,-.122,-.047),(.03,-.118,-.035)],.006,K)
# --- the man whose booth it is
with at((-.13,-.1,.93)):
    with one(): ball((0,0,.1),.18,WH,(1.05,1,1))
    with one(): lathe([(.33,0),(.33,.025)],L,(0,0,.24)); lathe([(.2,0),(.2,.15)],L,(0,0,.26),bevel=.01)
    lathe([(.206,0),(.206,.055)],K,(0,0,.268))
    for q in (-1,1):
        eye(q*.075,.14,.066,(q*-.2,.9),-.165,wide=1.5); tube([(q*.13,-.19,.222),(q*.09,-.2,.236),(q*.04,-.2,.216)],.011,K)
        with one():
            for f in range(3): ball((q*(.27+f*.052),-.30,.07),.036,WH,(.72,1.5,.8))
# darts nobody took
with at((-.62,-.52,.97)):
    lathe([(.06,0),(.078,.16)],S,smooth=False)
    for k in range(3):
        with at((0,0,.08),(14*(k-1),18*(k-1),0)):
            cyl((0,0,0),(0,0,.2),.009,K)
            with one(): [box((0,0,.21),(.065,.004,.08),[L,M,WH][k],0,(0,0,a)) for a in (0,90)]
with at((.36,-.58,.97),(-12,0,-4)): poly(rect(.44,.25,(0,.125)),.02,WH); say('3 DARTS',.11,K,(0,-.022,.175),depth=.005); say('5¢',.12,K,(0,-.022,.07),depth=.005)
# --- the two of them
SKIN=G(.82)
def body(s,c,yaw,mood):
    with at((s*1.05,-1.72,.02),(0,s*2,s*14)):
        with one(): lathe([(.15,.5),(.24,.62),(.26,.8),(.235,.98),(.17,1.12),(.09,1.2),(.07,1.22)],c,s=(1,.85,1))
        torus((0,0,1.18),.1,.035,WH)
        with at((0,0,1.5),(0,0,yaw)):
            with one():
                ball((0,0,0),.25,SKIN,(1,1,.95)); ball((0,.09,-.08),.2,SKIN,(1.12,1,.75))
                for q in (-1,1): ball((q*.255,-.01,-.02),.07,SKIN,(.45,1,1))
            with one(): ball((0,-.03,-.015),.254,K,(1,.98,.93)) if False else lathe([(.252*math.sin(math.radians(a)),.252*math.cos(math.radians(a))) for a in range(128,60,-6)],K,(0,-.035,.02),(14,0,0))
            with one():
                lathe([(.268*math.sin(math.radians(a)),.25*math.cos(math.radians(a))) for a in range(90,-1,-6)],c,(0,-.005,.06),(6,0,0)); poly(circle(.22,24,1,.8,0,180),.026,c,(0,.17,.115),(-76,0,0))
            ball((0,.01,.32),.032,K); 
            if s<0:
                cyl((0,.01,.33),(0,.01,.4),.01,K)
                with one(): [ball((q*.09,.01,.4),.09,WH,(1,.35,.16),(0,0,0)) for q in (-1,1)]
            for q in (-1,1):
                ball((q*.085,.225,.005),.07,WH,(.9,.4,1.35)); poly([(0,0)]+circle(.045,22,.85,1.2,20,340),.004,K,(q*.082,.262,.005),(0,0,180-q*8))
            ball((0,.3,-.045),.042,K,(1.2,1,.9))
            tube([(-.15,.2,-.09),(-.07,.262,-.145),(.07,.262,-.145),(.15,.2,-.09)] if mood else [(-.1,.24,-.13),(0,.27,-.14),(.1,.24,-.13)],.011,K)
def hand(p,aim,s):
    with at(p,(3,0,aim)):
        with one():
            ball((0,-.13,-.045),.078,WH,(.95,1.1,1.1)); ball((s*.05,-.06,.035),.032,WH,(.8,1.7,.8),(0,0,0))
            for f in range(3): ball((s*-.028,-.085+.0*f,-.02-f*.048),.037,WH,(1.35,1.2,.72))
            lathe([(.05,-.06),(.095,.0),(.1,.03),(.05,.045)],WH,(0,-.2,-.09),(-62,0,0))
        with at(s=1.65): gun(S,K,K,L,fat=1.35)
def arm(s,c,h,aim,free):
    sh=Vector((s*(1.05-.2),-1.62,1.06)); h=Vector(h)
    with one(): ball(sh,.095,c,(1.1,1.1,1)); cyl(sh,sh+Vector((-s*.1,.13,-.02)),.088,c,.1)
    back=Vector((s*.10,-.24,-.13)); w=h+back
    tube([tuple(sh+Vector((-s*.04,.06,-.01))),tuple((sh+w)/2+Vector((-s*.05,0,-.12))),tuple(w)],.036,K)
    hand(tuple(h),aim,s)
    with one(): ball((s*1.28,-1.76,1.05),.095,c); cyl((s*1.28,-1.76,1.05),(s*1.4,-1.77,.97),.088,c,.1)
    tube([(s*1.3,-1.76,1.04),(s*1.55,-1.76,.92),(s*1.44,-1.7,.7)],.036,K)
body(-1,RED,-58,0); arm(-1,RED,(-.6,-1.08,1.4),-26,0); body(1,BLUE,74,1); arm(1,BLUE,(.64,-1.1,1.3),30,0)
with at((-.315,-.5,1.53),(0,0,-10)): poly(star(.21,.085,8,.22,rnd),.006,K,(0,.03,0)); poly(star(.18,.075,8,.2,rnd),.006,WH,(0,.0,0))
for k in range(4): a=.5+k*.16; ball((-.315+.1*k*.0+.02*k,-.55,1.72+.055*k),.035+.012*k,WH,(1.2,.5,.8)) if k<0 else None
world((1,1,1),.55); lamp('SUN',(0,0,5),2.6,to=(1.1,1.9,3.6),angle=3)
camera(*CAM)
s=bpy.context.scene; vl=bpy.context.view_layer; size=(1600,900)
for n in ('normal','z','object_index','diffuse_color'): setattr(vl,'use_pass_'+n,True)
s.cycles.filter_width=.01; s.cycles.pixel_filter_type='BOX'
import threading
render('booth_a.exr',(3200,1800),1,denoise=False,exr=True)
for n in ('normal','z','object_index','diffuse_color'): setattr(vl,'use_pass_'+n,False)
vl.material_override=mat((.8,.8,.8),1); s.cycles.filter_width=1.5; s.cycles.max_bounces=2
render('booth_l.exr',size,20,exr=True)

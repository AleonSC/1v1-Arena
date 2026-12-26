from toon import *
rnd=start(5); R,B=PAL['RED'],PAL['BLUE']; q=float(sys.argv[1]) if len(sys.argv)>1 else 1
camera((-.1,-4.9,2.6),(.25,5,.95),62); D,W,K=G(.07),G(.9),G(.012)
with tag('bg'): tent(-10,20,3,5.6,G(.32),G(.62)); tent(11,20,3,5.6,G(.36),G(.66)); ferris(-12.5,30,7,6,14); clouds(((8,34,14,1.6),(-3,34,15.5,1.4)))
# water, running away from the camera
def wavy(x,y): return .07*math.sin(x*1.3+y*.9)+.06*math.sin(y*1.7-x*.6)+.05*math.sin(x*2.9+y*2.3)
v=[];f=[]; nx,ny=110,110
for j in range(ny):
    for i in range(nx): x=-13+26*i/(nx-1); y=-5+26*(j/(ny-1))**1.6; v.append((x,y,wavy(x,y)))
for j in range(ny-1):
    for i in range(nx-1): a=j*nx+i; f.append((a,a+1,a+nx+1,a+nx))
with tag('mid'): add(mesh(v,f),G(.16),smooth=True)
for j,y in enumerate((-2.75,-2.0,-1.1,0,1.3,2.8,4.5,6.4,8.4)):
    w=.52+.03*j; n=int(2*(5+y*.9+4)/w); x0=-n*w/2+(j%2)*w/2+rnd.uniform(-.1,.1); top=[]
    for i in range(n):
        for t in range(7): u=t/7; top.append((x0+(i+u)*w,.05+.15*abs(math.sin((u)*math.pi))**.8*(1 if i%3 else 1.25)))
    with one(): poly([(x0,-.3)]+top+[(x0+n*w,-.3)],.02,G(.9),(0,y,.0))
    with one(): poly([(x0,-.3)]+[(a,b-.055) for a,b in top]+[(x0+n*w,-.3)],.02,G((.30,.42,.22)[j%3]),(0,y-.025,.0))
def ripple(x,y,w,m=W,t=.03): tube([(x+w*(k/6-.5),y+.10*w*math.sin(k/6*math.pi),wavy(x+w*(k/6-.5),y+.10*w*math.sin(k/6*math.pi))+.012) for k in range(7)],t*.6,m,radii=[.1,.7,1,1,1,.7,.1])
with tag('mid'):
    with one():
        for k in range(0): y=-3.4+17*rnd.random()**1.3; ripple(rnd.uniform(-1,1)*(3.4+y*.75),y,rnd.uniform(.3,1.0),G(.9) if k%3 else G(.2),rnd.uniform(.02,.036))
def drop(p,r,v=(0,0,1)):
    with at(p,tris(v)): lathe([(.0,-1.9*r),(.35*r,-1.0*r),(.8*r,-.3*r),(1*r,.2*r),(.8*r,.7*r),(.001,1.0*r)],W,(0,0,0),(-90,0,0),n=16)
def spray(x,y,s,yaw=0):
    with at((x,y,0),(0,0,yaw)):
        for q in (-1,1):
            with one():
                for k in range(5): tube([(q*.30*s,.2-.12*k,.0),(q*(.55+.06*k)*s,.0-.16*k,(.34+.05*k)*s),(q*(.95+.10*k)*s,-.25-.2*k,(.42+.04*k)*s),(q*(1.2+.1*k)*s,-.4-.22*k,(.28+.04*k)*s)],.07*s,G(.9),radii=[1.5,1.4,1.0,.4])
            for k in range(6): drop((q*rnd.uniform(1.1,1.7)*s,rnd.uniform(-1.2,-.1),rnd.uniform(.35,.95)*s),.04*s,(q,0,.6))
def splash(x,y,s,n=11,yaw=0,back=1):
    for k in range(n):
        a=math.pi*(k+.5)/n*back+math.radians(yaw); h=rnd.uniform(.5,1)*s; p=(x+.42*s*math.cos(a),y-.25*s*abs(math.sin(a)),.05)
        with one(): tube([p,(x+.75*s*math.cos(a),y-.35*s*math.sin(a),h*.75),(x+1.05*s*math.cos(a),y-.42*s*math.sin(a),h*.8)],.055*s,W,radii=[1.7,1.1,.35])
        drop((x+1.25*s*math.cos(a),y-.45*s*math.sin(a),h*.95+rnd.uniform(-.1,.15)),.035*s,(math.cos(a),0,.4))
# the water guns' booth, shot to pieces
def clowns():
    for i in range(3):
        with at((-.85+i*.85,.55,1.72),(0,rnd.uniform(-9,9),0),1.35):
            ball((0,0,0),.2,W); ball((0,-.13,-.075),.1,K,(1,.6,1)); ball((0,-.2,.02),.045,G(.3))
            for s in (-1,1):
                ball((s*.21,.0,.08),.1,G(.3)); [box((s*.07,-.19,.085),(.075,.006,.018),K,0,(0,a,0)) for a in (45,-45)]
            lathe([(.12,0),(.0,.28)],G(.2),(0,0,.17)); ball((0,0,.46),.035,W)
with at((-3.75,5.6,-.1),(0,0,30),1.2):
    booth(0,0,0,3.0,'WATER GUNS',clowns)
    for x,z,l in ((-.85,1.62,1.5),(0,1.62,1.75),(.85,1.62,1.6),(-.4,2.2,1.3),(.5,1.25,1.2)):
        with one(): tube([(x,.38,z),(x+.05,-.5*l,z+.18),(x+.08,-.95*l,z-.5),(x+.1,-1.15*l,.0)],.055,W,radii=[.7,1,1.3,1.8])
# skee ball: the ramp they're heading for
def lanes():
    for i in range(3):
        x=(i-1)*2.05
        with at((x,0,0)):
            prof=[(-2.2,.10),(0,.18),(1.0,.35),(1.6,.72),(1.95,1.15)]
            with one(): add(mesh([(s*.72,a,b) for a,b in prof for s in (-1,1)],[(2*k,2*k+1,2*k+3,2*k+2) for k in range(4)]),W)
            for s in (-1,1): 
                with one(): tube([(s*.8,a,b+.08) for a,b in prof],.08,D)
            with at((0,2.75,2.1),(-32,0,0)):
                box((0,.05,0),(1.75,.06,2.3),G(.3),0)
                for r,z,m in ((.76,-.12,W),(.62,-.2,G(.36)),(.46,-.26,W)): poly(circle(r,40,1,1),.02,m,(0,-.01-(.8-r)*.12,z),holes=(circle(r-.06,40),))
                for zz,n,rr in ((-.58,'10',.0),(-.28,'30',.13),(.03,'40',.12),(.36,'50',.11),(.82,'100',.12)):
                    if rr: poly(circle(rr,26),.03,K,(0,-.09,zz)); torus((0,-.1,zz),rr,.022,W,(90,0,0)); 
                    say(n,.2,W if not rr else W,((.0 if not rr else .27),-.11,zz),depth=.01)
    for s in (-1,0,1,2): box((-3.08+(s+1)*2.05,1.6,1.4),(.1,3.6,2.8),G(.2),.01)
with at((1.35,10.4,-.05),(0,0,-6),1.16): lanes(); sign('SKI BALL',2.5,(0,1.0,4.05),(-6,1.5,0),size=.42,k=1.9); bunting((-3.2,.9,3.6),(3.2,.9,3.6),17,.25,1.1)
# Red, on what's left of a sign
with at((-1.2,.15,.14)):
    with at((0,0,.24),(10,-5,-9)):
        with one(): poly([(-.46,-1.0),(.44,-1.05),(.48,.62),(.30,.95),(.02,1.15),(-.28,.92),(-.47,.60)],.05,W,(0,0,.03),(-90,0,0))
        with at((.0,-.1,.034),(-90,0,90)): say('GUNS',.5,K,(0,0,0),depth=.006)
    person((0,-.05,.30),-20,[((-.24,.16,.30),(-.20,.34,.06),6),((.24,-.04,.28),(.17,-.36,.05),0)],[((-.4,-.02,.44),(-.70,.05,.56),(-1,.1,.4)),((.32,.18,.36),(.36,.52,.50),(.05,1,.1))],lean=(10,-9),c=R,hat='prop',gunhand=1,turn=(0,0,-38),face='flat')
    spray(0,.35,.8,-9)
# Blue, on a duck
with at((1.7,1.5,.08),(0,0,-84)):
    with at((0,0,.14),(-6,5,0),1.3):
        with one(): ball((0,0,.22),.52,W,(.85,1.25,.62)); ball((0,-.62,.44),.18,W,(1,1,.8),(35,0,0))
        with one(): ball((0,.55,.78),.28,W)
        with one(): ball((0,.88,.72),.15,G(.3),(1.1,1.35,.34)); ball((0,.86,.66),.12,G(.3),(1.0,1.2,.3))
        for s_ in (-1,1): ball((s_*.235,.66,.85),.085,G(.9),(.45,.8,1.35)); ball((s_*.272,.69,.85),.042,K,(.4,.8,1.35)); ball((s_*.42,-.10,.30),.24,G(.62),(.35,1.4,.7),(0,0,0))
    person((0,-.18,.40),0,[((-.44,.22,.42),(-.52,.24,.10),-10),((.44,.22,.42),(.52,.24,.10),-10)],[((-.42,.05,.58),(-.55,.12,.98),(-.2,0,1)),((.32,.18,.42),(.36,.50,.70),(-.35,1,.12))],lean=(2,0),c=B,hat='cap',gunhand=1,turn=(0,0,-10),face='grin',hip=.46)
    [drop((rnd.uniform(-.7,.5),rnd.uniform(-1.5,-.9),rnd.uniform(.3,1.0)),.045,(0,-1,.7)) for _ in range(9)]
# those who live here now
with at((4.9,4.6,-.05),(0,-10,0)):
    with one(): lathe([(.30,-.2),(.36,.1),(.38,.3),(.36,.5),(.33,.6)],G(.36))
    for z in (.12,.48): torus((0,0,z),.375,.02,D)
    person((0,0,.12),200,None,[((-.40,.05,.55),(-.42,.1,1.0),(-.2,0,1)),((.40,.05,.55),(.42,.1,1.0),(.2,0,1))],c=G(.5),hat='bowler',face='scream')
with at((-1.75,7.0,0)): cyl((0,0,0),(0,0,3.6),.055,D); ball((0,0,3.75),.19,W); person((.02,-.2,1.35),8,[((-.2,.2,.35),(-.1,.32,.12),-10),((.2,.2,.35),(.1,.32,.22),-10)],[((-.3,.15,.45),(-.02,.27,.62),(1,.2,.3)),((.3,.15,.45),(.02,.27,.45),(-1,.2,.3))],c=G(.6),hat='bow',skirt=1,tie=False,face='scream',turn=(0,0,140))
for x,y,w in ((-.35,2.9,30),(.55,4.6,-40),(3.5,.2,20),(-2.7,1.3,-20),(-.6,7.2,10)):
    with at((x,y,wavy(x,y)+.02),(4,6,w+100),.62):
        with one(): ball((0,0,.12),.24,W,(.85,1.25,.62)); 
        with one(): ball((0,.2,.4),.15,W)
        ball((0,.36,.37),.07,G(.3),(1.2,1,.4)); [ball((s*.08,.30,.45),.022,K) for s in (-1,1)]
photo('run3',q=q)

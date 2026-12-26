from toon import *
rnd=start(5); R,B=PAL['RED'],PAL['BLUE']; q=float(sys.argv[1]) if len(sys.argv)>1 else 1
camera((1.3,-4.3,8.7),(.32,0,4.30),67); D,W,K=G(.07),G(.9),G(.012)
with tag('mid'):
    box((0,6,-.02),(60,50,.04),G(.40),0)
    for i in range(12): a=i/12*math.tau; 
    with one(): [poly([(0,0)]+[(9*math.cos(a+u),9*math.sin(a+u)) for u in (0,math.tau/32)],.002,G(.47),(0,-.45,.004),(-90,0,0)) for a in [i/16*math.tau for i in range(16)]]
# backboard, hoop, net
cyl((0,.32,0),(0,.32,5.0),.11,D); box((0,.2,4.35),(.12,.3,.1),D)
with one(): box((0,.05,4.9),(2.0,.09,1.35),W,.02)
poly(rect(1.82,1.17),.01,K,(0,-.004,4.9),holes=(rect(1.72,1.07),)); poly(rect(.74,.54),.01,K,(0,-.004,4.72),holes=(rect(.60,.40),))
box((0,-.1,4.42),(.2,.2,.05),D); HZ=4.42; hy=-.62; RR=.44
torus((0,hy,HZ),RR,.035,G(.3))
with one():
    n=12
    for i in range(n):
        a=i/n*math.tau; b=(i+1)/n*math.tau; c=(i+.5)/n*math.tau; r1,r2,r3=RR,RR*.80,RR*.62; p=lambda r,t,z:(r*math.cos(t),hy+r*math.sin(t),z)
        for s,e in ((a,c),(b,c)): cyl(p(r1,s,HZ),p(r2,e,HZ-.3),.011,W,n=6,bevel=0)
        for s,e in ((c,a),(c,b)): cyl(p(r2,s,HZ-.3),p(r3,e,HZ-.62),.011,W,n=6,bevel=0)
# where the bullets go
for r,m in ((1.5,W),(1.16,K),(.84,W),(.52,K),(.24,W)): poly(circle(r,60),.01,m,(0,hy,.03+.02*(1.6-r)),(-90,0,0))
with at((0,hy-1.02,.1),(-90,0,0)): say('50',.28,W,(0,-.05,0))
for k,(x,y) in enumerate(((.18,.12),(-.3,.3),(.42,-.32))): poly(circle(.075,18),.01,K if k==0 else G(.45),(x,hy+y,.075),(-90,0,0)); poly(star(.17,.09,7,.2,rnd),.006,G(.3),(x,hy+y,.07),(-90,0,0))
# Red, up there, shooting straight down
t=person((-.10,.02,5.60),182,[((-.32,.22,.34),(-.30,.10,.02),4),((.34,.22,.34),(.30,.10,.02),4)],[((-.38,.30,.30),(-.52,.30,.02),(-.2,.3,-1)),((.26,.42,.40),(.10,.66,.10),(0,.03,-1))],lean=(48,0),c=R,hat='prop',gunhand=1,face='grin',hip=.36,turn=(-14,0,0))
bang(tuple(Vector(t)+Vector((0,0,-.1))),(0,0,-1),.27,rnd)
for k in range(5): z=4.1-k*.62; cyl((.02,hy+.02,z),(.02,hy+.02,z-.34),.018,W,n=8,bevel=0)
# Blue, on the way: a wall of prizes
with at((1.95,.35,0)):
    box((0,.25,2.3),(1.7,.06,4.6),G(.085),0)
    for s in (-1,1): box((s*.86,.05,2.3),(.08,.5,4.7),G(.3),.01)
    for j in range(5):
        z=.55+j*.86; box((0,.03,z),(1.7,.46,.06),G(.62),.01)
        for i in range(3):
            if (i,j) in ((1,3),(0,3),(1,4),(2,2)): continue
            c=G([.58,.2,.36,.7,.12][(i*2+j)%5])
            with at((-.52+i*.52,-.02,z+.03),(0,0,rnd.uniform(-14,14)),1.15):
                with one():
                    ball((0,0,.15),.13,c,(1,.9,1.05)); ball((0,0,.37),.12,c)
                    for s in (-1,1): ball((s*.095,0,.47),.05,c); ball((s*.12,-.03,.2),.05,c); ball((s*.07,-.09,.05),.055,c)
                ball((0,-.1,.34),.055,W); ball((0,-.15,.36),.02,K); [ball((s*.045,-.112,.415),.022,W,(.8,.5,1.3)) for s in (-1,1)]; [ball((s*.042,-.124,.41),.011,K,(.8,.5,1.5)) for s in (-1,1)]
person((1.92,-.32,2.95),4,[((-.30,.10,.42),(-.26,.30,.24),-20),((.26,.10,.28),(.20,.26,-.02),-20)],[((-.36,.10,.62),(-.34,.30,.92),(0,.3,1)),((.40,.02,.50),(.46,.16,.84),(.1,.1,1))],lean=(4,6),c=B,hat='cap',face='flat',turn=(22,0,34))
for p,r in (((2.75,-1.0,2.2),(30,50,20)),((1.35,-1.1,1.5),(-60,20,70))):
    with at(p,r,1.15):
        c=G(.58)
        with one():
            ball((0,0,.15),.13,c,(1,.9,1.05)); ball((0,0,.37),.12,c)
            for s in (-1,1): ball((s*.095,0,.47),.05,c); ball((s*.15,-.03,.27),.05,c); ball((s*.07,-.09,.05),.055,c)
        ball((0,-.1,.34),.055,W); ball((0,-.15,.36),.02,K); [ball((s*.045,-.112,.415),.022,W,(.8,.5,1.3)) for s in (-1,1)]
# down below
hats=['bowler','boater','bow','bald','bun']
for i in range(13):
    a=math.radians(150-i*25.5+rnd.uniform(-5,5)); r=2.75+rnd.uniform(0,.9); x,y=r*math.cos(a),hy+r*math.sin(a)
    if 1.0<x<3.2 and y>-1.6: continue
    h=hats[i%5]; w=math.degrees(math.atan2(-(y-hy),-x))-90
    person((x,y,0),w+(180 if i%3==0 else 0),stride((-1)**i*.9),[((-.36,.08,.62),(-.36,.14,1.0),(-.2,.1,1)),((.36,.08,.62),(.36,.14,1.0),(.2,.1,1))],lean=(4,0),c=G(rnd.choice([.2,.36,.5,.62])),hat=h,face='scream',skirt=h in('bow','bun'),turn=(34,0,0))
with tag('mid'): tent(-5.4,3.8,2.2,3.4,G(.2),W,1.7); tent(-3.6,9.4,2.3,3.5,G(.3),W,1.7); tent(5.8,7.2,2.3,3.5,G(.2),W,1.7); tent(1.2,9.5,2.2,3.3,G(.2),W,1.7)
photo('run4',q=q)

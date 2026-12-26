from toon import *
rnd=start(5); R,B=PAL['RED'],PAL['BLUE']; q=float(sys.argv[1]) if len(sys.argv)>1 else 1
camera((0,-7.7,1.5),(0,1,2.62),60); D,W,K=G(.07),G(.9),G(.012)
with tag('bg'):
    box((0,20,-.02),(90,70,.04),G(.40),0); tent(-8.6,13,2.8,5.6,G(.32),G(.64)); tent(8.8,13,2.8,5.6,G(.36),G(.66)); tent(-4.4,18,2.6,5.4,G(.42),G(.66)); tent(4.8,18,2.6,5.4,G(.3),G(.6)); ferris(-9.5,26,8.4,6.4,14); clouds(((8,34,17,1.7),(-2.5,34,19.5,1.4)))
# the tower
with one(): poly([(-.86,0),(.86,0),(.72,4.3),(-.72,4.3)],.16,W,(0,.6,.25))
poly([(-.11,0),(.11,0),(.09,3.95),(-.09,3.95)],.02,K,(0,.57,.42)); box((0,.7,.15),(1.7,.9,.3),G(.36),.03)
names=('WIMP','MEH','SO-SO','HEY','OOH','WOW')
for i,n in enumerate(names):
    z=.80+i*.56
    say(str((i+1)*100),.27,K,(.44-.008*i,.57,z),depth=.01); say(n,.25,K,(-.45+.008*i,.57,z),(0,-6,0),depth=.01)
# the puck went through the roof
with at((.05,.5,4.92),(0,18,0)): 
    with one(): lathe([(.14,0),(.16,.05),(.16,.14),(.14,.19)],D)
for s in (-1,0,1): cyl((s*.1,.5,4.1),(s*.13+.02,.5,4.74),.016,K,n=6,bevel=0)
def boom(): poly(star(1.35,.74,13,.13,rnd),.01,D,(0,.12,0)); poly(star(1.24,.68,13,.12,rnd),.01,W,(0,.09,0))
board((0,.8,4.42),boom)
# and so did the bell
with at((1.35,.2,4.62),(8,42,0),1.15):
    with one(): lathe([(.40,0),(.36,.05),(.27,.2),(.22,.36),(.10,.44)],G(.50)); torus((0,0,.5),.07,.025,G(.50),(90,0,0))
    ball((.05,0,-.05),.08,K)
    for s in (-1,1):
        ball((s*.1,-.265,.2),.075,W,(.9,.5,1.25)); [box((s*.1,-.312,.2),(.085,.008,.02),K,0,(0,a,0)) for a in (45,-45)]
    ball((0,-.33,.07),.05,K,(1,.4,1.1))
for k in range(4): a=.3+k*.75; board((.135e1+.62*math.cos(a),.1,5.02+.34*math.sin(a)),lambda:poly(star(.10,.045,5),.008,W))
board((-1.55,-.2,4.45),lambda:(poly(star(.66,.42,11,.1,rnd),.01,K,(0,.04,0)),poly(star(.60,.38,11,.1,rnd),.01,W,(0,.02,0)),say('DING!',.36,K,(0,-.01,0),(0,-10,0),depth=.01)))
# the pad, which never had a chance
lathe([(.34,0),(.36,.04),(.36,.12),(.32,.16)],G(.2),(0,-.05,.0)); lathe([(.27,0),(.25,.06)],G(.62),(0,-.05,.16),(9,-6,0))
with one():
    for i in range(7): ball((rnd.uniform(-.45,.45),-.02+rnd.uniform(-.1,.2),.26+rnd.uniform(0,.36)),rnd.uniform(.11,.2),G(.8))
for k in range(8): a=math.pi*(k+.5)/8; cyl((.55*math.cos(a),-.1,.3+.55*math.sin(a)),((.8+.1*(k%2))*math.cos(a),-.1,.3+(.8+.1*(k%2))*math.sin(a)),.017,K,.004,n=6,bevel=0)
with at((.62,-.75,.0),(0,0,0)):   # the hammer nobody needed
    cyl((-.1,.1,.07),(.78,-.16,.07),.035,G(.5)); cyl((.70,-.42,.13),(.90,.14,.13),.13,G(.36),bevel=.02)
# the two of them
def two(s,c,hat,face):
    aim=Vector((-s*1.0,.30,-.30)); y=s*82
    loc=(s*1.95,-1.05,0); m=Matrix.Rotation(math.radians(-y),3,'Z'); a=m@aim
    t=person(loc,y,[((-.17,.10,.27),(-.21,.02,.06),0),((.17,.10,.27),(.21,.02,.06),0)],[((-.34,.05,.30),(-.27,.10,.08),(.3,.3,-1)),((.30,.18,.34),(.22,.56,.34),tuple(a))] if s<0 else [((-.30,.18,.34),(-.22,.56,.34),tuple(a)),((.34,.05,.30),(.27,.10,.08),(-.3,.3,-1))],lean=(-3,0),c=c,hat=hat,face=face,gunhand=1 if s<0 else 0,turn=(4,0,s*30),s=1.3)
    bang(tuple(Vector(t)+aim.normalized()*.08),aim,.24,rnd)
    d=Vector((0,-.1,.35))-Vector(t)
    for k in range(3): p=Vector(t)+d*(.36+k*.2); cyl(p,p+d*.11,.016,W,n=8,bevel=0)
two(-1,R,'prop','grin'); two(1,B,'cap','grin')
# he has had enough
person((1.40,1.7,0),188,None,[((-.36,.08,.55),(-.44,.14,.95),(-.2,0,1)),((.36,.08,.6),(.46,.1,1.0),(.1,.1,1))],c=G(.6),hat='boater',face='scream',turn=(0,0,-14))
cyl((1.72,1.55,1.35),(1.76,1.5,2.35),.018,K); poly([(0,0),(-.28,.04),(-.52,-.03),(-.52,.32),(-.26,.38),(0,.34)],.012,W,(1.76,1.48,1.98),(0,0,180))
for x,h,w in ((-2.9,'bowler',200),(-3.7,'bow',210),(3.0,'bun',160),(3.9,'bald',150),(-1.55,'bald',185)): person((x,3.6 if abs(x)>2 else 2.6,0),w,stride(.4*(-1)**int(x)),[((-.36,.08,.62),(-.36,.14,1.0),(-.2,.1,1)),((.36,.08,.62),(.36,.14,1.0),(.2,.1,1))],c=G(rnd.choice([.2,.36,.5])),hat=h,face='scream',skirt=h in('bow','bun'))
for k in range(46):
    x,y,z=rnd.uniform(-3.6,3.6),rnd.uniform(-1.2,1.6),rnd.uniform(2.0,5.4); poly(rect(.10,.055),.004,G(.9) if k%2 else D,(x*1.3,y,z),(rnd.uniform(-50,50),rnd.uniform(0,180),rnd.uniform(-50,50)))
photo('run5',q=q)

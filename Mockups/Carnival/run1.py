from toon import *
rnd=start(5); R,B=PAL['RED'],PAL['BLUE']; q=float(sys.argv[1]) if len(sys.argv)>1 else 1
camera((-.2,-4.5,2.1),(.35,4,1.3),62)
with tag('bg'):
    box((0,10,-.02),(80,60,.04),G(.42),0); 
    for i in range(14): a=rnd.uniform(-7,7); poly(circle(rnd.uniform(.3,.9),20,1,.35),.002,G(.36),(a,rnd.uniform(0,12),.004),(-90,0,0))
    tent(-9.5,15,2.8,5.4,G(.30),G(.62)); tent(-5.4,18,2.4,4.6,G(.4),G(.7)); tent(8.6,18,2.8,5.2,G(.35),G(.66)); tent(13,20,3,5,G(.42),G(.6)); ferris(9.5,24,6.6,5.4); clouds(((-9,30,13.5,1.5),(3,30,14.5,1.3)))
def cups():
    for x,n in ((-1.05,3),(0,4),(1.05,3)):
        box((x,.75,1.02),(1.0,.4,.06),G(.36),.01)
        for r in range(n):
            for i in range(n-r):
                X=x+(i-(n-r-1)/2)*.235; Z=1.05+r*.25; 
                with one(): lathe([(.082,0),(.112,.225),(.118,.24)],G(.9),(X,.75,Z),n=24)
                lathe([(.092,.05),(.103,.13)],G(.2),(X,.75,Z),n=24,s=(1.01,1.01,1))
                for s in (-1,1): ball((X+s*.036,.655,Z+.165),.028,G(.9),(.9,.5,1.4)); ball((X+s*.034,.64,Z+.16),.014,G(.012),(.9,.5,1.5))
with at((.75,8.2,0),(0,0,0),1.3): booth(0,0,0,3.7,'CUPS',cups)
with tag('mid'):
    with at((-4.6,6.5,0),(0,0,18)): booth(0,0,0,2.4,'CORN')
    with at((5.9,6.2,0),(0,0,-22)): booth(0,0,0,2.4,'DUCKS')
    for x in (-3.0,3.6): cyl((x,4.6,0),(x,4.6,4.1),.05,G(.07)); ball((x,4.6,4.2),.17,G(.9))
bunting((-3.0,4.6,4.12),(3.6,4.6,4.12),17,.10,1.0); bunting((-3.0,4.6,4.0),(-7,1.5,4.6),9,.3,1.1); bunting((3.6,4.6,4.0),(7,1.5,4.6),9,.3,1.1)
# the two of them, against the stream
t=person((-.92,-1.0,.02),-6,stride(.95,.52),[((-.33,.22,.36),(-.30,.52,.50),(-.1,.6,.8)),((.30,.16,.28),(.34,.52,.44),(.12,1,.12))],lean=(13,4),c=R,hat='prop',face='flat',gunhand=1,hip=.52,turn=(0,0,-38))
person((1.42,.35,.55),-14,[((-.10,.33,.42),(-.12,.58,.55),(35)),((.12,-.12,.24),(.14,-.42,.22),(-70))],[((-.32,.1,.5),(-.5,.25,.78),(-.3,.2,1)),((.32,.18,.34),(.34,.52,.48),(-.1,1,.12))],lean=(6,-9),c=B,hat='cap',face='grin',gunhand=1,turn=(0,0,40))
# somebody's back that Blue uses as a vaulting horse
person((1.45,.55,0),176,stride(-.5,.36),[((-.3,.2,.2),(-.2,.42,-.02),(0,.2,-1)),((.3,.2,.2),(.2,.42,-.02),(0,.2,-1))],lean=(62,0),c=G(.5),hat='bald',face='scream',hip=.42,turn=(-40,0,0))
hats=['bowler','boater','bow','bald','bun','boater','bowler','bow']
crowd=[(-2.3,.35,172,.9),(.12,.9,184,1),(2.75,-.35,196,1.02),(-1.55,1.6,176,1.08),(.35,2.4,180,.95),(2.6,1.9,188,1.05),(-3.0,2.6,166,1),(-.75,3.6,178,1),(1.35,3.7,184,1),(3.6,3.7,195,1),(-2.0,4.7,172,1.05),(.2,5.1,180,.9),(2.5,5.4,186,1),(-3.7,5.4,165,1)]
for i,(x,y,w,s) in enumerate(crowd):
    a=(-1)**i*rnd.uniform(.7,1); up=lambda k:((k*.36,.08,.62),(k*rnd.uniform(.26,.46),.14+rnd.uniform(-.05,.1),rnd.uniform(.95,1.12)),(k*.2,.1,1)); g=rnd.choice([.24,.36,.5,.62,.16]); h=hats[i%8]
    person((x,y,rnd.choice([0,.06,.12])),w,stride(a),[up(-1),up(1)],lean=(rnd.uniform(4,16),rnd.uniform(-6,6)),c=G(g),hat=h,face='scream',s=s,skirt=h in('bow','bun'),tie=h not in('bow','bun'),hair=rnd.choice([.012,.012,.2]),skin=rnd.choice([.82,.82,.74,.78]))
# what flies when people run
for k in range(34): ball((rnd.uniform(-2.6,2.6),rnd.uniform(-1.8,2.5),rnd.uniform(1.5,2.9)),rnd.uniform(.025,.045),G(.9),(1,.9,.8),n=10)
with at((-1.35,.3,2.72),(35,28,0)): 
    with one(): lathe([(.31,0),(.33,.03),(.31,.045)],G(.05)); ball((0,0,.04),.225,G(.05),(1,1,1.05))
    lathe([(.232,0),(.232,.045)],G(.6),(0,0,.05))
with at((2.15,1.1,2.75),(-25,-30,0)):
    with one(): lathe([(.34,0),(.34,.025)],G(.6)); lathe([(.21,0),(.21,.15)],G(.6),(0,0,.02))
with at((-2.55,.6,2.2),(20,-35,0)):
    with one(): lathe([(.09,0),(.13,.26),(.14,.27)],G(.9))
    for i in range(4): cyl((.0,0,0),(0,0,.001),.001,G(.9)); 
def puff(x,y,s=1):
    with one():
        for i in range(4): ball((x+rnd.uniform(-.2,.2)*s,y+rnd.uniform(-.1,.1),.09*s+rnd.uniform(0,.1)),rnd.uniform(.08,.15)*s,G(.8))
for x,y,s in ((-1.0,-1.6,1.1),(-.7,-1.85,.8),(-2.3,.35,.9),(-.1,1.2,.9),(2.8,.1,1),(.4,2.9,.9)): puff(x,y,s)
bang(t,(0,1,0),.2,rnd) if 0 else None
photo('run1',q=q)

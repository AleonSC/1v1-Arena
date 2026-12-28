"""Style 3: a camcorder tape from 1996, fisheye. python3 tape.py [scale]"""
from kids import *
from PIL import Image, ImageDraw, ImageFont
import numpy as np
from scipy import ndimage as nd
q=float(sys.argv[1]) if len(sys.argv)>1 else 1; SZ=(int(1600*q),int(900*q)); SP=40 if q>=1 else 24; T=os.environ.get('OUT','.')+'/'
clear(); rnd=random.Random(9)
STYLE[0]=lambda c,**k: mat(c,.62,bump=.35,scale=90,var=.10)
label(T+'label.png')
cd=bpy.data.cameras.new('c'); cd.type='PANO'; cd.panorama_type='FISHEYE_EQUISOLID' ; cd.sensor_width=36; cd.fisheye_lens=13.6; cd.fisheye_fov=math.radians(200)
o=bpy.data.objects.new('c',cd); o.location=(.05,-1.15,.42); o.rotation_euler=(math.radians(99),math.radians(0),math.radians(-2)); bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera=o
# the street runs to the sun
box((0,20,-.05),(7,90,.1),mat('4b4a4c',.85,bump=1,scale=120,var=.35),0)
for i in range(7): tube([(rnd.uniform(-3,3),rnd.uniform(-2,9),0) if j==0 else None for j in range(1)] and [(lambda x,y:(x,y,.0))(X:=-3+i*1.0+.3*math.sin(j*2.1+i),-3+j*1.6) for j in range(8)],.003,mat('232225',.5))
for q_ in (-1,1):
    box((q_*3.6,20,.02),(.3,90,.2),mat('b7b0a2',.8,bump=.6,var=.12),.04); box((q_*4.6,20,.05),(1.7,90,.12),mat('5f8a3a',.9,bump=1,scale=60,var=.5),0); box((q_*6.1,20,.09),(1.3,90,.08),mat('c2bbad',.8,bump=.5,var=.1),.01); box((q_*17,20,.05),(20.6,90,.12),mat('5c8a38',.9,bump=1,scale=60,var=.5),0)
blade=mesh([(-.008,0,0),(.008,0,0),(.004,.02,.09),(0,.05,.15)],[(0,1,2,3)]); gm=[mat(c,.7) for c in ('6f9a3e','587f30','86a848')]
gs=[blade.copy() for _ in gm]; [g_.materials.append(m) for g_,m in zip(gs,gm)]
for i in range(2600):
    x=rnd.choice((-1,1))*rnd.uniform(3.8,5.4); y=rnd.uniform(-1.6,7); s=rnd.uniform(.6,1.3); add(gs[i%3],None,(x,y,.1),(rnd.uniform(-15,25),0,rnd.uniform(0,360)),(s*1.6,s,s))
cols=[('d8c6a4','6d4238'),('a9bcc4','4d4a52'),('e6dcc4','59463a'),('c49a86','4a4246'),('b9c2a0','5a3f36')]
for i in range(6):
    for q_ in (-1,1): a,b=cols[(i*2+(q_>0))%5]; house(q_*9.6,1.5+i*6.6,-q_*90 if q_<0 else -90,a,b,s=1.75,garage=(i+(q_>0))%2==0,lit=i%2==0) if q_>0 else house(-9.6,1.5+i*6.6,90,a,b,s=1.75,garage=i%2==0,lit=i%2==1)
for i in range(6): 
    for q_ in (-1,1): tree(q_*5.0,4.4+i*6.4+(q_>0)*2,1.7,'5d8038' if i%2 else '6d7a30',rnd)
for i in range(5):
    y=1.0+i*8; cyl((-4.3,y,0),(-4.3,y,6.6),.09,mat('5a4636',.9,bump=.6)); box((-4.3,y,6.1),(1.8,.1,.12),mat('5a4636',.9),.01)
    if i<4:
        for X in (-5.1,-4.3,-3.5): tube([(X,y,6.2),(X,y+4,5.75),(X,y+8,6.2)],.014,mat('1a1a1c',.6))
# a station wagon at the kerb
with at((2.75,7.0,0),(0,0,0),1.0):
    P=mat('8c3b2a',.25,coat=1); G_=mat('20282c',.08); C_=mat('c8c8c8',.2,1); wd=mat('9a6a3c',.45,var=.25,scale=14)
    box((0,0,.62),(1.55,4.0,.55),P,.09); box((0,.35,1.08),(1.35,2.7,.5),P,.12); box((0,-1.0,1.1),(1.15,.05,.34),G_,.02,(0,0,0)); box((-.69,.35,1.1),(.02,2.3,.32),G_,.02); box((-.785,0,.64),(.02,3.6,.26),wd,.01); box((0,-2.02,.42),(1.6,.12,.14),C_,.04)
    for s in (-1,1): ball((s*.55,-2.0,.7),.13,mat('ffe9b8',.2,glow=1),(1,.3,.8)); [cyl((s*.62,y,.33),(s*.82,y,.33),.33,mat('17171a',.7)) for y in (-1.25,1.25)]
bin_(-3.0,2.7,1.4,'8a9092'); bin_(-3.15,3.5,1.4,'7a8083')
# red kicks it straight at the lens
kid((-.62,.42,0),-158,[((-.1,.02,.40),(-.13,-.1,.09),(0,0,10)),((.09,.42,.60),(.10,.86,.52),(22,0,4))],[((-.36,.06,.36),(-.56,.24,.6)),((.34,-.12,.2),(.56,-.3,.3))],RED,'3d5478','e8b48c','5a3018','cap','c92a20',hip=.76,lean=(-14,4),turn=(-14,0,-14),hr=.215,look=(.4,-.5),fat=.92,face='grin',s=1.05)
# the can
with at((.27,-.44,.80),(38,38,-6)):
    with at((0,0,-.13)): can(.095,.25,image(T+'label.png',.45,coat=.3),mat('d5d5d5',.22,1,bump=.2),((-1.5,.45,.45,.22),(.3,.8,.4,.14),(-2.6,.2,.4,.15)))
    end=tuple(W[-1]@Vector((0,0,.13)))
# blue has it on a string
kid((1.62,.75,0),158,[((-.14,.16,.36),(-.17,.28,.09),(0,0,12)),((.14,.06,.38),(.2,-.12,.09),(0,0,-12))],[((-.28,.2,.12),(-.08,.42,.10)),((.30,.12,.12),(.10,.36,.02))],BLUE,'6d5d42','9c613c','17110f','beanie','2757c4',hip=.74,lean=(-20,0),turn=(12,0,8),hr=.215,look=(-.4,-.3),fat=.92,face='sly',s=1.05)
R=Matrix.LocRotScale(Vector((1.62,.75,0)),Euler((0,0,math.radians(158))),Vector((1.05,)*3))@Matrix.LocRotScale(Vector((0,0,.74)),Euler((math.radians(20),0,0)),None); hand=R@Vector((0,.40,.08))
tube([end,tuple(Vector(end).lerp(hand,.5)+Vector((0,0,-.015))),tuple(hand)],.009,mat('f6efdc',.9))
tube([tuple(hand),tuple(hand+Vector((.05,-.02,-.16))),tuple(hand+Vector((.02,-.05,-.36)))],.009,mat('f6efdc',.9))
for i in range(26): p=Vector((-.05,-.42,.42)); ball((p.x+rnd.gauss(.1,.22),p.y+rnd.gauss(.1,.18),abs(p.z-.3+rnd.gauss(0,.16))),rnd.uniform(.004,.012),mat('6a6660',.9),n=8)
# sun low behind them, a bounce from this side
bpy.context.scene.world=None; world('ffb968',.95,top=('f7a765','d59a8c','8f9ec4','5f7fb8'))
lamp('SUN',(0,0,5),5.5,'ffc27a',to=(1.7,-4,3.2),angle=1.2); lamp('AREA',(-1.6,-3.2,2.4),150,'ffe6cc',2.5,(0,.4,.7)); ball((-5.2,48,8.5),2.3,mat('fff0c0',1,glow=30))
bpy.context.scene.cycles.adaptive_threshold=.03; render(T+'tape_scene.png',SZ,SP,view='AgX',look='AgX - Medium High Contrast',exposure=.25)

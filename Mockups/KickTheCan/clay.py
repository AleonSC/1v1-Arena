"""Style 1: stop-motion clay. python3 clay.py [scale]"""
from kids import *
import kids
from PIL import Image, ImageFilter
import numpy as np
q=float(sys.argv[1]) if len(sys.argv)>1 else 1; SZ=(int(1600*q),int(900*q)); SP=36 if q>=1 else 20; T=os.environ.get('OUT','.')+'/'
def scene():
    clear(); STYLE[0]=clay; rnd=random.Random(4)
    cam=camera((.15,-5.7,2.35),(.2,.3,1.08),47); cam.data.dof.use_dof=True; cam.data.dof.focus_distance=5.6; cam.data.dof.aperture_fstop=.42*1.0 if 0 else 1.1
    cam.data.lens_unit='MILLIMETERS'; cam.data.dof.aperture_fstop=.55
    # street
    box((0,0,-.06),(30,5.6,.12),clay('5d6068',1.2),.01); box((0,3.1,-.01),(30,.4,.2),clay('cfc6b4'),.05); box((0,8.3,-.0),(30,10,.16),clay('6fb04f',1.6),.02); box((0,3.75,.075),(30,.7,.04),clay('ddd3bf'),.02)
    for i in range(16): box((-7.5+i,3.75,.1),(.02,.7,.006),clay('a89f8c'),0)
    for i in range(6): box((-6.3+i*2.6,1.55,.005),(1.1,.12,.02),clay('f4d560'),.008,(0,0,rnd.uniform(-2,2)))
    for i in range(26): ball((rnd.uniform(-4,4),rnd.uniform(-2.2,2.4),.0),rnd.uniform(.012,.03),clay('868a92'),(1,1,.6),n=10)
    house(-3.6,6.2,8,'f0c9a0','b04a38',s=1.15); house(.25,6.9,0,'9cc9c0','6b4a7a',door='e8b23a',s=1.2,garage=True); house(4.3,6.2,-9,'f3dc86','3f7f86',s=1.15,door='7a3f6e')
    tree(-1.65,5.4,1.15,rnd=rnd); tree(2.35,5.6,1.25,'e08a35',rnd); tree(-6.6,6,1.5,'3f8a48',rnd); tree(6.9,5.6,1.5,'d9672f',rnd)
    fence(-4.6,-2.1,4.45); fence(2.9,5.6,4.45); bin_(-2.55,2.55,1.15); bin_(-2.0,2.7,1.0,'7f8c8f')
    for i in range(70): 
        x,y=rnd.uniform(-6,6),rnd.uniform(4.2,5.0); lathe([(.03,0),(.02,.09),(.001,.17)],clay('5a9a3e'),(x,y,.08),(rnd.uniform(-20,20),rnd.uniform(-20,20),0),n=8)
    # lamp post and sky
    cyl((3.55,3.1,0),(3.55,3.1,3.2),.05,clay('3f5a50')); tube([(3.55,3.1,3.15),(3.45,3.0,3.42),(3.15,2.9,3.4)],.04,clay('3f5a50')); ball((3.1,2.88,3.3),.12,mat('ffe2a0',.4,glow=7))
    box((0,16,5),(60,.2,24),mat('f7a45c',1,glow=.55),0); 
    for x,z,s,c in ((-6,6.6,1.0,'fbe3c4'),(1.5,7.6,.9,'fbe3c4'),(6.8,6.3,1.1,'fbd2b0')):
        for dx,dz,r in ((0,0,.8),(.9,-.12,.6),(-.9,-.15,.55),(.4,.35,.55)): ball((x+dx*s,14.5,z+dz*s),r*s,mat(c,1,glow=.35),(1.2,.35,.8))
    ball((-1.6,15.3,5.2),1.25,mat('ffd06a',.8,glow=1.6),(1,.2,1))
    # red kicks
    kid((-.98,-.15,0),-106,KICK,[((-.33,-.1,.36),(-.52,-.02,.62)),((.34,-.12,.24),(.5,-.26,.36))],RED,'3a4a6a','f0bd95','6a3820','cap',RED,lean=(-13,3),turn=(-6,0,-32),face='grin',look=(.6,.5),s=1.06)
    # the can, on the animator's wire
    c0=Vector((.38,-.35,1.62))
    with at(tuple(c0),(28,52,10)):
        with at((0,0,-.17)):
            lathe([(.13,0),(.13,.34)],clay('eadfbe'),bevel=0); lathe([(.1335,.07),(.1335,.27)],clay('4f9e55')); [torus((0,0,z),.132,.013,clay('c9ccd0',1,.3)) for z in (0,.34)]; [torus((0,0,z),.134,.007,clay('e8a828')) for z in (.07,.27)]
            lathe([(.122,.335),(.001,.336)],clay('b9bdc2',1,.3)); ball((0,-.133,.17),.055,clay('f7efd2'),(1.2,.18,.9)); ball((.133,.0,.17),.055,clay('f7efd2'),(.18,1.2,.9)); ball((-.133,.0,.17),.055,clay('f7efd2'),(.18,1.2,.9)); ball((0,.133,.17),.055,clay('f7efd2'),(1.2,.18,.9))
    cyl(tuple(c0),(.62,.6,5),.004,mat('c8c8c8',.3,1))
    p0=Vector((-.28,-.48,.78))
    for i in range(7): t=(i+1)/8; p=p0.lerp(c0,t)+Vector((0,0,.10*math.sin(t*math.pi))); ball(tuple(p),.05*(1-t)+.012,clay('fdf6e2'))
    with at((-.3,-.62,.82),(0,0,6)): poly(star(.25,.12,8,.15,rnd),.045,clay('fbd84a'),bevel=.012); poly(star(.15,.075,8,.15,rnd),.045,clay('fff6dd'),(0,-.03,0),bevel=.012)
    # blue sneaks peels in
    kid((1.5,-.05,0),112,[((-.12,.12,.3),(-.2,.10,.09),(0,0,14)),((.12,.04,.3),(.18,-.14,.09),(0,0,-10))],[((-.24,.2,.24),(-.10,.42,.34)),((.36,.06,.2),(.42,.28,.42))],BLUE,'6b5a3a','a86a42','1d1512','beanie',BLUE,lean=(12,0),turn=(4,0,22),face='sly',look=(-.3,-.2),s=1.02)
    peel((1.02,-.62,.62),30,.8); peel((.55,-.45,.0),10,.95); peel((-1.55,1.1,0),50,.95); peel((-.25,.35,0),80,.9)
    dog((.12,.95,0),-66,1.0)
    lamp('SUN',(0,0,5),5.6,'ffd9a8',to=(1.8,2.6,2.2),angle=6)
    lamp('AREA',(3.5,-4.5,4),190,'a9c4ff',4,(0,0,.8)); lamp('AREA',(-1,3.0,4.5),110,'ffb070',2,(.2,-.2,.8)); world('b9a6c4',.45)
    s=bpy.context.scene; s.cycles.adaptive_threshold=.03; render(T+'clay_scene.png',SZ,SP,view='AgX',look='AgX - Punchy',exposure=.8)
def hud():
    clear(); STYLE[0]=clay; H=9; cam=camera((0,-20,0),(0,0,0),30); cam.data.type='ORTHO'; cam.data.ortho_scale=17.4
    bpy.context.scene.render.film_transparent=True
    f=lambda s,z,x,y,c,bv=.03: text(s,z,clay(c),(x,-.42,y),depth=.08,bevel=.012,gap=1.36)
    for x,c,n in ((-6.35,RED,'12'),(6.35,BLUE,'9')):
        with at((x*1.09,0,3.75),(0,(-4 if x<0 else 4),0)): poly(rect(2.3,1.45),.4,clay(c),bevel=.14); poly(rect(1.8,.98),.16,clay('fbf3df'),(0,-.12,0),bevel=.05); f(n,1.05,0,0,'2a211c')
    with at((0,0,3.95)): poly(circle(.78,40),.4,clay('4f9e55'),bevel=.12); poly(circle(.58,40),.16,clay('fbf3df'),(0,-.12,0),bevel=.05); f('47',.82,0,0,'2a211c')
    for i,(x,c) in enumerate(((4.75,'f7e6c0'),(6.05,'f7e6c0'),(7.35,'f7e6c0'))):
        with at((x+.65,0,-4.1)): poly(circle(.6,40),.3,clay(BLUE if i==0 else '8b8076'),bevel=.1); poly(circle(.46,40),.12,clay(c),(0,-.1,0),bevel=.04)
        with at((x+.65,-1.2,-4.1)):
            if i==0:
                with at((0,0,-.28),(12,0,0),1.45): peel((0,0,0),20)
            if i==1:
                with at((0,0,-.02),(20,25,0),.95):
                    lathe([(.24,-.32),(.24,.32)],clay('c9ccd0'),bevel=0); lathe([(.246,-.2),(.246,.2)],clay('c0392b')); lathe([(.21,.325),(.001,.33)],clay('7b7f86')); 
                    ball((0,0,.36),.17,clay('8a5a40'),(1,1,.6))
            if i==2: tube([(-.2,0,-.12),(.2,0,.12)],.085,clay('fbf3df')); [ball((q*.22+d,0,q*.14-q*d*.8),.11,clay('fbf3df')) for q in (-1,1) for d in (-.07,.07)]
    for i in range(3):
        x=-8.0+i*1.3
        with at((x-.0,0,-4.1)): poly(circle(.6,40),.3,clay(RED if i!=1 else '8b8076'),bevel=.1); poly(circle(.46,40),.12,clay('f7e6c0'),(0,-.1,0),bevel=.04)
        with at((x,-1.2,-4.1)):
            if i==0:
                with at((0,0,-.28),(12,0,0),1.45): peel((0,0,0),20)
            if i==1:
                with at((0,0,-.02),(20,25,0),.95): lathe([(.24,-.32),(.24,.32)],clay('c9ccd0')); lathe([(.246,-.2),(.246,.2)],clay('c0392b')); lathe([(.21,.325),(.001,.33)],clay('7b7f86')); ball((0,0,.36),.17,clay('8a5a40'),(1,1,.6))
            if i==2: tube([(-.2,0,-.12),(.2,0,.12)],.085,clay('fbf3df')); [ball((q*.22+d,0,q*.14-q*d*.8),.11,clay('fbf3df')) for q in (-1,1) for d in (-.07,.07)]
    lamp('SUN',(0,0,0),3.2,'fff0dc',to=(.6,2.4,-1.0),angle=8); world('d8d4e8',.7); render(T+'clay_hud.png',SZ,SP//2,view='AgX',look='AgX - Punchy',exposure=.1)
scene(); hud()
a=Image.open(T+'clay_scene.png').convert('RGB'); h=Image.open(T+'clay_hud.png').convert('RGBA'); sh=Image.new('RGBA',h.size,(20,10,10,0)); al=h.split()[3].filter(ImageFilter.GaussianBlur(9*q)).point(lambda v:int(v*.55)); sh.putalpha(al)
o=Image.new('RGBA',h.size); o.paste(sh,(int(4*q),int(9*q))); a=Image.alpha_composite(Image.alpha_composite(a.convert('RGBA'),o),h).convert('RGB')
n=np.asarray(a).astype(float); y,x=np.mgrid[-1:1:n.shape[0]*1j,-1:1:n.shape[1]*1j]; n*=(1-.22*np.clip(x**2+y**2-.5,0,2))[...,None]; n+=np.random.RandomState(1).randn(*n.shape[:2],1)*3
Image.fromarray(np.clip(n,0,255).astype('uint8')).save(T+'clay.png')

"""The living room as the game draws it, and which thing each dot of the picture belongs to. Needs what Art/Den/ingame.py needs."""
import sys, os, json, time
HOME = os.path.dirname(os.path.abspath(__file__)); S = os.path.join(HOME, 'work')
os.environ.setdefault('DEN_WORK', os.path.join(HOME, '..', '..', 'Art', 'Den', 'work'))
ARGS=sys.argv[1:]; sys.argv=['x']; sys.path.insert(0, os.path.join(HOME, '..', '..', 'Art', 'Den'))
from ingame import *
import kitchen
SIZE=(1600,900)
STAGE=Stage(); 
ident=Matrix.Identity(4)
def extra():
    out=[]  # (thing, mat, corners)
    def add(thing, path, parts, m):
        for n,me,own in game.fetch(path):
            p,mat=n.rsplit('_',1)
            if p in parts: out.append((thing,mat,game.flat(me,m@own)))
    add('door','Den/Door.fbx',('Body',),standing(-2.3-0.95/2+0.015,2.54,0,0))
    H=json.load(open(os.path.join(HERE,'layout.json'))); F,M=H['fridge'][:3],H['micro']
    add('fridge','Den/Kitchen.fbx',('FridgeDoor',),kitchen.PLACE@standing(F[0]-F[2]/2+0.012,F[1]-0.05,0,0))
    add('micro','Den/Kitchen.fbx',('MicroDoor',),kitchen.PLACE@standing(M[0]+M[2]/2-0.010,M[1]-0.014,M[4]+0.012,0))
    add('ledge','Den/Polaroid.fbx',('Ledge',),standing(-0.10,2.5,1.20,180))
    add('camera','Den/Polaroid.fbx',('Camera',),standing(-0.27,2.415,1.252,192))
    add('album','Den/Polaroid.fbx',('Album',),standing(0.06,2.425,1.20,180))
    return out
EXTRA=extra()
# what of the room belongs to which thing: name -> [(part or None, box min, box max)]
def stool(z): return ('Body',(-2.84,0.02,z-.25),(-2.34,0.80,z+.25))
CUT={'couch':[('Couch',None,None)],'loveseat':[('Loveseat',None,None)],'beanbag':[('Beanbag',None,None)],
 'phone':[('SofaTable',(-0.40,0.815,-0.12),(0.16,1.10,0.34))],'boombox':[('Shelf',(4.1,1.08,-2.18),(4.6,1.44,-1.62))],
 'switch':[('Body',(-1.76,1.10,2.40),(-1.60,1.32,2.52))],
 'stool0':[stool(-1.80)],'stool1':[stool(-1.25)],'stool2':[stool(-.68)],'stool3':[stool(-.12)],
 'yard':[('Body',(4.52,0.0,-0.52),(4.75,2.10,1.12))]}
IDS={n:i+1 for i,n in enumerate(list(CUT)+['door','fridge','camera','album'])}
def cuts():
    got={n:[] for n in CUT}; rest=[]
    for n,me,own in game.fetch('Den/Room.fbx'):
        if n.startswith('Under') or 'Rest_' in n: continue
        part,mat=n.rsplit('_',1); a=lit(me,own); rest.append((part,mat,a)); t=a.reshape(-1,3,14); c0,c1=t[:,:,:3].min(1),t[:,:,:3].max(1)
        for thing,rules in CUT.items():
            for p,lo,hi in rules:
                if p!=part: continue
                keep=np.ones(len(t),bool) if lo is None else ((c0>=np.array(lo))&(c1<=np.array(hi))).all(1)
                if keep.any(): got[thing].append(t[keep].reshape(-1,14))
    return got,rest
VS='#version 330\nin vec3 p;uniform mat4 m;uniform float bias;void main(){gl_Position=m*vec4(p,1);gl_Position.z-=bias*gl_Position.w;}'
FS='#version 330\nuniform float id;out vec4 c;void main(){c=vec4(id/255.0,0,0,1);}'
class Ids:
    def __init__(s,near):
        g=STAGE.gl; s.g=g; s.prog=g.program(vertex_shader=VS,fragment_shader=FS); got,rest=cuts(); s.sets=[]
        for part,mat,a in rest:
            if part.startswith('Near') and not near or part in BEYOND and not near or mat=='Pane' or mat=='Garden': continue
            s.sets.append((0,s.vao(a)))
        for n,l in got.items():
            print(n,sum(map(len,l))//3,file=sys.stderr)
            if l: s.sets.append((IDS[n],s.vao(np.concatenate(l))))
        for n,mat,a in EXTRA: s.sets.append((IDS.get(n,0),s.vao(a)))
    def vao(s,a): return s.g.vertex_array(s.prog,[(s.g.buffer(a[:,:3].astype('f4').tobytes()),'3f','p')])
    def shot(s,them,at_,to,fov):
        g=s.g; w,h=SIZE; at_,to=np.array(at_,float),np.array(to,float); f=to-at_; f/=np.linalg.norm(f); r=np.cross((0,1,0),f); r/=np.linalg.norm(r); u=np.cross(f,r)
        view=np.eye(4); view[0,:3],view[1,:3],view[2,:3]=r,u,-f; view[:3,3]=-view[:3,:3]@at_
        n,fa,t=0.08,60.0,1/math.tan(math.radians(fov)/2); proj=np.array([[t*h/w,0,0,0],[0,t,0,0],[0,0,-(fa+n)/(fa-n),-2*fa*n/(fa-n)],[0,0,-1,0]]); s.m=proj@view
        tex=g.texture(SIZE,1); fb=g.framebuffer([tex],g.depth_renderbuffer(SIZE)); fb.use(); fb.clear(); g.enable(moderngl.DEPTH_TEST); g.disable(moderngl.BLEND); g.disable(moderngl.CULL_FACE); g.depth_func='<='
        s.prog['m'].write(s.m.T.astype('f4').tobytes())
        for i,v in s.sets: s.prog['id'].value=i; s.prog['bias'].value=1e-5 if i else 0; v.render()
        for things,_ in them:
            for *_,c in things: v=s.vao(c); s.prog['id'].value=0; s.prog['bias'].value=0; v.render(); v.release()
        g.depth_func='<'; return np.frombuffer(tex.read(alignment=1),np.uint8).reshape(h,w)[::-1]
    def where(s,p):
        q=s.m@np.array([*p,1]); return [round((q[0]/q[3]*.5+.5),4),round((.5-q[1]/q[3]*.5),4)]
MORE=[(m,a,0.0) for _,m,a in EXTRA]
def take(them,cam,near): return STAGE.shot(them,SIZE,*cam,near=near,more=MORE)
ROOM=((0.45,2.35,-5.75),(0.25,0.65,0.6),42)

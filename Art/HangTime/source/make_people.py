"""Eight people, two for each look -> people_<look>.js.   python3 make_people.py [look ...]
Each is a list of parts (suit, boots, hat ...): a distance field turned into triangles and tied to the bones."""
import numpy as np, base64, json, sys
from skimage.measure import marching_cubes
L=lambda *a:np.array(a,float)
def norm(v): return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def cap(a,b,ra,rb=None):
    a,b=L(*a),L(*b); rb=ra if rb is None else rb
    def f(p):
        d=b-a; t=np.clip(((p-a)@d)/(d@d),0,1); return np.linalg.norm(p-a-t[...,None]*d,axis=-1)-(ra+(rb-ra)*t)
    return f
def ell(c,r,yaw=0,pitch=0):
    c,r=L(*c),L(*r); cy,sy,cp,sp=np.cos(yaw),np.sin(yaw),np.cos(pitch),np.sin(pitch)
    M=np.array([[cy,0,-sy],[0,1,0],[sy,0,cy]])@np.array([[1,0,0],[0,cp,sp],[0,-sp,cp]])
    def f(p):
        q=(p-c)@M; k0=np.linalg.norm(q/r,axis=-1); k1=np.linalg.norm(q/(r*r),axis=-1); return k0*(k0-1)/np.maximum(k1,1e-6)
    return f
def box(c,h,r=.01,pitch=0,yaw=0,roll=0):
    c,h=L(*c),L(*h)-r; cp,sp,cy,sy,cr,sr=np.cos(pitch),np.sin(pitch),np.cos(yaw),np.sin(yaw),np.cos(roll),np.sin(roll)
    M=np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cp,-sp],[0,sp,cp]])@np.array([[cr,-sr,0],[sr,cr,0],[0,0,1]])
    def f(p):
        q=np.abs((p-c)@M)-h; return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)-r
    return f
def cyl(a,b,ra,rb=None,r=.004):
    a,b=L(*a),L(*b); rb=ra if rb is None else rb; h=np.linalg.norm(b-a); u=(b-a)/h
    def f(p):
        q=p-a; y=q@u; x=np.linalg.norm(q-y[...,None]*u,axis=-1); R=ra+(rb-ra)*np.clip(y/h,0,1)
        d=np.stack([x-R+r,np.abs(y-h/2)-h/2+r],-1); return np.linalg.norm(np.maximum(d,0),axis=-1)+np.minimum(d.max(-1),0)-r
    return f
def torus(c,R,r,sy=1,axis=1):
    c=L(*c)
    def f(p):
        q=p-c; y=q[...,axis]/sy; o=[i for i in range(3) if i!=axis]; x=np.hypot(q[...,o[0]],q[...,o[1]]); return np.hypot(x-R,y)-r
    return f
def un(*fs,k=0):
    def f(p):
        d=fs[0](p)
        for g in fs[1:]:
            e=g(p)
            if k: h=np.clip(.5+.5*(e-d)/k,0,1); d=e*(1-h)+d*h-k*h*(1-h)
            else: d=np.minimum(d,e)
        return d
    return f
def cut(a,b,k=0): return lambda p:np.maximum(a(p),-b(p))
def both(a,b): return lambda p:np.maximum(a(p),b(p))
def fat(a,t): return lambda p:a(p)-t
def where(fn): return fn
def mir(*fs): # the same on the other side
    return lambda p:np.minimum.reduce([f(p) for f in fs]+[f(p*L(-1,1,1)) for f in fs])

BONES='hips spine chest neck head armL foreL handL armR foreR handR thighL shinL footL thighR shinR footR'.split()
def rest(sw=.17,hip=.095,leg=1.,arm=1.,neck=1.):
    j=dict(hips=(0,.95*leg,0)); y=.95*leg
    j.update(spine=(0,y+.12,0),chest=(0,y+.28,0),neck=(0,y+.52*neck,-.005),head=(0,y+.60*neck,.01),top=(0,y+.84*neck,.01))
    for s,k in ((1,'L'),(-1,'R')):
        yy=y+.455
        j['arm'+k]=(s*sw,yy,-.01); j['fore'+k]=(s*(sw+.27*arm),yy,-.015); j['hand'+k]=(s*(sw+.52*arm),yy,-.01); j['tip'+k]=(s*(sw+.62*arm),yy,-.01)
        j['thigh'+k]=(s*hip,y-.03,0); j['shin'+k]=(s*(hip+.004),y*.52,.012); j['foot'+k]=(s*hip,.085,-.012); j['toe'+k]=(s*hip,.03,.13)
    return {k:np.array(v,float) for k,v in j.items()}
SEG=dict(hips=('hips','spine'),spine=('spine','chest'),chest=('chest','neck'),neck=('neck','head'),head=('head','top'))
for k in 'LR': SEG.update({'arm'+k:('arm'+k,'fore'+k),'fore'+k:('fore'+k,'hand'+k),'hand'+k:('hand'+k,'tip'+k),'thigh'+k:('thigh'+k,'shin'+k),'shin'+k:('shin'+k,'foot'+k),'foot'+k:('foot'+k,'toe'+k)})
def weights(p,j,only=None):
    if only: w=np.zeros((len(p),17)); w[:,BONES.index(only)]=1; return w
    D=np.stack([cap(j[SEG[b][0]],j[SEG[b][1]],0)(p) for b in BONES],1)
    for i,b in enumerate(BONES):
        if b[-1] in 'LR' and b!='hipsR':
            s=1 if b[-1]=='L' else -1; D[:,i]+=np.clip(-p[:,0]*s,0,1)*4
            if 'arm' in b or 'fore' in b or 'hand' in b: D[:,i]+=np.clip(j['armL'][0]*.62-p[:,0]*s,0,1)*3
    # the trunk is thick, so its bones count as fatter
    for b,r in (('hips',.09),('spine',.085),('chest',.09)): D[:,BONES.index(b)]=np.maximum(D[:,BONES.index(b)]-r,.004)
    for b in ('thighL','thighR'): D[:,BONES.index(b)]=np.maximum(D[:,BONES.index(b)]-.05,.004)
    w=np.exp(-((D-D.min(1,keepdims=True))/.03)**1); w[w<.03]=0; return w/w.sum(1,keepdims=True)

class Who:
    def __init__(s,j): s.j=j; s.parts=[]
    def add(s,f,col,lo,hi,step=.016,bone=None,tag=0): s.parts.append((f,col,lo,hi,step*1.22,bone,tag)); return f
    def bake(s):
        out=dict(p=[],n=[],c=[],b=[],w=[],i=[]); base=0
        for f,col,lo,hi,h,bone,tag in s.parts:
            lo,hi=L(*lo),L(*hi); n=np.ceil((hi-lo)/h).astype(int)+1
            g=np.stack(np.meshgrid(*[lo[k]+h*np.arange(n[k]) for k in range(3)],indexing='ij'),-1); d=np.empty(g.shape[:3])
            for k in range(0,n[0],24): d[k:k+24]=f(g[k:k+24])
            v,t,_,_=marching_cubes(d,0,spacing=(h,)*3); v=v+lo; e=1e-3
            for _ in range(2): # pull the points onto the true surface, so that edges stay crisp
                gr=np.stack([f(v+e*np.eye(3)[k])-f(v-e*np.eye(3)[k]) for k in range(3)],-1)/(2*e); v=v-(f(v)[:,None]*norm(gr)).clip(-h/2,h/2)
            gr=norm(np.stack([f(v+.004*np.eye(3)[k])-f(v-.004*np.eye(3)[k]) for k in range(3)],-1))
            a=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); 
            if (np.einsum('ij,ij->i',a,gr[t[:,0]])<0).mean()>.5: t=t[:,::-1]
            t=t[np.linalg.norm(a,axis=1)>1e-9]
            w=weights(v,s.j,bone); o=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,o,1); ww/=ww.sum(1,keepdims=True)
            c=np.tile(np.array([int(col[k:k+2],16) for k in (1,3,5)]+[tag]),(len(v),1))
            for k,x in zip('pncbw',(np.round(v*1e4),np.round(gr*127),c,o,np.round(ww*255))): out[k].append(x)
            out['i'].append(t+base); base+=len(v)
        r={}
        for k,ty in zip('pncbwi',('<i2','i1','u1','u1','u1','<u2')):
            x=np.concatenate(out[k]); assert k!='i' or x.max()<65536; r[k]=base64.b64encode(np.ascontiguousarray(x.astype(ty)).tobytes()).decode()
        r['j']={k:[round(float(q),4) for q in v] for k,v in s.j.items()}; r['count']=base; return r

# ------------------------------------------------------------ bodies
def trunk(j,chest=.15,deep=.095,waist=.108,hips=.135,bust=0,k=.05):
    y=j['hips'][1]; fs=[ell((0,y+.355,-.005),(chest,.15,deep)),ell((0,y+.16,0),(waist,.14,deep*.82)),ell((0,y-.005,-.008),(hips,.095,deep*1.06)),cap((0,y+.44,-.01),j['head'],.052,.05),
        cap(j['armL']*L(.45,1,1)+L(0,.03,-.01),j['armL'],.05,.055),cap(j['armR']*L(.45,1,1)+L(0,.03,-.01),j['armR'],.05,.055)]
    if bust: fs+=[ell((s*.066,y+.335,.062),(.062,.06,.052)) for s in (1,-1)]
    else: fs+=[ell((s*chest*.42,y+.385,deep*.62),(chest*.5,.062,.045)) for s in (1,-1)]
    return un(*fs,k=k)
def arm(j,k,r=1.): 
    a,b,c=j['arm'+k],j['fore'+k],j['hand'+k]; m=lambda t,u,v:u+(v-u)*t
    return un(ell(a+L(0,.0,0),(.07*r,.066*r,.064*r)),cap(a,b,.05*r,.039*r),ell(m(.5,a,b)+L(0,.006,.012),(.1,.05*r,.048*r)),cap(b,c,.041*r,.028*r),ell(m(.32,b,c),(.09,.047*r,.045*r)),k=.03)
def fist(j,k,r=1.):
    c=j['hand'+k]; s=1 if k=='L' else -1; q=lambda x,y,z:c+L(s*x,y,z)*r
    return un(ell(q(.045,0,0),(.05*r,.024*r,.042*r)),*[cap(q(.082,.004,z),q(.088,-.038,z),.0135*r) for z in (-.03,-.01,.01,.03)],*[cap(q(.088,-.038,z),q(.055,-.04,z),.0125*r) for z in (-.03,-.01,.01,.03)],cap(q(.03,-.01,.036),q(.075,-.03,.044),.0135*r),k=.008)
def leg(j,k,r=1.,calf=1.):
    a,b,c=j['thigh'+k],j['shin'+k],j['foot'+k]; m=lambda t,u,v:u+(v-u)*t
    return un(cap(a,b,.082*r,.05*r),ell(m(.35,a,b)+L(0,0,.012),(.078*r,.17,.082*r)),ell(b+L(0,0,.01),(.05*r,.06,.052*r)),cap(b,c,.05*r,.034*r),ell(m(.33,b,c)+L(0,0,-.022),(.052*r*calf,.12,.056*r*calf)),k=.035)
def shoe(j,k,r=1.,top=.16,cuff=.052,toe=1.):
    c=j['foot'+k]; x=c[0]
    return un(ell((x,.045*r,-.03),(.042*r,.05*r,.055*r)),ell((x,.04*r,.075*toe),(.047*r,.042*r,.085*toe)),cap((x,.06,-.012),(x,top,-.012),.045*r,cuff),k=.03)
def sole(j,k,r=1.,toe=1.):
    x=j['foot'+k][0]; f=un(ell((x,.02,-.03),(.05*r,.1,.064*r)),ell((x,.02,.075*toe),(.056*r,.1,.094*toe)),k=.03)
    return lambda p:np.maximum(f(p),np.abs(p[...,1]-.012)-.018)
def head(j,r=1.,jaw=1.):
    x,y,z=j['head']; y+=.115; return un(ell((0,y+.018*r,z-.006),(.083*r,.098*r,.1*r)),ell((0,y-.045*r,z+.024),(.058*r*jaw,.06*r,.066*r)),k=.04)
def bb(j,m=.08): return (-1.0,-.04,-.22),(1.0,j['top'][1]+m,.24)
def leg_box(j,k,top): x=j['foot'+k][0]; return (x-.15,-.03,-.2),(x+.15,top,.24)
def arm_box(j,k,a=None): s=1 if k=='L' else -1; x0=s*(a if a is not None else j['fore'+k][0]*s-.02); x1=s*(abs(j['tip'+k][0])+.07); y=j['hand'+k][1]; return (min(x0,x1),y-.13,-.14),(max(x0,x1),y+.13,.14)
def band(f,t,test): return lambda p:np.maximum(f(p)-t,test(p))
def headbox(j,m=.12): y=j['head'][1]; return (-.24,y-.14,-.26),(.24,y+.30+m,.26)

def comic_blue():
    j=rest(sw=.16,leg=1.03); w=Who(j); T=trunk(j,.138,.088,.092,.125,bust=1); A=[arm(j,k,.86) for k in 'LR']; G=[leg(j,k,.92) for k in 'LR']; B=un(T,*A,*G,k=.03); lo,hi=bb(j); y=j['hips'][1]
    w.add(B,'#1c3f9e',lo,hi,.018)
    w.add(band(B,.006,lambda p:np.maximum(np.abs(p[...,1]-(y+.33)-np.abs(p[...,0])*.75)-.033,np.abs(p[...,0])-.19)),'#f4f1e4',(-.2,y+.2,-.17),(.2,y+.55,.17),.009)       # a V on chest and back
    w.add(band(B,.006,lambda p:np.abs(p[...,1]-(y+.02))-.022),'#ffd21f',(-.19,y-.05,-.17),(.19,y+.09,.17),.01)
    for k in 'LR':
        s=1 if k=='L' else -1
        w.add(band(arm(j,k,.86),.009,lambda p,s=s:(j['foreL'][0]+.1)-p[...,0]*s),'#f4f1e4',*arm_box(j,k),.013); w.add(fist(j,k,1.02),'#f4f1e4',*arm_box(j,k),.0095)
        w.add(band(leg(j,k,.92),.012,lambda p:p[...,1]-(j['shinL'][1]-.05-p[...,2]*.9)),'#f4f1e4',*leg_box(j,k,.52),.015); w.add(shoe(j,k,1.02,.14,.045),'#f4f1e4',*leg_box(j,k,.26),.013); w.add(sole(j,k),'#ffd21f',*leg_box(j,k,.06),.012)
    hx=j['head']; H=head(j,1.0); c=L(0,hx[1]+.12,hx[2])
    w.add(H,'#0f1c3f',*headbox(j),.013,'head')
    hood=cut(un(ell(c+L(0,.012,-.02),(.118,.135,.13)),ell(c+L(0,.05,-.10),(.07,.075,.09),pitch=.5),ell(c+L(0,-.13,-.02),(.115,.05,.1)),k=.05),ell(c+L(0,-.012,.115),(.083,.108,.11)))
    w.add(hood,'#2f6bff',*headbox(j),.012,'head')
    w.add(band(H,.012,lambda p:np.maximum(np.abs(p[...,1]-c[1]-.018-np.abs(p[...,0])*.22)-.026+np.abs(np.abs(p[...,0])-.045)*.12,np.maximum(.03-p[...,2],.007-np.abs(p[...,0])))),'#ffffff',*headbox(j),.007,'head',1)
    return w
def comic_red():
    j=rest(sw=.215,hip=.115,leg=1.02,arm=1.08); w=Who(j); T=trunk(j,.205,.128,.135,.15,k=.06); A=[arm(j,k,1.42) for k in 'LR']; G=[leg(j,k,1.2) for k in 'LR']; B=un(T,*A,*G,k=.04); lo,hi=bb(j); y=j['hips'][1]
    w.add(B,'#d81e2c',lo,hi,.021)
    w.add(band(B,.007,lambda p:np.maximum(y+.35+np.abs(p[...,0])*-.0+np.abs(np.abs(p[...,0])-.12)*.5-p[...,1],np.abs(p[...,0])-.40)),'#191421',(-.42,y+.28,-.2),(.42,y+.6,.24),.014)  # black shoulders
    w.add(band(B,.012,lambda p:np.abs(p[...,1]-(y+.01))-.034),'#191421',(-.24,y-.08,-.2),(.24,y+.1,.2),.012); w.add(box((0,y+.01,.15),(.05,.036,.02),.008),'#ffd21f',(-.08,y-.06,.1),(.08,y+.08,.2),.009,'hips')
    for k in 'LR':
        s=1 if k=='L' else -1; h=j['hand'+k]; f=j['fore'+k]
        w.add(cyl(f+(h-f)*.22,h+L(s*.012,0,0),.058,.078,.012),'#191421',*arm_box(j,k),.012); w.add(cyl(f+(h-f)*.80,f+(h-f)*.93,.088,.088,.012),'#ffd21f',*arm_box(j,k),.011); w.add(fist(j,k,1.5),'#e8e2d0',*arm_box(j,k),.0125)
        w.add(shoe(j,k,1.25,.34,.082,1.08),'#191421',*leg_box(j,k,.46),.015); w.add(cyl((j['foot'+k][0],.35,-.008),(j['foot'+k][0],.41,-.006),.09,.092,.012),'#ffd21f',*leg_box(j,k,.46),.012); w.add(sole(j,k,1.25,1.08),'#e8e2d0',*leg_box(j,k,.06),.012)
        w.add(band(leg(j,k,1.2),.02,lambda p,k=k:np.linalg.norm(p-j['shin'+k]-L(0,.01,.06),axis=-1)-.07),'#191421',*leg_box(j,k,.65),.012)
    hx=j['head']; c=L(0,hx[1]+.12,hx[2]); H=head(j,1.05,1.3)
    w.add(H,'#d81e2c',*headbox(j),.013,'head'); w.add(band(H,.002,lambda p:np.maximum(p[...,1]-(c[1]-.045),.05-p[...,2])),'#e0a27c',*headbox(j),.009,'head')
    w.add(band(H,.012,lambda p:np.abs(p[...,1]-c[1]-.02)-.03),'#191421',*headbox(j),.009,'head')
    w.add(mir(cyl(c+L(.044,.02,.08),c+L(.05,.02,.128),.036,.034,.006)),'#191421',*headbox(j),.0085,'head'); w.add(mir(cyl(c+L(.045,.02,.12),c+L(.05,.02,.134),.026,.026,.004)),'#fff3b0',*headbox(j),.007,'head',1)
    w.add(both(ell(c+L(0,.05,-.03),(.02,.165,.17)),lambda p:np.sin((np.arctan2(p[...,1]-c[1],p[...,2]-c[2]))*11)*.012-.004+np.linalg.norm((p-c)[...,1:],axis=-1)-.155),'#ffd21f',*headbox(j),.0095,'head')
    return w
def noir_coat():
    j=rest(sw=.185,hip=.1); w=Who(j); T=trunk(j,.17,.115,.128,.14); A=[arm(j,k,1.2) for k in 'LR']; G=[leg(j,k,1.08) for k in 'LR']; lo,hi=bb(j); y=j['hips'][1]
    coat=un(fat(T,.02),*[fat(a,.012) for a in A],cap((0,y-.12,0),(0,y+.1,0),.16,.13),k=.04)
    w.add(un(*G,k=.02),'#2b2a2c',lo,(1,y+.02,.24),.018); w.add(lambda p:np.maximum(coat(p),(y-.17)-p[...,1]),'#a99a80',lo,hi,.019)
    w.add(band(coat,.01,lambda p:np.abs(p[...,1]-(y+.10))-.024),'#5d5142',(-.24,y,-.22),(.24,y+.2,.22),.011); w.add(box((0,y+.1,.142),(.034,.034,.012),.006),'#e9e2cf',(-.06,y+.03,.1),(.06,y+.17,.18),.008,'spine')
    w.add(band(coat,.012,lambda p:np.maximum(np.maximum(np.abs(np.abs(p[...,0])-(.03+(p[...,1]-y-.22)*.36))-.035,(y+.2)-p[...,1]),np.maximum(p[...,1]-(y+.5),.02-p[...,2]))),'#8d7f67',(-.2,y+.15,0),(.2,y+.55,.2),.0095)
    w.add(band(coat,.014,lambda p:np.maximum(np.maximum((y+.455)-p[...,1],p[...,1]-(y+.56)),np.abs(p[...,0])-.13)),'#8d7f67',(-.2,y+.4,-.2),(.2,y+.6,.2),.011)
    for k in 'LR':
        s=1 if k=='L' else -1; h=j['hand'+k]; f=j['fore'+k]
        w.add(cyl(f+(h-f)*.72,h+L(s*.004,0,0),.052,.056,.008),'#8d7f67',*arm_box(j,k),.011); w.add(fist(j,k,1.15),'#3a2f2a',*arm_box(j,k),.0105); w.add(shoe(j,k,1.08,.12,.045),'#1a1718',*leg_box(j,k,.24),.013); w.add(sole(j,k,1.05),'#0c0b0c',*leg_box(j,k,.06),.012)
    hx=j['head']; c=L(0,hx[1]+.12,hx[2]); H=head(j,1.02,1.15)
    w.add(un(H,ell(c+L(0,-.012,.105),(.013,.024,.022)),*[ell(c+L(s*.084,-.008,-.005),(.012,.026,.018)) for s in (1,-1)],k=.012),'#d9b79a',*headbox(j),.0095,'head'); w.add(band(H,.006,lambda p:np.maximum(np.maximum(-(p[...,1]-c[1]+.03)-np.clip(p[...,2]-c[2]+.02,0,1)*-1.6,p[...,2]-c[2]-.03),p[...,1]-c[1]-.07)),'#2a1f1a',*headbox(j),.0095,'head')
    w.add(mir(ell(c+L(.034,.012,.088),(.016,.007,.01))),'#120d0c',*headbox(j),.006,'head')
    def brim(p):
        q=p-c-L(0,.052,.0); r=np.hypot(q[...,0],q[...,2]*.92); return np.maximum(r-.175,np.abs(q[...,1]-(q[...,0]**2)*1.1+q[...,2]*.16)-.007)
    crown=cut(un(ell(c+L(0,.105,-.012),(.1,.09,.118)),cyl(c+L(0,.05,-.008),c+L(0,.12,-.012),.108,.1),k=.02),ell(c+L(0,.205,-.01),(.026,.045,.1)))
    w.add(brim,'#6d6152',*headbox(j,.16),.0095,'head'); w.add(crown,'#6d6152',*headbox(j,.16),.0105,'head'); w.add(cyl(c+L(0,.058,-.008),c+L(0,.092,-.01),.114,.112),'#191516',*headbox(j,.16),.0095,'head')
    return w
def noir_thief():
    j=rest(sw=.17,hip=.09,leg=1.05); w=Who(j); T=trunk(j,.15,.098,.104,.122); A=[arm(j,k,1.) for k in 'LR']; G=[leg(j,k,.95) for k in 'LR']; B=un(T,*A,*G,k=.03); lo,hi=bb(j); y=j['hips'][1]
    w.add(B,'#1b1a20',lo,hi,.018)
    w.add(band(B,.007,lambda p:np.maximum(np.maximum(np.abs(p[...,0])-(p[...,1]-y-.16)*.34,.02-p[...,2]),p[...,1]-(y+.5))),'#f2eee2',(-.17,y+.12,0),(.17,y+.55,.2),.0085)
    w.add(un(*[ell((s*.032,y+.475,.088),(.032,.021,.014)) for s in (1,-1)],ell((0,y+.475,.094),(.012,.012,.014))),'#c9152c',(-.1,y+.4,.02),(.1,y+.54,.14),.007,'chest',2)
    w.add(band(B,.011,lambda p:np.abs(p[...,1]-(y+.08))-.03),'#c9152c',(-.2,y,-.2),(.2,y+.16,.2),.011,None,2)
    for k in 'LR':
        w.add(fist(j,k,1.05),'#f2eee2',*arm_box(j,k),.0095); w.add(shoe(j,k,1.0,.3,.055),'#0b0a0d',*leg_box(j,k,.44),.014); w.add(sole(j,k,.98),'#f2eee2',*leg_box(j,k,.06),.012)
    hx=j['head']; c=L(0,hx[1]+.12,hx[2]); H=head(j,.98,.95)
    w.add(un(H,ell(c+L(0,-.012,.1),(.012,.024,.02)),*[ell(c+L(s*.08,-.008,-.005),(.012,.025,.018)) for s in (1,-1)],k=.012),'#e2c4aa',*headbox(j),.0095,'head'); w.add(band(H,.008,lambda p:np.maximum(np.maximum(-(p[...,1]-c[1]-.01),p[...,2]-c[2]-.045),p[...,1]-c[1]-.075)),'#0c0a0c',*headbox(j),.0095,'head')
    w.add(band(H,.009,lambda p:np.maximum(np.abs(p[...,1]-c[1]-.012-np.abs(p[...,0])*.16)-.026,.02-p[...,2])),'#0b0a0d',*headbox(j),.008,'head'); w.add(mir(ell(c+L(.034,.016,.098),(.018,.008,.012))),'#ffffff',*headbox(j),.006,'head',1)
    w.add(un(cyl(c+L(0,.066,-.012),c+L(0,.29,-.03),.092,.106,.008),lambda p:np.maximum(np.hypot(p[...,0]*1.08,p[...,2]-c[2]+.01)-.152,np.abs(p[...,1]-c[1]-.066-p[...,0]**2*1.3)-.007)),'#121117',*headbox(j,.2),.011,'head'); w.add(cyl(c+L(0,.076,-.012),c+L(0,.118,-.016),.0985,.1005),'#c9152c',*headbox(j,.2),.0095,'head',2)
    return w
def anime_girl():
    j=rest(sw=.142,hip=.085,leg=1.0,arm=.94); w=Who(j); T=trunk(j,.122,.082,.088,.122,bust=1); G=[leg(j,k,.88) for k in 'LR']; lo,hi=bb(j); y=j['hips'][1]; skin='#ffd9bd'
    w.add(un(T,*G,k=.03),skin,lo,hi,.017); A=[arm(j,k,.8) for k in 'LR']
    jac=un(fat(T,.026),*[fat(a,.024) for a in A],cap((0,y+.1,0),(0,y+.3,0),.115,.125),k=.05); w.add(lambda p:np.maximum(np.maximum(jac(p),(y+.09)-p[...,1]),np.maximum(np.abs(p[...,0])-j['handL'][0]+.02,p[...,1]-(y+.56))),'#2f7bf0',lo,hi,.017)
    w.add(band(jac,.007,lambda p:np.maximum(np.abs(p[...,1]-(y+.115))-.03,np.abs(p[...,0])-.2)),'#f7f7f2',(-.21,y+.06,-.19),(.21,y+.18,.19),.011); w.add(band(jac,.004,lambda p:np.maximum(np.maximum(np.abs(p[...,1]-(y+.40)+0*p[...,0])-.024,np.abs(p[...,0])-.17),0*p[...,0]-1)),'#f7f7f2',(-.2,y+.35,-.19),(.2,y+.46,.19),.0095)
    w.add(torus((0,y+.545,0),.076,.026),'#f7f7f2',(-.13,y+.49,-.13),(.13,y+.6,.13),.0105,'chest')
    sh=un(*[leg(j,k,1.06) for k in 'LR'],T,k=.04); w.add(lambda p:np.maximum(fat(sh,.016)(p),np.maximum((y-.20)-p[...,1],p[...,1]-(y+.10))),'#22365f',(-.24,y-.24,-.2),(.24,y+.14,.2),.014)
    for k in 'LR':
        s=1 if k=='L' else -1; h=j['hand'+k]
        w.add(cyl(h-L(s*.045,0,0),h+L(s*.006,0,0),.04,.038,.01),'#f7f7f2',*arm_box(j,k),.0095); w.add(fist(j,k,.88),skin,*arm_box(j,k),.0085)
        w.add(band(leg(j,k,.88),.008,lambda p:np.maximum(p[...,1]-.33,-p[...,1])),'#22365f',*leg_box(j,k,.38),.012); w.add(shoe(j,k,1.2,.15,.052,1.12),'#ffffff',*leg_box(j,k,.24),.013); w.add(sole(j,k,1.2,1.12),'#ff8a3c',*leg_box(j,k,.06),.012); w.add(band(shoe(j,k,1.2,.15,.052,1.12),.013,lambda p:np.maximum(np.abs(p[...,2]-.02)-.018,.03-p[...,1])),'#2f7bf0',*leg_box(j,k,.14),.0095)
    w.add(un(box((0,y+.32,-.165),(.105,.14,.062),.04),box((0,y+.26,-.225),(.075,.07,.03),.02)),'#ffb52e',(-.16,y+.14,-.29),(.16,y+.5,-.07),.012,'chest'); w.add(box((0,y+.43,-.17),(.107,.012,.066),.008),'#8a4b1f',(-.16,y+.38,-.27),(.16,y+.48,-.07),.0095,'chest')
    hx=j['head']; c=L(0,hx[1]+.12,hx[2]); H=un(ell(c+L(0,.012,0),(.09,.1,.1)),ell(c+L(0,-.055,.03),(.05,.05,.056)),k=.05)
    w.add(un(H,ell(c+L(0,-.028,.1),(.006,.008,.01)),k=.01),skin,*headbox(j),.0105,'head'); w.add(mir(ell(c+L(.039,-.006,.088),(.0195,.027,.013),yaw=.32)),'#2446a8',*headbox(j),.0058,'head'); w.add(mir(ell(c+L(.033,.008,.1035),(.008,.011,.005))),'#ffffff',*headbox(j),.0045,'head',1); w.add(mir(cap(c+L(.02,.04,.099),c+L(.058,.04,.084),.0035)),'#2a1c2c',*headbox(j),.0055,'head')
    hc='#3a2440'; w.add(cap(c+L(-.014,-.058,.090),c+L(.014,-.058,.090),.0055),'#c4566b',*headbox(j),.0055,'head'); w.add(un(cut(fat(ell(c+L(0,.022,-.008),(.1,.105,.112)),.004),un(ell(c+L(0,-.03,.115),(.082,.075,.085)),box(c+L(0,-.14,.02),(.2,.09,.2)))),*[cap(c+L(x,.095,.085),c+L(x*1.5+.004,.028+abs(x)*.1,.108-abs(x)*.25),.02,.006) for x in (-.055,-.03,-.005,.022,.05)],*[cap(c+L(s*.090,.06,.045),c+L(s*.098,-.15,.05),.024,.006) for s in (1,-1)],k=.012),hc,*headbox(j),.0095,'head'); w.add(un(*[ell(c+L(s*.05,.135,-.09),(.05,.036,.02),roll) if 0 else ell(c+L(s*.05,.135,-.085),(.052,.036,.022)) for s in (1,-1)],ell(c+L(0,.13,-.085),(.02,.02,.025))),'#ff8a3c',*headbox(j),.0095,'head')
    w.add(un(mir(cyl(c+L(.085,.0,0),c+L(.108,0,0),.034,.03,.008)),torus(c+L(0,.01,0),.112,.008,axis=2)) if 0 else mir(cyl(c+L(.09,.0,0),c+L(.114,0,0),.034,.03,.008)),'#f7f7f2',*headbox(j),.0095,'head')
    return w
def anime_boy():
    j=rest(sw=.17,hip=.095,leg=1.04); w=Who(j); T=trunk(j,.148,.094,.108,.12); A=[arm(j,k,1.0) for k in 'LR']; lo,hi=bb(j); y=j['hips'][1]; skin='#f0bf98'
    w.add(un(T,*A,k=.03),skin,lo,hi,.017); tee=un(fat(T,.016),*[fat(a,.022) for a in A],k=.04)
    w.add(lambda p:np.maximum(np.maximum(tee(p),(y+.0)-p[...,1]),np.maximum(np.abs(p[...,0])-j['armL'][0]-.17,p[...,1]-(y+.50)-np.abs(p[...,0])*.1)),'#fbfaf4',(-.45,y-.05,-.2),(.45,y+.62,.2),.016)
    vest=lambda p:np.maximum(np.maximum(fat(T,.03)(p),(y+.1)-p[...,1]),np.maximum(np.abs(p[...,0])-.172,np.where(p[...,2]>0,.045-np.abs(p[...,0]),p[...,1]-(y+.52)))); w.add(vest,'#e8322b',(-.21,y+.04,-.2),(.21,y+.62,.2),.013)
    legs=un(*[un(cap(j['thigh'+k],j['shin'+k],.098,.082),cap(j['shin'+k],j['foot'+k]+L(0,.08,0),.085,.072),k=.04) for k in 'LR']); pants=un(lambda p:np.maximum(legs(p),np.minimum(.016-np.abs(p[...,0]),(y-.10)-p[...,1]).clip(-1,1)*0+np.where(p[...,1]<y-.10,.014-np.abs(p[...,0]),-1)),ell((0,y,0),(.15,.1,.115)),k=.03); w.add(pants,'#2b2f45',lo,(1,y+.14,.24),.017)
    w.add(torus((0,y+.055,0),.125,.03,1.2),'#e8322b',(-.19,y-.01,-.19),(.19,y+.12,.19),.012,'hips'); w.add(un(ell((.03,y+.04,.15),(.04,.03,.025)),ell((-.03,y+.04,.15),(.04,.03,.025))),'#e8322b',(-.1,y-.02,.1),(.1,y+.1,.2),.0095,'hips')
    for k in 'LR':
        s=1 if k=='L' else -1; f=j['fore'+k]; h=j['hand'+k]
        w.add(fist(j,k,1.08),'#2b2f45',*arm_box(j,k),.0095); w.add(cyl(f+(h-f)*.72,h,.037,.037,.006),'#e8322b',*arm_box(j,k),.0095); w.add(shoe(j,k,1.28,.17,.06,1.1),'#e8322b',*leg_box(j,k,.27),.0135); w.add(sole(j,k,1.28,1.1),'#ffffff',*leg_box(j,k,.06),.012); w.add(band(shoe(j,k,1.28,.17,.06,1.1),.013,lambda p:.1-p[...,2]),'#ffffff',*leg_box(j,k,.14),.0105)
    hx=j['head']; c=L(0,hx[1]+.12,hx[2]); H=un(ell(c+L(0,.012,0),(.09,.1,.1)),ell(c+L(0,-.055,.028),(.056,.052,.06)),k=.05)
    w.add(un(H,ell(c+L(0,-.026,.1),(.008,.01,.012)),*[ell(c+L(s*.09,-.005,0),(.012,.026,.018)) for s in (1,-1)],k=.01),skin,*headbox(j),.0105,'head'); w.add(mir(ell(c+L(.038,-.002,.090),(.016,.019,.012),yaw=.3)),'#3a1512',*headbox(j),.0058,'head'); w.add(mir(ell(c+L(.033,.006,.102),(.005,.006,.004))),'#ffffff',*headbox(j),.0045,'head',1); w.add(mir(cap(c+L(.018,.032,.1),c+L(.06,.044,.083),.0055)),'#1c1512',*headbox(j),.0055,'head')
    rng=np.random.default_rng(3); sp=[]
    for a in range(26):
        th=a*2.399; u=1-(a+.5)/26*1.05; r=np.sqrt(max(0,1-u*u)); d=L(np.cos(th)*r,u,np.sin(th)*r)
        if d[2]>.35 and d[1]<.45: continue
        q=c+L(0,.02,-.01)+d*L(.085,.09,.095); sp.append(cap(q,q+norm(d+L(0,.35,-.35))*(.085+rng.random()*.03),.032,.003))
    w.add(un(cut(ell(c+L(0,.024,-.01),(.1,.104,.11)),un(ell(c+L(0,-.04,.115),(.09,.08,.09)),box(c+L(0,-.13,.02),(.2,.08,.2)))),*sp,k=.012),'#f4f0e6',(-.26,j['head'][1]-.1,-.28),(.26,j['head'][1]+.44,.26),.0115,'head')
    w.add(band(ell(c+L(0,.02,0),(.1,.112,.112)),.004,lambda p:np.abs(p[...,1]-c[1]-.066-(p[...,2]-c[2])*.12)-.012),'#2b2f45',*headbox(j),.0085,'head'); w.add(mir(cyl(c+L(.045,.082,.085),c+L(.052,.09,.122),.034,.032,.007)),'#2b2f45',*headbox(j),.0085,'head'); w.add(mir(cyl(c+L(.047,.083,.11),c+L(.053,.091,.127),.024,.024,.004)),'#ffb52e',*headbox(j),.0065,'head',1)
    return w
def yarn(col,dark,light,hair,girl):
    j=rest(sw=.15,hip=.085,leg=.74,arm=.92,neck=.92); w=Who(j); y=j['hips'][1]; lo,hi=bb(j,.3)
    T=un(ell((0,y+.2,0),(.15,.24,.125)),ell((0,y+.02,0),(.165,.13,.14)),k=.05); A=[cap(j['arm'+k]*L(.7,1,1),j['hand'+k],.056,.05) for k in 'LR']; G=[cap(j['thigh'+k],j['foot'+k],.068,.058) for k in 'LR']
    w.add(un(T,*A,k=.03),col,lo,hi,.019,None,3); w.add(un(*G,cap((-.06,y,0),(.06,y,0),.13),k=.03),dark,lo,(1,y+.0,.24),.018,None,3)
    for q,cc in ((.13,light),(.21,light)): w.add(lambda p,q=q:np.maximum(T(p)-.006,np.abs(p[...,1]-(y+q))-.022),cc,(-.21,y+q-.05,-.19),(.21,y+q+.05,.19),.011,None,3)
    for k in 'LR':
        s=1 if k=='L' else -1; h=j['hand'+k]
        w.add(un(ell(h+L(s*.045,0,0),(.075,.055,.06)),ell(h+L(s*.03,.0,.06),(.03,.028,.035)),k=.02),light,*arm_box(j,k),.0125,None,3); w.add(cyl(h-L(s*.03,0,0),h-L(s*.0,0,0),.062,.062,.015),dark,*arm_box(j,k),.0115,None,3)
        x=j['foot'+k][0]; w.add(un(ell((x,.06,.05),(.075,.065,.125)),ell((x,.075,-.02),(.066,.07,.066)),k=.03),light,*leg_box(j,k,.2),.0135,None,3); w.add(cyl((x,.12,-.012),(x,.17,-.012),.072,.072,.018),dark,*leg_box(j,k,.24),.0115,None,3)
    hx=j['head']; c=L(0,hx[1]+.15,hx[2]); R=.185; H=ell(c,(R*1.04,R*.96,R)); hb=((-.36,c[1]-.3,-.32),(.36,c[1]+.42,.32))
    w.add(H,'#f3d8bb',*hb,.0145,'head',3); w.add(mir(cyl(c+L(.07,.01,.165),c+L(.078,.012,.192),.03,.029,.007)),'#1c1a1c',*hb,.0075,'head',4); w.add(un(*[cyl(c+L(s*.074+a,.011+b,.19),c+L(s*.076+a,.012+b,.196),.005,.005,.002) for s in (1,-1) for a in (-.009,.009) for b in (-.009,.009)]),'#f6efe0',*hb,.0045,'head')
    w.add(un(*[cap(c+L(np.sin(a)*.05,-.045-np.cos(a)*.028+.01,.176),c+L(np.sin(a+.32)*.05,-.045-np.cos(a+.32)*.028+.01,.176),.006) for a in np.arange(-1.1,1.05,.32)]),'#7c2b2b',*hb,.0055,'head',4); w.add(mir(ell(c+L(.12,-.045,.135),(.032,.024,.014),yaw=.7)),'#ef9f90',*hb,.0085,'head',4)
    w.add(cut(ell(c+L(0,.012,-.012),(R*1.12,R*1.06,R*1.08)),un(ell(c+L(0,-.05,.17),(.17,.14,.17)),box(c+L(0,-.21,0),(.4,.12,.4)))),hair,*hb,.0145,'head',5)
    if girl: # two braids, held up by bobbles
        for s in (1,-1): w.add(un(*[ell(c+L(s*(.2+.018*i+.0*i),-.03-.058*i,-.03-.004*i),(.046-.004*i,.042,.044-.003*i)) for i in range(5)],k=.008),hair,*hb,.0115,'head',5); w.add(un(torus(c+L(s*.272,-.29,-.05),.02,.013),ell(c+L(s*.275,-.325,-.05),(.026,.03,.026)),k=.01),light,(-.36,c[1]-.42,-.2),(.36,c[1]-.2,.1),.0095,'head',3)
        w.add(lambda p:np.maximum(ell(c+L(0,.012,-.012),(R*1.16,R*1.1,R*1.13))(p),np.abs(p[...,2]-c[2]-.045)-.022),dark,*hb,.0125,'head',3)
        w.add(un(*[ell(c+L(s*.055-.0,.235,.05),(.055,.04,.024),pitch=0) for s in (1,-1)],ell(c+L(0,.232,.055),(.02,.022,.026))),light,*hb,.0115,'head',3)
    else:
        hat=lambda p:np.maximum(ell(c+L(0,.035,-.012),(R*1.17,R*1.22,R*1.15))(p),(c[1]+.052)-p[...,1]-(p[...,2]-c[2])*-.12); w.add(hat,col,*hb,.0145,'head',3); w.add(lambda p:np.maximum(ell(c+L(0,.035,-.012),(R*1.24,R*1.26,R*1.22))(p),np.abs(p[...,1]-c[1]-.072-(p[...,2]-c[2])*.12)-.035),light,*hb,.0135,'head',3); w.add(ell(c+L(0,.305,-.02),(.075,.072,.075)),light,*hb,.0135,'head',5)
    return w
ALL=dict(comic=[comic_blue,comic_red],noir=[noir_coat,noir_thief],summer=[anime_girl,anime_boy],yarn=[lambda:yarn('#2f6fd0','#1f3f86','#f4ecd8','#8a5a2f',False),lambda:yarn('#d8392f','#8c1f28','#f6d9a0','#e08a2a',True)])
if __name__=='__main__':
    for k,(a,b) in ALL.items():
        if len(sys.argv)>1 and k not in sys.argv[1:]: continue
        o=[a().bake(),b().bake()]; s='(self.PEOPLE_DATA=self.PEOPLE_DATA||{}).'+k+'='+json.dumps(o,separators=(',',':'))+';\n'; open('people_'+k+'.js','w').write(s); print(k,[x['count'] for x in o],len(s)//1024,'KB',flush=True)

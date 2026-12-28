"""Style 2: everything is a chalk drawing on the street, only the can is real. python3 chalk.py [scale]"""
from kids import *
from PIL import Image, ImageDraw, ImageFont
import numpy as np
from scipy import ndimage as nd
from HersheyFonts import HersheyFonts
q=float(sys.argv[1]) if len(sys.argv)>1 else 1; SZ=(int(1600*q),int(900*q)); SP=28 if q>=1 else 20; T=os.environ.get('OUT','.')+'/'
PX=430 if q>=1 else 300; GW,GH=13.6,9.6; TW,TH=int(GW*PX),int(GH*PX); rs=np.random.RandomState(5); rnd=random.Random(5)
C=dict(w=(.95,.94,.90),r=(.92,.05,.04),b=(.06,.27,.92),y=(1,.72,.06),g=(.20,.70,.25),o=(1,.36,.05),p=(.95,.52,.70),k=(.03,.03,.035),s=(.95,.62,.42),t=(.50,.26,.14))
layers=[]   # (color, mask), in order
def new(): return Image.new('L',(TW,TH))
def P(p): return ((p[0]+GW/2)*PX,(GH/2-p[1]+.0)*PX)
def smooth(pts,closed=False):
    p=np.array(pts,float)
    if len(p)<3: n=max(2,int(np.hypot(*(p[-1]-p[0]))/.03)); return np.stack([np.linspace(p[0][i],p[-1][i],n) for i in (0,1)],1)
    if closed: p=np.vstack([p[-1],p,p[0],p[1]])
    else: p=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]])
    o=[]
    for i in range(1,len(p)-2):
        for t in np.linspace(0,1,14,endpoint=False): a,b,c,d=p[i-1:i+3]; o.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    o.append(p[-2]); return np.array(o)
def wob(L,k=.012):
    n=len(L); j=np.stack([nd.gaussian_filter1d(rs.randn(n+20),4)[10:10+n] for _ in (0,1)],1)*k*3; return L+j
def draw(im,L,w):
    d=ImageDraw.Draw(im); pts=[P(p) for p in L]; W_=w*PX; d.line(pts,fill=255,width=int(W_),joint='curve')
    for p in (pts[0],pts[-1]): d.ellipse((p[0]-W_/2,p[1]-W_/2,p[0]+W_/2,p[1]+W_/2),fill=255)
def line(pts,c='w',w=.045,sm=True,closed=False,twice=True,st=1):
    im=new(); L=smooth(pts,closed) if sm else np.array(pts,float)
    if closed and not sm: L=np.vstack([L,L[:1]])
    if not sm: L=np.vstack([np.stack([np.linspace(a[i],b[i],max(2,int(np.hypot(*(b-a))/.04))) for i in (0,1)],1) for a,b in zip(L[:-1],L[1:])])
    draw(im,wob(L),w)
    if twice: draw(im,wob(L)+rs.randn(2)*.006,w*.7)
    layers.append((c,im,st))
def fill(pts,c,ang=35,gap=.052,w=.05,closed=True,sm=True,solid=.62):
    m=new(); L=smooth(pts,True) if sm else np.array(pts,float); ImageDraw.Draw(m).polygon([P(p) for p in L],fill=255)
    x0,y0=L.min(0)-.1; x1,y1=L.max(0)+.1; cx,cy=(x0+x1)/2,(y0+y1)/2; R=math.hypot(x1-x0,y1-y0)/2; a=math.radians(ang); u=np.array([math.cos(a),math.sin(a)]); v=np.array([-u[1],u[0]]); h=new()
    for t in np.arange(-R,R,gap): p=np.array([cx,cy])+v*t; draw(h,wob(smooth([p-u*R,p+u*R]),.02),w*rnd.uniform(.7,1.1))
    ma=np.asarray(m); layers.append(('ERASE',m,1)); layers.append((c,Image.fromarray(np.minimum(ma,np.maximum(np.asarray(h),(ma*solid).astype('uint8')))),1))
def dot(p,r,c='w'): im=new(); x,y=P(p); d=ImageDraw.Draw(im); d.ellipse((x-r*PX,y-r*PX*1.1,x+r*PX,y+r*PX*1.1),fill=255); layers.append((c,im,1.2))
def oval(p,rx,ry,n=14,rot=0): a=math.radians(rot); return [(p[0]+rx*math.cos(t)*math.cos(a)-ry*math.sin(t)*math.sin(a),p[1]+rx*math.cos(t)*math.sin(a)+ry*math.sin(t)*math.cos(a)) for t in np.linspace(0,math.tau,n,endpoint=False)]
HF=HersheyFonts(); HF.load_default_font('futural')
def write(s,p,h,c='w',w=.045,rot=0,gap=1.0):
    segs=list(HF.strokes_for_text(s)); segs=[[(x,y) for x,y in st] for st in segs]; X=[x for st in segs for x,_ in st]; Y=[y for st in segs for _,y in st]; k=h/(max(Y)-min(Y)); mx,my=(min(X)+max(X))/2,(min(Y)+max(Y))/2; a=math.radians(rot)
    for st in segs:
        L=[((x-mx)*k*gap,(y-my)*-k) for x,y in st]; L=[(p[0]+x*math.cos(a)-y*math.sin(a),p[1]+x*math.sin(a)+y*math.cos(a)) for x,y in L]
        if len(L)==1: dot(L[0],w*.7,c)
        else: line(L,c,w,sm=False)
def puffy(s,p,size,c,o='w',rot=0):
    f=ImageFont.truetype(F+'Bangers-Regular.ttf',int(size*PX)); m=new(); d=ImageDraw.Draw(m); x,y=P(p); d.text((x,y),s,font=f,fill=255,anchor='mm'); m=m.rotate(rot,center=(x,y),resample=Image.BICUBIC); ma=np.asarray(m)>127
    di=nd.distance_transform_edt(~ma); do=nd.distance_transform_edt(ma); lw=.028*PX; h=new()
    b=m.getbbox(); 
    for t in range(-TH//8,int((b[2]-b[0])+(b[3]-b[1])),int(.045*PX)): draw(h,wob(smooth([((b[0]+t)/PX-GW/2,GH/2-b[1]/PX),((b[0]+t-(b[3]-b[1])*.6)/PX-GW/2,GH/2-b[3]/PX)]),.012),.034)
    ins=np.where(ma&(do>lw*.9),np.maximum(np.asarray(h)/255.,.35),0); layers.append((c,Image.fromarray((ins*255).astype('uint8')),1)); ed=np.clip(lw-np.minimum(np.where(ma,do,di),99),0,1); layers.append((o,Image.fromarray((ed*255).astype('uint8')),1))
# --- the drawing
puffy('KICK  THE  CAN',(0,2.62),.92,'y',rot=1.5)
def score(x,n,c,s):
    line([(x-.62,1.78),(x+.62,1.80),(x+.60,2.98),(x-.62,2.96)],c,.05,False,True); write(n,(x,2.4),.72,'w',.075)
score(-3.55,'12','r',1); score(3.55,'9','b',-1)
def kidface(c,r,col,hat,grin):
    x,y=c; fill(oval(c,r,r*.96),'s' if col=='r' else 't',20,solid=.6); line(oval(c,r,r*.96),'w',.045,closed=True)
    if hat=='cap': cap=[(x-r*1.05,y+r*.22),(x-r*.8,y+r*.85),(x,y+r*1.18),(x+r*.8,y+r*.85),(x+r*1.03,y+r*.30),(x,y+r*.42)]; fill(cap,col,10); line(cap,'w',.045,closed=True); br=[(x-r*.95,y+r*.28),(x-r*1.75,y+r*.18),(x-r*1.7,y+r*.38),(x-r*.95,y+r*.52)]; fill(br,col,0); line(br,'w',.04,closed=True)
    else: cap=[(x-r*1.03,y+r*.35),(x-r*.85,y+r*1.0),(x,y+r*1.35),(x+r*.85,y+r*1.0),(x+r*1.03,y+r*.35),(x,y+r*.45)]; fill(cap,col,80); line(cap,'w',.045,closed=True); fill(oval((x+.02,y+r*1.52),r*.26,r*.26),'w',40); line([(x-r*1.0,y+r*.42),(x,y+r*.56),(x+r*1.0,y+r*.42)],'w',.06)
    lk=.05 if col=='r' else -.05
    for s in (-1,1): e=(x+s*r*.36+lk,y+r*.06); fill(oval(e,r*.19,r*.25),'w',30,solid=.95); dot((e[0]+lk*.7,e[1]-.01),r*.10,'k')
    if col=='b': line([(x-r*.68,y+r*.26),(x-r*.22,y+r*.40)][::-1] if 0 else [(x-r*.70,y+r*.44),(x-r*.22,y+r*.28)],'k',.05); line([(x+r*.62,y+r*.44),(x+r*.10,y+r*.28)],'k',.05)
    mth=[(x-r*.45,y-r*.32),(x,y-r*.42),(x+r*.52,y-r*.28),(x+r*.35,y-r*.66),(x,y-r*.76),(x-r*.3,y-r*.62)] if grin else None
    if mth: fill(mth,'k',0,solid=1); line(mth,'w',.03,closed=True); line([(x-r*.38,y-r*.43),(x,y-r*.52),(x+r*.42,y-r*.42)],'w',.04)
    else: line([(x-r*.55,y-r*.30),(x-r*.2,y-r*.52),(x+r*.2,y-r*.52),(x+r*.45,y-r*.36)],'k',.05)
def shoe2(p,rot,col):
    a=math.radians(rot); S=[(-.16,.10),(.05,.12),(.20,.05),(.34,.0),(.35,-.10),(-.17,-.11)]; S=[(p[0]+x*math.cos(a)-y*math.sin(a),p[1]+x*math.sin(a)+y*math.cos(a)) for x,y in S]; fill(S,col,rot,solid=.6); line(S,'w',.045,closed=True)
def limb(L,c='s',w=.13): line(L,'w',w+.055); line(L,c,w*.95,st=1.7); line(L,c,w*.7,st=1.7)
# red, mid-kick
limb([(-2.1,-.25),(-2.28,-.75),(-2.32,-1.2)],'s'); shoe2((-2.28,-1.32),0,'r'); limb([(-1.98,-.25),(-1.5,-.32),(-1.06,-.02)],'s'); shoe2((-.98,.08),52,'r')
limb([(-2.25,.42),(-2.78,.45),(-3.05,.85)],'s'); 
bod=[(-2.32,.55),(-1.88,.55),(-1.78,.1),(-1.82,-.2),(-2.3,-.2),(-2.36,.1)]; fill(bod,'r',60); line(bod,'w',.045,closed=True); sh=[(-2.34,-.18),(-1.8,-.18),(-1.62,-.42),(-1.95,-.5),(-2.05,-.42),(-2.18,-.58),(-2.42,-.52)]; fill(sh,'y',-20); line(sh,'w',.045,closed=True)
limb([(-1.9,.42),(-1.5,.28),(-1.22,.52)],'s'); kidface((-2.05,1.02),.46,'r','cap',True)
# the kick
for k in range(3): line([(-.52+k*.16,.12+k*.05),(-.28+k*.2,.34-k*.02),(-.02+k*.17,.42-k*.06)],'w',.04)
st=[(-.62+(.42 if i%2==0 else .22)*math.cos(i*math.pi/8+.2),.28+(.42 if i%2==0 else .22)*math.sin(i*math.pi/8+.2)) for i in range(16)]; line(st,'o',.05,False,True)
puffy('CLANG!',(.05,1.42),.56,'o',rot=9)
# blue draws a hole in its way
hole=oval((1.12,-.86),.74,.40); fill(hole,'k',0,solid=1); layers.append(('k',layers[-1][1],1)); line(oval((1.12,-.86),.74,.40,22),'w',.055,closed=True); line(oval((1.13,-.92),.56,.27,18),'b',.035,closed=True); line(oval((1.14,-.98),.36,.15,14),'b',.03,closed=True)
limb([(2.72,-.2),(2.86,-.7),(2.72,-1.12)],'t'); shoe2((2.70,-1.24),180,'b') if 0 else None; limb([(2.98,-.2),(3.2,-.66),(3.2,-1.12)],'t')
for X in (2.7,3.18): S=[(X+.16,-1.13),(X-.05,-1.11),(X-.34,-1.22),(X-.35,-1.34),(X+.17,-1.35)]; fill(S,'b',0,solid=.6); line(S,'w',.045,closed=True)
bod=[(2.58,.55),(3.08,.55),(3.16,.1),(3.12,-.2),(2.6,-.2),(2.54,.1)]; fill(bod,'b',120); line(bod,'w',.045,closed=True); sh=[(2.56,-.18),(3.14,-.18),(3.26,-.55),(2.98,-.58),(2.86,-.42),(2.78,-.58),(2.54,-.52)]; fill(sh,'g',20); line(sh,'w',.045,closed=True)
limb([(3.04,.4),(3.5,.2),(3.22,-.08)],'t'); limb([(2.64,.4),(2.25,.12),(2.02,-.30)],'t'); kidface((2.76,1.02),.46,'b','beanie',False)
# what else there is to draw: the row at the bottom
def slot(x,c): line([(x-.38,-2.42),(x+.38,-2.40),(x+.37,-1.72),(x-.38,-1.72)],c,.04,False,True)
for x,c in ((-3.0,'r'),(-2.12,'r'),(-1.24,'r'),(1.24,'b'),(2.12,'b'),(3.0,'b')): slot(x,c)
for x in (-3.0,3.0):   # banana peel
    for L in ([(x,-1.93),(x-.17,-1.98),(x-.26,-2.12),(x-.29,-2.29)],[(x,-1.93),(x+.03,-2.1),(x-.02,-2.31)],[(x,-1.93),(x+.17,-1.98),(x+.26,-2.12),(x+.29,-2.29)]): line(L,'y',.10,st=1.5)
    line([(x,-1.93),(x+.03,-1.79)],'t',.07,st=1.5)
for x in (-2.12,2.12): fill(oval((x,-2.08),.27,.17),'k',0,solid=1); line(oval((x,-2.08),.27,.17),'w',.04,closed=True)
for x in (-1.24,1.24):   # a spring
    line([(x+(.17 if i%2 else -.17),-2.32+i*.065) for i in range(9)],'g',.035,False); line([(x-.2,-1.8),(x+.2,-1.8)],'w',.05)
write('0:47',(0,-2.06),.44,'w',.06)
line([(-.55,-1.5),(.3,-1.5)],'w',.03) if 0 else None
for s in (oval((-.55,-1.0),.09,.09),): 
    c=(-.62,-.98); [line(oval((c[0]+.13*math.cos(a),c[1]+.13*math.sin(a)),.07,.07,8),'p',.035,closed=True) for a in np.linspace(0,math.tau,5,endpoint=False)]; dot(c,.05,'y')
# --- the asphalt
def nz(s,sd): r=np.random.RandomState(sd); z=nd.zoom(r.randn(int(TH/s)+4,int(TW/s)+4).astype('f4'),s,order=1)[:TH,:TW]; return z
k=PX/520; h=nd.gaussian_filter(np.random.RandomState(1).randn(TH,TW).astype('f4'),2.4*k); h/=h.std(); h2=nd.gaussian_filter(np.random.RandomState(2).randn(TH,TW).astype('f4'),5*k); h2/=h2.std(); hh=.62*h+.6*h2; fine=nd.gaussian_filter(np.random.RandomState(3).randn(TH,TW).astype('f4'),.8); fine/=fine.std()
big=nz(180*k,4)*.5+nz(60*k,6)*.3; g=np.clip(.150+.030*hh+.018*fine+.016*big,.02,.5); st=nz(7*k,8); g=np.where(st>2.1,g+.12,g); im=g[...,None]*np.array([1.0,.99,1.03])
crack=new(); L=[(-4.8,.1)]; 
while L[-1][0]<-2.9: L.append((L[-1][0]+.12,L[-1][1]+rnd.uniform(-.1,.075)))
cm=np.asarray(crack)/255.
tooth=np.clip((hh+1.35)/1.5,0,1)*.9+.1
dust=np.zeros((TH,TW),'f4'); cov=np.zeros((TH,TW),'f4')
for c,m,s in layers:
    a=nd.gaussian_filter(np.asarray(m).astype('f4')/255,1.2*k)
    if c=='ERASE': continue
    if c=='k': al=np.clip(a*1.1,0,1)*(.80+.2*tooth); im=im*(1-al[...,None])+np.array(C['k'])*al[...,None]; continue
    al=np.clip(a*(.72+.5*tooth)*s-.08*(1-tooth),0,1)*(.80+.10*np.clip(big,-1,1)); al=np.clip(al,0,.94); im=im*(1-al[...,None])+np.array(C[c])*al[...,None]
    dust=np.maximum(dust,nd.uniform_filter(a,int(26*k)))
sm=np.clip(dust*.10*tooth,0,1)[...,None]; im=im*(1-sm)+.8*sm
srgb=np.where(im<.0031,im*12.92,1.055*np.clip(im,1e-5,1)**(1/2.4)-.055); Image.fromarray((np.clip(srgb,0,1)*255).astype('uint8')).save(T+'ground.png'); Image.fromarray((np.clip(hh*.13+.5,0,1)*255).astype('uint8')).save(T+'height.png')
# --- the real things
clear(); label(T+'label2.png')
camera((0,-3.7,6.5),(0,.04,0),64)
d=mesh([(-GW/2,-GH/2,0),(GW/2,-GH/2,0),(GW/2,GH/2,0),(-GW/2,GH/2,0)],[(0,1,2,3)]); uv=d.uv_layers.new(); [setattr(uv.data[i],'uv',u) for i,u in enumerate(((0,0),(1,0),(1,1),(0,1)))]
add(d,image(T+'ground.png',.93,bump=T+'height.png'))
with at((.38,.42,.42),(24,34,-20)):
    with at((0,0,-.31)): can(.225,.60,image(T+'label2.png',.45,coat=.25),mat('d8d8d8',.2,1,bump=.2),((-1.45,.4,.42,.2),(.6,.75,.4,.15),(-2.6,.2,.4,.15)))
def stick(p,yaw,c,l=.42,r=.055,z=None):
    with at((p[0],p[1],r if z is None else z),(0,0,yaw)): cyl((-l/2,0,0),(l/2,0,0),r,mat(c,.95,bump=.8,scale=70,var=.12),r*.86,bevel=.012)
with at((1.93,-.36,.12),(0,-24,52)): cyl((-.02,0,0),(.44,0,0),.05,mat('4f86f0',.95,bump=.8,scale=70),.058,bevel=.012)
stick((-4.05,-1.0),35,'ee4a40'); stick((-3.75,-1.12),-12,'f6d04a',.3); stick((4.0,-.3),70,'f6f3ea',.5); stick((.35,-1.62),8,'f59ac0',.26)
rnd=random.Random(3)
for x,y,a,c in ((-.9,-1.32,30,'c8762a'),(4.05,1.2,100,'b8522a'),(-4.1,1.3,200,'d09a34'),(1.75,1.9,300,'c8762a')):
    v=[(0,0,0)]+[((.06+.13*(1-abs(i-6)/6)*(1 if i%2 else .62))*math.sin(i/12*math.tau)*1.0,.17-.2*math.cos(i/12*math.tau)-.17,.03+.03*math.cos(i*1.7)) for i in range(12)]
    with at((x,y,.015),(6,8,a),1.1): add(mesh(v,[(0,i+1,(i+1)%12+1) for i in range(12)]),mat(c,.7,var=.2,scale=20)); tube([(0,.15,.05),(0,0,.02),(0,-.28,.03)],.007,mat('7a4a22',.8))
lamp('SUN',(0,0,5),6.5,'ffd09a',to=(3.0,1.7,2.5),angle=1.2); world('9fb4e0',.5)
render(T+'chalk_scene.png',SZ,SP,view='Standard',exposure=-.12)
n=np.asarray(Image.open(T+'chalk_scene.png').convert('RGB')).astype(float); y,x=np.mgrid[-1:1:n.shape[0]*1j,-1:1:n.shape[1]*1j]; n*=(1-.20*np.clip(x**2+y**2-.6,0,2))[...,None]; Image.fromarray(np.clip(n,0,255).astype('uint8')).save(T+'chalk.png')

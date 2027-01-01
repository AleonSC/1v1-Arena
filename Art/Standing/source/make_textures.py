# Makes the textures, dirtier than they are in the Model-Storage repo, then packs them and the models into art_data.js. Run make_models.py first.
import sys,os,json,base64
import numpy as np
from PIL import Image,ImageFilter,ImageEnhance
S=sys.argv[1].rstrip("/")+"/Assets/Models/RE4R/";T=S+"Shared Textures/";O=sys.argv[2].rstrip("/")+"/"
r=np.random.default_rng(7)
def fbm(n,b,seed,aniso=(1,1)):
    g=np.random.default_rng(seed);f=np.fft.fft2(g.normal(size=(n,n)));y=np.fft.fftfreq(n)[:,None]*n*aniso[0];x=np.fft.fftfreq(n)[None]*n*aniso[1];k=np.hypot(x,y);k[0,0]=1;a=np.real(np.fft.ifft2(f/k**b));a-=a.min();return a/a.max()
def st(a,lo,hi):return np.clip((a-lo)/(hi-lo),0,1)
def eq(a):s=np.argsort(np.argsort(a.ravel()));return (s/s.size).reshape(a.shape)
def img(p,n=512):return np.asarray(Image.open(p).convert('RGB').resize((n,n),Image.LANCZOS),float)/255
def save(a,n,q=82):Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).save(O+n+'.webp',quality=q)
def normal(h,s):dx=(np.roll(h,-1,1)-np.roll(h,1,1))*s;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*s;n=np.dstack([-dx,dy,np.ones_like(h)]);n/=np.linalg.norm(n,axis=2,keepdims=True);return n*.5+.5
def lum(a):return a@np.array([.3,.59,.11])
def tone(a,k,c):l=lum(a)[...,None];return (l+(a-l)*k)*np.array(c)
n=512
blot=eq(fbm(n,1.7,1));fine=eq(fbm(n,1.0,2));streak=eq(fbm(n,1.5,3,(.16,1)))
save(np.dstack([blot,fine,streak]),'grime',90)
def mul(a,m):return a*m[...,None]
cr=np.abs(fbm(n,1.9,11)-.5);crack=1-st(cr,.0,.006)*1
# brick, plaster, concrete, wood, metal, cloth
b=img(T+'Brick_540b5d1b.png');b=tone(b,.75,(.78,.7,.64));save(mul(b,.62+.5*fine*st(blot,0,.8)),'brick');Image.open(T+'2c9df12f.png').convert('RGB').save(O+'brick_n.webp',quality=88)
p=img(T+'Plaster_235aa94a.png');h=fine*.3+fbm(n,2,21)*1.5-crack*.5;save(mul(tone(p,.3,(.9,.86,.79)),(.68+.38*eq(fbm(n,1.4,22)))*(1-crack*.45)),'plaster');save(normal(h,3),'plaster_n',88)
pit=st(eq(fbm(n,.7,31)),.93,1);h=eq(fbm(n,1.5,32))*.5-pit*.6-crack*.6;c=.52+.3*eq(fbm(n,1.3,33))-pit*.2-crack*.25;save(np.dstack([c*1.0,c*.97,c*.92]),'concrete');save(normal(h,4),'concrete_n',88)
w=img(T+'Planks_8969bea8.png');save(mul(tone(w,.6,(.95,.88,.78)),.55+.5*eq(fbm(n,1.3,41,(1,.2)))),'wood');Image.open(T+'526a3c07.png').convert('RGB').resize((n,n)).save(O+'wood_n.webp',quality=88)
rust=st(eq(fbm(n,1.5,51)),.58,.75);sc=st(eq(fbm(n,.9,52,(1,.1))),.96,1);m=np.dstack([.82+0*rust]*3)*(.72+.32*fine)[...,None];ru=np.dstack([.75+.3*fine,.42+.2*fine,.26+.1*fine]);m=m*(1-rust[...,None]*.75)+ru*rust[...,None]*.75;m+=sc[...,None]*.2;save(m,'metal');save(normal(rust*.4+fine*.35*rust+sc*.2,3),'metal_n',88)
y,x=np.mgrid[0:n,0:n];weave=.5+.25*np.sin(x*np.pi/2)*1+.25*np.sin(y*np.pi/2);cl=.62+.3*eq(fbm(n,1.4,61))+.1*(weave-.5);save(np.dstack([cl]*3),'cloth')
fold=np.asarray(Image.open(T+'ea8a92f5.png').convert('RGB').resize((n,n)),float)/255;save(fold*.6+np.array([.5,.5,1])*.4,'cloth_n',88)
# ground: cobbles and mud, and one map of where the mud, soot and water are
g=img(T+'b23d4056.png');save(mul(tone(g,.35,(.62,.6,.57)),.7+.5*fine),'cobble',84);Image.open(T+'1681a07b.png').convert('RGB').resize((n,n)).save(O+'cobble_n.webp',quality=88)
gm=np.asarray(Image.open(T+'1681a07b.png').size);cob=img(T+'b23d4056.png');save(normal(np.asarray(Image.fromarray((lum(cob)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)),float)/255,5),'cobble_n',88)
st1=st(eq(fbm(n,.55,71)),.8,1);h=eq(fbm(n,1.7,72))*1.1+st1*.35+fine*.2;mu=.36+.3*eq(fbm(n,1.5,73))+st1*.16;save(np.dstack([mu*.92,mu*.8,mu*.66]),'mud',84);save(normal(h,4.5),'mud_n',88)
W,H=768,960;ph=lambda s,b:np.asarray(Image.fromarray((eq(fbm(1024,b,s))*255).astype(np.uint8)).crop((0,0,W,H)),float)/255
yy,xx=np.mgrid[0:H,0:W];X=(xx+.5)/W*48-24;Z=(yy+.5)/H*60-30
mud=st(ph(81,1.9)*.75+.25*ph(82,1.1),.38,.62);road=np.exp(-(X/9)**4);mud=np.clip(mud*(1-.45*road)+(np.abs(X)>10)*.35,0,1)
soot=np.zeros_like(X);water=st(ph(83,2.2),.8,.86)
for cx,cz,R,k in[(0,0,5.5,.75),(-4.2,16,4,.8),(4.2,-16,4,.8),(5.3,14,4,.55),(-5.3,-14,4,.55),(-1.5,5.5,2.6,.95),(1.5,-5.5,2.6,.95),(9,-22,2.4,.9),(-9,22,2.4,.9),(-16,10,4,.5),(16,-10,4,.5)]:
    d=np.hypot(X-cx,Z-cz)/R*(1+.5*(ph(84,1.4)-.5));soot=np.maximum(soot,k*np.exp(-d**2*1.6));mud=np.maximum(mud,np.exp(-d**4))
for off in(-1.05,1.05):   # the tank came up the street
    for sgn in(1,):
        t=np.abs(X-off-np.sin(Z*.12)*1.4)<.3;bars=(np.sin(Z*2*np.pi/.32)>-.2);mud=np.maximum(mud,t*.9);soot=np.maximum(soot,t*(.25+.25*bars))
save(np.dstack([mud,soot,water*st(mud,.3,.7)]),'floor',92)
# soldiers' cloth: one sheet each
def atlas(name,cols,hx):
    A=np.zeros((1024,1024,3));N=np.zeros((1024,1024,3))+np.array([.5,.5,1])
    L=[eq(np.asarray(Image.fromarray((fbm(512,1.75,s)*255).astype(np.uint8)).resize((1024,1024)),float)) for s in(91,92,93)]
    camo=np.zeros((1024,1024,3))+np.array(cols[0])
    for l,c,t in zip(L,cols[1:],(.6,.7,.82)):camo=np.where((l>t)[...,None],np.array(c),camo)
    gr=np.asarray(Image.fromarray((blot*255).astype(np.uint8)).resize((1024,1024)),float)/255;fi=np.tile(fine,(2,2))
    def put(x,y,w,h,tex,nrm=None,cam=0,gain=1.,col=(1,1,1),dirt=None):
        t=np.asarray(Image.open(tex).convert('RGB').resize((w,h),Image.LANCZOS),float)/255 if isinstance(tex,str) else tex
        s=np.s_[y:y+h,x:x+w]
        if cam:l=lum(t);l=l/l.mean();a=camo[s]*np.clip(.55+.45*l,0,2)[...,None]*(.7+.42*fi[s])[...,None]
        else:a=t*np.array(col)*gain*(.78+.3*fi[s])[...,None]
        md=st(gr[s],.62,.95)*.55 if dirt is None else np.clip(dirt+st(gr[s],.6,.9)*.4,0,.85);a=a*(1-md[...,None])+np.array([.25,.2,.15])*md[...,None]*(.6+.6*fi[s])[...,None];A[s]=a
        if nrm is not None:N[s]=np.asarray((Image.open(nrm) if isinstance(nrm,str) else Image.fromarray((nrm*255).astype(np.uint8))).convert('RGB').resize((w,h),Image.LANCZOS),float)/255
    dn=lambda h,k:np.repeat(st(np.linspace(0,1,h),.55,1)[:,None],k,1)*.6
    put(0,0,384,768,T+'352f4011.png',T+'6657bfe9.png',cam=1,dirt=dn(768,384)*0+.12);put(384,0,384,768,T+'22b474e2.png',T+'95cf7b56.png',cam=1)
    put(768,0,256,256,T+'df8acca0.png',T+'15d7bd38.png',gain=1.5);put(0,768,512,256,T+'6428ee90.png',T+'3928fa67.png')
    one=np.ones((256,256,3));put(768,256,256,256,one,fold,cam=1);wv=np.dstack([.72+.12*np.sign(np.sin(y[:256,:256]*np.pi/16))+.08*weave[:256,:256]]*3);put(768,512,256,256,wv,normal(np.tile(weave,(2,2))[:256,:256]*.3+(np.sin(y[:256,:256]*np.pi/16)>0)*.4,2))
    put(512,768,256,256,one*.9);put(768,768,256,256,one,dirt=np.zeros((256,256)))
    save(A,name,84);
    if hx:save(N,'kit_n',88)
atlas('kit_you',[(.33,.34,.23),(.24,.25,.15),(.42,.38,.27),(.15,.14,.1)],1);atlas('kit_rival',[(.3,.32,.34),(.2,.22,.25),(.4,.41,.41),(.12,.13,.15)],0)
a=Image.open(S+'Abandoned bus/Textures/Abandoned bus_Color.jpg').convert('RGB').resize((1024,1024),Image.LANCZOS);a=np.asarray(a,float)/255;f2=np.tile(fine,(2,2));g2=np.asarray(Image.fromarray((blot*255).astype(np.uint8)).resize((1024,1024)),float)/255;s2=np.asarray(Image.fromarray((streak*255).astype(np.uint8)).resize((1024,1024)),float)/255
a=tone(a,.55,(.7,.66,.62))*(.45+.6*f2)[...,None];so=st(g2*.7+s2*.3,.5,.75)[...,None]*.7;a=a*(1-so)+np.array([.1,.08,.065])*so;save(a,'bus',80)
for s,o,k in(('Abandoned bus/Textures/Abandoned bus_Normal.jpg','bus_n',1024),('Concrete barrier/Textures/Concrete barrier_Normal.jpg','barrier_n',512)):Image.open(S+s).convert('RGB').resize((k,k),Image.LANCZOS).save(O+o+'.webp',quality=82)
a=np.asarray(Image.open(S+'Concrete barrier/Textures/Concrete barrier_Color.jpg').convert('RGB').resize((512,512),Image.LANCZOS),float)/255;save(tone(a,.6,(.72,.7,.66))*(.55+.5*fine)[...,None],'barrier')
# ---- everything in one script, so that the page also opens straight from the disk
A={'models.json':json.load(open(O+'models.json'))}
for f in sorted(os.listdir(O)):
    if f.endswith(('.webp','.bin')):A[f]='data:'+('image/webp' if f.endswith('webp') else 'application/octet-stream')+';base64,'+base64.b64encode(open(O+f,'rb').read()).decode()
open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'art_data.js'),'w').write('var ART='+json.dumps(A,separators=(',',':'))+';\n')

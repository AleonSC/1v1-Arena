import OpenEXR, numpy as np, json
from scipy import ndimage as nd
from PIL import Image
def load(p):
    ch={}
    for part in OpenEXR.File(p,separate_channels=True).parts:
        for k,v in part.channels.items(): ch[k]=np.asarray(v.pixels,np.float32)
    return ch
import sys, os
NAME=sys.argv[1]; OPT=json.loads(sys.argv[2]) if len(sys.argv)>2 else {}
A=load(NAME+'_a.exr'); Lt=load(NAME+'_l.exr')
def g(C,*names):
    return [next(v for k,v in C.items() if k.endswith(n)) for n in names]
alb=np.stack(g(A,'Diffuse Color.R','Diffuse Color.G','Diffuse Color.B') if any('Diffuse Color' in k for k in A) else g(A,'DiffCol.R','DiffCol.G','DiffCol.B'),-1)
nor=np.stack(g(A,'Normal.X','Normal.Y','Normal.Z'),-1); z=[v for k,v in A.items() if 'Depth' in k][0]; idx=[v for k,v in A.items() if 'Index' in k or 'IndexOB' in k][0]; idx=np.round(idx).astype(int)
H,Wd=idx.shape; Q=H/1800; lit=g(Lt,'Combined.R')[0]; lit=nd.zoom(nd.gaussian_filter(lit,1.1),(H/lit.shape[0],Wd/lit.shape[1]),order=1)
sky=idx==0; bg=(idx>=10000); mid=(idx>=5000)&(idx<10000); fg=~sky&~bg&~mid
rs=np.random.RandomState(3)
def noise(sc,amp=1): return sum(nd.zoom(rs.randn(int(H/(sc/2**o))+3,int(Wd/(sc/2**o))+3),(sc/2**o),order=1)[:H,:Wd]*.55**o for o in range(4))*amp*.55
# tones: light, half, shadow
v=alb.max(-1); sat=(alb.max(-1)-alb.min(-1))/(alb.max(-1)+1e-4); col=sat>.4
tone=np.clip(v,0,1)**(1/2.2)
st=lambda x,a,b: np.clip((x-a)/(b-a),0,1)
sh=.60+.24*st(lit,.30,.335)+.16*st(lit,.56,.60)
soft=.62+.45*st(lit,.15,.9)
w=noise(420*Q); w2=noise(90*Q)
t=np.where(bg,.5+(tone-.5)*.62+.13,tone)
t=np.where(bg,t*soft**.6*(1+.055*w+.03*w2)+.02,t*np.where(mid,.55*sh+.45,sh)); t=np.where(mid,t*.86+.12,t)
yy=np.linspace(0,1,H)[:,None]; sk=.80-.28*(1-yy)**1.5+.06*w+.02*w2; t=np.where(sky,sk,t)
# ink
def dil(m,r):
    if r<=0: return m.astype(float)
    return np.clip(r+.5-nd.distance_transform_edt(~m),0,1)
e=np.zeros((H,Wd),bool)
for ax in (0,1):
    d=np.diff(idx,axis=ax)!=0; dot=(np.take(nor,range(1,nor.shape[ax]),ax)*np.take(nor,range(0,nor.shape[ax]-1),ax)).sum(-1); 
    q=d; a=[slice(None)]*2; a[ax]=slice(1,None); e[tuple(a)]|=q
cr=np.zeros((H,Wd),bool)
for ax in (0,1):
    dot=(np.take(nor,range(1,nor.shape[ax]),ax)*np.take(nor,range(0,nor.shape[ax]-1),ax)).sum(-1); a=[slice(None)]*2; a[ax]=slice(1,None); cr[tuple(a)]|=(dot<.72)&(np.diff(idx,axis=ax)==0)
near=nd.minimum_filter(np.where(sky,99,z),5)
fe=e&(nd.maximum_filter(fg,3)); me=e&nd.maximum_filter(mid,3)&~nd.maximum_filter(fg,3)
line=np.zeros((H,Wd)); wob=1+.28*noise(60*Q)
for lo,hi,r in [(a,b,r*Q) for a,b,r in OPT.get('lines',((0,3.25,5.2),(3.25,4.8,3.8),(4.8,8,2.7),(8,99,1.9)))]: line=np.maximum(line,np.clip(r*wob+.5-nd.distance_transform_edt(~(fe&(near>=lo)&(near<hi))),0,1))
line=np.maximum(line,np.clip(1.9*Q*wob+.5-nd.distance_transform_edt(~me),0,1)*.85); line=np.maximum(line,np.clip(1.3*Q*wob+.5-nd.distance_transform_edt(~(cr&(fg|mid))),0,1)*.9)
line=np.where(np.isfinite(line),line,0)
# film stock, with two colours painted in
warm=np.array([1,.955,.86]); grey=t[...,None]*warm
key=np.where((alb[...,0]>alb[...,2])[...,None],np.array([.86,.13,.09]),np.array([.10,.29,.80])); cs=key*(sh[...,None]*.95+.07)*(1+.05*w2[...,None])
img=np.where((col&fg)[...,None],cs,grey); inkc=np.array([.055,.05,.045]); img=img*(1-line[...,None])+inkc*line[...,None]
# a hand draws it, not a ruler
dy,dx=noise(150*Q,1.6*Q),noise(150*Q,1.6*Q); gy,gx=np.mgrid[0:H,0:Wd]
img=np.stack([nd.map_coordinates(img[...,c],[gy+dy,gx+dx],order=1,mode='nearest') for c in range(3)],-1)
img=img.reshape(H//2,2,Wd//2,2,3).mean((1,3)); h,wd=img.shape[:2]
def ring(im,c,r,colr):
    y,x=np.mgrid[0:h,0:wd]; d=np.hypot(x-c[0],y-c[1]); a=np.clip(2.6-abs(d-r),0,1); an=(np.minimum(abs(x-c[0]),abs(y-c[1]))<2)&(d>r*.55)&(d<r*1.5); a=np.maximum(a,an); o=np.clip(4.6-abs(d-r),0,1); o=np.maximum(o,(np.minimum(abs(x-c[0]),abs(y-c[1]))<4)&(d>r*.5)&(d<r*1.57))
    im=im*(1-o[...,None])+np.array([.97,.93,.84])*o[...,None]; return im*(1-a[...,None])+np.array(colr)*a[...,None]

from PIL import ImageDraw, ImageFont
F=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Resources/Fonts/')
def plate(img,txt,col,x,rot):
    k=3; w,hh=int(190*Q),int(112*Q); im=Image.new('RGBA',((w+40)*k,(hh+40)*k)); d=ImageDraw.Draw(im); o=20*k; e=int(5*Q*k)
    d.rounded_rectangle((o,o,o+w*k,o+hh*k),8*k,fill=(14,13,11,255)); d.rounded_rectangle((o+e,o+e,o+w*k-e,o+hh*k-e),6*k,fill=col+(255,)); m=int(19*Q*k); d.rectangle((o+m,o+m,o+w*k-m,o+hh*k-m),fill=(14,13,11,255)); m+=int(4*Q*k); d.rectangle((o+m,o+m,o+w*k-m,o+hh*k-m),fill=(232,222,200,255))
    d.text((o+w*k/2,o+hh*k/2),txt,font=ImageFont.truetype(F+'Bangers-Regular.ttf',int(62*Q*k)),fill=(14,13,11,255),anchor='mm')
    im=im.rotate(rot,resample=Image.BICUBIC).resize((w+40,hh+40),Image.LANCZOS); a=np.asarray(im).astype(float)/255; y0=int(6*Q); x0=int(x*wd-(w+40)/2); al=a[...,3:]; R=img[y0:y0+hh+40,x0:x0+w+40]; R[:]=R*(1-al)+a[...,:3]*al
if 'score' in OPT:
    r,b=OPT['score']; xs=OPT.get('at',(.085,.915)); plate(img,r,(214,34,24),xs[0],3); plate(img,b,(26,74,204),xs[1],-3)

glow=np.stack([nd.gaussian_filter(img[...,c],14) for c in range(3)],-1); img=img*.88+.16*glow
y,x=np.mgrid[-1:1:h*1j,-1:1:wd*1j]; img*=(1-.42*np.clip((x**2*.8+y**2*.75),0,2)**1.7)[...,None]
gr=nd.gaussian_filter(rs.randn(h,wd),.7)*.045; img+=gr[...,None]
for k in range(5):
    X=rs.randint(0,wd); y0=rs.randint(0,h//2); ln=rs.randint(h//10,h//2); img[y0:y0+ln,X:X+1]+=.13
for k in range(26):
    Y,X=rs.randint(6,h-6),rs.randint(6,wd-6); img[Y-rs.randint(1,3):Y+2,X-rs.randint(1,4):X+2]+=rs.choice([-.25,.3])
img=np.clip((img-.035)*1.06,0,1)
if 'iris' in OPT:
    cx,cy,r=OPT['iris']; d=np.hypot((np.arange(wd)[None]/h-cx),(np.arange(h)[:,None]/h-cy)); m=np.clip((r-d)*h/2,0,1)[...,None]; img=img*m+(1-m)*(np.array([.045,.04,.035])+gr[...,None]*.4)
Image.fromarray((np.clip(img,0,1)*255).astype('uint8')).save(NAME+'.png')

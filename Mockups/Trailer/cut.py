#!/usr/bin/env python3
"""Cuts the trailer. build.py plan | sheet | part k n | sound | join"""
import os,sys,json,math,glob,random,subprocess
import numpy as np, cv2
from PIL import Image,ImageDraw,ImageFont
cv2.setNumThreads(1)
S=os.environ['S']; G=os.path.abspath(os.path.dirname(__file__)+'/../..'); RAW=S+'/raw'; OUT=S+'/out'; os.makedirs(OUT,exist_ok=True)
W,H,FPS=1920,1080,30
F=lambda n,s:ImageFont.truetype(f'{G}/Assets/Resources/Fonts/{n}.ttf',s)
T=S+'/tapes/'
tape=lambda n:glob.glob(f'{T}{n:02d}-*.wav')[0]
# ---- what is in it. ('c',clip,title,seconds,{from:frame,z:zoom,cx,cy}) a filmed clip; ('p',(dir,title),(dir,title),seconds) two menu pictures side by side; ('s',dir,title,seconds,y0,y1) one; ('i',file,title,seconds,crop) a still
C=lambda n,t,s=1.9,**k:('c',n,t,s,k); P=lambda a,b,s=2.1:('p',a,b,s); O=lambda d,t,s=1.8,y0=.5,y1=.5:('s',d,t,s,y0,y1); I=lambda f,t,s,crop=None:('i',f,t,s,crop)
SECT=[
 dict(key='open',music=(tape(0),94,0),gain=.55,shots=[('den','den1',None,4.4,{'say':'TWO FRIENDS. ONE COUCH.'}),('den','den2',None,2.2,{}),C('lunar',None,1.7,**{'from':14}),('den','den5',None,2.6,{'say2':'“THAT DIDN’T COUNT.”'}),('den','den4',None,1.8,{})]),
 dict(key='FIGHTING',n=13,say='“You just mashed the buttons.”',col='#d8261c',music=(tape(64),160,0),shots=[C('splash','SPLASH PAGE'),C('hang','HANG TIME'),C('dress','DRESS CODE'),C('rip','RIPCORD',2.2,**{'from':14}),C('sky','SKYSUNDER'),C('posts','POST HASTE'),C('scrap','SPARE PARTS'),O('FleshWound','FLESH WOUND',1.5,.22,.27),C('sumo','SUMO RING',2.0,z=1.45,grow=.3,cx=.5,cy=.42)]),
 dict(key='SHOOTERS',n=12,say='“I wasn’t even ready.”',col='#1d5bd6',music=(S+'/sector.wav',162,25.49),shots=[C('zombie','ZOMBIE SURVIVAL',2.1),C('sector','DOUBLE TIME'),C('train','LAST TRAIN',2.0),C('laser','LASER TAG'),C('foam','SOLD SEPARATELY',2.0),C('fair','POP ’EM'),C('standing','LAST TWO STANDING'),P(('Aces','ACE HIGH'),('Broadside','BROADSIDE')),C('shoulderd','HARD SHOULDER',1.8)]),
 dict(key='RACING',n=9,say='“You cut that corner.”',col='#e0127e',music=(tape(2),150,0),shots=[C('apex','APEX RUSH',2.1),C('strip','REDLINE'),C('skate','THIN ICE',2.0),C('buzz','BUZZ OFF',2.0),C('half','HALF LIGHT',2.0),C('rc','SHORT CIRCUIT',1.7),C('dibs','SHOTGUN',2.1),P(('Getaway','GETAWAY'),('Mart','EXPRESS LANE'),1.9)]),
 dict(key='PLATFORMERS',n=7,say='“The jump button’s broken.”',col='#16a34a',music=(tape(60),138,0),shots=[C('spray','SPRAY RUSH',2.1),C('tapes','RUN IT BACK',2.0),P(('Lava','THE FLOOR IS LAVA'),('Rainbow','RAINBOW’S END'),2.2),P(('Blockfall','BLOCKFALL'),('Monologue','THE MONOLOGUE'),2.0)]),
 dict(key='SPORTS',n=6,say='“The sun was in my eyes.”',col='#f08a00',music=(tape(72),138,0),shots=[C('wheels','SMALL WHEELS',2.3),C('crunch','BIG CRUNCH',2.0),P(('Updraft','UPDRAFT'),('Neon','RICOCHET')),O('Bmx','BIG AIR',1.8,.42,.5)]),
 dict(key='PARTY',n=16,say='“It’s just for fun anyway.”',col='#8b2be2',music=(tape(66),128,0),shots=[C('bull','TIN BULL',2.0,**{'from':8}),C('tin','KICK THE CAN'),C('rabbit','RABBIT HOLE'),P(('Chute','GOLDEN PARACHUTE'),('Quiz','DROP QUIZ'),1.9),C('beach','WISH YOU WERE HERE',1.9,z=1.03),C('lunar2','MOON RACE'),C('giants','LOOSE BALL'),P(('Tightrope','TIGHTROPE'),('Stopgap','STOPGAP'),1.9),C('cause','PROBABLE CAUSE'),C('push','PUSHOVER'),P(('Cats','YOU’RE WELCOME'),('Dump','DUMPSTER DIVE'),1.9),C('doodle','DRAW THE LINE',1.9,z=1.3,cx=.52,cy=.55),O('Claim','CLAIM JUMPERS',1.5,.4,.5)]),
 dict(key='PUZZLES',n=6,say='“I was just about to say that.”',col='#0e9aa7',music=(tape(46),126,0),shots=[C('spy','EYE SPY',2.2),C('belt','MIXED SIGNALS',1.9),C('cosplay','SAY CHEESE',1.9),P(('CubeRage','CUBE RAGE'),('Ends','LOOSE ENDS'),2.0),O('Loops','AGAIN',1.9,.2,.3)]),
 dict(key='STRATEGY',n=3,say='“All part of the plan.”',col='#7a5230',music=(tape(38),114.83,0),shots=[I('CastleSiege/pictures/behind-war.jpg','CASTLE SIEGE',2.1,((0,0,1,1),(.07,.15,.95,1.03))),P(('FloorWar','FLOOR WAR'),('Gods','SMALL GODS'),3.1)]),
 dict(key='STEALTH',n=5,say='“You looked at my screen!”',col='#2b2f52',music=(tape(3),133.33,0),shots=[C('robbers','ROBBERS AND ROBBERS',2.2),I('HeistHud/pictures/3-panel.jpg','HEIST',2.0,((0,.5,.5,1),(.04,.53,.47,.96))),C('hush','HUSH',2.1),P(('Masquerade','MASQUERADE'),('Moonshadow','MOONSHADOW'),2.0)]),
 dict(key='HIDE AND SEEK',n=4,say='“You didn’t count to ten.”',col='#c05a12',music=(tape(65),108,0),shots=[C('taken','TAKEN',1.75),C('show','FLOOR MODEL',2.4),O('SmallTown','SMALL TOWN',1.7,.3,.5),C('point','POINTED OUT',2.2,grow=.9,cx=.47,cy=.42)]),
 dict(key='HORROR',n=3,say='“I wasn’t scared. You were scared.”',col='#0a0a0c',music=(tape(5),150,0),shots=[C('curse2','THE CURSE',2.1),O('DeadAir','DEAD AIR',2.2,.35,.45),C('night','UNTIL SUNRISE',2.2,fps=18),C('night2','UNTIL SUNRISE',2.2,fps=24,**{'from':54}),C('curse','THE CURSE',2.0)]),
 dict(key='hand',music=(tape(24),0,0),gain=.7,shots=[('say','AND SOMETIMES…','YOU HAVE TO TRUST EACH OTHER.',2.4),C('handoff','THE HANDOFF',4.43)]),
 dict(key='wall',music=(tape(1),94,0),shots=[('wall',5.6)]),
 dict(key='end',music=None,shots=[('den','den3',None,2.5,{'say2':'“THAT DIDN’T COUNT.”','blue':0}),('sign',7.8)]),
]
def plan():
    t=0; out=[]
    for s in SECT:
        s['start']=t; bpm=s['music'][1] if s['music'] else 0; beat=60/bpm*FPS if bpm else None; pos=0.
        shots=([('card',s)] if 'n' in s else [])+s['shots']
        for sh in shots:
            sec=sh[3] if sh[0] in 'csid' and sh[0]!='card' or sh[0]in('den','c','s','i','say') else 1.75 if sh[0]=='card' else sh[1] if sh[0] in('wall','sign') else sh[3]
            L=sec*FPS
            if beat: n=max(1,round(L/beat)); 
            if beat and sh[0]=='c' :
                have=len(glob.glob(f'{RAW}/{sh[1]}/*.png')); have=(have-sh[4].get('from',0))*FPS/sh[4].get('fps',FPS) if have else 999
                while n>1 and n*beat>have+1: n-=1
            if beat and sh[0]=='card': n=4 if beat*4>42 else 4
            L=n*beat if beat else L
            a=round(t+pos); pos+=L; b=round(t+pos); out.append((a,b,sh,s))
        t=round(t+pos); s['end']=t
    return out,t
# ---- drawing
def cover(im,w=W,h=H,z=1,cx=.5,cy=.5,inter=cv2.INTER_CUBIC):
    ih,iw=im.shape[:2]; k=max(w/iw,h/ih)*z; vw,vh=w/k,h/k; x=(iw-vw)*cx; y=(ih-vh)*cy
    M=np.float32([[k,0,-x*k],[0,k,-y*k]]); return cv2.warpAffine(im,M,(w,h),flags=inter,borderMode=cv2.BORDER_REPLICATE)
_c={}
def rd(p,flag=cv2.IMREAD_COLOR):
    if p not in _c:
        if len(_c)>24: _c.pop(next(iter(_c)))
        _c[p]=cv2.imread(p,flag)
    return _c[p]
_l={}
def clip(name,i,k={}):
    fs=_l.setdefault(name,sorted(glob.glob(f"{RAW}/{name+'_' if name.startswith('den') else name}/*.png")))
    if not fs: im=np.zeros((720,1280,3),np.uint8); cv2.putText(im,'MISSING '+name,(300,360),0,2,(255,255,255),3); return im
    j=int(i*k.get('fps',FPS)/FPS+1e-6)+k.get('from',0); return rd(fs[min(j,len(fs)-1)])
def sharpen(im): b=cv2.GaussianBlur(im,(0,0),1.6); return cv2.addWeighted(im,1.28,b,-.28,0)
_t={}
def text(s,font,size,fill='#fff',stroke=0,sf='#000',shadow=0,space=0):
    key=(s,font,size,fill,stroke,sf,shadow)
    if key not in _t:
        f=F(font,size); b=f.getbbox(s,stroke_width=stroke); w,h=b[2]-b[0]+2*shadow+8,b[3]-b[1]+2*shadow+8; im=Image.new('RGBA',(w,h),(0,0,0,0)); d=ImageDraw.Draw(im)
        if shadow: d.text((4-b[0]+shadow,4-b[1]+shadow),s,font=f,fill=sf,stroke_width=stroke,stroke_fill=sf)
        d.text((4-b[0],4-b[1]),s,font=f,fill=fill,stroke_width=stroke,stroke_fill=sf); _t[key]=np.array(im)[:,:,[2,1,0,3]]
    return _t[key]
def put(im,ov,cx,cy,sc=1,rot=0,a=1.,anchor=(.5,.5)):
    h,w=ov.shape[:2]; M=cv2.getRotationMatrix2D((w*anchor[0],h*anchor[1]),rot,sc); M[0,2]+=cx-w*anchor[0]; M[1,2]+=cy-h*anchor[1]
    o=cv2.warpAffine(ov,M,(im.shape[1],im.shape[0]),flags=cv2.INTER_AREA if sc<.7 else cv2.INTER_LINEAR); al=o[:,:,3:].astype(np.float32)*(a/255); ys,xs=np.where(al[:,:,0]>0)
    if not len(ys): return im
    y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1; q=al[y0:y1,x0:x1]; im[y0:y1,x0:x1]=(im[y0:y1,x0:x1]*(1-q)+o[y0:y1,x0:x1,:3]*q).astype(np.uint8); return im
def hexc(c): c=c.lstrip('#'); return tuple(int(c[i:i+2],16) for i in (4,2,0))
def label(im,title,col,i,x=64,y=H-64,x1=None):
    if not title: return im
    t=text(title,'Anton-Regular',58); h,w=t.shape[:2]; k=min(1,(i+1)/5); k=1-(1-k)**3; pad=26; full=w+2*pad+14; X=x1-full if x1 else x; ww=int(full*k); y0=y-h-2*16
    cv2.rectangle(im,(X,y0),(X+ww,y),(16,14,14),-1); cv2.rectangle(im,(X,y0),(X+min(14,ww),y),hexc(col) if col!='#0a0a0c' else (30,20,190),-1)
    if k>.5: put(im,t[:,:max(1,int((ww-pad-14)))],X+14+pad,y0+16,anchor=(0,0),a=min(1,(k-.5)*2))
    return im
LAY={}
def layers(d):
    if d not in LAY:
        if len(LAY)>3: LAY.pop(next(iter(LAY)))
        p=f'{G}/Assets/Resources/{d}/Menu'; a=[cv2.imread(f'{p}{i}.png',cv2.IMREAD_UNCHANGED) for i in range(3)]; n=1400; LAY[d]=[cv2.resize(x,(n,n),interpolation=cv2.INTER_CUBIC) for x in a]
    return LAY[d]
def art(d,w,h,k,y0=.5,y1=.5,way=1):
    """The menu's picture of a game in its three layers, each moving as far as it is near."""
    L=layers(d); n=1400; base=max(w,h)/n if w<=h else w/n; cy=y0+(y1-y0)*k; out=None
    for j,x in enumerate(L):
        z=base*(1.07+(.05+.045*j)*k); dx=way*(k-.5)*(10+26*j); dy=(k-.5)*(-5*j)
        vis=h/z/n; c=(cy*(1-vis)+vis/2)*n if vis<1 else n/2
        M=np.float32([[z,0,w/2-n/2*z+dx],[0,z,h/2-c*z+dy]]); o=cv2.warpAffine(x,M,(w,h),flags=cv2.INTER_AREA if z<.8 else cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE if j==0 else cv2.BORDER_CONSTANT)
        if j==0: out=o[:,:,:3].astype(np.float32)
        else: al=o[:,:,3:].astype(np.float32)/255; out=out*(1-al)+o[:,:,:3]*al
    return out.astype(np.uint8)
RNG=np.random.default_rng(1)
def static(a=1,im=None):
    n=RNG.integers(0,255,(270,480),np.uint8); n=cv2.resize(n,(W,H),interpolation=cv2.INTER_NEAREST); n=np.repeat(n[:,:,None],3,2); n[::4]=n[::4]//3
    return n if im is None else cv2.addWeighted(im,1-a,n,a,0)
def split(im,d):
    o=im.copy(); o[:,:,2]=np.roll(im[:,:,2],d,1); o[:,:,0]=np.roll(im[:,:,0],-d,1); return o
SCAN=np.ones((H,1,1),np.float32); SCAN[::4]=.86; SCAN[1::4]=.93
_yy,_xx=np.mgrid[0:H,0:W].astype(np.float32); VIG=(1-.42*np.clip(((_xx/W-.5)**2+(_yy/H-.5)**2)*2,0,1))[:,:,None]
def card(s,i,N,ch):
    col=np.array(hexc(s['col']),np.float32); im=np.empty((H,W,3),np.float32); im[:]=col
    # big letters going by, and a ray or two
    t=text(s['key'],'Anton-Regular',330,'#ffffff'); big=np.zeros((H,W,3),np.uint8)
    for r in range(4):
        tw=t.shape[1]+90; off=(i*(9 if r%2 else -9)+r*331)%tw
        for q in range(-1,W//tw+2): put(big,t,q*tw+off,r*345-20,anchor=(0,.0)) if -tw<q*tw+off<W else 0
    im+= (big.astype(np.float32)*.09 if s['col']!='#0a0a0c' else big.astype(np.float32)*.045)
    im=np.clip(im*VIG*SCAN,0,255).astype(np.uint8)
    size=400 if len(s['key'])<9 else 330 if len(s['key'])<12 else 300; k=min(1,i/5); sc=1+.9*(1-k)**3+.035*i/N; shake=(0 if i>9 or i<4 else (10-i)*(1 if i%2 else -1))
    put(im,text(s['key'],'Anton-Regular',size,'#ffffff',shadow=14,sf='#000000'),W/2+shake,H*.43,sc,a=min(1,.25+k))
    if i>=7: k2=min(1,(i-6)/4); put(im,text(f"{s['n']} GAMES",'Anton-Regular',84,'#111111' ),W/2,H*.43,0.001) if 0 else None
    if i>=8:
        q=text(f"{s['n']} GAMES",'Anton-Regular',76,'#141414'); h,w=q.shape[:2]; k2=min(1,(i-7)/4); x0,y0=int(W/2-w/2-34),int(H*.43+size*.60); ww=int((w+68)*k2); cv2.rectangle(im,(x0,y0),(x0+ww,y0+h+36),(255,255,255),-1)
        if k2==1: put(im,q,W/2,y0+18+h/2)
    if i>=15: k3=min(1,(i-14)/4); put(im,text(s['say'],'PermanentMarker-Regular',82,'#ffe14a',shadow=5),W/2,H*.865,1.25-.25*k3,2.5,a=k3)
    put(im,text(f'CH {ch:02d}','Jersey10-Regular',110,'#7CFF6B',shadow=4),W-70,64,anchor=(1,0)); 
    if i<4: im=static(.75-.18*i,split(im,24-6*i))
    return im
def tvon(name,i,im):
    """Puts a game on the TV in the living room."""
    q=json.load(open(f'{RAW}/{name}.json')) if name not in _c else _c[name]; _c[name]=q; q=np.float32(q[min(i,len(q)-1)]); return q
CH=['apex','sector','lunar2','wheels','half','laser','rabbit','train','fair','crunch']
def screen(im,name,i,N):
    q=tvon(name,i,im); seq=CH if name!='den4' else CH[5:]; hold=11 if name=='den1' else 9 if name=='den4' else 30; c=seq[(i//hold)%len(seq)]
    a=cv2.resize(clip(c,(i%hold)+20),(768,576),interpolation=cv2.INTER_AREA)
    if i%hold<2: a=cv2.resize(static(),(768,576))
    a=a[:,::-1]  # the corners are as seen from behind the glass
    src=np.float32([[0,0],[768,0],[768,576],[0,576]]); M=cv2.getPerspectiveTransform(src,q); m=np.zeros((576,768),np.uint8); r=46; cv2.rectangle(m,(r,4),(768-r,572),255,-1); cv2.rectangle(m,(4,r),(764,576-r),255,-1)
    for x,y in((r+4,r+4),(764-r,r+4),(r+4,572-r),(764-r,572-r)): cv2.circle(m,(x,y),r,255,-1)
    h,w=im.shape[:2]; o=cv2.warpPerspective(a,M,(w,h),flags=cv2.INTER_AREA).astype(np.float32); al=cv2.GaussianBlur(cv2.warpPerspective(m,M,(w,h)),(0,0),1.1)[:,:,None].astype(np.float32)/255
    out=im*(1-al)+np.clip(o*1.15+im*.25,0,255)*al; gl=cv2.GaussianBlur(o*al,(0,0),22); return np.clip(out+gl*.35,0,255).astype(np.uint8)
def neon(im,s,x,y,i,size=96):
    return put(im,text(s,'Anton-Regular',size,'#ffffff',shadow=6),x,y,1+.02*i/60,a=min(1,i/6))
COV=None
def wall(i,N):
    global COV
    if COV is None:
        a=cv2.imread(f'{G}/Assets/Resources/Den/Tv/Covers.png'); names=open(f'{G}/Assets/Resources/Den/Tv/CoverNames.txt').read().split(); COV=[[a[(n//2)*45:(n//2)*45+45,(n%2)*720+f*60:(n%2)*720+f*60+60] for f in range(12)] for n,w in enumerate(names) if w not in('Dice','Handoff')]
        assert len(COV)==84
        order=list(range(84)); random.Random(5).shuffle(order); COV=[COV[o] for o in order]
    cw,chh=240,180; big=np.zeros((7*chh,12*cw,3),np.uint8); beat=60/94*FPS
    for n in range(84): r,c=divmod(n,12); f=(i//3+n*5)%12; big[r*chh+5:(r+1)*chh-5,c*cw+5:(c+1)*cw-5]=cv2.resize(COV[n][f],(cw-10,chh-10),interpolation=cv2.INTER_NEAREST)
    k=min(1,i/(N*.62)); k=1-(1-k)**3; z=2.6*(1-k)+(W/(12*cw))*k; cx,cy=(5.1*cw)*(1-k)+6*cw*k,(2.2*chh)*(1-k)+3.5*chh*k
    M=np.float32([[z,0,W/2-cx*z],[0,z,H/2-cy*z]]); im=cv2.warpAffine(big,M,(W,H),flags=cv2.INTER_AREA if z<1 else cv2.INTER_NEAREST,borderValue=(12,10,10))
    j=i-int(4*beat)
    if j>=0:
        im=(im*(1-.62*min(1,j/5))).astype(np.uint8); q=min(1,(j+1)/5); put(im,text('84 GAMES','Anton-Regular',420,'#ffffff',shadow=14),W/2,H*.45,1+1.1*(1-q)**3+.0007*j,a=q)
    if j>=int(beat): put(im,text('11 GENRES. TWO PLAYERS. NO MERCY.','Anton-Regular',92,'#ffe14a',shadow=6),W/2,H*.78,a=min(1,(j-int(beat)+1)/4))
    return im
SG=None
def sign(i,N):
    """The neon sign over the fireplace comes on, a word at a time, as the camera gets closer."""
    global SG
    if SG is None:
        on,off=(cv2.imread(f'{RAW}/{n}.png').astype(np.float32) for n in('sign1','sign0')); d=np.clip(on-off,0,255); h,w=d.shape[:2]; d[:,:int(w*.36)]=0; d[:,int(w*.64):]=0; d[int(h*.5):]=0; y=np.arange(h)/h; W3=[]
        for lo,hi in((0,.247),(.247,.372),(.372,.5)):
            q=d*((y>=lo)&(y<hi))[:,None,None].astype(np.float32); 
            if len(W3)!=1: m=q.max(2,keepdims=True)/255; m=np.clip(m*1.25,0,1); q=m*np.float32([92,84,255])+m**3*np.float32([95,100,0])
            W3.append(q*1.0+cv2.GaussianBlur(q,(0,0),16)*.55+cv2.GaussianBlur(q,(0,0),80)*1.7)
        SG=(off,W3)
    def lit(w):  # how bright that word is now
        d=i-(26,40,54)[w]
        return 0. if d<0 else (1,.1,.8,.05,.05,1,.4,1)[d] if d<8 else .35 if w==2 and 78<=i<81 else 1.
    L=[lit(w) for w in range(3)]; im=SG[0]*(.13+.15*sum(L)/3)
    for w in range(3):
        if L[w]: im=im+SG[1][w]*L[w]
    k=i/(N-1); k=1-(1-k)**2; im=cover(np.clip(im,0,255).astype(np.uint8),z=1.12+.62*k,cx=.5,cy=.02+.10*k); im=(im*VIG).astype(np.uint8)
    if i>=92: put(im,text('84 GAMES  ·  2 PLAYERS  ·  0 EXCUSES','Anton-Regular',84,'#ffffff',shadow=6),W/2,H*.885,a=min(1,(i-91)/12))
    if i>N-16: im=(im*max(0,(N-1-i)/16)).astype(np.uint8)
    return im
def frame(a,b,sh,s,n,ch):
    i,N=n-a,b-a; k=i/max(1,N-1); ty=sh[0]; col=s.get('col','#e0322b')
    if ty=='card': return card(s,i,N,ch)
    if ty=='c':
        q=sh[4]; z=q.get('z',1)*(1.0+q.get('grow',.045)*k+.07*max(0,1-i/4)**2); im=sharpen(cover(clip(sh[1],i,q),z=z,cx=q.get('cx',.5),cy=q.get('cy',.5)))
        label(im,sh[2],col,i-2) if i>=2 else 0
    elif ty=='p':
        hw=W//2; im=np.zeros((H,W,3),np.uint8); e=1-(1-min(1,(i+1)/7))**3
        L=art(sh[1][0],hw+60,H,k,way=1); R=art(sh[2][0],hw+60,H,k,way=-1); sl=42  # a slanted line between them
        yy=(_yy/H-.5)*2*sl; m=(_xx<hw+yy); full=np.zeros_like(im); full[:,:hw+60]=L; im2=np.zeros_like(im); im2[:,hw-60:]=R; im=np.where(m[:,:,None],np.roll(full,-int((1-e)*hw),1) if e<1 else full,np.roll(im2,int((1-e)*hw),1) if e<1 else im2)
        im[np.abs(_xx-hw-yy)<7]=255; label(im,sh[1][1],col,i-3) if i>=3 else 0; label(im,sh[2][1],col,i-3,x1=W-64) if i>=3 else 0
    elif ty=='s': im=art(sh[1],W,H,k,sh[4],sh[5]); im=cover(im,z=1+.07*max(0,1-i/4)**2); label(im,sh[2],col,i-2) if i>=2 else 0
    elif ty=='i':
        x=rd(f'{G}/Mockups/{sh[1]}'); h,w=x.shape[:2]; A,B=sh[4]; r=[p+(q-p)*k for p,q in zip(A,B)]; M=cv2.getPerspectiveTransform(np.float32([[r[0]*w,r[1]*h],[r[2]*w,r[1]*h],[r[2]*w,r[3]*h],[r[0]*w,r[3]*h]]),np.float32([[0,0],[W,0],[W,H],[0,H]])); im=cv2.warpPerspective(x,M,(W,H),flags=cv2.INTER_CUBIC); label(im,sh[2],col,i-2) if i>=2 else 0
    elif ty=='den':
        im=clip(sh[1],i).copy()
        if sh[1] in('den1','den4') and os.path.exists(f'{RAW}/{sh[1]}.json'): im=screen(im,sh[1],i,N)
        im=cover(im); q=sh[4]
        if q.get('say') and i>28: w1,w2=q['say'].split('. '); neon(im,w1+'.',W/2-20,H*.83,i-28) if i<66 else neon(im,w2,W/2,H*.83,i-66)
        if q.get('say2') and i>=20: j=i-20; e=min(1,j/4); put(im,text(q['say2'],'PermanentMarker-Regular',150,'#ffe14a',stroke=6,shadow=8),W/2,H*.86,1.5-.5*e+.0008*j,-3,a=e)
        if sh[1]=='den1' and i<12: im=(im*(i/12)).astype(np.uint8)
        if sh[1]=='den4' and i>N-7: im=static((i-N+7)/7,split(im,16))
    elif ty=='say':
        im=np.zeros((H,W,3),np.uint8); put(im,text(sh[1],'Anton-Regular',110),W/2,H*.42,a=min(1,i/8)); put(im,text(sh[2],'Anton-Regular',110,'#ffe14a'),W/2,H*.57,a=min(1,max(0,(i-30)/8)))
        if i<4: im=static(.7-.17*i,im)
    elif ty=='wall': im=wall(i,N)
    elif ty=='sign': im=sign(i,N)
    if ty in('c','s','i') and i<3: im=split(im,(18,10,5)[i])
    if s['key']=='hand' and ty=='c' and i<8: im=(im*(i/8)).astype(np.uint8)
    return im
def chan(out):
    c=0;r={}
    for a,b,sh,s in out:
        if sh[0]=='card': c+=1; r[s['key']]=c
    return r
SR=44100; GAIN=float(os.environ.get('GAIN','0'))
def sound(out,total):
    import scipy.io.wavfile as wv
    from scipy.signal import butter,sosfilt
    rng=np.random.default_rng(7); n=int(total/FPS*SR)+SR; mix=np.zeros((n,2)); fx=np.zeros((n,2))
    def track(p,off,L,g=1.,lo=None,fi=.02,fo=.06):
        r,x=wv.read(p); x=x.astype(float)/32768; x=x if r==SR else __import__('scipy.signal').signal.resample_poly(x,SR//300,r//300,axis=0); x=x if x.ndim>1 else np.repeat(x[:,None],2,1); m=int(L*SR); ix=(int(off*SR)+np.arange(m))%len(x); y=x[ix]; y=y*(.15/max(1e-3,np.sqrt((y**2).mean())))*g
        if lo: y=sosfilt(butter(2,lo,'low',fs=SR,output='sos'),y,axis=0)
        a=np.minimum(1,np.arange(m)/SR/fi)*np.minimum(1,(m-np.arange(m))/SR/fo); return y*a[:,None]
    def add(bus,t,y,g=1.):
        i=int(t*SR); y=y if y.ndim>1 else np.repeat(y[:,None],2,1); y=y[:max(0,len(bus)-i)]; bus[i:i+len(y)]+=y*g
    T=lambda L:np.arange(int(L*SR))/SR
    def noise(L,lo,hi): return sosfilt(butter(2,[lo,hi],'band',fs=SR,output='sos'),rng.normal(size=(int(L*SR),2)),axis=0)
    def stat(L=.2): t=T(L); return noise(L,900,9000)*(.5*np.minimum(1,(L-t)/.06)*(.6+.4*np.sign(np.sin(2*np.pi*60*t))))[:,None]
    def boom(L=.9,f=48): t=T(L); return np.sin(2*np.pi*(f*t+70/9*(1-np.exp(-9*t)))) *np.exp(-4.2*t)+.25*noise(L,60,2500)[:,0]*np.exp(-28*t)
    def whoosh(L=.32): t=T(L); return noise(L,500,4200)*(np.sin(np.pi*t/L)**2)[:,None]
    def tick(): t=T(.05); return np.sin(2*np.pi*1900*t)*np.exp(-90*t)
    def zap(L,a=1): t=T(L); return (np.sign(np.sin(2*np.pi*120*t))*.35+noise(L,1500,8000)[:,0]*.5)*np.exp(-t*7)*a
    for s in SECT:
        a,L=s['start']/FPS,(s['end']-s['start'])/FPS
        if s['key']=='wall': add(mix,a,track(s['music'][0],0,L+2.5,1.05,fo=.5)); continue
        if not s['music']: continue
        add(mix,a,track(s['music'][0],s['music'][2],L,s.get('gain',1),fi=1.2 if s['key'] in('open',) else .01 if s['key']!='hand' else .6,fo=.7 if s['key']=='hand' else .07))
    for a,b,sh,s in out:
        t=a/FPS; ty=sh[0]
        if ty=='card': add(fx,t-.05,stat(.22),.30); add(fx,t+.10,boom(),.62); add(fx,t+.27,tick(),.16); add(fx,t+.5,whoosh(.2),.10)
        if ty=='p': add(fx,t-.04,whoosh(),.24)
        if ty=='den' and sh[1]=='den4': add(fx,b/FPS-.25,stat(.25),.3); add(fx,b/FPS-.9,whoosh(.9),.25)
        if ty=='den' and sh[1]=='den1':
            for q in range(0,b-a,11): add(fx,t+q/FPS,stat(.07),.045)
        if ty=='den' and sh[4].get('say2'): add(fx,t+20/FPS,boom(.6,60),.5); add(fx,t+20/FPS-.12,whoosh(.2),.2)
        if sh[1]=='lunar': add(fx,t+.55,boom(.5,90),.45)
        if ty=='say': add(fx,t,stat(.2),.25)
        if ty=='wall': add(fx,t,boom(1.2),.6); add(fx,t+4*60/94,boom(1.3,42),.8); add(fx,t+4*60/94-.35,whoosh(.4),.3)
        if ty=='sign':
            for w in (26,40,54):
                for d,l in((0,.06),(2,.06),(5,.35)): add(fx,t+(w+d)/FPS,zap(l),.16)
                add(fx,t+(w+5)/FPS,boom(.8,55),.42)
            L=(b-a)/FPS-1.9; q=T(L); add(fx,t+1.9,(np.sin(2*np.pi*120*q)+.4*np.sin(2*np.pi*240*q))*np.minimum(1,(L-q)/1.),.012)
            add(mix,t+92/FPS,track(tape(0),0,L-1.17,1.0,fi=.01,fo=1.6)); add(fx,t+92/FPS,boom(1.4,44),.7)
    # the music makes way for the hits
    e=np.abs(fx).max(1); k=int(.12*SR); e=np.convolve(e,np.ones(k)/k,'same'); y=mix*(1-.45*np.minimum(1,e*3.2))[:,None]+fx; y=np.tanh(y*1.5)/1.5; y=y[:int(total/FPS*SR)]
    wv.write(OUT+'/raw.wav',SR,(np.clip(y,-1,1)*32767).astype(np.int16))
    subprocess.check_call(['ffmpeg','-v','error','-y','-i',OUT+'/raw.wav','-af',f'volume={GAIN}dB,alimiter=limit=.84:attack=4:release=60:level=0','-ar','48000',OUT+'/sound.wav']); print('sound',len(y)/SR,'s')
if __name__=='__main__':
    out,total=plan(); ch=chan(out); what=sys.argv[1]
    if what=='plan':
        for s in SECT: print(f"{s['start']/FPS:6.2f} {(s['end']-s['start'])/FPS:5.1f}s {s['key']}  "+' '.join(f"{(b-a)/FPS:.1f}" for a,b,sh,q in out if q is s))
        miss=sorted({sh[1] for a,b,sh,s in out if sh[0] in('c','den') and not glob.glob(f'{RAW}/{sh[1]}/*.png')}); short=[(sh[1],b-a,len(glob.glob(f'{RAW}/{sh[1]}/*.png'))) for a,b,sh,s in out if sh[0] in('c','den') and glob.glob(f'{RAW}/{sh[1]}/*.png') and len(glob.glob(f'{RAW}/{sh[1]}/*.png'))-sh[4].get('from',0)<(b-a)*sh[4].get('fps',30)/30-1]
        t={x for a,b,sh,s in out for x in ((sh[1][1],sh[2][1]) if sh[0]=='p' else (sh[2],) if sh[0] in('c','s','i') else ()) if x}; print('total',total/FPS,'games',len(t)); print('missing',miss,'short',short)
    if what=='sheet':
        pick=sys.argv[3:]; ims=[]
        for a,b,sh,s in out:
            if pick and s['key'] not in pick and sh[0] not in pick: continue
            for q in ((.5,) if sh[0] in('c','i','s','p') else (.3,.95)): ims.append(cv2.resize(frame(a,b,sh,s,int(a+(b-a-1)*q),ch.get(s['key'],0)),(480,270),interpolation=cv2.INTER_AREA))
        cols=5; rows=-(-len(ims)//cols); im=np.zeros((rows*270,cols*480,3),np.uint8)
        for i,x in enumerate(ims): r,c=divmod(i,cols); im[r*270:r*270+270,c*480:c*480+480]=x
        cv2.imwrite(sys.argv[2],im)
    if what=='sound': sound(out,total)
    if what=='join':
        n=len(glob.glob(f'{OUT}/p*.mp4')); open(f'{OUT}/l.txt','w').write(''.join(f"file 'p{i:02d}.mp4'\n" for i in range(n)))
        subprocess.check_call(['ffmpeg','-v','error','-y','-f','concat','-safe','0','-i',f'{OUT}/l.txt','-i',f'{OUT}/sound.wav','-map','0:v','-map','1:a','-c:v','copy','-c:a','aac','-b:a','192k','-movflags','+faststart','-t',str(total/FPS),sys.argv[2]])
    if what=='part':
        k,n=int(sys.argv[2]),int(sys.argv[3]); A,B=total*k//n,total*(k+1)//n
        p=subprocess.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-pix_fmt','bgr24','-s',f'{W}x{H}','-r',str(FPS),'-i','-','-c:v','libx264','-preset','medium','-threads','2','-crf','22','-maxrate','4500k','-bufsize','9M','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-vf','scale=out_color_matrix=bt709',f'{OUT}/p{k:02d}.mp4'],stdin=subprocess.PIPE)
        for a,b,sh,s in out:
            for f in range(max(a,A),min(b,B)): p.stdin.write(frame(a,b,sh,s,f,ch.get(s['key'],0)).tobytes())
        p.stdin.close(); p.wait(); print('part',k,A,B,flush=True)

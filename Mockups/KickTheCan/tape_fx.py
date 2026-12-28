"""Puts the picture on a VHS tape."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
T=os.environ.get('OUT','.')+'/'; F=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Resources/Fonts/')
a=Image.open(T+'tape_scene.png').convert('RGB'); W,H=a.size; q=W/1600; rs=np.random.RandomState(2)
osd=Image.new('L',a.size); d=ImageDraw.Draw(osd); red=Image.new('L',a.size); r=ImageDraw.Draw(red); blu=Image.new('L',a.size); b=ImageDraw.Draw(blu)
f=lambda s: ImageFont.truetype(F+'Jersey10-Regular.ttf',int(s*q)); P=lambda x,y:(x*q,y*q)
d.text(P(120,62),'REC',font=f(70),fill=255); r.ellipse((*P(76,84),*P(104,112)),fill=255); d.text(P(1520,62),'0:47',font=f(70),fill=255,anchor='ra')
d.text(P(80,842),'JUL 14 1996  7:52 PM',font=f(52),fill=255,anchor='ls')
r.text(P(80,190),'KICKS 12',font=f(84),fill=255,anchor='ls'); b.text(P(1520,190),'KICKS 9',font=f(84),fill=255,anchor='rs')
b.text(P(1520,842),'STRING  READY IN 8',font=f(52),fill=255,anchor='rs')
im=np.asarray(a).astype(float)/255
for m,c in ((osd,(.96,.96,.92)),(red,(1,.2,.14)),(blu,(.30,.55,1))):
    k=np.asarray(m).astype(float)/255; s=nd.shift(k,(4*q,4*q),order=1); s=np.maximum(s,nd.maximum_filter(k,int(5*q)|1)*.8); im=im*(1-s[...,None]*.8); im=im*(1-k[...,None])+np.array(c)*k[...,None]
Y=im@[.299,.587,.114]; U=im[...,2]-Y; V=im[...,0]-Y
Y=nd.gaussian_filter1d(Y,1.0*q,1); Y=Y+.55*(Y-nd.gaussian_filter1d(Y,2.6*q,1)); U,V=[nd.shift(nd.gaussian_filter(c,(1.2*q,6*q)),(0,4*q),order=1,mode='nearest') for c in (U,V)]
Rr=Y+V*1.06; Bb=Y+U*1.06; G=(Y-.299*Rr-.114*Bb)/.587; o=np.stack([Rr,G,Bb],-1)
gl=np.stack([nd.gaussian_filter(np.clip(o[...,c]-.7,0,1),16*q) for c in range(3)],-1); o+=gl*.7
off=nd.gaussian_filter1d(rs.randn(H),2)*.9*q; band=int(H*.955); off[band:]+=np.linspace(2,26,H-band)*q
xx=np.arange(W)[None]+off[:,None]; yy=np.repeat(np.arange(H)[:,None],W,1); o=np.stack([nd.map_coordinates(o[...,c],[yy,xx],order=1,mode='nearest') for c in range(3)],-1)
o[band:]+=(rs.rand(H-band,W)>.93)[...,None]*.35
o*=(.965+.035*np.cos(np.arange(H)*np.pi*2/(3*max(q,.7))))[:,None,None]; o+=nd.gaussian_filter1d(rs.randn(H,W),1.6*q,1)[...,None]*.028
for _ in range(3): y=rs.randint(H); x=rs.randint(W); o[y:y+2,x:x+int(rs.randint(40,180)*q)]+=.3
o=o*.95+.03; Image.fromarray((np.clip(o,0,1)*255).astype('uint8')).save(T+'tape.png')

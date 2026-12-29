import json,io,os,base64,numpy as np
from PIL import Image
HOME=os.path.dirname(os.path.abspath(__file__));F=HOME+'/work/frames/'
info=json.load(open(F+'info.json')); base=Image.open(F+'base.png').convert('RGB'); b=np.asarray(base).astype(int); bi=np.asarray(Image.open(F+'basei.png'))
def b64(im,fmt,**k): o=io.BytesIO(); im.save(o,fmt,**k); print(fmt,im.size,len(o.getvalue())//1024,'KB'); return f'data:image/{fmt.lower()};base64,'+base64.b64encode(o.getvalue()).decode()
idimg=lambda a: Image.fromarray(np.repeat((a*15).astype(np.uint8)[...,None],3,2))
cuts=[]
for i,w in enumerate(info['walk']):
    a=Image.open(F+f'{i:03d}.png').convert('RGB'); ids=np.asarray(Image.open(F+f'{i:03d}i.png')); m=(np.abs(np.asarray(a).astype(int)-b).max(2)>3)|(ids!=bi); ys,xs=np.where(m); x0,x1,y0,y1=max(0,xs.min()-2),min(1600,xs.max()+3),max(0,ys.min()-2),min(900,ys.max()+3)
    cuts.append((a.crop((x0-8,y0-8,x1+8,y1+8)) if x0>8 and y0>8 and x1<1592 and y1<892 else Image.fromarray(np.pad(np.asarray(a),((8,8),(8,8),(0,0)),'edge')).crop((x0,y0,x1+16,y1+16)),np.pad(ids[y0:y1,x0:x1],8),int(x0),int(y0)))  # 8 more all round, so that its neighbours in the sheet don't show at the edge
W=4096;x=y=row=0;pos=[]
order=sorted(range(len(cuts)),key=lambda i:-cuts[i][0].size[1]);pos=[None]*len(cuts)
for i in order:
    w,h=cuts[i][0].size
    if x+w>W: x=0;y+=row;row=0
    pos[i]=(x,y);x+=w;row=max(row,h)
H=y+row;at=Image.new('RGB',(W,H));ai=np.zeros((H,W),np.uint8)
for i,(im,ids,x0,y0) in enumerate(cuts):
    px,py=pos[i];at.paste(im,(px,py));h,w=ids.shape;ai[py:py+h,px:px+w]=ids;info['walk'][i]['cut']=[x0,y0,w-16,h-16,px+8,py+8]
eye=Image.open(F+'eye.png').convert('RGB')
info['pics']=dict(base=b64(base,'WEBP',quality=88,method=6),basei=b64(idimg(bi),'PNG',optimize=True),atlas=b64(at,'WEBP',quality=84,method=5),atlasi=b64(idimg(ai),'PNG',optimize=True),eye=b64(eye,'WEBP',quality=88,method=6),eyei=b64(idimg(np.asarray(Image.open(F+'eyei.png'))),'PNG',optimize=True))
info['eyed']=dict(beanbag=2.1,yard=2.9,loveseat=1.7,boombox=3.9)
open(HOME+'/index.html','w').write(open(HOME+'/page.html').read().replace('/*DATA*/',json.dumps(info,separators=(',',':'))))

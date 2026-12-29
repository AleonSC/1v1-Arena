"""python3 frames.py 0 1: every step of the walk, into work/frames. Then pack.py puts them into index.html."""
from shoot import *
part,parts=int(ARGS[0]),int(ARGS[1]); OUT=S+'/frames'; os.makedirs(OUT,exist_ok=True)
# (x, z, stop: which way they look there, or None)
WAY=[(-1.40,-2.25,None),(-1.95,-1.75,None),(-2.05,-1.25,270),(-1.85,-0.2,None),(-2.05,0.9,None),(-2.25,1.45,0),(-1.72,1.92,5),(-1.0,1.72,None),(-0.36,1.80,5),(-0.78,1.2,None),(-0.62,0.12,90),(-0.62,-1.1,None),(0.2,-1.65,None),(1.10,-1.50,None),(1.28,-0.62,270),(1.12,-1.45,None),(1.55,-2.0,None),(2.2,-1.98,8)]
walk=[]; k=0
for (x0,z0,_),(x1,z1,stop) in zip(WAY,WAY[1:]):
    d=math.hypot(x1-x0,z1-z0); n=max(1,round(d/0.17)); a=math.degrees(math.atan2(x1-x0,z1-z0))
    for i in range(n): u=i/n; walk.append((x0+(x1-x0)*u,z0+(z1-z0)*u,a,f'walk.{k%8}',0)); k+=1
    if stop is not None: walk.append((x1,z1,stop,'stand',1))
SEATS=PLAN['seats']; THINGS={'Couch':lambda x:'couch' if x<1.5 else 'loveseat','Beanbag':lambda x:'beanbag'}
SPOT={'phone':((-.12,.10),(-.62,.12),.7),'switch':((-1.68,2.45),(-1.72,1.95),.45),'door':((-2.3,2.4),(-2.3,1.38),.8),'camera':((-.27,2.0),(-.36,1.80),.45),'album':((.06,1.85),(.10,1.66),.45),'yard':((4.6,.3),(4.16,.3),.65),'boombox':((4.3,-1.85),(3.92,-1.85),.6),'fridge':((-3.6,1.0),(-3.6,1.0),.6)}
def turned(a,s,o=0): r=math.radians(a); return (s*math.cos(r)+o*math.sin(r), -s*math.sin(r)+o*math.cos(r))
def dist(x,z):
    out={}
    b=0
    for i,(kind,sx,sz,a) in enumerate(SEATS):
        n=None
        if kind=='Couch': n='couch' if sx<1.5 else 'loveseat'; fx,fz=turned(a,0,.46)
        elif kind=='Beanbag': n='beanbag'; fx,fz=-.335,.38
        elif kind=='Bar': n=f'stool{b}'; b+=1; fx,fz=.48,0
        if n: d=min(math.hypot(x-sx,z-sz),math.hypot(x-sx-fx,z-sz-fz)); out[n]=min(out.get(n,(9,9)),(d,d/.62))
    for n,(p,q,r) in SPOT.items(): d=min(math.hypot(x-p[0],z-p[1]),math.hypot(x-q[0],z-q[1])); out[n]=(d,d/r)
    return out
HANDLE={'couch':(.82,.68,-.01),'loveseat':(2.38,.68,-1.08),'beanbag':(3.645,.5,-.06),'phone':(-.12,.9,.02),'switch':(-1.68,1.2,2.5),'door':(-2.3,1.25,2.5),'camera':(-.27,1.3,2.415),'album':(.06,1.3,2.425),'yard':(4.55,1.10,.3),'boombox':(4.32,1.25,-1.92),**{f'stool{i}':(-2.59,.83,z) for i,z in enumerate((-1.8,-1.25,-.68,-.12))}}
if __name__=='__main__':
    ids=Ids(False); me=CLOTHES[0]; info=[]
    todo=[(i,w) for i,w in enumerate(walk) if i%parts==part]
    for i,(x,z,a,pose,stop) in todo:
        if os.path.exists(f'{OUT}/{i:03d}i.png'): continue
        g=[guest(me,pose,(x,z,a))]; take(g,ROOM,False).save(f'{OUT}/{i:03d}.png'); Image.fromarray(ids.shot(g,*ROOM)).save(f'{OUT}/{i:03d}i.png')
    if part==0:
        take([],ROOM,False).save(OUT+'/base.png'); Image.fromarray(ids.shot([],*ROOM)).save(OUT+'/basei.png')
        for x,z,a,pose,stop in walk:
            d=dist(x,z); near=min(d,key=lambda n:d[n][1]); info.append(dict(near=near if d[near][1]<1 else None,stop=stop,head=ids.where((x,1.43,z)),d={n:round(v[0],2) for n,v in d.items()}))
        room={n:ids.where(p) for n,p in HANDLE.items()}
        ids=Ids(True); cam=((1.3,1.15,1.0),(3.9,0.8,-1.0),64); take([],cam,True).save(OUT+'/eye.png'); Image.fromarray(ids.shot([],*cam)).save(OUT+'/eyei.png')
        json.dump(dict(ids=IDS,walk=info,room=room,eye={n:ids.where(p) for n,p in HANDLE.items()}),open(OUT+'/info.json','w')); print(len(walk),[ (i,w['near']) for i,w in enumerate(info) if w['stop']])

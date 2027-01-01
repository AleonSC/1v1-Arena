"""Cars, blimps, water towers ... from the user's Model-Storage (packs/*.glb) -> props_data.js.   python3 make_props.py <Model-Storage>"""
import json,struct,sys,base64,numpy as np
from PIL import Image
root=sys.argv[1]; pal=np.asarray(Image.open(root+'/packs/palette.png').convert('RGB')); em=np.asarray(Image.open(root+'/packs/palette_emissive.png').convert('RGB'))
LIST='''city/street_water_tower city/street_ac_unit city/street_satellite_dish city/street_lamp_modern city/street_lamp_classic city/construction_crane city/skyscraper_stepped city/skyscraper_brick city/skyscraper_glass city/skyscraper_twin city/skyscraper_round
vehicles/car_taxi vehicles/car_sedan vehicles/car_sedan_white vehicles/car_suv vehicles/bus_city vehicles/truck_van vehicles/aircraft_blimp vehicles/aircraft_balloon vehicles/aircraft_civil vehicles/racer_hotrod vehicles/train_passenger'''.split()
def read(path):
    b=open(path,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); d=b[28+n:]; P,N,C,I=[],[],[],[]; base=0
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; ty={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1',5122:'<i2',5120:'i1'}[a['componentType']]; k={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        assert not v.get('byteStride') or v['byteStride']==k*np.dtype(ty).itemsize
        x=np.frombuffer(d,ty,a['count']*k,v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,k).astype(float); return x
    def walk(i,off):
        nonlocal base; q=j['nodes'][i]; o=off+np.array(q.get('translation',(0,0,0)))
        if 'mesh' in q:
            for p in j['meshes'][q['mesh']]['primitives']:
                at=p['attributes']; v=acc(at['POSITION'])+o; uv=acc(at['TEXCOORD_0']); x=np.clip((uv[:,0]*pal.shape[1]).astype(int),0,pal.shape[1]-1); y=np.clip((uv[:,1]*pal.shape[0]).astype(int),0,pal.shape[0]-1)
                g=1*(em[y,x].max(1)>40); P.append(v); N.append(acc(at['NORMAL'])); C.append(np.c_[pal[y,x],g]); I.append(acc(p['indices']).astype(int).ravel()+base); base+=len(v)
        for c in q.get('children',[]): walk(c,o)
    for i in j['scenes'][j.get('scene',0)]['nodes']: walk(i,np.zeros(3))
    return [np.concatenate(x) for x in (P,N,C,I)]
out={}
for f in LIST:
    p,n,c,i=read(f'{root}/packs/{f}.glb'); e=lambda x,t:base64.b64encode(np.ascontiguousarray(x.astype(t)).tobytes()).decode()
    s=np.abs(p).max()/32000; # weld the points that are the same
    key=np.c_[np.round(p/s),np.round(n*127),c].astype(int); u,inv=np.unique(key,axis=0,return_inverse=True); i=inv.ravel()[i]; assert len(u)<65536
    out[f.split('/')[1]]=dict(s=s,p=e(u[:,:3],'<i2'),n=e(u[:,3:6],'i1'),c=e(u[:,6:],'u1'),i=e(i,'<u2')); print(f,len(u),len(i)//3,p.min(0).round(1),p.max(0).round(1))
s='const PROPS_DATA='+json.dumps(out,separators=(',',':'))+';\n'; open('props_data.js','w').write(s); print(len(s)//1024,'KB')

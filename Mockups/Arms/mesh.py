"""The kid and the mat out of the game's files, packed for index.html: python3 mesh.py <root> <mesh.js>. Needs pip install bpy==5.1.0 numpy"""
import sys, os, json, base64, runpy, re
import numpy as np
ROOT, OUT = sys.argv[1], sys.argv[2]
src = open(os.path.join(ROOT, 'Tools/FoamIntro/models.py')).read().split("frames = json.load")[0]
import tempfile; w = tempfile.mkdtemp(); sys.argv = ['models.py', w]
g = {'__name__': 'm', '__file__': os.path.join(ROOT, 'Tools/FoamIntro/models.py')}; exec(compile(src, 'models.py', 'exec'), g)
b64 = lambda a: base64.b64encode(a.tobytes()).decode(); out = []
for t in g['table']:
    if t['group'] not in ('kid0', 'mat1'): continue
    d = np.fromfile(os.path.join(w, t['file']), np.float32).reshape(-1, 18)
    print(t['group'], t['name'], len(d) // 3, 'bent' if t.get('bent') else '')
    q = np.hstack([np.round(d[:, :3] * (8000 if t['group'] != 'yard' else 1000)), np.round(d[:, 3:6] * 100), np.round(np.clip(d[:, 6:10], 0, 1) * 255), d[:, 10:14], np.round(d[:, 14:18] * 200)]).astype(np.int16)
    u, i = np.unique(q, axis=0, return_inverse=True); i = i.reshape(-1)
    out.append(dict(group=t['group'], part=t.get('part') or t['name'], mat=t.get('mat'), limb=t.get('limb'), bent=bool(t.get('bent')), n=len(u), scale=8000 if t['group'] != 'yard' else 1000,
        pos=b64(u[:, :3].astype('<i2')), nor=b64(u[:, 3:6].astype(np.int8)), col=b64(u[:, 6:10].astype(np.uint8)), ids=b64(u[:, 10:14].astype(np.uint8)) if t.get('bent') else '', wei=b64(u[:, 14:18].astype(np.uint8)) if t.get('bent') else '',
        idx=b64(i.astype('<u4' if len(u) > 65535 else '<u2')), wide=len(u) > 65535))
open(OUT, 'w').write('const MESH = ' + json.dumps(out) + ';\n')

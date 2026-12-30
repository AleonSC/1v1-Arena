"""python3 shoot.py [look ...]: writes work/<look>-<moment>.html and pictures/<n>-<look>.jpg (all four moments)."""
import os, subprocess, sys, json
from PIL import Image
from looks import *
os.chdir(HERE); os.makedirs('pictures', exist_ok=True)
want = sys.argv[1:] or list(LOOKS)
jobs = []
for l in want:
    for k in MOMENTS:
        font, css, html = page(l, k, lambda n: "../play/" + n)
        f = f'work/{l}-{k}.html'
        open(f, 'w').write(f'<!doctype html><meta charset="utf-8"><link rel="stylesheet" href="{font}"><style>body{{margin:0}}{css}</style>{html}')
        jobs.append(f)
js = '''const {chromium}=require('playwright');(async()=>{const b=await chromium.launch();await Promise.all(JSON.parse(process.argv[1]).map(async f=>{const p=await b.newPage({viewport:{width:1920,height:1080}});await p.goto('file://'+process.cwd()+'/'+f,{waitUntil:'load'});await p.evaluate(()=>document.fonts.ready);
console.log(f,await p.evaluate(()=>[...new Set([...document.fonts].filter(x=>x.status=='loaded').map(x=>x.family))].join()));await p.screenshot({path:f.replace('.html','.png')})}));await b.close()})()'''
print(subprocess.run(['node', '-e', js, json.dumps(jobs)], capture_output=True, text=True))
for l in want:
    o = Image.new('RGB', (2560, 1440))
    for i, k in enumerate(MOMENTS):
        o.paste(Image.open(f'work/{l}-{k}.png').convert('RGB').resize((1280, 720), Image.LANCZOS), (i % 2 * 1280, i // 2 * 720))
    o.save(f'pictures/{list(LOOKS).index(l) + 1}-{l}.jpg', quality=88)

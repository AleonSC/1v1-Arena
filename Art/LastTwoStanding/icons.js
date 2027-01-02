// What icons.py runs: node icons.js <mockup> <medkit.json> <where the pictures go>
const {chromium}=require('playwright'),fs=require('fs'),path=require('path'),http=require('http');
(async()=>{const [root,file,to]=process.argv.slice(2),kit=fs.readFileSync(file,'utf8');
const s=http.createServer((q,r)=>{const f=path.join(root,decodeURIComponent(q.url.split('?')[0]==='/'?'/index.html':q.url.split('?')[0]));fs.readFile(f,(e,d)=>{if(e){r.writeHead(404);r.end();return}const t={'.html':'text/html','.js':'text/javascript','.woff2':'font/woff2'}[path.extname(f)]||'application/octet-stream';r.writeHead(200,{'content-type':t});r.end(d)})}).listen(8123);
const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-webgl','--ignore-gpu-blocklist']}),p=await b.newPage({viewport:{width:640,height:360}});p.on('pageerror',e=>console.log('ERR',e.message));
await p.goto('http://localhost:8123/');await p.waitForFunction(()=>window.app&&app.ready,null,{timeout:120000});
const out=await p.evaluate(async k=>{const v=app.view,a=v.art,d=JSON.parse(k),A=(x,n)=>new THREE.Float32BufferAttribute(x,n),g=new THREE.BufferGeometry();g.setAttribute('position',A(d.P,3));g.setAttribute('normal',A(d.N,3));g.setAttribute('color',A(d.C.map(c=>(c/255)**2.2),3));g.setAttribute('uv',A(d.U,2));g.setIndex(d.X);const m=a.mesh.bind(a);a.mesh=n=>{if(n!=='medkit')return m(n);const G=new THREE.Group();G.add(new THREE.Mesh(g,a.mat('cloth')));G.rotation.y=.9;return G};
 // drawn twice as large
 const src=v.icons.toString().replace('W=330,H=150','W=440,H=200').replace("'image/webp',.9","'image/png'").replace(/^icons/,'function');const f=new Function('SELF','return ('+src+')');const fn=(0,eval)('('+src+')');return fn.call(v,['ar','smg','sniper','pistol','shotgun','crossbow','flash','smoke','frag','hook','decoy','shield','medkit'])},kit);
for(const n in out)fs.writeFileSync(path.join(to,n+'.png'),Buffer.from(out[n].split(',')[1],'base64'));await b.close();s.close()})();

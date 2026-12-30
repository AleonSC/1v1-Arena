// node build.js [file]    puts the cutscene, its code, models, textures and fonts in one HTML file that asks for nothing else. The default is dist/index.html.
const fs=require('fs'),path=require('path'),out=path.resolve(process.argv[2]||path.join(__dirname,'dist/index.html')),read=(f,e)=>fs.readFileSync(path.join(__dirname,f),e);
let html=read('index.html','utf8');
html=html.replace(/url\((\.\.[^)]+\.woff2)\)/g,(_,f)=>`url(data:font/woff2;base64,${read(f).toString('base64')})`);
const left=html.replace(/<script src="\.?[^"]+"><\/script>/g,'').match(/(?:src|href)="|url\((?!data:)[^)]*\)/g);if(left)throw new Error('still asks for '+left.join(', '));
html=html.replace(/<script src="([^"]+)"><\/script>/g,(_,f)=>`<script>${read(f,'utf8').replace(/<\/script/gi,'<\\/script')}</script>`);
fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,html);console.log(out,(fs.statSync(out).size/1e6).toFixed(2)+' MB');

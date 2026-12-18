// node build.cjs — packages the game for local play without a server.
const fs = require('node:fs');
const path = require('node:path');
const read = file => fs.readFileSync(path.join(__dirname, file),'utf8');
const inline = (file,type) => 'data:'+type+';base64,'+
  fs.readFileSync(path.join(__dirname, file)).toString('base64');
const css = read('style.css').replace(/assets\/[\w.-]+\.woff2/g, file=>inline(file,'font/woff2'));
const html = read('index.html')
  .replace('<link rel="stylesheet" href="style.css">', () => '<style>\n'+css+'\n</style>\n<!--\n'+read('assets/ofl.md')+'\n-->')
  .replace(/\s*<script defer src=".*?"><\/script>/g,'')
  .replace('</body>', () => [...read('index.html').matchAll(/<script defer src="(.*?)">/g)]
    .map(([,file])=>'<script>\n'+read(file).replace('assets/dragon.png',()=>inline('assets/dragon.png','image/png'))+'\n</script>')
    .join('\n')+'\n</body>');
fs.writeFileSync(path.join(__dirname,'용의 파친코.html'),html);

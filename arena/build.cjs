// Package the offline browser prototype with its font, art and all scripts.
const fs = require('node:fs'), path=require('node:path');
const file = x=>path.resolve(__dirname,x), read=x=>fs.readFileSync(file(x),'utf8');
const uri=(src,mime)=>'data:'+mime+';base64,'+fs.readFileSync(file(src)).toString('base64');
const css=read('ui.css').replace(/\.\.\/assets\/[\w.-]+\.woff2/g,font=>uri(font,'font/woff2'));
const content=read('index.html')
 .replace('<link rel="stylesheet" href="ui.css">',()=>'<style>'+css+'</style>\n<!--\n'+read('../assets/ofl.md')+'\n-->')
 .replace(/<script src="(.*?)"><\/script>/g,(_,js)=>'<script>\n'+read(js).replace("'colosseum.png'",()=>"'"+uri('colosseum.png','image/png')+"'")+'\n</script>\n');
fs.writeFileSync(file('../검투장 8번석.html'),content);

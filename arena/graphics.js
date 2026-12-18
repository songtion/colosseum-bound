(() => {
  const icons = {};
  function make(key) {
    const c=document.createElement('canvas'); c.width=c.height=32;
    const p=c.getContext('2d');
    const ink='#160f20',gold='#fab23e',hi='#fff49b',dark='#9e4823',light='#eefaff',mid='#97b5d5',low='#4e5a91',red='#ff5251',crimson='#9c2541',aqua='#4ee2cc';
    const px=(x,y,w,h,col)=>{p.fillStyle=col;p.fillRect(x,y,w,h)};
    function line(x,y,X,Y,r,col){
      const n=Math.max(Math.abs(X-x),Math.abs(Y-y),1);
      for(let j=0;j<=n;j++)px(Math.round(x+(X-x)*j/n)-r,Math.round(y+(Y-y)*j/n)-r,2*r+1,2*r+1,col)
    }
    function circ(x,y,r,col){
      for(let j=-r;j<=r;j++){const n=Math.round(Math.sqrt(r*r-j*j));px(x-n,y+j,2*n+1,1,col)}
    }
    function gem(x,y,col,r=3){for(let j=-r;j<=r;j++)px(x-r+Math.abs(j),y+j,1+2*(r-Math.abs(j)),1,col);px(x-1,y-1,1,2,light)}
    function flip(fn){p.save();p.translate(32,0);p.scale(-1,1);fn();p.restore()}
    function blade(shaft=false,col=light){
      line(5,26,23,8,3,ink);line(4,27,18,13,1,dark);line(4,27,6,25,1,gold);
      const b=shaft?19:11;line(b,31-b,25,6,3,ink);line(26,5,28,3,2,ink);line(b,31-b,25,6,2,low);line(b-1,30-b,26,3,1,col);line(b+1,31-b,27,4,0,mid);
      line(b-5,27-b,b+4,36-b,2,ink);line(b-5,27-b,b+4,36-b,1,gold);line(b-5,26-b,b+4,35-b,0,hi);gem(b,31-b,crimson,2)
    }
    function shield(){
      [ink,gold,dark,mid,low].forEach((col,k)=>{for(let j=0;j<24-k*2;j++){
        const x=Math.max(0,Math.floor((j-12+k)*.88));
        px(4+k+x,5+k+j,24-k*2-2*x,1,col)
      }});
      px(9,9,6,11,'#6395e0');px(15,8,2,16,light);px(10,13,12,2,light);gem(16,14,gold);
      px(5,6,19,1,hi);px(5,7,1,9,hi)
    }
    function coin(x,y,r,chip=false){
      circ(x,y+1,r+1,ink);circ(x,y+1,r,dark);circ(x,y-1,r,gold);circ(x,y-1,r-2,chip?crimson:dark);
      if(chip){
        for(let j=0;j<8;j++){const a=j*Math.PI/4;px(Math.round(x+Math.cos(a)*(r-2))-1,Math.round(y-1+Math.sin(a)*(r-2))-1,3,3,hi)}
        circ(x,y-1,r-4,ink);circ(x,y-1,r-5,'#d23a41');
      }else circ(x,y-1,r-3,gold);
      gem(x,y-1,hi,Math.round(r*.4));px(x-3,y-r,6,1,hi)
    }
    function crown(){for(let j=0;j<=2;j++){
      const col=[ink,dark,gold][j];
      line(6,21,25,21,4-j,col);
      line(4,10,10,18,3-j,col);line(27,10,21,18,3-j,col);
      line(15,8,10,18,3-j,col);line(16,8,21,18,3-j,col);
      px(5+j,15+j,22-j*2,8-j,col)
    }px(5,21,22,2,hi);gem(16,17,crimson);gem(16,6,hi);gem(3,8,gold,2);gem(28,8,gold,2)}
    function heart(){
      for (let i=0;i<3;i++){
        const col=[ink,crimson,red][i],r=8-i;
        circ(10,12,r,col);circ(21,12,r,col);
        for(let j=0;j<14-i;j++)px(2+j+i,14+j,28-2*j-i*2,1,col)
      }px(8,8,5,2,'#ffd2be');px(6,10,2,4,'#ffd2be')
    }
    switch(key){
      case 'crest':{
        const wing=()=>{for(let j=0;j<6;j++){let x=10-Math.round(Math.sin(j*.6)*8),y=27-3*j;
          line(x,y,x-1,y-4,1,dark);line(x,y,x+3,y-2,0,gold);line(x,y-1,x-1,y-4,0,hi)}};
        wing();flip(wing);p.translate(6,6);p.scale(.63,.63);blade();flip(blade);p.resetTransform();gem(16,4,hi,3);gem(16,28,gold,3);break}
      case 'helm':circ(16,15,11,ink);circ(16,15,9,mid);px(6,15,20,14,ink);px(7,17,4,10,low);px(21,17,4,10,mid);px(14,7,4,17,gold);px(6,12,20,3,gold);px(8,12,12,1,hi);line(15,6,20,2,2,crimson);px(16,1,10,3,red);px(25,3,5,5,crimson);break;
      case 'chest':px(2,9,28,19,ink);px(4,5,24,22,ink);px(4,9,24,17,dark);px(6,7,20,7,'#ec7331');px(4,14,24,3,ink);px(4,18,24,2,'#e07b30');for(const x of [6,23]){px(x,7,3,19,gold);px(x,8,1,16,hi)}px(12,12,8,10,ink);px(13,13,6,8,gold);px(14,13,4,2,hi);px(15,16,2,3,ink);break;
      case 'coin':coin(16,16,11);break;
      case 'coins':for(let j=0;j<4;j++){px(1,20-j*4,19,7,ink);px(2,21-j*4,17,4,dark);px(3,21-j*4,14,2,gold);px(4,21-j*4,5,2,hi)}coin(21,19,9);break;
      case 'chip':coin(16,16,13,true);break;
      case 'heart':heart();break;
      case 'shield':case 'armor':shield();break;
      case 'crown':crown();break;
      case 'potion':circ(16,21,10,ink);circ(16,21,8,mid);px(11,3,10,13,ink);px(13,4,6,4,gold);px(12,8,8,3,light);px(14,11,4,5,mid);circ(16,21,7,crimson);circ(16,20,6,red);px(11,20,3,5,'#ffb65d');px(12,15,9,2,'#ff9686');px(17,12,1,2,light);px(10,16,2,4,light);gem(25,8,hi);break;
      case 'sword':case 'attack':blade();break;
      case 'spear':blade(true);break;
      case 'power':case 'duo':case 'start':flip(()=>blade(false,mid));blade();break;
      case 'scroll':px(6,6,20,22,ink);px(8,8,16,18,'#e9bb78');px(10,8,13,17,'#ffe6a7');for(const y of [3,24]){px(3,y,26,6,ink);px(5,y+1,22,3,'#b3663c');px(5,y+1,22,1,gold)}for(let j=0;j<3;j++)px(11,11+4*j,11-j*2,2,'#9d5e38');gem(23,21,crimson,4);break;
      case 'speed':case 'spark':for(let j=0;j<12;j++){px(17-j,2+j,9+j/2,2,hi);px(10+j,15-j/4,5,3,gold);px(18-j,17+j,6-j/2,2,gold)}break;
      case 'cross':for(let k=0;k<3;k++){circ(16,16,12-4*k,[crimson,light,red][k])}line(17,14,28,3,1,gold);break;
      case 'dodge':for(let j=0;j<2;j++){let x=5+j*10;line(x,7,x+8,15,2,j?aqua:mid);line(x,23,x+8,15,2,j?aqua:mid)}break;
      case 'wand':line(5,27,22,10,2,ink);line(5,27,22,10,1,gold);gem(21,10,hi,9);gem(21,10,'#ae60ff',6);gem(9,7,light);break;
      case 'axe':line(5,27,24,8,2,dark);line(10,7,24,21,5,low);line(8,5,26,23,3,mid);line(13,2,29,18,1,light);gem(18,13,gold);break;
      case 'pause':px(7,6,6,20,light);px(19,6,6,20,light);break;
      case 'sound':case 'mute':px(3,12,8,9,light);for(let i=0;i<8;i++)px(i+8,12-i,1,9+i*2,light);
      if(key==='sound')for(let i=0;i<2;i++)for(let j=-6-i*3;j<=6+i*3;j++)px(21+6*i-Math.round(j*j/20),16+j,2,2,light);
      else {line(20,12,28,20,1,red);line(20,20,28,12,1,red)}break;
      case 'star':gem(16,16,'#7847c4',14);gem(16,15,'#be93ff',10);gem(16,15,hi,6);break;
      default:gem(16,16,aqua,10);gem(16,16,low,6);gem(16,16,hi,4);
    }
    icons[key]=c;return c;
  }
  const get=key=>icons[key]||make(key),urls={};
  function hydrate(root=document){
    for(const el of root.querySelectorAll('i[data-i]')){
      const k=el.dataset.i;
      el.style.backgroundImage='url('+(urls[k]||=get(k).toDataURL())+')';el.removeAttribute('data-i');
    }
    for(const el of root.querySelectorAll('canvas[data-face]')){
      Heroes.portrait(el.getContext('2d'),Number(el.dataset.face),0,0,el.width);
      el.removeAttribute('data-face')
    }
  }
  globalThis.Art={get,hydrate,icon:k=>'<i data-i="'+k+'"></i>',face:f=>'<div class="face" style="--c:'+Heroes.colors[f.kind]+'"><canvas width="112" height="112" data-face="'+f.kind+'"></canvas></div>',arms:['duo','sword','spear','armor','sword','wand','axe','sword'],perks:['sword','armor','dodge','heart','duo','spark','cross','wand','coins','heart','star','crown']};
})();

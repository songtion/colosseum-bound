// The canvas uses 900 × 540 logical pixels. Foot positions are in simulation space.
(() => {
  const cv=document.getElementById('field'), g=cv.getContext('2d',{alpha:false});
  g.scale(2,2);g.imageSmoothingEnabled=false;
  const bg=new Image();bg.src='colosseum.png';
  const h=17, colors=Heroes.colors;
  const fx=[], deaths={}, gold='#ffda68',ice='#65fff3';
  const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
  const box=(x,y,w,z,c)=>{g.fillStyle=c;g.fillRect(Math.round(x),Math.round(y),w,z)};
  function halo(x,y,r,col){
    const grad=g.createRadialGradient(x,y,0,x,y,r);
    grad.addColorStop(0,col);grad.addColorStop(1,'rgba(255,128,6,0)');g.fillStyle=grad;g.fillRect(x-r,y-r,r*2,r*2);
  }
  function ring(x,y,w,z,col,l=0){
    g.beginPath();g.ellipse(x,y,w,z,0,0,2*Math.PI);
    if(l){g.strokeStyle=col;g.lineWidth=l;g.stroke()}else{g.fillStyle=col;g.fill()}
  }
  function text(t,x,y,c,size=15,stroke=0){
    g.font='bold '+size+'px g, sans-serif';g.textAlign='center';g.textBaseline='middle';
    if(stroke){g.strokeStyle='#190f1d';g.lineWidth=stroke;g.lineJoin='round';g.strokeText(t,x,y)}
    g.fillStyle=c;g.fillText(t,x,y);
  }
  function img(k,x,y,size){g.drawImage(Art.get(k),Math.round(x-size*.5),Math.round(y-size*.5),size,size)}
  function clear(){fx.length=0;for(const k in deaths)delete deaths[k]}
  function show(type,x,y,life,color,extra){fx.push({type,x,y,life,t:0,color,...extra})}
  function pop(f,label,col,size=17,dy=0){
    const x=clamp(f.x,54,846),y=Math.max(27,f.y-57+dy);
    let off=0;
    for(const a of fx)if(a.type==='label'&&a.t<.3&&Math.abs(a.x-x)<48&&Math.abs(a.y-y)<28)off+=17;
    show('label',x,Math.max(24,y-off),.88,col,{label,size})
  }
  function event(s,e){
    const f=s.fighters[e.id],b=s.fighters[e.target],x=f.x,y=f.y-25,c=colors[f.kind];
    if(e.type==='kill'){
      deaths[b.id]=s.time;show('burst',b.x,b.y-15,.5,'#fff2d1');
    }else if(e.type==='hit'){
      show('burst',b.x,b.y-24,.29,e.crit?gold:'#ffeecc');
      if(f.kind!==5)show('slash',b.x,b.y-27,.22,e.skill?c:'#fff0c0',{a:Math.atan2(b.y-f.y,b.x-f.x),big:e.skill});
      pop(b,(e.crit?'! ':'')+e.amount,e.crit?'#ffbf54':'#fff1dc',e.crit?20:14,28);
    }else if(e.type==='parry'||e.type==='dodge'){
      pop(f,e.type==='parry'?'패링':'회피',ice,15,8);
      show('wave',x,y,.31,ice,{radius:39});
    }else if(e.type==='swing'||e.type==='skill'){
      const skill=e.type==='skill';
      if(skill){
        pop(f,f.skill,'#fff3aa',16,-14);
        show('wave',x,f.y,.56,c,{radius:f.kind===6?105:50});
        if(f.kind===5){show('wave',b.x,b.y,e.delay+.34,'#be9aff',{radius:87});show('beam',b.x-44,b.y-170,e.delay,'#f98fff',{dest:b})}
        if(f.kind===7)show('burst',x,y,.6,'#adb3c4');
      }
      if((f.kind===5&&!skill)||(f.kind===2&&skill))show('beam',x,y,e.delay,c,{dest:b});
    }
  }
  function earn(f,p){
    const many=p.amount>5;
    pop(f,'+'+p.amount+'G',gold,many?22:17,-23);
    if(many)show('burst',f.x,f.y-46,.52,gold);
  }
  function advance(dt){for(let i=fx.length-1;i>=0;i--){fx[i].t+=dt;if(fx[i].t>fx[i].life)fx.splice(i,1)}}
  function effects(){
    for(const a of fx){
      const k=a.t/a.life,u=1-k,x=a.x,y=a.y;
      g.save();g.globalAlpha=Math.min(1,u*3.7);
      if(a.type==='burst')for(let j=0;j<10;j++){
        const v=6+(20+4*(j%4))*Math.sqrt(k);
        box(x+Math.cos(j*2.4)*v,y+Math.sin(j*2.4)*v+15*k*k,3,3,a.color)
      }
      if(a.type==='label')text(a.label,x,Math.max(0,y-32*k),a.color,a.size+(k<.15?2:0),4);
      if(a.type==='wave')ring(x,y,a.radius*(.3+.7*k),a.radius*(.18+.54*k),a.color,4*u);
      if(a.type==='slash'){
        g.translate(x,y);g.rotate(a.a);g.strokeStyle=a.color;g.lineWidth=(a.big?10:6)*u;
        g.beginPath();g.arc(-32,0,31+10*k,-1.3+1.1*k,.37+1.2*k);g.stroke()
      }
      if(a.type==='beam'){
        const b=a.dest;
        for(let j=0;j<6;j++){
          const v=Math.max(0,k-.045*j),xx=x+(b.x-x)*v,yy=y+(b.y-y-23)*v;
          ring(xx,yy,8-j,8-j,a.color);if(!j){halo(xx,yy,28,a.color);ring(xx,yy,4,4,'#fff')}
        }
      }
      g.restore()
    }
  }
  function pilot(s,A){
    const {x,y}=A;
    ring(x,y,34,22,'#1220336b');ring(x,y,34,22,'#fff6b2',2);
    ring(x,y,8,5,'#fff7b7',2);
    for(let i=0;i<=26;i++){
      const p=Flight.point(A,i/26);
      if(i%2===0)box(p.x-2,p.ground-2,4,4,'#3a1b2580');
      box(p.x-3,p.y-3,6,6,'#432334');box(p.x-2,p.y-2,4,4,i%3?'#ffe883':'#fff')
    }
    const xx=clamp(x,66,834),yy=clamp(y+37,23,483);
    box(xx-63,yy-14,126,28,'#111528ed');text(A.angle+'°   '+A.power+'%',xx,yy,gold,16);
  }
  function draw(state,now){
    const {s,picks,focused,mode,drop,aim,chosen,hover}=state,bet=mode==='bet';
    if(bg.complete&&bg.naturalWidth)g.drawImage(bg,0,0,900,540);else box(0,0,900,540,'#955e46');
    for(const [i,x,y] of [[1,331,45],[2,568,45],[3,21,165],[4,875,154],[5,30,420],[6,852,424]]){
      halo(x,y,47+6*Math.cos(i+now*5),'#ff9d2755');
      for(let j=0;j<6;j++){const q=(now*.67+j/6+i*.37)%1;box(x+12*Math.sin(j+i+q*3),y-q*58,2,2,q<.5?'#ffec84':'#ffc0448e')}
    }
    g.save();g.translate(0,h);
    if(s.time>10&&!s.done){
      g.beginPath();g.rect(-5,-30,910,580);g.ellipse(450,270,s.rx+14,s.ry+14,0,0,Math.PI*2);
      g.fillStyle='rgba(65,12,37,'+Math.min(.42,(s.time-10)*.05)+')';g.fill('evenodd');
      ring(450,270,s.rx+14,s.ry+14,'#ff9957aa',2)
    }
    const sorted=s.fighters.slice().sort((a,b)=>a.y-b.y), tags=[];
    for(const f of sorted){
      const {x,y,id}=f,idx=picks.indexOf(id),color=idx===0?gold:ice;
      if(!f.alive)continue;
      ring(x,y+1,28,9,'#29152972');ring(x,y+1,17,6,'#31131f59');
      if(idx!==-1||hover===id||bet&&focused===id){
        const hue=idx!==-1?color:'#fff1c0';
        ring(x,y,34,12,'#3b2637',5);ring(x,y,34,12,hue,3);
        if(idx!==-1){ring(x,y,29,9,hue,1.5);ring(x,y,34,12,hue+'33')}
      }
    }
    for(const f of sorted){
      const dead=f.alive?0:clamp((s.time-deaths[f.id])/.36,0,1);
      if(!f.alive&&s.time-deaths[f.id]>.7)continue;
      const {x,y,id}=f,idx=picks.indexOf(id),sz=bet?67:55;
      g.save();if(dead)g.globalAlpha=1-dead*.85;
      if(f.castingSkill&&f.cast>.05)halo(x,y-30,52,colors[f.kind]+'a0');
      Heroes.draw(g,f.kind,x,y,sz,{...f,time:now,dead});
      g.restore();
      if(!f.alive)continue;
      const chosen=idx>=0,c=chosen?(idx?ice:gold):focused===id&&bet?'#fff4c3':'#e2dbdb';
      const W=bet?84:chosen?74:54;
      let X=Math.round(x),Y=Math.max(-1,Math.round(y-sz-17));
      if(!bet){
        for(let n=0;n<6;n++){
          const conflict=tags.find(t=>Math.abs(t.X-X)<(t.W+W)/2+3&&Math.abs(t.Y-Y)<27);
          if(!conflict)break;
          Y=conflict.Y+28
        }
      }
      tags.push({X,Y,W,chosen,c,f,idx});
    }
    for(const {X,Y,W,chosen,c,f,idx} of tags){
      const left=X-W/2,H=bet?23:25;
      box(left-1,Y-H/2-1,W+2,H+2,chosen?c:'#201626');
      box(left,Y-H/2,W,H,chosen?'#2d2331':'#1a1723ec');
      if(bet){
        box(left+1,Y-10,21,21,chosen?'#815128':'#424058');
        text(f.id+1,left+11,Y,c,13);text(f.name,X+11,Y,c,14);
        if(f.hp<f.maxHp){box(left,Y+12,W,5,'#342036');box(left,Y+12,W*f.hp/f.maxHp,4,'#65dc98')}
        if(focused===f.id){
          for(let j=0;j<6;j++)box(f.x-9+j*1.5,f.y+17+2*j+Math.sin(now*4)*2,18-j*3,2,'#fff1a0');
        }
      }else{
        text((f.id+1)+' '+f.name,X,Y-5,c,chosen?13:12);
        box(left+2,Y+3,W-4,5,'#5d2a40');box(left+2,Y+3,(W-4)*f.hp/f.maxHp,5,f.hp>f.maxHp*.3?'#66e39a':'#ff6447');
        box(left+2,Y+9,(W-4)*clamp(1-f.skillCd/f.skillMaxCd,0,1),2,'#87caff');
        let j=0;
        for(const k of ['sword','armor'])if(f.items[k])img(k,X+W/2+10+18*j++,Y,23);
      }
      if(chosen)img('chip',left-4,Y-8,21);
      if(idx===0&&picks[1]===f.id)img('chip',left-10,Y+5,21);
    }
    effects();
    if(chosen){
      pilot(s,aim);
      const o=Flight.start;
      ring(o.x,o.y,31,11,'#321a21');ring(o.x,o.y,31,11,gold,2);
      halo(o.x,o.y-10,39,'#ffcc72b0');img(chosen,o.x,o.y-11,39);
    }
    if(drop){
      const p=Flight.point(drop,drop.age/drop.duration);
      ring(p.x,p.ground,18,6,'#2e192563');halo(p.x,p.y,34,'#ffe375bf');img(drop.item,p.x,p.y-11,36);
      if(drop.age>drop.duration)ring(p.x,p.ground,30+Math.sin(now*7)*4,12,'#fffbaf',2)
    }
    g.restore()
  }
  globalThis.Field={draw,event,clear,earn,pop,advance,offset:h};
})();

(() => {
  'use strict';
  const clamp=(x,l,h)=>Math.max(l,Math.min(h,x));
  const inks=['#789fdd','#40eee5','#ffcc58','#40eee5','#789fdd'];
  const rewards=[1,2,5,2,1];
  function rect(c,x,y,w,h,col) {
    c.fillStyle=col;c.fillRect(Math.round(x),Math.round(y),w,h);
  }
  function dot(c,x,y,r,col){
    c.beginPath();c.arc(x,y,r,0,Math.PI*2);c.fillStyle=col;c.fill();
  }
  function glow(c,x,y,r,col){
    const g=c.createRadialGradient(x,y,0,x,y,r);
    g.addColorStop(0,col);g.addColorStop(1,col.slice(0,7)+'00');
    rect(c,x-r,y-r,2*r,2*r,g);
  }
  function label(c,txt,x,y,col,size){
    c.font='bold '+size+'px Galmuri, sans-serif';c.textAlign='center';c.textBaseline='middle';
    c.lineWidth=4;c.lineJoin='round';c.strokeStyle='#080a1f';
    c.strokeText(txt,Math.round(x),Math.round(y));c.fillStyle=col;c.fillText(txt,Math.round(x),Math.round(y));
  }
  function gem(c,x,y,r,color){
    const g=c.createRadialGradient(x-r*.3,y-r*.42,0,x,y,r);
    g.addColorStop(0,'#ffffff');g.addColorStop(.22,'#e4f6ff');g.addColorStop(.47,color);
    g.addColorStop(.85,'#4154a0');g.addColorStop(1,'#a5eaff');
    dot(c,x,y+1,r+1,'#060b20');dot(c,x,y,r,g);
    rect(c,x-r*.5,y-r*.55,Math.ceil(r*.42),Math.ceil(r*.33),'#fff');
  }
  function medallion(c,x,y,col,type){
    glow(c,x,y,32,col+'50');
    dot(c,x,y+1,20,'#050820');dot(c,x,y,18,col);
    dot(c,x,y+1,16,'#131331');dot(c,x,y,14,col+'4d');
    c.beginPath();c.arc(x,y,17,3.72,5.04);c.strokeStyle='#fff7db';c.lineWidth=2;c.stroke();
    icon(c,type,x,y,26);
  }
  function sparks(fx,x,y,col,count){
    for(let i=0;i<count;i++){
      const a=Math.random()*Math.PI*2, v=30+Math.random()*112;
      fx.push({x,y,col,vx:Math.cos(a)*v,vy:Math.sin(a)*v-60,dur:.25+Math.random()*.35,t:0});
    }
  }
  class Board{
    constructor(canvas,pins){
      this.pins=pins;this.c=canvas.getContext('2d');
      this.back=new Image();this.back.src='assets/dragon.png';
      this.angle=-.45;this.power=1;
      this.clear();
    }
    clear(){
      this.fx=[];this.popup=null;this.flash=0;this.bin=[0,0,0,0,0];this.marked=new Map();
      this.hover=null;this.selected=null;this.edit=false;
    }
    impact(p,txt){
      const col=Rules.pins[p.type][1];
      this.marked.set(p.id,.22);
      sparks(this.fx,p.x,p.y,col,p.type==='basic'?5:13);
      this.fx.push({x:p.x,y:p.y-18,col:p.type==='basic'?'#e0fcff':col,txt,dur:.67,t:0});
    }
    exit({x,y,mult}){
      const i=clamp(Math.floor((x-10)/148),0,4);
      this.bin[i]=.52;sparks(this.fx,x,y,inks[i],24);
    }
    announce(txt,col='#ffdf7e'){
      this.popup={txt,col,t:0};
    }
    tick(dt){
      this.flash=Math.max(0,this.flash-dt);
      this.fx=this.fx.filter(e=>(e.t+=dt)<e.dur);
      for(const [key,t] of this.marked) t>dt?this.marked.set(key,t-dt):this.marked.delete(key);
      if(this.popup && (this.popup.t+=dt)>1.28) this.popup=null;
      for(let i=0;i<5;i++)this.bin[i]=Math.max(0,this.bin[i]-dt);
    }
    background(c,t){
      const img=this.back;
      if(img.naturalWidth){
        const head=Math.round(img.naturalHeight*.285);
        c.imageSmoothingEnabled=true;
        c.drawImage(img,0,0,img.naturalWidth,head,0,0,760,106);
        c.drawImage(img,0,head,img.naturalWidth,img.naturalHeight-head,0,106,760,460);
        c.imageSmoothingEnabled=false;
      }else rect(c,0,0,760,566,'#131430');
      for(let i=0;i<96;i++){
        let k=(i*107+t*(5+i%11))%521;
        const x=30+(i*i*37+173*i)%700+Math.sin(i*8+t*.68)*6;
        c.globalAlpha=(.22+.32*Math.sin(i*7+t)**2)*Math.min(1,k/64,(521-k)/64);
        rect(c,x,527-k,i%2+1,2,i%3?'#f7ad5c':'#b69dff');
      }
      c.globalAlpha=1;
      glow(c,380,77,38+4*Math.sin(t*6),'#ff831cc0');
      if(this.flash) glow(c,380,77,115*this.flash*4,'#fff093');
    }
    bins(c){
      for(let i=0;i<5;i++){
        const x=10+i*148,m=x+74,col=inks[i];
        const g=c.createLinearGradient(0,486,0,566);
        g.addColorStop(0,col+'00');g.addColorStop(.58,col+(this.bin[i]?'bc':'32'));
        g.addColorStop(.59,'#111329');g.addColorStop(.63,col+'6f');g.addColorStop(1,col+'19');
        rect(c,x,486,148,80,g);
        rect(c,x+3,532,142,3,col);
        rect(c,x+3,563,142,3,col+'86');
        if(this.bin[i])glow(c,m,533,85,col+'ba');
        for(const a of [-1,1]){
          rect(c,m+a*48-3,548,6,3,col+'9c');rect(c,m+a*48-1,546,2,7,col+'9c');
        }
        label(c,'×'+rewards[i],m,550,col,23);
      }
      for(let i=0;i<=5;i++){
        const x=10+i*148;
        rect(c,x-5,509,10,57,'#221b34');
        rect(c,x-3,503,6,63,'#b38253');
        rect(c,x-1,494,2,72,'#ffe3a5');
        rect(c,x-4,500,8,9,'#ebbb75');
        rect(c,x-2,502,4,5,'#bc5738');
        rect(c,x-7,531,14,10,'#ba865c');
        rect(c,x-5,533,10,3,'#ffe694');
      }
    }
    draw(cue,t,bounces=0){
      const c=this.c;
      this.background(c,t);
      this.bins(c);
      for(const p of this.pins.pegs){
        const {x,y,type,level,active}=p;
        if(!active && type==='basic'){
          dot(c,x,y,4,'#8986ba40');continue;
        }
        if(!active)c.globalAlpha=.36;
        const col=Rules.pins[type][1];
        if(type==='basic'){
          glow(c,x,y,14,'#597dfa4a');gem(c,x,y,8,'#91bafc');
        }else{
          medallion(c,x,y,col,type);
          if(level>1)label(c,String(level),x+14,y+11,'#fff396',15);
        }
        c.globalAlpha=1;
        if(this.marked.has(p.id)){
          const f=this.marked.get(p.id)/.22;
          c.globalAlpha=f;dot(c,x,y,p.r+5,'#ffffff');glow(c,x,y,36,col);c.globalAlpha=1;
        }
        if(this.edit){
          const hl=this.selected===p||this.hover===p;
          c.beginPath();c.arc(x,y,hl?24:21,0,Math.PI*2);
          c.lineWidth=hl?3:1;c.strokeStyle=this.selected===p?'#ffde69':hl?'#ffffff':'#78d5ff57';c.stroke();
        }
      }
      if(cue){
        const path=this.pins.preview(this.angle,this.power,bounces);
        let gap=0,prev=path[0];
        for(const pt of path){
          gap+=Math.hypot(prev.x-pt.x,prev.y-pt.y);
          if(gap>9){dot(c,pt.x,pt.y,2.1,'#fff7cd');gap=0}
          prev=pt;
        }
        c.beginPath();c.arc(prev.x,prev.y,9,0,Math.PI*2);c.lineWidth=1.5;c.strokeStyle='#fff6bf';c.stroke();
        glow(c,380,77,22,'#00e5ff');gem(c,380,77,11,'#22efff');
      }
      for(const b of this.pins.balls){
        b.trail.forEach((p,i)=>{c.globalAlpha=(i+1)*.042;dot(c,p.x,p.y,2+i*.51,'#48f6ff')});
        c.globalAlpha=1;glow(c,b.x,b.y,28,'#3beeff');gem(c,b.x,b.y,b.r,'#17f6ff');
      }
      for(const e of this.fx){
        const u=e.t/e.dur;
        c.globalAlpha=Math.min(1,2*(1-u));
        if(e.txt)label(c,e.txt,e.x,e.y-42*u,e.col,16);
        else rect(c,e.x+e.t*e.vx,e.y+e.t*e.vy+190*e.t*e.t,3,3,e.col);
      }
      c.globalAlpha=1;
      if(this.popup){
        const {txt,col,t:u}=this.popup;
        const y=302-10*Math.min(1,u*5);
        c.globalAlpha=clamp((1.28-u)*4,0,1);
        c.font='bold 24px Galmuri';
        const w=c.measureText(txt).width+58;
        rect(c,380-w/2,y-27,w,54,'#07091fea');
        rect(c,380-w/2,y-27,w,2,col);
        rect(c,380-w/2,y+25,w,2,col);
        label(c,txt,380,y,col,24);c.globalAlpha=1;
      }
    }
  }
  window.Board=Board;
})();

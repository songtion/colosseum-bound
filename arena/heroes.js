// Hand-drawn SD sprites. Coordinates below are pixels in a 32-pixel-high pose.
(() => {
  'use strict';
  const colors = ['#ff5960','#54aaff','#37d6bf','#ffc84c','#da77ff','#8e89ff','#ff873b','#9bdf4e'];
  const ink=0x180f25, white=0xfff8e4, sky=0x9df9ff;
  const red  =[0x521b3b,0x982342,0xd93242,0xff5743,0xffad6b];
  const blue =[0x1c295e,0x21449b,0x257ee8,0x4cbcfa,0xc4faff];
  const jade =[0x113d49,0x14616a,0x119287,0x38deac,0xc8ffd6];
  const gold =[0x753727,0xb36724,0xf5a827,0xffdc59,0xfff6b0];
  const iris =[0x39174f,0x62268d,0x9c43cf,0xe279ff,0xffc6ff];
  const dusk =[0x241e54,0x3c3791,0x6059df,0x999bff,0xcfe4ff];
  const fire =[0x6f2125,0xac3021,0xe45b1c,0xff9029,0xffdf65];
  const leaf =[0x234335,0x3b7028,0x76b723,0xb8ee48,0xf2ff94];
  const tint =[red,blue,jade,gold,iris,dusk,fire,leaf];
  const iron =[0x292039,0x433955,0x6d6384,0xb299bd,0xe7d6d4];
  const steel=[0x283354,0x46527b,0x8293b7,0xcadbed,0xfffef2];
  const oak  =[0x432133,0x71382f,0xa4562c,0xde8848,0xffce83];
  const peach=[0x9e493f,0xcf7060,0xf09269,0xffc48d,0xffddad];
  const honey=[0x783238,0xa34a40,0xbd6748,0xeb9355,0xffba79];
  const rose =[0xb45258,0xe58069,0xffaf80,0xffd49c,0xffe8c5];
  const skin =[peach,rose,peach,honey,honey,rose,honey,peach];
  const navy =[0x211929,0x30263d,0x463750,0x665373,0x9187a8];
  const flax =[0x873d31,0xcb6d32,0xffac3b,0xffd76a,0xfff1a4];
  const pine =[0x112031,0x153248,0x155266,0x22878d,0x6cc7b4];
  const lilac=[0x542f78,0x8b55ad,0xbc86e0,0xf5b1fa,0xffe0ff];
  const snow =[0x57478c,0x8f7ccc,0xc3b2fa,0xf3ebff,0xffffff];

  // Small software pixel grid keeps diagonal edges sharp, including rotated blades.
  let dst;
  function tile(left,top,w,h,paint,outline=true) {
    const prev=dst;
    const img=dst={left,top,w,h,data:new Uint32Array(w*h)};
    paint();
    if (outline) {
      const a=img.data;
      // ink is ignored as a source so that the stroke never grows in place.
      for(let y=1;y<h-1;y++) for(let i=y*w+1;i<(y+1)*w-1;i++) {
        if(!a[i] || a[i]===ink) continue;
        if(!a[i+1])a[i+1]=ink;
        if(!a[i-1])a[i-1]=ink;
        if(!a[i+w])a[i+w]=ink;
        if(!a[i-w])a[i-w]=ink;
      }
    }
    dst=prev;
    return img;
  }
  function r(c,x,y,w=1,h=1) {
    const {data,left,top,w:W,h:H}=dst;
    x-=left; y-=top;
    const x0=Math.max(0,x), x1=Math.min(W,x+w);
    if(x1<=x0)return;
    for(let j=Math.max(0,y);j<Math.min(y+h,H);j++) data.fill(c,j*W+x0,j*W+x1);
  }
  function l(c,...p) {
    for(let i=0;i<p.length-2;i+=2){
      const x=p[i], y=p[i+1], dx=p[i+2]-x, dy=p[i+3]-y;
      const n=Math.max(1,Math.abs(dx),Math.abs(dy));
      for(let s=0;s<=n;s++)r(c,Math.round(x+s*dx/n),Math.round(y+s*dy/n));
    }
  }
  function p(c,...a) {
    let lo=a[1], hi=lo;
    for(let i=3;i<a.length;i+=2) {lo=Math.min(lo,a[i]);hi=Math.max(hi,a[i]);}
    const xs=[];
    for(let y=lo;y<hi;y++) {
      xs.length=0;
      for(let i=0,j=a.length-2;i<a.length;j=i,i+=2) {
        if((a[i+1]>y)===(a[j+1]>y))continue;
        xs.push(Math.round(a[i]+(a[j]-a[i])*(y-a[i+1])/(a[j+1]-a[i+1])));
      }
      xs.sort((a,b)=>a-b);
      for(let i=0;i<xs.length-1;i+=2)r(c,xs[i],y,xs[i+1]-xs[i]+1);
    }
    l(c,...a,a[0],a[1]);
  }
  function paste(img,x=0,y=0,angle=0) {
    const {left,top,w,h,data}=img;
    const A=dst.data, W=dst.w, H=dst.h;
    x-=dst.left; y-=dst.top;
    if(!angle) {
      x+=left; y+=top;
      const imax=Math.min(w,W-x);
      for(let j=Math.max(-y,0);j<Math.min(h,H-y);j++) {
        let k=(y+j)*W+x;
        for(let i=Math.max(-x,0);i<imax;i++)if(data[j*w+i])A[k+i]=data[j*w+i];
      }
      return;
    }
    const a=Math.cos(angle), b=Math.sin(angle);
    for(let j=0;j<H;j++) for(let i=0;i<W;i++) {
      const u=Math.round(a*(i-x)+b*(j-y))-left;
      const v=Math.round(a*(j-y)-b*(i-x))-top;
      if(u>=0 && v>=0 && u<w && v<h && data[v*w+u]) A[j*W+i]=data[v*w+u];
    }
  }
  function gem(t,x,y) {
    r(t[0],x-1,y-1,3,3);r(t[1],x,y-2,1,5);
    r(t[2],x-1,y,3);r(t[3],x,y-1,1,3);r(t[4],x,y-1);
  }
  function feather(t,x,y) {
    p(t[0],x,y,x-4,y-1,x-6,y-6,x-2,y-5,x,y-3);
    p(t[2],x-1,y-2,x-4,y-3,x-7,y-7,x-2,y-6);
    l(t[4],x-7,y-7,x-3,y-5,x-2,y-5);l(t[1],x,y,x-4,y-4);
  }
  // The face turns slightly to the right. Foreground locks and masks cover the temples.
  function face(k,blink) {
    const s=skin[k], t=tint[k];
    p(s[0],7,8,20,8,21,11,21,16,18,19,12,19,7,16);
    p(s[2],7,8,20,8,21,11,21,15,19,18,13,19,8,16);
    p(s[3],9,10,20,10,21,12,21,15,19,17,18,18,13,18,9,16);
    r(s[4],14,15,5,2);r(s[4],12,15,4); r(s[4],20,15);
    r(s[2],9,16,3);r(s[2],20,16,2);
    p(s[2],5,12,8,13,8,16,6,16,5,15);r(s[3],5,13,2);r(s[1],6,14);
    const eye=k===0?fire:k===4?iris:k===5?blue:t;
    const soft=k===1||k===5||k===7;
    for (const x of [12,19]) {
      if(blink){r(ink,x,14,2);continue;}
      r(white,x-1,13,3,2);
      r(ink,x,12,2,3);
      r(ink,x-1,12,x===12?4:3);
      r(eye[2],x,14,2);r(eye[4],x,14);r(0xffffff,x,12);
      if(soft)r(ink,x===12?10:21,11);
    }
    if(!soft) {
      l(ink,10,10,13,11,14,12);l(ink,18,12,21,10);
    }
    if(k===1||k===2||k===5){r(0xf48a79,10,15,2);r(0xf48a79,20,15);}
    r(s[1],16,15);r(s[0],15,17,2);
    if(k===1||k===7)r(s[1],17,16);
    if(k===7){r(s[1],10,15);r(s[1],12,16);r(s[1],20,16);r(white,15,16,2);}
  }
  function twin(k,blink) {
    const h=navy;
    p(h[0],2,8,4,4,11,3,19,4,20,10,10,14,7,19,4,15,1,16,3,13,0,11,4,11);
    face(k,blink);
    // Red forehead wrap, split into three strips at the knot.
    p(red[1],4,8,20,6,22,9,13,10,9,12,4,11);
    l(red[3],4,9,13,8,21,7);r(red[4],18,8,3);
    p(h[0],1,8,4,5,1,4,7,4,6,1,11,3,16,1,15,3,22,3,19,5,23,6,
      21,7,19,10,18,7,15,10,15,6,11,11,10,9,8,14,6,11,3,12,4,9);
    p(h[1],1,7,6,5,3,4,8,4,7,1,11,4,15,1,14,4,22,3,18,6,21,6,19,8,
      18,6,16,8,16,5,11,9,11,7,7,11,8,7,4,9,5,7);
    p(h[2],4,7,10,4,9,2,12,4,15,2,14,4,18,4,12,6,9,8,10,6);
    l(h[3],5,6,8,5,11,5); l(h[4],13,5,16,4);r(h[3],7,7,2);
    l(h[2],4,11,6,9,5,13);r(gold[3],7,16);r(red[2],3,10,2,2);
    p(red[0],8,18,13,17,17,18,21,17,20,20,13,21,7,20);
    l(red[3],8,18,16,19,20,18);r(red[2],10,19,4);
  }
  function knight(k,blink){
    const h=flax;
    p(h[0],1,18,3,11,3,7,6,3,12,2,19,4,22,10,21,14,23,18,19,17,17,20,7,20,8,18);
    p(h[2],2,17,4,10,5,15,7,18,4,17,3,18);
    face(k,blink);
    p(h[1],3,12,3,7,6,3,12,1,18,2,21,5,22,10,19,9,17,6,16,9,12,11,
      13,8,9,11,10,16,11,18,8,17,6,14,6,10);
    p(h[3],4,10,4,6,7,3,12,2,18,3,21,6,22,9,19,7,17,5,15,8,13,9,14,6,
      9,10,8,15,6,11,8,6);
    p(h[2],4,8,5,5,11,2,16,3,10,4,9,8,8,6);
    l(h[4],6,5,10,4,13,4);r(h[4],15,4,3);r(h[4],10,6,3);r(h[4],8,12,1,3);
    l(h[1],14,6,17,4,20,5);
    // Winged circlet.
    p(steel[1],1,4,6,7,7,10,7,13,4,12,1,9,3,9,1,7);
    p(steel[3],1,4,5,7,6,10,2,7);
    l(steel[4],1,4,5,7);l(steel[2],2,8,5,11);r(steel[4],3,10,2);
    l(gold[1],7,10,15,8,17,9,21,8);l(gold[4],7,9,15,7,17,8,21,7);
    gem(blue,6,12);r(gold[4],6,15);gem(blue,17,9);
  }
  function lancer(k,blink) {
    const h=pine;
    // High ponytail swept behind the head.
    p(h[0],8,6,7,2,3,1,-1,2,-4,7,-4,13,-6,16,-2,15,0,12,0,16,3,12,3,8,6,6);
    p(h[2],7,5,5,2,1,2,-2,4,-3,9,-3,13,-1,11,0,6,3,4);
    l(h[3],-3,9,-2,5,1,3,4,3);r(h[4],-2,6,1,2);
    l(h[1],-2,14,1,9,1,6,3,5);
    p(gold[1],3,7,5,2,9,3,7,7);l(gold[4],4,6,5,3,8,4);
    p(h[0],3,8,8,4,14,2,19,4,21,9,17,11,10,16,9,20,6,18,4,15);
    face(k,blink);
    p(h[0],4,13,3,9,6,5,11,2,16,2,21,5,22,11,19,9,17,6,15,9,10,11,
      10,16,8,18,8,14,6,10);
    p(h[1],4,11,4,8,8,4,13,2,18,3,21,6,21,9,18,6,17,4,16,7,12,9,
      9,10,9,15,8,11,7,9);
    p(h[2],5,9,7,5,12,3,17,3,13,5,9,9,10,6);
    l(h[3],7,7,9,5,14,4);r(h[4],11,5,2);r(h[2],19,5,2);r(h[3],8,10,1,3);
    l(gold[2],1,4,8,9);l(gold[4],1,3,5,6);
    gem(jade,4,7);r(gold[3],6,16,1,2);r(jade[3],6,18,1,2);
    l(jade[3],15,10,17,9,18,10);r(gold[4],17,10);
  }
  function guardian(k,blink){
    const t=gold;
    p(red[0],1,6,2,2,6,0,11,0,16,4,11,6,8,3,4,6,5,4);
    p(red[2],1,5,3,2,7,0,10,0,14,3,8,2,5,3);l(red[4],3,2,7,1,10,1);
    p(t[0],2,14,3,8,7,4,13,3,18,4,21,7,22,13,20,18,16,20,8,19,3,17);
    p(t[1],3,14,4,8,8,5,14,4,20,7,21,12,17,14,6,11,6,16);
    p(t[2],5,10,7,6,12,4,18,5,21,9,17,11,11,9);
    p(t[3],8,7,12,4,17,5,20,8,14,7,12,8);
    r(t[4],10,6,4);r(white,12,5,3);
    p(ink,7,10,16,12,22,10,22,14,18,16,11,15,7,14);
    if(!blink){
      l(0x2675a2,10,12,14,14,15,14);r(sky,12,13,3);r(white,13,13);
      l(0x2675a2,19,14,21,12);r(sky,19,13,2);
    }
    l(t[3],7,9,16,11,22,9);l(t[4],10,9,15,10);
    p(t[2],15,4,17,3,18,7,17,14,15,11,16,8);
    l(t[4],16,4,17,7,17,12);gem(blue,17,8);
    p(t[2],8,14,17,16,22,14,21,18,17,20,11,18);
    l(t[4],9,14,17,16,21,14);l(t[3],17,16,17,19,20,18);
    r(t[0],12,16,1,2);r(t[0],14,17,1,2);r(t[0],19,16,1,2);
    p(t[1],2,10,5,8,9,11,8,17,4,16,3,14);
    l(t[3],3,10,6,9,8,11,7,15);gem(t,5,12);r(t[4],3,14);
  }
  function shadow(k,blink){
    const h=iris;
    p(h[0],1,16,2,8,6,4,14,1,19,3,22,7,22,16,20,20,12,21,4,19);
    face(k,blink);
    p(ink,7,12,11,8,18,7,21,9,20,11,17,10,15,12,12,11,10,16);
    p(h[0],2,15,3,8,6,4,14,1,19,3,22,8,22,11,17,8,15,10,10,11,8,15,9,20,4,18);
    p(h[1],2,15,3,8,8,4,15,2,19,4,22,9,17,6,14,9,10,10,7,14,7,18);
    p(h[2],3,11,5,6,13,2,16,2,10,5,9,8,5,11);
    l(h[3],4,8,7,5,13,2);l(h[2],17,4,20,5,21,7);
    l(h[3],7,14,9,11,14,9,17,7,21,9);
    gem(h,16,7);r(white,16,6);
    p(navy[0],8,14,13,16,17,14,21,15,21,18,17,20,12,19,8,17);
    l(navy[3],9,14,13,16,17,15,21,15);
    l(h[2],9,15,13,18,17,19,20,17);
    l(h[1],4,14,7,17,6,19);l(h[3],4,15,7,18);
    if(!blink){r(h[3],12,14,2);r(h[3],19,14,2);}
  }
  function witch(k,blink) {
    const h=snow,t=dusk;
    p(h[0],3,18,5,8,11,4,20,7,22,12,22,18,23,20,18,20,13,21,6,21);
    p(h[2],4,18,6,8,20,8,22,19,20,18,18,20,10,17,7,20);
    face(k,blink);
    p(h[1],6,18,6,8,20,8,21,12,19,10,17,9,15,12,15,10,11,11,9,14,10,18,8,20);
    p(h[3],7,18,7,8,19,8,20,11,17,8,15,11,15,9,11,10,9,12,9,18,8,19);
    r(h[4],7,13,2);r(h[2],8,15,1,3);r(h[4],21,10);
    // Velvet hat with a floppy point, broad brim and crescent clasp.
    p(t[0],3,8,7,4,5,2,1,3,3,1,10,-1,16,1,20,7,24,8,26,10,20,9,12,9,
      5,12,0,12,-2,10);
    p(t[1],4,7,8,4,6,2,2,3,4,1,10,0,15,2,18,6);
    p(t[2],8,4,9,2,5,1,11,0,15,2,17,4,13,3);
    r(t[3],9,1,4);l(t[3],2,2,5,1,7,1);
    p(lilac[0],4,8,5,6,18,4,20,7,12,7);
    l(lilac[2],5,7,13,5,18,5);l(gold[3],6,8,12,6,19,6);
    p(t[1],-1,10,6,8,17,6,23,7,26,9,20,8,13,8,5,11,1,11);
    l(t[3],-1,10,5,8,13,7,21,7,25,9);r(t[4],15,7,6);
    p(gold[2],8,4,6,5,7,8,10,8,11,6,9,7,8,6);
    l(gold[4],8,4,7,5,7,7,9,8);gem(iris,5,9);r(gold[4],5,12,1,3);
    gem(blue,5,16);
  }
  function berserker(k,blink) {
    const h=fire;
    p(h[0],1,14,4,10,2,6,11,3,17,6,19,14,22,17,19,20,15,21,9,19,4,18,5,16);
    face(k,blink);
    p(h[1],1,12,3,7,0,6,6,5,4,1,10,4,10,0,15,3,21,1,19,5,23,5,20,9,13,10,9,14,7,11,5,13);
    p(h[2],2,10,4,7,1,6,7,6,5,2,11,5,10,0,15,4,20,2,17,6,23,5,18,8,10,9,7,10,5,9);
    p(h[3],5,8,9,7,6,3,12,6,11,1,15,5,19,3,17,7,9,8);
    l(h[4],12,2,14,5,16,5);r(h[4],9,6,2);r(h[4],16,7,3);
    p(iron[0],2,9,6,8,12,9,21,7,22,10,10,11,6,10,2,11);
    l(iron[2],2,9,9,9,11,10,21,8);r(steel[4],4,9);r(steel[3],8,10);r(steel[4],18,9);
    r(gold[3],6,16,2);r(gold[4],6,17);
    p(h[0],8,14,12,16,15,16,16,17,20,16,21,15,21,19,17,21,12,20,8,18);
    p(h[2],9,15,13,17,13,19,16,18,21,17,20,19,16,21,14,19,11,19);
    r(white,14,17,5);r(h[3],11,17,1,2);r(h[3],16,20,2);
    l(ink,10,11,12,11,14,12);l(ink,18,12,21,10);
  }
  function rogue(k,blink) {
    const t=leaf,h=oak;
    p(t[0],1,16,2,11,0,8,6,3,12,2,19,5,20,11,14,18,8,20,3,19);
    face(k,blink);
    p(h[0],4,14,3,8,8,5,19,6,22,9,21,11,18,9,15,11,15,9,10,12,9,16,8,12);
    p(h[2],4,12,5,8,18,6,21,9,18,8,15,10,16,8,10,11,10,9,7,13);
    l(h[3],7,11,11,8,14,8);r(h[4],18,8);
    p(t[1],0,8,5,4,10,2,15,2,20,5,22,7,16,7,10,9,5,13,6,17,2,16,3,10);
    p(t[2],0,8,5,4,11,2,15,3,20,6,11,7,5,11,2,10,4,8);
    p(t[3],5,6,10,3,15,3,18,5,12,4,8,6);
    r(t[4],9,4,3);l(t[3],2,7,5,5,7,5);
    l(oak[0],4,12,11,8,17,6,22,7);l(oak[2],3,11,11,7,17,5,22,6);
    feather(red,6,8);gem(gold,6,9);
    p(skin[k][0],1,12,6,13,9,15,7,17,4,16);
    p(skin[k][3],1,12,6,13,8,15,7,16,4,15);
    l(skin[k][1],4,14,6,14,7,15);r(gold[3],6,16,1,2);r(gold[4],6,17);
  }
  const headArt=[twin,knight,lancer,guardian,shadow,witch,berserker,rogue];
  const heads=[];
  function head(k,blink=false) {
    const key=k+(blink?8:0);
    return heads[key] ||= tile(-8,-3,37,27,()=>headArt[k](k,blink));
  }

  function weapon(k) {
    const t=tint[k], s=steel, g=gold;
    if(k===2) {
      r(oak[1],-1,-17,2,29);r(oak[3],0,-17,1,29);
      r(g[2],-1,10,2,2);r(g[3],-1,-18,2,2);
      p(t[1],0,-16,4,-14,3,-9,2,-13,-1,-15);l(t[3],1,-16,4,-14,4,-11);
      p(s[1],-1,-17,-3,-20,0,-28,2,-20,0,-17);
      p(s[3],-2,-20,0,-27,0,-19);
      l(s[4],0,-28,-3,-20,-2,-19);l(s[2],1,-24,2,-20);
      gem(t,0,-19);return;
    }
    if(k===5) {
      r(oak[1],-1,-13,2,20);r(oak[3],0,-13,1,20);r(g[3],-1,6,2,2);
      p(g[1],0,-10,-5,-14,-4,-18,-3,-15,0,-13,3,-15,4,-18,4,-14);
      l(g[3],-4,-18,-4,-15,-1,-12,2,-13,4,-16);
      l(g[4],-4,-17,-4,-15,-3,-14);gem(t,0,-11);
      p(t[1],0,-12,-3,-16,0,-21,3,-16);
      p(blue[3],-2,-16,0,-20,1,-17,0,-14);
      l(sky,0,-20,-2,-16,0,-14);r(white,-1,-17,2,2);r(iris[3],2,-16);
      return;
    }
    if(k===3 || k===6) {
      r(oak[0],-1,-14,3,19);r(oak[2],0,-14,2,19);r(oak[3],0,-14,1,19);
      for(const y of [-9,-6,4]){r(g[1],-1,y,3,2);r(g[3],0,y,2);}
      if(k===3){
        r(s[0],-5,-16,11,7);r(s[2],-5,-15,11,4);r(s[4],-5,-16,10);
        r(g[0],-3,-17,7,8);r(g[2],-2,-17,5,7);r(g[4],-2,-17,5);
        r(s[1],-6,-16,2,7);r(s[3],-6,-16,2,4);r(s[4],-6,-16,2);
        r(s[3],4,-16,2,7);r(s[4],5,-16,1,6);gem(red,0,-13);
      } else {
        for(const d of [-1,1]) {
          p(s[0],d,-16,d*6,-19,d*8,-15,d*7,-11,d*5,-8,d*4,-11,d,-12);
          p(s[2],d*2,-15,d*6,-18,d*7,-14,d*5,-10,d*4,-12,d*2,-13);
          p(s[1],d,-15,d*6,-17,d*5,-13,d,-13);
          l(s[4],d*6,-19,d*8,-15,d*7,-11,d*5,-8);
          l(s[3],d*6,-18,d*7,-15,d*6,-11);r(t[3],d*4,-15);
        }
        r(iron[1],-1,-17,3,7);r(g[3],0,-18,1,8);gem(fire,0,-14);
      }
      return;
    }
    const len=[15,20,0,0,12,0,0,11][k], w=k===1?2:1, bar=k===1?4:3;
    r(oak[0],-1,-3,2,7);r(oak[3],0,-2,1,6);r(g[3],-1,3,2,2);
    if(k===7||k===4){
      p(s[1],-2,-4,-2,-8,1,-len,2,-6,1,-4);
      p(s[3],-1,-4,1,-len,2,-6,1,-4);l(s[4],1,-len,2,-6,1,-5);
      l(t[3],-1,-5,-1,-8,1,-len);
    } else {
      p(s[1],-w,-4,-w,3-len,0,-len,w,3-len,w,-4);
      p(s[3],0,-4,0,-len,w,3-len,w,-5);
      l(white,0,-len,w,3-len,w,-5);r(s[4],0,2-len,1,3);
      r(t[2],-w,-7,1,3);r(t[4],0,-6,1,2);
    }
    l(g[1],-bar,-4,-bar+1,-2,bar-1,-2,bar,-4);
    r(g[3],-bar,-4,bar*2+1);r(g[4],1,-4,2);gem(t,0,-3);
  }
  function shield() {
    p(gold[0],-6,-5,0,-8,6,-5,5,3,0,7,-5,3);
    p(gold[2],-6,-5,0,-7,6,-5,4,3,0,6,-5,2);
    p(iron[0],-4,-4,0,-6,5,-4,3,2,0,5,-4,2);
    p(iron[2],-3,-3,0,-5,0,4,-3,1);
    p(iron[1],0,-5,4,-3,3,1,0,4);
    l(gold[4],-6,-5,0,-8,6,-5);l(gold[3],-5,-4,-5,1,0,6);
    r(gold[2],-1,-5,2,8);r(gold[2],-4,-2,8,2);r(gold[4],0,-5,1,8);
    r(gold[4],-3,-2,7);gem(red,0,-1);r(white,-5,-4);r(white,5,-4);
  }
  const weapons=tint.map((_,k)=>tile(-10,-30,21,44,()=>weapon(k)));
  const buckler=tile(-8,-10,17,20,shield);
  const mail=[iron,steel,steel,gold,iron,dusk,iron,oak];
  function coat(k,flutter) {
    const t=tint[k], end=(k===0||k===4?-7:-3)-flutter;
    if(k===0||k===4||k===2) {
      p(t[0],11,18,7,22,2,22,end+3,20,end,21,end+2,18,end,16,end+4,16,3,19);
      p(t[2],9,19,3,21,end+3,19,end,17,end+4,17,2,20);
      l(t[3],end,16,end+4,16,1,19,4,19);
      if(k!==2) {
        p(t[0],7,20,1,24,end+1,25,end+5,22,end+2,22,6,19);
        l(t[2],end+4,23,2,22,6,20);
      }
    } else if(k===6) {
      p(oak[0],7,18,1,19,3,20,0,22,3,24,2,27,8,26);
      l(flax[2],2,19,5,19,2,22,5,21);
    } else {
      p(t[0],10,17,8,29,2,30,end+1,28,end,29,end+2,25,4,20);
      p(t[1],7,19,4,27,0,29,end+2,27,end,28,end+4,23);
      p(t[2],8,19,1,25,end,27,end+2,24,5,20);
      l(t[3],end,27,end+3,23,5,20);l(gold[2],end+1,28,0,29,4,28);
      if(k===1)r(t[4],end+2,25,2);
    }
  }
  function boot(k,x,y) {
    const m=mail[k];
    r(ink,x-2,y-4,5,5);r(ink,x-2,y-1,7,2);
    r(oak[1],x-1,y-4,3,4);r(oak[2],x+1,y-1,3);
    r(m[1],x-2,y-4,5,3);r(m[2],x-1,y-4,4,2);r(m[3],x,y-4,2);
    r(m[3],x+1,y-1,2);
  }
  function armor(k) {
    const t=tint[k], m=mail[k];
    p(ink,5,19,17,18,19,23,17,25,19,28,12,28,9,27,4,28,6,24);
    p(m[1],7,19,17,19,18,23,16,25,18,27,14,27,10,26,5,27,7,23);
    p(m[2],8,19,17,19,17,22,15,24,10,23);
    l(m[3],9,21,14,22,17,21);r(m[4],15,22,2);r(m[0],9,23,4);
    if(k===6) {
      r(skin[k][2],10,20,7,4);r(skin[k][3],11,21,5);r(skin[k][1],13,22,2);
      l(oak[0],10,19,16,24);l(oak[2],11,19,17,24);
    }
    if(k===7||k===4||k===0) {
      l(oak[0],16,19,10,24);l(oak[2],17,19,11,24);r(gold[3],14,22);
    }
    r(oak[0],6,24,12,2);r(oak[2],9,24,8);r(gold[2],13,24,3,2);r(gold[4],14,24,2);
    if(k===5 || k===2) {
      p(t[0],7,25,12,26,14,25,16,26,19,29,15,30,10,29,4,30);
      p(t[2],7,25,11,26,8,29,4,29);p(t[1],14,26,16,26,18,29,13,29);
      l(gold[3],5,29,9,28,14,29,18,29);
    } else {
      r(t[2],10,26,3,2);r(t[3],11,26,1,3);
    }
    p(t[0],5,17,19,18,17,21,13,22,9,21,6,21);
    p(t[2],6,18,18,18,17,20,12,21,7,20);
    l(t[3],7,19,12,20,16,20);r(t[4],9,20,2);
    if(k===1||k===5||k===3)gem(gold,12,21);
    p(ink,3,22,5,19,9,19,11,22,10,24,5,24);
    p(m[2],4,22,6,20,9,20,10,22,9,23,5,23);
    l(m[3],4,22,6,20,9,20,10,21);r(m[4],6,20,2);r(gold[2],5,22);
    if(k===7) {
      p(oak[0],4,23,2,26,3,28,7,28,8,26,6,23);
      r(oak[2],3,25,4,2);r(gold[3],4,24,3);r(oak[4],4,25);
    }
  }
  function fist(k,x,y) {
    const m=k===6||k===7?skin[k]:mail[k];
    r(ink,x-2,y-1,5,4);r(ink,x-1,y-2,3,5);
    r(m[1],x-1,y-1,3,3);r(m[2],x-1,y-1,3,2);r(m[3],x,y-1,2);
    r(m[4],x+1,y-1);r(m[0],x-1,y+1);
  }
  function arm(k,x0,y0,x,y){
    const m=k===6?skin[k]:mail[k];
    for(let i=-2;i<=2;i++)l(ink,x0,y0+i,x,y+i);
    for(let i=-1;i<=1;i++)l(m[1-i],x0,y0+i,x,y+i);
    r(gold[2],x-2,y-1,1,3);
  }
  const vests=tint.map((_,k)=>tile(0,15,23,18,()=>armor(k)));
  const scarves=tint.map((_,k)=>[0,1,2].map(i=>tile(-11,14,26,19,()=>coat(k,i))));
  const portraits=[];
  function bust(k) {
    return portraits[k] ||= tile(-1,-1,26,26,()=>{
      const t=tint[k], m=mail[k];
      p(t[0],0,25,2,20,12,17,20,19,24,24);
      p(m[1],0,24,4,20,16,18,21,20,23,24);
      p(m[3],0,24,5,20,10,21,5,24);r(m[4],3,22,3);
      p(t[1],4,18,20,19,18,23,13,24,7,22);
      p(t[2],6,19,20,19,15,22,12,23,7,21);
      l(t[3],7,20,12,22,17,21);gem(gold,10,23);
      paste(head(k));
    });
  }
  const grip=[21,21,20,23,20,24,23,20];
  const ready=[0.67,0.50,1.04,0.53,1.15,0.45,0.66,0.74];
  const hit=[1.92,1.82,1.52,1.62,1.62,1.19,1.72,1.24];
  const poses=new Map();
  function pose(k,bob,step,swing,spell,blink,recoil,wind,fallen=false) {
    const key=fallen?'down'+k:[k,bob,step,swing,spell,+blink,recoil,wind].join(',');
    if(poses.has(key))return poses.get(key);
    const f=swing/10, c=spell/6;
    const thrust=k===2||k===4||k===7;
    const lean=Math.round((thrust?4:3)*f)-recoil;
    const lift=bob+Math.round(1.5*f-2*c);
    const x=lean,y=lift;
    const frame=tile(-20,-12,82,47,()=>{
      if(!fallen)paste(scarves[k][wind],x,y);
      boot(k,7+step,31-Math.max(0,-step-1));
      boot(k,16-step+Math.round(f*2),31-Math.max(0,step-1));
      const fx=x+grip[k]+Math.round((thrust?6:5)*f+c);
      const fy=y+23+Math.round(-3*Math.sin(f*Math.PI)-1.5*f-5*c)+Math.sign(step);
      const a=ready[k]+(hit[k]-ready[k])*f-(thrust?0:0.38)*Math.sin(Math.PI*f)
        +step*0.03+c*(k===5?0.52:0.18);
      arm(k,16+x,21+y,fx,fy);
      if(k!==2&&!fallen)paste(weapons[k],fx,fy,a);
      fist(k,fx,fy);
      paste(vests[k],x,y);
      paste(head(k,blink),x+Math.round(f)-Math.sign(recoil),y-1);
      // The lance crosses the body. The second hand stays on its shaft.
      if(k===2&&!fallen){
        paste(weapons[k],fx,fy,a);
        fist(k,fx,fy);
      }
      let hx=x+7+step+Math.round(6*f+2*c), hy=y+25-Math.round(3*c+f);
      if(k===2){hx=fx-Math.round(10*Math.sin(a));hy=fy+Math.round(10*Math.cos(a));}
      if(k===3)hx=x+6+Math.round(3*f);
      arm(k,x+7,y+22,hx,hy);
      if(!fallen&&(k===0||k===4)) {
        const angle=k===0?-1.37-0.41*f+0.045*step:-1.87+0.31*f+0.035*step;
        paste(weapons[k],hx,hy,angle);
      }
      fist(k,hx,hy);
      if(k===3)paste(buckler,hx,hy-1);
    });
    if(poses.size>=384)poses.delete(poses.keys().next().value);
    poses.set(key,frame);
    return frame;
  }
  function surface(img,flash) {
    const key=flash?'light':'normal';
    if(img[key])return img[key];
    let can;
    if(typeof document!=='undefined')can=document.createElement('canvas');
    else if(typeof OffscreenCanvas!=='undefined')can=new OffscreenCanvas(img.w,img.h);
    else return null;
    can.width=img.w;can.height=img.h;
    const ctx=can.getContext('2d');
    const pixels=ctx.createImageData(img.w,img.h);
    const data=pixels.data;
    for(let i=0;i<img.data.length;i++){
      const c=img.data[i];if(!c)continue;
      data[i*4]=flash?255:c>>16;
      data[i*4+1]=flash?226:c>>8&255;
      data[i*4+2]=flash?216:c&255;
      data[i*4+3]=255;
    }
    ctx.putImageData(pixels,0,0);
    return img[key]=can;
  }
  function blit(ctx,img,x,y,flash=false) {
    const src=surface(img,flash);
    if(src){ctx.drawImage(src,x,y);return;}
    // Headless Canvas2D consumers without a DOM.
    for(let j=0;j<img.h;j++)for(let i=0;i<img.w;i++){
      const c=img.data[j*img.w+i];if(!c)continue;
      ctx.fillStyle=flash?'#ffe2d8':'#'+c.toString(16).padStart(6,'0');
      ctx.fillRect(x+i,y+j,1,1);
    }
  }
  function portrait(ctx,kind,x,y,size) {
    const img=bust(kind&7);
    ctx.save();
    ctx.imageSmoothingEnabled=false;
    ctx.translate(x,y);ctx.scale(size/img.w,size/img.h);
    blit(ctx,img,0,0);
    ctx.restore();
  }
  const clamp=n=>Math.min(1,Math.max(0,n||0));
  function draw(ctx,kind,x,y,size,opts={}) {
    const k=kind&7, t=opts.time||0;
    const walk=clamp(opts.walk),dead=clamp(opts.dead),hurt=clamp(opts.hurt);
    const beat=t*14+k*0.61;
    const step=Math.round(3*walk*Math.sin(beat));
    const bob=walk>0.1?-Math.round(walk*Math.abs(Math.cos(beat))):
      (Math.sin(t*3.6+k*1.8)>0.41?-1:0);
    const swing=Math.round(clamp(opts.attack)*10), spell=Math.round(clamp(opts.cast)*6);
    const blink=dead>0.15||hurt>0.4||(t>0&&(t+k*0.66)%3.4>3.29);
    const wind=Math.min(2,Math.round(0.5+0.5*Math.sin(beat/2)+walk+swing*0.1));
    const dropped=dead>0.22;
    const frame=dropped?pose(k,0,0,0,0,true,0,0,true):
      pose(k,bob,step,swing,spell,blink,Math.round(hurt*2),wind);
    ctx.save();
    ctx.imageSmoothingEnabled=false;
    ctx.translate(x,y);
    ctx.scale((opts.face<0?-1:1)*size/32,size/32);
    if(dropped) {
      const u=(dead-0.22)/0.78, blade=weapons[k];
      ctx.save();
      ctx.translate(5+7*u,-13+10*u-5*Math.sin(Math.PI*u));
      ctx.rotate((ready[k]-0.34)*(1-u)+1.39*u);
      blit(ctx,blade,blade.left,blade.top);
      ctx.restore();
    }
    if(dead) {
      ctx.translate(7*dead,-11*dead);
      ctx.rotate(-dead*Math.PI/2);
    }
    const px=frame.left-12, py=frame.top-32;
    blit(ctx,frame,px,py);
    if(hurt>0.03){ctx.globalAlpha*=hurt*0.7;blit(ctx,frame,px,py,true);}
    ctx.restore();
  }
  globalThis.Heroes={draw,portrait,colors};
})();

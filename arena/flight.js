// Ground coordinates and a separate vertical arc. Only a landed drop may be picked up.
(() => {
  const start = {x:450,y:500};
  function aim(s,x,y){
    const rx=s.rx-6, ry=s.ry-6;
    const norm=Math.max(1, Math.hypot((x-450)/rx,(y-270)/ry));
    x=450+(x-450)/norm; y=270+(y-270)/norm;
    const dx=x-start.x, dy=start.y-y, d=Math.hypot(dx,dy);
    return {x,y,power:Math.min(100,Math.round(d/4.95)),angle:Math.round(Math.atan2(dy,dx)*180/Math.PI),duration:.45+.00125*d,height:73+.106*d};
  }
  function point(a,t) {
    t=Math.min(t,1);
    const k=4*a.height*t*(1-t);
    const y=start.y+(a.y-start.y)*t;
    return {x:start.x+(a.x-start.x)*t, y:y-k,ground:y};
  }
  function closest(s,p,limit){
    let nearest=null;
    for(const f of s.fighters) if(f.alive) {
      const d=Math.hypot(f.x-p.x,f.y-p.y);
      if(d<limit){limit=d;nearest=f.id}
    }
    return nearest;
  }
  function launch(s,aimed,item,cost){
    return {...aimed,age:0,item,cost,intended:closest(s,aimed,60)};
  }
  function tick(s,drop,dt){
    drop.age+=dt;
    if(drop.age<drop.duration)return null;
    if(!s.loot)s.loot={x:drop.x,y:drop.y};
    const id=closest(s,drop,36);
    if(id!==null||drop.age>drop.duration+6 || s.done){
      s.loot=null;
      return {id,stolen:id!==null&&drop.intended!==null&&drop.intended!==id};
    }
    return null;
  }
  const Flight={aim,point,launch,tick,start};
  if(typeof module!=='undefined')module.exports=Flight;
  globalThis.Flight=Flight;
})();

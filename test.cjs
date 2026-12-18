// node --test test.cjs
const test = require('node:test');
const assert = require('node:assert/strict');
global.window = global;
require('./pins.js');
require('./training.js');
require('./tower.js');

function shoot(pins, angle, count=1, dt=1/60) {
  const events=[];
  pins.onEvent=(type,d)=>events.push([type,d.peg?.id,d.mult]);
  assert(pins.shoot(angle,1,count));
  assert(!pins.shoot(angle));
  for(let t=0;t<12&&pins.balls.length;t+=dt)pins.update(dt);
  assert.equal(events.at(-1)[0],'end');
  assert.equal(pins.balls.length,0);
  return events;
}
test('aim preview is side-effect free and collisions do not depend on frame rate',()=>{
  for(let i=-15;i<=15;i++){
    const p=new Pins();
    const before=JSON.stringify(p.pegs);
    assert(p.preview(i/10,1,2).length>1);
    assert.equal(JSON.stringify(p.pegs),before);
    const events=shoot(p,i/10,2);
    assert(events.some(([key,,m])=>key==='exit'&&[1,2,5].includes(m)));
    assert.deepEqual(shoot(new Pins(),i/10,2,.139),events);
  }
});
test('new layouts preserve installed pieces and levels',()=>{
  const p=new Pins(), a=p.pegs[0], b=p.pegs[2];
  a.level=3;a.type='split';a.active=false;
  const x=a.x, y=a.y, old=b.x;
  p.reset();p.shiftBasics(()=>.9);
  assert.deepEqual([a.x,a.y,a.type,a.level,a.active],[x,y,'split',3,true]);
  assert.notEqual(old,b.x);
});
test('class mastery and multiplier affect the current trainee',()=>{
  const tr=new Training(1,{charge:0,forge:0,learn:0});
  assert.equal(tr.remaining,3);
  tr.touch({type:'fire',level:3});
  assert.equal(tr.result().kind,'fire');
  tr.touch({type:'sword',level:3});
  assert.equal(tr.result().kind,'arcane');
  tr.mult=5;tr.finishShot();
  assert.equal(tr.result().lv,2);
  tr.beginShot();tr.touch({type:'star',level:1});
  tr.finishShot();
  assert.equal(tr.xp,16);
});
test('normal death, boss kills, victory and endless continuation',()=>{
  const t=new Tower(), events=[];
  t.onEvent=(key,d)=>{ if(key==='kill'&&d.boss)events.push(d.floor) };
  const hero={hp:115,maxHp:115,atk:22,def:3,speed:2,crit:.1,lv:10};
  t.start(hero);t.update(300);
  assert.equal(t.phase,'dead');assert.equal(hero.hp,115);
  assert.deepEqual(events,[5]);
  t.start({...hero,hp:5000,maxHp:5000,atk:1500,def:400,lv:500});
  t.update(300);assert.equal(t.phase,'win');assert.equal(t.floor,100);
  t.endless=true;t.resume();t.update(300);
  assert(t.floor>100);
});

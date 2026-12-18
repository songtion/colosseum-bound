const {test}=require('node:test'), strict=require('node:assert/strict');
const F=require('./flight.js'),C=require('./combat.js');

test('세기와 방향에 따라 궤적이 달라지고 전장 바깥은 경계로 제한된다',()=>{
  const s=C.create(126,3),a=F.aim(s,280,160),b=F.aim(s,660,420);
  strict.ok(a.angle>90&&b.angle<90&&a.power>b.power);
  const m=F.point(a,.5),end=F.point(a,1);
  strict.ok(m.ground>m.y);
  strict.equal(end.x,a.x);strict.equal(end.y,a.y);
  const edge=F.aim(s,-300,100);
  strict.ok(Math.hypot((edge.x-450)/s.rx,(edge.y-270)/s.ry)<1);
});

test('조준한 검투사가 이동하면 다른 검투사가 가로챈다',()=>{
  const s=C.create(402,2),wanted=s.fighters[2],other=s.fighters[3];
  const d=F.launch(s,F.aim(s,wanted.x,wanted.y),'sword',0);
  strict.equal(d.intended,wanted.id);
  strict.equal(F.tick(s,d,.3),null);
  strict.equal(s.loot,null);
  [other.x,wanted.x]=[wanted.x,other.x];
  [other.y,wanted.y]=[wanted.y,other.y];
  const r=F.tick(s,d,1);
  strict.deepEqual(r,{id:other.id,stolen:true});
  strict.ok(C.equip(s,r.id,d.item));
  strict.equal(wanted.items.sword,0);strict.equal(other.items.sword,1);
  strict.equal(other.atk,Math.round(other.baseStats.atk*1.4));
});
test('빈 땅에 떨어진 보급품은 남아 있다가 살아 있는 선수가 줍거나 만료된다',()=>{
  const s=C.create(142,3),d=F.launch(s,F.aim(s,450,270),'armor',15);
  strict.equal(F.tick(s,d,1.5),null);
  strict.deepEqual(s.loot,{x:450,y:270});
  Object.assign(s.fighters[2],s.loot,{alive:false});
  strict.equal(F.tick(s,d,.3),null);
  Object.assign(s.fighters[4],s.loot);
  strict.equal(F.tick(s,d,.1).id,4);
  strict.equal(s.loot,null);
  const next=F.launch(s,F.aim(s,525,200),'potion',0);
  strict.equal(F.tick(s,next,8).id,null);
  strict.equal(s.loot,null);
});

// node --test arena/combat.test.cjs
'use strict';
const {test} = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const C = require('./combat.js');

function replay(seed, dt, limit) {
  const s = C.create(seed, limit);
  const events = [];
  while (!s.done && s.time < 35) events.push(...C.step(s, dt));
  assert(s.done);
  return [events, s.fighters, s.time, s.winner];
}

test('브라우저 전역과 CommonJS에서 같은 시드로 시작한다', () => {
  const browser = {};
  vm.runInNewContext(fs.readFileSync(require.resolve('./combat.js'), 'utf8'), browser);
  assert.equal(C, globalThis.ArenaCombat);
  assert.equal(JSON.stringify(browser.ArenaCombat.create(42)), JSON.stringify(C.create(42)));
  const s = C.create(42);
  assert.equal(s.limit, 1);
  for (const f of s.fighters) {
    assert.equal(s.fighters[f.id], f);
    assert.match(f.name, /^[가-힣]{2,3}$/);
    assert(f.hp === f.maxHp && f.startPower === f.power && !f.streak);
    const angle = (f.id - 2) * Math.PI / 4;
    assert(Math.abs((f.x - 450) / 391 - .95 * Math.cos(angle)) < 1e-8);
    assert(Math.abs((f.y - 270) / 191 - .95 * Math.sin(angle)) < 1e-8);
  }
});

test('120Hz, 60Hz, 결과 바로 보기에서 시점과 이벤트 순서까지 일치한다', () => {
  for (let seed = 0; seed < 9; seed++) {
    const limit = 1 + seed % 3;
    const expected = replay(seed, 1 / 60, limit);
    assert.deepEqual(replay(seed, 1 / 120, limit), expected);
    assert.deepEqual(replay(seed, 35, limit), expected);
  }
});

test('연속 경기에서 생존자의 신원과 원래 스탯, 잔여 체력만 이어진다', () => {
  let previous = [];
  let sawWound = false, sawStreak = false, changedSeat = false;
  for (let seed = 0; seed < 60; seed++) {
    const s = C.create(seed, 1 + seed % 3, previous);
    for (const key of ['kind', 'name', 'trait']) {
      assert.equal(new Set(s.fighters.map(f => f[key])).size, 8);
    }
    for (const next of s.fighters) {
      const old = previous.find(f => f.kind === next.kind);
      assert.equal(next.streak, old ? old.streak + 1 : 0);
      assert.deepEqual(next.items, {sword: 0, armor: 0, potion: 0});
      assert.equal(next.hits + next.kills + next.assists + next.parries + next.dodges, 0);
      if (!old) continue;
      for (const key of ['name', 'kind', 'job', 'trait', 'skill', 'weapon']) assert.equal(next[key], old[key]);
      for (const [key, value] of Object.entries(old.baseStats)) assert.equal(next[key], value);
      assert.equal(next.hp, Math.min(old.maxHp, old.hp + Math.round(.3 * old.maxHp)));
      assert(next.startPower <= next.power);
      sawWound ||= next.startPower < next.power;
      sawStreak ||= next.streak > 1;
      changedSeat ||= old.id !== next.id;
    }
    for (const f of s.fighters) {
      assert(C.equip(s, f.id, 'sword'));
      assert(C.equip(s, f.id, 'armor'));
    }
    C.step(s, 35);
    previous = s.fighters.filter(f => f.alive);
    assert.equal(previous.length, s.limit);
    assert(previous.every(f => f.rank === 1));
    assert.equal(s.winner, s.limit === 1 ? previous[0].id : null);
  }
  assert(sawWound && sawStreak && changedSeat);
});

test('보급품으로 접근하고, 공격력과 방어율 및 체력을 즉시 반영한다', () => {
  const s = C.create(10);
  const f = s.fighters[0];
  s.loot = {x: f.x + 66, y: f.y + 62};
  C.step(s, .48);
  assert(Math.hypot(f.x - s.loot.x, f.y - s.loot.y) <= 36);
  s.loot = null;
  const {atk, def, maxHp, power} = f;
  assert(C.equip(s, 0, 'sword'));
  assert(C.equip(s, 0, 'armor'));
  assert.equal(f.atk, Math.round(atk * 1.4));
  assert.equal(f.def, def + 35);
  assert(f.power > power);
  f.hp = 1;
  assert(C.equip(s, 0, 'potion'));
  assert.equal(f.hp, 1 + Math.round(maxHp * .45));
  C.equip(s, 0, 'potion');
  C.equip(s, 0, 'potion');
  assert.equal(f.hp, maxHp);
  assert.equal(C.equip(s, 0, 'unknown'), false);
});

test('패링은 연타를 끊으며 검사의 반격이 별도 명중으로 이어진다', () => {
  const s = C.create(251);
  const a = s.fighters.find(f => f.kind === 0);
  const b = s.fighters.find(f => f.kind === 1);
  for (const f of s.fighters) f.alive = f === a || f === b;
  s.remaining = 2;
  Object.assign(a, {x: 420, y: 270, cd: 0, skillCd: 0, parry: 0, dodge: 0});
  Object.assign(b, {x: 490, y: 270, cd: 2, parry: 100});
  const events = C.step(s, .55);
  assert.equal(a.hits, 0);
  assert.equal(b.hp, b.maxHp);
  assert.equal(b.parries, 1);
  assert.equal(b.hits, 1);
  const actions = events.filter(e => e.type !== 'trait').map(e => [e.type, e.id]);
  assert.deepEqual(actions, [['skill', a.id], ['parry', b.id], ['skill', b.id], ['hit', b.id]]);
});

test('광역기는 명중 한 번만 기록하고, 마지막 타격 중에도 생존 인원을 보존한다', () => {
  for (const limit of [1, 2, 3]) {
    const s = C.create(108, limit);
    const mage = s.fighters.find(f => f.kind === 5);
    const victims = s.fighters.filter(f => f !== mage);
    s.remaining = 4;
    Object.assign(mage, {x: 320, y: 270, atk: 1000, cd: 0, skillCd: 0});
    victims.forEach((f, i) => {
      Object.assign(f, {x: 461, y: 210 + 60 * i, hp: 1, alive: i < 3, stun: 5});
    });
    const events = C.step(s, 1);
    const hits = events.filter(e => e.type === 'hit');
    assert.equal(hits.length, 4 - limit);
    assert(hits.every(e => e.skill && e.low));
    assert.deepEqual(hits.map(e => e.proc), hits.map((_, i) => i === 0));
    assert.equal(mage.kills, 4 - limit);
    assert.equal(mage.hits, 1);
    assert(s.done && s.remaining === limit);
    assert.deepEqual(C.step(s, 5), []);
  }
});

test('피해 및 방어 이벤트, 최근 3초 내 마지막 생존자의 도움, 순위가 전투 기록과 일치한다', () => {
  const skills = new Set();
  let assists = 0, parries = 0, dodges = 0;
  for (let seed = 0; seed < 36; seed++) {
    const s = C.create(seed, 1 + seed % 3);
    const alive = new Set(s.fighters.map(f => f.id));
    const recent = [];
    const hits = Array(8).fill(0);
    while (!s.done && s.time < 35) {
      const events = C.step(s, 1 / 60);
      for (const e of events) {
        const {id, target, type} = e;
        const victoryHeal = type === 'trait' && s.fighters[id].trait === '승전보';
        assert(alive.has(id) && id !== target);
        assert.equal(alive.has(target), !victoryHeal);
        if (type === 'skill') skills.add(s.fighters[id].kind);
        if (type === 'parry') parries++;
        if (type === 'dodge') dodges++;
        if (type === 'hit') {
          assert(e.amount > 0 && e.targetHp >= 0 && e.hp > 0);
          assert.equal(e.low, e.amount + e.targetHp <= s.fighters[target].maxHp / 4);
          if (e.proc) hits[id]++;
          recent.push({id, target, tick: s.ticks});
        }
        if (type === 'kill') {
          const helper = recent.findLast(h => h.target === target && h.id !== id && alive.has(h.id) && s.ticks - h.tick <= 180);
          assert.equal(e.assist, helper?.id ?? null);
          if (helper) { assists++; assert(e.assistHp > 0); }
          assert.equal(s.fighters[target].rank, alive.size);
          alive.delete(target);
        }
      }
      if (!(s.ticks % 12)) for (const f of s.fighters) {
        if (!f.alive) continue;
        assert(Math.hypot((f.x - 450) / s.rx, (f.y - 270) / s.ry) < 1.00001);
        for (const key of ['attack', 'cast', 'walk', 'hurt']) assert(f[key] >= 0 && f[key] <= 1);
      }
    }
    assert.equal(alive.size, s.limit);
    assert.deepEqual(s.fighters.map(f => f.hits), hits);
    assert.equal(s.fighters.reduce((sum, f) => sum + f.kills, 0), 8 - s.limit);
  }
  assert.equal(skills.size, 8);
  assert(assists && parries && dodges);
});

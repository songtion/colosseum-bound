// node --test arena/ledger.test.cjs
const test = require('node:test');
const assert = require('node:assert/strict');
const Ledger = require('./ledger.js');

function bout(picks, levels = {}, limit) {
  const t = Ledger.create(picks, Object.assign(Array(12).fill(0), levels), limit);
  const fighters = Array.from({ length: 8 }, (_, id) => ({
    id, hp: 100, maxHp: 100, alive: true, rank: null, kills: 0, assists: 0
  }));
  const act = (type, id, target, extra) => Ledger.apply(t, {type, id, target, ...extra}, fighters);
  const hit = (id, target, extra) => act('hit', id, target, {amount: 1, proc: true, ...extra});
  function kill(id, target, assist = null, low = false) {
    const rank = fighters.filter(f => f.alive).length;
    Object.assign(fighters[target], {hp: 0, alive: false, rank});
    fighters[id].kills++;
    if (assist != null) fighters[assist].assists++;
    if (rank - 1 <= t.limit) {
      for (const f of fighters) if (f.alive) f.rank = 1;
    }
    return act('kill', id, target, {assist, low});
  }
  return {t, fighters, act, hit, kill, report: () => Ledger.report(t, fighters)};
}

test('기획서 예시 · 같은 검사의 두 칩이 52G와 412G를 지급한다', () => {
  for (const equipped of [false, true]) {
    const levels = equipped ? {0: 1, 1: 1, 4: 1, 5: 1, 8: 1, 10: 1} : {};
    const {t, hit, act, kill, report} = bout([2, 2], levels);
    for (let i = 0; i < 2; i++) {
      hit(2, 7);
      hit(2, 7);
      const parry = act('parry', 2, 7);
      const counter = hit(2, 7);
      if (equipped) {
        assert.equal(parry[0].amount, 6);
        assert.deepEqual(counter, [{id: 2, amount: 80, text: '명중', relics: [0, 4, 5, 8, 10]}]);
      } else assert.deepEqual([...parry, ...counter], []);
    }
    kill(2, 7); kill(2, 6); kill(2, 5);
    kill(1, 4, 2); kill(3, 2); kill(3, 0); kill(1, 3);
    const r = report();
    assert.deepEqual([r.paid, r.bonus, r.total], equipped ? [200, 212, 412] : [20, 32, 52]);
    assert.deepEqual(r.rows, [{id: 2, chips: 2, paid: r.paid, bonus: r.bonus, name: '최다 킬'}]);
    assert.equal(r.paired, false);
    assert.equal(t.best.amount, equipped ? 80 : 6);
    assert.equal(t.stats[2].hits, 6);
    assert.equal(t.stats[2].parries, 2);
  }
});

test('광역 공격은 명중 한 번, 대상마다 별도 피격·처치·도움', () => {
  const {t, act, hit, kill, fighters} = bout([0, 1], {0: 2, 3: 3, 6: 2, 7: 3});
  assert.deepEqual(act('skill', 0, 1), []);
  assert.deepEqual(act('swing', 0, 1), []);
  assert.deepEqual(hit(0, 1, {amount: 0}), []);
  assert.deepEqual(hit(0, 2, {skill: true})[0].amount, 2);
  assert.deepEqual(hit(0, 1, {skill: true, proc: false}), [
    {id: 1, amount: 3, text: '피격', relics: [3]}
  ]);
  assert.equal(t.stats[0].hits, 1);
  fighters[1].hp = 0;
  assert.deepEqual(hit(0, 1, {proc: false}), []);
  assert.equal(kill(0, 1, null, false)[0].amount, 3);
  assert.equal(kill(0, 2, null, true)[0].amount, 15);
  assert.deepEqual(kill(3, 4, 0), [{id: 0, amount: 13, text: '도움', relics: [7]}]);
  assert.equal(t.teamwork, false);
});

test('받아치기는 중첩되지 않고 유효 명중에만 소모된다. 누적 횟수는 선수별로 센다', () => {
  const {act, hit} = bout([0, 1], {4: 3, 5: 2, 10: 3});
  act('parry', 0, 7);
  act('parry', 0, 7);
  assert.deepEqual(hit(0, 7, {proc: false}), []);
  assert.deepEqual(hit(1, 7), []);
  assert.deepEqual(hit(0, 7), [{id: 0, amount: 10, text: '명중', relics: [5]}]);
  assert.deepEqual(hit(0, 7), []);
  assert.deepEqual(hit(1, 7), []);
  assert.equal(hit(0, 7)[0].amount, 48);
  assert.equal(hit(1, 7)[0].amount, 48);
});

test('각 단계에서 기본과 조건 수당을 더하고 두 배수를 적용한 뒤 추가 지급한다', () => {
  for (const n of [1, 2, 3]) {
    const levels = {0: n, 2: n, 4: n, 8: n, 9: n, 10: n};
    const {act, hit, fighters} = bout([0, 0], levels);
    fighters[0].hp = 31;
    assert.equal(act('dodge', 0, 3)[0].amount, 2 * 2 * n * (n === 3 ? 4 : 1));
    fighters[0].hp = 30;
    // A low-HP multiplier or the second chip cannot unlock the 5G threshold.
    assert.equal(hit(0, 3)[0].amount, 2 * n * (1 + n));
    hit(0, 3);
    const third = hit(0, 3)[0];
    assert.deepEqual(third.relics, [0, 4, 8, 9, 10]);
    assert.equal(third.amount, 2 * 5 * n * (1 + n) ** 3);
    assert.match(Ledger.describe(4, n), new RegExp('\\+' + (4 * n) + 'G'));
    assert.ok(Ledger.describe(8, n).includes('×' + (1 + n)));
    assert.ok(Ledger.describe(10, n).includes(n + '회'));
  }
  assert.equal(Ledger.relics.length, 12);
  Ledger.relics.forEach((r, i) => assert.equal(r.desc, Ledger.describe(i, 0)));
});

test('빗발치는 박수는 이전 두 패링의 당시 금액을 복사하고 다음 세트로 넘어간다', () => {
  const {act, fighters, t} = bout([0, 0], {1: 1, 9: 1, 11: 2});
  const parry = hp => {
    fighters[0].hp = hp;
    return act('parry', 0, 7)[0];
  };
  assert.equal(parry(100).amount, 6);
  assert.equal(parry(29).amount, 12);
  assert.deepEqual(parry(70), {id: 0, amount: 42, text: '패링', relics: [1, 11]});
  parry(60); parry(50);
  assert.equal(parry(25).amount, 36);
  assert.equal(t.stats[0].parries, 6);
});

test('한꺼번에 받은 이벤트에서도 생존 여부와 저체력 판정은 각 행동 당시를 기준으로 한다', () => {
  const {fighters, hit, act, report} = bout([0, 1], {0: 1, 3: 1, 9: 1});
  fighters.forEach(f => { f.rank = 0; });
  assert.equal(report().bonus, 0);
  fighters[0].hp = 80;
  Object.assign(fighters[1], {alive: false, hp: 0, rank: 4});
  assert.deepEqual(hit(0, 1, {hp: 30, targetHp: 48}).map(p => p.amount), [2, 1]);
  assert.deepEqual(hit(0, 1, {hp: 31, targetHp: 22}).map(p => p.amount), [1, 2]);
  assert.deepEqual(hit(0, 1, {hp: 31, targetHp: 0}).map(p => p.amount), [1]);
  const payments = act('kill', 0, 7, {hp: 29, assist: 1, assistHp: 90});
  assert.deepEqual(payments.map(p => p.amount), [6, 1]);
});

test('선취점과 각 킬 수 선착순을 구분하고 이미 탈락한 득점왕도 인정한다', () => {
  const {t, kill, report} = bout([1, 0]);
  assert.equal(report().bonus, 0);
  kill(0, 7);
  kill(1, 6);
  assert.equal(t.leader, 0);
  kill(1, 5);
  kill(0, 4);
  assert.equal(t.leader, 1);
  assert.equal(report().combo, '2번 최다 킬 · 1번 선취점');
  kill(2, 1); kill(3, 0); kill(3, 2);
  assert.equal(report().bonus, 16);
  assert.equal(t.first, 0);
  assert.equal(t.leader, 1);
  const snapshot = JSON.stringify(t);
  assert.deepEqual(report(), report());
  assert.equal(JSON.stringify(t), snapshot);
});

test('지목하지 않은 선수에게 최다 킬이 넘어가면 선취점이 남고 우승자는 별도 정산한다', () => {
  const {kill, report} = bout([0, 2]);
  kill(0, 7); kill(1, 6); kill(1, 5); kill(1, 4);
  kill(3, 0); kill(2, 3); kill(2, 1);
  assert.equal(report().combo, '1번 선취점 · 3번 최후의 생존자');
  assert.equal(report().total, 3 + 4 + 2 * 6 + 8);
});

test('합작으로 12G와 8G를 46G로 정산하고 결승 맞대결은 합작보다 우선한다', () => {
  const {hit, kill, report} = bout([0, 1], {0: 1});
  for (let i = 0; i < 9; i++) hit(0, 7);
  for (let i = 0; i < 7; i++) hit(1, 7);
  assert.deepEqual(kill(0, 7, 1).map(p => p.amount), [3, 1]);
  assert.equal(report().total, 46);
  assert.equal(report().combo, '합작');
  assert.equal(report().paired, true);
  kill(2, 1); kill(2, 0); kill(2, 3); kill(2, 4); kill(2, 5); kill(2, 6);
  assert.equal(report().total, 46);
  const second = bout([0, 1]);
  second.kill(1, 7, 0);
  for (let i = 6; i >= 2; i--) second.kill(1, i);
  second.kill(1, 0);
  // A final duel is worth even more than the winning fighter's sweep.
  assert.equal(second.report().combo, '결승 맞대결');
  assert.equal(second.report().total, 3 * 22 + 18);
});

test('생존 인원이 줄면 시상대와 결승 맞대결을 즉시 반영하고 독식도 두 칩으로 지급한다', () => {
  const pair = bout([0, 1]);
  const solo = bout([0, 0]);
  for (const b of [pair, solo]) {
    b.kill(0, 7, 1);
    for (let i = 6; i >= 3; i--) b.kill(0, i);
  }
  assert.equal(pair.report().combo, '1번 최다 킬 · 2번 시상대');
  assert.equal(pair.report().paired, false);
  pair.kill(0, 2);
  assert.equal(pair.report().combo, '결승 맞대결');
  assert.equal(pair.report().total, 3 * 19 + 18);
  solo.kill(0, 2); solo.kill(0, 1);
  assert.equal(solo.report().combo, '1번 독식');
  assert.equal(solo.report().total, 2 * (3 * 21 + 12));
});

test('2인·3인 종료 직전에 생존 수당을 주지 않고 종료 시점에 영웅과 동반 생존을 계산한다', () => {
  for (const limit of [2, 3]) {
    const pair = bout([0, 1], {0: true}, limit);
    const solo = bout([0, 0], {}, limit);
    for (let i = 0; i < 3; i++) pair.hit(1, 7);
    for (const game of [pair, solo]) {
      for (let victim = 7; victim > limit; victim--) game.kill(0, victim);
      assert.equal(game.report().rows[0].name, '최다 킬');
      assert.equal(game.report().paired, false);
    }
    assert.equal(pair.report().rows[1].name, '기본');
    pair.kill(0, limit);
    solo.kill(0, limit);
    const a = (8 - limit) * 3;
    assert.equal(solo.report().combo, '1번 영웅');
    assert.equal(solo.report().total, 2 * (3 * a + 12));
    assert.deepEqual(pair.report().rows.map(r => r.name), ['영웅', '생존']);
    assert.equal(pair.report().combo, '동반 생존');
    assert.equal(pair.report().paired, true);
    assert.equal(pair.report().total, 3 * (a + 3) + 18);
  }
});

test('2인 종료에서 3위는 생존·시상대 수당이 없고 탈락한 최다 킬은 유지된다', () => {
  const {kill, report} = bout([0, 2], {}, 2);
  kill(0, 7); kill(0, 6); kill(0, 5); kill(0, 4);
  kill(1, 0); kill(1, 2);
  assert.equal(report().combo, '1번 최다 킬 · 3번 기본');
  assert.equal(report().total, 2 * 12 + 6);
});

test('영웅과 생존의 합이 더 비싸면 동반 생존 대신 개인 족보 합계를 지급한다', () => {
  const {kill, report} = bout([0, 1], {}, 3);
  for (let victim = 7; victim >= 3; victim--) kill(0, victim);
  assert.equal(report().combo, '1번 영웅 · 2번 생존');
  assert.equal(report().total, 3 * 15 + 12 + 8);
  assert.equal(report().paired, false);
});

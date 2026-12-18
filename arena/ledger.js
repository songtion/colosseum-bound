// One ledger per bout. All relic math uses one chip until the action is paid.
(() => {
  'use strict';

  const actions = {hit: '명중', parry: '패링', dodge: '회피', hurt: '피격', kill: '처치', assist: '도움'};
  const relics = [
    ['정타', '유효 명중마다', 1],
    ['황금 방패', '패링 성공마다', 3],
    ['가벼운 발', '회피 성공마다', 2],
    ['맷집', '피격 후 생존 시', 1],
    ['삼연타', '매 3번째 명중에', 4],
    ['받아치기', '패링 후 다음 명중에', 5],
    ['막타 보너스', '체력 25% 이하인 적 처치 시', 6],
    ['공로상', '도움마다', 4],
    ['환호성', '한 행동의 수당이 5G 이상이면'],
    ['벼랑 끝', '내 체력 30% 이하일 때 수당'],
    ['앙코르', '매 3번째 명중 수당을'],
    ['빗발치는 박수', '매 3번째 패링에 앞선 두 패링 수당을']
  ].map(([name, condition, gold]) => ({name, condition, gold}));

  function describe(index, level = 1) {
    const {condition, gold} = relics[index];
    const n = Number(level) || 1;
    if (gold) return `${condition} +${gold * n}G`;
    if (index < 10) return `${condition} ×${n + 1}`;
    return `${condition} ${n}회 더 지급`;
  }
  relics.forEach((relic, i) => { relic.desc = describe(i); });

  function create(picks, relicLevels = [], limit = 1) {
    const stats = Array.from({length: 8}, () => ({
      chips: 0, paid: 0, hits: 0, parries: 0, kills: 0, assists: 0,
      counter: false, parrySum: 0
    }));
    for (const id of picks) stats[id].chips++;
    return {
      ids: [...new Set(picks)], limit, stats, levels: relics.map((_, i) => Number(relicLevels[i]) || 0),
      first: null, leader: null, teamwork: false, best: null
    };
  }

  function apply(t, event, fighters) {
    const {type, id, target, assist} = event;
    const {stats, levels} = t;
    const actor = stats[id];
    const payments = [];

    // One simulation step may emit a whole sequence. Use the HP at each action.
    function pay(who, action, base, bonuses, hp = event.hp) {
      const s = stats[who];
      if (!s.chips) return;
      let amount = base;
      const active = [];
      for (const i of bonuses) {
        if (levels[i]) {
          amount += relics[i].gold * levels[i];
          active.push(i);
        }
      }
      if (amount >= 5 && levels[8]) {
        amount *= 1 + levels[8];
        active.push(8);
      }
      const f = fighters[who];
      if (amount && levels[9] && (hp ?? f.hp) <= f.maxHp * 0.3) {
        amount *= 1 + levels[9];
        active.push(9);
      }
      if (action === 'hit' && s.hits % 3 === 0 && levels[10] && amount) {
        amount *= 1 + levels[10];
        active.push(10);
      }
      // Copy the original amounts even if HP or multipliers have changed.
      if (action === 'parry' && levels[11]) {
        if (s.parries % 3) s.parrySum += amount;
        else if (s.parrySum) {
          amount += s.parrySum * levels[11];
          s.parrySum = 0;
          active.push(11);
        }
      }
      if (!amount) return;
      amount *= s.chips;
      s.paid += amount;
      const trigger = {id: who, amount, text: actions[action], relics: active};
      payments.push(trigger);
      if (!t.best || t.best.amount < amount) t.best = trigger;
    }

    switch (type) {
      case 'hit': {
        if (event.amount <= 0) break;
        if (event.proc !== false) {
          actor.hits++;
          const bonuses = [0];
          if (actor.hits % 3 === 0) bonuses.push(4);
          if (actor.counter) bonuses.push(5);
          actor.counter = false;
          pay(id, type, 0, bonuses);
        }
        // Each victim of an area attack still takes damage independently.
        const victim = fighters[target];
        const remainingHp = event.targetHp ?? (victim.alive ? victim.hp : 0);
        if (remainingHp > 0) pay(target, 'hurt', 0, [3], remainingHp);
        break;
      }
      case 'parry':
        actor.parries++;
        actor.counter = !!levels[5];
        pay(id, type, 0, [1]);
        break;
      case 'dodge':
        pay(id, type, 0, [2]);
        break;
      case 'kill':
        // Keep the first to reach a tied score, including unselected fighters.
        actor.kills++;
        if (t.first === null) t.first = id;
        if (t.leader === null || actor.kills > stats[t.leader].kills) t.leader = id;
        pay(id, type, 3, event.low ? [6] : []);
        if (assist != null && assist !== id) {
          stats[assist].assists++;
          if (actor.chips && stats[assist].chips) t.teamwork = true;
          pay(assist, 'assist', 1, [7], event.assistHp ?? fighters[assist].hp);
        }
        break;
    }
    return payments;
  }

  function report(t, fighters) {
    const remaining = fighters.filter(f => f.alive).length;
    const group = t.limit > 1;
    const survived = id => remaining <= t.limit && fighters[id].alive;
    const rank = id => fighters[id].rank || (fighters[id].alive ? remaining : Infinity);
    const rows = t.ids.map(id => {
      const {chips, paid} = t.stats[id];
      const won = group ? survived(id) : rank(id) === 1;
      const top = t.leader === id;
      // Each successive qualifying hand always beats the one below it.
      let name = '기본', bonus = 0;
      if (won && top) { name = group ? '영웅' : '독식'; bonus = 2 * paid + 12 * chips; }
      else if (won) { name = group ? '생존' : '최후의 생존자'; bonus = paid + 8 * chips; }
      else if (top) { name = '최다 킬'; bonus = paid + 6 * chips; }
      else if (t.first === id) { name = '선취점'; bonus = 4 * chips; }
      else if (!group && rank(id) <= 3) { name = '시상대'; bonus = 3 * chips; }
      return {id, chips, paid, bonus, name};
    });
    const paid = rows.reduce((sum, r) => sum + r.paid, 0);
    let bonus = rows.reduce((sum, r) => sum + r.bonus, 0);
    let combo = rows.map(r => `${r.id + 1}번 ${r.name}`).join(' · ');
    let paired = false;
    if (rows.length === 2) {
      const finalists = rows.every(r => group ? survived(r.id) : rank(r.id) <= 2);
      const pairBonus = finalists ? 2 * paid + 18 : t.teamwork ? paid + 6 : 0;
      if (pairBonus > bonus) {
        bonus = pairBonus;
        combo = finalists ? (group ? '동반 생존' : '결승 맞대결') : '합작';
        paired = true;
      }
    }
    return {paid, bonus, total: paid + bonus, combo, rows, paired};
  }

  const Ledger = {relics, describe, create, apply, report};
  if (typeof module !== 'undefined' && module.exports) module.exports = Ledger;
  globalThis.Ledger = Ledger;
})();

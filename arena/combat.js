// The simulation owns no real-time clock. Replay the same seed and inputs at any display rate.
(() => {
  'use strict';
  const DT = 1 / 60;
  const CX = 450, CY = 270;
  const jobs = [
    // name, weapon, skill, description, HP, attack, defense %, attacks/s, move, reach, crit %, parry %, evade %, windup, skill cooldown
    ['쌍검사', '쌍검', '난무', '세 번 연속 벤다. 패링당하면 연타가 끊긴다.', 164, 8, 6, 1.56, 148, 86, 13, 9, 10, .23, 5.2],
    ['검사', '장검', '반격', '정면 근접 공격을 패링하면 즉시 반격한다.', 146, 11, 9, .92, 127, 88, 11, 31, 5, .31, 1.3],
    ['창병', '장창', '관통창', '창끝까지 일직선으로 꿰뚫는다. 적이 붙으면 찌르기가 느려진다.', 140, 9, 6, 1.13, 123, 117, 10, 10, 6, .27, 5.7],
    ['중갑병', '방패·망치', '방패 돌진', '먼 거리에서 돌진해 크게 밀쳐낸다.', 174, 14, 17, .73, 99, 82, 7, 13, 3, .44, 6.5],
    ['암살자', '역수 단도', '그림자 칼', '근처의 약한 적을 추적해 등 뒤를 찌른다.', 165, 11, 5, 1.08, 165, 80, 21, 11, 14, .25, 5.1],
    ['마법사', '보석 지팡이', '별똥별', '뭉친 적들에게 광역 마법을 쓴다. 피격 시 시전이 끊기기도 한다.', 115, 10, 3, .8, 101, 178, 9, 0, 8, .43, 4.4],
    ['광전사', '양날도끼', '회전 베기', '주위를 휩쓴다. 체력이 줄수록 공격이 빨라진다.', 164, 13, 5, .79, 126, 90, 13, 4, 4, .39, 5.5],
    ['도적', '단도', '연막탄', '공격 후 옆으로 빠진다. 느린 강공격을 더 잘 피한다.', 144, 9, 4, 1.17, 158, 76, 15, 8, 23, .24, 5],
  ];
  const names = [
    '로건', '카이', '벨라', '니아', '루카', '나린', '진우', '케인',
    '시온', '리나', '타샤', '제드', '미르', '에단', '아린', '페이',
    '테오', '칼리', '레온', '세나', '이안', '라비', '단테', '리오',
  ];
  const traits = [
    ['검술가', '정면 패링 확률 +14%'],
    ['곡예사', '기본 회피 확률 +10%'],
    ['첫 일격', '첫 명중의 피해가 두 배'],
    ['응급처치', '체력 40% 이하가 되면 한 번 15% 회복'],
    ['승전보', '처치할 때마다 최대 체력의 15% 회복'],
    ['철벽', '첫 피격의 피해 90% 감소'],
    ['추격자', '체력 35% 이하인 적에게 피해 +40%'],
    ['집중', '첫 스킬 공격은 반드시 치명타'],
  ];
  const clamp = (v, min, max) => Math.min(max, Math.max(min, v));
  const dist = (a, b) => Math.hypot(b.x - a.x, b.y - a.y);
  function random(s) {
    // Mulberry32, including a valid stream for seed zero.
    let t = s.rng = (s.rng + 0x6d2b79f5) | 0;
    t = Math.imul(t ^ t >>> 15, t | 1);
    t ^= t + Math.imul(t ^ t >>> 7, t | 61);
    return ((t ^ t >>> 14) >>> 0) / 4294967296;
  }
  function shuffle(s, values) {
    for (let i = values.length - 1; i > 0; i--) {
      const j = Math.floor(random(s) * (i + 1));
      [values[i], values[j]] = [values[j], values[i]];
    }
    return values;
  }
  function power(f, health = f.maxHp) {
    // Approximate rating for comparing base stats. Only a fraction of incoming blows can be parried.
    const dps = f.atk * f.speed * (1 + f.crit / 200);
    const ehp = health / ((1 - f.def / 100) * (1 - f.dodge / 100) * (1 - .006 * f.parry));
    const reach = 1 + Math.max(0, f.range - 88) * .004;
    return Math.round(2 * reach * Math.sqrt(dps * ehp));
  }
  function create(seed, limit = 1, returning = []) {
    if (![1, 2, 3].includes(limit)) throw new RangeError('생존 인원은 1~3명이어야 합니다.');
    const s = {
      rng: seed | 0, limit, fighters: [], time: 0, ticks: 0, hitId: 0, remainder: 0, done: false, winner: null,
      rx: 391, ry: 191, remaining: 8, pace: 1, loot: null, order: Array.from(jobs.keys()),
    };
    const veterans = new Map(returning.filter(f => f.alive).map(f => [f.kind, f]));
    const classes = shuffle(s, s.order.slice());
    const fresh = classes.filter(k => !veterans.has(k));
    const perks = shuffle(s, s.order.filter(p => !returning.some(f => f.alive && f.perk === p)));
    const labels = shuffle(s, names.filter(name => !returning.some(f => f.alive && f.name === name)));
    // An extra parry roll belongs to a melee weapon.
    const mage = fresh.indexOf(5);
    if (perks[mage] === 0) {
      const other = (mage + 1) % fresh.length;
      [perks[mage], perks[other]] = [perks[other], perks[mage]];
    }
    const varied = n => Math.round(n * (.91 + random(s) * .18));
    for (let id = 0; id < 8; id++) {
      const kind = classes[id], prior = veterans.get(kind), index = fresh.indexOf(kind);
      const perk = prior ? prior.perk : perks[index];
      const [job, weapon, skill, skillDesc, hp, atk, def, speed, move, range, crit, parry, dodge, windup, skillMaxCd] = jobs[kind];
      const angle = (id - 2) * Math.PI / 4;
      const x = CX + .95 * s.rx * Math.cos(angle), y = CY + .95 * s.ry * Math.sin(angle);
      const maxHp = varied(hp * 1.23);
      const f = {
        id, kind, name: prior ? prior.name : labels[index], job, weapon, skill, skillDesc,
        streak: prior ? prior.streak + 1 : 0,
        trait: traits[perk][0], traitDesc: traits[perk][1], perk, perkUsed: false,
        hp: maxHp, maxHp, atk: varied(atk), def: varied(def), speed: varied(speed * 100) / 100,
        move: varied(move), range, crit: varied(crit), parry: varied(parry) + (perk === 0 ? 14 : 0),
        dodge: varied(dodge) + (perk === 1 ? 10 : 0), windup, skillMaxCd,
        items: {sword: 0, armor: 0, potion: 0},
        skillCd: kind === 1 ? 0 : 1.5 + 2.7 * random(s), cd: .1 + .33 * random(s), maxCd: 1,
        x, y, face: x > CX ? -1 : 1, walk: 0, attack: 0, cast: 0, hurt: 0, castingSkill: false,
        alive: true, rank: 0, kills: 0, assists: 0, hits: 0, parries: 0, dodges: 0,
        target: null, plan: null, think: 0, stun: 0, strafe: random(s) < .5 ? -1 : 1,
        vx: 0, vy: 0, pushX: 0, pushY: 0, received: Array(8).fill(-Infinity), hitOrder: Array(8).fill(0),
      };
      if (prior) {
        Object.assign(f, prior.baseStats);
        f.hp = prior.hp;
        heal(f, .3);
      }
      f.maxCd = 1 / f.speed;
      f.power = power(f);
      f.startPower = power(f, f.hp);
      // Never inherit temporary supplies or transient match records.
      f.baseStats = Object.freeze({
        maxHp: f.maxHp, atk: f.atk, def: f.def, speed: f.speed, move: f.move,
        range: f.range, crit: f.crit, parry: f.parry, dodge: f.dodge, power: f.power,
      });
      s.fighters.push(f);
    }
    return s;
  }
  function heal(f, fraction) {
    f.hp = Math.min(f.maxHp, f.hp + Math.round(f.maxHp * fraction));
  }
  function equip(s, id, item) {
    const f = s.fighters[id];
    if (!f || !f.alive || s.done) return false;
    if (item === 'sword') f.atk = Math.round(f.atk * 1.4);
    else if (item === 'armor') f.def = Math.min(95, f.def + 35);
    else if (item === 'potion') heal(f, .45);
    else return false;
    f.items[item]++;
    f.power = power(f);
    return true;
  }

  function choose(s, f) {
    let best = Infinity;
    let chosen = null;
    for (const g of s.fighters) {
      if (!g.alive || f === g) continue;
      const d = dist(f, g);
      let cost = d * (.8 + random(s) * .4);
      if (f.kind === 4 && d < 215) cost = d * .55 + 148 * g.hp / g.maxHp;
      if (f.kind === 5 && d < f.range && f.skillCd < 1) {
        for (const other of s.fighters) {
          if (other.alive && other !== g && other !== f && dist(other, g) < 100) cost -= 75;
        }
      }
      if (s.time - f.received[g.id] < .9) cost -= 12;
      if (g.id === f.target) cost -= 13;
      if (cost < best) { best = cost; chosen = g; }
    }
    f.think = .27 + random(s) * .35;
    if (random(s) < .25) f.strafe *= -1;
    f.target = chosen.id;
    return chosen;
  }
  function constrain(s, f) {
    const x = f.x - CX, y = f.y - CY;
    const d = (x / s.rx) ** 2 + (y / s.ry) ** 2;
    if (d > 1) {
      const scale = 1 / Math.sqrt(d);
      f.x = CX + x * scale;
      f.y = CY + y * scale;
    }
  }
  function move(s, f) {
    f.think -= DT;
    let g = s.fighters[f.target];
    if (!g?.alive || (!f.plan && f.think <= 0)) g = choose(s, f);
    const dx = g.x - f.x, dy = g.y - f.y, d = Math.hypot(dx, dy) || 1;
    if (Math.abs(dx) > 4) f.face = dx > 0 ? 1 : -1;
    // Circle an opponent during recovery. Reach weapons try to re-open a gap.
    const preferred = f.range * (f.kind === 5 ? .68 : .84);
    let along = clamp((d - preferred) / 35, -.65, 1);
    let side = f.strafe * (d > f.range + 34 ? .14 : .52);
    if (f.plan) {
      along = f.kind === 5 ? 0 : clamp(along, 0, .46);
      side = 0;
    }
    const speed = f.stun > 0 ? 0 : f.move * Math.min(1.45, s.pace);
    let vx = (dx * along - dy * side) * speed / d;
    let vy = (dy * along + dx * side) * speed / d;
    f.seeking = false;
    if (s.loot && !f.plan && speed && dist(f, s.loot) <= 155) {
      const focus = 1.42 * speed / Math.max(15, dist(f, s.loot));
      vx = (s.loot.x - f.x) * focus;
      vy = (s.loot.y - f.y) * focus;
      if (Math.abs(vx) > 1) f.face = vx > 0 ? 1 : -1;
      f.seeking = true;
    }
    f.vx += (vx - f.vx) * .25;
    f.vy += (vy - f.vy) * .25;
    if (f.plan?.skill && (f.kind === 3 || f.kind === 1) && f.plan.left <= .17 && d > 62) {
      // Commit the final part of the shield rush and riposte to a fast approach.
      const stride = Math.min(1100, (d - 62) / Math.max(DT, f.plan.left)) / d;
      f.vx = dx * stride;
      f.vy = dy * stride;
    }
    f.x += (f.vx + f.pushX) * DT;
    f.y += (f.vy + f.pushY) * DT;
    f.pushX *= .82;
    f.pushY *= .82;
    f.walk = clamp(Math.hypot(f.vx, f.vy) / f.move, 0, 1);
    constrain(s, f);
  }
  function separate(s) {
    for (const a of s.fighters) {
      if (!a.alive) continue;
      for (let i = a.id + 1; i < 8; i++) {
        const b = s.fighters[i];
        if (!b.alive) continue;
        const dx = b.x - a.x, dy = b.y - a.y;
        const r2 = (dx / 62) ** 2 + (dy / 51) ** 2;
        if (r2 >= 1) continue;
        const shift = (1 / Math.sqrt(r2 || 1) - 1) * .5;
        const x = r2 ? dx * shift : 31, y = dy * shift;
        a.x -= x; a.y -= y; b.x += x; b.y += y;
      }
    }
    for (const f of s.fighters) if (f.alive) constrain(s, f);
  }

  function cancel(f) {
    f.plan = null;
    f.cast = 0;
    f.castingSkill = false;
  }
  function begin(s, f, g, skill, events, combo = 0) {
    const windup = skill ? [.2, .15, .42, .46, .28, .59, .48, .24][f.kind] : f.windup;
    const delay = (combo ? .16 : windup) / s.pace;
    f.target = g.id;
    f.plan = { target: g.id, left: delay, delay, skill, combo };
    f.cast = .01;
    f.castingSkill = skill;
    if (combo) return;
    let interval = 1 / f.speed;
    if (f.kind === 2 && dist(f, g) < 83) interval *= 1.3;
    if (f.kind === 6) interval /= 1 + .65 * (1 - f.hp / f.maxHp);
    f.maxCd = interval * (.92 + .16 * random(s)) / s.pace;
    f.cd = f.maxCd;
    if (skill) f.skillCd = f.skillMaxCd;
    events.push({ type: skill ? 'skill' : 'swing', id: f.id, target: g.id, delay });
  }
  function trait(f, other, events) {
    f.perkUsed = true;
    events.push({type: 'trait', id: f.id, target: other.id});
  }
  function eliminate(s, f, g, low, events) {
    g.alive = false;
    g.rank = s.remaining--;
    g.walk = 0;
    cancel(g);
    f.kills++;
    let assist = null, latest = 0;
    for (const other of s.fighters) {
      const time = g.received[other.id];
      if (other.alive && other !== f && g.hitOrder[other.id] > latest && s.time - time <= 3 + 1e-8) {
        latest = g.hitOrder[other.id];
        assist = other.id;
      }
    }
    if (assist !== null) s.fighters[assist].assists++;
    events.push({type: 'kill', id: f.id, target: g.id, assist, low, hp: f.hp, assistHp: s.fighters[assist]?.hp});
    if (f.perk === 4 && f.hp < f.maxHp) {
      heal(f, .15);
      trait(f, g, events);
    }
    if (s.remaining === s.limit) {
      s.winner = s.limit === 1 ? f.id : null;
      s.done = true;
      for (const survivor of s.fighters) {
        if (!survivor.alive) continue;
        survivor.rank = 1;
        survivor.walk = 0;
        cancel(survivor);
      }
    }
  }
  function defend(s, f, g, skill, dx, dy, events) {
    if (s.time >= 32 || g.stun > 0) return false;
    const heavy = f.windup >= .38 || (skill && f.kind !== 0);
    const backstab = skill && f.kind === 4;
    const frontal = dx * g.face < 0 || Math.abs(dx) < 15;
    if (f.kind !== 5 && !backstab && frontal && random(s) * 100 < g.parry) {
      g.parries++;
      events.push({type: 'parry', id: g.id, target: f.id, hp: g.hp});
      if (g.perk === 0 && !g.perkUsed) trait(g, f, events);
      f.stun = Math.max(f.stun, f.kind === 0 ? .58 : .23);
      f.pushX = -dx * 2.6;
      f.pushY = -dy * 2.6;
      if (g.kind === 1 && g.skillCd <= 0) begin(s, g, f, true, events);
      return true;
    }
    const dodge = g.dodge + (heavy && g.kind === 7 ? 23 : 0);
    if (random(s) * 100 >= dodge) return false;
    g.dodges++;
    events.push({type: 'dodge', id: g.id, target: f.id, hp: g.hp});
    if (g.perk === 1 && !g.perkUsed) trait(g, f, events);
    g.strafe *= -1;
    g.pushX = -dy * g.strafe * 5;
    g.pushY = dx * g.strafe * 5;
    return true;
  }
  function strike(s, f, g, skill, proc, events) {
    const dx = g.x - f.x, dy = g.y - f.y;
    if (defend(s, f, g, skill, dx, dy, events)) return false;
    const low = g.hp <= g.maxHp * .25;
    let crit = random(s) * 100 < f.crit;
    let scale = skill ? [.84, 1.35, 1.5, 1.6, 1.8, 1.24, 1.38, 1.47][f.kind] : 1;
    if (!f.perkUsed && (f.perk === 2 || (skill && f.perk === 7))) {
      if (f.perk === 2) scale *= 2;
      else crit = true;
      trait(f, g, events);
    }
    if (f.perk === 6 && g.hp <= g.maxHp * .35) {
      scale *= 1.4;
      if (!f.perkUsed) trait(f, g, events);
    }
    if (g.perk === 5 && !g.perkUsed) {
      scale *= .1;
      trait(g, f, events);
    }
    const pressure = 1 + .1 * Math.max(0, s.time - 24) ** 1.35;
    const damage = f.atk * (1 - g.def / 100) * (.88 + random(s) * .24) * scale * (crit ? 1.5 : 1) * pressure;
    const amount = s.time >= 33.5 ? g.hp : Math.min(g.hp, Math.max(1, Math.round(damage)));
    g.hp -= amount;
    g.hurt = 1;
    g.received[f.id] = s.time;
    g.hitOrder[f.id] = ++s.hitId;
    if (proc) f.hits++;
    events.push({type: 'hit', id: f.id, target: g.id, amount, crit, skill, proc, low, hp: f.hp, targetHp: g.hp});
    const push = (skill && f.kind === 3 ? 790 : crit ? 270 : 125) / (Math.hypot(dx, dy) || 1);
    g.pushX = dx * push;
    g.pushY = dy * push;
    if (!g.hp) eliminate(s, f, g, low, events);
    else {
      if (g.perk === 3 && !g.perkUsed && g.hp <= g.maxHp * .4) {
        heal(g, .15);
        trait(g, f, events);
      }
      if (g.kind === 5 && g.plan && random(s) < .21) cancel(g);
    }
    return true;
  }
  function resolve(s, f, g, plan, events) {
    const skill = plan.skill, k = f.kind;
    cancel(f);
    f.attack = 1;
    const dx = g.x - f.x, dy = g.y - f.y, d = Math.hypot(dx, dy) || 1;
    const ux = dx / d, uy = dy / d;
    // The impact starts a short lunge. Backstabs actually swap the side of attack.
    if (skill && (k === 3 || k === 4 || k === 1)) {
      const after = k === 4 ? 62 : -62;
      f.x = g.x + after * ux;
      f.y = g.y + after * uy;
      f.face = f.x > g.x ? -1 : 1;
      constrain(s, f);
    } else if (k !== 5) {
      f.pushX = 156 * ux;
      f.pushY = 156 * uy;
    }
    const multi = skill && (k === 2 || k === 5 || k === 6);
    let proc = true;
    if (s.time >= 32 || dist(f, g) <= f.range + 51) proc = !strike(s, f, g, skill, true, events);
    if (multi) {
      for (const other of s.fighters) {
        if (s.done) break;
        if (!other.alive || other === f || other === g) continue;
        const x = other.x - f.x, y = other.y - f.y;
        const inside = k === 2 ? x * ux + y * uy > 0 && x * ux + y * uy <= 202 && Math.abs(x * uy - y * ux) < 40
          : k === 5 ? dist(g, other) <= 110 : dist(f, other) <= 119;
        if (inside && strike(s, f, other, skill, proc, events)) proc = false;
      }
    }
    if (s.done || !skill || f.stun > 0) return;
    if (k === 0 && g.alive && plan.combo < 2) begin(s, f, g, true, events, plan.combo + 1);
    if (k === 7) {
      f.pushX = -uy * 580 * f.strafe;
      f.pushY = ux * 580 * f.strafe;
    }
  }
  function act(s, f, events) {
    if (f.stun > 0) return;
    if (f.plan) {
      const p = f.plan, g = s.fighters[p.target];
      if (!g.alive) { cancel(f); f.cd = Math.min(f.cd, .15); return; }
      p.left -= DT;
      f.cast = Math.min(1, 1 - p.left / p.delay);
      if (p.left <= 1e-8) resolve(s, f, g, p, events);
      return;
    }
    if (f.cd > 0 || (f.seeking && s.time < 32)) return;
    const g = s.fighters[f.target];
    if (!g?.alive) return;
    const skill = f.kind !== 1 && f.skillCd <= 0;
    const range = skill && (f.kind === 3 || f.kind === 4) ? 192 : f.range;
    if (dist(f, g) <= range || s.time >= 32) begin(s, f, g, skill, events);
  }
  function tick(s, events) {
    s.time = ++s.ticks * DT;
    // Bring opponents together as the arena empties. In overtime every hit lands.
    const collapse = clamp((s.time - 10) / 21, 0, 1);
    s.rx = 391 - collapse * 303;
    s.ry = 191 - collapse * 130;
    s.pace = 1 + .14 * Math.max(0, s.time - 24);
    for (const f of s.fighters) {
      f.attack = Math.max(0, f.attack - 4.2 * DT);
      f.hurt = Math.max(0, f.hurt - 4.5 * DT);
      if (!f.alive) continue;
      f.cd = Math.max(0, f.cd - DT);
      f.skillCd = Math.max(0, f.skillCd - DT);
      f.stun = Math.max(0, f.stun - DT);
      move(s, f);
    }
    separate(s);
    // Simultaneous releases use seeded initiative, independent of seat number.
    shuffle(s, s.order);
    for (const id of s.order) {
      const f = s.fighters[id];
      if (f.alive) act(s, f, events);
      if (s.done) break;
    }
  }
  function step(s, dt) {
    const events = [];
    if (s.done || !Number.isFinite(dt) || dt <= 0) return events;
    s.remainder += dt;
    while (!s.done && s.remainder >= DT - 1e-10) {
      s.remainder -= DT;
      tick(s, events);
    }
    return events;
  }

  const api = { create, step, equip };
  globalThis.ArenaCombat = api;
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
})();

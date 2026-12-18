// Fixed-step pachinko simulation. Board coordinates are in logical pixels.
(() => {
  'use strict';
  const STEP = 1 / 180;
  const GRAVITY = 860;
  const EXIT = 533;
  const LEFT = 10, WIDTH = 740, BIN = 148;
  const MULT = [1, 2, 5, 2, 1];
  const clamp = (n, min, max) => Math.max(min, Math.min(max, n));

  // The staggered grid curves around the launcher and opens out near the bins.
  // A slot has room for a large piece even if it starts as an ordinary peg.
  function layout() {
    const pegs = [];
    const symbols = {
      '.': 'basic', S: 'sword', F: 'fire', G: 'guard',
      X: 'split', R: 'refresh', '*': 'star'
    };
    function row(pattern, heights) {
      const start = 380 - 37 * (pattern.length - 1);
      for (let i = 0; i < pattern.length; i++) {
        pegs.push({
          x: start + 74 * i,
          y: heights[Math.min(i, pattern.length - 1 - i)],
          id: pegs.length,
          type: symbols[pattern[i]],
          get r() { return this.type === 'basic' ? 8 : 16; },
          level: 1, active: true, hits: 0
        });
      }
    }
    row('.S.....G.',  [130, 124, 132, 147, 157]);
    row('...F..F...', [192, 182, 181, 190, 202]);
    row('G...X...S',  [241, 248, 246, 247, 263]);
    row('..*....*..', [306, 306, 300, 296, 310]);
    row('F..G..F.S',  [360, 356, 361, 362, 359]);
    row('..S....G..', [415, 413, 420, 426, 413]);
    row('....R....',  [471, 468, 470, 471, 466]);
    return pegs;
  }

  function ballAt(x, y, angle, speed) {
    return {
      x, y, r: 9, vx: Math.sin(angle) * speed, vy: Math.cos(angle) * speed,
      trail: [], ticks: 0, lastPeg: -1, lastHit: -100
    };
  }
  function launch(angle, power) {
    return ballAt(380, 77, clamp(angle, -1.5, 1.5), 465 * clamp(power, 0.25, 2.2));
  }

  // Resolve overlap along the contact normal before reflecting. An exact head-on
  // collision needs a small, repeatable side impulse to avoid a vertical loop.
  function bounce(b, dx, dy, distance, restitution, side) {
    const len = Math.hypot(dx, dy);
    const nx = len ? dx / len : 0, ny = len ? dy / len : -1;
    b.x += (distance - len) * nx;
    b.y += (distance - len) * ny;
    const vn = b.vx * nx + b.vy * ny;
    if (vn >= 0) return false;
    b.vx -= (1 + restitution) * vn * nx;
    b.vy -= (1 + restitution) * vn * ny;
    if (ny < -0.94 && Math.abs(b.vx) < 38) {
      b.vx = 49 * (Math.sign(b.vx) || side);
    }
    return true;
  }

  // Each divider is a slim post with a short pitched top. Even a ball aimed
  // directly at the tip is directed into one of the adjoining bins.
  function divider(b) {
    if (b.y < 494 - b.r) return false;
    const i = Math.round((b.x - LEFT) / BIN);
    if (i <= 0 || i >= 5) return false;
    const dx = b.x - (LEFT + BIN * i);
    if (Math.abs(dx) > b.r + 4) return false;
    const side = Math.sign(dx) || (i < 3 ? -1 : 1);
    if (b.y >= 510) {
      b.x += side * (4 + b.r - Math.abs(dx));
      if (b.vx * side >= 0) return false;
      b.vx *= -0.42;
      return true;
    }
    const dy = b.y - 494;
    const t = clamp((4 * Math.abs(dx) + 16 * dy) / 272, 0, 1);
    const x = dx - 4 * t * side, y = dy - 16 * t;
    if (x * x + y * y > b.r * b.r) return false;
    return bounce(b, x, y, b.r, 0.3, side);
  }

  function split(b, count, balls) {
    const angle = Math.atan2(b.vx, b.vy);
    const speed = Math.max(310, Math.hypot(b.vx, b.vy));
    for (let i = 0; i < count; i++) {
      const sign = i % 2 ? -1 : 1;
      const extra = ballAt(b.x, b.y, angle + sign * (0.68 + 0.45 * (i >> 1)), speed);
      extra.lastPeg = b.lastPeg;
      extra.lastHit = extra.ticks = b.ticks;
      balls.push(extra);
    }
  }

  // Preview and gameplay use identical contacts. Preview has a private copy of
  // pin state, and no side effects on the board, player, or sound.
  function trigger(b, p, pegs, game) {
    if (!p.active || (p.id === b.lastPeg && b.ticks - b.lastHit < 17)) return;
    b.lastPeg = p.id;
    b.lastHit = b.ticks;
    p.hits++;
    switch (p.type) {
      case 'basic':
      case 'crown':
        p.active = false;
        break;
      case 'split':
        p.active = false;
        if (game) split(b, clamp(p.level, 1, 4), game.balls);
        break;
      case 'refresh':
        p.active = false;
        for (const other of pegs) if (other.type === 'basic') other.active = true;
        break;
      default:
        if (p.hits >= 3) p.active = false;
    }
    if (game) game.onEvent('peg', {peg: p, x: b.x, y: b.y});
  }

  function step(b, pegs, game) {
    b.ticks++;
    b.x += b.vx * STEP;
    b.y += (b.vy + GRAVITY * STEP / 2) * STEP;
    b.vy += GRAVITY * STEP;
    let hit = false;
    if (b.x < LEFT + b.r || b.x > LEFT + WIDTH - b.r) {
      b.x = clamp(b.x, LEFT + b.r, LEFT + WIDTH - b.r);
      b.vx *= -0.86;
      hit = true;
    }
    if (b.y < b.r) {
      b.y = b.r;
      b.vy *= -0.52;
      hit = true;
    }
    if (divider(b)) hit = true;
    // A ball trapped between installed pieces eventually falls through to its bin.
    if (b.ticks > 6 / STEP) return hit;
    for (const p of pegs) {
      const dy = b.y - p.y;
      if (Math.abs(dy) > 25 || (!p.active && p.type === 'basic')) continue;
      const dx = b.x - p.x;
      const r = b.r + p.r;
      if (dx * dx + dy * dy >= r * r) continue;
      // Late bounces lose more energy so long combos settle without a hard cut.
      const restitution = 0.78 - 0.28 * clamp((b.ticks * STEP - 2.8) / 1.75, 0, 1);
      if (!bounce(b, dx, dy, r, restitution, p.id % 2 ? 1 : -1)) continue;
      hit = true;
      trigger(b, p, pegs, game);
    }
    return hit;
  }

  class Pins {
    constructor() {
      this.pegs = layout();
      this.balls = [];
      this.onEvent = () => {};
      this.reset();
    }
    reset() {
      this.balls.length = 0;
      this._remainder = 0;
      this._time = 0;
      for (const p of this.pegs) {
        p.active = true;
        p.hits = 0;
      }
    }
    // Change the approach to special pins between heroes, never during an aim.
    // A placed piece keeps its exact position, even after a swap or upgrade.
    shiftBasics(random = Math.random) {
      const anchors = layout();
      for (const p of this.pegs) {
        if (p.type !== 'basic') continue;
        const a = anchors[p.id];
        p.x = a.x + Math.round((random() - .5) * 18);
        p.y = a.y + Math.round((random() - .5) * 8);
      }
    }
    preview(angle, power = 1, bounces = 0) {
      const b = launch(angle, power);
      const pegs = this.pegs.map(p => ({
        id: p.id, type: p.type, x: p.x, y: p.y, r: p.r, active: p.active, hits: p.hits
      }));
      const result = [{x: b.x, y: b.y}];
      for (let n = 0; n < 8 / STEP; n++) {
        const hit = step(b, pegs, null);
        result.push({x: b.x, y: Math.min(b.y, EXIT)});
        if (b.y >= EXIT || (hit && bounces-- <= 0)) break;
      }
      return result;
    }
    shoot(angle, power = 1, count = 1) {
      if (this.balls.length || !Number.isFinite(angle) || !Number.isFinite(power)) return false;
      this._remainder = 0;
      this._time = 0;
      angle = clamp(angle, -1.5, 1.5);
      this.balls.push(launch(angle, power));
      const n = clamp(Math.floor(count), 1, 32);
      const spacing = Math.min(0.15, 1.1 / n);
      // Keep the aimed ball first. Shift extra balls inward at either angle limit.
      const left = clamp(Math.floor((n - 1) / 2),
        n - 1 - Math.floor((1.5 - angle) / spacing),
        Math.floor((1.5 + angle) / spacing));
      for (let i = -left; i < n - left; i++) {
        if (i !== 0) this.balls.push(launch(angle + i * spacing, power));
      }
      return true;
    }
    update(dt) {
      if (!this.balls.length || !Number.isFinite(dt) || dt <= 0) return;
      this._remainder += dt;
      while (this._remainder + 1e-10 >= STEP) {
        this._remainder -= STEP;
        this._time += STEP;
        // Only advance balls that existed at the beginning of this substep.
        const length = this.balls.length;
        for (let i = 0; i < length; i++) {
          const b = this.balls[i];
          if (b.ticks % 2 === 0) {
            b.trail.push({x: b.x, y: b.y});
            if (b.trail.length > 14) b.trail.shift();
          }
          step(b, this.pegs, this);
          if (b.y >= EXIT || this._time > 9) {
            b.done = true;
            const index = clamp(Math.floor((b.x - LEFT) / BIN), 0, MULT.length - 1);
            this.onEvent('exit', {x: b.x, y: EXIT, mult: MULT[index]});
          }
        }
        for (let i = length - 1; i >= 0; i--) {
          if (this.balls[i].done) this.balls.splice(i, 1);
        }
        if (!this.balls.length) {
          for (const p of this.pegs) {
            if (p.type !== 'basic' && p.type !== 'crown') p.active = true;
            p.hits = 0;
          }
          this.onEvent('end', {});
          return;
        }
      }
    }
  }
  window.Pins = Pins;
})();

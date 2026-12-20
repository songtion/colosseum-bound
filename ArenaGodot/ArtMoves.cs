using System;
using System.Collections.Generic;
using System.Numerics;

// Arts 16 and up: leaps, charges, channelled flurries and spells that stay on
// the ground for a while. Everything advances on the fixed simulation tick.
public sealed partial class Battle
{
    public sealed class ArtZone
    {
        public Fighter Owner;
        public int Id;
        // Origin is where it was cast, Pos where it is now, Aim its last shot.
        public Vector2 Origin, Pos, Dir, Aim;
        public float Age, Life, Shot = -9;
        // Ended zones linger for a moment so their effect can fade out.
        public bool Landed, Ended;
        public const float Linger = .45f;
        internal float Beat;
        internal int Step, Struck;
    }
    public List<ArtZone> Zones { get; } = new();

    private void AddZone(Fighter f, Vector2 at, Vector2 dir, float life, float firstBeat = 0)
    {
        Zones.Add(new ArtZone { Owner = f, Id = f.ArtId, Origin = at, Pos = at, Dir = dir, Aim = at, Life = life, Beat = firstBeat });
    }

    // A hit whose push comes from a point rather than from the caster. A held
    // weapon stops when its owner is staggered; a spell already cast does not.
    private int ZoneHit(Fighter source, Fighter enemy, Vector2 from, float power, float buildup = 29f, float shove = 0f, bool held = true)
    {
        if (Done || !source.Alive || !enemy.Alive || (held && source.Stun > 0)) return 0;
        var delta = enemy.Pos - from;
        var dir = Unit(delta.LengthSquared() < .0025f ? enemy.Pos - source.Pos : delta);
        if (Defended(source, enemy, true, dir)) return 0;
        int raw = RollDamage(source, enemy, power, out _);
        int dealt = Damage(source, enemy, raw, buildup);
        if (dealt > 0 && shove > 0) Knockback(source, enemy, dir, shove);
        return dealt;
    }

    // Hits `first` and then others in roster order, up to max. Returns the
    // fighters actually hurt as a bit per job.
    private int Sweep(Fighter f, Vector2 center, float radius, float lead, float rest, float shove, int max,
        Fighter first = null, Vector2? cone = null, float width = 0, bool held = true, int skip = 0)
    {
        int mask = 0, count = 0;
        if (first != null && first.Alive)
        {
            ++count;
            if (ZoneHit(f, first, center, lead, 48f, shove, held) > 0) mask |= 1 << first.Kind;
        }
        for (int i = 0; i < Fighters.Count && count < max && !Done && f.Alive; ++i)
        {
            var g = Fighters[i];
            if (g == f || g == first || !g.Alive || (skip & 1 << g.Kind) != 0) continue;
            var delta = g.Pos - center;
            if (delta.LengthSquared() > radius * radius) continue;
            if (cone is Vector2 axis)
            {
                float along = Vector2.Dot(delta, axis);
                if (along <= 0 || MathF.Abs(Vector2.Dot(delta, Across(axis))) > (width > 0 ? width : along * .7f)) continue;
            }
            ++count;
            if (ZoneHit(f, g, center, rest, 29f, shove, held) > 0) mask |= 1 << g.Kind;
        }
        return mask;
    }

    private Fighter NearestFoe(Fighter f, Vector2 center, float radius, Fighter except = null)
    {
        float best = radius * radius;
        Fighter found = null;
        foreach (var g in Fighters)
        {
            if (g == f || g == except || !g.Alive) continue;
            float d = Vector2.DistanceSquared(g.Pos, center);
            if (d > best || (d == best && found != null)) continue;
            (best, found) = (d, g);
        }
        return found;
    }

    private bool Unshakable(Fighter g) => !g.Alive || g.Active(6) || (g.Kind == 1 && g.UltTimer > 0);

    private void Chill(int mask, float seconds)
    {
        foreach (var g in Fighters)
            if ((mask & 1 << g.Kind) != 0 && g.Alive && !(g.Kind == 1 && g.UltTimer > 0))
                g.Ailments[2] = Math.Max(g.Ailments[2], seconds);
    }

    private void Daze(int mask, float seconds)
    {
        foreach (var g in Fighters)
            if ((mask & 1 << g.Kind) != 0 && g.Alive) Stagger(g, seconds);
    }

    private void BlinkPast(Fighter f, Fighter target, Vector2 dir, float gap)
    {
        f.Pos = target.Pos + dir * gap;
        Bound(f);
        f.Velocity = f.Push = default;
    }

    private void BeginFlow(Fighter f, Vector2 dir)
    {
        f.ArtFlow = f.ArtFlowSpan;
        f.ArtBeat = 0;
        f.ArtStep = 0;
        f.ArtDir = dir;
        f.SwingCd = Math.Max(f.SwingCd, f.ArtFlow + .22f);
    }

    private void ResolveNewArt(Fighter f, Fighter target, Vector2 dir)
    {
        int mask;
        switch (f.ArtId)
        {
            case 16: // 그림자 걸음
                BlinkPast(f, target, dir, 1.15f);
                ArtHit(f, target, 1.78f, 54f);
                break;
            case 17: // 도약 강타
                Daze(Sweep(f, target.Pos, 2.6f, 1.55f, .8f, .3f, 3, target), .25f);
                break;
            case 18: case 21: case 30: case 41: // 칼날 폭풍, 열의, 연속 찌르기, 혜성 광선
                BeginFlow(f, dir);
                break;
            case 19: // 사자 발톱
                if (ArtHit(f, target, 1.5f, 50f, .45f) > 0 && target.Alive) Stagger(target, .4f);
                break;
            case 20: // 돌진
                ArtHit(f, target, 1.55f, 46f, .8f);
                break;
            case 22: // 띄워 베기
                if (ArtHit(f, target, 1.5f) > 0 && !Unshakable(target) && !Done)
                {
                    Stagger(target, .8f);
                    target.Push = default;
                    OnEvent?.Invoke(f, target, "띄움", 800);
                }
                break;
            case 23: // 환영 베기
                ArtHit(f, target, .9f, 26f);
                if (!Done && f.Alive && target.Alive) ArtHit(f, target, .9f, 26f);
                break;
            case 24: // 전투의 함성
                f.Fury = 4;
                Daze(Sweep(f, f.Pos, 3.5f, .5f, .5f, .45f, 4), .5f);
                break;
            case 25: // 방패 강타
                if (ArtHit(f, target, 1.25f, 40f, .8f) > 0 && target.Alive) Stagger(target, .7f);
                break;
            case 26: // 용의 발차기
                ArtHit(f, target, 1.6f, 40f, .7f);
                break;
            case 27: // 칼날비
                Sweep(f, f.Pos, 5.6f, 1.3f, .85f, 0, 3, target, dir);
                if (f.Alive && f.Stun <= 0 && f.Root <= 0 && f.Cage <= 0)
                    f.Push = -dir * (1.7f * (1 - PushDecay) / Tick);
                break;
            case 28: // 쌍날 투척
                ArtHit(f, target, .85f, 26f);
                if (Done || !f.Alive || f.Stun > 0) break;
                var second = NearestFoe(f, target.Pos, 2.6f, target) ?? target;
                ArtHit(f, second, .85f, 26f);
                break;
            case 29: // 번개 창
                Sweep(f, target.Pos, 3.2f, 1.3f, .6f, 0, 4, target);
                break;
            case 31: // 지진 밟기
                Daze(Sweep(f, f.Pos, 4.9f, 1.2f, 1f, .3f, 3, target, dir, 1.3f), .35f);
                break;
            case 32: // 달빛 참격
                Chill(Sweep(f, f.Pos, 6.6f, 1.5f, .95f, 0, 3, target, dir, 1f), 1.3f);
                break;
            case 33: // 축복 망치
                AddZone(f, f.Pos, dir, 1.7f);
                break;
            case 34: // 천벌
                mask = Sweep(f, target.Pos, 3.2f, 1.3f, .5f, 0, 4, target);
                if ((mask & 1 << target.Kind) != 0 && target.Alive) Stagger(target, .3f);
                break;
            case 35: // 운석
                AddZone(f, target.Pos, dir, 2.35f);
                break;
            case 36: // 눈보라
                AddZone(f, target.Pos, dir, 1.9f, .25f);
                break;
            case 37: // 얼음 구슬
                AddZone(f, f.Pos + dir * .8f, dir, 1.7f, .2f);
                break;
            case 38: // 불의 벽
                AddZone(f, target.Pos, dir, 2.3f, .15f);
                break;
            case 39: // 전격 고리
                Sweep(f, f.Pos, 3.6f, 1.15f, 1.15f, .5f, 4);
                break;
            case 40: // 불뱀
                AddZone(f, f.Pos + dir * 1.1f, dir, 2.5f, .35f);
                break;
            case 42: // 뼈 창
                Sweep(f, f.Pos, 6.6f, 1.5f, .9f, 0, 3, target, dir, .65f);
                break;
            case 43: // 뼈 감옥
                if (ArtHit(f, target, 1f, 40f) > 0 && !Unshakable(target))
                    target.Cage = Math.Max(target.Cage, 1.8f);
                break;
            case 44: // 독 고리
                Sweep(f, f.Pos, 3.6f, .65f, .65f, 0, 4);
                if (!Done) AddZone(f, f.Pos, dir, 2.1f, .5f);
                break;
            case 45: // 회오리바람
                AddZone(f, f.Pos + dir * .8f, dir, 1.6f);
                break;
            case 46: // 순간이동
                BlinkPast(f, target, dir, 2.3f);
                if (ArtHit(f, target, 1.5f, 48f) > 0 && target.Alive) Stagger(target, .3f);
                break;
            case 47: // 화산
                AddZone(f, target.Pos, dir, 1.7f, .2f);
                break;
        }
    }

    // Movement while a channel is running. The whirl keeps travelling and
    // curves toward its target; the others hold their ground.
    private void FlowMove(Fighter f)
    {
        var want = Unit(f.Target.Pos - f.Pos);
        Vector2 velocity = default;
        if (f.ArtId == 18)
        {
            f.ArtDir = Unit(Vector2.Lerp(f.ArtDir, want, .07f));
            velocity = f.ArtDir * 5f;
            if (f.Ailments[2] > 0) velocity *= .6f;
            if (f.Root > 0 || f.Cage > 0) velocity = default;
        }
        else if (f.ArtId == 41) f.ArtDir = Unit(Vector2.Lerp(f.ArtDir, want, .035f));
        else f.ArtDir = want;
        f.Velocity = Vector2.Lerp(f.Velocity, velocity, .3f);
        f.Pos += (f.Velocity + f.Push) * Tick;
        f.Push *= PushDecay;
        Bound(f);
    }

    private void FlowArt(Fighter f)
    {
        f.ArtFlow -= Tick;
        f.ArtBeat -= Tick;
        int beats = (int)MathF.Round(f.ArtFlowSpan / f.ArtBeatSpan);
        if (f.ArtBeat <= 0 && f.ArtStep < beats)
        {
            f.ArtBeat += f.ArtBeatSpan;
            f.ArtResolving = true;
            try
            {
                switch (f.ArtId)
                {
                    case 18:
                        Sweep(f, f.Pos, 2.7f, .36f, .36f, 0, 3);
                        break;
                    case 21:
                        if (Vector2.DistanceSquared(f.Pos, f.Target.Pos) <= 3.1f * 3.1f)
                            ArtHit(f, f.Target, .4f, 22f);
                        break;
                    case 30:
                        // Each jab goes to the next opponent in reach.
                        Fighter pick = null;
                        int seen = 0;
                        foreach (var g in Fighters)
                            if (g != f && g.Alive && Vector2.DistanceSquared(g.Pos, f.Pos) <= 3.5f * 3.5f) ++seen;
                        int turn = seen == 0 ? 0 : f.ArtStep % seen;
                        foreach (var g in Fighters)
                        {
                            if (g == f || !g.Alive || Vector2.DistanceSquared(g.Pos, f.Pos) > 3.5f * 3.5f) continue;
                            if (turn-- == 0) { pick = g; break; }
                        }
                        if (pick != null) ArtHit(f, pick, .5f, 24f);
                        break;
                    case 41:
                        Sweep(f, f.Pos, 7.6f, .42f, .42f, .1f, 4, null, f.ArtDir, .7f);
                        break;
                }
            }
            finally { f.ArtResolving = false; }
            ++f.ArtStep;
        }
        if (f.ArtFlow > 0 && f.Alive && f.Stun <= 0) return;
        f.ArtFlow = 0;
        f.SwingCd = Math.Max(f.SwingCd, .22f);
    }

    private void TickZones()
    {
        for (int i = Zones.Count - 1; i >= 0; --i)
        {
            var z = Zones[i];
            var f = z.Owner;
            if (Done || !f.Alive) { Zones.RemoveAt(i); continue; }
            z.Age += Tick;
            if (z.Age >= z.Life)
            {
                if (!z.Ended)
                {
                    z.Ended = true;
                    if (z.Id == 37)
                    {
                        f.ArtResolving = true;
                        try { Sweep(f, z.Pos, 2f, .6f, .6f, .4f, 4, held: false); }
                        finally { f.ArtResolving = false; }
                    }
                }
                if (z.Age >= z.Life + ArtZone.Linger || Done) Zones.RemoveAt(i);
                continue;
            }
            z.Beat -= Tick;
            bool beat = z.Beat <= 0;
            f.ArtResolving = true;
            try
            {
                switch (z.Id)
                {
                    case 33: // The hammer spirals outward from where it was thrown.
                        float turn = MathF.Atan2(z.Dir.Y, z.Dir.X) + z.Age * 7.5f;
                        z.Pos = z.Origin + new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * (.7f + z.Age * 1.75f);
                        Pass(z, 1.05f, 1.05f, .45f);
                        break;
                    case 35:
                        if (!z.Landed && z.Age >= .75f)
                        {
                            z.Landed = true;
                            z.Beat = .5f;
                            foreach (var g in Fighters.ToArray())
                            {
                                float d = Vector2.Distance(g.Pos, z.Pos);
                                if (g == f || !g.Alive || d > 2.2f) continue;
                                ZoneHit(f, g, z.Pos, d < 1.1f ? 1.7f : 1f, 48f, .6f, false);
                            }
                        }
                        else if (z.Landed && beat)
                        {
                            z.Beat += .5f;
                            Sweep(f, z.Pos, 1.7f, .2f, .2f, 0, 4, held: false);
                        }
                        break;
                    case 36:
                        if (!beat) break;
                        z.Beat += .3f;
                        Chill(Sweep(f, z.Pos, 2.5f, .27f, .27f, 0, 3, held: false), 1.2f);
                        break;
                    case 37:
                        z.Pos += z.Dir * (3.4f * Tick);
                        if (beat)
                        {
                            z.Beat += .22f;
                            Chill(Sweep(f, z.Pos, 1.7f, .3f, .3f, 0, 3, held: false), .9f);
                        }
                        break;
                    case 38:
                        if (!beat) break;
                        z.Beat += .35f;
                        var wall = Across(z.Dir);
                        foreach (var g in Fighters.ToArray())
                        {
                            if (g == f || !g.Alive) continue;
                            var rel = g.Pos - z.Pos;
                            if (MathF.Abs(Vector2.Dot(rel, wall)) > 2.6f || MathF.Abs(Vector2.Dot(rel, z.Dir)) > .75f) continue;
                            ZoneHit(f, g, g.Pos - z.Dir, .36f, 29f, 0, false);
                        }
                        break;
                    case 40:
                        if (!beat) break;
                        z.Beat += .42f;
                        var prey = NearestFoe(f, z.Pos, 6.2f);
                        if (prey == null) break;
                        z.Aim = prey.Pos;
                        z.Shot = z.Age;
                        ZoneHit(f, prey, z.Pos, .34f, 24f, 0, false);
                        break;
                    case 44:
                        if (!beat) break;
                        z.Beat += .5f;
                        Sweep(f, z.Pos, 3.2f, .24f, .24f, 0, 4, held: false);
                        break;
                    case 45:
                        z.Pos = z.Origin + z.Dir * (4.4f * z.Age) + Across(z.Dir) * (MathF.Sin(z.Age * 6) * .9f);
                        Pass(z, 1.25f, 1.15f, 1f);
                        break;
                    case 47:
                        if (!beat) break;
                        z.Beat += .32f;
                        Sweep(f, z.Pos, 2.3f, .36f, .36f, z.Step == 0 ? .5f : 0, 3, held: false);
                        break;
                }
            }
            finally { f.ArtResolving = false; }
            if (beat) ++z.Step;
            if (Done) Zones.RemoveAt(i);
        }
    }

    // A moving zone strikes each opponent it touches once, three at most.
    private void Pass(ArtZone z, float radius, float power, float shove)
    {
        foreach (var g in Fighters.ToArray())
        {
            if (System.Numerics.BitOperations.PopCount((uint)z.Struck) >= 3 || Done) return;
            if (g == z.Owner || !g.Alive || (z.Struck & 1 << g.Kind) != 0) continue;
            if (Vector2.DistanceSquared(g.Pos, z.Pos) > radius * radius) continue;
            z.Struck |= 1 << g.Kind;
            ZoneHit(z.Owner, g, z.Pos, power, 40f, shove, false);
        }
    }
}

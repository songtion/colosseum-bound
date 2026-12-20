using System;
using System.Collections.Generic;
using System.Numerics;

// One arena incident per match from the second day. It is drawn from the seed
// and the day alone, so a reload, a replay and a preview all meet the same one.
public sealed partial class Battle
{
    public enum HazardKind { Beast = 1, Spikes, Shower, Storm, Thumb, Chains, GoldRain }
    // Beast: runs from A to B. Spikes: a circle around A. Shower: one thrown
    // item lands on A and another on B.
    public sealed record Hazard(HazardKind Kind, int Tick, Vector2 A, Vector2 B, int ItemA, int ItemB, BeastKind Animal = BeastKind.Boar)
    {
        public string Name => Kind switch { HazardKind.Beast => Battle.BeastName(Animal) + " 난입", HazardKind.Spikes => "가시 함정",
            HazardKind.Storm => "모래폭풍", HazardKind.Thumb => "황제의 엄지", HazardKind.Chains => "사슬 결투",
            HazardKind.GoldRain => "금화 비", _ => "무기 세례" };
    }
    public const int HazardWarning = 120;
    public const float BeastWidth = 1.7f, SpikeRadius = 3.3f;
    public Hazard Incident { get; private set; }
    // False two seconds ahead, true on the tick it strikes.
    public Action<Hazard, bool> OnHazard;

    void PlanHazard()
    {
        Incident = null;
        Monster = null;
        Monsters.Clear();
        Array.Clear(_onBeast);
        Array.Clear(_duel);
        if(Royal!=0)
        {
            if(Royal==3)Incident=BeastWave(0);
            return;
        }
        if (Day < 2) return;
        // In the easier arena only about every third day has an incident.
        if (Day >= _easyDay && new Random(unchecked(_seed * 7 + Day * 0x6c8e9cf5) ^ 0x4d2c1a3).Next(3) != 0) return;
        Incident = Draw(0);
    }

    // Forced by a bottle or a clause before the gate opens.
    void Stir(HazardKind kind)
    {
        if (Royal!=0 || Day < 2 && kind == 0) return;
        Incident = Draw(kind);
    }

    Hazard BeastWave(int i)
    {
        float bearing=new Random(unchecked(_seed*13+Day*0x3b9aca07)).NextSingle()*MathF.Tau + i*MathF.Tau/3;
        var rim=new Vector2(MathF.Cos(bearing),MathF.Sin(bearing))*ArenaBounds;
        return new(HazardKind.Beast,(4+i*5)*60,rim,-rim,0,0,(BeastKind)i);
    }

    Hazard Draw(HazardKind forced)
    {
        var rng = new Random(unchecked(_seed ^ (Day * 0x5bd1e995) ^ 0x2f6e2b1));
        var kind = (HazardKind)(1 + rng.Next(7));
        if (forced != 0 && Enum.IsDefined(forced)) kind = forced;
        int tick = 60 * 8 + rng.Next(60 * 8);
        Vector2 Spot(float reach) => new Vector2(rng.NextSingle() * 2 - 1, rng.NextSingle() * 2 - 1) * ArenaBounds * reach;
        Vector2 a, b;
        if (kind == HazardKind.Beast)
        {
            // Straight through the middle third, from rim to rim.
            float angle = rng.NextSingle() * MathF.Tau;
            var dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var mid = Spot(.3f);
            a = mid - dir * ArenaBounds.X;
            b = mid + dir * ArenaBounds.X;
        }
        else
        {
            a = Spot(.55f);
            b = Spot(.55f);
        }
        int itemA = 1 + rng.Next(2), itemB = rng.Next(3);
        return new Hazard(kind, tick, a, b, itemA, itemB, (BeastKind)rng.Next(3));
    }

    void TickHazard()
    {
        var h = Incident;
        if (h == null || _legacyRules) return;
        if (_ticks == h.Tick - HazardWarning) OnHazard?.Invoke(h, false);
        if (_ticks != h.Tick) return;
        OnHazard?.Invoke(h, true);
        switch (h.Kind)
        {
            case HazardKind.Beast:
                ReleaseBeast(h);
                if(Royal==3 && h.Tick<840)Incident=BeastWave(h.Tick==240?1:2);
                break;
            case HazardKind.Spikes:
                foreach (var f in Fighters)
                    if (Vector2.Distance(f.Pos, h.A) <= SpikeRadius) Maul(f, 15, .3f);
                break;
            case HazardKind.Storm: _stormUntil = _ticks + 480; break;
            case HazardKind.Thumb:
            {
                // The emperor spares a killer and turns his thumb on the rest.
                Fighter low = null;
                foreach (var f in Fighters)
                    if (f.Alive && (low == null || f.Hp * (long)low.MaxHp < low.Hp * (long)f.MaxHp)) low = f;
                if (low == null) break;
                if (low.Kills > 0) Heal(low, (low.MaxHp * 30 + 50) / 100);
                else low.Doom = 10;
                OnEvent?.Invoke(low, low, "엄지", low.Kills > 0 ? 1 : 0);
                break;
            }
            case HazardKind.Chains:
            {
                var live = Fighters.FindAll(f => f.Alive);
                if (live.Count < 3) break;
                var first = live[_rng.Next(live.Count)];
                live.Remove(first);
                var second = live[_rng.Next(live.Count)];
                _chainA = first.Kind; _chainB = second.Kind; _chainUntil = _ticks + 600;
                first.Think = second.Think = 0;
                first.Target = second; second.Target = first;
                OnEvent?.Invoke(first, second, "사슬", 0);
                break;
            }
            case HazardKind.GoldRain:
                for (int i = 0; i < 5; ++i) Drops.Add(new Drop(0, Scatter(Vector2.Zero, 6), _ticks));
                break;
            default:
                Toss(h.A, h.ItemA);
                Toss(h.B, h.ItemB);
                for (int i = 0; i < 3; ++i) Drops.Add(new Drop(1, Scatter(i == 0 ? h.A : h.B, 2.5f), _ticks));
                break;
        }
    }

    // The arena wounds but never kills. A kill always belongs to a fighter.
    void Maul(Fighter f, int percent, float stun)
    {
        if (!f.Alive || (f.Kind == 1 && f.UltTimer > 0)) return;
        int amount = Math.Min(f.Hp - 1, (f.MaxHp * percent + 50) / 100);
        if (amount > 0)
        {
            f.Hp -= amount;
            Taken[f.Kind] += amount;
            if (f.Hp * 10 <= f.MaxHp) Brink[f.Kind] = true;
            OnEvent?.Invoke(f, f, "돌발", amount);
        }
        Stagger(f, stun);
        TriggerPassive(f);
    }

    void Toss(Vector2 where, int item)
    {
        Fighter nearest = null;
        foreach (var f in Fighters)
            if (f.Alive && (nearest == null ||
                Vector2.DistanceSquared(f.Pos, where) < Vector2.DistanceSquared(nearest.Pos, where))) nearest = f;
        if (nearest != null) Supply(nearest, item);
    }
}

// The beast incident no longer just crosses the sand: the animal leaps in at
// the rim and stays, hunting the gladiators until they cut it down. It wounds
// but never kills, so every kill and every payout still belongs to a fighter.
public enum BeastKind { Boar, Tiger, Giant }

public sealed class Beast
{
    public BeastKind Kind { get; internal set; }
    public string Name => Battle.BeastName(Kind);
    public Vector2 Pos { get; internal set; }
    public Vector2 Dir { get; internal set; } = Vector2.UnitY;
    public int Hp { get; internal set; }
    public int MaxHp { get; internal set; }
    public bool Alive => Hp > 0;
    public Fighter Target { get; internal set; }
    // Seconds into the current attack's wind-up, the charge and since the last blow.
    public float Windup { get; internal set; }
    public float Dash { get; internal set; }
    public float SinceBlow { get; internal set; } = 9;
    public int Born { get; internal set; }
    public int Died { get; internal set; } = -1;
    public float Radius => Kind == BeastKind.Giant ? 1.05f : .7f;
    public float Reach => Kind switch { BeastKind.Boar => .9f, BeastKind.Tiger => 1.25f, _ => 2.1f };
    internal Vector2 PreviousPos;
    internal float Cd, Retarget;
    internal int DashHits;
}

public sealed partial class Battle
{
    public static string BeastName(BeastKind k) => k switch { BeastKind.Boar => "멧돼지", BeastKind.Tiger => "호랑이", _ => "거대 괴물" };
    public Beast Monster { get; private set; }
    public List<Beast> Monsters { get; }=new();
    readonly Beast[] _duel=new Beast[8];
    // (beast, fighter, amount, "등장" | "맞음" | "내려치기" | "쓰러짐")
    public Action<Beast, Fighter, int, string> OnBeast;
    readonly bool[] _onBeast = new bool[8];
    public bool FightsBeast(Fighter f) => _onBeast[f.Kind] && _duel[f.Kind] is {Alive:true};
    internal Vector2 OpposingBeastPos(Fighter f)=>BeastDisplayPos(_duel[f.Kind]);
    internal Vector2 BeastDisplayPos(Beast m=null)
    {
        m??=Monster;
        if (m == null || _ticks == 0 || Vector2.DistanceSquared(m.PreviousPos, m.Pos) > 1) return m?.Pos ?? Vector2.Zero;
        return Vector2.Lerp(m.PreviousPos, m.Pos, (float)Math.Clamp(_pending, 0, 1));
    }

    void ReleaseBeast(Hazard h)
    {
        var at = h.A / ArenaBounds;
        if (at.Length() > .9f) at *= .9f / at.Length();
        float grow = 1 + .12f * Math.Max(0, Day - 2);
        int hp = (int)(h.Animal switch { BeastKind.Boar => 150, BeastKind.Tiger => 190, _ => 420 } * grow);
        var m = new Beast { Kind = h.Animal, Pos = at * ArenaBounds, Hp = hp, MaxHp = hp, Born = _ticks, Cd = .8f };
        m.PreviousPos = m.Pos;
        m.Dir = Unit(-m.Pos);
        Monster = m;
        if(Royal!=3)Monsters.Clear();
        Monsters.Add(m);
        OnBeast?.Invoke(m, null, 0, "등장");
    }

    // Before the fighters move: who is busy with the animal this tick.
    void TickBeast()
    {
        Array.Clear(_onBeast);
        if (Monster == null || _legacyRules) return;
        Array.Clear(_duel);
        foreach(var m in Monsters)TickAnimal(m);
    }
    void TickAnimal(Beast m)
    {
        m.PreviousPos = m.Pos;
        if (!m.Alive) return;
        m.Cd -= Tick; m.Retarget -= Tick; m.SinceBlow += Tick;
        if (m.Target?.Alive != true || m.Retarget <= 0)
        {
            // Hunts the nearest fighter, but prefers one that can still bleed.
            float best = float.PositiveInfinity; Fighter next = null;
            foreach (var g in Fighters)
            {
                if (!g.Alive) continue;
                float cost = Vector2.Distance(g.Pos, m.Pos) - 3f * g.Hp / g.MaxHp + (g == m.Target ? -.8f : 0);
                if (cost < best) (best, next) = (cost, g);
            }
            m.Target = next; m.Retarget = 1.3f;
        }
        var t = m.Target;
        if (t != null)
        {
            var delta = t.Pos - m.Pos;
            float dist = delta.Length();
            var dir = Unit(delta);
            void Turn(float rate) => m.Dir = Unit(Vector2.Lerp(m.Dir, dir, rate));
            void Walk(float speed) { Turn(.12f); m.Pos += m.Dir * speed * Math.Min(1.5f, _pace) * Tick; }
            switch (m.Kind)
            {
                case BeastKind.Boar:
                    if (m.Dash > 0)
                    {
                        // A straight charge that gores everyone in its path once.
                        m.Dash -= Tick;
                        m.Pos += m.Dir * 9f * Tick;
                        foreach (var g in Fighters)
                            if (g.Alive && (m.DashHits & 1 << g.Kind) == 0 && Vector2.Distance(g.Pos, m.Pos) < m.Radius + .55f)
                            {
                                m.DashHits |= 1 << g.Kind;
                                Gore(m, g, 11, .45f, m.Dir * 6);
                            }
                        if (m.Dash <= 0 || (m.Pos / ArenaEdge).LengthSquared() > .9f) { m.Dash = 0; m.Cd = 1.5f; }
                    }
                    else if (m.Windup > 0)
                    {
                        m.Windup -= Tick; Turn(.2f);
                        if (m.Windup <= 0) { m.Dash = .55f; m.DashHits = 0; m.SinceBlow = 0; }
                    }
                    else if (m.Cd <= 0 && dist < 7) m.Windup = .5f;
                    else if (dist > m.Reach + m.Radius) Walk(2.3f);
                    break;
                case BeastKind.Tiger:
                    if (m.Windup > 0)
                    {
                        // A short pounce closes the last step before the claws land.
                        m.Windup -= Tick; Turn(.3f);
                        m.Pos += m.Dir * Math.Max(0, dist - m.Radius - .5f) * 6 * Tick;
                        if (m.Windup <= 0)
                        {
                            m.SinceBlow = 0; m.Cd = .85f;
                            if (dist <= m.Reach + m.Radius + .5f) Gore(m, t, 8, .2f, dir * 2.5f);
                        }
                    }
                    else if (dist > m.Reach + m.Radius) Walk(3.7f);
                    else if (m.Cd <= 0) m.Windup = .24f;
                    else Turn(.15f);
                    break;
                default:
                    if (m.Windup > 0)
                    {
                        // The club comes down on everyone in front of it.
                        m.Windup -= Tick;
                        if (m.Windup <= 0)
                        {
                            m.SinceBlow = 0; m.Cd = 2.3f;
                            var at = m.Pos + m.Dir * 1.1f;
                            OnBeast?.Invoke(m, null, 0, "내려치기");
                            foreach (var g in Fighters)
                                if (g.Alive && Vector2.Distance(g.Pos, at) <= m.Reach + .3f)
                                    Gore(m, g, 13, .6f, Unit(g.Pos - m.Pos) * 7);
                        }
                    }
                    else if (dist > m.Reach + m.Radius - .2f) Walk(1.45f);
                    else if (m.Cd <= 0) { m.Windup = .75f; m.Dir = dir; }
                    else Turn(.08f);
                    break;
            }
        }
        float r = (m.Pos / _bounds).LengthSquared();
        if (r > 1) m.Pos /= MathF.Sqrt(r);
        // Nobody stands inside the animal.
        foreach (var g in Fighters)
        {
            if (!g.Alive) continue;
            var d = g.Pos - m.Pos;
            float min = m.Radius + .45f;
            if (d.LengthSquared() < min * min) { g.Pos = m.Pos + Unit(d) * min; Bound(g); }
        }
        // Whoever it hunts and whoever stands close turn on it, unless already
        // committed to a swing, a skill or a finisher.
        foreach (var g in Fighters)
        {
            if (!g.Alive || g.Windup > 0 || g.UltCasting || g.ArtCasting || (g.Kind == 1 && g.UltTimer > 0)) continue;
            float reach = m.Radius + Math.Max(2.8f, g.Reach + .6f);
            float d=Vector2.DistanceSquared(g.Pos,m.Pos);
            if(g!=m.Target && d>=reach*reach)continue;
            var current=_duel[g.Kind];
            if(current!=null && Vector2.DistanceSquared(g.Pos,current.Pos)<=d)continue;
            _onBeast[g.Kind]=true;
            _duel[g.Kind]=m;
        }
    }

    // A fighter busy with the animal closes in and cuts at it.
    void FightBeast(Fighter f)
    {
        var m = _duel[f.Kind];
        var delta = m.Pos - f.Pos;
        float dist = delta.Length();
        var dir = Unit(delta);
        float along = Math.Clamp((dist - m.Radius - f.Reach * .7f) * 1.3f, -.6f, 1);
        var velocity = (dir * along + Across(dir) * f.Side * .18f) * (f.MoveSpeed * Math.Min(1.6f, _pace));
        if (f.Ailments[2] > 0) velocity *= .6f;
        velocity *= f.GoodsMove;
        f.Velocity = Vector2.Lerp(f.Velocity, f.Stun > 0 ? Vector2.Zero : velocity, .24f);
        f.Pos += (f.Velocity + f.Push) * Tick;
        f.Push *= PushDecay;
        Bound(f);
    }

    void StrikeBeast(Fighter f)
    {
        var m = _duel[f.Kind];
        if (m is not { Alive: true } || f.SwingCd > 0) return;
        if (Vector2.Distance(f.Pos, m.Pos) > m.Radius + f.Reach) return;
        bool crit = _rng.NextSingle() < f.Crit;
        float pressure = 1f + .13f * Math.Max(0, Time - 23);
        int amount = Math.Max(1, (int)MathF.Round(f.Attack * (crit ? 1.5f : 1) * (.87f + .26f * _rng.NextSingle()) * pressure));
        f.SwingCd = (.94f + .12f * _rng.NextSingle()) / (f.Speed * _pace);
        m.Hp = Math.Max(0, m.Hp - amount);
        OnBeast?.Invoke(m, f, amount, "맞음");
        if (m.Alive) return;
        m.Died = _ticks;
        m.Target = null;
        for(int k=0;k<_duel.Length;k++)if(_duel[k]==m)_onBeast[k]=false;
        BeastSlayer = f?.Kind ?? -1;
        OnBeast?.Invoke(m, f, 0, "쓰러짐");
    }

    // Like the arena's other wounds: hurts, staggers and shoves, never kills.
    void Gore(Beast m, Fighter f, int percent, float stun, Vector2 shove)
    {
        if (!f.Alive || (f.Kind == 1 && f.UltTimer > 0)) return;
        if (f.Smoke > 0) { f.Smoke = 0; OnEvent?.Invoke(f, f, "회피", 0); return; }
        Maul(f, percent, stun);
        if (!f.Active(6)) f.Push = shove;
    }
}

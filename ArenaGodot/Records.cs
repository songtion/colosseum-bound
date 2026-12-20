using System;
using System.Collections.Generic;
using System.Numerics;

// What the scoreboard reads after a match, the things that lie on the sand to
// be picked up, and the marks that turn the arena on one fighter. Everything
// here is part of the seeded simulation, so a replay rebuilds it.
public sealed partial class Fighter
{
    // Percent added to attack by a found weapon or a lucky die.
    public int AttackUp { get; internal set; }
    public bool Crown { get; internal set; }
    public bool Bounty { get; internal set; }
    // Seconds left: the challenger's flag, the crowd's gift, the emperor's
    // thumb turned down, the patron's goading.
    public float Flag { get; internal set; }
    public float Cheered { get; internal set; }
    public float Doom { get; internal set; }
    public float Goad { get; internal set; }
    // The cursed plank: every shove carries half as far again.
    public bool Unsteady { get; internal set; }

    internal void ClearMarks()
    {
        AttackUp = 0;
        Crown = Bounty = Unsteady = false;
        Flag = Cheered = Doom = Goad = 0;
    }
    internal void TickMarks(float dt)
    {
        Flag = Math.Max(0, Flag - dt);
        Cheered = Math.Max(0, Cheered - dt);
        Doom = Math.Max(0, Doom - dt);
        Goad = Math.Max(0, Goad - dt);
    }
}

public sealed partial class Battle
{
    // Orders that are recorded like pickups but are no goods: the arena turns
    // on a big pot, the patron goads, the crowd throws gifts, and bottles drunk
    // before the gate opens change the day.
    public const int MarkBig = 50, MarkShort = 51, GoadOrder = 52, GiftOrder = 53, FewerOrder = 54, MoreOrder = 35,
        PlankOrder = 36, TwoFewerOrder = 37, ResetGoalOrder = 38, StirOrder = 40; // StirOrder + hazard kind
    public const int OrderKinds = 55;

    // By fighter kind, for today's match.
    public readonly int[] Dealt = new int[8], Taken = new int[8], Picked = new int[8], BestStreak = new int[8];
    public readonly bool[] Brink = new bool[8];
    // Fighter kinds, -1 while it has not happened.
    public int FirstHit { get; private set; } = -1;
    public int FirstBlood { get; private set; } = -1;
    public int FirstDeath { get; private set; } = -1;
    public int LastKill { get; private set; } = -1;
    public int BeastSlayer { get; private set; } = -1;
    readonly int[] _streak = new int[8], _streakTick = new int[8];
    int _goalShift;

    // 0 a dead man's purse, 1 a weapon, 2 a gift from the stands.
    public sealed record Drop(int Kind, Vector2 Pos, int Born);
    public List<Drop> Drops { get; } = new();
    public const int DropLife = 360, WeaponLife = 900;
    public const float DropReach = 1.05f;

    int _markKind = -1, _markUntil, _markMask;
    int _chainA = -1, _chainB = -1, _chainUntil;
    int _stormUntil;
    public Fighter MarkedOne => _ticks < _markUntil && _markKind >= 0 ? Fighters.Find(f => f.Kind == _markKind && f.Alive) : null;
    public bool Storm => _ticks < _stormUntil;
    public (Fighter A, Fighter B) Chained => _ticks < _chainUntil
        ? (Fighters.Find(f => f.Kind == _chainA), Fighters.Find(f => f.Kind == _chainB)) : (null, null);

    void ResetRecords()
    {
        Array.Clear(Dealt); Array.Clear(Taken); Array.Clear(Picked); Array.Clear(BestStreak);
        Array.Clear(Brink); Array.Clear(_streak); Array.Clear(_streakTick);
        FirstHit = FirstBlood = FirstDeath = LastKill = BeastSlayer = -1;
        Drops.Clear();
        _markKind = _chainA = _chainB = -1;
        _markUntil = _markMask = _chainUntil = _stormUntil = _goalShift = 0;
        foreach (var f in Fighters) f.ClearMarks();
    }

    // 1 for the strongest of the day.
    public int PowerRank(Fighter f)
    {
        int rank = 1;
        foreach (var g in Fighters) if (g.Power > f.Power) ++rank;
        return rank;
    }

    void NoteDamage(Fighter f, Fighter g, int amount, bool status)
    {
        Dealt[f.Kind] += amount;
        Taken[g.Kind] += amount;
        if (g.Alive && g.Hp * 10 <= g.MaxHp) Brink[g.Kind] = true;
        if (!status && FirstHit < 0)
        {
            FirstHit = f.Kind;
            OnEvent?.Invoke(f, g, "선취점", 1);
        }
    }

    void NoteKill(Fighter f, Fighter g)
    {
        if (FirstDeath < 0) FirstDeath = g.Kind;
        LastKill = f.Kind;
        if (FirstBlood < 0)
        {
            FirstBlood = f.Kind;
            OnEvent?.Invoke(f, g, "퍼스트킬", 1);
        }
        int k = f.Kind;
        _streak[k] = _ticks - _streakTick[k] <= 480 && _streak[k] > 0 ? _streak[k] + 1 : 1;
        _streakTick[k] = _ticks;
        if (_streak[k] > BestStreak[k]) BestStreak[k] = _streak[k];
        if (_streak[k] >= 2) OnEvent?.Invoke(f, g, "연속 처치", _streak[k]);
        if (PowerRank(f) - PowerRank(g) >= 3) OnEvent?.Invoke(f, g, "거인 사냥", 1);
        if (g.Bounty) OnEvent?.Invoke(f, g, "현상금", 1);
        if (g.Crown) { g.Crown = false; f.Crown = true; OnEvent?.Invoke(f, g, "왕관", 1); }
        // A dead man drops his purse where he fell. The pit keeps what goes over the edge.
        if (!g.Fallen) Drops.Add(new Drop(0, g.Pos, _ticks));
        for (int i = 0; i < g.Ailments.Length; ++i)
            if (g.Ailments[i] > 0) { OnEvent?.Invoke(f, g, "병사", i); break; }
    }

    void TickDrops()
    {
        for (int i = Drops.Count - 1; i >= 0; --i)
        {
            var d = Drops[i];
            if (_ticks - d.Born > (d.Kind == 1 ? WeaponLife : DropLife)) { Drops.RemoveAt(i); continue; }
            // Nobody stoops for a purse in the first half second.
            if (_ticks - d.Born < 30) continue;
            Fighter taker = null;
            foreach (var f in Fighters)
                if (f.Alive && f.Stun <= 0 && Vector2.DistanceSquared(f.Pos, d.Pos) < DropReach * DropReach &&
                    (taker == null || Vector2.DistanceSquared(f.Pos, d.Pos) < Vector2.DistanceSquared(taker.Pos, d.Pos))) taker = f;
            if (taker == null) continue;
            Drops.RemoveAt(i);
            ++Picked[taker.Kind];
            switch (d.Kind)
            {
                case 0: Heal(taker, (taker.MaxHp * 8 + 50) / 100); break;
                case 1: taker.AttackUp = Math.Max(taker.AttackUp, 15); break;
                default: taker.Cheered = Math.Max(taker.Cheered, 6); break;
            }
            OnEvent?.Invoke(taker, taker, "줍기", d.Kind);
        }
    }

    // Everyone in the mask goes for the marked fighter until the time is up.
    void Mark(Fighter f, int ticks, int count)
    {
        _markKind = f.Kind;
        _markUntil = _ticks + ticks;
        _markMask = 0;
        var others = Fighters.FindAll(g => g.Alive && g != f);
        others.Sort((a, b) =>
        {
            int c = Vector2.DistanceSquared(a.Pos, f.Pos).CompareTo(Vector2.DistanceSquared(b.Pos, f.Pos));
            return c != 0 ? c : a.Kind.CompareTo(b.Kind);
        });
        for (int i = 0; i < others.Count && i < count; ++i)
        {
            _markMask |= 1 << others[i].Kind;
            others[i].Think = 0;
        }
        OnEvent?.Invoke(f, f, "표적", ticks);
    }
    bool Hunts(Fighter f, Fighter g) => g.Kind == _markKind && _ticks < _markUntil && (_markMask >> f.Kind & 1) != 0;
    Fighter ChainMate(Fighter f)
    {
        if (_ticks >= _chainUntil) return null;
        int other = f.Kind == _chainA ? _chainB : f.Kind == _chainB ? _chainA : -1;
        return other < 0 ? null : Fighters.Find(g => g.Kind == other && g.Alive);
    }

    Fighter NearestOther(Fighter f)
    {
        Fighter best = null;
        foreach (var g in Fighters)
            if (g.Alive && g != f && (best == null ||
                Vector2.DistanceSquared(g.Pos, f.Pos) < Vector2.DistanceSquared(best.Pos, f.Pos))) best = g;
        return best;
    }

    Vector2 Scatter(Vector2 around, float spread)
    {
        var p = around + new Vector2(_rng.NextSingle() * 2 - 1, _rng.NextSingle() * 2 - 1) * spread;
        var q = p / (ArenaBounds * FloorScale);
        return q.LengthSquared() > .72f ? p * (.85f / q.Length()) : p;
    }

    // Goods 17 and up, and the orders. True when it was one of them.
    bool SupplyNew(Fighter f, int item)
    {
        switch (item)
        {
            case 17:
                f.Flag = 12;
                Mark(f, 720, 7);
                break;
            case 18: f.Crown = true; break;
            case 19:
                f.Bounty = true;
                Mark(f, 600, 3);
                break;
            case 20:
            {
                var by = NearestOther(f);
                if (by != null) Knockback(by, f, Unit(f.Pos), 4);
                break;
            }
            case 21:
                switch (_rng.Next(4))
                {
                    case 0: Heal(f, (f.MaxHp * 30 + 50) / 100); break;
                    case 1: f.AttackUp = Math.Max(f.AttackUp, 30); break;
                    case 2: Stagger(f, 2); break;
                    default:
                        var by = NearestOther(f);
                        if (by == null) break;
                        if (f.Ailments[0] <= 0) f.Pulse[0] = 1;
                        f.AppliedBy[0] = by;
                        f.Ailments[0] = 4;
                        break;
                }
                break;
            case 22:
                if (Royal==3 || Monster is { Alive: true }) break;
                ReleaseBeast(new Hazard(HazardKind.Beast, _ticks, f.Pos * 1.6f, f.Pos, 0, 0, (BeastKind)_rng.Next(3)));
                break;
            case 23: Maul(f, 15, .3f); break;
            case 24:
                for (int i = 0; i < 4; ++i) Drops.Add(new Drop(i < 2 ? 1 : 0, Scatter(f.Pos, 2.4f), _ticks));
                break;
            case 25:
            {
                var by = NearestOther(f);
                if (by != null) Knockback(by, f, Unit(f.Pos), 2.2f);
                break;
            }
            case 26: break; // The bouquet only stirs the stands.
            case MarkBig: Mark(f, 720, 3); return true;
            case MarkShort: Mark(f, 480, 3); return true;
            case GoadOrder:
                f.Goad = 10;
                OnEvent?.Invoke(f, f, "부추기기", 0);
                return true;
            case GiftOrder:
                for (int i = 0; i < 2; ++i) Drops.Add(new Drop(2, Scatter(Vector2.Zero, 5), _ticks));
                return true;
            case FewerOrder: if (_ticks == 0) _goalShift = -1; return true;
            case MoreOrder: if (_ticks == 0) _goalShift = 1; return true;
            case TwoFewerOrder: if (_ticks == 0) _goalShift = -2; return true;
            case ResetGoalOrder: if (_ticks == 0) _goalShift = 0; return true;
            case PlankOrder: f.Unsteady = true; return true;
            default:
                if (item < StirOrder || item > StirOrder+7) return item is >= ItemKinds and < OrderKinds;
                if (_ticks == 0) Stir((HazardKind)(item - StirOrder));
                return true;
        }
        OnEvent?.Invoke(f, f, item is 17 or 18 ? "후원품" : "함정", item);
        return true;
    }
}

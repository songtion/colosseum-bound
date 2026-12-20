using System;

public sealed partial class Fighter
{
    public static readonly string[] Elements = { "중독", "출혈", "동상", "화상", "감전", "부식" };
    private static readonly string[] ElementRules =
    {
        "4초간 매초 최대 체력의 3% 피해",
        "즉시 22 피해",
        "3초간 민첩 감소: 이동과 공격이 느려진다",
        "2초간 0.5초마다 5 피해",
        "0.65초 기절, 시전 중인 무술·마법 중단",
        "4초간 방어력 20 감소"
    };
    private static readonly (string Name, string Desc)[] Passives =
    {
        ("정화의 발걸음", "체력 30%↓ 상태 정화 후 3초 내 1회 회피"),
        ("사냥 본능", "체력 30%↓ 3초간 모든 공격이 치명타"),
        ("금강불괴", "체력 30%↓ 3초간 받는 피해 45% 감소"),
        ("승전보", "첫 처치 시 최대 체력 22% 회복"),
        ("시간 가속", "체력 30%↓ 3초간 공격과 스킬 충전이 2배 빨라진다"),
        ("흡혈", "체력 30%↓ 4초간 직접 피해의 75% 흡수"),
        ("뿌리내리기", "체력 30%↓ 4초간 밀치기 면역"),
        ("응급 처치", "체력 30%↓ 최대 체력의 18% 회복")
    };

    public int Element { get; private set; }
    public bool Imbued => !HasArt || Fire || Coating >= 0;
    public int WeaponElement => Fire ? 3 : Coating >= 0 ? Coating : Element;
    public string ElementName => Elements[WeaponElement];
    internal int DamageElement { get; set; }
    public string ElementDesc => ElementRules[WeaponElement];
    public int PassiveId { get; private set; }
    public string PassiveName => Passives[PassiveId].Name;
    public string PassiveDesc => Passives[PassiveId].Desc;
    public bool PassiveUsed { get; internal set; }
    public float PassiveTime { get; internal set; }
    public int ArtSeed { get; private set; }
    // Keep the existing random streams intact. Two independent upper bits of
    // the loadout seed decide the two alternative slots, never combat stats.
    public bool HasArt => (ArtSeed & (1<<29)) != 0;
    public bool HasFinisher => (ArtSeed & (1<<30)) != 0;
    public bool PassiveSpent => HasFinisher ? UltUsed : PassiveUsed;
    public string EquippedPassive => HasFinisher ? Ultimate : PassiveName;
    public string EquippedTrigger => HasFinisher ? UltDesc : PassiveDesc;
    public readonly float[] Buildup = new float[Elements.Length];
    public readonly float[] Ailments = new float[Elements.Length];
    internal readonly Fighter[] AppliedBy = new Fighter[Elements.Length];
    internal readonly float[] Pulse = new float[Elements.Length];

    // Draw once per person, independently of stat rolls and combat decisions.
    internal void RollLoadout(Random rng)
    {
        Element = rng.Next(Elements.Length);
        PassiveId = rng.Next(Passives.Length);
        ArtSeed = rng.Next();
    }

    internal void Cleanse()
    {
        Array.Clear(Buildup);
        Array.Clear(Ailments);
        Array.Clear(AppliedBy);
        Array.Clear(Pulse);
    }

    internal bool Active(int id) => PassiveId == id && PassiveTime > 0;
    internal float Tempo => (Ailments[2] > 0 ? .7f : 1) * (Active(4) ? 2 : 1) * GoodsTempo;
}

public sealed partial class Battle
{
    private static void Stagger(Fighter victim, float seconds)
    {
        if (!victim.Alive || (victim.Kind == 1 && victim.UltTimer > 0)) return;
        victim.Stun = Math.Max(victim.Stun, seconds);
        if (!victim.ArtCasting) return;
        victim.ArtCasting = false;
        victim.Windup = 0;
    }

    private void TriggerPassive(Fighter f, bool kill = false)
    {
        if ((!_legacyRules && f.HasFinisher) || f.PassiveUsed || !f.Alive || kill != (f.PassiveId == 3)) return;
        if (!kill && f.Hp * 10 > f.MaxHp * 3) return;
        f.PassiveUsed = true;
        f.PassiveTime = f.PassiveId switch { 3 or 7 => 0, 5 or 6 => 4, _ => 3 };
        OnEvent?.Invoke(f, f, "패시브", f.PassiveId);
        switch (f.PassiveId)
        {
            case 0:
                f.Cleanse();
                f.Stun = 0;
                f.Smoke = Math.Max(f.Smoke, 3);
                break;
            case 3: Heal(f, (f.MaxHp * 22 + 50) / 100); break;
            case 6: f.Push = default; break;
            case 7: Heal(f, (f.MaxHp * 18 + 50) / 100); break;
        }
    }

    private void BuildElement(Fighter source, Fighter target, float amount)
    {
        if ((!_legacyRules && !source.Imbued) || amount <= 0 || (target.Kind == 1 && target.UltTimer > 0)) return;
        int id = _legacyRules ? source.Element : source.WeaponElement;
        target.Buildup[id] += Math.Min(amount, 100);
        if (target.Buildup[id] < 100) return;
        target.Buildup[id] -= 100;
        // Whoever crosses the shared threshold owns subsequent ticks. Refreshing
        // an active poison or fire extends its duration without delaying the next pulse.
        if (target.Ailments[id] <= 0) target.Pulse[id] = id == 0 ? 1 : .5f;
        target.AppliedBy[id] = source;
        target.Ailments[id] = id switch { 0 => 4, 1 => .55f, 2 => 3, 3 => 2, 4 => .65f, _ => 4 };
        OnEvent?.Invoke(source, target, "상태이상", id);
        if (id == 1) StatusDamage(source,target,22,id);
        if (id == 4) Stagger(target, .65f);
    }

    private void StatusDamage(Fighter source,Fighter target,int amount,int element)
    {
        // A poison applied before a fire imbue remains poison when it ticks.
        source.DamageElement=element;
        Damage(source,target,amount,status:true);
    }

    private void TickConditions(Fighter f)
    {
        f.PassiveTime = Math.Max(0, f.PassiveTime - Tick);
        for (int id = 0; id < f.Ailments.Length; ++id)
        {
            f.Buildup[id] = Math.Max(0, f.Buildup[id] - 2 * Tick);
            if (f.Ailments[id] <= 0) continue;
            f.Ailments[id] = Math.Max(0, f.Ailments[id] - Tick);
            if (id is not (0 or 3)) continue;
            f.Pulse[id] -= Tick;
            if (f.Pulse[id] > .0001f) continue;
            f.Pulse[id] += id == 0 ? 1 : .5f;
            int raw = id == 0 ? (f.MaxHp * 3 + 50) / 100 : 5;
            StatusDamage(f.AppliedBy[id],f,raw,id);
            if (!f.Alive || Done) return;
        }
    }

    private int ArtHit(Fighter source, Fighter enemy, float power, float buildup = 48f, float shove = 0f)
    {
        if (Done || !source.Alive || !enemy.Alive || source.Stun > 0) return 0;
        var dir = Unit(enemy.Pos - source.Pos);
        if (Defended(source, enemy, true, dir)) return 0;
        int raw = RollDamage(source, enemy, power, out _);
        int dealt = Damage(source, enemy, raw, buildup);
        if (dealt > 0 && shove > 0) Knockback(source, enemy, dir, shove);
        return dealt;
    }
}

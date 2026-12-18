using System;
using System.Numerics;

public sealed partial class Fighter
{
    // Indices are also used by the combat effects. The seed is independent of
    // stats, so a rare spell never changes the quoted power or chip value.
    private sealed record Art(string Name, string Description, string Motion, float Lead, float Range, float Cooldown);
    private static readonly Art[] Arts =
    {
        new("검기", "직선으로 검기를 날려 최대 3명 관통", "thrust", .34f, 5.6f, 7),
        new("발도", "적 앞으로 파고들며 한 번에 벤다", "riposte", .25f, 4.6f, 6.6f),
        new("파쇄격", "내리쳐 밀어내고 0.55초 기절", "heavy", .48f, 3.05f, 7.2f),
        new("사슬 갈고리", "사슬에 맞은 적을 최대 2m 끌어온다", "thrust", .32f, 5.9f, 6.8f),
        new("폭풍 찌르기", "두 번 찔러 마지막 타격으로 밀친다", "thrust", .28f, 4.1f, 6.7f),
        new("흑철 회오리", "회전하며 주변 최대 3명을 벤다", "spin", .39f, 3.2f, 7.4f),
        new("심장 꿰기", "체력 40% 이하인 적에게 피해 2배", "riposte", .29f, 3.6f, 7),
        new("피의 원반", "왕복 2타로 준 피해의 25% 흡수", "spin", .36f, 5.4f, 7.3f),
        new("연쇄 번개", "3m 이내의 다른 적에게 두 번 전이", "cast", .42f, 5.7f, 7.6f),
        new("서리 송곳", "적 주변 2m에 얼음 가시로 둔화", "cast", .46f, 5.2f, 7.4f),
        new("마녀불", "불꽃 세 갈래로 3회 연속 공격", "cast", .47f, 5.8f, 7.1f),
        new("침묵의 종", "범위 내 적의 기술을 1.8초 지연", "cast", .52f, 4.5f, 7.8f),
        new("가시 장막", "주변 최대 3명을 가시로 밀친다", "spin", .34f, 3.2f, 7.5f),
        new("영혼 수확", "어둠으로 준 피해만큼 체력 회복", "cast", .44f, 4.9f, 7.7f),
        new("낙인", "붉은 인장을 새겨 0.45초 기절", "cast", .32f, 4.75f, 6.9f),
        new("별의 파편", "별 조각을 떨궈 최대 3명 공격", "cast", .45f, 5.9f, 7.6f)
    };
    private static readonly int[][] ArtPools =
    {
        new[] {1, 3, 6, 7},             // 암살자
        new[] {2, 3, 11, 14},           // 성기사
        new[] {4, 5, 8, 9, 15},         // 창병
        new[] {3, 6, 10, 12},           // 도적
        new[] {0, 1, 5, 7},             // 쌍검사
        new[] {0, 2, 8, 11},            // 검사
        new[] {2, 3, 5, 13},            // 광전사
        new[] {8, 9, 10, 11, 12, 13, 14, 15} // 마법사
    };
    public int ArtId { get; private set; }
    public string ArtName => Arts[ArtId].Name;
    public string ArtDesc => Arts[ArtId].Description;
    public string ArtMotion => Arts[ArtId].Motion;
    public float ArtRange => Arts[ArtId].Range;
    public float ArtLead => Arts[ArtId].Lead;
    public float ArtCooldown => Arts[ArtId].Cooldown;
    public float ArtRemaining { get; internal set; }
    public bool ArtCasting { get; internal set; }
    public bool ArtResolving { get; internal set; }

    internal void ResetArt()
    {
        if (!Returning)
        {
            int[] choices = ArtPools[Kind];
            ArtId = choices[(uint)ArtSeed % choices.Length];
        }
        ArtRemaining = 2.45f + ((uint)ArtSeed >> 8) % 111 * .01f;
        ArtCasting = ArtResolving = false;
    }

    internal void TickArt(float dt) => ArtRemaining = Math.Max(0, ArtRemaining - dt);
}

public sealed partial class Battle
{
    private bool TryArt(Fighter f)
    {
        if ((!_legacyRules && !f.HasArt) || f.ArtRemaining > 0 || Vector2.DistanceSquared(f.Pos, f.Target.Pos) > f.ArtRange * f.ArtRange)
            return false;
        f.ArtCasting = true;
        f.SkillAttack = false;
        f.Combo = 0;
        f.Windup = f.ArtLead / _pace;
        f.SwingCd = Math.Max(f.Windup + .16f, .84f / (f.Speed * _pace));
        f.ArtRemaining = f.ArtCooldown;
        ++f.Casts;
        OnEvent?.Invoke(f, f.Target, "스킬", 2);
        return true;
    }

    private void ResolveArt(Fighter f, Fighter target)
    {
        f.ArtCasting = false;
        if (Done || !f.Alive || !target.Alive || f.Stun > 0) return;
        float distance = Vector2.Distance(f.Pos, target.Pos);
        if (distance > f.ArtRange + .65f) return;
        // Combat event listeners use this short window to attach impact effects
        // to the actual victims, including secondary lightning and star strikes.
        f.ArtResolving = true;
        try
        {
            switch (f.ArtId)
            {
                case 1:
                    f.Pos += Unit(target.Pos - f.Pos) * Math.Max(0, distance - 1.2f);
                    Bound(f);
                    ArtHit(f, target, 1.84f, 54f);
                    break;
                case 2:
                    if (ArtHit(f, target, 1.53f, 48f, .72f) > 0 && target.Alive) Stagger(target, .55f);
                    break;
                case 3:
                    if (ArtHit(f, target, 1.38f) > 0 && target.Alive && !target.Active(6)
                        && !(target.Kind == 1 && target.UltTimer > 0) && !Done)
                    {
                        target.Pos += Unit(f.Pos - target.Pos) * Math.Clamp(distance - 1.5f, 0, 2);
                        Bound(target);
                    }
                    break;
                case 4:
                case 7:
                    bool disk = f.ArtId == 7;
                    int damage = ArtHit(f, target, .91f, 26f);
                    if (!Done && f.Alive && f.Stun <= 0 && target.Alive)
                        damage += ArtHit(f, target, .94f, 26f, disk ? 0 : .32f);
                    if (disk && f.Alive) Heal(f, (damage + 2) / 4);
                    break;
                case 6:
                    ArtHit(f, target, target.Hp * 5 <= target.MaxHp * 2 ? 2.62f : 1.31f);
                    break;
                case 10:
                    if (_legacyRules) ArtHit(f, target, 1.53f, 96f);
                    else for (int n=0; n<3 && !Done && f.Alive && target.Alive && f.Stun<=0; n++)
                        ArtHit(f,target,.61f);
                    break;
                case 13:
                    int drain = ArtHit(f, target, 1.19f, 38f);
                    if (f.Alive) Heal(f, drain);
                    break;
                case 14:
                    if (ArtHit(f, target, 1.44f, 65f) > 0 && target.Alive) Stagger(target, .45f);
                    break;
                default:
                    AreaArt(f, target);
                    break;
            }
        }
        finally { f.ArtResolving = false; }
    }

    // Each multi-target cast hits its chosen target first, then up to two
    // distinct opponents. Distance ties use roster order for reproducible saves.
    private void AreaArt(Fighter f, Fighter target)
    {
        int id = f.ArtId;
        Vector2 origin = id is 9 or 11 ? target.Pos : f.Pos;
        Vector2 direction = Unit(target.Pos - f.Pos);
        float range = id switch
        {
            0 => 6.4f, 5 => 3.4f, 8 => 3, 9 => 2, 11 => 2.4f, 12 => 3.35f, _ => 6.1f
        };
        if (id is 5 or 12 or 15 && Vector2.DistanceSquared(origin, target.Pos) > range * range) return;
        int used = 1 << f.Kind;
        for (int hit = 0; hit < 3; hit++)
        {
            if (hit != 0)
            {
                float best = range * range;
                target = null;
                foreach (var g in Fighters)
                {
                    if (!g.Alive || (used & 1 << g.Kind) != 0) continue;
                    Vector2 delta = g.Pos - origin;
                    float dist = delta.LengthSquared();
                    if (dist > best || (dist == best && target != null)) continue;
                    if (id == 0 && (Vector2.Dot(delta, direction) <= 0 ||
                        Math.Abs(Vector2.Dot(delta, Across(direction))) > .625f)) continue;
                    target = g;
                    best = dist;
                }
                if (target == null) break;
            }
            used |= 1 << target.Kind;
            if (id == 8) origin = target.Pos;
            float power = id switch
            {
                0 => hit == 0 ? 1.47f : .86f,
                5 => 1.19f,
                8 => 1.18f - .305f * hit,
                9 => 1.14f,
                11 => 1.07f,
                12 => 1.03f,
                _ => 1.08f
            };
            int dealt = ArtHit(f, target, power, hit == 0 ? 48f : 29f, id == 12 ? 1.12f : 0);
            if (Done || !f.Alive || f.Stun > 0) break;
            if (dealt > 0 && target.Alive)
            {
                if (id == 9) target.Ailments[2] = Math.Max(target.Ailments[2], 1.7f);
                if (id == 11)
                {
                    target.SkillCd = Math.Max(target.SkillCd, 0) + 1.8f;
                    target.ArtRemaining += 1.8f;
                }
            }
        }
    }
}

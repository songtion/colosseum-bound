using System;
using System.Collections.Generic;
using System.Numerics;

public sealed partial class Fighter
{
    // Indices are also used by the combat effects. The seed is independent of
    // stats, so a rare spell never changes the quoted power or chip value.
    // Show is how long the cast effect stays on screen. Rush is the last part of
    // the windup spent closing to Stop metres. Flow is a channel after release.
    private sealed record Art(string Name, string Description, string Motion, float Lead, float Range, float Cooldown,
        float Show = .58f, float Rush = 0, float Stop = 1.25f, float Flow = 0, float Beat = 0);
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
        new("별의 파편", "별 조각을 떨궈 최대 3명 공격", "cast", .45f, 5.9f, 7.6f),
        // 16~: weapon arts and spells added on 12-20.
        new("그림자 걸음", "연기 속에 사라져 등 뒤에서 찌른다", "blink", .30f, 5.2f, 6.9f, .7f),
        new("도약 강타", "뛰어올라 내려찍고 주변 2명까지 휩쓴다", "leap", .62f, 6.0f, 7.6f, .8f, .30f, 2f),
        new("칼날 폭풍", "1초간 돌며 나아가 닿는 적을 계속 벤다", "whirl", .22f, 3.6f, 8.2f, .4f, Flow: 1f, Beat: .2f),
        new("사자 발톱", "공중제비로 내려찍어 0.4초 기절", "flip", .55f, 4.0f, 7.3f, .7f, .22f, 2f),
        new("돌진", "일직선으로 달려 들이받아 멀리 밀친다", "dash", .50f, 6.2f, 7.0f, .6f, .26f, 1.9f),
        new("열의", "제자리에서 다섯 번 연달아 벤다", "flurry", .20f, 2.6f, 7.4f, .4f, Flow: .75f, Beat: .15f),
        new("띄워 베기", "올려쳐 적을 0.8초 공중에 띄운다", "launch", .40f, 3.3f, 7.2f, .7f, .14f, 2f),
        new("환영 베기", "분신과 함께 X자로 두 번 벤다", "riposte", .34f, 3.6f, 7.1f, .7f),
        new("전투의 함성", "주변을 0.5초 기절시키고 4초간 피해 +30%", "roar", .45f, 3.4f, 8.4f, .9f),
        new("방패 강타", "들이받아 밀치고 0.7초 기절", "bash", .34f, 3.2f, 6.6f, .6f, .12f, 1.9f),
        new("용의 발차기", "날아차기로 적을 멀리 날려 보낸다", "kick", .42f, 5.0f, 7.0f, .6f, .20f, 2f),
        new("칼날비", "뒤로 공중제비하며 단검을 부채꼴로 던진다", "backflip", .36f, 4.8f, 7.2f, .7f),
        new("쌍날 투척", "회전하는 날 둘을 던져 2명까지 맞힌다", "throw", .38f, 5.8f, 7.0f, .7f),
        new("번개 창", "던진 창이 터져 주변 3명에게 번개가 튄다", "throw", .44f, 6.0f, 7.5f, .8f),
        new("연속 찌르기", "주변 적을 돌아가며 네 번 찌른다", "jabs", .20f, 3.3f, 7.3f, .4f, Flow: .6f, Beat: .15f),
        new("지진 밟기", "발을 굴러 앞쪽 땅을 가르고 0.35초 기절", "stomp", .50f, 4.4f, 7.6f, .9f),
        new("달빛 참격", "넓은 달빛 검기로 3명 관통, 둔화", "heavy", .50f, 6.2f, 7.6f, .8f),
        new("축복 망치", "빛의 망치가 나선으로 돌며 3명까지 친다", "cast", .40f, 3.4f, 7.4f, .5f),
        new("천벌", "벼락을 내리고 주변 3명에게 빛살이 튄다", "skycall", .50f, 6.0f, 7.8f, .9f),
        new("운석", "0.75초 뒤 운석이 떨어지고 불바닥이 남는다", "skycall", .50f, 6.4f, 8.0f, .5f),
        new("눈보라", "2초간 얼음이 쏟아져 범위 안을 둔화", "skycall", .50f, 6.0f, 8.0f, .5f),
        new("얼음 구슬", "천천히 나아가며 얼음 조각을 뿌리고 터진다", "cast", .42f, 6.0f, 7.8f, .5f),
        new("불의 벽", "적 발밑에 불의 벽을 2.3초간 세운다", "cast", .45f, 5.6f, 7.8f, .5f),
        new("전격 고리", "몸에서 번개 고리가 퍼져 4명까지 밀친다", "roar", .40f, 3.3f, 7.2f, .8f),
        new("불뱀", "불뱀 셋이 솟아 2.5초간 불덩이를 쏜다", "cast", .45f, 5.8f, 8.0f, .5f),
        new("혜성 광선", "무릎 꿇고 1.1초간 광선을 내뿜는다", "kneel", .50f, 6.6f, 8.4f, .4f, Flow: 1.1f, Beat: .22f),
        new("뼈 창", "뼈 창이 일직선으로 3명 관통", "cast", .36f, 6.2f, 7.0f, .7f),
        new("뼈 감옥", "뼈 기둥으로 1.8초간 가둔다", "cast", .42f, 5.6f, 7.8f, 2f),
        new("독 고리", "독 고리를 퍼뜨리고 2초간 독 안개를 남긴다", "spin", .40f, 3.4f, 7.6f, .8f),
        new("회오리바람", "구불구불 나아가는 회오리가 3명을 날린다", "cast", .42f, 6.0f, 7.6f, .5f),
        new("순간이동", "적 너머로 번쩍 이동하며 벼락을 꽂는다", "blink", .30f, 6.0f, 7.4f, .8f),
        new("화산", "적 발밑이 1.7초간 터지며 용암이 솟는다", "skycall", .50f, 5.8f, 8.0f, .5f)
    };
    private static readonly int[][] ArtPools =
    {
        new[] {1, 3, 6, 7, 16, 23, 26, 42},             // 암살자
        new[] {2, 3, 11, 14, 19, 20, 21, 25, 31, 33, 34}, // 성기사
        new[] {4, 5, 8, 9, 15, 17, 20, 29, 30, 45},     // 창병
        new[] {3, 6, 10, 12, 16, 21, 26, 27, 44},       // 도적
        new[] {0, 1, 5, 7, 18, 21, 22, 28},             // 쌍검사
        new[] {0, 2, 8, 11, 17, 22, 23, 32},            // 검사
        new[] {2, 3, 5, 13, 17, 18, 19, 24, 28, 31},    // 광전사
        new[] {8, 9, 10, 11, 12, 13, 14, 15, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47} // 마법사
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
    public const int ArtCount = 48;
    public float ArtShow => Arts[ArtId].Show;
    internal float ArtRush => Arts[ArtId].Rush;
    internal float ArtStop => Arts[ArtId].Stop;
    public float ArtFlowSpan => Arts[ArtId].Flow;
    internal float ArtBeatSpan => Arts[ArtId].Beat;
    // A channelled art: seconds left, the direction it was released in.
    public float ArtFlow { get; internal set; }
    public Vector2 ArtDir { get; internal set; }
    internal float ArtBeat;
    internal int ArtStep;
    public float Fury { get; internal set; }
    public float Cage { get; internal set; }

    internal void ResetArt()
    {
        if (!Returning)
        {
            int[] choices = ArtPools[Kind];
            ArtId = choices[(uint)ArtSeed % choices.Length];
        }
        ArtRemaining = 2.45f + ((uint)ArtSeed >> 8) % 111 * .01f;
        ArtCasting = ArtResolving = false;
        ArtFlow = ArtBeat = Fury = Cage = 0;
        ArtStep = 0;
    }

    // Showcase hook for the --checkpoint-probe=arts screenshots only.
    internal void ForceArt(int id)
    {
        if (id < 0) { ArtSeed &= ~(1 << 29); return; }
        ArtSeed |= 1 << 29;
        ArtId = id;
        ArtRemaining = 1.2f;
    }
    internal static int ArtUser(int id) => Array.FindIndex(ArtPools, pool => Array.IndexOf(pool, id) >= 0);

    internal void TickArt(float dt)
    {
        ArtRemaining = Math.Max(0, ArtRemaining - dt);
        Fury = Math.Max(0, Fury - dt);
        Cage = Math.Max(0, Cage - dt);
    }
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
        if (f.ArtRush > 0) f.Velocity = default;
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
                case >= 16:
                    ResolveNewArt(f, target, Unit(target.Pos - f.Pos));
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

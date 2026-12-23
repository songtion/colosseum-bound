using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

// Positions use the arena floor's X and Z axes, in metres. No rendering or betting state here.
public sealed partial class Fighter
{
    internal sealed record Role(string Job, string Weapon, string Skill, string SkillDesc,
        int Hp, int Attack, int Defense, float Speed, float Move, float Reach,
        int Crit, int Dodge, int Parry, float Windup, float Cooldown);

    internal readonly Role Class;
    public int Kind { get; }
    public string Name { get; internal set; }
    public string Species { get; internal set; }
    // Index into FighterLooks.All, or -1 for the classic human or kin model.
    public int Look { get; internal set; } = -1;
    public bool Human => Species=="인간";
    public string Profile => Species=="엘프" ? "엘프 · 노예 출신" : Species;
    public string Job => Class.Job;
    public string Weapon => Class.Weapon;
    public string Skill => Class.Skill;
    public string SkillDesc => Class.SkillDesc;
    private static readonly (string Name, string Trigger)[] Finishers =
    {
        ("사신의 낫", "내 체력 40%↓ 적 30%↓ 처형 시 25% 회복"),
        ("기적의 성벽", "치명상 시 65% 확률로 체력 1 생존, 3초 무적"),
        ("낙성창", "체력 25%↓ 관통창, 체력 30% 이하 적 처형"),
        ("목숨 훔치기", "치명상 시 60% 회피 후 적 최대 체력 25% 흡수"),
        ("사생결단", "체력 25%↓ 6연타. 패링 시 중단"),
        ("무결검", "체력 30%↓ 근접 공격을 패링하고 5배 반격"),
        ("핏빛 광기", "체력 20%↓ 3초간 공격 2배속, 피해 전부 흡수"),
        ("파멸의 운석", "체력 25%↓ 광역 운석. 25% 확률로 2배 피해")
    };
    public string Ultimate => Finishers[Kind].Name;
    public string UltDesc => Finishers[Kind].Trigger;
    public bool UltUsed { get; internal set; }
    public string Personality { get; private set; }
    public string PersonalityDesc { get; private set; }
    internal int TemperIndex=>Battle.TemperIndex(Personality);
    int _maxHp;
    public int MaxHp => _maxHp + _strHp;
    public int Hp { get; internal set; }
    public bool Alive => Hp > 0;
    public bool Fallen { get; internal set; }
    public bool Returning { get; internal set; }
    // Matches this fighter has walked out of alive. Shown as a Roman numeral.
    public int Survived { get; internal set; }
    public bool Fire { get; internal set; }
    public bool Shield { get; internal set; }
    private int _baseAttack, _baseDefense;
    // A rare fighter with overwhelming stats. Kept for as long as they survive.
    public bool Legend { get; private set; }
    // Health on walking in, so the next day knows how much this match cost.
    private int _entryHp;
    // 0 legend, 1 monster, 2 strong, 3 ordinary, 4 weak, 5 feeble, 6 trash.
    public static readonly string[] TierNames = { "전설급", "괴물", "강자", "보통", "약골", "허접", "쓰레기" };
    public int Tier { get; private set; } = 3;
    static readonly float[] TierScale = { 1, 1.42f, 1.2f, 1, .86f, .7f, .52f };
    internal void SetTier(int tier)
    {
        if (tier == 0) { MakeLegend(); return; }
        Tier = tier;
        float s = TierScale[tier];
        if (s == 1) return;
        Hp = _maxHp = Math.Max(30, (int)MathF.Round(_maxHp * s));
        _baseAttack = Math.Max(3, (int)MathF.Round(_baseAttack * s));
        _baseDefense = Math.Max(0, _baseDefense + (int)MathF.Round((s - 1) * 25));
        _speed = MathF.Round(_speed * (1 + (s - 1) * .4f) * 100) / 100f;
        _move = MathF.Round(_move * (1 + (s - 1) * .25f) * 100) / 100f;
        _crit = Math.Max(0, _crit * s);
        _parry = Math.Max(0, _parry * s);
        _dodge = Math.Max(0, _dodge * s);
    }
    internal void MakeLegend()
    {
        Legend = true;
        Tier = 0;
        Hp = _maxHp = (_maxHp * 17 + 5) / 10;
        _baseAttack = (_baseAttack * 3 + 1) / 2;
        _baseDefense += 10;
        _speed = MathF.Round(_speed * 120) / 100f;
        _move = MathF.Round(_move * 112) / 100f;
        _crit += .12f;
        _parry += .08f;
        _dodge += .08f;
    }
    public int Attack => (Fire ? (_baseAttack * 14 + 5) / 10 : _baseAttack) * (100 + AttackUp) / 100;
    public int Defense => ModifiedDefense(_baseDefense + (Shield ? 35 : 0) - (Ailments[5] > 0 ? 20 : 0) - (Frenzy ? 15 : 0));
    float _speed, _move, _dodge, _parry, _crit;
    // Combat reads the rolled stats plus the 힘/민첩/지능 points from goods and luck.
    public float Speed => _speed + AgiBonus * .033f;
    public float MoveSpeed => _move + AgiBonus * .17f;
    public float Reach => Class.Reach + MathF.Min(1, IntBonus * .125f);
    public float Dodge => _dodge + AgiBonus * .0055f;
    public float Parry => _parry + StrBonus * .0125f;
    public float Crit => _crit + IntBonus * .00625f;
    // WC3-style attributes. Each point of a bonus is a fixed bundle of the stats below:
    // 힘 = 체력 5 · 패링 1.25%p, 민첩 = 공속 .033 · 회피 .55%p · 이속 .17, 지능 = 치명 .625%p · 사거리 .125.
    public int Strength => (int)MathF.Round(MaxHp / 10f + Parry * 40);
    public int Agility => (int)MathF.Round(Speed * 10 + Dodge * 60 + MoveSpeed * 2);
    // Reach caps at +1m. Keep each earned point visible beyond that cap.
    public int Intellect => (int)MathF.Round(Crit * 80 + Reach * 4 +
        .5f * Math.Min(CardIntellect,Math.Max(0,IntBonus-8)));
    // False on days an older save played before goods and luck were attribute points.
    internal bool AttrRules = true;
    public float StrBonus => AttrRules ? CardStrength + (Guard ? 10 : 0) + (Flag > 0 ? 10 : 0) + Luck * .5f : 0;
    public float AgiBonus => AttrRules ? CardAgility + (Haste > 0 ? 10 : 0) + (Frenzy ? 9 : 0) + (Flag > 0 ? 10 : 0)
        + (Relic == Battle.RelicStart + 6 ? 12 : 0) + Luck * .5f : 0;
    public float IntBonus => AttrRules ? CardIntellect + Luck * .5f : 0;
    int _strHp;
    // 힘 points raise current health with the maximum and take it back when they end.
    internal void SyncStrength()
    {
        int now = (int)MathF.Round(StrBonus * 5);
        if (now != _strHp)
        {
            if (now > _strHp && Hp > 0) Hp += now - _strHp;
            _strHp = now;
        }
        if (Hp > MaxHp) Hp = MaxHp;
    }
    // WC3-style attack/armour types: 힘 > 민첩 > 지능 > 힘. Kind is the class index.
    public static readonly string[] Groups = { "힘", "민첩", "지능" };
    public static readonly string[] AttackTypes = { "강타", "관통", "마법" };
    public static readonly string[] ArmorTypes = { "중갑", "경갑", "천옷" };
    public int Group => Kind switch { 1 or 5 or 6 => 0, 2 or 3 or 4 => 1, _ => 2 };
    public string TypeLabel => AttackTypes[Group] + "/" + ArmorTypes[Group];
    // 1 when this fighter's attacks beat the other's armour, -1 when they are resisted.
    public int Edge(Fighter g) => (g.Group - Group + 3) % 3 == 1 ? 1 : (Group - g.Group + 3) % 3 == 1 ? -1 : 0;
    public float Matchup(Fighter g) => Edge(g) switch { 1 => 1.2f, -1 => .85f, _ => 1f };
    // Fortune on the backed fighter for one match: half a point of 힘, 민첩 and 지능 each
    // (older days: half a point of dodge, parry and critical chance each).
    public int Luck { get; private set; }
    internal void Favor(int points)
    {
        if (!AttrRules)
        {
            float d = (points - Luck) * .005f;
            _crit += d; _dodge += d; _parry += d;
        }
        Luck = points;
        SyncStrength();
    }
    public float Cooldown => Class.Cooldown;
    public int Power { get; internal set; }
    public int Chip { get; internal set; }
    // Price in quarters from the tiered book; 0 before tiers, when the chip table prices.
    public int OddsQ { get; internal set; }
    public Vector2 Pos { get; internal set; }
    public int Kills, Hits, Assists, Dodges, Parries, Casts;
    public Fighter Target { get; internal set; }

    internal Vector2 Velocity, Push, PreviousPos;
    internal int Side, Combo;
    internal float Think, Stun, SwingCd, SkillCd, Windup, Smoke;
    internal bool SkillAttack, UltCasting;
    internal float UltTimer;
    internal readonly float[] Received = new float[8];
    internal readonly int[] HitOrder = new int[8];

    internal Fighter(int kind, Role role, string name, string species, (string Label, string Desc) temper, Random rng)
    {
        Kind = kind;
        Class = role;
        Name = name;
        Species = species;
        (Personality, PersonalityDesc) = temper;
        int Roll(int value) => (int)MathF.Round(value * (.89f + .22f * rng.NextSingle()));
        float Chance(int value) => value == 0 ? 0 : (value + rng.Next(-2, 3)) * .01f;
        Hp = _maxHp = Roll(role.Hp);
        _baseAttack = Roll(role.Attack);
        _baseDefense = Roll(role.Defense);
        _speed = Roll((int)MathF.Round(100 * role.Speed)) / 100f;
        _move = Roll((int)MathF.Round(100 * role.Move)) / 100f;
        _crit = Chance(role.Crit);
        _parry = Chance(role.Parry);
        _dodge = Chance(role.Dodge);
    }

    // Heal rules by era: 0 the old 30% top-up, 1 a full heal (briefly, on
    // 12-18), 2 three quarters of yesterday's loss but never under half health.
    internal void Enter(Vector2 slot, bool returning, Random rng, int healRule)
    {
        Returning = returning;
        if(CardStrength>0 && Hp>0)Hp=Math.Max(1,Hp-CardStrength*5);
        CardStrength=CardAgility=CardIntellect=0;
        Favor(0);
        ClearGoods();
        ClearMarks();
        SyncStrength();
        if (returning)
        {
            ++Survived;
            Hp = healRule switch
            {
                1 => MaxHp,
                2 => Math.Min(MaxHp, Math.Max(Hp + (Math.Max(0, _entryHp - Hp) * 3 + 3) / 4, (MaxHp + 1) / 2)),
                _ => Math.Min(MaxHp, Hp + (MaxHp * 3 + 5) / 10)
            };
        }
        _entryHp = Hp;
        Fallen = Fire = Shield = SkillAttack = UltUsed = UltCasting = false;
        PassiveUsed = false;
        PassiveTime = 0;
        Cleanse();
        ResetArt();
        UltTimer = 0;
        Pos = slot;
        Target = null;
        Velocity = Push = Vector2.Zero;
        Kills = Hits = Assists = Dodges = Parries = Casts = Combo = 0;
        Think = Stun = Windup = Smoke = 0;
        Side = rng.Next(2) == 0 ? -1 : 1;
        SwingCd = .15f + .3f * rng.NextSingle();
        SkillCd = Kind == 5 ? 0 : 1.7f + 2.5f * rng.NextSingle();
        Array.Fill(Received, float.NegativeInfinity);
        Array.Clear(HitOrder);
        // The book prices only visible starting stats. Never reprice a live bet.
        PriceStats();
    }
    internal void PriceStats()
    {
        Power = (int)MathF.Round(.082f * Hp + 1.45f * Attack + .67f * Defense + 13 * Speed
            + 32 * Crit + 40 * Dodge + 30 * Parry + MoveSpeed + 4 * Reach);
    }
}

public sealed partial class Battle
{
    public sealed record Pickup(int Day, int Tick, int Kind, int Item);
    public sealed record State(int Seed, int Day, int Ticks, double Pending, Pickup[] Pickups)
    {
        public Fighter.Mould Recalled {get;init;}
        // Absent in saves from the smaller, five-ability arena.
        public int CompactDay { get; init; }
        public int CompactTick { get; init; }
        // First day on which survivors return at full health. Absent in older saves.
        public int HealDay { get; init; }
        // First day of the 75% heal and of legends. Absent in older saves.
        public int RuleDay { get; init; }
        // First day of the seven tiers. Absent in older saves.
        public int TierDay { get; init; }
        // First day of the easier arena: four or three walk out, a lone
        // survivor only now and then, an incident about every third day.
        public int EasyDay { get; init; }
        // First day of class matchups (×1.2 / ×0.85). Absent in older saves.
        public int MatchupDay { get; init; }
        // First day on which goods and luck give 힘/민첩/지능 points. Absent in older saves.
        public int AttrDay { get; init; }
        public int OrderVersion { get; init; }
        public DayPlan[] Plans { get; init; }
    }

    private static readonly Fighter.Role[] Classes =
    {
        // HP, attack, damage reduction %, attacks/s, speed, reach, critical %, dodge %, parry %, windup, skill interval.
        new("암살자", "역수 단도", "그림자 칼", "약한 적의 등 뒤를 찌른다. 패링 불가.", 200, 11, 5, 1.05f, 3.4f, 2.40f, 20, 13, 7, .24f, 5.1f),
        new("성기사", "황금 망치", "심판의 망치", "돌진해 적을 밀치고 잠시 기절시킨다.", 225, 17, 17, .69f, 2.2f, 2.65f, 7, 3, 12, .45f, 6.5f),
        new("창병", "장창", "관통창", "창끝까지 일직선으로 적을 꿰뚫는다.", 195, 11, 7, 1.10f, 2.8f, 3.65f, 10, 7, 10, .28f, 5.6f),
        new("도적", "곡도", "연막탄", "베고 빠진 뒤 1.5초 내 첫 공격을 피한다.", 185, 10, 4, 1.13f, 3.3f, 2.40f, 14, 24, 7, .23f, 5.3f),
        new("쌍검사", "쌍검", "난무", "세 번 연속 벤다. 패링당하면 중단된다.", 212, 8, 6, 1.52f, 3.1f, 2.50f, 12, 10, 8, .22f, 5.2f),
        new("검사", "장검", "반격", "정면 근접 공격을 패링하면 즉시 반격한다.", 200, 12, 9, .90f, 2.8f, 2.65f, 11, 5, 28, .30f, 1.3f),
        new("광전사", "양날도끼", "회전 베기", "주변을 벤다. 체력이 낮을수록 더 빨리 벤다.", 210, 17, 6, .73f, 2.8f, 2.70f, 13, 5, 4, .4f, 5.5f),
        new("마법사", "수정 지팡이", "별똥별", "목표 지점 주위의 적을 함께 공격한다.", 170, 13, 3, .85f, 2.3f, 5.30f, 9, 8, 0, .43f, 4.7f)
    };
    private static readonly string[][] Names =
    {
        new[] { "이드", "진", "릴리", "나딘" }, new[] { "테오", "로건", "바론", "카를" },
        new[] { "벨라", "리나", "미르", "니아" }, new[] { "케인", "시온", "루카", "제드" },
        new[] { "세나", "라비", "린", "아린" }, new[] { "카이", "레온", "이안", "에단" },
        new[] { "단테", "락", "라그", "하칸" }, new[] { "페이", "타샤", "루나", "나린" }
    };
    private static readonly string[] Kin = {"흑표범 수인","드워프","엘프","고블린","여우 수인","해골","오크","다크 엘프"};
    private static readonly string[][] KinNames =
    {
        new[] {"녹스","사브","샤르","바스"}, new[] {"브론","볼딘","가룸","토르딘"},
        new[] {"아엘","엘린","리스","실피"}, new[] {"직스","킥","토그","스닉"},
        new[] {"로카","루호","단비","아카"}, new[] {"본","그림","라스","페일"},
        new[] {"그롬","우르","바르크","가로크"}, new[] {"네라","녹티","세릴","벨라스"}
    };
    private static readonly (string Label, string Desc)[] Tempers =
    {
        ("호전적", "가까운 적에게 깊이 파고든다."),
        ("집요함", "한 번 정한 목표를 오래 쫓는다."),
        ("신중함", "여럿이 모인 곳을 피한다."),
        ("냉혹함", "체력이 낮은 적을 먼저 노린다."),
        ("도전적", "강한 상대부터 노린다."),
        ("앙심", "자신을 때린 적을 쫓는다."),
        ("소심함", "최대한 멀리서 싸운다."),
        ("변덕", "공격 대상을 자주 바꾼다.")
    };
    internal static int TemperIndex(string label)=>Array.FindIndex(Tempers,t=>t.Label==label);
    public static readonly Vector2 ArenaBounds = new(12.8f,7.15f);
    Vector2 ArenaEdge => _legacyRules ? new(10.4f,5.55f) : ArenaBounds * FloorScale;
    bool _legacyRules;
    int _compactDay=1, _compactTick;
    private static readonly Vector2[] Slots =
    {
        new(-7.45f, -2.45f), new(-3.25f, -4.35f), new(3.25f, -4.35f), new(7.45f, -2.45f),
        new(-8.38f, 2.12f), new(-3.12f, 4.82f), new(3.12f, 4.82f), new(8.38f, 2.12f)
    };

    public List<Fighter> Fighters { get; } = new(8);
    public int Day { get; private set; } = 1;
    // Prices use the advertised count even if a bottle changes the cutoff at the gate.
    public int OpeningGoal { get; private set; }
    public int Goal => Royal == 1 ? 1 : Math.Clamp(OpeningGoal + _goalShift, 1, 4);
    // How many walk out is drawn per day from the seed: 4 at 39%, 3 at 33%,
    // 2 at 22%, 1 at 6% (the owner's 35/30/20/5, scaled to a whole). The
    // first day always lets four out.
    public static readonly int[] GoalOdds = { 39, 33, 22, 6 };
    public int GoalOn(int day)
    {
        if (day < _easyDay) return (day & 1) == 1 ? 3 : 2;
        return StandardGoal(_seed,day);
    }
    internal static int StandardGoal(int seed,int day)
    {
        if (day == 1) return 4;
        int r = new Random(unchecked(seed * 17 + day * 0x3b9aca07) ^ 0x1f3d5b79).Next(100);
        for (int i = 0; i < GoalOdds.Length; ++i) if ((r -= GoalOdds[i]) < 0) return 4 - i;
        return 4;
    }
    public int Alive { get; private set; }
    public bool Done => Alive == Goal;
    public float Time => _ticks / 60f;
    public Action<Fighter, Fighter, string, int> OnEvent;
    private readonly int _seed;
    private readonly List<Pickup> _pickups = new();
    private readonly Random _rng;
    private readonly Random _appearance;
    private readonly Random _loadouts;
    private readonly int[] _order = { 0, 1, 2, 3, 4, 5, 6, 7 };
    private const float Tick = 1f / 60f;
    private const float PushDecay = .81f;
    private const double TickTolerance = 1e-7;
    private double _pending;
    private int _ticks, _strikeId;
    private float _pace;
    private Vector2 _bounds;

    public Battle(int seed) : this(seed, 1, 1, 1) { }
    // Day one is populated here, before a restore can set anything else.
    private Battle(int seed, int ruleDay, int tierDay, int easyDay)
    {
        _easyDay = easyDay;
        _ruleDay = ruleDay;
        _tierDay = tierDay;
        _seed = seed;
        _rng = new Random(seed);
        _appearance = new Random(seed ^ 0x71268);
        _loadouts = new Random(seed ^ 0x3ec1a979);
        Populate();
    }

    // Pickups and card bonuses alter the simulation at tick boundaries. Replaying them
    // also reconstructs the AI, all random streams and returning fighters.
    public State Capture() => new(_seed, Day, _ticks, _pending, _pickups.ToArray())
        { CompactDay=_compactDay, CompactTick=_compactTick, HealDay=_healDay, RuleDay=_ruleDay, TierDay=_tierDay, EasyDay=_easyDay, MatchupDay=_matchupDay, AttrDay=_attrDay,
            Recalled=Recalled, OrderVersion=1, Plans=_plans.Count==0 ? null : _plans.ToArray() };
    // Survivors used to come back with 30% of their health restored. Days
    // already played in an older save replay that way; later days heal fully.
    int _healDay = 1, _ruleDay = 1, _tierDay = 1, _easyDay = 1, _matchupDay = 1, _attrDay = 1;

    // Reconstruct old results with the exact rules that earned them. Migrate at
    // a recorded tick so a second save/reload follows the same path.
    void FinishLegacyReplay()
    {
        if (!_legacyRules || Day!=_compactDay || _ticks!=_compactTick) return;
        _legacyRules=false;
        foreach(var f in Fighters)
        {
            if (!f.HasArt && f.ArtCasting)
            {
                f.ArtCasting=false;
                f.Windup=0;
            }
            if (f.HasFinisher)
            {
                f.UltUsed |= f.PassiveUsed;
                if (f.Active(0)) f.Smoke=0;
                f.PassiveTime=0;
            }
            else
            {
                f.PassiveUsed |= f.UltUsed;
                if (f.UltCasting) f.Windup=0;
                f.UltCasting=false;
                f.UltTimer=0;
            }
        }
    }

    // Eight contracts of up to four days with up to four bouts each.
    const int MaxReplayBouts=128;
    public static Battle Restore(State state)
    {
        // Generous bounds above a full run, including long or heavily sponsored matches.
        const int maxTicks = 60 * 300;
        if (state is null || state.Day is < 1 or > MaxReplayBouts || state.Ticks is < 0 or > maxTicks ||
            state.Pickups is null or { Length: > 8192 } || !double.IsFinite(state.Pending) ||
            state.Pending < -TickTolerance || state.Pending > (double)float.MaxValue * 60)
            throw new InvalidDataException("Invalid battle checkpoint.");

        if (state.CompactDay<0 || state.CompactDay>state.Day || state.CompactTick is <0 or >maxTicks
            || (state.CompactDay==state.Day && state.CompactTick>state.Ticks))
            throw new InvalidDataException("Invalid rule transition.");
        var battle = new Battle(state.Seed, state.RuleDay is >= 1 ? state.RuleDay : state.Day + 1,
            state.TierDay is >= 1 ? state.TierDay : state.Day + 1,
            state.EasyDay is >= 1 ? state.EasyDay : state.Day + 1)
        {
            _compactDay=state.CompactDay==0 ? state.Day : state.CompactDay,
            _compactTick=state.CompactDay==0 ? state.Ticks : state.CompactTick,
            _healDay=state.HealDay is >= 1 ? state.HealDay : state.Day + 1,
            _matchupDay=state.MatchupDay is >= 1 ? state.MatchupDay : state.Day + 1,
            _attrDay=state.AttrDay is >= 1 ? state.AttrDay : state.Day + 1
        };
        battle.Recall(state.Recalled);
        battle.ReadPlans(state);
        // Day one was populated before the save's rule days were known.
        foreach (var f in battle.Fighters) f.AttrRules = Attributes && battle.Day >= battle._attrDay;
        battle._legacyRules=battle._compactDay>1 || battle._compactTick>0;
        void ReplayTo(int day, int tick)
        {
            if (day < battle.Day || day > state.Day || tick is < 0 or > maxTicks ||
                (day == state.Day && tick > state.Ticks))
                throw new InvalidDataException("Invalid battle timeline.");
            while (battle.Day < day)
            {
                while (!battle.Done && battle._ticks < maxTicks) battle.Advance();
                if (!battle.Done) throw new InvalidDataException("Battle replay timed out.");
                battle.FinishLegacyReplay();
                battle.NextDay();
            }
            while (!battle.Done && battle._ticks < tick) battle.Advance();
            if (battle._ticks != tick) throw new InvalidDataException("Unreachable battle tick.");
        }

        foreach (var p in state.Pickups)
        {
            if (p == null) throw new InvalidDataException("Missing pickup.");
            ReplayTo(p.Day, p.Tick);
            var target = battle.Fighters.Find(f => f.Kind == p.Kind);
            if(p.Item>=GrowthOrder)
            {
                battle.ApplyGrowth(target,p.Item-GrowthOrder);
                continue;
            }
            if (p.Item > FavorItem)
            {
                if (p.Tick != 0 || p.Item > FavorItem + MaxFavor || target == null || target.Luck > 0)
                    throw new InvalidDataException("Impossible favor.");
                battle.Bless(target, p.Item - FavorItem);
                continue;
            }
            int order = state.OrderVersion==0 && p.Item is >=30 and <=34 ? p.Item+20 : p.Item;
            if (battle.Done || target?.Alive != true || order is < 0 or >= OrderKinds ||
                (state.OrderVersion==0 && p.Item>=48) || !battle.CanReceive(target,order))
                throw new InvalidDataException("Impossible pickup.");
            battle.Give(target, order);
        }
        ReplayTo(state.Day, state.Ticks);
        battle.FinishLegacyReplay();
        if(battle._legacyRules)throw new InvalidDataException("Invalid rule transition.");
        // Step stops consuming ticks as soon as the match ends. The final
        // frame can leave more than a whole tick pending only in that case.
        if ((!battle.Done && state.Pending >= 1 - TickTolerance) || (state.Ticks == 0 && state.Pending < 0))
            throw new InvalidDataException("Invalid fractional battle time.");
        battle._pending = state.Pending;
        return battle;
    }

    // About one day in seven, one newcomer is a legend. Hashed from the seed and
    // day so that no random stream shifts. -1 means no legend today.
    public const int LegendOdds = 15;
    int LegendKind()
    {
        uint h = (uint)_seed * 2654435761u ^ (uint)Day * 2246822519u;
        h ^= h >> 15; h *= 2246822507u; h ^= h >> 13;
        return h % 100 < LegendOdds ? (int)(h / 100 % 8) : -1;
    }

    // About a third of days are close: everyone new is ordinary give or take a
    // step. The rest put one or two clear favourites and one or two clear
    // underdogs among otherwise ordinary newcomers. Hashed from the seed and day, so no
    // random stream of the simulation shifts. Survivors keep their tier.
    public const int CloseDays = 35;
    // Survival measured against the day's average power (simulated 12-18),
    // paid back at about 1.2 times the stake on average whatever the tier.
    public const float BookReturn = 1.2f;
    // Extra return for long shots, 0 turns it off. The survival part of a price stops at x6.
    public const int SurvivalCap = 24;
    public static float LongBoost = 0;
    // Off only in balance runs, to compare against the untyped rules.
    public static bool Matchups = true, Attributes = true;
    public bool MatchupsOn => Matchups && Day >= _matchupDay;
    int Price(float lead)
    {
        // Fitted per number of survivors (four, three and one re-simulated 12-19).
        float z = Goal switch
        {
            4 => .009f + .0517f * lead,
            3 => -.547f + .0551f * lead,
            1 => -2.267f + .0703f * lead,
            _ => -1.216f + .062f * lead
        };
        float p = 1 / (1 + MathF.Exp(-z));
        // Below an even chance the return grows with the square of the shortfall, so the
        // weaker the pick the faster the price climbs (x1 at 50%, x1.32 at 30%, x2.28 at 10%).
        float gap = MathF.Max(0, (.5f - p) / .5f);
        float ret = BookReturn * (1 + 2 * LongBoost * gap * gap);
        return Math.Clamp((int)MathF.Round(4 * ret / p), 5, SurvivalCap);
    }
    int[] DayTiers(Fighter[] previous)
    {
        var dice = new Random(unchecked(_seed * 31 + Day * 0x2c1b3c6d) ^ 0x5bd1e995);
        var fresh = new List<int>();
        for (int k = 0; k < 8; ++k) if (k==_freed || previous[k] is not { Alive: true }) fresh.Add(k);
        var tiers = new int[8];
        Array.Fill(tiers, 3);
        int Mild() { int r = dice.Next(100); return r < 15 ? 2 : r < 85 ? 3 : 4; }
        if (dice.Next(100) < CloseDays)
        {
            foreach (int k in fresh) tiers[k] = Mild();
            return tiers;
        }
        for (int i = fresh.Count - 1; i > 0; --i) { int j = dice.Next(i + 1); (fresh[i], fresh[j]) = (fresh[j], fresh[i]); }
        int strong = 1 + (dice.Next(100) < 35 ? 1 : 0), weak = 1 + (dice.Next(100) < 40 ? 1 : 0);
        for (int i = 0; i < fresh.Count; ++i)
        {
            int r = dice.Next(100);
            tiers[fresh[i]] = i < strong ? (r < 12 ? 0 : r < 52 ? 1 : 2)
                : i < strong + weak ? (r < 25 ? 6 : r < 65 ? 5 : 4)
                : 3;
        }
        return tiers;
    }

    public void NextDay()
    {
        if (!Done) return;
        ++Day;
        Populate();
    }

    private void Populate()
    {
        var previous = new Fighter[8];
        foreach (var f in Fighters)
        {
            previous[f.Kind] = f;
            _fallenNames[f.Kind]=f.Alive?null:f.Name;
        }
        Fighters.Clear();
        Alive = 8;
        _pending = _ticks = _strikeId = 0;
        Zones.Clear();
        ResetRecords();
        BeginPlan();
        OpeningGoal = Royal==1 ? 1 : GoalOn(Day);
        _inbox.Clear();
        if (Day != 1) _rng.Shuffle(_order);
        var tiers = Day >= _tierDay ? DayTiers(previous) : null;
        for (int i = 0; i < 8; ++i)
        {
            int kind = _order[i];
            var f = previous[kind];
            bool returning = kind != _freed && f != null && f.Alive;
            if (!returning)
            {
                // This draw is independent of combat and stats.
                bool variant = Day==1 ? kind is 1 or 2 or 3 or 6 || _appearance.Next(2)==0
                    : _appearance.Next(100)<58;
                var names = variant ? KinNames[kind] : Names[kind];
                string name;
                do name = names[_appearance.Next(names.Length)]; while (name == f?.Name);
                f = new Fighter(kind, Classes[kind], name, variant?Kin[kind]:"인간", Tempers[_rng.Next(Tempers.Length)], _rng);
                int look = FighterLooks.Pick(_seed, Day, kind);
                if (look >= 0)
                {
                    f.Look = look;
                    f.Species = FighterLooks.All[look].Species;
                    f.Name = FighterLooks.NameFor(_seed, Day, kind, look, previous[kind]?.Name);
                }
                f.RollLoadout(_loadouts);
                if (tiers != null) f.SetTier(tiers[kind]);
                else if (Day >= _ruleDay && kind == LegendKind()) f.MakeLegend();
            }
            f.Enter(Slots[i], returning, _rng, Day >= _ruleDay ? 2 : Day >= _healDay ? 1 : 0);
            f.AttrRules = Attributes && Day >= _attrDay;
            Fighters.Add(f);
            f.EnterPlan(Day,Royal,Coerced==kind,_seed);
        }
        PriceField(tiers!=null);
        PlanHazard();
    }

    // Recorded with the pickups so that a replay tilts the same fighter by the same amount.
    public const int FavorItem = 100, MaxFavor = 40;
    public void Bless(Fighter f, int points)
    {
        if (Done || _ticks != 0 || f == null || !Fighters.Contains(f) || f.Luck > 0 || points <= 0) return;
        points = Math.Min(points, MaxFavor);
        if (Outbox != null) { Outbox(f.Kind, FavorItem + points); return; }
        _pickups.Add(new Pickup(Day, 0, f.Kind, FavorItem + points));
        f.Favor(points);
    }

    public void Give(Fighter f, int item)
    {
        if (!CanReceive(f,item) || !Fighters.Contains(f)) return;
        if (Outbox != null) { Outbox(f.Kind, item); return; }
        _pickups.Add(new Pickup(Day, _ticks, f.Kind, item));
        if (item < ItemKinds)
        {
            ++Picked[f.Kind];
            OnDelivery?.Invoke(f, item, thrower, true);
        }
        Supply(f, item);
        if (item < ItemKinds) OnDelivery?.Invoke(f, item, thrower, false);
    }

    // The effect alone. The arena's own item shower is not a recorded pickup.
    void Supply(Fighter f, int item)
    {
        if (IsRelic(item)) { TakeRelic(f,item); return; }
        switch (item)
        {
            case 0:
                int heal = Math.Min(f.MaxHp - f.Hp, (f.MaxHp * 45 + 50) / 100);
                f.Hp += heal;
                OnEvent?.Invoke(f, f, "회복", heal);
                break;
            case 1:
                f.Fire = true;
                OnEvent?.Invoke(f, f, "화염검", 0);
                break;
            case 2:
                f.Shield = true;
                OnEvent?.Invoke(f, f, "방패", 0);
                break;
            default: SupplyMore(f, item); break;
        }
    }

    public void Step(float dt)
    {
        if (Done || dt <= 0 || !float.IsFinite(dt)) return;
        _pending += (double)dt * 60;
        while (!Done && _pending >= 1 - TickTolerance)
        {
            // Waiting on the host must not bank an extra tick or produce an invalid checkpoint.
            if (_ticks >= TickLimit) { _pending = 0; break; }
            --_pending;
            for (int i = 0; i < _inbox.Count; ++i)
            {
                var order = _inbox[i];
                if (order.Tick > _ticks) continue;
                _inbox.RemoveAt(i--);
                Apply(order.Kind, order.Item, order.Mine, order.Sender);
            }
            // A scheduled shove can already have dropped the last casualty over the edge.
            if (!Done) Advance();
        }
    }

    // Online co-op: every machine runs the same seeded fight. Orders made here go out
    // through Outbox, and everyone's orders come back to land on one agreed tick.
    public Action<int, int> Outbox;
    public int TickLimit = int.MaxValue;
    readonly List<(int Tick, int Kind, int Item, bool Mine, int Sender)> _inbox = new();
    // Only a confirmed arena pickup has a recipient. Neither local aim nor a
    // delayed network order can predict who was alive at the landing tick.
    internal Action<Fighter, int, int, bool> OnDelivery { get; set; }
    int thrower;
    // Everyone sees the same effects, but a card that pays its thrower is personal.
    internal bool IsRemoteThrow { get; private set; }
    public void Schedule(int tick, int kind, int item, bool mine = true, int sender = 0) => _inbox.Add((tick, kind, item, mine, sender));
    public void ClearOrders() => _inbox.Clear();
    public void Apply(int kind, int item, bool mine = true, int sender = 0)
    {
        var f = Fighters.Find(g => g.Kind == kind);
        var box = Outbox;
        Outbox = null;
        IsRemoteThrow = !mine;
        thrower = sender;
        try
        {
            if (item > FavorItem) Bless(f, item - FavorItem);
            else Give(f, item);
        }
        finally
        {
            IsRemoteThrow = false;
            thrower = 0;
            Outbox = box;
        }
    }

    // Draw between the two most recent 60 Hz simulation poses. This keeps
    // movement continuous on high refresh displays and during time dilation.
    internal Vector2 DisplayPos(Fighter f)
    {
        if(_ticks==0 || Done || !f.Alive || Vector2.DistanceSquared(f.PreviousPos,f.Pos)>1)
            return f.Pos;
        return Vector2.Lerp(f.PreviousPos,f.Pos,(float)Math.Clamp(_pending,0,1));
    }

    private void Advance()
    {
        AdvanceFrame();
        FlushGrowth();
    }
    private void AdvanceFrame()
    {
        if(_legacyRules) FinishLegacyReplay();
        foreach(var f in Fighters)f.PreviousPos=f.Pos;
        ++_ticks;
        // Pressure increases if two slow duelists keep evading each other.
        // During the collapse, leave the outer ring playable until the
        // second break. Otherwise pressure alone vacates it before 16s.
        float start=Royal==6 ? 16 : 10;
        float squeeze = Math.Clamp((Time - start) / (30-start), 0, 1);
        _bounds = Vector2.Lerp(ArenaEdge, new Vector2(4.2f,3.6f), squeeze);
        _pace = Math.Min(2, 1 + .09f * Math.Max(0, Time - 23));
        TickPlan();
        if (Done) return;
        // Finish all timed damage before choosing targets. A fallen or poisoned
        // target must not receive another attack in the same tick.
        foreach (var f in Fighters)
        {
            if (f.Alive) TickConditions(f);
            if (Done) return;
        }
        TickHazard();
        TickBeast();
        TickDrops();
        TickZones();
        if (Done) return;
        foreach (var f in Fighters)
        {
            if (!f.Alive) continue;
            f.TickArt(Tick);
            if (f.ArtFlow > 0 && (f.Stun > 0 || _onBeast[f.Kind])) f.ArtFlow = 0;
            f.SwingCd -= Tick * f.Tempo;
            f.SkillCd -= Tick * (f.Active(4) ? 2 : 1);
            f.Stun -= Tick;
            f.Smoke -= Tick;
            f.TickGoods(Tick);
            f.TickMarks(Tick);
            f.UltTimer -= Tick;
            f.Think -= Tick;
            if (f.Target?.Alive != true)
            {
                f.ArtCasting = false;
                Choose(f);
                // A flurry can finish on a second nearby opponent. Ranged area
                // finishers can redirect before release if their initial target falls.
                bool redirect = f.UltCasting && (f.Kind is 2 or 7 ||
                    (f.Kind == 4 && Vector2.DistanceSquared(f.Pos, f.Target.Pos) < 10.24f));
                if (!redirect)
                {
                    if (f.Windup > 0) f.SwingCd = Math.Min(f.SwingCd, .12f);
                    f.Windup = 0;
                    f.UltCasting = false;
                }
            }
            else if (f.Windup <= 0 && f.Think <= 0) Choose(f);
            if (_onBeast[f.Kind]) FightBeast(f);
            else Move(f);
        }
        Separate();
        // Randomize simultaneous strikes independently of job and seat.
        _rng.Shuffle(_order);
        foreach (int i in _order)
        {
            var f = Fighters[i];
            if (f.Alive && f.Stun <= 0 && _onBeast[f.Kind]) StrikeBeast(f);
            else if (f.Alive && f.Stun <= 0 && f.Target.Alive) Act(f);
            if (Done) break;
        }
    }

    private void Choose(Fighter f)
    {
        float best = float.PositiveInfinity;
        Fighter next = null;
        foreach (var g in Fighters)
        {
            if (g == f || !g.Alive) continue;
            float d = Vector2.Distance(g.Pos, f.Pos);
            float cost = d * (.87f + _rng.NextSingle() * .26f);
            float wounds = 1 - (float)g.Hp / g.MaxHp;
            if (f.Kind == 0) cost -= 2.5f * wounds;
            if (g == f.Target) cost -= .3f;
            if (Hunts(f, g)) cost -= 60;
            if (Time - f.Received[g.Kind] < 1.15f) cost -= f.Personality == "앙심" ? 2.3f : .4f;
            switch (f.Personality)
            {
                case "집요함" when g == f.Target: cost -= 2.6f; break;
                case "도전적": cost -= (g.Power - 75) * .10f; break;
                case "냉혹함": cost -= 2.8f * wounds; break;
                case "변덕" when g == f.Target: cost += 1.2f; break;
            }
            foreach (var other in Fighters)
            {
                if (!other.Alive || other == f || other == g) continue;
                if (other.Target == g) cost += .7f;
                if (Vector2.DistanceSquared(other.Pos, g.Pos) < 10)
                {
                    if (f.Personality == "신중함") cost += .8f;
                    if (f.Kind == 7 && f.SkillCd < .8f) cost -= 1.6f;
                }
            }
            if (cost < best) (best, next) = (cost, g);
        }
        f.Target = ChainMate(f) ?? OrderedTarget(f) ?? next;
        f.Think = .45f + _rng.NextSingle() * .5f;
        if (_rng.Next(3) == 0) f.Side = -f.Side;
    }

    private static Vector2 Unit(Vector2 v) => v.LengthSquared() < .00001f ? Vector2.UnitX : Vector2.Normalize(v);
    private static Vector2 Across(Vector2 v) => new(-v.Y, v.X);

    private void Move(Fighter f)
    {
        if (f.ArtFlow > 0) { FlowMove(f); return; }
        var delta = f.Target.Pos - f.Pos;
        var dir = Unit(delta);
        float distance = delta.Length();
        float preferred = f.Pressured ? .18f : f.Personality switch { "호전적" => .69f, "소심함" => .94f, _ => .82f };
        float along = Math.Clamp((distance - preferred * f.Reach) * 1.3f, -.64f, 1);
        float circle = f.Side * (f.Pressured ? .08f : distance > f.Reach + .65f ? .15f : .48f);
        if (f.Windup > 0)
        {
            along = Math.Clamp(along, 0, .36f);
            circle = 0;
        }
        var velocity = (dir * along + Across(dir) * circle) * (f.MoveSpeed * Math.Min(1.6f, _pace));
        // Steer away from the exposed lip while free to move. Stuns and
        // committed swings leave an opening to push an opponent off.
        var edge = f.Pos / ArenaEdge;
        if (f.Windup <= 0 && edge.LengthSquared() > .80f)
        {
            float risk = Math.Min(1, (edge.LengthSquared() - .80f) * 5);
            velocity -= Unit(edge / ArenaEdge) * (risk * f.MoveSpeed * (f.Slick > 0 ? .35f : 1));
        }
        if (f.Ailments[2] > 0) velocity *= .6f;
        velocity *= f.GoodsMove;
        if (f.Cage > 0) velocity = default;
        f.Velocity = Vector2.Lerp(f.Velocity, f.Stun > 0 ? Vector2.Zero : velocity, .24f);
        if (f.Windup is > 0 and < .17f && f.SkillAttack && f.Kind is 1 or 5 && f.Stun <= 0 && f.Root <= 0)
            f.Velocity = dir * Math.Clamp((distance - 2f) / f.Windup, 0, 22);
        // Leaps and charges cover the ground in the last moments of the windup.
        if (f.ArtCasting && f.Windup > 0 && f.Windup < f.ArtRush && f.Stun <= 0 && f.Root <= 0 && f.Cage <= 0)
            f.Velocity = dir * Math.Clamp((distance - f.ArtStop) / f.Windup, 0, 26);
        f.Pos += (f.Velocity + f.Push) * Tick;
        f.Push *= PushDecay;
        Bound(f);
    }

    private void Bound(Fighter f)
    {
        float radius = (f.Pos / _bounds).LengthSquared();
        if (radius > 1) f.Pos /= MathF.Sqrt(radius);
    }

    private void Separate()
    {
        // The spectator's foreshortened view needs extra room along Z.
        for (int i = 0; i < Fighters.Count; ++i)
        {
            var a = Fighters[i];
            if (!a.Alive) continue;
            for (int j = i + 1; j < Fighters.Count; ++j)
            {
                var b = Fighters[j];
                if (!b.Alive) continue;
                var delta = b.Pos - a.Pos;
                float d2 = (delta / new Vector2(1.85f, 2.83f)).LengthSquared();
                if (d2 >= 1) continue;
                var push = d2 < .00001f ? Vector2.UnitX : delta * (.5f / MathF.Sqrt(d2) - .5f);
                a.Pos -= push;
                b.Pos += push;
            }
        }
        foreach (var f in Fighters) if (f.Alive) Bound(f);
    }

    private void Act(Fighter f)
    {
        if (f.ArtFlow > 0) { FlowArt(f); return; }
        if ((_legacyRules || f.HasFinisher) && !f.UltUsed && TryUltimate(f)) return;
        if (f.Windup > 0)
        {
            f.Windup -= Tick * f.Tempo;
            if (f.Windup <= 0)
            {
                if (f.ArtCasting) ResolveArt(f, f.Target);
                else if (f.UltCasting) ResolveUltimate(f, f.Target);
                else Resolve(f, f.Target);
            }
            return;
        }
        if (f.SwingCd > 0) return;
        if (TryArt(f)) return;
        bool skill = f.Kind != 5 && f.SkillCd <= 0;
        float range = skill && f.Kind is 0 or 1 ? 4.6f : f.Reach;
        if (Vector2.Distance(f.Pos, f.Target.Pos) <= range || Time >= 33) Begin(f, f.Target, skill);
    }

    private void Begin(Fighter f, Fighter g, bool skill)
    {
        f.ArtCasting = false;
        f.Target = g;
        f.SkillAttack = skill;
        f.Combo = 0;
        f.Windup = (skill ? f.Kind switch
        {
            0 => .28f, 1 => .48f, 2 => .42f, 3 => .25f, 4 => .2f, 5 => .15f, 6 => .46f, _ => .56f
        } : f.Class.Windup) / _pace;
        float rate = f.Speed * _pace;
        if (f.Kind == 6) rate *= 1 + .55f * (1 - (float)f.Hp / f.MaxHp);
        if (f.Kind == 6 && f.UltTimer > 0)
        {
            rate *= 2;
            f.Windup *= .5f;
        }
        f.SwingCd = (.94f + .12f * _rng.NextSingle()) / rate;
        if (skill)
        {
            ++f.Casts;
            f.SkillCd = f.Cooldown;
        }
        OnEvent?.Invoke(f, g, skill ? "스킬" : "공격", 0);
    }

    private void Resolve(Fighter f, Fighter g)
    {
        int k = f.Kind;
        bool skill = f.SkillAttack;
        var dir = Unit(g.Pos - f.Pos);
        if (skill && k == 0)
        {
            f.Pos = g.Pos + dir * 1.96f;
            Bound(f);
        }
        else if (k != 7) f.Push += dir * 2.4f;

        if (Vector2.Distance(f.Pos, g.Pos) <= f.Reach + .92f || Time >= 33) Strike(f, g, skill);
        if (!skill && f.Relic==RelicStart+5 && f.Alive && !Done) RelicSlash(f,dir,false);
        if (!skill || Done || !f.Alive || f.Stun > 0) return;
        if (k == 4 && g.Alive && f.Combo < 2)
        {
            ++f.Combo;
            f.Windup = .17f / _pace;
        }
        if (k == 3)
        {
            f.Smoke = 1.5f;
            f.Push = Across(dir) * (f.Side * 12f);
        }
        if (k is not (2 or 6 or 7)) return;
        foreach (var other in Fighters)
        {
            if (other == g || other == f || !other.Alive) continue;
            var delta = other.Pos - f.Pos;
            bool inside = k switch
            {
                2 => Vector2.Dot(delta, dir) is > 0 and <= 6.6f && Math.Abs(Vector2.Dot(delta, Across(dir))) < 1.25f,
                6 => delta.LengthSquared() <= 12.25f,
                _ => Vector2.DistanceSquared(g.Pos, other.Pos) <= 10.24f
            };
            if (inside) Strike(f, other, true);
            if (Done || !f.Alive) break;
        }
    }

    private bool Defended(Fighter f, Fighter g, bool skill, Vector2 dir)
    {
        if (Time > 31 || g.Stun > 0) return false;
        if ((_legacyRules || g.HasFinisher) && g.Kind == 5 && !g.UltUsed && g.Hp * 10 <= g.MaxHp * 3 && f.Kind != 7 && !(skill && f.Kind == 0))
        {
            ++g.Parries;
            Stagger(f, .32f);
            OnEvent?.Invoke(g, f, "패링", 0);
            StartUltimate(g, f, .2f);
            return true;
        }
        if (g.Relic==RelicStart || g.Smoke > 0 || (f.Blind > 0 && _rng.NextSingle() < .4f) || (Storm && _rng.NextSingle() < .3f) ||
            _rng.NextSingle() < g.Dodge + (!g.AttrRules && g.Flag > 0 ? .15f : 0))
        {
            if(g.Relic==RelicStart)g.Relic=-1;
            else g.Smoke = 0;
            if (g.Active(0)) g.PassiveTime = 0;
            ++g.Dodges;
            g.Side = -g.Side;
            g.Push = Across(dir) * (g.Side * 9);
            OnEvent?.Invoke(g, f, "회피", 0);
            return true;
        }
        if (f.Kind == 7 || (skill && f.Kind == 0)) return false;
        bool front = g.Target == f || Vector2.Dot(g.Target.Pos - g.Pos, dir) <= 0;
        if (!front || _rng.NextSingle() >= g.Parry + (!g.AttrRules && g.Guard ? .15f : 0) + (!g.AttrRules && g.Flag > 0 ? .15f : 0)) return false;
        ++g.Parries;
        Stagger(f, f.Kind == 4 ? .46f : .19f);
        OnEvent?.Invoke(g, f, "패링", 0);
        // Turning a heavy swing or a committed skill against its attacker
        // carries enough momentum for a fall. Light attacks only stagger.
        if (skill || f.Kind is 1 or 6) Knockback(g, f, -dir, .65f);
        else if (!f.Active(6)) f.Push = -dir * 6;
        if (f.Alive && g.Kind == 5 && g.SkillCd <= 0 && !g.UltCasting) Begin(g, f, true);
        return true;
    }

    private void Strike(Fighter f, Fighter g, bool skill)
    {
        var dir = Unit(g.Pos - f.Pos);
        if (Defended(f, g, skill, dir)) return;
        float scale = skill ? f.Kind switch
        {
            0 => 1.9f, 1 => 1.65f, 2 => 1.55f, 3 => 1.4f, 4 => .84f, 5 => 1.4f, 6 => 1.32f, _ => 1.28f
        } : 1;
        int raw = RollDamage(f, g, scale, out bool crit);
        int dealt = Damage(f, g, raw, skill ? 45 : 28);
        if(!skill && f.Relic==RelicStart+4 && dealt>0)
        {
            f.Relic=-1;
            if(!Done && f.Alive && g.Alive)Damage(f,g,Math.Max(1,(raw+1)/2),relic:true);
        }
        if (dealt > 0 && crit && f.Alive) OnEvent?.Invoke(f, g, "치명타", dealt);
        if (dealt == 0 || !g.Alive) return;
        if (skill && f.Kind == 1) Stagger(g, .33f);
        float shove = skill ? f.Kind switch { 1 => 1.45f, 2 => .75f, 5 => .95f, 6 => .9f, _ => 0 } : 0;
        if (crit && f.Kind is 1 or 2 or 6) shove = Math.Max(shove, .8f);
        if (shove > 0) Knockback(f, g, dir, shove);
        else if (!g.Active(6)) g.Push = dir * (crit ? 5.5f : 2.1f);
    }

    const float DamageFloor=.87f, DamageSpread=.26f;
    // Neutral, non-critical attack before armour, matchups and combat effects.
    public static (int Min,int Max) BaseDamageRange(Fighter f) =>
        ((int)MathF.Round(f.Attack*DamageFloor),(int)MathF.Round(f.Attack*(DamageFloor+DamageSpread)));
    private int RollDamage(Fighter f, Fighter g, float scale, out bool crit)
    {
        crit = f.Active(1) || _rng.NextSingle() < f.Crit;
        float pressure = 1f + .13f * Math.Max(0, Time - 23);
        float damage = f.Attack * (1 - .01f * g.Defense) * scale * (crit ? 1.5f : 1)
            * (DamageFloor + DamageSpread * _rng.NextSingle()) * pressure * (f.Fury > 0 ? 1.3f : 1);
        return (int)MathF.Round(damage);
    }

    // Only a committed enemy impulse can cause a fall. Ordinary movement and
    // crowd separation still stop at the boundary. Use the fixed cliff radius,
    // not the gradually shrinking space available to the AI late in a fight.
    private void Knockback(Fighter source, Fighter victim, Vector2 dir, float metres)
    {
        if (!victim.Alive || Done || victim.Active(6) || (victim.Kind == 1 && victim.UltTimer > 0)) return;
        if (victim.Slick > 0) metres *= 1.8f;
        if (victim.Unsteady) metres *= 1.5f;
        var path = dir * metres;
        var p = victim.Pos / ArenaEdge;
        var v = path / ArenaEdge;
        if ((p + v).LengthSquared() <= 1)
        {
            // Integrating the decaying push in Move gives exactly this distance.
            victim.Push = path * ((1 - PushDecay) / Tick);
            return;
        }
        // First outward intersection of |p + tv|² = 1. The visual fall begins there.
        float dot = Vector2.Dot(p, v), q = v.LengthSquared();
        float t = (MathF.Sqrt(dot * dot + q * Math.Max(0, 1 - p.LengthSquared())) - dot) / q;
        victim.Pos += path * Math.Clamp(t, 0, 1);
        victim.Fallen = true;
        victim.Hp = 0;
        --Alive;
        CreditKill(source, victim);
    }

    // Every damaging skill uses the same hit / kill / assist and last-chance checks.
    // Reactions wind up separately, so a counter cannot recursively kill an actor mid-swing.
    private int Damage(Fighter f, Fighter g, int raw, float buildup = 45, bool status = false, bool execute = false, bool relic = false)
    {
        if (Done || !g.Alive || (g.Kind == 1 && g.UltTimer > 0)) return 0;
        if (!status && !relic && f.Relic==RelicStart+7 && f.RelicUntil==0 && (f.SkillAttack || f.ArtResolving || f.ArtFlow>0 || f.UltCasting)) ArmEcho(f,g,raw);
        // Class matchup. Relic and sponsor damage is untyped.
        if (MatchupsOn && !relic && f != g) raw = (int)MathF.Round(raw * f.Matchup(g));
        if (!execute && g.Active(2)) raw = (int)MathF.Round(raw * .55f);
        if (g.Hex > 0) raw = (int)MathF.Round(raw * 1.3f);
        if (g.Goad > 0) raw = (int)MathF.Round(raw * 1.3f);
        if (g.Doom > 0) raw = (int)MathF.Round(raw * 1.5f);
        if (g.Crown) raw = (int)MathF.Round(raw * .85f);
        int amount = Math.Clamp(raw, 1, g.Hp);
        if ((_legacyRules || g.HasFinisher) && amount == g.Hp && !g.UltUsed)
        {
            // Poison can outlive its owner. Last-chance counters need a live
            // opponent, while the damage and kill still belong to the inflictor.
            var foe = f.Alive ? f : g.Target?.Alive == true ? g.Target : Fighters.Find(x => x.Alive && x != g);
            if (g.Kind == 1 && _rng.NextSingle() < .65f)
            {
                StartUltimate(g, foe, 0);
                g.UltTimer = 3;
                if (--amount == 0) return 0;
            }
            else if (g.Kind == 3 && _rng.NextSingle() < .60f)
            {
                ++g.Dodges;
                OnEvent?.Invoke(g, foe, "회피", 0);
                StartUltimate(g, foe, .12f);
                return 0;
            }
        }
        if (amount==g.Hp && g.Relic==RelicStart+1)
        {
            g.Relic=-1;
            OnEvent?.Invoke(g,f,"성표",1);
            if(--amount==0)return 0;
        }
        if (g.Kind==Bribed && g.Personality=="앙심" && _ticks<=360 && _grudge<0)
        {
            _grudge=f.Kind;
            g.Think=0;
        }
        g.Hp -= amount;
        g.Received[f.Kind] = Time;
        g.HitOrder[f.Kind] = ++_strikeId;
        if (!status && !relic) ++f.Hits;
        if (!g.Alive) --Alive;
        NoteDamage(f, g, amount, status || relic);
        OnEvent?.Invoke(f, g, relic ? "유품 타격" : status ? "지속 피해" : "정타", amount);
        if (!status && !relic)
        {
            if (f.Kind == 6 && f.UltTimer > 0) Heal(f, amount);
            if (f.Active(5)) Heal(f, (amount * 3 + 2) / 4);
        }
        if (!g.Alive) CreditKill(f, g);
        else
        {
            if (!status && !relic) BuildElement(f, g, buildup);
            TriggerPassive(g);
        }
        return amount;
    }

    private void CreditKill(Fighter f, Fighter g)
    {
        // A result screen may be reached before the next AI tick. Stop the
        // corresponding cast telegraphs immediately, including the victim's.
        foreach (var actor in Fighters)
            if (Done || actor == g || actor.Target == g) actor.ArtCasting = false;
        DeathTicks[g.Kind]=_ticks;
        ++f.Kills;
        if (g.Fallen) OnEvent?.Invoke(f, g, "낙사", 1);
        OnEvent?.Invoke(f, g, "처치", 1);
        NoteKill(f, g);
        Fighter helper = null;
        foreach (var other in Fighters)
        {
            if (other == f || other == g || Time - g.Received[other.Kind] > 5f) continue;
            if (helper == null || g.HitOrder[other.Kind] > g.HitOrder[helper.Kind]) helper = other;
        }
        if (helper != null)
        {
            ++helper.Assists;
            OnEvent?.Invoke(helper, g, "도움", 1);
        }
        TriggerPassive(f, kill: true);
    }

    private void Heal(Fighter f, int amount)
    {
        if (!f.Alive) return;
        int healed = Math.Min(amount, f.MaxHp - f.Hp);
        if (healed <= 0) return;
        f.Hp += healed;
        OnEvent?.Invoke(f, f, "회복", healed);
    }

    private void StartUltimate(Fighter f, Fighter g, float windup)
    {
        f.ArtCasting = false;
        f.ArtFlow = 0;
        f.UltUsed = true;
        f.Target = g;
        f.Stun = 0;
        f.Combo = 0;
        f.SkillAttack = false;
        f.UltCasting = windup > 0;
        f.Windup = windup;
        f.SwingCd = windup > 0 ? windup + .32f : 0;
        if (windup == 0) f.SkillCd = Math.Max(f.SkillCd, .3f);
        ++f.Casts;
        OnEvent?.Invoke(f, g, "역전기", 0); // The equipped passive triggers once.
        OnEvent?.Invoke(f, g, "스킬", 1);   // Single allowance trigger per cast.
    }

    private bool TryUltimate(Fighter f)
    {
        if (f.Hp * 5 > f.MaxHp * 2) return false;
        if (f.Kind == 0)
        {
            Fighter victim = null;
            foreach (var other in Fighters)
            {
                if (!other.Alive || other == f || other.Hp * 10 > other.MaxHp * 3) continue;
                if (Vector2.DistanceSquared(other.Pos, f.Pos) > 36) continue;
                if (victim == null || other.Hp < victim.Hp) victim = other;
            }
            if (victim == null) return false;
            StartUltimate(f, victim, .18f);
            return true;
        }
        if (f.Hp * 4 > f.MaxHp) return false;
        float range = Vector2.Distance(f.Target.Pos, f.Pos);
        switch (f.Kind)
        {
            case 2 when range < 6.6f: StartUltimate(f, f.Target, .27f); break;
            case 4 when range < 3.2f: StartUltimate(f, f.Target, .14f); break;
            case 6 when f.Hp * 5 <= f.MaxHp:
                StartUltimate(f, f.Target, 0);
                f.UltTimer = 3;
                break;
            case 7: StartUltimate(f, f.Target, .48f); break;
            default: return false;
        }
        return true;
    }

    private void ResolveUltimate(Fighter f, Fighter g)
    {
        f.UltCasting = false;
        var dir = Unit(g.Pos - f.Pos);
        switch (f.Kind)
        {
            case 0:
                f.Pos = g.Pos + dir * 1.96f;
                Bound(f);
                bool execute = g.Hp * 10 <= g.MaxHp * 3;
                Damage(f, g, execute ? g.Hp : f.Attack * 3, execute: execute);
                if (!g.Alive) Heal(f, (f.MaxHp + 2) / 4);
                break;
            case 2:
                void Spear(Fighter enemy)
                {
                    bool lethal = enemy.Hp * 10 <= enemy.MaxHp * 3;
                    Damage(f, enemy, lethal ? enemy.Hp : f.Attack * 4, execute: lethal);
                }
                Spear(g);
                foreach (var other in Fighters)
                {
                    if (Done) break;
                    if (other == f || other == g || !other.Alive) continue;
                    var delta = other.Pos - f.Pos;
                    if (Vector2.Dot(delta, dir) is > 0 and <= 8 && Math.Abs(Vector2.Dot(delta, Across(dir))) <= 1.55f)
                        Spear(other);
                }
                break;
            case 3:
                f.Pos = g.Pos + dir * 1.96f;
                Bound(f);
                Heal(f, Damage(f, g, (g.MaxHp + 2) / 4));
                break;
            case 4:
                if (!Defended(f, g, true, dir)) Damage(f, g, f.Attack + 2);
                if (f.Stun > 0) break;
                if (g.Alive && ++f.Combo < 6 && !Done)
                {
                    f.UltCasting = true;
                    f.Windup = .115f;
                }
                break;
            case 5:
                if (Damage(f, g, 5 * f.Attack) > 0) Knockback(f, g, dir, 2.25f);
                break;
            case 7:
                int impact = f.Attack * (_rng.NextSingle() < .25f ? 8 : 4);
                Damage(f, g, impact);
                foreach (var other in Fighters)
                {
                    if (Done) break;
                    if (other != f && other != g && other.Alive && Vector2.DistanceSquared(other.Pos, g.Pos) <= 14.44f)
                        Damage(f, other, impact);
                }
                break;
        }
    }
}

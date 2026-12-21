// dotnet run --project ArenaChecks -c Release -- [sample count] [debts] [ticket price %]
// Tests use production sources. Alternate debt amounts live only in this process.
using System.Text.Json;

// Class matchups: 힘 > 민첩 > 지능 > 힘, ×1.2 for the winner of the pair, ×0.85 the other way.
{
    var field = new Battle(1).Fighters;
    foreach (var f in field) foreach (var g in field)
    {
        float m = f.Matchup(g), back = g.Matchup(f);
        int step = (g.Group - f.Group + 3) % 3;
        if (step == 0 ? m != 1 || back != 1 : step == 1 ? m != 1.2f || back != .85f : m != .85f || back != 1.2f)
            throw new InvalidOperationException($"matchup {f.Job}->{g.Job} {m}");
    }
    if (string.Join(",", field.OrderBy(f => f.Kind).Select(f => f.Group)) != "2,0,1,1,1,0,0,2")
        throw new InvalidOperationException("matchup groups");
}
// Attribute points: luck is half a point of 힘/민첩/지능 each; 막기 장갑 is 힘 +10 (체력 +50).
{
    var b = new Battle(2);
    var f = b.Fighters[0];
    int str = f.Strength, agi = f.Agility, intel = f.Intellect, hp = f.Hp, max = f.MaxHp;
    b.Bless(f, 10);
    if (f.Strength - str is < 4 or > 6 || f.Agility - agi is < 4 or > 6 || f.Intellect - intel is < 4 or > 6
        || f.MaxHp != max + 25 || f.Hp != hp + 25)
        throw new InvalidOperationException($"luck attributes {f.Strength - str}/{f.Agility - agi}/{f.Intellect - intel} hp {f.MaxHp - max}");
    var g = b.Fighters[1];
    int gStr = g.Strength, gMax = g.MaxHp;
    b.Give(g, 9);
    b.Step(1 / 60f);
    if (g.Strength - gStr is < 9 or > 11 || g.MaxHp != gMax + 50)
        throw new InvalidOperationException($"glove strength {g.Strength - gStr} hp {g.MaxHp - gMax}");
    var restored = Battle.Restore(b.Capture());
    var r = restored.Fighters[1];
    if (r.MaxHp != g.MaxHp || r.Hp != g.Hp || restored.Fighters[0].Strength != f.Strength)
        throw new InvalidOperationException("attribute points lost on restore");
}
if(args.FirstOrDefault()=="builds"){BuildChecks.Verify();return;}
if(Environment.GetEnvironmentVariable("ARENA_ECONOMY_ONLY")==null)BuildChecks.Verify();
if(args.FirstOrDefault()=="growth"){GrowthChecks.RunAll();return;}
if(args.FirstOrDefault()=="series"){SeriesChecks.RunAll();return;}
if(Environment.GetEnvironmentVariable("ARENA_ECONOMY_ONLY")==null)SeriesChecks.RunAll();
if(Environment.GetEnvironmentVariable("ARENA_ECONOMY_ONLY")==null)GrowthChecks.RunAll();
// The fixtures below replay seeded fights recorded before matchups and attribute points existed.
Battle.Matchups = false;
Battle.Attributes = false;

if (args.FirstOrDefault() == "payouts") { PayoutChecks.RunAll(); return; }
if (args.FirstOrDefault() == "notes") { Extra.TestNotes(); return; }
if (args.FirstOrDefault() == "noteall") { NoteChecks.RunAll(); DealContractChecks.RunAll(); TriggerNoteChecks.RunAll(); Extra.TestNotes(); return; }
if (args.FirstOrDefault() == "dealcontracts") { DealContractChecks.RunAll(); return; }
if (args.FirstOrDefault() == "triggernotes") { TriggerNoteChecks.RunAll(); return; }
if (args.FirstOrDefault() == "chains") { ChainSample.Compare(600); return; }
if (args.FirstOrDefault() == "demo") { Econ.Demo(); return; }

static void Check(bool valid, string message)
{
    if (!valid) throw new InvalidOperationException(message);
}


// A dead fighter's poison or burn can still receive kill/assist and record credit.
static bool Posthumous(string key) => key is "지속 피해" or "처치" or "도움" or "병사" or
    "연속 처치" or "거인 사냥" or "현상금" or "왕관" or "퍼스트킬";

static void TestCombat()
{
    int count = 0;
    double total = 0;
    for (int seed = 0; seed < 36; ++seed)
    {
        Battle a = new(seed), b = new(seed);
        a.OnEvent = (who, target, key, _) =>
        {
            Check((who.Alive || Posthumous(key)) &&
                (key is "방패" or "화염검" or "회복" or "패시브" or "돌발" or "줍기" or "엄지" || who != target), $"invalid actor {key} alive={who.Alive} self={who==target}");
            Check(a.Alive >= a.Goal && a.Alive == a.Fighters.Count(f => f.Alive), "over-elimination");
        };
        for (int day = 1; day <= 6; ++day)
        {
            Check(a.Day == day && a.Time == 0 && a.Alive == 8 && a.Fighters.Count == 8, "new round");
            Check(a.Fighters.Select(x => x.Kind).Distinct().Count() == 8, "duplicate class");
            Check(a.Fighters.All(f=>!string.IsNullOrWhiteSpace(f.Species)), "missing species");
            var entry = a.Fighters.ToDictionary(f => f.Kind, f => f.Hp);
            Check(a.Goal == (day == 1 ? 4 : a.GoalOn(day)) && a.Goal is >= 1 and <= 4, "survivor count");
            var ranks = a.Fighters.OrderByDescending(f => f.Power).ToArray();
            foreach (var f in ranks)
            {
                int visible = (int)MathF.Round(.082f * f.Hp + 1.45f * f.Attack + .67f * f.Defense + 13 * f.Speed
                    + 32 * f.Crit + 40 * f.Dodge + 30 * f.Parry + f.MoveSpeed + 4 * f.Reach);
                Check(f.Power == visible, "an ability changed starting power");
            }
            for (int i = 1; i < ranks.Length; ++i)
                Check(ranks[i].Chip >= ranks[i - 1].Chip, "inverse chip pricing");
            for (int t = 0; t < 60 && !a.Done; ++t)
            {
                if (t == 6 && seed % 2 == 0)
                {
                    foreach (Battle match in new[] {a, b})
                    {
                        foreach (var f in match.Fighters.Where(x => x.Alive))
                        {
                            var (atk, def, hp, price, power) = (f.Attack, f.Defense, f.Hp, f.Chip, f.Power);
                            switch (f.Kind % 3)
                            {
                                case 0:
                                    match.Give(f, 0);
                                    Check(f.Hp == Math.Min(f.MaxHp, hp + (f.MaxHp * 45 + 50) / 100), "potion");
                                    break;
                                case 1:
                                    match.Give(f, 1);
                                    Check(f.Attack == (atk * 14 + 5) / 10 && f.Fire, "sword");
                                    break;
                                case 2:
                                    match.Give(f, 2);
                                    Check(f.Defense == def + 35 && f.Shield, "shield");
                                    break;
                            }
                            Check(f.Chip == price && f.Power == power, "dynamic odds");
                        }
                    }
                }
                a.Step(1f);
                for (int frame = 0; frame < 120; ++frame) b.Step(1f / 120);
                for (int i = 0; i < 8; ++i)
                {
                    Fighter f = a.Fighters[i], g = b.Fighters[i];
                    Check(f.Pos == g.Pos && f.Hp == g.Hp && f.Casts == g.Casts && f.Fallen == g.Fallen, "frame-rate dependence");
                    Check((f.Pos / Battle.ArenaBounds).LengthSquared() <= 1.001f, "arena bounds");
                }
            }
            Check(a.Done && b.Done && a.Fighters.Sum(x => x.Kills) == 8 - a.Goal, "match stalled");
            var end = a.Time;
            ++count;
            total += end;
            a.Step(800);
            Check(a.Time == end, "battle continued after result");
            var prev = a.Fighters.ToDictionary(f => f.Kind,
                f => (f.Name, f.MaxHp, f.Hp, f.Speed, f.Personality, f.Alive, f.Species,
                    f.ArtId, f.Element, f.PassiveId, f.HasArt, f.HasFinisher));
            a.NextDay();
            b.NextDay();
            foreach (var f in a.Fighters)
            {
                var old = prev[f.Kind];
                Check(!f.Fire && !f.Shield && f.Kills == 0 && f.Hits == 0 && !f.UltUsed && !f.Fallen, "state leaked across days");
                Check(!f.ArtCasting && !f.PassiveUsed && f.PassiveTime == 0 &&
                    f.Buildup.All(x => x == 0) && f.Ailments.All(x => x == 0), "transient ailment escaped the match");
                Check(f.Returning == old.Alive, "incorrect return");
                if (!f.Returning)
                    Check(f.Name != old.Name && f.Hp == f.MaxHp, "incorrect newcomer");
                else
                {
                    int heal = (Math.Max(0, entry[f.Kind] - old.Hp) * 3 + 3) / 4;
                    Check(f.Hp == Math.Min(old.MaxHp, Math.Max(old.Hp + heal, (old.MaxHp + 1) / 2)), "overnight healing");
                    Check(f.Species==old.Species,"survivor species changed");
                    Check((f.ArtId, f.Element, f.PassiveId, f.HasArt, f.HasFinisher) ==
                        (old.ArtId, old.Element, old.PassiveId, old.HasArt, old.HasFinisher), "survivor loadout changed");
                    Check((f.Name, f.MaxHp, f.Speed, f.Personality) ==
                        (old.Name, old.MaxHp, old.Speed, old.Personality), "survivor changed");
                }
            }
        }
    }
    Console.WriteLine($"Combat OK | {count} matches, mean {total / count:F1}s (includes items)");
}

static void TestReversals()
{
    const int seeds = 100, days = 6;
    int[] activations = new int[8], escapes = new int[8], wins = new int[8];
    bool[] effects = new bool[8];
    int worstPowerWins = 0, underdogEscapes = 0;
    int falls = 0, assists = 0, parryFalls = 0, first = 0;
    var roster = new Battle(0).Fighters;
    Check(roster.Select(f => f.Ultimate).Distinct().Count() == 8, "duplicate ultimate");
    Check(roster.All(f => f.UltDesc.Length is > 0 and <= 30), "ultimate tooltip length");
    for (int seed = 0; seed < seeds; ++seed)
    {
        Battle b = new(seed);
        for (int day = 1; day <= days; ++day)
        {
            var weakest = b.Fighters.MinBy(f => f.Power);
            var used = new HashSet<Fighter>();
            var casts = new int[8];
            float[] activatedAt = new float[8];
            Fighter pending = null;
            Fighter source = null, pushed = null;
            float impulseTime = 0;
            string impulse = "";
            var fallen = new HashSet<Fighter>();
            bool expectKill = false;
            b.OnEvent = (actor, target, key, value) =>
            {
                Check((actor.Alive || Posthumous(key)) && b.Alive >= b.Goal, $"kill beyond survivor limit {key} alive={actor.Alive} {b.Alive}/{b.Goal}");
                if (expectKill)
                {
                    Check(key == "처치" && actor == source && target == pushed, "missing ring-out kill");
                    expectKill = false;
                }
                if (key is "정타" or "패링" && target.Alive)
                    (source, pushed, impulse, impulseTime) = (actor, target, key, b.Time);
                if (key == "낙사")
                {
                    Check(impulseTime == b.Time && source == actor && target == pushed && actor != target && actor.Kills > 0 &&
                        target.Fallen && !target.Alive && fallen.Add(target), "uncredited or duplicate fall");
                    Check(Math.Abs((target.Pos / Battle.ArenaBounds).LengthSquared() - 1) < .0001f, "off-edge fall");
                    expectKill = true;
                    ++falls;
                    if (impulse == "패링") ++parryFalls;
                    if (day == 1) ++first;
                }
                if (key == "도움" && target.Fallen) ++assists;
                if (pending != null)
                    Check(actor == pending && key == "스킬" && value == 1, "missing ultimate allowance");
                if (key == "역전기")
                {
                    Check(actor.HasFinisher && actor.UltUsed && !actor.PassiveUsed && used.Add(actor) && target.Alive && target != actor,
                        "repeated ultimate / invalid target");
                    Check(actor.Kind switch
                    {
                        0 => actor.Hp * 5 <= actor.MaxHp * 2 && target.Hp * 10 <= target.MaxHp * 3,
                        1 or 3 => true, // lethal strikes, before HP deduction
                        5 => actor.Hp * 10 <= actor.MaxHp * 3,
                        6 => actor.Hp * 5 <= actor.MaxHp,
                        _ => actor.Hp * 4 <= actor.MaxHp
                    }, "incorrect desperation threshold");
                    ++activations[actor.Kind];
                    activatedAt[actor.Kind] = b.Time;
                    pending = actor;
                }
                if (key == "스킬")
                {
                    Check(pending == null ? value == 0 || (actor.HasArt && value == 2) : value == 1, "extra ultimate skill payment");
                    ++casts[actor.Kind];
                    pending = null;
                }
                if (key == "정타" && target.Kind == 1 && target.UltTimer > 0)
                {
                    Check(target.Hp == 1 && b.Time == activatedAt[1], "barrier leaked damage");
                    effects[1] = true;
                }
                if (key == "회복" && value > 0 && used.Contains(actor) && actor.Kind is 0 or 3 or 6)
                    effects[actor.Kind] = true;
                if (key == "정타" && used.Contains(actor) && b.Time - activatedAt[actor.Kind] <= .9f)
                {
                    effects[actor.Kind] |= actor.Kind switch
                    {
                        2 => !target.Alive || value == 4 * actor.Attack,
                        4 => actor.Combo == 5,
                        5 => value == 5 * actor.Attack,
                        7 => value == 8 * actor.Attack,
                        _ => false
                    };
                }
            };
            b.Step(90);
            Check(!expectKill && fallen.SetEquals(b.Fighters.Where(f => f.Fallen)), "fall count");
            Check(b.Done && pending == null && b.Fighters.Sum(f => f.Kills) == 8 - b.Goal, "unfinished battle");
            foreach (var f in b.Fighters)
            {
                Check(!f.ArtCasting, "unfinished art after final kill");
                Check(f.Casts == casts[f.Kind] && f.UltUsed == used.Contains(f), "skill accounting");
                if (!f.Alive) continue;
                ++wins[f.Kind];
                if (f.UltUsed) ++escapes[f.Kind];
            }
            if (weakest.Alive) ++worstPowerWins;
            if (weakest.Alive && weakest.UltUsed) ++underdogEscapes;
            b.NextDay();
        }
    }
    Check(escapes.All(x => x > 0) && underdogEscapes > 0, "no comeback path");
    Check(effects.All(hit => hit), "missing effect for class " + Array.IndexOf(effects, false));
    Console.WriteLine($"Falls | {(double)falls / (seeds * days):F2} per match, day 1 {(double)first / seeds:F2}, {parryFalls} parries, {assists} assists");
    Check(falls > 0 && parryFalls > 0 && assists > 0, "missing ring-out coverage");
    Console.WriteLine($"Reversals OK | {seeds * days} matches, weakest survived {worstPowerWins}, after ultimate {underdogEscapes}");
    Console.WriteLine("Job: casts / survived after cast / survived total");
    Console.WriteLine(string.Join(" | ", roster.Select(f => $"{f.Job} {activations[f.Kind]}/{escapes[f.Kind]}/{wins[f.Kind]}")));
}

static void TestConditions()
{
    const int samples = 160;
    int[] elements = new int[6], passives = new int[8], arts = new int[Fighter.ArtCount];
    int[] combos = new int[4], basics = new int[8];
    int ticks = 0, lingering = 0, procsPaid = 0, finishersPaid = 0, genericPaid = 0;
    for (int seed = 0; seed < samples; ++seed)
    {
        var run = new Run(seed);
        var fighters = run.Match.Fighters;
        int[] hits = new int[8];
        var triggered = new HashSet<Fighter>();
        var finishers = new HashSet<Fighter>();
        var exposed = new HashSet<(Fighter target, int element)>();
        int[] passivePayments = new int[8], skillPayments = new int[8];
        foreach (var f in fighters)
        {
            Check(f.ArtId >= 0 && f.Element >= 0 && f.PassiveId >= 0 && f.Skill.Length > 0 &&
                (f.HasArt ? f.ArtName : f.ElementName).Length > 0 &&
                (f.HasFinisher ? f.Ultimate : f.PassiveName).Length > 0, "missing selected ability");
            ++combos[(f.HasArt ? 2 : 0) + (f.HasFinisher ? 1 : 0)];
        }
        var prices = fighters.Select(f => (f.Power, f.Chip)).ToArray();
        // One card per event, each with its own tag: status 12G, passive 20G, skill 4G.
        run.Cards.AddRange(new[] { 11, 12, 8 });
        run.CardLevels.AddRange(new[] { 1, 1, 1 });
        run.Bet(fighters[seed % 8]);
        int expected = 0;
        run.OnEvent = (actor, target, key, amount) =>
        {
            switch (key)
            {
                case "스킬":
                    if (amount == 0) ++basics[actor.Kind];
                    else if (amount == 1) Check(finishers.Contains(actor), "unannounced finisher");
                    else
                    {
                        Check(amount == 2 && actor.HasArt && actor.ArtCasting && actor.ArtRemaining > 0,
                            "hidden art, invalid windup or cooldown");
                        ++arts[actor.ArtId];
                    }
                    if (run.Bets.Contains(actor) && actor.Alive) expected += Run.Traits[8].Gain;
                    break;
                case "정타":
                    ++hits[actor.Kind];
                    if (!actor.HasArt) exposed.Add((target, actor.Element));
                    break;
                case "상태이상":
                    Check(!actor.HasArt && actor.Element == amount && target.Ailments[amount] > 0 &&
                        target.AppliedBy[amount] == actor && target.Buildup[amount] < 100, "status threshold");
                    ++elements[amount];
                    if (run.Bets.Contains(actor) && actor.Alive) expected += Run.Traits[11].Gain;
                    break;
                case "역전기":
                    Check(actor.HasFinisher && actor.UltUsed && !actor.PassiveUsed && finishers.Add(actor),
                        "hidden or duplicate finisher");
                    if (run.Bets.Contains(actor) && actor.Alive) expected += Run.Traits[12].Gain;
                    break;
                case "패시브":
                    Check(!actor.HasFinisher && !actor.UltUsed && actor == target && actor.PassiveUsed &&
                        actor.PassiveId == amount && triggered.Add(actor),
                        "duplicate passive or wrong owner");
                    Check(amount == 3 ? actor.Kills == 1 : actor.Hp * 10 <= actor.MaxHp * 3, "passive trigger");
                    ++passives[amount];
                    if (run.Bets.Contains(actor) && actor.Alive) expected += Run.Traits[12].Gain;
                    break;
                case "지속 피해":
                    Check(!actor.HasArt && amount > 0 && actor.Element is 0 or 1 or 3 &&
                        actor.DamageElement == actor.Element && actor != target,
                        "unattributed status damage");
                    ++ticks;
                    if (!actor.Alive) ++lingering;
                    break;
            }
        };
        int potBase = 0, potGold = 0, extras = 0;
        run.OnPayment = p =>
        {
            // Card money waits in the pot. A frenzy only boosts cards with a fan perk.
            if (!p.Pending) { if (p.Key != "생존") extras += p.Gold; return; }
            potBase += p.Base;
            potGold += p.Gold;
            if (p.Key == "스킬")
            {
                Check(p.Mask == 4 && p.Gold == Run.Traits[8].Gain * p.Factor + p.Revalued, "incorrect skill card");
                ++skillPayments[p.Who.Kind];
            }
            if (p.Key is "상태이상" or "패시브")
            {
                Check(p.Mask == (p.Key == "상태이상" ? 1 : 2), "wrong condition trait");
                if (p.Key == "패시브")
                {
                    Check(p.Gold == Run.Traits[12].Gain * p.Factor + p.Revalued, "wrong passive payment");
                    ++passivePayments[p.Who.Kind];
                    if (p.Who.HasFinisher) ++finishersPaid;
                    else ++genericPaid;
                }
                ++procsPaid;
            }
        };
        run.Start();
        for (int step = 0; step < 240 && !run.Match.Done; ++step)
        {
            run.Step(.25f);
            foreach (var f in fighters)
            {
                Check(f.Buildup.All(v => v is >= 0 and < 100) && f.Ailments.All(v => v is >= 0 and <= 4),
                    "invalid status meter");
                Check(f.HasArt || (!f.ArtCasting && !f.ArtResolving), "hidden art active");
                Check(f.HasFinisher ? !f.PassiveUsed && f.PassiveTime <= 0 :
                    !f.UltUsed && !f.UltCasting && f.UltTimer <= 0, "hidden passive active");
                for (int id = 0; id < f.Buildup.Length; ++id)
                    Check(f.Buildup[id] == 0 || exposed.Contains((f, id)), "hidden element buildup");
            }
        }
        Check(run.Match.Done && prices.SequenceEqual(fighters.Select(f => (f.Power, f.Chip))), "status repriced bets");
        foreach (var f in fighters)
        {
            Check(f.Hits == hits[f.Kind] && f.PassiveUsed == triggered.Contains(f) &&
                f.UltUsed == finishers.Contains(f), "hit, passive or finisher mismatch");
            bool backed = run.Bets.Contains(f);
            Check(passivePayments[f.Kind] == (backed && (f.PassiveUsed || f.UltUsed) ? 1 : 0) &&
                skillPayments[f.Kind] == (backed ? f.Casts : 0), "missing or duplicate ability payment");
        }
        Check(potBase == expected, "duplicate status or passive income");
        Check(run.Pot == 0 && run.Actions == extras && run.BankedPot == (run.Pick.Alive ? potGold : 0) &&
            run.Forfeit <= potGold && (run.Pick.Alive ? run.Forfeit == 0 : run.Forfeit > 0 || potGold == 0),
            "the pot follows the pick");
    }
    Check(elements.All(c => c > 0) && passives.All(c => c > 0) && arts.All(c => c > 0) &&
          lingering > 0 && procsPaid > 0, "insufficient affliction coverage");
    Check(combos.All(c => c > 0) && basics.All(c => c > 0) && finishersPaid > 0 && genericPaid > 0,
        "missing loadout, class skill or passive payment");
    Console.WriteLine($"Abilities OK | four combinations {string.Join("/", combos)}, passive payments {finishersPaid} finishers, {genericPaid} generic");
    Console.WriteLine($"Conditions OK | {samples} matches, {elements.Sum()} applications, {passives.Sum()} passives, " +
        $"{arts.Sum()} arts, {ticks} status hits ({lingering} after death)");

    // Force the poisoner to die immediately before two of their outstanding
    // ticks: one lands a kill and the other earns an assist on a burning foe.
    var fixture = Enumerable.Range(0, 4096).Select(seed => new Battle(seed)).First(b =>
        !b.Fighters[0].HasArt && b.Fighters[0].Element == 0 &&
        !b.Fighters[7].HasArt && b.Fighters[7].Element == 3);
    var poisoner = fixture.Fighters[0];
    var burner = fixture.Fighters[7];
    var victim = fixture.Fighters[2];
    var shared = fixture.Fighters[4];
    void Arm(Fighter owner, Fighter target, int id)
    {
        target.AppliedBy[id] = owner;
        target.Ailments[id] = 1;
        target.Pulse[id] = 0;
    }
    poisoner.Hp = victim.Hp = 1;
    shared.Hp = (shared.MaxHp * 3 + 50) / 100 + 1;
    shared.PassiveUsed = !shared.HasFinisher;
    Arm(burner, poisoner, 3);
    Arm(poisoner, victim, 0);
    Arm(poisoner, shared, 0);
    Arm(burner, shared, 3);
    fixture.Give(poisoner, 1);
    int poisonTicks = 0;
    fixture.OnEvent = (actor, _, key, _) =>
    {
        if (key != "지속 피해" || actor != poisoner) return;
        Check(actor.Fire && actor.WeaponElement == 3 && actor.DamageElement == 0, "old poison became burn");
        ++poisonTicks;
    };
    fixture.Step(1f / 60);
    Check(poisonTicks == 2 && !poisoner.Alive && !victim.Alive && !shared.Alive && poisoner.Kills == 1 &&
        poisoner.Assists == 1 && poisoner.Hits == 0 && burner.Kills == 2, "posthumous damage or assist");
    foreach (var f in fixture.Fighters.Where(f => f.Alive && f != burner))
    {
        f.UltUsed = true;
        f.Hp = 1;
        Arm(poisoner, f, 0);
    }
    fixture.Step(1f / 60);
    Check(fixture.Done && fixture.Alive == fixture.Goal && fixture.Fighters.Count(f => f.Alive) == fixture.Goal,
        "simultaneous damage overshot survivor quota");
}

static void TestFireSword()
{
    int artBurns = 0, replaced = 0, casts = 0, ticks = 0, paid = 0;
    for (int seed = 0; seed < 24; ++seed)
    {
        var r = new Run(seed);
        var b = r.Match;
        var original = b.Fighters.ToDictionary(f => f.Kind, f => (f.Attack, f.ArtId, f.Element, f.HasArt));
        var pick = b.Fighters[seed % 8];
        r.Bet(pick);
        r.Cards.Add(11);
        r.CardLevels.Add(1);
        r.Start();
        // Isolate fire buildup: every gladiator holds the sword from the first tick.
        foreach (var f in b.Fighters)
        {
            b.Give(f, 1);
            b.Give(f, 1);
            Check(f.Fire && f.Imbued && f.WeaponElement == 3 && f.ElementName == "화상" &&
                f.Element == original[f.Kind].Element && f.Attack == (original[f.Kind].Attack * 14 + 5) / 10,
                "enchantment display, natural element or attack changed");
        }
        int procs = 0, chainBonus = 0;
        int potGold = 0, extras = 0;
        r.OnPayment = p =>
        {
            if (!p.Pending) { if (p.Key != "생존") extras += p.Gold; return; }
            potGold += p.Gold;
            chainBonus += p.Gold - p.Base;
        };
        r.OnEvent = (source, victim, key, value) =>
        {
            if (key == "상태이상")
            {
                Check(value == 3 && victim.AppliedBy[3] == source, "fire sword did not replace natural element");
                if (source.HasArt) ++artBurns;
                else if (original[source.Kind].Element != 3) ++replaced;
                if (source == pick && pick.Alive) ++procs;
            }
            if (key == "지속 피해")
            {
                Check(source.DamageElement == 3 && victim.AppliedBy[3] == source && value is > 0 and <= 5,
                    "incorrect burn damage or source");
                ++ticks;
            }
            if (key == "스킬" && value == 2)
            {
                Check(original[source.Kind].HasArt && source.ArtId == original[source.Kind].ArtId,
                    "weapon enchantment changed art");
                ++casts;
            }
        };
        for (int step = 0; step < 240 && !b.Done; ++step)
        {
            r.Step(.25f);
            foreach (var f in b.Fighters)
                for (int i = 0; i < f.Buildup.Length; ++i)
                    Check(i == 3 || f.Buildup[i] == 0, "hidden elemental buildup under fire sword");
        }
        Check(b.Done && potGold == procs * Run.Traits[11].Gain + chainBonus && r.Actions == extras && r.BankedPot == (pick.Alive ? potGold : 0), "burn income counted ticks as procs");
        paid += procs;
        b.NextDay();
        foreach (var f in b.Fighters.Where(f => f.Returning))
            Check(!f.Fire && f.Imbued == !f.HasArt && f.WeaponElement == f.Element &&
                (f.Attack, f.ArtId, f.Element, f.HasArt) == original[f.Kind],
                "fire sword altered next day's loadout");
    }
    Check(artBurns > 0 && replaced > 0 && casts > 0 && ticks > 0 && paid > 0, "missing sword coverage");
    Console.WriteLine($"Fire sword OK | {artBurns} burns by art users, {replaced} by other elements, {casts} arts, {ticks} ticks, {paid} payouts");
}

int n = args.Length > 0 ? int.Parse(args[0]) : 64;
// ARENA_ECONOMY_ONLY=1 skips the rule checks while tuning prices.
if (Environment.GetEnvironmentVariable("ARENA_ECONOMY_ONLY") == null)
{
    NoteChecks.RunAll();
    DealContractChecks.RunAll();
    TriggerNoteChecks.RunAll();
    WagerChecks.RunAll();
    PayoutChecks.RunAll();
    StarterChecks.RunAll();
    CoopChecks.RunAll();
    SideChecks.RunAll();
    Console.WriteLine("Co-op OK | shared fight, synchronized orders, restored results and locked odds");
    TestCombat();
    TestReversals();
    TestConditions();
    TestFireSword();
    Econ.TestStake();
    Econ.TestCards();
    Econ.TestShop();
    Econ.TestDebt();
    Econ.TestSavedContract();
    Econ.TestAgreements();
    Extra.TestGoods();
    Extra.TestCrowd();
    Extra.TestCombos();
    Extra.TestFortune();
    Extra.TestPot();
    Extra.TestNotes();
    Extra.TestSavings();
    Extra.TestThinning();
    Extra.TestHazards();
}
if (n > 0)
{
    int prices = args.Length > 2 ? int.Parse(args[2]) : 100;
    Check(prices is >= 1 and <= 1000, "invalid card price percentage");
    // Apply trial values after the regression checks against production defaults.
    if (args.Length > 1)
    {
        var schedule = args[1].Split(',').Select(int.Parse).ToArray();
        Check(schedule.Length == Run.Debts.Length && schedule.All(x => x > 0), "invalid schedule");
        schedule.CopyTo(Run.Debts, 0);
    }
    Console.WriteLine($"Economy | {n} seeds each, card prices {prices}%, no throws | {string.Join(" / ", Run.Debts)}");
    Console.WriteLine("Strategy   | cumulative repayment rate | median gross per contract | mean cards, levels, paid rerolls | mean stake | mean days skipped, notes");
    foreach (string strategy in Econ.Strategies) Econ.Estimate(strategy, n, prices);
}

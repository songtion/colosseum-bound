using System.Text.Json;

// Rules for the gold wager on one fighter and for cards that carry their own
// payout. Fixtures use production sources and never look ahead inside a trial.
static class Econ
{
    public static readonly string[] Strategies = {"flat-20", "casual", "favorite", "longshot", "builder", "all-in", "early"};

    static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }
    static Run Resume(Run r) =>
        Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));
    static int[] Ones(int n) => Enumerable.Repeat(1, n).ToArray();
    static Run Fresh(int seed, int gold = 0, params int[] cards) =>
        Run.Restore(new Run(seed).Capture() with { Gold = gold, Stake = Math.Min(Run.OpeningStake, gold), Cards = cards, Brands = null, CardLevels = Ones(cards.Length) });
    static Run Begin(int seed, int pick, int gold, int stake, params int[] cards)
    {
        var r = Fresh(seed, gold, cards);
        r.Bet(r.Match.Fighters[pick]);
        r.SetStake(stake);
        r.Start();
        return r;
    }
    static void Emit(Run r, int a, int b, string key) =>
        r.Match.OnEvent(r.Match.Fighters[a], r.Match.Fighters[b], key, 0);
    // Advance the real tick clock without random combat callbacks.
    static void Elapse(Run r, float dt)
    {
        var events = r.Match.OnEvent;
        r.Match.OnEvent = null;
        r.Step(dt);
        r.Match.OnEvent = events;
    }
    static void PlayToShop(Run r, int pick = 0)
    {
        r.Bet(r.Match.Fighters[pick]);
        r.Start();
        r.Step(120);
        Check(r.Phase == Phase.Result, "match stalled");
        r.OpenShop();
    }
    static void Reject(Run.State state, string what)
    {
        try { Run.Restore(state); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("accepted invalid save: " + what);
    }
    // A run in its second contract, signed after the first match or on the deadline.
    static Run Second(int gold = 0, bool early = true)
    {
        var r = new Run(0);
        for (int day = 1; day <= (early ? 1 : 3); ++day)
        {
            PlayToShop(r);
            if (day < (early ? 1 : 3)) r.Advance();
        }
        r = Run.Restore(r.Capture() with { Gold = r.Due });
        Check(r.Repay() && r.CanRenew, "fixture repayment");
        Check(r.Renew(r.Remaining >= 2 && r.BonusNeedsExchange ? -2 : -1), "fixture renewal");
        // A negative amount keeps the balance the renewal left.
        if (gold < 0) gold = r.Gold;
        return Run.Restore(r.Capture() with { Gold = gold, Stake = Math.Min(r.Stake, gold), Cards = Array.Empty<int>(), Brands = null, CardLevels = Array.Empty<int>() });
    }

    public static void Demo()
    {
        // Match ProofRun, including its legacy tier flag and ticket fixture.
        int found = 0;
        for (int seed = 0; found < 16 && seed < 2000; ++seed)
        {
            var state = new Run(seed).Capture();
            var r = Run.Restore(state with
            {
                Gold = Run.OpeningStake, StakeCap = 2, StakeLevel = 2,
                Battle = state.Battle with { TierDay = 99 }
            });
            var f = r.Match.Fighters.Single(f => f.Kind == 6);
            r.Bet(f);
            r.Start();
            bool fall = false, passive = false, finisher = false, art = false, status = false;
            r.OnEvent = (a, b, k, v) =>
            {
                fall |= k == "낙사" && r.Match.Time > 4.7f;
                passive |= k == "패시브";
                finisher |= k == "역전기";
                art |= k == "스킬" && v == 2;
                status |= k == "상태이상";
            };
            r.Step(120);
            if (!f.Alive || !fall || !passive || !finisher || !art || !status || r.Gold<51 || r.Actions!=0) continue;
            r.OpenShop();
            int left = r.Gold - r.ItemCost(r.ItemStock[0]);
            if (left <= 0 || left >= r.Due || r.CardPrice(r.Sale[0]) + r.CardPrice(r.Sale[2]) > 12) continue;
            Console.WriteLine($"{seed} {f.Name} {f.Species} | {r.Gold}G {string.Join(", ", r.Sale.Select(i => Run.Traits[i].Name))} rem={left}G");
            ++found;
        }
    }

    public static void TestStake()
    {
        var r = Resume(new Run(4643));
        Check(r.Phase == Phase.Betting && r.Gold == Run.Loans[0] && r.Loan == Run.Loans[0] && r.Due == Run.Debts[0] &&
            r.Cards.Count == 0 && r.Bets.Count == 0 && r.Inventory.All(v => v == 0) && r.Rush == 0 && !r.Rushed &&
            r.Stake == Run.OpeningStake && r.TotalStake == Run.OpeningStake && r.StakeCap == 0, "opening loan");
        Check(Run.Loans.Zip(Run.Debts).All(p => p.Second >= p.First), "a contract that lends more than it collects");
        Check(!r.SetStake(Run.OpeningStake) && r.SetStake(0) && r.Stake == r.StakeFloor && !r.RaiseStake(-5) &&
            r.SetStake(500) && r.Stake == 40 && !r.RaiseStake(5) && r.SetStake(Run.OpeningStake), "wager limits");
        r.Start();
        Check(r.Phase == Phase.Betting, "match started without a pick");
        r.Bet(r.Match.Fighters[0]);
        r.Bet(r.Match.Fighters[3]);
        Check(r.Bets.Count == 1 && r.Pick == r.Match.Fighters[3], "second pick did not replace the first");
        r.Undo();
        Check(r.Pick == null, "undo");

        Check(r.StakeLimit == 40 && r.StakeFloor == 5, "opening table");
        var raised = Run.Restore(r.Capture() with { StakeCap = 1 });
        var full = Run.Restore(r.Capture() with { StakeCap = 2 });
        Check(raised.StakeLimit==60 && full.AllIn && full.StakeLimit==r.Gold, "raised stake limits");
        Check(Run.FormatOdds(6) == "×1.5" && Run.FormatOdds(9) == "×2.25" && Run.FormatOdds(8) == "×2" &&
            Run.FormatOdds(11) == "×2.75" && Run.FormatOdds(100) == "×25", "odds text");

        // Both outcomes. The wager leaves the balance at the start of the match.
        var preview = new Battle(4643);
        preview.Step(100);
        int winner = preview.Fighters.FindIndex(f => f.Alive), loser = preview.Fighters.FindIndex(f => !f.Alive);
        var lost = Begin(4643, loser, 30, 20);
        Check(lost.Gold == 10 && lost.Stake == 20 && lost.TotalStake == 20 &&
            !lost.SetStake(5) && !lost.RaiseStake(5), "escrow or wager change after the start");
        lost.Step(100);
        Check(lost.Phase == Phase.Result && lost.Gold == 10 && lost.Survival == 0 && lost.Actions == 0,
            "a dead pick returned the wager");

        var won = Begin(4643, winner, 30, 20);
        var pick = won.Pick;
        int quarters = won.OddsQuarters(pick);
        int expected = 20 * quarters / 4, paid = 0;
        Check(won.SurvivalReturn(pick) == expected, "quoted return");
        won = Resume(won);
        won.OnPayment = p =>
        {
            Check(p.Key != "예치 이자", "savings interest was removed");
            Check(p.Key == "생존" && p.Gold == expected && p.Mask == 0, "survival payment");
            ++paid;
        };
        won.Step(100);
        Check(paid == 1 && won.Survival == expected && won.Gold == 10 + expected && won.Actions == 0,
            "stake × odds settlement");
        won.OpenShop();
        won.Advance();
        Check(won.Phase == Phase.Betting && won.Stake == Math.Clamp(20, won.StakeFloor, won.StakeLimit) && won.Bets.Count == 0 && won.Survival == 0 && !won.Rushed,
            "last wager not kept as the next default");
        var spent = Run.Restore(won.Capture() with { Gold = 12, Stake = 12 });
        Check(!spent.SetStake(500) && spent.Stake == 12 && spent.SetStake(5) && spent.TotalStake == 5,
            "wager above the balance");
        Reject(won.Capture() with { Stake = won.Gold + 1 }, "wager above the balance");
        Check(Run.Restore(won.Capture() with { Stake = 0 }).Stake == won.StakeFloor, "clamp obsolete low wager");

        // An empty purse gets an emergency advance before the next match, at a price.
        var broke = Begin(4643, loser, 20, 20);
        broke.Step(100);
        broke.OpenShop();
        int owed = broke.Due;
        Check(broke.Gold == 0 && broke.Rush == 0, "broke fixture");
        broke.Advance();
        Check(broke.Phase == Phase.Betting && broke.Rushed && broke.Rush == 1 && broke.Gold == broke.RushGold &&
            broke.Due == owed + broke.RushCost && broke.Stake == broke.RushGold && broke.RushDebt == broke.RushCost, "emergency advance");
        broke = Resume(broke);
        Check(broke.Rush == 1 && broke.Due == owed + broke.RushCost, "advance lost on restore");
        Reject(broke.Capture() with { Due = int.MaxValue }, "debt outside the save range");
        Reject(broke.Capture() with { Rush = -1 }, "negative advances");
        var solvent = Begin(4643, loser, 25, 20);
        solvent.Step(100);
        solvent.OpenShop();
        solvent.Advance();
        Check(!solvent.Rushed && solvent.Rush == 0 && solvent.Gold == 5 && solvent.Stake == 5 && solvent.Due == owed,
            "advance with a wager still in hand");

        // Measured survival price, visible rank and goal are all reflected in the quote.
        for (int seed = 0; seed < 40; ++seed)
        {
            var run = new Run(seed);
            for (int day = 1; day <= 2; ++day)
            {
                foreach (var fighter in run.Match.Fighters)
                {
                    int price = Math.Min(Run.MaxOdds,(int)Math.Round(run.SurvivalOdds(fighter) *
                        Run.RankBoost[run.Match.PowerRank(fighter)-1] * Run.GoalBoost[run.Match.Goal-1]));
                    Check(run.BaseOdds(fighter)==price && run.OddsQuarters(fighter)==price && price>=4, "incorrect quote");
                }
                if (day == 1) { PlayToShop(run); run.Advance(); }
            }
        }

        var plain = Second(-1);
        Check(plain.Loan == Run.Loans[1] && plain.Gold == plain.Loan && plain.Rush == 0 &&
            plain.Due == Run.Debts[1] && plain.Principal == Run.Debts[1], "second loan");
        Console.WriteLine("Stake OK | opening loan, emergency advance, single pick, escrow, stake × odds, caps, second loan");
    }

    public static void TestCards()
    {
        Check(Run.ClassicCards.Length == 70 && Run.SeriesCards.Length == 70 && Run.Traits.Take(23).Select(t=>t.Name).SequenceEqual(new[]
            {"삼연격","연막","급소","사형 선고","반사경","배수진","대역전","쌍날","공명","추격자","나락의 손","병든 성배",
             "두 번째 심장","외줄타기","곡예사","카운터 잭팟","독촉장","불장난","배신의 값","청부 살인","동반 입상","유언장","마지막 숨"}),
            "changed card IDs");
        Check(Run.Traits.All(t => Run.Tags.Contains(t.Tag) && t.Explain.Length > 0 && t.Badge.Length > 0 &&
            t.Price > 0 && t.Gain >= 0 && t.Rarity is >=0 and <=2), "card text, tag or price");
        Check(Run.Tags.All(tag => Run.Traits.Count(t => t.Tag == tag) >= 2), "tag without a partner");

        var payments = new List<Run.Payment>();
        void Expect(string key, int amount, int mask)
        {
            Check(payments.Count == 1, $"expected one payment for {key}, got {payments.Count}");
            var p = payments[0];
            // Combinations multiply on top. They have their own checks.
            Check(p.Key == key && p.Base == amount && p.Gold == amount * p.Factor + p.Revalued && p.Mask == mask && !string.IsNullOrEmpty(p.Expression),
                $"wrong payout {p.Key} {p.Gold} mask {p.Mask}, expected {key} {amount} mask {mask}");
            payments.Clear();
        }
        void Silent(string what)
        {
            Check(payments.Count == 0, "unexpected payment: " + what);
        }

        // The same event may pay multiple cards at once regardless of their positions.
        int seed = 0, slot = -1;
        for (; seed < 2000 && slot < 0; ++seed)
            slot = new Run(seed).Match.Fighters.FindIndex(x => x.Agility >= 25);
        --seed;
        Check(slot >= 0, "no fast critical fighter");
        var r = Begin(seed, slot, 0, 0, 0, 2, 7, 3, 4);
        r.OnPayment = payments.Add;
        var f = r.Pick;
        int other = slot == 0 ? 1 : 0;
        Check(r.FiredMask == 0 && r.CardValue(0) == 2 && r.CardValue(1) == 5, "lines and card values");
        f.Hits = 1;
        Emit(r, slot, other, "정타"); Silent("first hit");
        Emit(r, slot, other, "치명타"); Expect("치명타", 5, 2);
        f.Hits = 60;
        Emit(r, slot, other, "정타"); Expect("정타", 2 + 15, 5);
        Emit(r, slot, other, "처치"); Expect("처치", 10, 8);
        Emit(r, slot, other, "패링"); Expect("패링", 10, 16);
        Emit(r, other, slot, "정타"); Silent("another fighter's hit");
        Emit(r, slot, other, "도움"); Silent("event without a card");
        r.CardLevels[3] = 3;
        r = Resume(r);
        r.OnPayment = payments.Add;
        Emit(r, slot, other, "처치"); Expect("처치", 50, 8);
        Check(r.Pot >= 2 + 4 + 10 + 10 + 50 && r.Gold == 0 && r.Actions == 0, "card income waits in the pot");

        var rich = Begin(seed, slot, 120, 120, 0, 3);
        rich.OnPayment = payments.Add;
        rich.Pick.Hits = 3;
        Check(rich.Stake == 60, "large wager limit");
        Emit(rich, slot, other, "정타"); Expect("정타", 2, 1);
        Emit(rich, slot, other, "처치"); Expect("처치", 10, 2);
        var blood = Second(40);
        blood.Advance();
        blood = Run.Restore(blood.Capture() with { Cards = new[] { 3, 0 }, Brands = null, CardLevels = Ones(2), Bloody = true });
        blood.Bet(blood.Match.Fighters[0]);
        blood.SetStake(40);
        blood.Start();
        blood.OnPayment = payments.Add;
        blood.Pick.Hits = 3;
        Check(blood.Stake == Math.Min(40, blood.BaseLimit), "second contract minimum limit");
        Emit(blood, 0, 1, "처치"); Expect("처치", 10 * 3, 1);
        Emit(blood, 0, 1, "정타"); Expect("정타", 2, 2);

        // Timed windows: dodge then hit, parry then counter, passive then four seconds.
        r = Begin(347, 0, 0, 0, 14, 15, 22, 13, 1);
        r.OnPayment = payments.Add;
        f = r.Pick;
        f.Hits = 1;
        f.Pos = default;
        Emit(r, 0, 1, "정타"); Silent("plain hit without a hit card");
        Emit(r, 0, 1, "회피"); Expect("회피", 6, 16);
        r = Resume(r);
        r.OnPayment = payments.Add;
        f = r.Pick;
        f.Hits = 1;
        Elapse(r, 1.5f);
        f.Pos = default;
        Emit(r, 0, 1, "정타"); Expect("정타", 8, 1);
        Emit(r, 0, 1, "정타"); Silent("second hit after one dodge");
        Emit(r, 0, 1, "회피"); Expect("회피", 6, 16);
        Elapse(r, 2.02f);
        f.Pos = default;
        Emit(r, 0, 1, "정타"); Silent("hit after the dodge window");
        Emit(r, 0, 1, "패링"); Silent("parry without a parry card");
        Emit(r, 0, 1, "공격");
        r = Resume(r);
        r.OnPayment = payments.Add;
        f = r.Pick;
        f.Hits = 1;
        f.Pos = default;
        Emit(r, 0, 1, "정타"); Expect("정타", 15, 2);
        Emit(r, 0, 1, "정타"); Silent("second counter");
        Emit(r, 0, 1, "패링");
        Emit(r, 0, 2, "공격");
        Emit(r, 0, 1, "정타"); Silent("counter after changing target");
        Emit(r, 0, 1, "패링");
        Emit(r, 0, 1, "공격");
        Emit(r, 1, 0, "회피");
        Emit(r, 0, 1, "정타"); Silent("counter that was dodged");
        Emit(r, 0, 0, "역전기"); Silent("passive without its card");
        Emit(r, 0, 1, "정타"); Expect("정타", 5, 4);
        Emit(r, 0, 1, "스킬"); Expect("스킬", 5, 4);
        Elapse(r, 4.05f);
        f.Pos = default;
        Emit(r, 0, 1, "정타"); Silent("last breath after four seconds");
        f.Pos = Battle.ArenaBounds * new System.Numerics.Vector2(.79f, 0);
        Emit(r, 0, 1, "처치"); Silent("inside the rim");
        f.Pos = Battle.ArenaBounds * new System.Numerics.Vector2(.8f, 0);
        Emit(r, 0, 1, "처치"); Expect("처치", 25, 8);
        Emit(r, 0, 1, "회피"); Expect("회피", 6, 16);

        // Status cards. Bleed is not a damage over time payout.
        r = Begin(347, 0, 0, 0, 16, 11, 17, 18, 19);
        r.OnPayment = payments.Add;
        f = r.Pick;
        f.Hits = 1;
        foreach (int id in new[] { 0, 3 })
        {
            f.DamageElement = id;
            Emit(r, 0, 2, "지속 피해"); Expect("지속 피해", 2, 1);
        }
        f.DamageElement = 1;
        Emit(r, 0, 2, "지속 피해"); Silent("bleed tick");
        Check(f.Hits == 1, "tick counted as a hit");
        Emit(r, 0, 2, "상태이상"); Expect("상태이상", 12, 2);
        Emit(r, 0, 2, "정타"); Silent("hit without fire");
        r.Match.Give(f, 1);
        Emit(r, 0, 2, "정타"); Expect("정타", 2, 4);
        // A thief of a thrown item, and the strongest fighter of the day.
        r.Match.Give(r.Match.Fighters[3], 0);
        Emit(r, 4, 4, "회복");
        Emit(r, 0, 4, "정타"); Expect("정타", 2, 4);
        Emit(r, 0, 3, "정타"); Expect("정타", 2 + 5, 12);
        int top = r.Match.Fighters.FindIndex(x => x != f && x.Power == r.Match.Fighters.Max(y => y.Power));
        int weak = r.Match.Fighters.FindIndex(x => x != f && x.Power < r.Match.Fighters.Max(y => y.Power));
        Emit(r, 0, weak, "처치"); Silent("contract on a weaker fighter");
        if (top >= 0) { Emit(r, 0, top, "처치"); Expect("처치", 80, 16); }

        // The will salvages 30 percent plus 10 per extra level without applying the odds.
        r = Begin(347, 0, 50, 50, 21, 3);
        r.OnPayment = payments.Add;
        Check(r.Stake == 25, "will fixture stake");
        Emit(r, 0, 2, "처치"); Expect("처치", 10, 2);
        r.CardLevels[0] = 2;
        Emit(r, 3, 0, "처치"); Expect("유언장", 4, 1);
        Check(r.Actions == 4 && r.Gold == 29 && r.Forfeit == 10 && r.Pot == 0, "the pot dies with the pick, the will saves its share");
        r = Begin(347, 0, 0, 0, 21);
        r.OnPayment = payments.Add;
        Emit(r, 3, 0, "처치"); Silent("will without income");

        // Survival cards land in the pot before the odds are applied.
        var preview = new Battle(347);
        preview.Step(100);
        int winner = preview.Fighters.FindIndex(x => x.Alive), loser = preview.Fighters.FindIndex(x => !x.Alive);
        r = Begin(347, winner, 20, 20, 20, 6);
        r.OnPayment = payments.Add;
        r.Step(100);
        bool upset = r.BaseOdds(r.Pick) >= Run.UpsetOdds;
        int together = (20 * (r.Match.Goal - 1) + (upset ? 60 : 0)) * (upset ? Run.ComboStart[0] : 1);
        bool weakest = r.Pick.Power == r.Match.Fighters.Min(x => x.Power);
        Check(payments.Count == (weakest ? 3 : 2) && payments[^1].Key == "생존" && payments[0].Key == "생존 카드" &&
            payments[0].Gold == together && payments[0].Mask == (upset ? 3 : 1) && payments[0].Pending &&
            (!weakest || (payments[1].Key == "대이변" && payments[1].Gold == together)) &&
            r.Pot == 0 && r.Actions == (weakest ? together : 0) &&
            r.Survival == (20 + together) * r.OddsQuarters(r.Pick)/4, "survival cards");
        payments.Clear();
        r = Begin(347, loser, 0, 0, 20, 6);
        r.OnPayment = payments.Add;
        r.Step(100);
        Silent("survival card for a dead pick");
        int upsets = 0;
        for (int s = 0; s < 400 && upsets < 3; ++s)
        {
            // A long shot carries its own fortune, so the match is played with the pick in place.
            bool lived = false;
            var trial = new Run(s);
            foreach (int long_ in Enumerable.Range(0, 8).Where(i => trial.BaseOdds(trial.Match.Fighters[i]) >= Run.UpsetOdds))
            {
                r = Begin(s, long_, 0, 0, 6);
                payments.Clear();
                r.OnPayment = payments.Add;
                r.Step(100);
                if (lived = r.Pick.Alive) break;
            }
            if (!lived) continue;
            var card = payments.Single(p => p.Key == "생존 카드");
            // The lowest-power survivor earns the additional upset payment.
            Check(card.Gold == 60 && r.BankedPot == card.Gold && r.Actions == card.Gold *
                (r.Pick.Power == r.Match.Fighters.Min(x => x.Power) ? Run.ComboStart[Run.Upheaval]-1 : 0),
                "upset card on a long shot");
            payments.Clear();
            ++upsets;
        }
        Check(upsets == 3, "no surviving long shot");

        // Real ring-outs and replay from the middle of a fight for every card.
        int shover = -1;
        for (seed = 0; seed < 100 && shover < 0; ++seed)
        {
            var b = new Battle(seed);
            b.OnEvent = (who, _, key, _) => { if (key == "낙사" && shover < 0) shover = b.Fighters.IndexOf(who); };
            b.Step(100);
        }
        --seed;
        Check(shover >= 0, "missing ring-out fixture");
        r = Begin(seed, shover, 0, 0, 10, 3);
        int falls = 0, fallPay = 0, killPay = 0;
        r.OnEvent = (who, _, key, _) => { if (who == r.Pick && key == "낙사") ++falls; };
        r.OnPayment = p =>
        {
            if (p.Key == "낙사") { ++fallPay; Check(p.Gold == 60 * p.Factor + p.Revalued && p.Mask == 1, "ring-out card"); }
            if (p.Key == "처치") { ++killPay; Check(p.Gold == 10 * p.Factor + p.Revalued && p.Mask == 2, "kill card after a ring-out"); }
        };
        r.Step(100);
        Check(falls > 0 && fallPay == falls && killPay == r.Pick.Kills && killPay >= falls, "missing fall payment");

        var triggers = new int[Run.Traits.Length];
        var decks = Enumerable.Range(0,Run.Traits.Length).Chunk(Run.MaxCards);
        var covered = new HashSet<int>();
        int reloads = 0;
        foreach (var deck in decks)
        for (seed = 0; seed < 60; ++seed)
        {
            covered.UnionWith(deck);
            r = Begin(seed, seed % 8, 40, 40, deck);
            if (deck[0] == 15)
                foreach (var fighter in r.Match.Fighters)
                    r.Match.Give(fighter, r.Bets.Contains(fighter) ? 1 : 0);
            var control = new List<string>();
            var replay = new List<string>();
            static string Describe(Run.Payment p) => $"{p.Who?.Kind}/{p.Key}/{p.Mask}/{p.Expression}/{p.Gold}";
            void Count(Run.Payment p)
            {
                for (int i = 0; i < deck.Length; ++i)
                    if ((p.Mask & (1 << i)) != 0) ++triggers[deck[i]];
            }
            r.OnPayment = Count;
            r.Step(6.25f);
            var saved = Resume(r);
            r.OnPayment = p => { Count(p); control.Add(Describe(p)); };
            saved.OnPayment = p => replay.Add(Describe(p));
            r.Step(90);
            saved.Step(90);
            Check(control.SequenceEqual(replay) && r.Gold == saved.Gold && r.Survival == saved.Survival &&
                r.Actions == saved.Actions && r.Tickets == saved.Tickets && r.Due == saved.Due &&
                r.Memo.SequenceEqual(saved.Memo) && r.Cards.SequenceEqual(saved.Cards), $"card replay diverged, deck {deck[0]}, seed {seed}");
            ++reloads;
        }
        Check(covered.Count == Run.Traits.Length, "incomplete catalogue replay coverage");
        // The original 23 all pay on combat events. Later cards also include passive and shop-only effects.
        int unused = Array.IndexOf(triggers, 0, 0, 23);
        Check(unused < 0, "card never triggered in combat: " + (unused < 0 ? "" : Run.Traits[unused].Name));
        Console.WriteLine($"Cards OK | {covered.Count} cards, levels, timing windows, {reloads} combat reloads | {triggers.Count(n=>n>0)} triggered in combat");
    }

    public static void TestShop()
    {
        var r = new Run(11);
        Check(!r.BuyTrait(0) && !r.BuyItem(0) && !r.Shuffle(), "purchase outside the shop");
        PlayToShop(r);
        r = Run.Restore(r.Capture() with { Gold = 1000 });
        var counts = new int[Run.Traits.Length];
        int shelves = 0;
        for (int i = 0; i < 15; ++i)
        {
            Check(r.Sale.All(id => id >= 0) && r.Sale.Distinct().Count() == 3, "shelf needs three different cards");
            var stock = r.Sale.ToArray();
            Check(Resume(r).Sale.SequenceEqual(stock), "stock changed after reopening");
            foreach (int id in stock) ++counts[id];
            ++shelves;
            int fee = r.ShufflePrice, gold = r.Gold;
            Check(fee == (int)Math.Ceiling(4 * Math.Pow(1.2,i)) && r.Shuffle() && r.Gold == gold - fee, "reroll price");
        }
        for (int seed = 0; seed < 1000; ++seed)
        {
            var s = new Run(seed);
            PlayToShop(s);
            foreach (int id in s.Sale) ++counts[id];
            ++shelves;
        }
        Check(Run.ClassicCards.All(i=>counts[i]>0) && counts.Skip(70).All(n=>n==0), "classic card catalogue");

        // Buy, level up, fill the rack and exchange.
        r = new Run(12);
        PlayToShop(r);
        var poor = Run.Restore(r.Capture() with { Tickets = r.CardPrice(r.Sale[0]) - 1 });
        Check(!poor.BuyTrait(0) && poor.Cards.Count == 0, "card below its price without credit");
        int first = r.Sale[0], second = r.Sale[1];
        r = Run.Restore(r.Capture() with { Gold = 1000, Tickets = 20 });
        int cash = r.Gold, tickets = r.Tickets;
        Check(r.BuyTrait(0) && r.Gold == cash && r.Tickets == tickets - r.CardPrice(first) && r.Sale[0] == -1 &&
            r.Cards.SequenceEqual(new[] { first }) && r.LevelOf(first) == 1 && !r.BuyTrait(0), "first card");
        Check(r.BuyItem(0) && r.BuyItem(2) && r.Inventory[0] == 1 && r.Inventory[2] == 1 &&
            r.Gold == cash - Run.ItemPrice[0] - Run.ItemPrice[2], "items");
        // A duplicate on the shelf raises the level and keeps the slot count.
        r = Run.Restore(r.Capture() with { Sale = new[] { first, second, -1 } });
        cash = r.Gold; tickets = r.Tickets;
        Check(!r.NeedsExchange(0) && r.BuyTrait(0) && r.Cards.Count == 1 && r.LevelOf(first) == 2 &&
            r.Gold == cash && r.Tickets == tickets - r.CardPrice(first), "level up");
        var rack = Enumerable.Range(0, Run.Traits.Length).Where(id => id != second).Take(5).ToArray();
        r = Run.Restore(r.Capture() with { Cards = rack, Brands = null, CardLevels = new[] { 6, 1, 100, 1, 1 }, Sale = new[] { rack[0], second, rack[2] } });
        r.Training[rack[0]] = 1;
        r.Training[rack[3]] = 2;
        cash = r.Gold; tickets = r.Tickets;
        var limit = Run.Restore(r.Capture() with { CardLevels = new[] { int.MaxValue, 1, 100, 1, 1 } });
        Check(!limit.BuyTrait(0) && limit.Tickets == tickets && limit.LevelOf(rack[0]) == int.MaxValue, "unrepresentable upgrade charged tickets");
        Check(r.BuyTrait(0) && r.LevelOf(rack[0]) == 7 && r.Gold == cash && r.Tickets == tickets - r.CardPrice(rack[0]) &&
            r.Training[rack[0]] == 1, "purchase beyond Lv6 preserves training");
        Check(!r.NeedsExchange(2) && r.BuyTrait(2) && r.Cards.Count == 5 && r.LevelOf(rack[2]) == 101, "level up in a full rack");
        cash = r.Gold; tickets = r.Tickets;
        Check(r.NeedsExchange(1) && r.BuyTrait(1) && r.Selection == 1 && r.Gold == cash && r.Cards.SequenceEqual(rack),
            "full rack must ask for an exchange");
        Check(!r.Replace(7) && r.Replace(3) && r.Cards[3] == second && r.CardLevels[3] == 1 && r.Selection == -1 &&
            r.Gold == cash && r.Tickets == tickets - r.CardPrice(second) && r.Sale[1] == -1 &&
            r.Training[rack[3]] == 0 && r.Training[second] == 0, "exchange resets training");
        r = Resume(r);
        Check(r.Cards[3] == second && r.CardLevels.SequenceEqual(new[] { 7, 1, 101, 1, 1 }) && r.Training[rack[0]] == 1, "rack after restore");
        // Level alone must not remove a card from a legal shelf, including across days.
        r = Run.Restore(r.Capture() with { Banned = Enumerable.Range(Run.MinPool, Run.Traits.Length - Run.MinPool).ToArray() });
        r.Advance();
        bool returned = false;
        for (int day = 0; day < 2; ++day)
        {
            PlayToShop(r);
            r = Run.Restore(r.Capture() with { Gold = 1000 });
            var baseline = Run.Restore(r.Capture() with { CardLevels = Ones(r.Cards.Count) });
            for (int i = 0; i < 12; ++i)
            {
                Check(r.Shuffle() && baseline.Shuffle() && r.Sale.SequenceEqual(baseline.Sale), "shelf lost high-level card");
                returned |= r.Sale.Contains(rack[0]) || r.Sale.Contains(rack[2]);
            }
            if (r.Remaining > 0) r.Advance();
        }
        Check(returned, "high-level upgrades missing from the shelf");
        Console.WriteLine($"Shop OK | {shelves} shelves of three cards, levels beyond 6, exchange | {string.Join(" ", counts)}");
    }

    public static void TestDebt()
    {
        var fail = Run.Restore(new Run(33).Capture() with { Gold = 17, Stake = 17 });
        int due = fail.Due;
        for (int day = 1; day <= 3; ++day)
        {
            PlayToShop(fail);
            Check(fail.Remaining == 3 - day && fail.DeadlinePassed == (day == 3), "deadline");
            if (day == 1)
            {
                fail = Run.Restore(fail.Capture() with { Gold = 17 });
                Check(fail.BuyItem(0), "drain cash");
                int payment = fail.Gold;
                Check(fail.Repay() && fail.Due == due - payment && fail.Gold == 0, "partial repayment");
                var stock = fail.Sale.ToArray();
                Check(!fail.Repay() && !fail.Shuffle() && fail.Sale.SequenceEqual(stock) && fail.Cards.Count == 0, "overdraft");
            }
            if (day == 3 && fail.Gold >= fail.Due)
            {
                fail.Advance();
                Check(fail.Phase == Phase.Shop && fail.Match.Day == 3, "sufficient funds bypassed repayment");
            }
            if (day == 3) fail = Run.Restore(fail.Capture() with { Gold = 0 });
            fail.Advance();
            Check(fail.Phase == (day == 3 ? Phase.Lost : Phase.Betting), "missed payment");
        }
        var win = new Run(44);
        for (int day = 1; day <= Run.Debts.Length * 3; ++day)
        {
            int round = (day - 1) / 3;
            Check(win.Match.Day == day && win.Round == round && win.Bets.Count == 0 &&
                win.Survival == 0 && win.Actions == 0, "next day reset");
            PlayToShop(win);
            if (day % 3 == 1)
            {
                win = Run.Restore(win.Capture() with { Gold = win.Due + 5000 });
                int before = win.Gold, owed = win.Due;
                Check(owed == win.Principal && win.Repay() && win.Due == 0, "early payoff");
                Check(win.Gold == before - owed, "debt deducted twice");
            }
            Check(!win.Repay() && win.Due == 0, "repayment available after clearing");
            if (win.Phase == Phase.Won) break;
            win.Advance();
            if (day % 3 == 0)
            {
                Check(win.Phase == Phase.Shop && win.Match.Day == day && win.Round == round,
                    "mandatory renewal bypassed");
                Check(win.Renew() && win.Phase == Phase.Shop, "regular renewal");
                win.Advance();
            }
        }
        Check(win.Phase == Phase.Won, "last payment");
        Console.WriteLine("Debt OK | partial payment, default, early repayment, final victory");
    }

    public static void TestSavedContract()
    {
        int restores = 0, compared = 0;
        for (int seed = 0; seed < 6; ++seed)
        {
            var a = Fresh(seed, 60, 0, 3, 4, 8);
            var b = Resume(a); ++restores;
            foreach (var x in new[] { a, b })
            {
                x.Bet(x.Match.Fighters[seed % 8]);
                x.SetStake(35);
            }
            b = Resume(b); ++restores;
            Check(b.Stake == 30 && b.Pick.Kind == a.Pick.Kind, "wager before the match");
            a.Start(); b.Start();
            var first = new List<string>();
            var second = new List<string>();
            a.OnPayment = p => first.Add(p.Key + p.Gold);
            b.OnPayment = p => second.Add(p.Key + p.Gold);
            for (int i = 0; i < 400 && b.Phase == Phase.Fight; ++i)
            {
                a.Step(.25f);
                b.Step(.25f);
                if (i % 9 == 4)
                {
                    b = Resume(b); ++restores;
                }
                b.OnPayment = p => second.Add(p.Key + p.Gold);
            }
            Check(a.Phase == Phase.Result && b.Phase == Phase.Result && a.Gold == b.Gold &&
                a.Actions == b.Actions && a.Survival == b.Survival && first.SequenceEqual(second), "interrupted fight changed the result");
            compared += first.Count;
            b = Resume(b); ++restores;
            a.OpenShop(); b.OpenShop();
            Check(a.Sale.SequenceEqual(b.Sale), "shelf after restore");
            b = Resume(b); ++restores;
            Check(b.Phase == Phase.Shop && b.Gold == a.Gold && b.Cards.SequenceEqual(a.Cards), "shop restore");
        }
        var r = Fresh(5, 40, 0, 3);
        var state = r.Capture();
        int rejected = 0;
        void Bad(Run.State s, string what) { Reject(s, what); ++rejected; }
        Bad(state with { Bets = new[] { 0, 1 } }, "two picks");
        Bad(state with { Bets = new[] { 8 } }, "unknown fighter");
        Bad(state with { Stake = 41 }, "wager above the balance");
        Bad(state with { Stake = -1 }, "negative wager");
        Bad(state with { Cards = new[] { 0, 0 } }, "duplicate card");
        Bad(state with { Cards = new[] { 0, Run.Traits.Length } }, "unknown card");
        Bad(state with { Brands = null, CardLevels = new[] { 1 } }, "level count");
        Bad(state with { Brands = null, CardLevels = new[] { 0, 1 } }, "level zero");
        Bad(state with { Brands = null, CardLevels = new[] { 1, -1 } }, "negative level");
        Bad(state with { Training = new[] { -1 } }, "negative training");
        Bad(state with { Training = new[] { Run.TrainingGoal } }, "unapplied training");
        Bad(state with { Training = new int[Run.Traits.Length + 1] }, "unknown training ID");
        Check(Run.Restore(state with { Training = null }).Training.All(n => n == 0), "legacy save has training");
        Bad(state with { Cards = new[] { 0, 1, 2, 3, 4, 5 }, Brands = null, CardLevels = Ones(6) }, "six cards");
        Bad(state with { Sale = new[] { 1, 1, 2 } }, "duplicate stock");
        Bad(state with { Sale = new[] { 1, 2 } }, "short shelf");
        Bad(state with { Gold = -1 }, "negative gold");
        Bad(state with { Phase = Phase.Fight }, "fight without a pick");
        Bad(state with { Deadline = 5 }, "deadline beyond the pact");
        Bad(state with { Due = -1 }, "negative debt");
        Bad(state with { Inventory = new[] { 0, 0 } }, "inventory size");
        Bad(state with { Round = Run.Debts.Length }, "round");
        Console.WriteLine($"Contract OK | {restores} JSON restores, {compared} matching payments, {rejected} invalid saves rejected");
    }

    public static void TestAgreements()
    {
        // Early closing: tickets per skipped match, plus a card for two.
        var r = new Run(71);
        PlayToShop(r);
        Check(!r.CanRenew && !r.Renew(), "renewal before repayment");
        r = Run.Restore(r.Capture() with { Gold = r.Due + 3 });
        int bonus = r.BonusTrait;
        Check(Resume(r).BonusTrait == bonus, "bonus card changed after restore");
        Check(r.Repay() && r.CanRenew && r.Remaining == 2 && !r.Renew(0) && !r.Renew(-2), "renewal arguments");
        var late = Resume(r);
        Check(r.Renew() && r.Round == 1 && r.Match.Day == 1 && r.Phase == Phase.Shop && r.Gold == 3 + r.Loan && r.Loan == Run.Loans[1] &&
            r.Cards.SequenceEqual(new[] { bonus }) && r.LevelOf(bonus) == 1 &&
            r.Due == r.Principal && r.CreditDebt == 0 && r.Remaining == Run.Term && r.Tickets == late.Tickets + Run.RoundTickets + 2*Run.EarlyTickets, "two skipped matches");
        r.Advance();
        Check(r.Match.Day==2 && r.Phase==Phase.Betting && r.Remaining==Run.Term-1, "leave the cellar after signing");
        // A paid contract still charges for an empty purse.
        var empty = Resume(late);
        empty.Advance();
        Check(empty.Rushed && empty.Due == empty.RushCost && !empty.CanRenew && empty.Prepaid == empty.Principal, "advance after repayment");
        late = Run.Restore(late.Capture() with { Gold = 10 });
        late.Advance();
        PlayToShop(late);
        int held = late.Gold;
        Check(late.Remaining == 1 && late.Renew() && late.Gold == held + late.Loan &&
            late.Cards.Count == 0, "one skipped match");
        var due = new Run(71);
        for (int day = 1; day <= 3; ++day) { PlayToShop(due); if (day < 3) due.Advance(); }
        due = Run.Restore(due.Capture() with { Gold = due.Due });
        Check(due.Repay() && due.Remaining == 0 && due.Renew() && due.Gold == due.Loan && due.Cards.Count == 0, "on-time renewal");

        // A full rack must exchange or decline. An owned bonus card levels up.
        var full = new Run(71);
        PlayToShop(full);
        var rack = Enumerable.Range(0, Run.Traits.Length).Where(id => id != bonus).Take(5).ToArray();
        full = Run.Restore(full.Capture() with { Gold = full.Due, Cards = rack, Brands = null, CardLevels = Ones(5) });
        Check(full.Repay() && full.BonusNeedsExchange && !full.Renew() && !full.Renew(5), "exchange required");
        var declined = Resume(full);
        Check(full.Renew(2) && full.Cards[2] == bonus && full.Cards.Count == 5 && full.Gold == full.Loan, "exchange");
        Check(declined.Renew(-2) && declined.Cards.SequenceEqual(rack) && declined.Gold == declined.Loan, "declined card");
        var owned = new Run(71);
        PlayToShop(owned);
        rack[4] = bonus;
        owned = Run.Restore(owned.Capture() with { Gold = owned.Due, Cards = rack, Brands = null, CardLevels = new[] { 1, 1, 1, 1, 6 } });
        owned.Training[bonus] = 2;
        Check(owned.Repay() && !owned.BonusNeedsExchange && owned.Renew() && owned.LevelOf(bonus) == 7 &&
            owned.Cards.Count == 5 && owned.Training[bonus] == 2, "owned bonus card keeps training past Lv6");

        // One purchase on credit per contract, at 150% rounded up.
        Check(Run.CreditCost(12,true) == 18 && Run.CreditCost(9,true) == 14 && Run.CreditCost(25,true) == 38, "credit price");
        var c = new Run(9);
        PlayToShop(c);
        c = Run.Restore(c.Capture() with { Gold = 3, Tickets=0 });
        int card = c.Sale[0], price = c.ItemCost(1), owed = c.Due;
        Check(c.CanCredit && !c.BuyTrait(0) && !c.BuyTrait(0, true) && c.LevelOf(card)==0 &&
            c.BuyItem(1,true) && c.Gold == 3 && c.Inventory[1]==1 &&
            c.CreditDebt == Run.CreditCost(price,true) && c.Due == owed + c.CreditDebt, "only gold goods on credit");
        Check(!c.CanCredit && !c.BuyItem(0, true) && !c.BuyTrait(1, true), "second credit in one contract");
        c = Resume(c);
        Check(c.CreditDebt == Run.CreditCost(price,true) && !c.CanCredit, "credit after restore");
        var rich = new Run(9);
        PlayToShop(rich);
        rich = Run.Restore(rich.Capture() with { Gold = 500 });
        Check(!rich.BuyItem(0, true) && rich.CreditDebt == 0, "credit with enough gold");
        var last = new Run(9);
        for (int day = 1; day <= 3; ++day) { PlayToShop(last); if (day < 3) last.Advance(); }
        last = Run.Restore(last.Capture() with { Gold = 0 });
        Check(!last.CanCredit && !last.BuyItem(0, true), "credit on the deadline");

        // Restocks cost 20 percent more each time.
        var shop = new Run(9);
        PlayToShop(shop);
        shop = Run.Restore(shop.Capture() with { Gold = 20 });
        Check(shop.ShufflePrice == 4 && shop.Shuffle() && shop.Gold == 16 && shop.ShufflePrice == 5, "reroll price");
        Console.WriteLine("Agreements OK | early and required renewals, exchange, level-up bonus, credit, rerolls");
    }

    // Unattended play with pre-match information only. No item throws.
    public static void Estimate(string strategy, int samples, int prices)
    {
        int rounds = Run.Debts.Length;
        var records = Enumerable.Range(0, rounds).Select(_ => new List<int>()).ToArray();
        var cleared = new int[rounds];
        long cards = 0, levels = 0, rerolls = 0, staked = 0, bets = 0, skipped = 0, offers = 0;
        bool early = strategy == "early";
        bool builder = early || strategy == "builder";
        for (int seed = 0; seed < samples; seed++)
        {
            var r = new Run(seed);
            Random rng = new(seed + 911);
            int gross = 0;
            while (r.Phase == Phase.Betting)
            {
                int round = r.Round;
                var players = r.Match.Fighters.OrderByDescending(f => f.Power).ToArray();
                Check(r.Match.Day <= rounds*(Run.Term+1), "simulation exceeded the maximum number of matches");
                // Expected card income from visible stats only.
                double Score(Fighter f)
                {
                    double value = 0;
                    for (int i = 0; i < r.Cards.Count; ++i)
                    {
                        int id = r.Cards[i];
                        double rate = id switch
                        {
                            0 or 9 or 17 or 18 => f.Speed * 4,
                            2 => f.Speed * 6 * f.Crit,
                            7 => f.Agility >= 25 ? f.Speed * .3 : 0,
                            1 or 14 => f.Dodge * 20,
                            4 or 15 => f.Parry * 20,
                            3 or 19 => f.Attack * f.Speed / 12,
                            6 => r.BaseOdds(f) >= Run.UpsetOdds ? 1 : 0,
                            _ => 1
                        };
                        value += rate * r.CardValue(i);
                    }
                    // Card money is paid only if the pick lives. The odds show how likely that is.
                    return value * Math.Min(1, 3.6 / r.BaseOdds(f)) + f.Power * .2;
                }
                Fighter pick = strategy switch
                {
                    "casual" => players[rng.Next(4)],
                    "longshot" => players[^(1 + rng.Next(3))],
                    "builder" or "early" => r.Cards.Count == 0 ? players[0] : players.MaxBy(Score),
                    _ => players[0]
                };
                r.Bet(pick);
                // Never risk the money needed on the deadline, unless it is short anyway.
                int free = strategy != "all-in" && r.Gold >= r.Due || r.Remaining == 0 ? Math.Max(0, r.Gold - r.Due) : r.Gold;
                int stake = strategy switch
                {
                    "flat-20" => Run.OpeningStake,
                    "casual" => free / 4,
                    "favorite" => free / 2,
                    "longshot" => free / 5,
                    "all-in" => free,
                    _ => Math.Max(Run.OpeningStake, free / 3)
                };
                // Short on the deadline: everything goes in.
                if (r.Remaining == 0 && r.Gold < r.Due) stake = r.Gold;
                r.SetStake(stake / Run.StakeStep * Run.StakeStep);
                staked += r.Stake;
                ++bets;
                r.Start();
                r.Step(100);
                Check(r.Phase == Phase.Result, "economy match stalled");
                gross += r.Actions + r.Survival;
                r.OpenShop();
                if (r.Remaining == 0 || early && r.Gold >= r.Due)
                {
                    skipped += r.Remaining;
                    records[round].Add(gross);
                    gross = 0;
                    r.Repay();
                    if (r.Due == 0) cleared[round]++;
                    else
                    {
                        r.Advance();
                        Check(r.Phase == Phase.Lost, "default");
                        break;
                    }
                }
                if (r.Phase == Phase.Won) break;
                // The lender's nightly notes: builders take what their cards use, the rest the first note.
                if (r.OffersOpen)
                {
                    var notes = r.Offers;
                    int note = 0;
                    if (builder)
                    {
                        // Repeat seal first, then chain multipliers.
                        note = Array.FindIndex(notes, o => o.Kind == 8);
                        if (note < 0) note = Array.FindIndex(notes, o => o.Kind == 1);
                        if (note < 0) note = 0;
                    }
                    Check(r.TakeOffer(note) && !r.OffersOpen, "strategy offer");
                    ++offers;
                }
                // Card purchases cost tickets. Protect the repayment balance when rerolling.
                int Reserve() => r.Remaining == 1 || r.Gold >= r.Due ? r.Due : 0;
                bool Want(int id) => !builder || r.Cards.Count == 0 || r.Cards.Contains(id) ||
                    r.Cards.Any(c => Run.Traits[c].Tag == Run.Traits[id].Tag) || r.Cards.Count < 2;
                int limit = builder ? 2 : 0;
                for (int tries = 0; tries <= limit; ++tries)
                {
                    for (int slot = 0; slot < r.Sale.Length; ++slot)
                    {
                        int id = r.Sale[slot];
                        if (id < 0 || r.NeedsExchange(slot) || !Want(id)) continue;
                        int cost = Math.Max(1, (r.CardPrice(id)*prices + 50) / 100);
                        if (cost > r.Tickets) continue;
                        if (strategy == "casual" && r.Tickets - cost < 1) continue;
                        int before = r.Tickets;
                        r.ApplyTrialDiscount(r.CardPrice(id) - cost);
                        Check(r.BuyTrait(slot) && r.Tickets == before - cost, "strategy purchase");
                    }
                    if (tries == limit || r.Tickets < 2 || r.Gold - Reserve() < r.ShuffleCost + 20) break;
                    if (r.ShuffleCost > 0) ++rerolls;
                    Check(r.Shuffle(), "strategy reroll");
                }
                if (r.Due == 0)
                {
                    Check(r.Renew(r.Remaining >= 2 && r.BonusNeedsExchange ? -2 : -1), "economy renewal");
                }
                r.Advance();
            }
            Check(r.Phase is Phase.Won or Phase.Lost, "economy stopped without settlement");
            cards += r.Cards.Count;
            levels += r.CardLevels.Sum();
        }
        string Median(List<int> xs) => xs.Count == 0 ? "-" : xs.Order().ElementAt(xs.Count / 2).ToString();
        Console.WriteLine($"{strategy,-10} | {string.Join(" / ", cleared.Select(n => $"{100d * n / samples:F0}%"))}" +
            $" | {string.Join(" / ", records.Select(Median))} | {(double)cards / samples:F1}, {(double)levels / samples:F1}, {(double)rerolls / samples:F1}" +
            $" | {(double)staked / Math.Max(1, bets):F0}G" +
            $" | {(double)skipped / samples:F2}, {(double)offers / samples:F2}");
    }
}

// Only the economy experiment compiles this method. A non-default ticket price
// adjusts the test wallet before the real shop handles ownership and upgrades.
public sealed partial class Run
{
    internal void ApplyTrialDiscount(int difference) => Tickets += difference;
}

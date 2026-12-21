using System.Text.Json;

// Goods, the lender's nightly notes, no savings interest, the pot, the crowd,
// combinations, arena incidents and the thinning and branding of cards.
static class Extra
{
    static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }
    static Run Resume(Run r) =>
        Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));
    static Run With(Run r, int gold, int[] cards = null, int[] pocket = null, int[] levels = null)
    {
        var s = r.Capture();
        cards ??= s.Cards;
        return Run.Restore(s with
        {
            Gold = gold, Stake = s.Phase == Phase.Betting ? Math.Min(Math.Max(Run.MinStake, s.Stake), gold) : s.Stake,
            Cards = cards, CardLevels = levels ?? Enumerable.Repeat(1, cards.Length).ToArray(), Brands = null,
            Pocket = pocket ?? s.Pocket
        });
    }
    static Run Shop(int seed, int gold, int pick = 0)
    {
        var r = new Run(seed);
        r.Bet(r.Match.Fighters[pick]);
        r.Start();
        r.Step(120);
        r.OpenShop();
        return With(r, gold);
    }
    static void Emit(Run r, int a, int b, string key) =>
        r.Match.OnEvent(r.Match.Fighters[a], r.Match.Fighters[b], key, 0);
    static void Elapse(Run r, float dt)
    {
        var events = r.Match.OnEvent;
        r.Match.OnEvent = null;
        r.Step(dt);
        r.Match.OnEvent = events;
    }
    static void Reject(Run.State state, string what)
    {
        try { Run.Restore(state); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("accepted invalid save: " + what);
    }

    public static void TestGoods()
    {
        Check(Run.Goods.Length == 17 && Run.Goods.Select((g,i) => (i==Run.Policy ? g.Price==0 : g.Price>0) && g.Name.Length > 0 && g.Detail.Length > 0).All(ok=>ok) &&
            Run.Goods.Select(g => g.Name).Distinct().Count() == Run.Goods.Length, "goods catalogue");
        // The shelf: two different goods a day, unchanged by a card reroll or a reload.
        var seen = new HashSet<int>();
        for (int seed = 0; seed < 60; ++seed)
        {
            var s = Shop(seed, 500);
            var stock = s.GoodsSale.ToArray();
            Check(stock.All(g => g >= 0) && stock[0] != stock[1], "goods shelf");
            Check(s.Shuffle() && s.GoodsSale.SequenceEqual(stock) && Resume(s).GoodsSale.SequenceEqual(stock), "goods shelf moved");
            foreach (int g in stock) seen.Add(g);
        }
        Check(seen.Count == Run.Goods.Length - 1 && !seen.Contains(Run.Brand), "a good never reaches the shelf");

        var r = Shop(3, 500);
        int first = r.GoodsSale[0], second = r.GoodsSale[1];
        Check(r.BuyGood(0) && r.Gold == 500 - Run.Goods[first].Price && r.GoodsSale[0] == -1 && !r.BuyGood(0) &&
            r.BuyGood(1) && r.Pocket.SequenceEqual(new[] { first, second }), "buying goods");
        Check(With(r, 500, pocket: new[] { 0, 1 }).Pocket.Count == Run.PocketSize, "pocket fixture");
        var fullPocket = Shop(4, 500);
        fullPocket = With(fullPocket, 500, pocket: new[] { 0, 1 });
        Check(!fullPocket.BuyGood(0) && fullPocket.Gold == 500 && fullPocket.DropGood(0) && fullPocket.BuyGood(0), "pocket limit");
        Reject(fullPocket.Capture() with { Pocket = new[] { 0, 1, 2 } }, "pocket above its size");
        Reject(fullPocket.Capture() with { Pocket = new[] { 99 } }, "unknown good");

        // Day goods work on the betting screen only and end with the match.
        var shop = With(Shop(5, 100), 100, pocket: new[] { Run.Scale, Run.Gilding });
        Check(!shop.UseGood(0) && shop.GoodBlock(0) != null && shop.Pocket.Count == 2, "day good used in the cellar");
        shop.Advance();
        var bet = With(shop, 100, new[] { 3, 0 }, new[] { Run.Scale, Run.Books });
        var pick = bet.Match.Fighters[0];
        bet.Bet(pick);
        bet.SetStake(20);
        int odds = bet.OddsQuarters(pick), quote = bet.SurvivalReturn(pick);
        Check(bet.Drinks == 0 && bet.UseGood(0) && bet.Rigged && bet.OddsQuarters(pick) == odds * 3 / 2 &&
            bet.SurvivalReturn(pick) == bet.Stake * (odds * 3 / 2) / 4 && bet.Pocket.SequenceEqual(new[] { Run.Books }), "rigged scale");
        Check(!bet.UseGood(0) && !bet.DoubleBooks && bet.Drinks == 1 && bet.Pocket.Count == 1, "double books");
        bet = Resume(bet);
        Check(bet.Rigged && !bet.DoubleBooks && bet.Drinks == 1, "day effects lost on restore");
        Reject(shop.Capture() with { Phase = Phase.Shop, Rigged = true }, "day effect in the cellar");
        bet.Start();
        bet.Step(120);
        bet.OpenShop();
        bet.Advance();
        Check(!bet.Rigged && !bet.DoubleBooks && bet.TwinCard < 0 && bet.Tip < 0 && !bet.Insured && !bet.Trumpet, "day effect outlived its match");

        // The drink changes card payouts and leaves the wager limit alone.
        var top = With(new Run(8), 300, new[] { 3 }, new[] { Run.Books });
        top.SetStake(200);
        Check(top.Stake == top.StakeLimit && top.UseGood(0) && top.DoubleBooks, "double books with a capped stake");

        // Card goods: the twin seal, the gilding and the brand.
        var cards = With(new Run(8), 100, new[] { 3, 0, 4 }, new[] { Run.TwinSeal, Run.Gilding });
        Check(!cards.UseGood(0) && !cards.UseGood(0, 7) && cards.CardValue(0) == 10, "seal without a card");
        Check(cards.UseGood(0, 0) && cards.TwinCard == 3 && cards.CardValue(0) == 20 && cards.CardValue(1) == 2, "twin seal");
        Check(cards.UseGood(0, 1) && cards.LevelOf(0) == 2 && cards.CardValue(1) == 6 && cards.Pocket.Count == 0, "gilding");
        var gilded = With(new Run(8), 100, new[] { 3 }, new[] { Run.Gilding }, new[] { 6 });
        gilded.Training[3] = 2;
        Check(gilded.UseGood(0, 0) && gilded.LevelOf(3) == 7 && gilded.Training[3] == 2, "gilding beyond Lv6");
        var maxed = With(new Run(8), 100, new[] { 3 }, new[] { Run.Gilding }, new[] { int.MaxValue });
        Check(!maxed.UseGood(0, 0) && maxed.Pocket.Count == 1, "gilding must not overflow the save format");
        var brand = With(new Run(8), 100, new[] { 3, 0, 2 }, new[] { Run.Brand, Run.Brand });
        Check(brand.TagCountOf("연타")==2 && !brand.UseGood(0, 0) && !brand.UseGood(0, 1, 2) &&
            !brand.UseGood(0, 0, 0), "brand needs a card and a different tag");
        Check(brand.UseGood(0, 0, 1) && brand.SlotTag(0) == "연타" && brand.TagCountOf("연타")==3 && brand.CardValue(0) == 10 &&
            brand.CardValue(1) == 2 && !brand.UseGood(0, 0, 2), "brand");
        brand = Resume(brand);
        Check(brand.SlotTag(0) == "연타" && brand.Brands[0] == 0 && brand.Brands[1] == -1, "brand lost on restore");
        Reject(brand.Capture() with { Brands = new[] { 0 } }, "brands out of step with the rack");
        Reject(brand.Capture() with { Brands = new[] { 9, -1, -1 } }, "unknown brand");

        // The bundle draws an unowned card and needs a free slot.
        for (int seed = 0; seed < 40; ++seed)
        {
            var b = With(new Run(seed), 100, new[] { 10 }, new[] { Run.Bundle });
            Check(b.UseGood(0) && b.Cards.Count == 2 && b.Cards[1] != 10 && b.LevelOf(b.Cards[1]) == 1 &&
                b.Brands.Count == 2, "bundle duplicate");
        }
        var packed = With(new Run(1), 100, new[] { 0, 1, 2, 3, 4 }, new[] { Run.Bundle });
        Check(!packed.UseGood(0) && packed.Pocket.Count == 1, "bundle into a full rack");

        // The informer names the first to fall, given the pick and its fortune.
        int told = 0;
        for (int seed = 0; seed < 12; ++seed)
        {
            var t = With(new Run(seed), 100, pocket: new[] { Run.Tipoff, Run.Tipoff });
            t.Bet(t.Match.Fighters[seed % 8]);
            Check(t.UseGood(0) && t.Tip >= 0 && !t.UseGood(0) && t.Match.Time == 0 && t.Pick.Luck == 0, "informer");
            t = Resume(t);
            int actual = -1;
            t.OnEvent = (_, victim, key, _) => { if (key == "처치" && actual < 0) actual = victim.Kind; };
            t.Start();
            t.Step(120);
            Check(actual == t.Tip, "informer was wrong about an untouched match");
            ++told;
        }

        // Insurance costs a quarter rounded up and protects a quarter rounded down.
        var insured = With(new Run(8), 100, pocket: new[] { Run.Policy });
        insured.Bet(insured.Match.Fighters[0]);
        insured.SetStake(60);
        Check(insured.UseGood(0) && insured.Insured, "policy");
        insured.Start();
        int refund = 0;
        insured.OnPayment = p => { if (p.Key == "보험 증서") refund += p.Gold; };
        Emit(insured, 1, 0, "처치");
        Check(insured.InsuranceFee == 13 && refund == 25 && insured.Gold == 50 - 13 + 25, "policy refund");

        // The horn starts the crowd halfway.
        var horn = With(new Run(8), 100, pocket: new[] { Run.Horn });
        horn.Bet(horn.Match.Fighters[0]);
        Check(horn.Hype == 0 && horn.UseGood(0) && horn.Hype == 0, "horn before the match");
        horn.Start();
        Check(horn.Hype == Run.HornStart, "horn");
        Console.WriteLine($"Goods OK | {Run.Goods.Length} goods, shelf, pocket, day effects, card goods, brand, bundle, {told} informer previews, policy, horn");
    }

    public static void TestCrowd()
    {
        var r = With(new Run(8), 100, new[] { 3 });
        r.Bet(r.Match.Fighters[0]);
        r.SetStake(20);
        r.Start();
        var paid = new List<Run.Payment>();
        r.OnPayment = paid.Add;
        int frenzies = 0;
        r.OnFrenzy = () => ++frenzies;
        // Anyone's action feeds the gauge.
        Emit(r, 2, 3, "패링");
        Emit(r, 2, 3, "회피");
        Check(r.Hype == 8 && !r.Frenzy && paid.Count == 0, "gauge from other fighters");
        Emit(r, 0, 1, "처치");
        Check(r.Hype == 28 && paid.Count == 1 && paid[0].Gold == 10 && !paid[0].Frenzy, "gauge from a kill");
        r = Resume(r);
        r.OnPayment = paid.Add;
        r.OnFrenzy = () => ++frenzies;
        Check(r.Hype == 28, "gauge lost on restore");
        // It cools by one point every half second.
        Elapse(r, 1.5f);
        Check(r.Hype == 25, "gauge decay");
        for (int i = 0; i < 4; ++i) Emit(r, 2, 3, "낙사");
        Emit(r, 2, 3, "패시브");
        Emit(r, 2, 3, "처치");
        Check(r.Hype == Run.HypeFull - 20 && !r.Frenzy, "gauge below full");
        paid.Clear();
        // Without the fan perk a frenzy does not multiply every card.
        Emit(r, 0, 1, "처치");
        Check(frenzies == 1 && r.Frenzy && r.Hype == Run.HypeFull && paid.Count == 1 && paid[0].Frenzy &&
            paid[0].Gold == 10 * paid[0].Factor, "frenzy");
        Emit(r, 2, 3, "처치");
        Check(frenzies == 1, "frenzy inside a frenzy");
        var mid = Resume(r);
        Check(mid.Frenzy && mid.FrenzyUntil == r.FrenzyUntil, "frenzy lost on restore");
        Elapse(r, Run.FrenzyTicks / 60f + .1f);
        Check(!r.Frenzy && r.Hype == 0, "frenzy end");
        Reject(mid.Capture() with { Hype = Run.HypeFull }, "gauge at full outside a frenzy");
        Reject(mid.Capture() with { FrenzyUntil = 1_000_000 }, "endless frenzy");

        var fans = Run.Restore(new Run(8).Capture() with
            { Cards = new[]{3}, CardLevels = new[]{1}, Brands=null, Perks=(int)Run.Perk.Fans });
        fans.Bet(fans.Match.Fighters[0]); fans.Start();
        for (int i = 0; i < 7; i++) Emit(fans, 2, 3, "처치");
        fans.OnPayment = paid.Add;
        Emit(fans, 0, 1, "처치");
        Check(fans.Frenzy && paid[^1].Frenzy && paid[^1].Gold == 20 && paid[^1].Expression.Contains("열성 팬"),
            "fan perk doubles the triggering payment");
        // Measured on real matches: how often the crowd rises.
        int matches = 0, risen = 0;
        for (int seed = 0; seed < 80; ++seed)
        {
            var m = new Run(seed);
            m.OnFrenzy = () => ++risen;
            m.Bet(m.Match.Fighters[0]);
            m.Start();
            m.Step(120);
            ++matches;
        }
        Check(risen >= matches / 2 && risen <= matches * 5 / 2, $"frenzy frequency out of range: {risen} in {matches}");
        Console.WriteLine($"Crowd OK | gauge, decay, fan perk ×2, restore | {risen} frenzies in {matches} matches");
    }

    public static void TestCombos()
    {
        Check(Run.Combos.Length == 5 &&
            Run.ComboInfo.Length == 5 && Run.ComboStart.SequenceEqual(new[] { 2, 3, 4, 6, 2 }), "tables");
        var paid = new List<Run.Payment>();
        Run Fight(params int[] cards)
        {
            var r = With(new Run(347), 100, cards);
            r.Bet(r.Match.Fighters[0]);
            r.SetStake(20);
            r.Start();
            r.OnPayment = paid.Add;
            paid.Clear();
            Elapse(r, 1);
            return r;
        }
        Run.Payment Last() { var p = paid[^1]; paid.Clear(); return p; }
        void Plain(Run r, string key, int slot, string what)
        {
            Emit(r, 0, 1, key);
            var p = Last();
            Check(p.Factor == 1 && p.Combo == null && p.Gold == r.CardValue(slot), what);
        }
        void Chained(Run r, string key, int slot, int length, string what)
        {
            Emit(r, 0, 1, key);
            var p = Last();
            Check(p.Factor == r.ComboLevels[length - 2] && p.Combo == Run.Combos[length - 2] &&
                p.Gold == r.CardValue(slot) * p.Factor + p.Revalued && p.Expression.Contains(p.Combo), what);
        }
        // The first payout of each distinct slot advances the chain for this match.
        var r = Fight(1, 4, 3);
        Check(r.FiredMask == 0 && r.ChainLength == 0, "empty chain");
        Plain(r, "회피", 0, "first card of a chain");
        Check(r.FiredMask == 1 && r.ChainLength == 1, "chain starts with first card");
        Elapse(r, .5f);
        r = Resume(r);
        r.OnPayment = paid.Add;
        Check(r.FiredMask == 1 && r.ChainLength == 1 && r.ChainFactor==1, "chain lost on restore");
        Chained(r, "패링", 1, 2, "two in a row");
        Chained(r, "처치", 2, 3, "another tag joins");
        Chained(r, "패링", 1, 3, "repeat refreshes without adding a link");
        Elapse(r, 4.2f);
        r=Resume(r);
        r.OnPayment=paid.Add;
        Check(r.ChainLength==3 && r.FiredMask==7 && r.ChainFactor==3, "chain expired at rest or after a save");
        Chained(r,"회피",0,3,"repeat after a long gap");
        r.Step(120);
        r.OpenShop(); r.Advance();
        r.Bet(r.Match.Fighters[0]);r.Start();
        Check(r.ChainLength==0 && r.FiredMask==0 && r.ChainFactor==1,"chain carried across matches");
        paid.Clear();
        Plain(r,"회피",0,"new match opens at one");
        Elapse(r,3.3f);
        Chained(r,"패링",1,2,"new link after a long pause");
        var five=Fight(1,4,3,8,2);
        Plain(five,"회피",0,"five card start");
        Chained(five,"패링",1,2,"five card second");
        Chained(five,"처치",2,3,"five card third");
        Chained(five,"스킬",3,4,"five card fourth");
        Chained(five,"치명타",4,5,"five card fifth");
        Chained(five,"치명타",4,5,"max multiplier persists");
        var back = Fight(4, 1, 3);
        Plain(back, "회피", 1, "reversed rack");
        Chained(back, "패링", 0, 2, "reversed rack joins");
        var marked = With(new Run(347), 100, new[] { 1, 3 }, new[] { Run.Brand });
        Check(marked.UseGood(0, 1, 0) && marked.TagCountOf("반격")==2, "brand joins a tag");
        marked.Bet(marked.Match.Fighters[0]);
        marked.SetStake(20);
        marked.Start();
        marked.OnPayment = paid.Add;
        paid.Clear();
        Elapse(marked, 1);
        Plain(marked, "회피", 0, "branded line");
        Chained(marked, "처치", 1, 2, "branded line");
        // Cards of one line firing on the same blow chain at once, and stay open for the next.
        int seed3 = 0, quick = -1;
        for (; seed3 < 2000 && quick < 0; ++seed3)
            quick = new Run(seed3).Match.Fighters.FindIndex(x => x.Agility>=25);
        var burst = With(new Run(--seed3), 100, new[] { 0, 7, 8 });
        int foe = quick == 0 ? 1 : 0;
        burst.Bet(burst.Match.Fighters[quick]);
        burst.SetStake(20);
        burst.Start();
        burst.OnPayment = paid.Add;
        paid.Clear();
        Elapse(burst, 1);
        for (int hit = 0; hit < 2; ++hit)
        {
            burst.Pick.Hits = 60 * (hit + 1);
            Emit(burst, quick, foe, "정타");
            var both = Last();
            Check(both.Mask == 3 && both.Factor == 2 && both.Combo == Run.Combos[0] && both.Gold == 17 * 2 &&
                burst.FiredMask == 3 && burst.ChainLength == 2, "two cards on one blow");
        }
        Emit(burst, quick, foe, "스킬");
        var third = Last();
        Check(third.Mask == 4 && third.Factor == 3 && third.Gold == 4 * 3 + 34 && third.Revalued==34 && burst.Pot==(34+4)*3 && burst.ChainLength == 3, "the skill completes three");
        // Ordering is done before the match.
        var rack = With(new Run(8), 100, new[] { 1, 4, 3 }, levels: new[] { 1, 2, 3 });
        Check(rack.SwapCards(0, 2) && rack.Cards.SequenceEqual(new[] { 3, 4, 1 }) && rack.CardLevels.SequenceEqual(new[] { 3, 2, 1 }) &&
            !rack.SwapCards(1, 1) && !rack.SwapCards(0, 3) && !r.SwapCards(0, 1), "card order");
        rack = Resume(rack);
        Check(rack.Cards.SequenceEqual(new[] { 3, 4, 1 }), "card order lost on restore");

        // A note raises the multiplier of one length.
        r = Fight(1, 4);
        r.ComboLevels[0] = 5;
        Emit(r, 0, 1, "회피"); Check(Last().Gold == 6, "first card at its own value");
        Emit(r, 0, 1, "패링");
        var raised = Last();
        Check(raised.Gold == 10 * 5 * (raised.Frenzy ? 2 : 1) + 6 * 4 && raised.Revalued==24 && raised.Factor == 5, "upgraded chain");
        r = Resume(r);
        Check(r.ComboLevels[0] == 5, "tables lost on restore");
        Reject(r.Capture() with { ComboLevels = new[] { 1, 3, 4, 6, 2 } }, "chain below its start");
        var broken = r.Capture();
        broken.Wagers[0] = broken.Wagers[0] with { LinkLen = 9 };
        Reject(broken, "impossible chain");

        // The weakest fighter of the day survives: the whole pot is paid again.
        int upheavals = 0;
        for (int seed = 0; seed < 400 && upheavals < 3; ++seed)
        {
            var u = With(new Run(seed), 100, new[] { 8, 1 });
            var weakest = u.Match.Fighters.MinBy(f => f.Power);
            u.Bet(weakest);
            u.SetStake(20);
            u.Start();
            int pot = 0, again = 0;
            u.OnPayment = p => { if (p.Pending) pot += p.Gold; if (p.Key == "대이변") again += p.Gold; };
            u.Step(120);
            if (!u.Pick.Alive) { Check(again == 0, "upheaval for the dead"); continue; }
            Check(again == pot && (pot == 0 || u.Actions == pot && u.BankedPot == pot), "upheaval");
            if (pot > 0) ++upheavals;
        }
        Check(upheavals == 3, "no paid upheaval");
        Console.WriteLine("Combos OK | chains of two and three, mixed tags, gaps, five cards, next-day reset, order, brand, one blow, swap, upheaval, restore");
    }

    public static void TestFortune()
    {
        // In the arena: half a point per point on the three rolls, for one match.
        int back = 0;
        for (int seed = 0; seed < 30; ++seed)
        {
            var b = new Battle(seed);
            var f = b.Fighters[seed % 8];
            float crit = f.Crit, dodge = f.Dodge, parry = f.Parry;
            b.Bless(f, 10);
            b.Bless(f, 30);
            Check(f.Luck == 10 && MathF.Abs(f.Crit - crit - .05f) < 1e-5f && MathF.Abs(f.Dodge - dodge - .05f) < 1e-5f &&
                MathF.Abs(f.Parry - parry - .05f) < 1e-5f, "favor");
            b.Step(3);
            var other = b.Fighters[(seed + 1) % 8];
            b.Bless(other, 10);
            Check(other.Luck == 0, "favor after the first bell");
            var copy = Battle.Restore(b.Capture());
            Check(copy.Fighters.Select(x => (x.Kind, x.Hp, x.Luck)).SequenceEqual(b.Fighters.Select(x => (x.Kind, x.Hp, x.Luck))), "favor lost on replay");
            b.Step(120);
            copy = Battle.Restore(b.Capture());
            Check(copy.Fighters.Select(x => (x.Kind, x.Hp, x.Alive)).SequenceEqual(b.Fighters.Select(x => (x.Kind, x.Hp, x.Alive))), "favored match replay");
            b.NextDay();
            var again = b.Fighters.Find(x => x.Kind == f.Kind);
            Check(again.Luck == 0, "favor outlived its match");
            if (again == f) { Check(MathF.Abs(f.Crit - crit) < 1e-5f && MathF.Abs(f.Dodge - dodge) < 1e-5f, "favor left a trace"); ++back; }
        }
        // It does help: the same fighter over the same matches, with and without.
        int plain = 0, lucky = 0;
        for (int seed = 0; seed < 240; ++seed)
            foreach (bool bless in new[] { false, true })
            {
                var b = new Battle(seed);
                var f = b.Fighters[seed % 8];
                if (bless) b.Bless(f, Battle.MaxFavor);
                b.Step(120);
                if (f.Alive) { if (bless) ++lucky; else ++plain; }
            }
        Check(lucky > plain, $"fortune does not help: {lucky} against {plain}");

        // On the contract: the underdog's edge, the rabbit's foot and the lender's note.
        int mixed = Enumerable.Range(0, 200).First(seed => new Run(seed) is var probe &&
            probe.Match.Fighters.Any(f => probe.BaseOdds(f) >= Run.UnderdogOdds) && probe.Match.Fighters.Any(f => probe.BaseOdds(f) < Run.UnderdogOdds));
        var r = With(new Run(mixed), 100, pocket: new[] { Run.Rabbit });
        var far = r.Match.Fighters.MaxBy(f => r.BaseOdds(f));
        var safe = r.Match.Fighters.MinBy(f => r.BaseOdds(f));
        Check(r.BaseOdds(far) >= Run.UnderdogOdds && r.BaseOdds(safe) < Run.UnderdogOdds &&
            r.LuckFor(far) == Run.UnderdogLuck && r.LuckFor(safe) == 0 && r.LuckFor(null) == 0, "underdog fortune");
        r.Bet(far);
        Check(r.UseGood(0) && r.Charm && r.LuckFor(far) == Run.UnderdogLuck + Run.CharmLuck && !r.Pocket.Any(), "rabbit's foot");
        r = Resume(r);
        Check(r.Charm && r.Pick.Luck == 0, "charm lost on restore");
        r.Start();
        Check(r.Pick.Luck == Run.UnderdogLuck + Run.CharmLuck, "fortune carried into the arena");
        r = Resume(r);
        Check(r.Pick.Luck == Run.UnderdogLuck + Run.CharmLuck, "fortune lost on restore");
        r.Step(120);
        r.OpenShop();
        r.Advance();
        Check(!r.Charm && r.Match.Fighters.All(f => f.Luck == 0), "charm outlived its match");
        int found = -1;
        for (int seed = 0; seed < 400 && found < 0; ++seed)
            if (Paid(seed, 50).Offers[1].Kind == 4) found = seed;
        var note = Paid(found, 50);
        Check(note.TakeOffer(1) && note.Fortune == Run.FortuneStep && note.LuckFor(null) == Run.FortuneStep, "fortune note");
        note = Resume(note);
        Check(note.Fortune == Run.FortuneStep, "fortune lost on restore");
        Reject(note.Capture() with { Fortune = Run.MaxLuck + 2 }, "fortune above its limit");
        Reject(note.Capture() with { Fortune = 1 }, "fortune off its step");
        Console.WriteLine($"Fortune OK | favor, replay, {back} returning fighters cleared | survived {lucky} with full fortune against {plain} of 240 | underdog, rabbit's foot, note");
    }

    public static void TestPot()
    {
        // Real matches: the pot is banked with a living pick and lost with a dead one.
        int kept = 0, lost = 0;
        for (int seed = 0; seed < 60; ++seed)
        {
            var r = With(new Run(seed), 100, new[] { 0, 8, 1 });
            r.Bet(r.Match.Fighters[seed % 8]);
            r.SetStake(50);
            r.Start();
            int pot = 0, after = 0, forfeits = 0, banked = 0;
            r.OnPayment = p =>
            {
                if (!p.Pending) return;
                Check(r.Pick.Alive, "card money after the pick died");
                pot += p.Gold;
                Check(r.Pot == pot && r.Gold == 50, "pot is not gold yet");
            };
            r.OnForfeit = g => { ++forfeits; after = g; };
            r.OnBank = g => banked = g;
            bool reloaded = false;
            while (r.Phase == Phase.Fight)
            {
                r.Step(1);
                if (!reloaded && r.Match.Time > 6 && r.Phase == Phase.Fight)
                {
                    var copy = Resume(r);
                    Check(copy.Pot == r.Pot && copy.Forfeit == r.Forfeit, "pot lost on restore");
                    reloaded = true;
                }
            }
            int interest = 0;
            if (r.Pick.Alive)
            {
                Check(forfeits == 0 && banked == r.Survival && r.BankedPot == pot && r.Pot == 0 && r.Forfeit == 0 &&
                    r.Gold == 50 + r.Survival + r.Actions && r.Survival == (r.Stake+pot)*r.OddsQuarters(r.Pick)/4, "pot banked");
                ++kept;
            }
            else
            {
                Check(forfeits == (pot > 0 ? 1 : 0) && after == pot && r.Forfeit == pot && r.Pot == 0 && banked == 0 &&
                    r.Gold == 50 + interest && r.Survival == 0 && r.Actions == interest, "pot lost with the pick");
                ++lost;
            }
        }
        Check(kept > 5 && lost > 5, "pot coverage");
        Console.WriteLine($"Pot OK | {kept} banked with a living pick, {lost} lost with a dead one, restore");
    }

    // A shop on the second night with the pact paid in full: the notes are on the desk.
    static Run Paid(int seed, int gold, int[] cards = null)
    {
        var r = Shop(seed, 50);
        r.Advance();
        r.Bet(r.Match.Fighters[0]);
        r.Start();
        r.Step(120);
        r.OpenShop();
        r = With(r, r.Due + gold, cards);
        Check(r.Repay() && r.Gold == gold && r.CanRenew && r.Remaining == 1, "paid fixture");
        return r;
    }
    static bool Sign(Run r)
    {
        if (!r.Renew(r.Remaining >= 2 && r.BonusNeedsExchange ? -2 : -1)) return false;
        Check(r.Phase==Phase.Shop, "renewal leaves the player at the desk");
        r.Advance();
        return r.Phase == Phase.Betting;
    }
    static void Play(Run r, int pick = 0)
    {
        r.Bet(r.Match.Fighters[pick]);
        r.Start();
        r.Step(120);
        r.OpenShop();
    }

    public static void TestNotes()
    {
        Check(Run.Deals.Length == 22 && Run.Deals.All(d => d.Name.Length > 0 && d.Line.Length > 0) &&
            Run.CashGain.Zip(Run.CashDebt).All(p => p.Second > p.First) &&
            new[] { Run.CashGain, Run.CashDebt, Run.BloodDebt, Run.HitGain, Run.HitDebt, Run.UsuryDebt, Run.PactDebt, Run.ExtendDebt }.All(t => t.Length == Run.Debts.Length),
            "deal tables");
        // No notes while the pact is unpaid.
        var early = Shop(1, 50);
        Check(!early.OffersOpen && early.Offers.Length == 0 && !early.TakeOffer(0) && !early.CanRedial, "notes before the pact is paid");
        var kinds = new int[10];
        var deals = new HashSet<int>();
        for (int seed = 0; seed < 120; ++seed)
        {
            // Every third customer has no card to raise yet.
            var r = seed % 3 == 0 ? Paid(seed, 50) : Paid(seed, 50, new[] { seed % Run.Traits.Length });
            var notes = r.Offers;
            Check(r.OffersOpen && notes.Length == 3 && !notes[0].Red && !notes[1].Red &&
                notes[2].Kind == 3 && notes[2].Red && notes[2].Cost.Length > 0 &&
                notes.Select(n => n.Name).Distinct().Count() == 3 &&
                notes.All(n => n.Name.Length > 0 && n.Gain.Length > 0), "renewal notes");
            Check(Resume(r).Offers.SequenceEqual(notes), "notes changed after reopening");
            foreach (var n in notes) ++kinds[n.Kind];
            deals.Add(notes[2].Arg);
        }
        Check(new[]{1,3,4,6,7,8,9}.All(i=>kinds[i]>0) && kinds[2]==0 && !deals.Contains(Run.Usury) &&
            !deals.Contains(Run.TicketLoan) && !deals.Contains(Run.TrioDeal) && !deals.Contains(Run.DeliveryDeal),
            "eligible notes for an empty or single-card rack");

        // One permanent note per renewal. A second note is not granted for paying early.
        Run White(int kind)
        {
            for (int seed = 0; seed < 400; ++seed)
            {
                var run = Paid(seed, 50, new[] { 3 });
                int index = Array.FindIndex(run.Offers, n => !n.Red && n.Kind == kind);
                if (index < 0) continue;
                Check(run.TakeOffer(index) && !run.OffersOpen && run.Offers.Length==0 &&
                    !run.TakeOffer(0) && !run.Redial() && run.CanRenew, "one note a pact");
                return Resume(run);
            }
            throw new InvalidOperationException("missing note kind " + kind);
        }
        var w = White(8);
        Check(w.SealCard==3 && !w.OffersOpen && Sign(w) && w.Round == 1 && !w.OffersOpen, "notes answered before signing");
        Play(w);
        Check(!w.OffersOpen, "notes with a debt");
        w = With(w, w.Due);
        Check(w.Repay() && w.OffersOpen && w.Offers.Length == 3, "notes return with the next renewal");
        var all = White(1);
        Check(all.ComboLevels.SequenceEqual(Run.ComboStart.Select(v => v + 1)), "chain note");
        var d = Paid(2, 50);
        int tickets = d.Tickets;
        Check(d.CanRedial && d.Redial() && d.Gold == 50 && d.Tickets == tickets - Run.RedialFee && !d.CanRedial && !d.Redial() &&
            d.OffersOpen && d.Offers.Length == 3, "redraw");
        Check(!Run.Restore(Paid(2, 50).Capture() with { Tickets=0 }).Redial(), "redraw without tickets");
        var pocket = White(6);
        Check(pocket.PocketBonus == 1 && pocket.PocketCap == Run.PocketSize + 1 && pocket.ItemCap==Run.BaseItemSlots+1, "merged pocket note");
        Reject(pocket.Capture() with { PocketBonus = Run.MaxPocketBonus + 1 }, "pocket bonus above its limit");

        // Red notes are clauses of the next pact. Nothing changes until it is signed.
        Run Deal(int id, int gold, int[] cards = null)
        {
            for (int seed = 0; seed < 2000; ++seed)
            {
                var r = Paid(seed, gold, cards);
                var n = r.Offers[2];
                if (n.Kind == 3 && n.Arg == id) return r;
            }
            throw new InvalidOperationException("deal never offered: " + id);
        }
        int next = Run.Debts[1];
        var cash = Deal(Run.QuickCash, 10);
        Check(cash.TakeOffer(2) && cash.Clause == Run.QuickCash && cash.Gold == 10 && cash.Due == 0 && cash.DealDebt == 0 && !cash.OffersOpen, "clause waits for the signature");
        cash = Resume(cash);
        Check(cash.Clause == Run.QuickCash, "clause lost on restore");
        Reject(cash.Capture() with { Clause = Run.Deals.Length }, "invalid red note");
        Reject(cash.Capture() with { OfferDay = cash.Round + 2 }, "note assigned to a future pact");
        Check(Sign(cash) && cash.Clause == -1 && cash.Gold == 10 + Run.Loans[1] + Run.CashGain[1] &&
            cash.Due == next + Run.CashDebt[1] && cash.DealDebt == Run.CashDebt[1] && cash.Prepaid == 0, "lump sum");
        cash = Resume(cash);
        Check(cash.DealDebt == Run.CashDebt[1] && cash.Due == next + Run.CashDebt[1], "deal debt lost on restore");
        Reject(cash.Capture() with { Due = int.MaxValue }, "out of bounds debt");

        var blood = Deal(Run.BloodCard, 10, new[] { 13 });
        var target = blood.BloodTarget();
        Check(target.Slot < 0 && Run.Rare(target.Id) && blood.Offers[2].Gain.Contains(Run.Traits[target.Id].Name), "blood card names its card");
        Check(blood.TakeOffer(2) && blood.Cards.Count == 1 && Sign(blood) && blood.LevelOf(target.Id) == 1 && blood.Cards.Count == 2 &&
            blood.Due == next + Run.BloodDebt[1], "blood card");
        var packed = Deal(Run.BloodCard, 10, new[] { 0, 1, 2, 3, 10 });
        var low = packed.BloodTarget();
        Check(low.Slot == 4 && packed.TakeOffer(2) && Sign(packed) && packed.LevelOf(10) == 2 && packed.Cards.Count == 5, "blood card on a full rack");

        // Double or nothing on the first match of the pact.
        foreach (bool live in new[] { true, false })
        {
            var r = Deal(Run.DoubleLife, 60);
            Check(r.TakeOffer(2) && !r.Doubled && Sign(r) && r.Doubled && r.Due == next, "double life accepted");
            var preview = Battle.Restore(r.Match.Capture());
            preview.Step(120);
            int index = preview.Fighters.FindIndex(f => f.Alive == live);
            var pick = r.Match.Fighters[index];
            r.Bet(pick);
            r.SetStake(40);
            int plain = r.BaseOdds(pick);
            Check(r.OddsQuarters(pick) == plain * 2 && r.SurvivalReturn(pick) == 40 * plain * 2 / 4, "double life quote");
            r = Resume(r);
            int owed = 0;
            r.OnDebt = (why, g) => { Check(why == "목숨값 두 배", "debt label"); owed += g; };
            r.Start();
            r.Step(120);
            // Fortune can turn a previewed loss into a win, never the other way for the sure survivor.
            if (r.Pick.Alive) Check(r.Survival == 40 * plain * 2 / 4 && owed == 0 && r.Due == next && !r.Doubled, "double life won");
            else Check(r.Survival == 0 && owed == 20 && r.Due == next + 20 && r.DealDebt == 20 && !r.Doubled, "double life lost");
        }

        // The hit list: the strongest fighter of the first match.
        int fell = 0, stood = 0;
        for (int seed = 0; seed < 4000 && (fell == 0 || stood == 0); ++seed)
        {
            var r = Paid(seed, 60);
            var n = r.Offers[2];
            if (n.Kind != 3 || n.Arg != Run.HitList) continue;
            Check(r.TakeOffer(2) && Sign(r) && r.Marked, "hit list accepted");
            r.Bet(r.Match.Fighters[0]);
            r.SetStake(5);
            var favorite = r.Favorite;
            Check(favorite.Power == r.Match.Fighters.Max(f => f.Power), "favorite");
            int prize = 0, owed = 0;
            r.OnPayment = p => { if (p.Key == "살생부") prize += p.Gold; };
            r.OnDebt = (_, g) => owed += g;
            r.Start();
            r.Step(120);
            if (favorite.Alive) { Check(prize == 0 && owed == Run.HitDebt[1] && r.Due == next + owed, "hit list lost"); ++stood; }
            else { Check(prize == 0 && owed == -Run.HitGain[1] && r.Waived==Run.HitGain[1] && r.Due == next+owed, "hit list won"); ++fell; }
            Check(!r.Marked, "hit list settled twice");
        }
        Check(fell > 0 && stood > 0, "hit list coverage");

        // Usury is retired with savings interest: it is never offered.
        for (int seed = 0; seed < 200; seed++) Check(new Run(seed).Offers.All(o => !o.Red || o.Arg != Run.Usury), "usury offered");

        // The blood pact triples kill payments for the whole pact.
        var pact = Deal(Run.BloodPact, 10, new[] { 3 });
        Check(pact.TakeOffer(2) && !pact.Bloody && Sign(pact) && pact.Bloody && pact.Due == next + Run.PactDebt[1], "blood pact");
        pact = Resume(pact);
        pact.Bet(pact.Match.Fighters[0]);
        pact.Start();
        int killGold = 0;
        pact.OnPayment = p => killGold = p.Frenzy ? p.Gold / 2 : p.Gold;
        Emit(pact, 0, 1, "처치");
        Check(pact.Bloody && killGold == 10 * 3, "blood pact payment");
        // A fourth match, at a price.
        var more = Deal(Run.Extension, 10);
        Check(more.TakeOffer(2) && !more.Extended && Sign(more) && more.Extended && more.Remaining == Run.Term &&
            more.Due == next + Run.ExtendDebt[1], "extension");
        more = Resume(more);
        Check(more.Extended && more.Remaining == Run.Term, "extension lost on restore");
        Reject(more.Capture() with { Extended = false }, "a fourth day without the deal");
        // The next renewal closes every clause.
        Play(more);
        more = With(more, more.Due);
        Check(more.Repay() && more.OffersOpen && Sign(more) && !more.Extended && !more.Bloody && more.DealDebt == 0 &&
            more.Remaining == Run.Term - 1 && more.Round == 2, "clause kept after renewal");
        Console.WriteLine("Notes OK | three notes a pact, redraw, repeat seal, chains, pocket, clauses: lump sum, blood card, double life, hit list, blood pact, extension");
    }

    public static void TestSavings()
    {
        // Money held back earns nothing.
        foreach (var (gold, stake) in new[] { (100, 50), (100, 100), (100, 5), (400, 250) })
        {
            var r = With(new Run(11), gold);
            r.Bet(r.Match.Fighters[0]);
            r.SetStake(stake);
            bool paid = false;
            r.OnPayment = p => { if (p.Key == "예치 이자") paid = true; };
            r.Start();
            r.Step(120);
            Check(!paid && r.Gold == gold - r.Stake + r.Survival + r.Actions, "no savings interest");
        }
        Console.WriteLine("Savings OK | no interest on money held back");
    }

    public static void TestThinning()
    {
        // Rare cards: scarcer on the shelf and dearer.
        int[] rare = Enumerable.Range(0, Run.Traits.Length).Where(Run.Rare).ToArray();
        Check(rare.Take(6).SequenceEqual(new[] { 6, 10, 15, 19, 20, 21 }) && rare.All(id => Run.ShelfWeight(id) < Run.ShelfWeight(0)), "rare cards");
        var counts = new int[Run.Traits.Length];
        int shelves = 0;
        for (int seed = 0; seed < 300; ++seed)
        {
            var r = Shop(seed, 0);
            Check(r.StarterOffer(0) && r.StarterOffer(1) && r.Sale.Take(2).All(id => r.CardPrice(id)==2) &&
                Run.Traits[r.Sale[0]].Tag!=Run.Traits[r.Sale[1]].Tag, "two distinct opening paths");
            ++counts[r.Sale[2]]; // only the unrestricted slot rolls the full rarity table
            Check(r.CardPrice(r.Sale[0]) == 2 + Run.Traits[r.Sale[0]].Rarity, "rare price");
            ++shelves;
        }
        double rareMean = rare.Average(id => counts[id]), commonMean = Enumerable.Range(0, Run.Traits.Length).Where(id => !Run.Rare(id)).Average(id => counts[id]);
        Check(rareMean < commonMean && Math.Abs(100d*rare.Sum(i=>counts[i])/shelves-Run.RareOdds[0])<3, $"rare frequency {rareMean:F1} against {commonMean:F1}");

        // Shredding: free once a day, then a fee. The card never returns.
        var s = Shop(5, 100);
        int gone = s.Sale[0], next = s.Sale[1];
        Check(s.ShredPrice == 0 && s.CanShred(0) && s.Shred(0) && s.Sale[0] == -1 && s.Banned.SequenceEqual(new[] { gone }) &&
            s.Gold == 100 && s.ShredPrice == Run.ShredFee && !s.Shred(0), "free shred");
        Check(s.Shred(1) && s.Gold == 100 && s.Tickets == Run.StartTickets - Run.ShredFee && s.Banned.Count == 2, "paid shred");
        s = Resume(s);
        Check(s.Banned.SequenceEqual(new[] { gone, next }) && s.Shreds == 2, "shreds lost on restore");
        for (int i = 0; i < 12; ++i)
        {
            Check(s.Shuffle(), "reroll");
            Check(s.Sale.All(id => id != gone && id != next), "shredded card back on the shelf");
            if (s.Gold < s.ShufflePrice) s = With(s, 500);
        }
        s.Advance();
        Check(s.Shreds == 0 && s.Banned.Count == 2, "daily free shred");
        // The pool never drops below the minimum catalogue size.
        var thin = Shop(6, 1000);
        thin = Run.Restore(thin.Capture() with { Banned = Enumerable.Range(0, Run.Traits.Length).Where(id => !thin.Sale.Contains(id)).Take(Run.Traits.Length - Run.MinPool).ToArray() });
        Check(!thin.CanShred(0) && !thin.Shred(0), "pool below its floor");
        Reject(thin.Capture() with { Banned = new[] {Run.Traits.Length} }, "unknown shredded card");
        Reject(thin.Capture() with { Banned = new[] { 1, 1 } }, "card shredded twice");

        // Pawning: half the price per level off the debt, and the slot is free again.
        var p = With(Shop(5, 0), 0, new[] { 3, 19, 0 }, levels: new[] { 2, 1, 1 });
        int due = p.Due;
        Check(p.PawnValue(0) == 22 && p.PawnValue(1) == (26 + 6) / 2 && p.CanPawn(0) && !p.CanPawn(3), "pawn quote");
        Check(p.Pawn(0) && p.Due == due - 22 && p.Cards.SequenceEqual(new[] { 19, 0 }) && p.CardLevels.SequenceEqual(new[] { 1, 1 }) &&
            p.Brands.Count == 2 && p.Gold == 0, "pawn");
        var clear = With(Shop(5, 0), 0, new[] { 3 }, levels: new[] { 3 });
        clear = Run.Restore(clear.Capture() with { Due = 5 });
        Check(clear.Pawn(0) && clear.Due == 0 && clear.CanRenew && !clear.CanPawn(0), "pawn above the debt");
        var bet = With(new Run(5), 50, new[] { 3 });
        Check(!bet.Pawn(0) && !bet.Shred(0), "pawn or shred outside the cellar");

        // Selling and taking an advance each pay at the old level before training the utility card.
        const int junker = 61, ledger = 62;
        var sale = With(Shop(5, 0), 0, new[] { 0, junker, 3 }, levels: new[] { 2, 6, 1 });
        sale.Training[junker] = sale.Training[0] = Run.TrainingGoal - 1;
        Check(sale.SaleBonus(0) == 15 * 2 * 6 && sale.SaleBonus(1) == 0 && sale.LevelOf(junker) == 6, "Junker preview");
        Check(sale.Sell(0) && sale.Gold == 15 * 2 * 6 && sale.LevelOf(junker) == 7 &&
            sale.Training[junker] == 0 && sale.Training[0] == 0, "sale trains Junker and clears sold card");
        Check(sale.Sell(1) && sale.Gold == 15 * (2 * 6 + 7) && sale.Training[junker] == 1, "new Junker rate");
        int before = sale.Gold;
        Check(sale.Sell(0) && sale.Gold == before && sale.Training[junker] == 0, "Junker cannot pay for itself");
        var rich = With(Shop(5, 0), 0, new[] { 19, junker }, levels: new[] { int.MaxValue, int.MaxValue });
        Check(rich.PawnValue(0) == int.MaxValue && rich.SellValue(0) == int.MaxValue &&
            rich.Sell(0) && rich.Tickets == int.MaxValue && rich.Gold == int.MaxValue, "trading overflow");
        var rush = With(Shop(5, 0), 0, new[] { ledger }, levels: new[] { 6 });
        rush.Training[ledger] = Run.TrainingGoal - 1;
        int quote = rush.RushGold * 7, debt = rush.Due + rush.RushCost;
        Check(rush.RushPaid == quote && rush.LevelOf(ledger) == 6, "rush preview changed ledger");
        rush.Advance();
        Check(rush.Gold == quote && rush.RushPaid == quote && rush.Due == debt && rush.Fingers == 1 &&
            rush.LevelOf(ledger) == 7 && rush.Training[ledger] == 0, "rush trains ledger after payment");
        Console.WriteLine($"Thinning OK | rare {rareMean:F1} against {commonMean:F1} per {shelves} shelves, shred, pool floor, pawn");
    }

    public static void TestHazards()
    {
        var kinds = new int[Enum.GetValues<Battle.HazardKind>().Length + 1];
        int mauled = 0, supplied = 0, warnings = 0, strikes = 0;
        for (int seed = 0; seed < 60; ++seed)
        {
            var b = new Battle(seed);
            Check(b.Incident == null, "incident on the first day");
            for (int day = 1; day <= 4; ++day)
            {
                var h = b.Incident;
                if (h != null)
                {
                    Check(day>1 && h.Tick >= 480 && h.Tick < 960 && h.Name.Length > 0 &&
                        new Battle(seed).Incident == null, "incident plan");
                    ++kinds[(int)h.Kind];
                }
                int warned = -1, struck = -1;
                b.OnHazard = (hz, strike) =>
                {
                    Check(hz == h, "another incident");
                    if (strike) { struck = b.CurrentTick; ++strikes; } else { warned = b.CurrentTick; ++warnings; }
                };
                b.OnEvent = (a, g, key, amount) =>
                {
                    if (key == "돌발")
                    {
                        Check(a == g && a.Alive && a.Hp >= 1 && amount > 0 && b.CurrentTick >= h.Tick, "incident wound");
                        ++mauled;
                    }
                    if (key is "화염검" or "방패" or "회복" && b.CurrentTick == h?.Tick) ++supplied;
                };
                int alive = 8;
                while (!b.Done) { b.Step(1f / 60); Check(b.Alive <= alive, "revival"); alive = b.Alive; }
                if (struck >= 0) Check(warned == h.Tick - Battle.HazardWarning && struck == h.Tick, "incident timing");
                Check(b.Fighters.Sum(f => f.Kills) == 8 - b.Goal, "a death without a killer");
                // A reload in the middle of the day meets the same incident and the same result.
                var copy = Battle.Restore(b.Capture());
                Check(copy.Incident == h && copy.Fighters.Select(f => (f.Kind, f.Hp)).SequenceEqual(b.Fighters.Select(f => (f.Kind, f.Hp))),
                    "incident changed on replay");
                b.NextDay();
            }
        }
        Check(kinds.Sum() is > 25 and < 105 && kinds.Skip(1).All(n=>n>0) && mauled > 0 && supplied > 0 && strikes > 0 && warnings >= strikes,
            "incident coverage");
        Console.WriteLine($"Hazards OK | beast {kinds[1]}, spikes {kinds[2]}, shower {kinds[3]} | {strikes} struck, {mauled} wounds, {supplied} thrown items");
    }
}

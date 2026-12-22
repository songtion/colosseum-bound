static class SeriesChecks
{
    static void VerifyPricing()
    {
        var standard=new Run(347);
        var series=new Run(347).BeginSeries(8);
        if(standard.SurvivalGold(1,7)!=1 || series.SurvivalGold(1,7)!=2 ||
            series.SurvivalGold(5,7)!=9 || series.SurvivalGold(5,8)!=10 ||
            series.ScaledGold(4)!=4 || series.StarterBonusAmount!=8)
            throw new Exception("single rounding at settlement");
        if(series.Stake!=20 || series.StakeFloor!=5 || series.StakeLimit!=40 ||
            !series.RaiseStake(5) || Run.Restore(series.Capture()).Stake!=25 ||
            !series.SetStake(999) || series.Stake!=40 || !series.SetStake(0) || series.Stake!=5)
            throw new Exception("adjustable stake, limit or save");
        var fixedSave=Run.Restore(series.Capture() with {Stake=1, AdjustableStake=false});
        if(fixedSave.Stake!=20 || Run.Restore(series.Capture() with {Gold=8}).StakeLimit!=8)
            throw new Exception("old fixed wager or short purse");
        int rounded=0;
        for(int i=1;i<=series.BoutsToday;i++)
        {
            if(i>1 && series.Stake!=20)throw new Exception("default wager reset");
            series.SetStake(5);
            series.Bet(series.Match.Fighters.MaxBy(f=>f.Power));
            long before=series.WinBalance;
            series.Start();series.Step(120);
            if(series.Pick.Alive)
            {
                if(series.Gold!=before || series.BankedPot!=0 || series.Survival!=series.SurvivalReturn(series.Pick))
                    throw new Exception("5G quote disagrees with settlement");
                if(series.RoundedSurvival)rounded++;
            }
            series.OpenShop();
        }
        if(rounded==0 || series.Phase!=Phase.Shop)throw new Exception("unexercised rounding");
        int[] prices={95,880,3_000,48_000,190_000,700_000,2_450_000,8_500_000};
        for(int i=1;i<prices.Length;i++)
        {
            series=Run.Restore(series.Capture() with {Gold=prices[i-1]});
            if(series.NextDue!=prices[i] || !series.Repay() || !series.Renew(series.BonusNeedsExchange?-2:-1) ||
                series.Due!=prices[i] || Run.Restore(series.Capture()).Principal!=prices[i])
                throw new Exception("contract preview, charge and save must agree");
            if(i==1)
            {
                var old=Run.Restore(series.Capture() with {SeriesPrincipal=null,Due=220});
                if(old.Principal!=220 || old.Prepaid!=0 || old.NextDue!=3000)throw new Exception("legacy pact");
            }
        }
        if(new Run(1).BeginSeries().ContractCount!=5 ||
            Run.Restore(new Run(1).BeginSeries().Capture() with {SeriesTarget=null}).ContractCount!=6)
            throw new Exception("first goal and legacy goal");
        for(int target=5;target<=8;target++)
        {
            var test=new Run(347).BeginSeries(target);
            while(test.Phase==Phase.Betting)
            {
                test.Bet(test.Match.Fighters[0]);test.Start();test.Step(120);test.OpenShop();
            }
            for(int stage=1;stage<=target;stage++)
            {
                test=Run.Restore(test.Capture() with {Gold=prices[stage-1]});
                if(test.ContractCount!=target || test.Principal!=prices[stage-1] ||
                    !test.Repay() || (test.Phase==Phase.Won)!=(stage==target))
                    throw new Exception("wrong win threshold");
                if(stage<target && !test.Renew(test.BonusNeedsExchange?-2:-1))
                    throw new Exception("renewal blocked before goal");
            }
            if(test.NextTarget!=Math.Min(8,target+1) || test.CanRenew || test.Renew())
                throw new Exception("next series goal");
        }
        if(standard.NextDue!=220)throw new Exception("series prices leaked into standard play");
    }

    static void VerifyLateSaves()
    {
        foreach(var paper in new[]{Run.Forgery.None,Run.Forgery.Noble})
        {
            var run=new Run(347).BeginSeries(8);
            run.TakeHeirlooms(-1,null,paper,false);
            while(run.Phase==Phase.Betting)
            {
                run.Bet(run.Match.Fighters[0]);run.Start();run.Step(120);run.OpenShop();
            }
            for(int stage=2;stage<=8;stage++)
            {
                run=Run.Restore(run.Capture() with {Gold=run.Due});
                if(!run.Repay() || !run.Renew(run.BonusNeedsExchange?-2:-1))
                    throw new Exception("cannot reach late contract");
                if(stage<7)continue;
                int expected=stage==7?2_450_000:8_500_000;
                if(paper==Run.Forgery.Noble)expected=expected*5/4;
                using var save=new FileStream(Path.Combine(Path.GetTempPath(),Path.GetRandomFileName()),
                    FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,4096,FileOptions.DeleteOnClose);
                System.Text.Json.JsonSerializer.Serialize(save,run.Capture());
                save.Position=0;
                run=Run.Restore(System.Text.Json.JsonSerializer.Deserialize<Run.State>(save));
                if(run.Principal!=expected || run.Due!=expected || run.Round!=stage-1)
                    throw new Exception("late contract changed after save");
                int old=stage==7?320_000:720_000;
                var prior=Run.Restore(run.Capture() with {SeriesPrincipal=old,Due=old});
                if(prior.Principal!=old || prior.Due!=old)throw new Exception("legacy principal changed");
            }
            run=Run.Restore(run.Capture() with {Gold=run.Due});
            try
            {
                Run.Restore(run.Capture() with {SeriesPrincipal=run.Principal+1});
                throw new Exception("invalid oversized principal accepted");
            }
            catch(InvalidDataException){}
            if(!run.Repay() || run.Phase!=Phase.Won)throw new Exception("restored final contract cannot finish");
        }
        Console.WriteLine("Late saves OK | stages 7 and 8, regular, noble and legacy");
    }

    static void VerifyMarket()
    {
        var seen=new HashSet<(int,int)>();
        for(int seed=0;seed<100;seed++)
        {
            var r=new Run(seed).BeginSeries();
            if(seed%4<2)
            {
                // Play through the opening (always four survivors) first.
                r.Bet(r.Match.Fighters[0]);r.Start();r.Step(120);r.OpenShop();
            }
            int goal=r.Match.Goal;
            r.PrepareGate(r.ContractGate);
            if(seed%2==0)r.ResolveBottle(goal==1?Run.Truce:Run.Bomb);
            else r.ResolveBottle();
            var copy=Run.Restore(r.Capture());
            foreach(var f in r.Match.Fighters)
            {
                int rank=r.Match.PowerRank(f);
                int expected=Run.RankQuote(goal,rank);
                seen.Add((goal,rank));
                if(r.BaseOdds(f)!=expected || copy.BaseOdds(copy.Match.Fighters.Single(p=>p.Kind==f.Kind))!=expected)
                    throw new Exception("rank table, shared bottle or save price");
            }
            var pick=r.Match.Fighters[seed%8];
            r.Bet(pick); int quote=r.OddsQuarters(pick);
            r.Start(); r=Run.Restore(r.Capture()); r.Step(120);
            if(r.OddsQuarters(r.Pick)!=quote)throw new Exception("price changed after opening");
        }
        if(seen.Count!=32)throw new Exception("only "+seen.Count+" rank/goal prices checked");
        var old=new Run(347).BeginSeries();
        old.Bet(old.Match.Fighters[0]); old.Start();
        var restored=Run.Restore(old.Capture() with {RankMarket=false});
        var legacy=new Run(347);
        int expectedOld=(legacy.BaseOdds(legacy.Match.Fighters[0])*175+50)/100;
        if(restored.OddsQuarters(restored.Pick)!=expectedOld)throw new Exception("old wager repriced");
        restored.Step(120);restored.OpenShop();
        if(!restored.Capture().RankMarket)throw new Exception("new market not activated");
    }

    static void VerifyTraits()
    {
        var r=new Run(347).BeginSeries();
        r=Run.Restore(r.Capture() with {Rigged=true,Cards=new[]{Run.HighRoller,Run.HeadPrice,Run.AllFunds,Run.Cautious},
            CardLevels=new[]{1,1,1,1},Brands=null});
        void Kill()=>r.Match.OnEvent(r.Pick,r.Match.Fighters.First(f=>f!=r.Pick),"처치",0);
        r.Bet(r.Match.Fighters.MinBy(f=>r.OddsQuarters(f)));
        if(r.StakeActive(Run.HighRoller) || r.StakeActive(Run.AllFunds) || !r.StakeActive(Run.Cautious))
            throw new Exception("first match and low odds");
        r.Bet(r.Match.Fighters.MaxBy(f=>r.OddsQuarters(f)));
        if(!r.StakeActive(Run.HighRoller))throw new Exception("opening price");
        r.Start();Kill();
        if(r.RawPot!=144 || r.TrainingMask!=11 || r.FiredMask!=2)throw new Exception("first ×3 and high odds ×1.5");
        r=Run.Restore(r.Capture());
        Kill();
        if(r.RawPot!=192)throw new Exception("first wage repeated on resume");
        r.Step(120);r.OpenShop();
        var state=r.Capture();
        foreach(int losses in new[]{0,1})
        {
            var second=Run.Restore(state with {Side=state.Side with {Losses=losses}});
            if(second.StakeActive(Run.Cautious)!=(losses==1))throw new Exception("loss comeback");
        }
        while(r.MoreBouts)
        {
            r.Bet(r.Match.Fighters[0]);r.Start();r.Step(120);r.OpenShop();
        }
        var ticket=Run.Restore(r.Capture() with {Perks=(int)Run.Perk.AllInPermit});
        var pick=r.Match.Fighters[0];
        if(!r.StakeActive(Run.AllFunds) || ticket.OddsQuarters(ticket.Match.Fighters[0])!=r.OddsQuarters(pick)+2)
            throw new Exception("final match odds");
        r.Bet(pick);r.Start();Kill();
        if(r.ChainFactor!=3 || r.Pot!=3*r.RawPot || r.FiredMask!=2)throw new Exception("final chain");
        r.Step(120);r.OpenShop();
        r=Run.Restore(r.Capture() with {Gold=1000});
        if(!r.Repay() || !r.Renew())throw new Exception("second pact");
        r.Advance();
        if(r.HeadValue(1)!=64 || r.HeadValue(2)!=192)throw new Exception("head price per contract");
    }

    static void VerifyUpgradeAndRoom()
    {
        var old=new Run(347);
        old.Bet(old.Match.Fighters[0]);old.Start();old.Step(120);old.OpenShop();old.Advance();
        int gold=old.Gold;
        old.UpgradeSolo(5);
        old=Run.Restore(old.Capture());
        if(old.Gold!=gold || old.Stake!=Math.Min(gold,20) || old.CalendarDay!=2 || old.BoutsToday!=2 || old.Due!=95)
            throw new Exception("legacy save upgrade");
        var seats=new[]{Run.ForCoop(1,347),Run.ForCoop(2,347)};
        foreach(var r in seats)
        {
            foreach(var id in r==seats[0]?new[]{74,75,82,78}:new[]{71,72,87,78})
            {r.Cards.Add(id);r.CardLevels.Add(1);r.Brands.Add(-1);}
        }
        var legacy=new Run(347).BeginSeries().Capture() with {DailyCount=4};
        if(Run.Restore(legacy).BoutsToday!=2 || Run.Restore(legacy with {DailyCount=1}).BoutsToday!=2)
            throw new Exception("old schedule must switch to two bouts");
        int growth=0, total=0;
        for(int day=1;day<=3;day++)
        {
            int count=seats[0].BoutsToday;
            if(count!=2)throw new Exception("shared daily limit");
            total+=count;
            for(int i=1;i<=count;i++)
            {
                var orders=new List<(int who,int order)>();
                foreach(var r in seats)
                {
                    if(r.Bout!=i || r.BoutsToday!=count || r.CalendarDay!=day ||
                        r.Stake!=Math.Min(r.Gold,r.DefaultStake))throw new Exception("shared schedule or stake");
                    r.PrepareGate(r.ContractGate);r.ResolveBottle();
                    r.Match.Outbox=(f,n)=>orders.Add((f,n));
                    r.Bet(r.Match.Fighters[r==seats[0]?0:1]);r.Start();
                }
                if(orders.Count(p=>Run.DecodeGrowth(p.order)!=null)!=2)throw new Exception("growth orders");
                foreach(var r in seats)
                {
                    foreach(var p in orders)r.GateOrder(p.who,p.order);
                    r.Step(6);
                    var copy=Run.Restore(r.Capture());
                    copy.Step(114);r.Step(114);
                    if(copy.Gold!=r.Gold || !copy.Match.Fighters.Select(f=>f.Hp).SequenceEqual(r.Match.Fighters.Select(f=>f.Hp)))
                        throw new Exception("shared growth replay");
                    growth+=r.Match.Fighters.Count(f=>f.CardIntellect>0);
                    r.OpenShop();
                    if((r.Phase==Phase.Shop)!=(i==count))throw new Exception("shared shop");
                }
                if(!seats[0].Match.Fighters.Select(f=>(f.Name,f.Hp,f.Pos)).SequenceEqual(seats[1].Match.Fighters.Select(f=>(f.Name,f.Hp,f.Pos))))
                    throw new Exception("different cards desynced the arena");
            }
            if(day==1)
            {
                var host=seats[0];
                if(!host.CoopReceive(10000) || !host.Repay() || !host.Renew(host.BonusNeedsExchange?-2:-1))
                    throw new Exception("early room renewal");
            }
            if(day<3)foreach(var r in seats)r.Advance();
        }
        if(total!=6)throw new Exception("shared contract length");
        if(growth==0)throw new Exception("unexercised shared growth");
        Console.WriteLine("Default series OK | old save, independent renewals, shared days, stakes and growth");
    }

    public static void RunAll()
    {
        VaultChecks.Test();
        VerifyUpgradeAndRoom();
        VerifyMarket();
        VerifyPricing();
        VerifyLateSaves();
        VerifyTraits();
        for(int seed=0;seed<12;seed++)
        {
            var r=new Run(seed).BeginSeries();
            if(r.FixtureList!="오늘 2경기 · 2일 2경기 · 3일 2경기")throw new Exception("fixture preview");
            foreach(var f in r.Match.Fighters)
                if(r.OddsQuarters(f)!=Run.RankQuote(4,r.Match.PowerRank(f)))
                    throw new Exception("opening rank quote");
            int count=0;
            for(int day=1;day<=3;day++)
            {
                int bouts=r.BoutsToday;
                if(bouts!=2)throw new Exception("daily bouts");
                for(int i=1;i<=bouts;i++)
                {
                    r=Run.Restore(r.Capture());
                    if(r.CalendarDay!=day || r.Bout!=i || r.Remaining!=3-day ||
                        r.Phase!=Phase.Betting || r.Pick!=null || r.Stake!=Math.Min(r.Gold,20))
                        throw new Exception("calendar, reset or price");
                    r.Bet(r.Match.Fighters.MaxBy(f=>f.Power));r.Start();r.Step(120);
                    r.OpenShop();count++;
                    if((r.Phase==Phase.Shop)!=(i==bouts))throw new Exception("early shop");
                }
                if(day==1 && !r.StarterOffer(0))throw new Exception("starter missing");
                if(day<3)r.Advance();
            }
            if(count!=6)throw new Exception("contract length");
        }
        var arena=new Battle(737);
        for(int i=1;i<128;i++)
        {
            arena.Step(120);
            arena.PlanDay(0,-1,-1,-1,-1);
            arena.NextDay();
        }
        if(Battle.Restore(arena.Capture()).Day!=128)throw new Exception("long replay");
        Console.WriteLine("Series OK | two bouts per day, six per contract, daily shop, next bet, 128-bout replay");
    }
}

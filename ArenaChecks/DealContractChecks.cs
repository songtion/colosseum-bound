using System.Text.Json;

// Use real fights, contracts and JSON replay. Fixtures only set a funded
// balance, starting hand or chosen note when testing a specific outcome.
static class DealContractChecks
{
    static void Check(bool ok,string why)
    {
        if(!ok)throw new InvalidOperationException("red notes: "+why);
    }
    static Run Reload(Run run)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(run.Capture())));
    static Run Paid(int seed,int next=1)
    {
        var r=new Run(seed);
        r.Bet(r.Match.Fighters[0]);
        r.Start();r.Step(120);r.OpenShop();
        r=Run.Restore(r.Capture() with {Gold=50000});
        Check(r.Repay(),"first payment");
        while(r.Round<next-1)
        {
            Check(r.Renew() && r.Repay(),"fund later contract");
        }
        int[] cards={0,1,3,10,11};
        return Run.Restore(r.Capture() with
        {
            Gold=100,Cards=cards,CardLevels=new[]{1,1,1,1,1},Brands=null,
            Inventory=new[]{1,0,0},Tickets=10
        });
    }

    // Verify that shared arena changes are marked before signature.
    static void Catalogue()
    {
        var seen=new HashSet<int>();
        var shared=new HashSet<int>();
        for(int seed=0;seed<300;seed++)
        {
            var r=Paid(seed);
            // A full early rack would require the player to choose a discard.
            // Leave a slot free so the rare-card deal can be drawn as well.
            int[] cards=seed%4==0?new[]{0,1,3,10}:r.Cards.ToArray();
            var s=r.Capture() with {Cards=cards,CardLevels=Enumerable.Repeat(1,cards.Length).ToArray(),Brands=null};
            r=Run.Restore(s);
            var n=r.Offers[2];
            Check(n.Red && n.Gain.Length>0 && n.Cost.Length>0,"red candidate");
            if(seen.Add(n.Arg))
            {
                Check(r.TakeOffer(2),"take "+n.Name);
                r=Reload(r);
                Check(r.Clause==n.Arg && r.DealGain(r.Clause)==n.Gain && r.DealCost(r.Clause)==n.Cost,
                    "stable signed terms "+n.Name);
                int loan=r.NextLoan,debt=r.NextDue,term=r.NextTerm,gold=r.Gold;
                Check(r.Renew(r.BonusCopies>0 && r.BonusNeedsExchange?-2:-1),"sign "+n.Name);
                r=Reload(r);
                Check(r.LastLoan==loan && r.Gold==gold+loan && r.Due==debt && r.Remaining==term &&
                    r.Clause==-1 && r.Prepaid==0,"preview matches signature "+n.Name);
            }
            var coop=Run.Restore(s with {SharedCalendar=true}).Offers[2];
            if(coop.Arg is Run.Bloodbath or Run.BeastNight)Check(coop.Cost.Contains("전원 적용"),"shared cost disclosed");
            shared.Add(coop.Arg);
            if(seen.Count==20 && shared.Count==20)break;
        }
        var active=Enumerable.Range(0,Run.Deals.Length).Except(new[]{Run.Usury,Run.TicketLoan}).ToHashSet();
        Check(seen.SetEquals(active),"missing offers "+string.Join(",",active.Except(seen)));
        Check(shared.SetEquals(active),"co-op eligibility "+string.Join(",",active.Except(shared)));
    }

    static Run Signed(Run paid,int note)
    {
        var r=Run.Restore(paid.Capture() with {Clause=note});
        Check(r.Renew(r.BonusCopies>0 && r.BonusNeedsExchange?-2:-1),"test signature "+note);
        return Reload(r);
    }
    static void FinancialTerms()
    {
        for(int contract=1;contract<Run.Debts.Length;contract++)
        {
            var p=Paid(347+contract,contract);
            int face=Run.Debts[contract];
            int Pct(int pct)=>(face*pct+50)/100;
            var cash=Signed(p,Run.QuickCash);
            Check(cash.LastLoan==Run.Loans[contract]+Pct(20) && cash.Due==face+Pct(30),"cash "+face);
            var cost=Signed(p,Run.BloodPact);
            Check(cost.Bloody && cost.DealDebt==Pct(15) && cost.Due==face+Pct(15),"bloody "+face);
            var delay=Signed(p,Run.Extension);
            Check(delay.Extended && delay.Remaining==Run.Term+1 && delay.Due==face+Pct(15),"extension "+face);
            var rebond=Signed(p,Run.Rebond);
            Check(rebond.Waived==Pct(25) && rebond.Due==face-Pct(25) && rebond.Prepaid==0,"rebond "+face);

            // A related rare with the reserved early slot still vacant.
            var q=Run.Restore(p.Capture() with {Cards=new[]{10},CardLevels=new[]{1},Brands=null});
            int rare=q.BloodTarget().Id;
            Check(rare>=0 && Run.Rare(rare) && Run.Traits[rare].Tag=="나락","related rare");
            int bonus=rare==q.BonusTrait?q.BonusCopies:0;
            var card=Signed(q,Run.BloodCard);
            Check(card.LevelOf(rare)==q.LevelOf(rare)+bonus+1 && card.Due==face+Pct(10),"blood card "+face);
            var blocked=Run.Restore(q.Capture() with {DealCard=rare,Clause=Run.BloodCard,Banned=new[]{rare}});
            Check(blocked.NextDue==face && blocked.BloodTarget().Id==-1,"unavailable card voids cost");
            Check(blocked.Renew() && blocked.Due==face,"no cost for unavailable card");
        }
    }

    // Replay each candidate from the same betting room, so that the test
    // chooses a real survivor or casualty without relying on specific classes.
    static Run Fight(Run r,Func<Run,bool> wanted)
    {
        var before=r.Capture();
        foreach(var f in r.Match.Fighters.Where(f=>r.BetBlock(f)==null))
        {
            var test=Run.Restore(before);
            test.Bet(test.SideFighter(f.Kind));test.Start();test.Step(120);
            if(!wanted(test))continue;
            r.Bet(f);
            var due=test.Pick.Alive?r.OpeningDebt:r.LossDebt;
            bool variable=r.VariableDebt;
            r.Start();r.Step(.5f);r=Reload(r);
            r.Step(120);
            Check(r.Phase==Phase.Result && wanted(r) && r.Due==test.Due && r.Gold==test.Gold &&
                r.Waived==test.Waived && r.DealDebt==test.DealDebt,"identical after mid-match reload");
            Check(variable || due==r.Due,$"debt forecast {due} / {r.Due}");
            var settled=Reload(r);
            settled.Step(120);
            Check(settled.Due==r.Due && settled.Gold==r.Gold && settled.DealDebt==r.DealDebt &&
                settled.Waived==r.Waived,"settled once");
            return settled;
        }
        return null;
    }
    static void WagerConditions()
    {
        foreach(int deal in new[]{Run.FirstBet,Run.HitList,Run.DoubleLife,Run.LongShot,Run.Leash})
        foreach(bool win in new[]{true,false})
        {
            Run settled=null;
            for(int seed=0;seed<48 && settled==null;seed++)
            {
                var r=Signed(Paid(seed),deal);
                r.Advance();
                settled=Fight(r,test=>(deal switch
                {
                    Run.FirstBet=>test.Match.FirstBlood==test.Pick.Kind,
                    Run.HitList=>!test.Favorite.Alive,
                    _=>test.Pick.Alive
                })==win);
            }
            Check(settled!=null,"outcome not reached "+deal+" "+win);
            int delta=deal switch
            {
                Run.FirstBet=>win?-33:11, Run.HitList=>win?-44:22,
                Run.Leash=>win?0:settled.Stake,
                Run.DoubleLife=>win?0:settled.Stake/2,
                _=>win?0:22
            };
            Check(settled.Due==220+delta && settled.Waived==Math.Max(0,-delta) &&
                settled.DealDebt==Math.Max(0,delta) && !settled.Doubled && !settled.Marked &&
                !settled.Sworn(Run.Oath.FirstBlood) && !settled.Leashed,"first match "+deal+" "+win);
            if(deal==Run.LongShot)
            {
                Check(settled.Sworn(Run.Oath.LongShot),"longshot persists");
                continue;
            }
            settled.OpenShop();settled.Advance();
            int amount=settled.Due;
            var second=Fight(settled,_=>true);
            Check(second.Due==amount,"first-only clause repeated "+deal);
        }
    }
    static void Ongoing()
    {
        var r=Signed(Paid(403),Run.Rebond);
        for(int n=0;n<Run.Term;n++)
        {
            r.Advance();
            int due=r.Due;
            r=Fight(r,_=>true);
            Check(r.Due==due+(due*15+99)/100,"compound interest "+n);
            r.OpenShop();
            if(n==0)
            {
                r=Run.Restore(r.Capture() with {Gold=11});
                Check(r.Repay() && r.Prepaid==11,"deduct payment from balance before interest");
                r=Run.Restore(r.Capture() with {Gold=200});
            }
        }
        foreach(bool win in new[]{true,false})
        {
            r=Signed(Paid(402),Run.Unbeaten);
            for(int n=1;n<=Run.Term;n++)
            {
                r.Advance();
                r=Fight(r,g=>g.Pick.Alive==win);
                Check(r!=null && r.Due==(win?n==3?165:220:242),"unbeaten current contract "+n);
                r.OpenShop();
            }
            Check(!r.Sworn(Run.Oath.Unbeaten),"unbeaten closed");
        }

        // Pay down to a smaller outstanding balance than the earned discount.
        // The receipts must still show the result before the last loan closes.
        r=Signed(Paid(432,Run.Debts.Length-1),Run.Unbeaten);
        for(int day=0;day<Run.Term;day++)
        {
            if(day==2)
            {
                r=Run.Restore(r.Capture() with {Gold=r.Due-123});
                Check(r.Repay() && r.Due==123,"small remaining balance");
                r=Run.Restore(r.Capture() with {Gold=100});
            }
            r.Advance();
            r=Fight(r,g=>g.Pick.Alive);
            Check(r!=null,"actual final survivor");
            if(day==2)Check(r.Due==0 && r.Waived==123 && r.Prepaid==r.Principal-123,"discount capped by balance");
            r.OpenShop();
        }
        Check(r.Phase==Phase.Won,"discount can settle final debt");
    }

    static void Early()
    {
        var p=Paid(123);
        var r=Run.Restore(p.Capture() with {Perks=(int)Run.Perk.EarlyDouble,Cards=Array.Empty<int>(),
            CardLevels=Array.Empty<int>(),Brands=null});
        Check(r.RewardDays==2 && r.BonusCopies==2 && r.BonusTickets==4,"early quote");
        Check(r.Redial() && !r.Redial(),"once per renewal");
        int before=r.Tickets,id=r.BonusTrait;
        Check(r.Renew(),"early sign");
        r=Reload(r);
        Check(r.Tickets==before+5 && r.LevelOf(id)==2 && r.Redials==0,"double only early reward");
        r=Run.Restore(r.Capture() with {Gold=r.Due});
        Check(r.Repay() && r.CanRedial && r.Redial(),"new redraw after renewal");

        r=Run.Restore(new Run(824).Capture() with {KeepsakeGold=20,Perks=(int)Run.Perk.Keepsake});
        r.Bet(r.Match.Fighters[0]);
        Check(r.WinBalance==r.Gold-r.Stake+(long)(r.Stake+20)*r.OddsQuarters(r.Pick)/4,"carry included in win preview");
    }

    // Seats share a battle seed but keep independent draws. Loading must
    // preserve both the displayed desk and draws made later with a ticket.
    static void CoopReplay()
    {
        foreach(int seat in new[]{1,2,888})
        {
            var live=Run.ForClassicCoop(seat,347);
            live.Bet(live.Match.Fighters[0]);live.Start();live.Step(120);live.OpenShop();
            Check(live.CoopReceive(live.Due) && live.Repay(),"fund co-op renewal");
            var copy=Reload(live);
            Check(copy.SharedCalendar && copy.BonusTrait==live.BonusTrait && copy.Offers.SequenceEqual(live.Offers),
                "co-op personal desk after reload");
            Check(live.Redial() && copy.Redial() && copy.Offers.SequenceEqual(live.Offers),
                "co-op personal redraw after reload");
            Check(live.TakeOffer(2) && copy.TakeOffer(2) && live.Renew() && copy.Renew(),"sign co-op red note");
            Check(copy.BonusTrait==live.BonusTrait && copy.Due==live.Due && copy.Gold==live.Gold &&
                copy.Cards.SequenceEqual(live.Cards) && copy.Oaths==live.Oaths,"co-op contract after reload");
        }
    }

    static void SharedArena()
    {
        var p=Paid(347).Capture() with {SharedCalendar=true};
        var players=new[]{Run.Bloodbath,Run.Bloodbath,Run.BeastNight,Run.BeastNight,-1}
            .Select((clause,i)=>Signed(Run.Restore(p with {RunSeed=119+i}),clause)).ToArray();
        foreach(var r in players)r.Advance();
        var ballot=new BottleBallot(players[0].Match.Day,players.Select((r,i)=>(i,r)).ToDictionary(x=>x.i,x=>x.r.ContractGate));
        int goal=players[0].Match.OpeningGoal-1;
        Check(goal>0 && ballot.Rules.Goal==goal && ballot.Rules.Incident==Run.EventPlan.Beast,"merge each shared cost once");
        for(int i=0;i<players.Length;i++)
        {
            var r=players[i];
            Check(r.Sworn(Run.Oath.Bloodbath)==(i<2) && r.Sworn(Run.Oath.BeastNight)==(i is 2 or 3),"personal benefit");
            r.PrepareGate(ballot.Rules);
            Check(r.ResolveBottle() && r.Match.Goal==goal && r.Match.Incident?.Kind==Battle.HazardKind.Beast,"same plan all seats");
            r.Bet(r.Match.Fighters[0]);r.Start();r.Step(120);
            Check(r.Match.Done && r.Match.Alive==goal &&
                r.Match.Fighters.Select(f=>f.Hp).SequenceEqual(players[0].Match.Fighters.Select(f=>f.Hp)),"same match all seats");
        }
    }

    public static void RunAll()
    {
        Catalogue();
        FinancialTerms();
        WagerConditions();
        Ongoing();
        Early();
        CoopReplay();
        SharedArena();
        Console.WriteLine("Red contracts OK | 20 solo and shared candidates, 5 principals, forecasts, one-shot and compounding terms, early rewards, restored final win");
    }
}

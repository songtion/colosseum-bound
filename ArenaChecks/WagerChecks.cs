using System.Text.Json;

static class WagerChecks
{
    static void Require(bool value,string why)
    {
        if(!value) throw new InvalidOperationException("Betting rules: "+why);
    }
    static Run Reload(Run game)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(game.Capture())));
    static Fighter Best(Run game)=>game.Match.Fighters.MaxBy(f=>f.Power);
    static void Fight(Run game,Fighter pick)
    {
        game.Bet(pick);
        game.Start();
        game.Step(120);
        Require(game.Phase==Phase.Result,"did not settle");
    }
    public static void RunAll()
    {
        var first=new Run(903);
        Require(first.Gold==80 && first.Due==95 && first.Stake==20 && first.FirstGift==8,"new contract");
        var old=Run.Restore(first.Capture() with{OpeningPrincipal=80,Due=80});
        Require(old.Principal==80 && old.Prepaid==0 && Reload(old).Due==80,"old opening balance");
        Require(first.ChooseOpeningGift(25) && !first.ChooseOpeningGift(24),"loan selection");
        first=Reload(first);
        first.Bet(Best(first));
        first.Start();
        Require(first.ItemSlot(0)==25 && first.Gold==60 && first.GiftOnLoan && !first.ChooseOpeningGift(8),"free fan");
        first=Reload(first);
        first.Step(120);
        Require(first.ItemKindsHeld==0 && !first.GiftOnLoan && first.Pick.Alive,"expired fan");
        first.OpenShop();
        first.Advance();
        foreach(var (kind,slots) in new[]{(Run.Oath.Leash,3),(Run.Oath.LongShot,4)})
        {
            var restricted=Run.Restore(first.Capture() with{Oaths=(int)kind,PactMatches=0});
            var allowed=restricted.Match.Fighters.Where(f=>restricted.BetBlock(f)==null).ToArray();
            Require(allowed.Length>0 && (kind!=Run.Oath.Leash || restricted.TiedBand && allowed.Length==slots),"tied rank prevented all bets");
            restricted.Bet(allowed[0]);
            Require(restricted.Pick!=null,"legal wager");
        }

        int protection=0,losses=0,wins=0;
        for(int seed=1;seed<=128;seed++)
        {
            var r=new Run(seed);
            foreach(bool insurance in new[]{false,true})
            {
                var g=Run.Restore(r.Capture() with {Gold=80+seed, Insured=insurance,Due=80+seed*2});
                foreach(var f in g.Match.Fighters)
                {
                    g.Bet(f);
                    int s=g.StakeFloor, expected=0;
                    for(;;s=Math.Min(g.StakeLimit,s+g.StakeStepNow))
                    {
                        int fee=insurance?(s+3)/4:0;
                        if(g.Gold>=fee+s && g.Gold-s-fee+(long)s*g.OddsQuarters(f)/4>=g.Due){expected=s;break;}
                        if(s==g.StakeLimit)break;
                    }
                    Require(g.RepaymentNotch()==expected,"incorrect repayment notch");
                    ++protection;
                }
            }
            Require(r.ItemStock[1] is 10 or 12 or 15 or 20 or 25 && r.ItemStock.Distinct().Count()==3,"control supply");
            var a=Run.Restore(r.Capture() with{Gold=40, Insured=true, StakeCap=2});
            a.Bet(Best(a));a.SetStake(40);a.Start();
            Require(a.Phase==Phase.Betting && a.Gold==40 && !a.CanStartStake,"unaffordable insurance");
            a.SetStake(seed%2==0 ? 5 : 25);
            var win=a.WinBalance; var loss=a.LossBalance;
            Require(a.InsuranceRefund-a.InsuranceFee==a.Stake/4,"protected amount");
            a.Start();a=Reload(a);a.Step(120);
            Require(a.Gold==(a.Pick.Alive?win:loss),"cash quote including insurance");
            if(a.Pick.Alive)wins++;else losses++;
        }
        Require(wins>0 && losses>0,"insurance sample");

        var patron=Run.Restore(new Run(103).Capture() with{Perks=(int)Run.Perk.Patron,Gold=1200});
        int alive=0;
        for(int day=0;day<3;day++)
        {
            var pick=Best(patron);
            Fight(patron,pick);
            if(pick.Alive)++alive;
            Require(patron.Tickets==Run.StartTickets+(alive>0?2:0),"patron ticket ceiling");
            patron.OpenShop();
            Require(patron.ShuffleCost==0 && patron.Shuffle() && patron.ShuffleCost>0,"patron refresh");
            if(day<2)patron.Advance();
        }
        Require(alive>=2,"test needs multiple survivals");
        Require(patron.Repay() && patron.Renew(),"new pact");
        Require(patron.Round==1 && patron.Unlocked(0) && !patron.Unlocked(3) &&
            patron.PendingRoyal==0 && patron.Rings==0,"first renewal opens only the prison");
        patron.Advance();
        int before=patron.Tickets;
        // Force a real survivor in the new pact, independent of the favourite's luck.
        var safe=patron.Match.Fighters.First(f=>{
            var clone=Reload(patron);
            Fight(clone,clone.Match.Fighters.Single(g=>g.Kind==f.Kind));
            return clone.Pick.Alive;
        });
        Fight(patron,safe);
        Require(patron.Pick.Alive && patron.Match.Royal==0 && patron.Tickets==before+2,
            "renewed patron grants two tickets without an early decree");

        int blood=0,unbeaten=0,finalUnbeaten=0;
        for(int seed=0;seed<150;seed++)
        {
            var g=new Run(seed);
            var signed=Best(g);
            g=Run.Restore(g.Capture() with{Signed=signed.Kind,SignedName=signed.Name});
            Fight(g,Best(g));
            Require((g.Signed>=0)==g.Pick.Alive,"expired exclusive contract");
            g.OpenShop();
            var paid=g.Capture() with{Due=0};
            Require(Run.Restore(paid).DealOffer!=Run.BloodPact,"kill pact without a card");
            var armed=Run.Restore(paid with{ Cards=new[]{3},CardLevels=new[]{1}, Brands=null });
            if(armed.DealOffer==Run.BloodPact)blood++;
            if(armed.DealOffer==Run.Unbeaten)unbeaten++;
            // A discount on the active debt is still useful in the final contract.
            while(armed.Round<Run.Debts.Length-2)
            {
                Require(armed.Renew(),"later pact");
                armed.Advance();
                Fight(armed,Best(armed));
                armed.OpenShop();
                armed=Run.Restore(armed.Capture() with{Due=0});
            }
            if(armed.DealOffer==Run.Unbeaten)
            {
                Require(armed.DealGain(Run.Unbeaten).Contains("3000G"),"discount on the final principal");
                finalUnbeaten++;
            }
        }
        Require(blood>0 && unbeaten>0 && finalUnbeaten>0,"valid deals missing");
        Console.WriteLine($"Wager rules OK | {protection} quotes, {wins} insured wins and {losses} losses, rank fallback, lender, opening supplies");
    }
}

using System.Text.Json;

// Reconcile the real wager against the live receipt, all credited income and
// what survives a reload, both in battle and after the closing payment.
static class PayoutChecks
{
    static void Check(bool value,string note)
    {
        if(!value)throw new InvalidOperationException(note);
    }

    static Run Open(int seed,int stake,int[] cards,int[] levels=null,int gold=80,int perks=0,bool weakest=false)
    {
        var r=Run.Restore(new Run(seed).Capture() with {Gold=gold,StakeCap=2,Cards=cards,
            CardLevels=levels??cards.Select(_=>1).ToArray(),Brands=null,Perks=perks});
        r.Bet(weakest?r.Match.Fighters.MinBy(f=>f.Power):r.Match.Fighters.MaxBy(f=>f.Power));
        r.SetStake(stake);
        r.Start();
        Check(r.Phase==Phase.Fight && r.Stake==stake,"stake fixture");
        return r;
    }
    static void Emit(Run r,string key) =>
        r.Match.OnEvent(r.Pick,r.Match.Fighters.First(f=>f!=r.Pick),key,0);
    static Run Resume(Run r)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));

    public static void RunAll()
    {
        var g=new Run(45);
        g.Bet(g.Match.Fighters.MaxBy(f=>f.Power));g.SetStake(20);g.Start();g.Step(120);g.OpenShop();g.Advance();
        var m=Run.Restore(g.Capture() with {Cards=new[]{1,4,3},CardLevels=new[]{1,1,1},Brands=null});
        var starter=Run.Restore(m.Capture() with {FirstPurchase=new Run.StarterPick(1,0)});
        starter.Bet(starter.Match.Fighters[0]);starter.Start();
        Emit(starter,"회피");Emit(starter,"정타");
        starter=Resume(starter);Emit(starter,"패링");
        Check(starter.StarterPot==8 && starter.FlatPot==8 && starter.RawPot==16 && starter.Pot==40,
            "starter bonus doubled by the chain or lost on resume");
        m.Bet(m.Match.Fighters.MaxBy(f=>f.Power));m.SetStake(20);
        int n=0;
        int[] expectedRaw={10,20,30,36,42,52}, added={10,10,40,48,18,30}, revalue={0,0,20,30,0,0};
        m.OnPayment=p=>{
            if(!p.Pending)return;
            Check(m.RawPot==expectedRaw[n] && p.Gold==added[n] && p.Revalued==revalue[n] &&
                m.Pot==m.RawPot*p.Factor && m.SettledPot==m.Pot,"whole pot repricing "+n);
            n++;
        };
        m.Start();m.Step(120);
        Check(n==6 && m.RawPot==52 && m.ChainFactor==3 && m.Survival==396 && m.Gold==436,"golden match");
        m=Resume(m);
        Check(m.SettledPot==156 && m.Survival==396 && m.ChainFactor==3,"settled receipt");
        m.OpenShop();m.Advance();
        Check(m.SettledPot==0 && m.ChainFactor==1 && m.RawPot==0,"receipt not cleared");

        var small=Open(1,5,new[]{Run.Cautious,3,Run.HeadPrice});
        Emit(small,"처치");
        Check(small.RawPot==33 && small.Pot==66 && small.ChainLength==2,"small stake doubles two cards then triples once");
        small=Resume(small);Emit(small,"처치");
        Check(small.RawPot==44 && small.Pot==88,"minimum stake trigger repeated on resume");
        var below=Open(1,40,new[]{Run.HighRoller,4},gold:81);
        Emit(below,"패링");Check(below.Pot==10,"under half on odd purse");
        var high=Open(1,40,new[]{Run.HighRoller,4,Run.AllFunds});
        Emit(high,"패링");Check(high.Pot==15 && high.ChainLength==1,"half purse qualifier");
        var full=Open(1,80,new[]{Run.HighRoller,Run.HeadPrice,Run.AllFunds,Run.Cautious,4});
        Emit(full,"패링");Check(full.Pot==45 && full.ChainFactor==3,"all in before a chain");
        Emit(full,"처치");Check(full.Pot==(15+12)*4 && full.ChainLength==2,"all in plus head price");
        var upgrade=Open(1,80,new[]{Run.HighRoller,Run.AllFunds,4},new[]{2,2,1});
        Emit(upgrade,"패링");Check(upgrade.RawPot==18 && upgrade.ChainFactor==4 && upgrade.Pot==72,"upgraded modifiers");
        var singles=Open(1,20,new[]{4,1});
        Emit(singles,"패링");Emit(singles,"회피");
        var legacy=Run.Restore(singles.Capture() with {Payout=null});
        Emit(legacy,"회피");Check(legacy.Pot==32+12,"legacy carry counted twice");

        // Old saves may still contain the removed comparison table.
        var old=JsonSerializer.SerializeToNode(full.Capture());
        old["Payout"]["Steps"]=JsonSerializer.SerializeToNode(new[]{new {Other=10,HeadRate=0,HeadPlus=0,Growth=1,Links=1}});
        old["Payout"]["TableRate"]=0.5;
        var restored=Run.Restore(old.Deserialize<Run.State>());
        Check(restored.SettledPot==full.SettledPot && !JsonSerializer.SerializeToNode(restored.Capture())["Payout"].AsObject().ContainsKey("Steps"),
            "old comparison data changed the paid pot or survived resaving");

        int[][] racks={
            new[]{Run.HighRoller,Run.HeadPrice,Run.AllFunds,Run.Cautious,3},
            new[]{Run.HeadPrice,Run.AllFunds,4,21,51},
            new[]{Run.Cautious,Run.HighRoller,3,20,57},
            new[]{Run.HeadPrice,Run.HighRoller,4,63,3},
            new[]{Run.HeadPrice,Run.AllFunds,Run.Cautious,20,52}
        };
        int won=0,lost=0,bonuses=0,salvaged=0;
        foreach(int[] ids in racks)
        for(int seed=1;seed<=32;seed++)
        foreach(int price in new[]{5,20,40,80})
        {
            var r=Open(seed,price,ids,perks:(int)(Run.Perk.Condolence|Run.Perk.Keepsake|Run.Perk.MedalPay|
                Run.Perk.Scribe|Run.Perk.BloodBounty),weakest:seed%4==0);
            var paid=new List<Run.Payment>();
            r.OnPayment=paid.Add;
            r.Step(4);
            r=Resume(r);
            r.OnPayment=paid.Add;
            r.Step(120);
            var rows=paid.Where(p=>p.Pending).ToList();
            int pot=rows.Sum(p=>p.Gold);
            int flat=rows.Where(p=>p.Mask==0 || p.Key=="판 곱").Sum(p=>p.Gold);
            int raw=rows.Where(p=>p.Mask!=0 && p.Key!="판 곱").Sum(p=>p.Base);
            int table=rows.Where(p=>p.Key=="판 곱").Sum(p=>p.Gold);
            int extras=paid.Where(p=>!p.Pending && p.Key!="생존").Sum(p=>p.Gold);
            int survival=r.Pick.Alive?(price+pot)*r.OddsQuarters(r.Pick)/4:0;
            string note=$"seed {seed} [{string.Join(',',ids)}] {price}G";
            Check(r.Phase==Phase.Result && pot==raw*r.ChainFactor+flat && r.Pot==0 &&
                r.Gold==80-price+survival+extras && r.Survival==survival && r.Actions==extras &&
                r.Forfeit==(r.Pick.Alive?0:pot),"reconcile credited amounts "+note);
            var result=Resume(r);
            Check(result.Gold==r.Gold && result.SettledPot==pot && result.RawPot==raw && result.FlatPot==flat &&
                result.TableBonus==table && result.Actions==extras && result.Survival==survival &&
                result.Forfeit==r.Forfeit,"resume final receipt "+note);
            if(r.Pick.Alive)won++;else lost++;
            if(table>0)bonuses++;
            if(!r.Pick.Alive && extras>0)salvaged++;
        }
        Check(won>0 && lost>0 && bonuses>0 && salvaged>0,"missing receipts");
        Console.WriteLine($"Payouts OK | (20 + 52 x 3) x 2.25 = 396, stake cards and save, {won} wins + {lost} losses, {bonuses} table bonuses, {salvaged} salvage receipts");
    }
}

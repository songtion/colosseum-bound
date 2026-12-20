using System.Text.Json;

public static class StarterChecks
{
    static readonly int[] Starters={0,1,3,4};
    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException("Starter cards: "+reason);
    }
    static Run Resume(Run r) => Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));
    static void OpenShop(Run r)
    {
        r.Bet(r.Match.Fighters.MaxBy(f=>f.Power));
        r.Start();
        r.Step(120);
        r.OpenShop();
        Check(r.Phase==Phase.Shop,"failed to reach shop");
    }
    static Run Shop(int seed,Run.RetryChoice retry=null)
    {
        var r=new Run(seed);
        if(retry!=null)
        {
            r.BeginRetry(retry);
            r=Resume(r);
            Check(r.Retry==retry && r.Cards.Count==0 && r.Tickets==2,"reservation did not survive a reload");
        }
        OpenShop(r);
        return r;
    }
    static void CheckPair(Run r)
    {
        Check(r.Sale.Take(2).All(id=>Starters.Contains(id) && r.CardPrice(id)==2)
            && Run.Traits[r.Sale[0]].Tag!=Run.Traits[r.Sale[1]].Tag && r.Sale[2]>=0 &&
            r.Sale.Distinct().Count()==3 && r.StarterOffer(0) && r.StarterOffer(1) && !r.StarterOffer(2),
            "wrong slots or duplicate starter");
    }
    static void Shelves()
    {
        var seen=new HashSet<int>();
        var grades=new HashSet<int>();
        int suggestions=0,unrestricted=0;
        for(int seed=0;seed<128;seed++)
        {
            var r=Shop(seed);
            CheckPair(r);
            seen.UnionWith(r.Sale.Take(2));
            grades.Add(Run.Traits[r.Sale[2]].Rarity);
            if(Starters.Contains(r.Sale[2]))
            {
                // Forced repeat collides with the naturally rolled free slot.
                int id=r.Sale[2];
                var repeat=Shop(seed,new(new(id,1),false));
                CheckPair(repeat);
                Check(repeat.Sale[1]==id && Run.Traits[repeat.Sale[2]].Rarity==0,"forced repeat changed grade");
                var change=Shop(seed,new(new(id,0),true));
                CheckPair(change);
                Check(change.Sale[2]==id && !change.Sale.Take(2).Contains(id) &&
                    Run.Traits[change.Sale[0]].Tag!=Run.Traits[id].Tag,"free slot must allow a rejected card");
                unrestricted++;
            }
            int picked=r.Sale[0];
            Check(r.BuyTrait(0) && r.Tickets==0 && r.StarterReady(picked) && !r.StarterOffer(1),"price or bonus ownership");
            Check(r.Shuffle() && !r.StarterOffer(0) && !r.StarterOffer(1) && r.Sale.Distinct().Count()==3,"reroll reopened starter offer");
            if(r.SuggestedCard>=0)
            {
                suggestions++;
                int partner=picked switch {0=>8,1=>14,3=>9,4=>15,_=>-1};
                Check(r.Sale[0]==partner && r.PartnerOf(partner)==picked,"wrong follow-up");
            }
        }
        Check(seen.SetEquals(Starters) && grades.Count==3 && unrestricted>0 && suggestions is >40 and <88,
            "starter coverage, third-slot rarity, or follow-up frequency");
        var extra=Run.Restore(Shop(3).Capture() with {Tickets=10});
        int second=extra.Sale[1];
        Check(extra.BuyTrait(2) && extra.FirstPurchase==null && extra.BuyTrait(1) && extra.BuyTrait(0) &&
            extra.FirstPurchase==new Run.StarterPick(second,1) && extra.StarterReady(second) &&
            extra.Cards.Count(extra.StarterReady)==1,"only the first paid opening card can earn 8G");
        var skipped=Run.Restore(Shop(7).Capture() with {Tickets=8});
        Check(skipped.Shuffle() && skipped.BuyTrait(0) && skipped.FirstPurchase==null,"reroll granted bonus");
        var rejected=Run.Restore(Shop(8).Capture() with {Tickets=0});
        Check(!rejected.BuyTrait(0) && rejected.FirstPurchase==null && rejected.StarterOffer(1),"failed purchase used opportunity");
    }
    static Run SecondMatch(int card)
    {
        var r=Shop(12,new(new(card,1),false));
        Check(r.BuyTrait(1),"starter purchase");
        r=Resume(r);
        r.Advance();
        Check(r.Match.Day==2 && r.StarterReady(card),"day two");
        return r;
    }
    static void Emit(Run r,string key,int other=0)
    {
        var opponent=r.Match.Fighters.Where(f=>f!=r.Pick).ElementAt(other);
        r.Match.OnEvent(r.Pick,opponent,key,0);
    }
    static void Trigger(Run r,int card)
    {
        if(card==0) r.Pick.Hits=3;
        Emit(r,card switch {0=>"정타",1=>"회피",3=>"처치",_=>"패링"});
    }
    static void Follow(Run r,int card)
    {
        if(card==4)Emit(r,"공격");
        Emit(r,card==0?"스킬":"정타");
    }
    static void Windows()
    {
        foreach(int card in Starters)
        foreach(bool late in new[]{true,false})
        {
            var r=SecondMatch(card);
            r.Bet(r.Match.Fighters.MaxBy(f=>f.Power));
            r.Start();
            if(card==0){ r.Pick.Hits=2; Emit(r,"정타"); Emit(r,"스킬"); Check(r.Pot==0,"two hits opened triple"); }
            if(card==4)
            {
                Trigger(r,card); Emit(r,"정타");
                Trigger(r,card); Emit(r,"공격",1); Emit(r,"정타",1);
                Trigger(r,card); Emit(r,"공격"); Emit(r,"공격"); Emit(r,"정타");
                Check(r.StarterReady(card),"counter needs a clean first attack on the same foe");
            }
            Trigger(r,card);
            r=Resume(r);
            // No other event may re-arm the bonus while the clock advances.
            var events=r.Match.OnEvent;
            r.Match.OnEvent=null;
            int ticks=late?210:30;
            for(int i=0;i<ticks;i++)r.Step(1f/60);
            r.Match.OnEvent=events;
            Check(r.Match.CurrentTick==ticks && r.Pick.Alive,"timer fixture");
            int before=r.Pot;
            List<Run.Payment> money=new();
            r.OnPayment=money.Add;
            Follow(r,card);
            Check(r.Pot-before==8 && !r.StarterReady(card),"opening action did not survive to the follow-up for "+card);
            Check(money.Single() is {Key:Run.StarterAward,Gold:8,Mask:0,Pending:true,Factor:1,Combo:null},"bonus entered chain");
            r=Resume(r);
            Trigger(r,card);
            before=r.Pot;
            Follow(r,card);
            Check(r.Pot==before && !r.StarterReady(card),"repeated bonus after restore");
        }
        var later=SecondMatch(1);
        OpenShop(later);
        later.Advance();
        later.Bet(later.Match.Fighters[0]);
        later.Start();
        Trigger(later,1); Follow(later,1);
        Check(later.Pot==6 && !later.StarterReady(1),"day three did not expire");
    }
    static void Payouts()
    {
        var state=SecondMatch(1).Capture();
        foreach(int[] cards in new[]{new[]{1,14,40,51,21},new[]{1,14,0,3,64}})
        {
            int alive=0;
            for(int seat=0;seat<8;seat++)
            {
                Run Play(bool bonus)
                {
                    var r=Run.Restore(state with {Cards=cards,CardLevels=new[]{2,1,1,1,1},Brands=null,
                        TwinCard=1,SealCard=1,DoubleBooks=true,FirstPurchase=bonus?state.FirstPurchase:null});
                    r.Bet(r.Match.Fighters[seat]);
                    r.Start();
                    var paid=new List<Run.Payment>();
                    r.OnPayment=paid.Add;
                    Emit(r,"낙사");Trigger(r,0);Trigger(r,3);
                    Trigger(r,1);Follow(r,1);Trigger(r,1);Follow(r,1);
                    Check(paid.Count(p=>p.Key==Run.StarterAward)==(bonus?1:0) &&
                        paid.Count(p=>(p.Mask&2)!=0)==2,"permanent follow-up failed to repeat");
                    r.Step(120);
                    return r;
                }
                var plain=Play(false);
                var withBonus=Play(true);
                bool won=plain.Pick.Alive;
                if(won)alive++;
                Check(withBonus.Actions==plain.Actions && withBonus.Survival-plain.Survival==
                    (won?8*plain.OddsQuarters(plain.Pick)/4:0) && withBonus.Forfeit-plain.Forfeit==(won?0:8),
                    "bonus was multiplied, copied, or salvaged");
            }
            Check(alive is >0 and <8,"need both outcomes");
        }
    }
    static Run Lose(Run r)
    {
        while(r.Remaining>0){ r.Advance(); OpenShop(r); }
        r=Run.Restore(r.Capture() with {Gold=0,Due=100});
        r.Advance();
        Check(r.Phase==Phase.Lost,"loss fixture");
        return r;
    }
    static void Retry()
    {
        Check(!Lose(Shop(1)).CanRetryStarter,"offered a retry without a purchase");
        foreach(bool change in new[]{true,false})
        {
            var r=Shop(23);
            int purchased=r.Sale[1];
            Check(r.BuyTrait(1) && r.ClaimRetry(change)==null && r.Sell(0),"no retry on voluntary exit");
            var lost=Lose(Resume(r));
            var choice=lost.ClaimRetry(change);
            Check(choice==new Run.RetryChoice(new(purchased,1),change) && lost.ClaimRetry(!change)==null,
                "retry needs exactly one default, even with zero triggers");
            var next=Shop(45,choice);
            CheckPair(next);
            Check(change ? !next.Sale.Take(2).Contains(purchased) && Run.Traits[next.Sale[1]].Tag!=Run.Traits[purchased].Tag
                : next.Sale[1]==purchased,"retry slot");
            Check(next.BuyTrait(1) && next.Tickets==0 && !Lose(Resume(next)).CanRetryStarter,"chained reservation");
        }
    }
    public static void RunAll()
    {
        Shelves();
        Windows();
        Payouts();
        Retry();
        Console.WriteLine("Starter shelves, one-time links, payouts, saves and retries passed.");
    }
}

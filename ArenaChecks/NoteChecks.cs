using System.Text.Json;
using P=Run.Perk;

// Verify the offers actually presented by the lender and their public actions.
static class NoteChecks
{
    static void Check(bool valid,string why)
    {
        if(!valid)throw new InvalidOperationException("renewal: "+why);
    }
    static Run Reload(Run r)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));

    static Run Finish(Run r,int seat=0)
    {
        r.Bet(r.Match.Fighters[seat]);
        r.Start();r.Step(120);r.OpenShop();
        return r;
    }

    static void Catalogue()
    {
        var expected=Run.PerkNotes.Where(n=>n.Id is not (P.BigSpender or P.FourthTier or P.Agitator))
            .Select(n=>n.Name).Concat(new[]{"행운의 흉터","위조 계약서","확장 주머니","전속 계약","재발동 인장"}).ToHashSet();
        Check(expected.Count==34,"34 different white notes");
        Run.State shop=Enumerable.Range(1,24).Select(i=>Finish(new Run(i))).First(r=>r.Pick.Alive).Capture();
        int[][] racks={new[]{0,1,3,11,52},new[]{4,10,11,17},Array.Empty<int>(),new[]{0,3,10,52},new[]{3,1,11}};
        for(int i=0;i<512 && expected.Count>0;i++)
        {
            var cards=racks[i%racks.Length];
            var paid=Run.Restore(shop with {RunSeed=124+i,Round=4,Deadline=4,Gold=200,Due=0,Tickets=10,
                Cards=cards,CardLevels=Enumerable.Repeat(1,cards.Length).ToArray(),Brands=null,Inventory=new[]{1,0,0}});
            for(int pass=0;pass<2;pass++)
            {
                var desk=paid.Offers;
                Check(desk.Length==3 && desk.Select(o=>o.Name).Distinct().Count()==3 && !desk[0].Red &&
                    !desk[1].Red && desk[2].Red && desk.All(o=>!string.IsNullOrWhiteSpace(o.Gain)),"distinct, complete desk");
                for(int j=0;j<2;j++)
                {
                    var o=desk[j];
                    if(!expected.Remove(o.Name))continue;
                    var r=Reload(paid);
                    Check(r.Offers.SequenceEqual(desk) && r.TakeOffer(j) && !r.OffersOpen && !r.TakeOffer(j),"select "+o.Name);
                    Check(r.Renew(r.BonusCopies>0 && r.BonusNeedsExchange?-2:-1),"confirm "+o.Name);
                    r=Reload(r);
                    Check(o.Kind switch
                    {
                        1=>r.ComboLevels.Select((v,k)=>v-Run.ComboStart[k]).All(v=>v==1),
                        4=>r.Fortune==10,6=>r.PocketBonus==1 && r.ItemBonus==1,
                        7=>r.Has(Run.PerkNotes[o.Arg].Id),
                        8=>r.SealCard==cards[o.Arg],9=>r.SignedTo(r.Pick),_=>false
                    },"apply "+o.Name);
                }
                if(pass==0)Check(paid.Redial() && paid.Tickets==9 && !paid.CanRedial &&
                    !desk.Select(n=>n.Name).Intersect(paid.Offers.Select(n=>n.Name)).Any(),"three new notes per paid redraw");
            }
        }
        Check(expected.Count==0,"missing "+string.Join(", ",expected));
    }

    static void Shop()
    {
        var r=Enumerable.Range(1,24).Select(i=>Finish(Run.Restore(new Run(i).Capture() with
            {Perks=(int)(P.Regular|P.Undertaker)}))).First(r=>!r.Pick.Alive);
        r=Run.Restore(r.Capture() with {Tickets=0,Gold=400,Inventory=new[]{0,0,0}});
        Check(r.FreeCard && r.FreeItem && r.CardPrice(r.Sale[0])==0 && r.ItemCost(0)==0,"two separate free purchases");
        Check(r.BuyItem(0) && r.Gold==400 && !r.FreeItem && r.FreeCard,"free item");
        r=Reload(r);
        int discounted=r.ItemCost(1);
        var plain=Run.Restore(r.Capture() with {Perks=(int)P.Undertaker});
        Check(discounted>0 && discounted==(plain.ItemCost(1)*7+9)/10 && r.BuyItem(1) && r.Gold==400-discounted,"discount after first");
        Check(r.BuyTrait(0) && !r.FreeCard && !r.BuyTrait(1) && r.Tickets==0,"one free card");
        r=Reload(r);
        Check(!r.FreeCard && !r.FreeItem,"free purchases persist");
        r.Advance();
        Check(r.FreeItem && !r.FreeCard,"free item resets");
        var bet=Run.Restore(new Run(114).Capture() with {Perks=(int)P.AllInPermit,Gold=10003});
        bet.SetStake(bet.Gold);
        Check(bet.Stake==10003 && Reload(bet).Stake==10003 && bet.ScaledGold(30)==15005,"whole balance including odd gold");
    }

    static void Delivery()
    {
        foreach(int result in new[]{0,-2,-1,1})
        {
            var r=Run.Restore(new Run(347).Capture() with {Oaths=(int)Run.Oath.Delivery,Inventory=new[]{1,1,1}});
            r.Bet(r.Match.Fighters[0]);r.Start();
            var odds=r.OddsQuarters(r.Pick);
            r.BeginDelivery(Enumerable.Range(0,Run.Items.Length).First(Run.Hostile));
            r.Match.Apply(r.Pick.Kind,1,false,2);
            Check(r.DeliveryItem<0 && r.DeliveryResult==0,"teammate and hostile items ignored");
            if(result!=0)
            {
                r.BeginDelivery(2);
                r=Reload(r);
                r.BeginDelivery(0);
                r.Match.Give(r.Match.Fighters[1],0);
                Check(r.DeliveryItem==2 && r.DeliveryResult==0,"first throw still in flight");
                if(result==-2)r.MissDelivery(2);
                else r.Match.Give(result==1?r.Pick:r.Match.Fighters[1],2);
            }
            int adjusted=result switch {1=>odds*2,0=>odds,_=>odds/2};
            Check(r.DeliveryResult==result && r.OddsQuarters(r.Pick)==adjusted,"delivery quote "+result);
            r.Step(120);
            r=Reload(r);
            Check(r.DeliveryResult==result && r.OddsQuarters(r.Pick)==adjusted,"settled quote "+result);
            r.OpenShop();r.Advance();
            Check(r.DeliveryResult==0 && r.DeliveryItem==-1,"new throw next match");
        }
    }
    public static void RunAll()
    {
        Catalogue();
        Shop();
        Delivery();
        Console.WriteLine("Renewal OK | all 34 white notes offered, signed and restored, daily purchases, all-in, first delivery, theft, miss and no throw");
    }
}

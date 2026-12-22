using System.Text.Json;
using F=Run.Forgery;

static class VaultChecks
{
    static void Check(bool value,string name)
    {
        if(!value)throw new Exception("vault "+name);
    }
    static Run Restore(Run r)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));
    static Run Start(F paper=F.None,int card=-1,Fighter.Mould mask=null)
    {
        var r=new Run(347).BeginSeries(8);
        r.TakeHeirlooms(card,mask,paper,true);
        return Restore(r);
    }
    static void Day(Run r)
    {
        while(r.Phase==Phase.Betting)
        {
            r.Bet(r.Match.Fighters.OrderBy(f=>f.Power).First(f=>r.BetBlock(f)==null));
            r.Start();r.Step(120);r.OpenShop();
        }
    }
    static Run Trigger(F paper,int id,string action)
    {
        var r=Start(paper);
        r=Run.Restore(r.Capture() with {Cards=new[]{id},CardLevels=new[]{1},Brands=null});
        r.Bet(r.Match.Fighters.MinBy(f=>f.Power));
        r.Start();
        r.Pick.Hits=3;
        r.Match.OnEvent(r.Pick,r.Match.Fighters.First(f=>f!=r.Pick),action,0);
        return r;
    }
    public static void Test()
    {
        var r=Start(F.Noble,Run.Cautious);
        Check(r.Due==119 && r.NextDue==1100 && r.Tickets==7,"noble");
        Day(r);
        Check(r.Sale.Contains(Run.Cautious) && r.Sale.Distinct().Count()==3,"wallet display");
        int price=r.CardPrice(Run.Cautious),tickets=r.Tickets;
        Check(r.BuyTrait(Array.IndexOf(r.Sale,Run.Cautious)) && r.LevelOf(Run.Cautious)==1 &&
            r.Tickets==tickets-price,"wallet purchase");
        r=Restore(r);
        Check(r.Fallen.Count>0,"backed casualties");
        foreach(var cast in r.Fallen)
        {
            var face=cast.Face;
            var next=Start(F.None,-1,face);
            var f=next.Match.Fighters.Single(x=>x.Kind==face.Kind);
            Check(f.CastFace()==face && f.Hp==f.MaxHp && f.EquippedPassive==face.Ability &&
                f.Survived==0 && next.Pick==null,"recall loadout");
            next.Bet(f);next.Start();next.Step(1);
            var copy=Restore(next);
            next.Step(120);copy.Step(120);
            Check(next.Gold==copy.Gold && next.Match.Fighters.Select(x=>x.Hp).SequenceEqual(copy.Match.Fighters.Select(x=>x.Hp)),
                "mask replay");
        }
        Check(Trigger(F.Blood,3,"처치").RawPot==30,"blood income");
        var blood=Start(F.Blood);
        foreach(var f in blood.Match.Fighters)Check(blood.OddsQuarters(f)==(blood.BaseOdds(f)*8+5)/10,"blood odds");
        var dodge=Trigger(F.Coward,1,"회피");
        Check(Trigger(F.Coward,0,"정타").RawPot==1 && Trigger(F.Coward,4,"패링").RawPot==22 &&
            dodge.RawPot==0,"counter contract");
        dodge.Match.OnEvent(dodge.Pick,dodge.Match.Fighters.First(f=>f!=dodge.Pick),"회피",0);
        Check(dodge.RawPot==45,"counter contract applies x2.5 only to a paid pair");
        var mad=Trigger(F.Mad,3,"처치");
        Check(mad.RawPot==20 && mad.BetBlock(mad.Match.Fighters.MaxBy(f=>f.Power))!=null,"underdog");
        var roster=Start(F.Mad);
        Check(roster.PickBand==(4,8) && !roster.TiedBand,"mad betting range");
        foreach(var f in roster.Match.Fighters)
        {
            int rank=roster.Match.PowerRank(f);
            Check((roster.BetBlock(f)==null)==(rank>=4) && roster.MadBonus(f)==(rank>=5),"mad rank and bonus");
        }
        var cut=Trigger(F.Condemned,3,"처치");
        cut.Step(120);
        Check(cut.Training[3]==1 && cut.StampsFor(3)==2 && cut.Fingers==3,"first training");
        var state=cut.Capture();
        var old=Run.Restore(state with {Heirlooms=state.Heirlooms with {ExtraStampDue=null}});
        Check(old.Training[3]==1 && old.StampsFor(3)==1,"old training save");
        cut=Restore(cut);
        cut.OpenShop();
        Check(cut.Phase==Phase.Betting && cut.StampsFor(3)==2,"saved alternating stamps");
        cut=Run.Restore(cut.Capture() with {Cards=new[]{3,0},CardLevels=new[]{1,1},Brands=null});
        cut.Bet(cut.Match.Fighters.MaxBy(f=>f.Power));
        cut.Start();
        var other=cut.Match.Fighters.First(f=>f!=cut.Pick);
        foreach(string action in new[]{"처치","처치","정타"})cut.Match.OnEvent(cut.Pick,other,action,0);
        cut.Step(120);
        Check(cut.LevelOf(3)==2 && cut.Training[3]==0 && cut.StampsFor(3)==1 &&
            cut.LevelOf(0)==1 && cut.Training[0]==1 && cut.StampsFor(0)==2,"per-card training cadence");
        var smug=Start(F.Smuggler);
        Check(smug.ItemKindsHeld==1 && smug.OpeningChoice && smug.ItemCost(0)==(3*Run.ItemPrice[0]+1)/2,"parcel");
        Day(smug);Check(smug.ItemKindsHeld==1,"no extra supply between bouts");
        smug.Advance();Check(Restore(smug).ItemKindsHeld==2,"next parcel");
        r=Run.Restore(r.Capture() with {Gold=1000000});
        while(r.Round<4)
        {
            Check(r.Repay() && r.Renew(r.BonusNeedsExchange?-2:-1),"renew");
        }
        int edict=r.PendingRoyal;
        Check(Authority(r,edict),"royal veto");
        r=Restore(r);Check(!r.CanVeto && !r.Veto(),"veto saved");
        r.Advance();Check(r.Match.Royal!=edict && r.Match.Royal!=0,"edict applied");
        Day(r);Check(r.Repay() && r.Renew(r.BonusNeedsExchange?-2:-1) && r.CanVeto,"veto restored at renewal");
        Console.WriteLine("Vault OK | shelf, recall, replay, six contracts, veto, renewal");
    }
    static bool Authority(Run r,int previous)=>previous!=0 && r.CanVeto && r.Veto() && previous!=r.PendingRoyal;
}

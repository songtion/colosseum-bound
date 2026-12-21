using System.Text.Json;

static class BuildChecks
{
    static void Check(bool ok,string label)
    {
        if(!ok)throw new Exception("Card builds: "+label);
    }
    static Run Fixture(int seed,int[] cards,int kind=3,int[] levels=null)
    {
        var state=new Run(seed).BeginSeries(8).Capture();
        var r=Run.Restore(state with {Cards=cards,CardLevels=levels??cards.Select(_=>1).ToArray(),Brands=null});
        r.Bet(r.Match.Fighters.Single(x=>x.Kind==kind));
        r.Start();
        return r;
    }
    static Run Resume(Run r)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));
    static void Act(Run r,string key)
    {
        var rival=r.Match.Fighters.First(g=>g!=r.Pick);
        if(key=="피격")r.Match.OnEvent(rival,r.Pick,"정타",1);
        else r.Match.OnEvent(r.Pick,rival,key,0);
    }
    public static void Verify()
    {
        Check(Run.SeriesCards.Distinct().Count()==70 && Run.SeriesCards.GroupBy(Run.Family)
            .OrderBy(g=>g.Key).Select(g=>g.Count()).SequenceEqual(new[]{12,12,12,9,8,7,10}),"path sizes");
        var r=Fixture(347,new[]{1,74,0,82,8});
        Check(r.LinkedNames(82)=="잔상 → 마력검 → 공명","preview route");
        r.Pick.Hits=2;
        Act(r,"회피");
        Check(r.RawPot==14 && r.ChainFactor==6 && r.Pot==84 && r.FiredMask==31 &&
            r.LastRoute=="회피 → 정타 → 스킬" && r.Pick.Hits==2 && r.Pick.Casts==0,"mixed chain");
        Act(r,"회피");
        Check(r.ChainLength==5 && r.RawPot==21 && r.Pot==126,"unique slots");
        r=Fixture(5,new[]{74,82,8});
        for(int j=0;j<3;j++)Act(r,"회피");
        Check(r.RawPot==8 && r.ChainLength==3 && r.Pick.Hits==0,"virtual milestones");
        r=Fixture(5,new[]{1,4,83,84});
        Act(r,"회피");
        Check(r.ChainLength==4 && r.RawPot==24 && r.Pick.Parries==0,"conversion cycle stops");
        r=Fixture(5,new[]{4,70,72,73});
        int hp=r.Pick.Hp;
        Act(r,"패링");
        Check(r.RawPot==11+2+r.Pick.Strength/10 && r.Pick.Hp==hp && r.ChainLength==4,"parry into pain");
        r=Fixture(5,new[]{8,79,77},levels:new[]{1,20,50});
        Act(r,"스킬");
        Check(r.RawPot==8 && r.ChainLength==2,"no recursive or stacked copies");
        r=Fixture(5,new[]{8,79},levels:new[]{1,20});
        Act(r,"스킬");
        Check(r.RawPot==8 && r.ChainLength==2,"spell copy");
        r=Fixture(5,new[]{70,71,75,78,86});
        for(int i=0;i<5;i++){Act(r,"피격");Act(r,"스킬");}
        r.Step(1/60f);
        Check(r.Pick.CardStrength==2 && r.Pick.CardAgility==1 && r.Pick.CardIntellect==10,"three stats");
        var saved=Resume(r);
        Check(saved.Pick.MaxHp==r.Pick.MaxHp && saved.Pick.Speed==r.Pick.Speed && saved.Pick.Crit==r.Pick.Crit,"replay growth");
        saved.Step(120);saved.OpenShop();
        Check(saved.Match.Fighters.All(f=>f.CardStrength+f.CardAgility+f.CardIntellect==0),"reset");
        int[][] decks={new[]{70,71,72,73,4},new[]{1,74,75,76,77},new[]{78,79,80,81,8},
            new[]{82,83,84,85,86},new[]{87,88,89,90,8},new[]{1,74,0,82,8}};
        var seen=new HashSet<int>();
        int five=0,paid=0;
        foreach(var deck in decks)
        {
            int full=0,win=0;
            for(int seed=1;seed<=60;seed++)
            {
                r=Fixture(seed,deck,seed%8);
                void Collect(Run.Payment p)
                {
                    for(int i=0;i<deck.Length;i++)if((p.Mask&1<<i)!=0)seen.Add(deck[i]);
                }
                r.OnPayment=Collect;
                r.Step(8.5f);
                saved=Resume(r);
                r.Step(120);saved.Step(120);
                if(r.ChainLength==5){five++;full++;}
                if(r.Pick.Alive)win++;
                if(r.RawPot>0)paid++;
                Check(r.Pot==saved.Pot && r.RawPot==saved.RawPot && r.Gold==saved.Gold && r.ChainLength==saved.ChainLength &&
                    r.Training.SequenceEqual(saved.Training) && r.Match.Fighters.Select(f=>f.Hp).SequenceEqual(saved.Match.Fighters.Select(f=>f.Hp)),
                    $"replay deck {deck[0]} seed {seed}");
            }
            Console.WriteLine($"Deck {deck[0]} | five links {full}/60, survived {win}/60");
        }
        Check(Enumerable.Range(70,21).All(seen.Contains),"unseen "+string.Join(",",Enumerable.Range(70,21).Except(seen)));
        int suggested=0,offered=0;
        var shelf=new HashSet<int>();
        for(int seed=1;seed<=250;seed++)
        {
            r=Fixture(seed,new[]{74,8});
            while(true)
            {
                r.Step(120);r.OpenShop();
                if(r.Phase==Phase.Shop)break;
                r.Bet(r.Match.Fighters[0]);r.Start();
            }
            Check(r.Sale.All(Run.SeriesCards.Contains) && r.Sale.Distinct().Count()==3 && r.StarterOffer(0) && r.StarterOffer(1)
                && Run.Family(r.Sale[0])!=Run.Family(r.Sale[1]),"opening shelf");
            r=Run.Restore(r.Capture() with {Gold=10000});
            for(int i=0;i<4;i++)
            {
                Check(r.Shuffle() && r.Sale.All(Run.SeriesCards.Contains) && r.Sale.Distinct().Count()==3,"reroll");
                shelf.UnionWith(r.Sale);
                if(r.SuggestedCard>=0)
                {
                    Check(r.PartnerOf(r.SuggestedCard)>=0 && r.Sale[0]==r.SuggestedCard,"suggestion");
                    suggested++;
                }
                offered++;
            }
        }
        Check(suggested>400 && suggested<600 && shelf.Count==70,"shop distribution");
        Console.WriteLine($"Builds OK | 21 new cards, 360 replays, paid {paid}, five links {five}, suggested {suggested}/{offered}");
    }
}

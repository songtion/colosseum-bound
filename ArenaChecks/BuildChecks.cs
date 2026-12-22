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
    static void Milestones()
    {
        Run r;
        Fighter Rival(int n=0)=>r.Match.Fighters.Where(g=>g!=r.Pick).ElementAt(n);
        void Hit(){r.Pick.Hits++;Act(r,"정타");}
        r=Fixture(347,new[]{0,74});
        for(int j=0;j<11;j++)Hit();
        Act(r,"회피");int before=r.RawPot;
        Act(r,"회피");
        Check(r.RawPot-before==21 && r.Pick.Hits==11,"two converted hits advance once without damage");
        r=Fixture(347,new[]{70,71});
        r.Pick.Hp=r.Pick.MaxHp/3;
        for(int i=0;i<5;i++)Act(r,"피격");
        Check(r.RawPot==61,"low health and steel");
        before=r.RawPot;
        for(int i=0;i<4;i++)Act(r,"피격");
        Check(r.RawPot-before==56,"steel shortens next target");
        r=Fixture(347,new[]{4,15});
        r.Match.OnEvent(r.Pick,Rival(1),"패링",0);Act(r,"패링");
        r=Resume(r);
        Check(r.BuildMarks(Rival())==1 && r.BuildMarks(Rival(1))==1,"two saved parry marks");
        before=r.RawPot;Hit();
        Check(r.RawPot-before==16+10 && r.BuildMarks(Rival(1))==0,"counter collects two marks");
        before=r.RawPot;Hit();Check(r.RawPot==before,"consumed counter");
        r=Fixture(347,new[]{1,14});
        Act(r,"회피");Hit();Act(r,"피격");
        Check(r.DodgeRun==1,"acrobat preserves one streak");
        r=Resume(r);before=r.RawPot;Act(r,"회피");Act(r,"회피");
        Check(r.RawPot-before==12+6 && r.DodgeRun==3,"dodge payout resumes");
        Act(r,"피격");Check(r.DodgeRun==0,"guard spent");
        r=Fixture(347,new[]{8,82});
        for(int j=0;j<9;j++)Hit();
        before=r.RawPot;Act(r,"스킬");
        Check(r.RawPot-before==14,"spellblade bank, virtual casts excluded");
        before=r.RawPot;Act(r,"스킬");Act(r,"스킬");
        Check(r.RawPot-before==24,"third real cast paid once");
        r=Fixture(347,new[]{11,42});
        Act(r,"상태이상");Act(r,"상태이상");r=Resume(r);
        Check(r.BuildMarks(Rival())==2,"one saved grail mark");
        before=r.RawPot;
        r.Match.OnEvent(Rival(1),Rival(),"처치",1);
        r.Match.OnEvent(Rival(1),Rival(),"처치",1);
        var next=r.Match.Fighters.Single(g=>r.BuildMarks(g)==2);
        r.Match.OnEvent(r.Pick,next,"처치",1);
        Check(r.RawPot-before==34 && r.Match.Fighters.All(g=>r.BuildMarks(g)==0),"mark once per target, spread once");
        r=Fixture(347,new[]{10});
        Rival().Pos=Battle.ArenaBounds*new System.Numerics.Vector2(.74f,0);
        Hit();Check(r.RawPot==0,"inner strike");
        Rival().Pos=Battle.ArenaBounds*new System.Numerics.Vector2(.76f,0);
        Hit();Check(r.RawPot==11,"outer strike");
        r=Fixture(347,new[]{10,39});
        r.Match.OnEvent(Rival(1),Rival(),"낙사",1);
        Check(r.RawPot==37,"one spectator fall, both wages");
        before=r.RawPot;Act(r,"낙사");
        Check(r.RawPot-before==180,"bank spectator fall");
        before=r.RawPot;Act(r,"낙사");
        Check(r.RawPot-before==160,"bank consumed");
        r=Fixture(347,new[]{10});
        Rival().Pos=Battle.ArenaBounds*new System.Numerics.Vector2(.99f,0);
        r.Pick.Pos=Rival().Pos-new System.Numerics.Vector2(.1f,0);
        r.Match.Give(Rival(),20);
        Check(Rival().Fallen && r.RawPot==80,"hook gives base plus one share, no direct jackpot");
        r=Fixture(347,new[]{46});
        r.Pick.Hp=r.Pick.MaxHp*7/10;Act(r,"피격");
        Check(r.RawPot==20,"first warning");
        r=Resume(r);
        r.Pick.Hp=r.Pick.MaxHp/2;Act(r,"피격");
        Check(r.RawPot==20,"warning stays spent after reload");
        r.Pick.Hp=r.Pick.MaxHp*4/10;Act(r,"피격");
        Check(r.RawPot==50,"second warning");
        r.Pick.Hp=r.Pick.MaxHp;Act(r,"피격");
        r.Pick.Hp=r.Pick.MaxHp/4;Act(r,"피격");
        Check(r.RawPot==50,"no repeat after healing");
        r=Fixture(347,new[]{46});
        r.Pick.Hp=r.Pick.MaxHp/4;r.Match.OnEvent(Rival(),r.Pick,"지속 피해",1);
        Check(r.RawPot==50 && r.Capture().Memo[63]==1,"two thresholds in one payment");
        foreach(int id in new[]{10,46}){
            var wallet=new Run(347).BeginSeries(8);
            wallet.TakeHeirlooms(id,null,Run.Forgery.None,false);
            while(wallet.Phase==Phase.Betting){
                wallet.Bet(wallet.Match.Fighters[0]);wallet.Start();wallet.Step(120);wallet.OpenShop();
            }
            Check(wallet.CardPrice(id)==2 && wallet.BuyTrait(Array.IndexOf(wallet.Sale,id)) &&
                wallet.Tickets==0 && wallet.CardPrice(id)==2+Run.Traits[id].Rarity,"opening purchase, full price duplicate");
        }
        r=Fixture(347,new[]{46,12});
        Act(r,"패시브");r.Pick.Hp=r.Pick.MaxHp/6;
        r.Match.OnEvent(Rival(),r.Pick,"지속 피해",1);
        r.Pick.Hp=r.Pick.MaxHp;
        Check(r.Capture().Wagers[r.Pick.Kind].Build.Saved,"20% recovery after passive and poison");
        int checks=0;
        for(int seed=1;seed<=32;seed++)
        {
            r=Fixture(seed,new[]{46});r.Match.Brink[r.Pick.Kind]=true;
            int additional=0;
            r.OnEvent=(a,b,key,value)=>{
                if(b==r.Pick && value>0 && key is ("정타" or "지속 피해" or "돌발" or "유품 타격"))
                    additional=Math.Max(additional,b.Hp*10<=4*b.MaxHp?50:b.Hp*10<=7*b.MaxHp?20:0);
            };
            r.Step(120);
            if(r.Pick.Alive){Check(r.RawPot==160+additional,"narrow finish payout");checks++;}
        }
        Check(checks>0,"survivor required");
        var start=new Run(347).BeginSeries(8).Capture();
        r=Run.Restore(start with {Cards=new[]{1},CardLevels=new[]{1},Brands=null});
        r.SetStake(5);r.Bet(r.Match.Fighters[0]);r.Start();
        Act(r,"회피");
        Check(r.RawPot==0 && r.FiredMask==0,"first dodge must not pay or link");
        r=Resume(r);Act(r,"회피");
        Check(r.RawPot==9 && r.ChainLength==1 && r.Capture().Memo[63]==1,"second real dodge after save");
        Act(r,"회피");Act(r,"회피");r=Resume(r);Act(r,"회피");Act(r,"회피");
        Check(r.RawPot==38 && r.ChainLength==1 && r.Capture().Memo[63]==3,"fractional carry and single credit per action");
        r.Step(120);r.OpenShop();r.Bet(r.Match.Fighters[0]);r.Start();
        Check(r.DodgeRun==0,"fresh bout");
        Act(r,"회피");Act(r,"피격");Act(r,"회피");
        Check(r.RawPot==10 && r.DodgeRun==1,"hit breaks streak but not pair progress");
        Console.WriteLine("Milestones OK | eight cards, partners, marks, gift push, fractions, reset");
    }
    public static void Verify()
    {
        Milestones();
        foreach(int id in new[]{24,63,65,73,81})
            Check(Run.SeriesBonus(id,100,20)==.25,"series multiplier cap "+id);
        Check(Run.SeriesBonus(44,20,3)==.20 && Run.SeriesBonus(40,2,1)==1.3,"culture and plunge rates");
        var hits=Fixture(347,new[]{0});
        for(int n=1;n<=36;n++){hits.Pick.Hits=n;Act(hits,"정타");}
        Check(hits.RawPot==12*2+20+35+50,"three successive hit rewards");
        var caster=Fixture(347,new[]{8});
        for(int n=1;n<=9;n++)Act(caster,"스킬");
        Check(caster.RawPot==9*4+16+29+42,"three successive cast rewards");
        Check(Run.SeriesCards.Distinct().Count()==70 && Run.SeriesCards.GroupBy(Run.Family)
            .OrderBy(g=>g.Key).Select(g=>g.Count()).SequenceEqual(new[]{12,12,12,9,8,7,10}),"path sizes");
        var r=Fixture(347,new[]{1,74,0,82,8});
        Check(r.LinkedNames(82)=="잔상 → 마력검 → 공명","preview route");
        r.Pick.Hits=2;
        Act(r,"회피");
        Check(r.RawPot==8 && r.ChainFactor==4 && r.Pot==32 && r.FiredMask==30 &&
            r.LastRoute=="회피 → 정타 → 스킬" && r.Pick.Hits==2 && r.Pick.Casts==0,"mixed chain");
        Act(r,"회피");
        Check(r.ChainLength==5 && r.RawPot==27 && r.Pot==162,"unique slots");
        r=Fixture(5,new[]{74,82,8});
        for(int j=0;j<3;j++)Act(r,"회피");
        Check(r.RawPot==8 && r.ChainLength==3 && r.Pick.Hits==0,"virtual milestones");
        r=Fixture(5,new[]{1,4,83,84});
        Act(r,"회피");
        Check(r.ChainLength==4 && r.RawPot==17 && r.Pick.Parries==0,$"conversion cycle stops {r.RawPot} / {r.ChainLength}");
        r=Fixture(5,new[]{4,70,72,73});
        int hp=r.Pick.Hp;
        Act(r,"패링");
        Check(r.RawPot==10+(int)Math.Round(2*(1+Math.Min(.25,.1*(r.Pick.Strength/10)))) && r.Pick.Hp==hp && r.ChainLength==4,"parry into pain");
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

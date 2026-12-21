using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using System.Threading.Tasks;

// A paired policy experiment. All decisions use the public roster, shop, and
// the live state, never future ticks. Seed streams for aim and shopping are separate.
static partial class StrategyStudy
{
    enum Policy { Shelf, Build, Sponsor, Both }
    record Kit(int Card,Fighter.Mould Face,int Alternate);
    sealed class Row
    {
        public int Paid,Bouts,Wins,Linked,Long,LiveLinks,ComboChances,Throws,Contacts,LostGifts,Shuffles;
        public int[] Ranks=new int[8],WonAt=new int[8],LinksAt=new int[8],PlayedAt=new int[8];
        public Kit Prize;
        public string Deck;
        public long Direct,All;
        public bool Owned,Used;
        public int MatchesWithCore,CoreLevel,HeadMatches;
    }
    static int Base(int id)=>plan==null?Legacy(id):PlanScore(id);
    static int Legacy(int id)=>id switch {
        Run.HeadPrice=>36, 63=>34, Run.Pain=>21, Run.Cautious=>16,
        1 or 4 or 8 or 3 or 23 or 25 or 71 or 75 or 78=>15,
        0 or 2 or 11 or 12 or 29 or 6 or 72 or 74 or 76 or 82 or 83 or 84 or 85 or 86 or 87 or 88 or 89 or 90=>12,
        66 or 68 or 73 or 77 or 79 or 81 or 65=>11,
        7 or 31 or 46 or 61 or 62=>2,_=>6};
    static double Card(Run r,int id)
    {
        double v=Base(id);
        if(v<0)return v;
        if(r.Cards.Contains(id))return v*.85+6;
        if(r.BuildPartner(id)>=0)v+=10;
        if(r.LinkedNames(id)!=null)v+=4;
        if(r.Cards.Any(c=>Run.Family(c)==Run.Family(id)))v+=2;
        if(id==63 && r.Cards.Count==0)v=1;
        if(id==73 && !r.Cards.Contains(70) && !r.Cards.Contains(71))v=2;
        if(id==81 && !r.Cards.Contains(8) && !r.Cards.Contains(78))v=2;
        return v;
    }
    static int Weak(Run r)=>Enumerable.Range(0,r.Cards.Count).MinBy(i=>Base(r.Cards[i])+4*r.CardLevels[i]);
    static void ShopCards(Run r,bool build,Row row)
    {
        if(!build){
            for(int s=0;s<3;s++)if(r.Sale[s]>=0 && !r.NeedsExchange(s))r.BuyTrait(s);
            return;
        }
        for(int pass=0;pass<11;pass++)
        {
            int pos=Enumerable.Range(0,r.Sale.Length)
                .Where(i=>r.Sale[i]>=0 && r.CardPrice(r.Sale[i])<=r.Tickets)
                .OrderByDescending(i=>Card(r,r.Sale[i])).FirstOrDefault(-1);
            if(pos>=0)
            {
                double v=Card(r,r.Sale[pos]);
                if(!r.NeedsExchange(pos)){
                    if((v>=9 || r.Cards.Count==0) && r.BuyTrait(pos))continue;
                }else{
                    int w=Weak(r);
                    if(v>Base(r.Cards[w])+4*r.CardLevels[w]+6 && r.BuyTrait(pos)){
                        if(!r.Replace(w))throw new Exception("replacement");continue;
                    }
                }
            }
            if(r.Tickets<2 || r.Reroll>10 || r.Gold-r.ShuffleCost<Math.Min(r.Due,2*r.DefaultStake) ||
                r.Gold>=r.Due && r.Gold-r.ShuffleCost<r.Due || !r.Shuffle())break;
            row.Shuffles++;
        }
        if(r.Has(Run.Perk.LeftHand) && r.Cards.Count>1)
        {
            int best=Enumerable.Range(0,r.Cards.Count).MaxBy(i=>Base(r.Cards[i])*r.CardLevels[i]);
            if(best!=0)r.SwapCards(0,best);
        }
    }
    // Compare public attributes only. The prior is from the rank study.
    static readonly double[,] Prior={
        {.725,.627,.561,.509,.469,.422,.368,.319},
        {.642,.507,.422,.373,.324,.325,.282,.207},
        {.539,.359,.269,.269,.237,.207,.164,.121},
        {.387,.236,.159,.115,.098,.083,.062,.036}};
    static double Rate(Run r,Fighter f,bool build)
    {
        int rank=r.Match.PowerRank(f);
        double p=Prior[4-r.QuoteGoal,rank-1];
        double pay=r.OddsQuarters(f)/4.0;
        double fit=0;
        if(build)foreach(int c in r.Cards)
        {
            var quality=c switch{
                1 or 74 or 84=>f.Dodge*6,
                4 or 72 or 83 or 89=>f.Parry*6,
                2 or 76 or 85=>f.Crit*7,
                70 or 71 or 73 or 87=>f.Strength/24.0,
                8 or 78 or 79 or 86 or 88 or 90=>6.5/Math.Max(1,f.Cooldown),
                11 or 16 or 17 or 80=>f.Imbued?1.6:.3,
                3 or 67 or 33=>f.Attack*f.Speed/20.0,
                0 or 23 or 25 or 75 or 82=>f.Speed,
                6=>r.BaseOdds(f)>=16?1.6:.1,
                66=>r.OddsQuarters(f)>=Run.BigPrice?1.5:.5,
                _=>1.0};
            fit+=Math.Clamp(quality-.9,-.65,.75)*Math.Min(2,r.CardLevels[r.Cards.IndexOf(c)]);
        }
        if(plan!=null && r.Cards.Contains(plan.Id))fit+=Specialist(f,plan.Id);
        double payWeight=r.Gold>=r.Due+r.Stake?0.12:r.Cards.Count>=2?.74:.88;
        double score=p*Math.Pow(pay,payWeight)*(1+.22*Math.Clamp(fit,-2,4));
        if(r.Gold-r.Stake+pay*r.Stake>=r.Due && r.Gold<r.Due)score+=p*.47;
        if(rank==8 && r.Cards.Count>=3)score*=1.17;
        return score;
    }
    static int ItemScore(Run r,int id)=>plan!=null && r.Cards.Contains(plan.Id) && plan.Items.Contains(id)?45:id switch {
        1=>35, 9=>r.Cards.Contains(4)||r.Cards.Contains(70)?34:27, 7=>26,
        0=>23, 5=>24, 18 or 2 or 6=>21,8=>r.Cards.Contains(1)||r.Cards.Contains(74)?31:18,
        3 or 4=>r.Cards.Contains(11)?27:15,20 or 25=>17,13 or 14 or 16 or 19=>13, _=>1};
    static void ShopItems(Run r,bool smart,Random rand)
    {
        if(!smart)
        {
            if(r.Gold>r.Due/2+40)r.BuyItem(r.ItemStock[rand.Next(3)]);
            return;
        }
        int reserve=r.Gold>=r.Due?r.Due:Math.Min(r.DefaultStake,Math.Max(5,r.Gold/2));
        if(r.Remaining==0 && r.Gold<r.Due)return;
        foreach(int id in r.ItemStock.OrderByDescending(i=>ItemScore(r,i)))
            if(ItemScore(r,id)>=13 && r.Gold-r.ItemCost(id)>=reserve)
                r.BuyItem(id);
    }

    // Approximate the view-dependent part of Throwing.cs. Resolve movement,
    // competing pickups, splash hits and the combat effects in arena coordinates.
    sealed class Flight
    {
        public Vector2 Aim,Slide;
        public int Id,Target,Land,Rest;
        public bool Tick(Run r,int tick,Row row)
        {
            if(tick<Land)return false;
            int mode=Run.ItemMode[Id];
            float u=Rest<=Land?1:Math.Min(1,(tick-Land)/(float)(Rest-Land));
            var at=Aim+Slide*(u*(2-u));
            if((at/Battle.ArenaBounds).LengthSquared()>r.Match.FloorScale*r.Match.FloorScale)return true;
            if(mode!=0 && tick<Rest)return false;
            float distance=mode==0?1.36f:Run.ItemRadius[Id];
            Fighter nearest=null; bool hit=false;
            foreach(var f in r.Match.Fighters)
            {
                if(!r.Match.CanReceive(f,Id))continue;
                float d=Vector2.Distance(f.Pos,at);
                if(d>=distance)continue;
                if(mode==2){r.Match.Give(f,Id);hit|=f.Kind==Target;}
                else {nearest=f;distance=d;}
            }
            if(nearest!=null)
            {
                hit=nearest.Kind==Target;r.Match.Give(nearest,Id);
                if(mode==0 && !hit)row.LostGifts++;
            }
            if(hit)row.Contacts++;
            return nearest!=null || mode>=2 || tick>=Rest+(mode==1?720:360);
        }
    }
    static Flight Lob(Run r,int tick,int id,Fighter to,Random aim,bool smart,Row row,double noise)
    {
        var start=new Vector2(0,8.17f);
        float charge=Math.Clamp((Vector2.Distance(start,to.Pos)-3)/26,0,1);
        float up=Run.Hostile(id)?2.2f+charge*6:1.6f+charge;
        float time=(up+MathF.Sqrt(up*up+62*1.6f))/31;
        var (roll,settle)=id switch{
            0=>(.7f,.55f),6=>(1.1f,.6f),7=>(2f,1.1f),8=>(2.4f,1.3f),9=>(.5f,.4f),
            10=>(.3f,.25f),13=>(2f,1f),14=>(.9f,.6f),16=>(.2f,.2f),18=>(1.5f,.95f),
            19=>(.25f,.45f),21=>(1.9f,1.2f),22 or 24=>(.9f,.55f),23=>(.08f,.12f),
            25=>(.7f,.55f),26=>(.18f,.25f),_=>(0f,0f)};
        var direction=Vector2.Normalize(to.Pos-start);
        float err=(float)noise*(.55f+(.24f*r.Drinks)+(r.Fingers>0&&!r.Numb?.28f:0));
        float Miss()=>err*(aim.NextSingle()+aim.NextSingle()+aim.NextSingle()-1.5f)*2;
        var dest=to.Pos+new Vector2(Miss(),Miss());
        if(smart)dest+=to.Velocity*Math.Min(.35f,time)-direction*(Run.Hostile(id)?roll:0);
        int land=tick+(int)Math.Ceiling(60*time);
        row.Throws++;r.BeginDelivery(id);r.Inventory[id]--;
        return new(){Aim=dest,Slide=direction*roll*(.6f+.8f*aim.NextSingle()),Land=land,Rest=land+(int)(settle*60),Id=id,Target=to.Kind};
    }
    static void Fight(Run r,bool smart,Random aim,Row row,double noise)
    {
        var shots=new List<Flight>();
        var p=r.Pick;
        int next=smart?45:240;
        for(int t=1;r.Phase==Phase.Fight;t++)
        {
            if(t>18000)throw new Exception("battle timeout");
            r.Step(1f/60);
            if(r.Match.Done)break;
            for(int j=shots.Count-1;j>=0;j--)if(shots[j].Tick(r,t,row))shots.RemoveAt(j);
            if(!r.CanThrow || t<next || !p.Alive)continue;
            if(!smart)
            {
                next=t+240;
                for(int k=0;k<r.Inventory.Length;k++)
                {
                    int id=(t/240+k)%r.Inventory.Length;
                    if(r.Inventory[id]<=0)continue;
                    var f=Run.Hostile(id)?r.Match.Fighters.FirstOrDefault(x=>x.Alive && x!=p):p;
                    if(f!=null)shots.Add(Lob(r,t,id,f,aim,false,row,noise));
                    break;
                }
                continue;
            }
            next=t+10;
            if(r.ItemKindsHeld==0){next=int.MaxValue;continue;}
            var foes=r.Match.Fighters.Where(x=>x.Alive && x!=p).ToArray();
            var threat=foes.OrderByDescending(x=>(x.Target==p?10:0)+x.Attack*x.Speed*.1f-Vector2.Distance(p.Pos,x.Pos)).FirstOrDefault();
            if(threat==null)continue;
            foreach(int id in Enumerable.Range(0,r.Inventory.Length).Where(i=>r.Inventory[i]>0)
                .OrderByDescending(i=>i==0&&p.Hp<.62*p.MaxHp?100:ItemScore(r,i)))
            {
                if(id==0 && p.Hp>.65*p.MaxHp)continue;
                if(plan!=null && r.Cards.Contains(plan.Id)){
                    if(id==8 && plan.Id==1 && r.DodgeRun<2 && p.Hp>.45*p.MaxHp && t<540)continue;
                    if(id==0 && plan.Id==70 && p.Hp>.39*p.MaxHp)continue;
                    if(id==0 && plan.Id==46 && p.Hp>.26*p.MaxHp)continue;
                }
                if(id==8 && t<180 && !foes.Any(g=>g.Target==p && Vector2.Distance(g.Pos,p.Pos)<3))continue;
                var f=Run.Hostile(id)?threat:p;
                if(id==20 || id==25)
                {
                    f=foes.Where(g=>id==20 || Vector2.Distance(g.Pos,p.Pos)>4)
                          .MaxBy(g=>(g.Pos/Battle.ArenaBounds).LengthSquared());
                    if(f==null || (f.Pos/Battle.ArenaBounds).Length()<.56f && t<600)continue;
                }
                if(Run.ItemMode[id]==2 && Vector2.Distance(p.Pos,f.Pos)<Run.ItemRadius[id]+.45f)continue;
                if(!r.Match.CanReceive(f,id))continue;
                shots.Add(Lob(r,t,id,f,aim,true,row,noise));next=t+72;break;
            }
        }
    }
    static Row Play(int seed,int target,Policy policy,Kit kit,double noise,Run.Forgery paper=Run.Forgery.None)
    {
        bool build=policy is Policy.Build or Policy.Both,smart=policy is Policy.Sponsor or Policy.Both;
        var r=new Run(seed*7919).BeginSeries(target);
        if(kit!=null)r.TakeHeirlooms(kit.Card,target>=7?kit.Face:null,paper,false);
        var row=new Row();
        long core=0,all=0;
        if(plan!=null)r.CardPart+=(id,n)=>{if(id==plan.Id)core+=n;all+=n;};
        var dice=new Random(seed);var aim=new Random(seed*157+11);
        for(int guard=0;r.Phase is not (Phase.Won or Phase.Lost);guard++)
        {
            if(guard>220)throw new Exception($"loop {seed} {r.Phase}");
            if(r.Phase==Phase.Betting)
            {
                for(int g=r.Pocket.Count-1;g>=0;g--)r.UseGood(g,r.Cards.Count>0?0:-1,r.Cards.Count>1?1:-1);
                r.ResolveBottle();
                var f=r.Match.Fighters.Where(f=>r.BetBlock(f)==null).MaxBy(f=>Rate(r,f,build));
                r.Bet(f);
                if(r.Insured && !r.CanStartStake)r.SetStake((int)((long)r.Gold*4/5));
                if(r.OpeningChoice)r.ChooseOpeningGift(smart && r.Match.PowerRank(f)>=5?25:8);
                row.Ranks[r.Match.PowerRank(f)-1]++;
                r.Start();if(r.Phase!=Phase.Fight)throw new Exception($"start {seed}");
                row.Bouts++;row.PlayedAt[r.Round]++;
                if(r.Cards.Count>=2)row.ComboChances++;
                core=all=0;
                if(plan!=null){
                    if(r.Cards.Contains(plan.Id)){row.Owned=true;row.MatchesWithCore++;row.CoreLevel=Math.Max(row.CoreLevel,r.LevelOf(plan.Id));}
                    if(r.Cards.Contains(Run.HeadPrice))row.HeadMatches++;
                }
                Fight(r,smart,aim,row,noise);
                if(f.Alive){row.Direct+=core;row.All+=all;if(core>0)row.Used=true;}
                if(f.Alive){row.Wins++;row.WonAt[r.Round]++;}
                if(r.ChainLength>=2){row.Linked++;row.LinksAt[r.Round]++;if(f.Alive)row.LiveLinks++;}
                if(r.ChainLength>=4)row.Long++;
                r.OpenShop();
            }
            else if(r.Phase==Phase.Shop)
            {
                // Hold the wallet offer until the lender pays today's renewal tickets.
                bool reserve=plan is {Id:>=0} && r.CalendarDay==1 && r.Gold>=r.Due &&
                    r.CardPrice(plan.Id)>r.Tickets && r.Sale.Contains(plan.Id);
                if(!reserve)ShopCards(r,build,row);
                ShopItems(r,smart,new Random(seed*41+r.Match.Day));
                if(r.Gold>r.Due/2+60 && r.Gold-r.Due>40)r.BuyGood(new Random(seed*113+r.Match.Day).Next(2));
                if(r.Gold>=r.Due || r.Remaining==0)r.Repay();
                if(r.Phase==Phase.Won)break;
                if(r.CanRenew)
                {
                    for(int n=0;r.OffersOpen && n<5;n++)
                    {
                        var offers=r.Offers;
                        int index=dice.Next(offers.Length);
                        if(build)index=Enumerable.Range(0,offers.Length).MaxBy(i=>offers[i].Kind switch {
                            4=>50,0=>Base(r.Cards[offers[i].Arg])+13,1=>25,8=>22,7=>15,6=>10,_=>2});
                        if(!r.TakeOffer(index))throw new Exception("note");
                    }
                    int ex=-1;
                    if(r.BonusCopies>0 && r.BonusNeedsExchange)
                    {
                        int w=Weak(r);ex=build && Card(r,r.BonusTrait)>Base(r.Cards[w])+4*r.CardLevels[w]?w:-2;
                    }
                    if(!r.Renew(ex))throw new Exception("renew");
                    if(plan!=null)ShopCards(r,build,row);
                }
                r.Advance();
            }
            else throw new Exception("phase");
        }
        row.Paid=r.Phase==Phase.Won?target:r.Round;
        if(row.Paid==target && r.Cards.Count>0)
            row.Prize=new(r.Cards.MaxBy(Base),r.Fallen.MaxBy(x=>x.Power)?.Face,r.Cards.Where(id=>id!=Run.HeadPrice).OrderByDescending(Base).FirstOrDefault(-1));
        row.Deck=string.Join("/",r.Cards);
        return row;
    }
    public static void Compare(int count,string[] args)
    {
        string dir=args.FirstOrDefault(s=>s.StartsWith("--out="))?[6..]??"ArenaPreview/Strategy";
        Directory.CreateDirectory(dir);
        var opts=new ParallelOptions{MaxDegreeOfParallelism=Math.Min(8,Math.Max(1,Environment.ProcessorCount-2))};
        Kit[] kits=null;
        int offset=int.Parse(args.FirstOrDefault(s=>s.StartsWith("--offset="))?[9..]??"0");
        bool ladder=args.Contains("--ladder");
        double noise=args.Contains("--wide")?1.8:1;
        foreach(int target in ladder?new[]{5,6,7,8}:new[]{8})
        foreach(Policy policy in Enum.GetValues<Policy>())
        {
            if((ladder || noise!=1) && policy!=Policy.Both)continue;
            var results=new Row[count];
            Parallel.For(0,count,opts,i=>results[i]=Play(offset+1+i+(ladder?(target-4)*100000:0),target,policy,
                kits==null?null:kits[i%kits.Length],noise));
            int[] paid=Enumerable.Range(1,target).Select(k=>results.Count(r=>r.Paid>=k)).ToArray();
            var file=Path.Combine(dir,$"{target}-{policy}.csv");
            File.WriteAllLines(file,new[]{"seed,cleared,bouts,wins,opportunities,links,paidLinks,fourPlus,throws,onTarget,intercepted,refreshes,deck,choices,byPact,winsByPact,linksByPact"}.Concat(
                results.Select((r,i)=>string.Join(",",offset+1+i+(ladder?(target-4)*100000:0),r.Paid,r.Bouts,r.Wins,r.ComboChances,r.Linked,r.LiveLinks,r.Long,r.Throws,r.Contacts,r.LostGifts,r.Shuffles,r.Deck,string.Join("/",r.Ranks),string.Join("/",r.PlayedAt),string.Join("/",r.WonAt),string.Join("/",r.LinksAt)))));
            Console.WriteLine($"{target} {policy} / {count} | paid {string.Join(" ",paid)} | matches {results.Sum(r=>r.Bouts)} hits {results.Sum(r=>r.Wins)} chains {results.Sum(r=>r.Linked)}/{results.Sum(r=>r.ComboChances)} long {results.Sum(r=>r.Long)} paidLinks {results.Sum(r=>r.LiveLinks)} aim {results.Sum(r=>r.Contacts)}/{results.Sum(r=>r.Throws)}");
            if(ladder && target==8 && args.Contains("--isolate"))
            {
                foreach(var variant in new[]{"other","mask","wallet","empty"})
                {
                    var rows=new string[count];
                    Parallel.For(0,count,opts,i=>{
                        var kit=kits[i%kits.Length];
                        var alt=variant switch{
                            "other"=>kit with {Card=kit.Alternate},
                            "mask"=>kit with {Card=-1},
                            "wallet"=>kit with {Face=null},
                            _=>null
                        };
                        var trial=Play(offset+i+400001,8,policy,alt,noise);
                        rows[i]=$"{i+400001+offset},{kit.Card},{alt?.Card??-1},{results[i].Paid},{trial.Paid},{trial.Deck}";
                    });
                    File.WriteAllLines(Path.Combine(dir,"compare-"+variant+".csv"),new[]{"seed,original,alternate,paidWithBoth,paidInTrial,deck"}.Concat(rows));
                    int won=rows.Count(x=>x.Split(',')[4]=="8");
                    Console.WriteLine($"{variant} / {count} cleared {won}");
                }
            }
            if(ladder && target<8)
            {
                kits=results.Where(r=>r.Prize!=null).Select(r=>r.Prize).ToArray();
                if(kits.Length==0)throw new Exception("no winners for next goal");
            }
        }
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

// Plays whole runs with a simple policy and checks the save round trip.
static class Sim
{
    static void Main(string[] args)
    {
        int runs=args.Length>0?int.Parse(args[0]):200;
        if(args.Contains("--builds")){ StrategyStudy.Builds(runs,args);return; }
        if(args.Contains("--strategy")) { StrategyStudy.Compare(runs,args);return; }
        if(args.Contains("--rank-study")) { RankStudy.Measure(runs,args);return; }
        if(args.Contains("--vault")) { VaultStudy.Compare(runs,args);return; }
        if(Environment.GetEnvironmentVariable("STAKE_TABLE")=="1")
        {
            foreach(int round in new[]{0})foreach(int gold in new[]{5,20,22,40,100,300,30,3})
            {
                var r=Run.Restore(new Run(1).Capture() with {Gold=gold,Round=round,Due=Run.Debts[round],Stake=Math.Min(gold,5)});
                r.Bet(r.Match.Fighters[0]); r.SetStake(99999); int hi=r.Stake;
                int clicks=0; r.SetStake(0); while(r.Stake<hi && clicks<200){r.RaiseStake(r.StakeStepNow);clicks++;}
                Console.WriteLine($"debt {Run.Debts[round]} gold {gold}: {r.StakeFloor}~{r.StakeLimit}G reached {r.Stake} by + ({clicks} clicks), rush {r.RushGold}G/+{r.RushCost}G");
            }
            return;
        }
        // DEBTS replaces the leading prices without a rebuild.
        bool series=args.Contains("--series");
        int[] prices=series?Run.SeriesDebts:Run.Debts;
        if(Environment.GetEnvironmentVariable("DEBTS") is {Length:>0} d)
        { var v=d.Split(',').Select(int.Parse).ToArray(); for(int i=0;i<v.Length && i<prices.Length;i++) prices[i]=v[i]; }
        var option=args.FirstOrDefault(a=>a.StartsWith("--target="));
        int target=series && option!=null?int.Parse(option.Split('=')[1]):prices.Length;
        Console.WriteLine($"series {series} | target {target} | debt {string.Join("/",prices.Take(target))}");
        if(float.TryParse(Environment.GetEnvironmentVariable("LONG_BOOST"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float boost)) Battle.LongBoost=boost;
        string policy=Environment.GetEnvironmentVariable("PICK")??"fav";
        int[] cuts={8,12,16,24,40,9999}; var seen=new long[6]; var lived=new long[6]; var paid=new double[6];
        var byGoal=Enumerable.Range(0,4).Select(_=>new List<double>()).ToArray();
        var byRank=Enumerable.Range(0,8).Select(_=>new List<double>()).ToArray();
        var cleared=new int[target+1];
        var fired=new int[Run.Traits.Length];
        var owned=new int[Run.Traits.Length];
        var activeGames=new int[Run.Traits.Length];
        var equippedGames=new int[Run.Traits.Length];
        int roundedWins=0;
        var keys=new Dictionary<string,long>();
        var hazards=new Dictionary<string,int>();
        long potSum=0, incomeSum=0, endGold=0, matches=0, survived=0, goalSum=0; int roundTrips=0, dooms=0, maxPay=0;
        var rarity=new int[3];
        for(int seed=1;seed<=runs;seed++)
        {
            var run=new Run(seed*7919);
            if(series)run.BeginSeries(target);
            var rng=new Random(seed);
            run.OnPayment=p=>{
                keys[p.Key]=keys.GetValueOrDefault(p.Key)+p.Gold;
                maxPay=Math.Max(maxPay,p.Gold);
                for(int i=0;i<run.Cards.Count;i++) if((p.Mask&1<<i)!=0) fired[run.Cards[i]]++;
            };
            run.OnHazard=(h,strike)=>{ if(strike) hazards[h.Name.Split(' ').Last()]=hazards.GetValueOrDefault(h.Name.Split(' ').Last())+1; };
            run.OnDoom=()=>dooms++;
            int guard=0;
            while(run.Phase is not (Phase.Won or Phase.Lost) && guard++<400)
            {
                if(run.Phase==Phase.Betting)
                {
                    // Use pocket goods when possible.
                    for(int g=run.Pocket.Count-1;g>=0;g--) run.UseGood(g,run.Cards.Count>0?0:-1,run.Cards.Count>1?1:-1);
                    var order=run.Match.Fighters.OrderByDescending(f=>f.Power).ToList();
                    if(int.TryParse(policy,out int rankPolicy) && rankPolicy is >=1 and <=8)
                        order=order.Skip(rankPolicy-1).Concat(order.Take(rankPolicy-1)).ToList();
                    else if(policy=="dog") order.Reverse();
                    else if(policy=="mid") order=order.Skip(3).Concat(order.Take(3)).ToList();
                    else if(policy=="need")
                    {
                        // The shortest price that still clears the debt today, else the longest.
                        var cheap=run.Match.Fighters.OrderBy(f=>run.BaseOdds(f)).ToList();
                        var enough=cheap.Where(f=>run.Gold-run.StakeLimit+(long)run.StakeLimit*run.BaseOdds(f)/4>=run.Due).ToList();
                        order=run.Remaining==0 && enough.Count>0?enough.Concat(cheap).ToList():order;
                    }
                    Fighter pick=null;
                    foreach(var f in order){ if(run.BetBlock(f)==null){pick=f;break;} }
                    run.Bet(pick);
                    if(!args.Contains("--default-stake"))run.SetStake(seed%3==0?run.StakeLimit:Math.Max(Run.MinStake,run.StakeLimit/2));
                    // Leave room for the insurance premium just as a player must.
                    if(!run.CanStartStake && run.Insured)run.SetStake((int)((long)run.Gold*4/5));
                    run.Start();
                    if(run.Phase!=Phase.Fight) throw new Exception($"did not start, seed {seed}, day {run.Match.Day}, gold {run.Gold}, stake {run.Stake}, insurance {run.InsuranceFee}");
                    matches++; goalSum+=run.Match.Goal;
                }
                else if(run.Phase==Phase.Fight)
                {
                    int t=0;
                    // ALL_ITEMS=1: every match starts with one of each sponsor item.
                    if(Environment.GetEnvironmentVariable("ALL_ITEMS")=="1")
                        for(int i=0;i<run.Inventory.Length;i++) run.Inventory[i]=Math.Max(run.Inventory[i],1);
                    while(run.Phase==Phase.Fight && t++<60*400)
                    {
                        run.Step(1/60f);
                        if(t%240==0)
                        {
                            for(int k=0;k<run.Inventory.Length;k++){int i=(k+t/240)%run.Inventory.Length; if(run.Inventory[i]>0)
                            {
                                var live=run.Match.Fighters.Where(f=>f.Alive).ToList();
                                var recipient=Run.Hostile(i)?live.FirstOrDefault(f=>f!=run.Pick):run.Pick;
                                if(recipient is {Alive:true} && !run.Match.Done){ run.Inventory[i]--; run.Match.Give(recipient,i); }
                                break;
                            }}
                        }
                        if(t==500 && seed%5==0)
                        {
                            var json=JsonSerializer.Serialize(run.Capture());
                            var back=Run.Restore(JsonSerializer.Deserialize<Run.State>(json));
                            var again=JsonSerializer.Serialize(back.Capture());
                            if(json!=again) throw new Exception("save round trip differs, seed "+seed);
                            roundTrips++;
                        }
                    }
                    if(run.Phase==Phase.Fight) throw new Exception("match did not end, seed "+seed);
                    foreach(var f in run.Match.Fighters){ byRank[run.Match.PowerRank(f)-1].Add(run.BaseOdds(f)/4.0); if(run.Match.PowerRank(f)==8) byGoal[Math.Clamp(run.Match.Goal,1,4)-1].Add(run.BaseOdds(f)/4.0); }
                    foreach(var f in run.Match.Fighters)
                    {
                        int q=run.BaseOdds(f), b=Array.FindIndex(cuts,c=>q<c);
                        seen[b]++; if(f.Alive){lived[b]++;paid[b]+=q/4.0;}
                    }
                    if(run.RoundedSurvival)roundedWins++;
                    for(int i=0;i<run.Cards.Count;i++)
                    {
                        equippedGames[run.Cards[i]]++;
                        if((run.TrainingMask & 1<<i)!=0)activeGames[run.Cards[i]]++;
                    }
                    if(run.Pick.Alive){ survived++; potSum+=run.SettledPot; incomeSum+=run.Actions+run.Survival; }
                }
                else if(run.Phase==Phase.Result) run.OpenShop();
                else if(run.Phase==Phase.Shop)
                {
                    for(int s=0;s<3;s++) if(run.Sale[s]>=0)
                    {
                        rarity[Run.Traits[run.Sale[s]].Rarity]++;
                        if(run.Cards.Count<Run.MaxCards || run.Cards.Contains(run.Sale[s])) { if(run.BuyTrait(s)) owned[run.Cards[^1]]++; }
                    }
                    var stock=run.ItemStock;
                    if(run.Gold>run.Due/2+40) run.BuyItem(stock[rng.Next(3)]);
                    if(run.Gold>run.Due/2+60) run.BuyGood(rng.Next(2));
                    if(run.Gold>=run.Due || run.Remaining==0) run.Repay();
                    if(run.Phase==Phase.Won) break;
                    if(run.CanRenew)
                    {
                        int safety=0;
                        while(run.OffersOpen && safety++<5) run.TakeOffer(rng.Next(run.Offers.Length));
                        if(!run.Renew(run.Remaining>=2 && run.BonusNeedsExchange?-2:-1)) throw new Exception("renew failed");
                        cleared[run.Round]++;
                        var json=JsonSerializer.Serialize(run.Capture());
                        Run.Restore(JsonSerializer.Deserialize<Run.State>(json));
                    }
                    run.Advance();
                }
            }
            if(run.Phase is not (Phase.Won or Phase.Lost))throw new Exception("simulation stalled");
            if(run.Phase==Phase.Won) cleared[^1]++;
            endGold+=run.Gold;
        }
        var reached=Enumerable.Range(1,target-1).Select(i=>$"pact{i+1} {cleared[i]}");
        Console.WriteLine($"runs {runs}  reached {string.Join(" ",reached)} won {cleared[^1]}");
        Console.WriteLine($"rounded wins {roundedWins} | "+string.Join(", ",Enumerable.Range(Run.HighRoller,4)
            .Select(id=>$"{Run.Traits[id].Name} {activeGames[id]}/{equippedGames[id]}")));
        Console.WriteLine($"matches {matches} survived {survived} avg goal {goalSum/(double)matches:0.00} avg card income when alive {potSum/(double)Math.Max(1,survived):0} avg match income when alive {incomeSum/(double)Math.Max(1,survived):0} avg gold at end {endGold/(double)runs:0} max single payment {maxPay} dooms {dooms} round trips {roundTrips}");
        for(int k=0;k<8;k++){var l=byRank[k].OrderBy(x=>x).ToList(); if(l.Count>0) Console.WriteLine($"rank {k+1}: median x{l[l.Count/2]:0.0}, low quarter x{l[l.Count/4]:0.0}, high quarter x{l[l.Count*3/4]:0.0}");}
        for(int k=0;k<4;k++){var l=byGoal[k].OrderBy(x=>x).ToList(); if(l.Count>0) Console.WriteLine($"rank 8 with {k+1} survivors: median x{l[l.Count/2]:0.0} ({l.Count} days)");}
        for(int b=0;b<6;b++) if(seen[b]>0) Console.WriteLine($"odds under x{cuts[b]/4.0:0.#}: {seen[b]} fighters, survive {100.0*lived[b]/seen[b]:0}%, return per 1G {paid[b]/seen[b]:0.00}");
        Console.WriteLine("shelf rarity common/fine/rare: "+string.Join("/",rarity));
        Console.WriteLine("hazards: "+string.Join(", ",hazards.Select(k=>k.Key+" "+k.Value)));
        Console.WriteLine("payments: "+string.Join(", ",keys.OrderByDescending(k=>k.Value).Select(k=>k.Key+" "+k.Value)));
        Console.WriteLine("never fired though owned: "+string.Join(", ",Enumerable.Range(0,fired.Length).Where(i=>fired[i]==0 && owned[i]>0).Select(i=>Run.Traits[i].Name+"("+owned[i]+")")));
        Console.WriteLine("never owned: "+string.Join(", ",Enumerable.Range(0,fired.Length).Where(i=>owned[i]==0).Select(i=>Run.Traits[i].Name)));
    }
}

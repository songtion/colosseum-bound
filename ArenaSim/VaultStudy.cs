using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using F=Run.Forgery;

// Play a complete attempt for each policy, pairing arena, shop and inherited items by seed.
// Never read or modify a player's profile. A separate set of winners supplies the vaults.
static class VaultStudy
{
    record Load(int From,int Card,Fighter.Mould Face,int[] Deck);
    record Test(string Name,int Unlock=8,F Paper=F.None,bool Underdog=false,bool NoThrows=false,bool Fit=false,bool OldDelivery=false);
    record Sample(int Seed,int Cleared,int Matches,int Survived,int Fifth,int Vetoes,int Bought,
        int Returns,int Items,int Peak,int Wallet,int Donor,Load Prize);
    static Sample Play(int seed,Test test,Load kit=null,int donor=0)
    {
        int target=donor>0?donor:8;
        var r=new Run(seed*7919).BeginSeries(target);
        if(test.Fit)
        {
            int card=kit.Deck.FirstOrDefault(c=>test.Paper==F.Blood?c==3:c==1||c==4,-1);
            if(card>=0)kit=kit with {Card=card};
        }
        if(test.Unlock>0)
            r.TakeHeirlooms(test.Unlock>=5?kit.Card:-1,test.Unlock>=6?kit.Face:null,test.Paper,test.Unlock>=8);
        var rng=new Random(seed);
        int bouts=0,hits=0,fifth=0,veto=0,used=0,recalled=0,items=0,guard=0;
        while(r.Phase is not (Phase.Won or Phase.Lost))
        {
            if(++guard>500)throw new Exception($"stalled {test.Name} {seed}");
            if(r.Phase==Phase.Betting)
            {
                for(int g=r.Pocket.Count-1;g>=0;g--)r.UseGood(g,r.Cards.Count>0?0:-1,r.Cards.Count>1?1:-1);
                var eligible=r.Match.Fighters.OrderByDescending(f=>f.Power).Where(f=>r.BetBlock(f)==null).ToArray();
                var pick=(test.Underdog?eligible.FirstOrDefault(f=>r.Match.PowerRank(f)>=5):null)??eligible.First();
                r.Bet(pick);
                if(r.Match.Day==1 && r.Match.Recalled?.Kind==pick.Kind)recalled++;
                if(r.Match.PowerRank(pick)>=5)fifth++;
                r.Start();
                if(r.Phase!=Phase.Fight)throw new Exception($"start {test.Name} {seed}");
                bouts++;
                for(int t=1;r.Phase==Phase.Fight;t++)
                {
                    if(t>24000)throw new Exception("battle timeout");
                    r.Step(1/60f);
                    if(t%240!=0 || r.Match.Done || !r.CanThrow && !test.OldDelivery || test.NoThrows)continue;
                    // As in the economy sim, assume direct delivery. No animation or player aim.
                    for(int k=0;k<r.Inventory.Length;k++)
                    {
                        int id=(k+t/240)%r.Inventory.Length;
                        if(r.Inventory[id]==0)continue;
                        var to=Run.Hostile(id)?r.Match.Fighters.FirstOrDefault(f=>f.Alive && f!=pick):pick;
                        if(test.OldDelivery?to is {Alive:true}:r.Match.CanReceive(to,id)){r.Inventory[id]--;r.Match.Give(to,id);items++;}
                        break;
                    }
                }
                if(pick.Alive)hits++;
                r.OpenShop();
            }
            else if(r.Phase==Phase.Shop)
            {
                // Give an inherited card first refusal at its normal price, then use shelf order.
                if(r.CalendarDay==1 && r.Wallet>=0)
                {
                    int at=Array.IndexOf(r.Sale,r.Wallet);
                    if(at<0)throw new Exception("wallet missing");
                    if(r.BuyTrait(at))used++;
                }
                for(int slot=0;slot<3;slot++)
                    if(r.Sale[slot]>=0 && !r.NeedsExchange(slot))r.BuyTrait(slot);
                var stock=r.ItemStock;
                if(r.Gold>r.Due/2+40)r.BuyItem(stock[rng.Next(3)]);
                if(r.Gold>r.Due/2+60)r.BuyGood(rng.Next(2));
                if(r.Gold>=r.Due || r.Remaining==0)r.Repay();
                if(r.Phase==Phase.Won)break;
                if(r.CanRenew)
                {
                    int safety=0;
                    while(r.OffersOpen && safety++<5)r.TakeOffer(rng.Next(r.Offers.Length));
                    if(!r.Renew(r.Remaining>=2 && r.BonusNeedsExchange?-2:-1))throw new Exception("renew");
                }
                if(r.CanVeto && r.PendingRoyal is 1 or 2 && r.Veto())veto++;
                r.Advance();
            }
            else throw new Exception("unexpected phase");
        }
        int clear=r.Phase==Phase.Won?target:r.Round;
        Load prize=null;
        if(donor>0 && clear==target && r.Cards.Count>0 && r.Fallen.Count>0)
        {
            int card=r.Cards.OrderByDescending(r.LevelOf).First();
            var face=r.Fallen.OrderByDescending(f=>f.Gold).ThenByDescending(f=>f.Kills).First().Face;
            prize=new(seed,card,face,r.Cards.OrderByDescending(r.LevelOf).ToArray());
        }
        return new(seed,clear,bouts,hits,fifth,veto,used,recalled,items,r.CardLevels.DefaultIfEmpty().Max(),r.Wallet,kit?.From??0,prize);
    }
    public static void Compare(int count,string[] args)
    {
        if(count is <1 or >10000)throw new ArgumentOutOfRangeException(nameof(count));
        bool first=args.Contains("--first-eight");
        int unlocked=first?7:8;
        string dir=args.FirstOrDefault(x=>x.StartsWith("--out="))?[6..]??(first?"ArenaPreview/VaultFirst":"ArenaPreview/VaultStudy");
        Directory.CreateDirectory(dir);
        var opts=new ParallelOptions{MaxDegreeOfParallelism=Math.Clamp(Environment.ProcessorCount-2,1,9)};
        var trials=new List<Test>{new("Bare",0),new("Wallet",5),new("Masks",6),new("Standard")};
        foreach(F paper in Enum.GetValues<F>().Skip(1))trials.Add(new(paper.ToString(),8,paper));
        trials.Add(new("Mad5",8,F.Mad,true));
        trials.Add(new("StandardNoThrows",NoThrows:true));
        trials.Add(new("CondemnedNoThrows",8,F.Condemned,NoThrows:true));
        if(first)
        {
            trials.RemoveAll(t=>t.Name is "Wallet" or "Masks" || t.NoThrows);
            trials=trials.Select(t=>t with {Unlock=Math.Min(t.Unlock,unlocked)}).ToList();
        }
        trials.Add(new("BloodFit",unlocked,F.Blood,Fit:true));
        trials.Add(new("CowardFit",unlocked,F.Coward,Fit:true));
        trials.Add(new("PriorSim",0,OldDelivery:true));
        var donors=new Sample[Math.Max(count,100)];
        Parallel.For(0,donors.Length,opts,i=>donors[i]=Play(10001+i,trials[0],donor:unlocked));
        var kits=donors.Where(x=>x.Prize!=null).Select(x=>x.Prize).ToArray();
        if(kits.Length==0)throw new Exception("no valid prior wins");
        Console.WriteLine($"unlocked {unlocked} donors {kits.Length}/{donors.Length}, debt {string.Join("/",Run.SeriesDebts)}, trials {count}");
        File.WriteAllLines(Path.Combine(dir,"donors.csv"),new[]{"seed,cardId,card,mask,role,tier"}.Concat(
            kits.Select(x=>$"{x.From},{x.Card},{Run.Traits[x.Card].Name},{x.Face.Name},{x.Face.Kind},{x.Face.Tier}")));
        var data=new Dictionary<string,Sample[]>();
        using var raw=new StreamWriter(Path.Combine(dir,"runs.csv"));
        raw.WriteLine("group,seed,cleared,matches,survivals,rank5plus,vetoes,walletBought,maskBacked,items,maxLevel,wallet,donor");
        foreach(var test in trials)
        {
            var rows=new Sample[count];
            Parallel.For(0,count,opts,i=>rows[i]=Play(i+1,test,kits[i%kits.Length]));
            data[test.Name]=rows;
            foreach(var x in rows)raw.WriteLine($"{test.Name},{x.Seed},{x.Cleared},{x.Matches},{x.Survived},{x.Fifth},{x.Vetoes},{x.Bought},{x.Returns},{x.Items},{x.Peak},{x.Wallet},{x.Donor}");
            raw.Flush();
            var levels=Enumerable.Range(1,8).Select(k=>rows.Count(x=>x.Cleared>=k));
            Console.WriteLine($"{test.Name} {string.Join("/",levels)} | matches {rows.Sum(x=>x.Matches)} hits {rows.Sum(x=>x.Survived)} rank5+ {rows.Sum(x=>x.Fifth)} veto {rows.Sum(x=>x.Vetoes)} bought {rows.Sum(x=>x.Bought)} mask {rows.Sum(x=>x.Returns)} items {rows.Sum(x=>x.Items)} avgPeak {rows.Average(x=>x.Peak):F1}");
        }
        foreach(var t in trials.Skip(1))
        {
            var baseline=data[t.Name switch {"Wallet"=>"Bare","Masks"=>"Wallet","Standard"=>first?"Bare":"Masks","BloodFit"=>"Blood","CowardFit"=>"Coward","PriorSim"=>"Bare","CondemnedNoThrows"=>"StandardNoThrows",_=>"Standard"}];
            int gain=0,loss=0;
            for(int i=0;i<count;i++)
            {
                bool w=data[t.Name][i].Cleared==8,b=baseline[i].Cleared==8;
                if(w&&!b)gain++;if(!w&&b)loss++;
            }
            Console.WriteLine($"{t.Name} gain {gain} loss {loss}");
        }
    }
}

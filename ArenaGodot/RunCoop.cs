using System;
using System.Collections.Generic;
using System.Linq;

// Online co-op: everyone shares one seeded fight, and gold can change hands in the cellar.
public sealed partial class Run
{
    public static Run ForCoop(int seed,int fightSeed,int target=FirstTarget)
        =>ForClassicCoop(seed,fightSeed).BeginSeries(target);

    internal static Run ForClassicCoop(int seed,int fightSeed)
    {
        var run=new Run(seed,new Battle(fightSeed));
        run.SharedCalendar=true;
        run.Gold=run.Loan;
        run.Stake=OpeningStake;
        run.needsBallot=true;
        return run;
    }
    public void LeaveBallot()
    {
        needsBallot=false;
        if(!SharedCalendar)return;
        SharedCalendar=false;
        if(Phase==Phase.Shop)OfferSides();
    }

    // Send only eligibility, never private inventories or contract contents.
    public int RoyalOptions
    {
        get
        {
            if(Sworn(Oath.BeastNight))return 1<<3;
            int allowed=RoomCalendar.All;
            if(Match.GoalOn(Match.Day+1)-(Sworn(Oath.Bloodbath)?1:0)<=1)allowed&=~(1<<1);
            if(Sworn(Oath.Delivery) || Inventory.Skip(RelicStart).Any(x=>x>0))allowed&=~(1<<4);
            return allowed;
        }
    }
    public bool SyncRoyal(int commonRound,int rule)
    {
        if(!SharedCalendar || Phase!=Phase.Shop || commonRound<RoomCalendar.FirstRound ||
            commonRound>Round || commonRound<Side.BellRound || rule is <1 or >6)return false;
        // A second packet at the gate can refine an incompatible rule, but it
        // cannot ring twice or reinstate a decree from an already settled fight.
        if(commonRound==Side.BellRound && (PendingRoyal==0 || PendingRoyal==rule))return false;
        Side=Side with {NextRoyal=rule,BellRound=commonRound,Rings=Rings+(PendingRoyal==0?1:0)};
        if(Side.Accepted==null)OfferSides();
        return true;
    }
    public bool CoopSend(int gold)
    {
        if(Phase!=Phase.Shop || gold<=0 || gold>Gold) return false;
        Gold-=gold;
        return true;
    }
    // A refund comes back whatever the phase; a loan only lands in the cellar.
    public bool CoopReceive(int gold,bool refund=false)
    {
        if(gold<=0 || (!refund && Phase!=Phase.Shop)) return false;
        Gold=(int)Math.Min(int.MaxValue/2,(long)Gold+gold);
        return true;
    }
}

// Only the common number of renewals can unlock an edict. The arena day
// identifies its one fight and is never used to decide when to unlock it.
public sealed class RoomCalendar
{
    public const int FirstRound=4,All=(1<<7)-2;
    readonly int seed;
    int visit=-1,previous;
    public int Round { get; private set; }=FirstRound-1;
    public int Rule { get; private set; }
    public RoomCalendar(int seed)=>this.seed=seed;
    public bool Update(int day,int commonRound,int options)
    {
        if(day<visit || day<1)return false;
        if(day>visit){visit=day;previous=Rule;Rule=0;}
        if(commonRound<FirstRound || commonRound>=Run.SeriesDebts.Length || commonRound<Round)return false;
        if(Rule==0)
        {
            if(commonRound==Round)return false;
            // At most one decree per actual match even if the slowest seat
            // leaves and the room's minimum jumps by two renewals.
            Round++;
        }
        else if((options&(1<<Rule))!=0)return false;
        var choices=Enumerable.Range(1,6).Where(n=>n!=previous && (options&(1<<n))!=0).ToArray();
        Rule=choices.Length==0?3:choices[new Random(unchecked(seed*131+Round*0x297a2d39+997)).Next(choices.Length)];
        return true;
    }
}

// Host clock, one candidacy in reception order, one vote per active player.
// Volunteering explicitly includes the owner's yes. A pass only keeps one's own
// bottle and never votes against another player's proposal.
public sealed class BottleBallot
{
    public const long Duration=5000;
    public enum Decision { Waiting, Declined, Accepted, Skipped }
    public int Day { get; }
    public Run.Gate Rules { get; }
    public int Owner { get; private set; }
    public int Good { get; private set; }=-1;
    public int Price { get; private set; }
    public long Deadline { get; private set; }
    public int Count=>players.Count;
    public int Needed=>Count/2+1;
    readonly HashSet<int> players;
    readonly HashSet<int> passed=new();
    readonly Dictionary<int,bool> votes=new();
    bool cancelled;

    public BottleBallot(int day,IReadOnlyDictionary<int,Run.Gate> entries)
    {
        Day=day;
        players=entries.Keys.ToHashSet();
        Rules=entries.Values.Aggregate(Run.Gate.Merge);
    }
    public bool Offer(int peer,int id,int price,long now)
    {
        if(cancelled || Owner!=0 || !players.Contains(peer) || passed.Contains(peer))return false;
        if(id==-1)return passed.Add(peer);
        if(!Run.SharedBottle(id) || Rules.Block(id)!=null || price<0 ||
            price>Math.Ceiling(Run.Goods[id].Price*Run.PriceStep.Max()))return false;
        Owner=peer;Good=id;Price=price;
        Deadline=now+Duration;
        votes.Add(peer,true);
        return true;
    }
    public bool Vote(int peer,bool yes,long now)=>Owner!=0 && players.Contains(peer) &&
        Result(now)==Decision.Waiting && votes.TryAdd(peer,yes);
    public void Leave(int peer)
    {
        if(Owner==0){passed.Remove(peer);players.Remove(peer);return;}
        // Never turn a tie into approval by shrinking the electorate during a vote.
        if(peer==Owner)cancelled=true;
        else if(players.Contains(peer))votes[peer]=false;
    }
    public Decision Result(long now)
    {
        if(cancelled)return Decision.Declined;
        if(Owner==0)return passed.Count==Count?Decision.Skipped:Decision.Waiting;
        int yes=votes.Values.Count(v=>v);
        return yes>=Needed?Decision.Accepted:
            now>=Deadline || yes+Count-votes.Count<Needed?Decision.Declined:Decision.Waiting;
    }
}

// A proposal changes tomorrow's shared arena, never the other players' purses.
public readonly record struct SideOffer(int Freed,int Bribe,int Target,int Coerced)
{
    public int[] Pack()=>new[]{Freed,Bribe,Target,Coerced};
    public static bool Read(int[] values,out SideOffer offer)
    {
        offer=default;
        if(values is not {Length:4} || values.Any(x=>x is < -1 or >=8))return false;
        var a=new SideOffer(values[0],values[1],values[2],values[3]);
        if((a.Bribe<0 ? a.Target>=0 : a.Target<0 || a.Bribe==a.Target) ||
            new[]{a.Freed,a.Bribe,a.Coerced}.Count(x=>x>=0)!=1)return false;
        offer=a;return true;
    }
    public bool Allowed(Run run)=>run.CanShareDay(0,Freed,Bribe,Target,Coerced);
}

// The host first checks every actual contract. An unavailable deal must never go
// through merely because a different majority accepted it.
public sealed class SideBallot
{
    public readonly int Day,Token,Owner;
    public readonly SideOffer Offer;
    readonly HashSet<int> seats;
    readonly HashSet<int> checkedSeats=new();
    readonly Dictionary<int,bool> votes=new();
    public long Deadline {get;private set;}
    public bool Opened {get;private set;}
    public bool Cancelled {get;private set;}
    public SideBallot(int day,int token,int owner,SideOffer offer,int[] players,long now)
    {
        Day=day;Token=token;Owner=owner;Offer=offer;
        seats=players.ToHashSet();
        Deadline=now+BottleBallot.Duration;
    }
    public void Confirm(int peer,bool valid)
    {
        if(Opened || !seats.Contains(peer) || !checkedSeats.Add(peer))return;
        if(!valid)Cancelled=true;
    }
    public bool TryOpen(long now)
    {
        if(Cancelled || Opened || now>=Deadline || !checkedSeats.SetEquals(seats))return false;
        Opened=true;
        Deadline=now+BottleBallot.Duration;
        votes[Owner]=true;
        return true;
    }
    public void Leave(int peer)
    {
        if(!seats.Contains(peer))return;
        if(peer==Owner || !Opened)Cancelled=true;
        else votes[peer]=false;
    }
    public void Vote(int peer,bool yes,long now)
    {
        if(Opened && now<Deadline && seats.Contains(peer))votes.TryAdd(peer,yes);
    }
    public BottleBallot.Decision Result(long now)
    {
        if(Cancelled)return BottleBallot.Decision.Declined;
        int yes=votes.Values.Count(v=>v);
        if(yes>seats.Count/2)return BottleBallot.Decision.Accepted;
        return now>=Deadline || yes+seats.Count-votes.Count<=seats.Count/2
            ? BottleBallot.Decision.Declined:BottleBallot.Decision.Waiting;
    }
}

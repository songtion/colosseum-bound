using System;
using System.Collections.Generic;
using System.Linq;

// Online co-op: everyone shares one seeded fight, and gold can change hands in the cellar.
public sealed partial class Run
{
    public static Run ForCoop(int seed,int fightSeed)
    {
        var run=new Run(seed,new Battle(fightSeed));
        run.Gold=run.Loan;
        run.Stake=OpeningStake;
        run.needsBallot=true;
        return run;
    }
    public void LeaveBallot()=>needsBallot=false;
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

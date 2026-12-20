using System;

// Online co-op: everyone shares one seeded fight, and gold can change hands in the cellar.
public sealed partial class Run
{
    public static Run ForCoop(int seed,int fightSeed)
    {
        var run=new Run(seed,new Battle(fightSeed));
        run.Gold=run.Loan;
        run.Stake=OpeningStake;
        return run;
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

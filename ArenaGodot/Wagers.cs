using System;
using System.Linq;

public sealed partial class Run
{
    // Loaned only upon opening the gate. A first-day save can still change its choice.
    public int FirstGift { get; private set; }=8;
    public bool GiftOnLoan { get; private set; }
    public bool OpeningChoice => Match.Day==1 && Phase==Phase.Betting && (ItemKindsHeld==0 || Paper==Forgery.Smuggler && ItemKindsHeld==1);
    public bool ChooseOpeningGift(int id)
    {
        if(!OpeningChoice || id is not (8 or 25)) return false;
        FirstGift=id;
        return true;
    }

    public static int PremiumFor(int amount) => (int)(((long)amount+3)/4);
    public static int RefundFor(int amount) => PremiumFor(amount)+amount/4;
    public int InsuranceFee => Insured ? PremiumFor(Stake) : 0;
    public int InsuranceRefund => Insured ? RefundFor(Stake) : 0;
    public bool CanStartStake => Stake<=Gold-InsuranceFee && (!Insured || Stake>0);
    public long WinBalance => Pick==null ? 0 : WinAt(Stake);
    public long LossBalance => (long)Gold-Stake-InsuranceFee+InsuranceRefund;
    // Multiply the complete pot first. Round up once, including 1G at ×1.25.
    internal long SurvivalGold(long basis,int quarters)=>(basis*quarters+(Series?3:0))/4;
    public bool RoundedSurvival=>Series && Pick is {Alive:true} && payout?.Banked is int bank &&
        ((bank+(long)TotalStake)*OddsQuarters(Pick))%4!=0;
    long WinAt(int amount) => Gold-(long)amount-(Insured?PremiumFor(amount):0)+
        SurvivalGold((long)amount+KeepsakeGold,OddsQuarters(Pick))+BottleReward;

    public bool VariableDebt => Sworn(Oath.FirstBlood) && PactMatches==0 || Marked;
    static int RebondInterest(long due)=>(int)((due*15+99)/100);
    // The betting screen quotes the two actual settlement branches. A
    // third win earns the discount now, even during the final contract.
    long QuotedDebt(bool win)
    {
        long due=Due;
        if(Cards.Contains(Ledger)) due+=(due*3+99)/100;
        if(!win)
        {
            if(Leashed)due+=Stake;
            if(Doubled)due+=Stake/2;
            if(Sworn(Oath.LongShot))due+=(Principal+9)/10;
        }
        if(Sworn(Oath.Unbeaten) && PactDeaths==0 && PactMatches<Term)
        {
            if(!win)due+=DealShare(Principal,CostPct(Unbeaten));
            else if(PactMatches==Term-1)due=Math.Max(0,due-DealShare(Principal,WinPct(Unbeaten)));
        }
        if(Sworn(Oath.Rebond))due+=RebondInterest(due);
        return due;
    }
    public long OpeningDebt => QuotedDebt(true);
    public long LossDebt => QuotedDebt(false);

    // Quote the first accessible notch, including an off-grid all-in or table cap.
    // The policy rounds up and the payout rounds down. Test four residue classes
    // to preserve the exact result even for odd amounts and a very large purse.
    public int RepaymentNotch()
    {
        if(Pick==null || VariableDebt || Phase!=Phase.Betting || Due==0) return 0;
        int lo=StakeFloor, hi=StakeLimit, step=StakeStepNow;
        if(Insured) hi=Math.Min(hi,(int)((long)Gold*4/5));
        if(hi<lo) return 0;
        long need=OpeningDebt, slope=OddsQuarters(Pick)-4-(Insured?1:0);
        long best=long.MaxValue;
        for(long s=lo;s<=hi && s<lo+4L*step;s+=step)
        {
            long missing=need-WinAt((int)s);
            if(missing<=0) best=Math.Min(best,s);
            else if(slope>0)
            {
                long rise=slope*step;
                long next=s+4L*step*((missing+rise-1)/rise);
                if(next<=hi) best=Math.Min(best,next);
            }
        }
        if(hi==StakeLimit && WinAt(hi)>=need) best=Math.Min(best,hi);
        return best==long.MaxValue?0:(int)best;
    }
}

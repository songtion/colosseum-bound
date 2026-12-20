using System;
using System.IO;

public sealed partial class Run
{
    public const int HighRoller=66, HeadPrice=67, AllFunds=68, Cautious=69;

    // Only the locked wager and the actual receipt survive a reload.
    public sealed record PayoutState
    {
        public int Purse { get; init; }
        public int Minimum { get; init; }
        public int Raw { get; set; }
        public int Flat { get; set; }
        public int Factor { get; set; }=1;
        public int Links { get; set; }
        public int Starter { get; set; }
        public int TableBonus { get; set; }
    }
    PayoutState payout;
    public int RawPot => payout?.Raw??0;
    public int FlatPot => payout?.Flat??0;
    public int StarterPot => payout?.Starter??0;
    public int TableBonus => payout?.TableBonus??0;
    public int ChainFactor => payout?.Factor??1;
    public int SettledPot => (int)Math.Min(int.MaxValue,(long)RawPot*ChainFactor+FlatPot);
    public int MatchCombo(int length) => (length<2?1:ComboLevels[Math.Min(MaxLink,length)-2])+AllInBonus;

    // Freeze the purse before deducting either the stake or the insurance.
    // Money earned during a match can never switch an active trait off.
    int BeforeBet => payout?.Purse??Gold;
    public bool StakeActive(int id) => Stake>0 && id switch
    {
        HighRoller=>2L*Stake>=BeforeBet,
        HeadPrice=>true,
        AllFunds=>Stake==BeforeBet,
        Cautious=>Stake==(payout?.Minimum??StakeFloor),
        _=>false
    };
    public double StakeBoost(int id,int level) => id switch
    {
        HighRoller=>1.5+.25*(level-1),
        AllFunds=>2+(level-1),
        Cautious=>3+(level-1),
        _=>1
    };
    static int HeadUnit(int amount) => Math.Max(1,(int)(((long)amount+5)/10));
    public int HeadValue(int level) => (int)Math.Min(int.MaxValue,(long)HeadUnit(Stake)*LevelRate(level));
    int AllInBonus => LevelOf(AllFunds) is >0 and var lv && StakeActive(AllFunds)
        ? (int)StakeBoost(AllFunds,lv) : 0;
    void ResetPayout() => payout=null;
    void OpenPayout() => payout=new(){ Purse=Gold,Minimum=StakeFloor };

    PayoutState CapturePayout() => payout==null?null:payout with {};
    void RestorePayout(PayoutState saved)
    {
        if(Phase==Phase.Betting) return;
        if(saved==null)
        {
            // Existing saves have already credited some lines at old rates.
            // Preserve their exact coins and start repricing from the next hit.
            int links=Phase==Phase.Fight && Pick!=null ? Bits(wagers[Pick.Kind].Fired) : 0;
            int purse=(int)Math.Min(int.MaxValue,(long)Reserve+Stake+InsuranceFee);
            payout=new(){Purse=purse, Minimum=Math.Min(purse,Math.Max(MinStake,Down((long)purse*FloorOfPurse/100,StakeStep))),
                Flat=Math.Max(Forfeit,Math.Max(BankedPot,Pot)),Links=links,Factor=MatchCombo(links),
                Starter=Pick==null?0:wagers[Pick.Kind].StarterGold};
            return;
        }
        if(saved.Raw<0 || saved.Flat<0 || saved.Factor is <1 or >10007 || saved.Links is <0 or >MaxLink ||
            saved.Purse<0 || saved.Minimum<0 || saved.Minimum>saved.Purse ||
            saved.Starter is <0 or >StarterBonus || saved.TableBonus<0 || (long)saved.TableBonus+saved.Starter>saved.Flat ||
            (long)saved.Raw*saved.Factor+saved.Flat>int.MaxValue ||
            (Phase==Phase.Fight && saved.Raw*(long)saved.Factor+saved.Flat!=Math.Max(Pot,Forfeit)))
            throw new InvalidDataException("Invalid payout");
        payout=saved with {};
    }

    static int Rounded(double n) => (int)Math.Clamp(Math.Round(n),0,int.MaxValue);
    int ApplyStakeBonus(int raw,out int lit)
    {
        lit=0;
        double rate=1;
        int high=Slot(HighRoller),low=Slot(Cautious);
        if(high>=0 && StakeActive(HighRoller))
        {
            rate*=StakeBoost(HighRoller,CardLevels[high]);
            lit|=1<<high;
        }
        if(RawPot==0 && low>=0 && StakeActive(Cautious))
        {
            rate*=StakeBoost(Cautious,CardLevels[low]);
            lit|=1<<low;
        }
        if(AllInBonus>0) lit|=1<<Slot(AllFunds);
        return (int)Math.Min(int.MaxValue,Math.Round(raw*rate,MidpointRounding.AwayFromZero));
    }

    // A new line changes the value of the entire subtotal. Only the difference
    // is put in the tray; the survival payment later uses that tray exactly once.
    void CreditCards(Fighter pick,string key,int mask,long other,string terms,Fighter opponent=null,string label=null,
        double headRate=0,int headPlus=0,double growth=1,bool frenzied=false)
    {
        ref var w=ref wagers[pick.Kind];
        int head=Rounded((HeadUnit(Stake)+headPlus)*headRate);
        int raw=ApplyStakeBonus(Rounded((other+(double)head)*growth),out int lit);
        if(raw==0)return;
        int factor=Link(ref w,mask,out string name);
        for(int i=0;i<Cards.Count;i++)
            if((lit&(1<<i))!=0)
            {
                int id=Cards[i];
                terms+=$" · {Traits[id].Name} {(id==AllFunds?"+":"×")}{StakeBoost(id,CardLevels[i]):0.##}";
            }
        long capacity=int.MaxValue-(long)Gold-FlatPot;
        long rawTotal=Math.Min((long)RawPot+raw,capacity/factor);
        int delta=(int)Math.Max(0,rawTotal*factor-(Pot-FlatPot));
        int revalued=(int)Math.Min(delta,(long)RawPot*Math.Max(0,factor-ChainFactor));
        payout.Raw=(int)rawTotal;
        payout.Factor=factor;
        payout.Links=w.LinkLen;
        if(delta==0)return;
        if(lit!=0)terms+=$" → {raw}G";
        if(factor>1)terms+=$"  {(w.LinkLen<2?"최종 배수":name)} ×{factor}";
        if(revalued>0)terms+=$" + 기존 수당 증폭 {revalued}G";
        w.Best=Math.Max(w.Best,raw);
        Pay(pick,key,raw,mask|lit,label:label,opponent:opponent,terms:terms,combo:factor,comboName:name,
            cardDelta:delta,revalued:revalued,premult:true,frenzied:frenzied);
    }
}

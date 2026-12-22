using System;
using System.IO;

public sealed partial class Run
{
    public const int HighRoller=66, HeadPrice=67, AllFunds=68, Cautious=69;
    public const int BigPrice=21; // Opening quote of ×5.25, including modifiers.

    // Only the locked wager and the actual receipt survive a reload.
    public sealed record PayoutState
    {
        public int Purse { get; init; }
        public int Minimum { get; init; }
        public int Raw { get; set; }
        public int Flat { get; set; }
        public int Factor { get; set; }=1;
        public int Links { get; set; }
        public int? Banked { get; set; }
        public int? OpeningOdds { get; init; }
        public bool? Recovery { get; init; }
        // Distinct from links. Stake modifiers and non-wage cards also train.
        public int ActiveSlots { get; set; }
        public int RaisedSlots { get; set; }
        public int Starter { get; set; }
        public int TableBonus { get; set; }
        public string TableNames { get; set; }="";
        public string RedResult { get; set; }="";
        // Only conditions which can reprice earlier wages need a per-card ledger.
        public int[] BySlot { get; set; }
        public int[] Peak { get; set; }
        public int Previous { get; set; }
        public PayoutState Snapshot() => this with
        {
            BySlot=(int[])BySlot?.Clone(),Peak=(int[])Peak?.Clone()
        };
    }
    PayoutState payout;
    public int RawPot => payout?.Raw??0;
    public int FlatPot => payout?.Flat??0;
    public int StarterPot => payout?.Starter??0;
    public int TableBonus => payout?.TableBonus??0;
    public string PotMultiplierNames=>payout?.TableNames??"";
    public int ChainFactor => payout?.Factor??1;
    public int SettledPot => (int)Math.Min(int.MaxValue,(long)RawPot*ChainFactor+FlatPot);
    public int MatchCombo(int length) => (int)Math.Min(int.MaxValue,
        (length<2?1L:ComboLevels[Math.Min(MaxLink,length)-2])+AllInBonus+
        (length>=3 && Sworn(Oath.Trio)?2:0));

    // Freeze the purse before deducting either the stake or the insurance.
    // Money earned during a match can never switch an active trait off.
    int BeforeBet => payout?.Purse??Gold;
    public bool StakeActive(int id) => Stake>0 && id switch
    {
        HighRoller when Series=>Pick!=null && (payout?.OpeningOdds??OddsQuarters(Pick))>=BigPrice,
        AllFunds when Series=>!MoreBouts,
        Cautious when Series=>Bout==1 || (payout?.Recovery??(Side.Losses>0)),
        HighRoller=>2L*Stake>=BeforeBet,
        HeadPrice=>true,
        AllFunds=>Stake==BeforeBet,
        Cautious=>Stake==(payout?.Minimum??StakeFloor),
        _=>false
    };
    public double StakeBoost(int id,int level) => id switch
    {
        HighRoller=>1.5+.25*(level-1),
        AllFunds=>2d+(level-1),
        Cautious=>3d+(level-1),
        _=>1
    };
    int HeadUnit(int amount) => Series ? (int)Math.Min(int.MaxValue,(amount*8L+2)/5) : Math.Max(1,(int)(((long)amount+5)/10));
    public int HeadValue(int level) => (int)Math.Min(int.MaxValue,(long)HeadUnit(Stake)*LevelRate(level));
    int AllInBonus => LevelOf(AllFunds) is >0 and var lv && StakeActive(AllFunds)
        ? (int)Math.Min(int.MaxValue,StakeBoost(AllFunds,lv)) : 0;
    void ResetPayout() { payout=null;LastRoute=null; }
    void OpenPayout() => payout=new(){ Purse=Gold,Minimum=StakeFloor,
        OpeningOdds=Series?OddsQuarters(Pick):null,Recovery=Series?Side.Losses>0:null };

    PayoutState CapturePayout() => payout?.Snapshot();
    void RestorePayout(PayoutState saved)
    {
        if(Phase==Phase.Betting) return;
        if(saved==null)
        {
            // Existing saves have already credited some lines at old rates.
            // Preserve their exact coins and start repricing from the next hit.
            int links=Phase==Phase.Fight && Pick!=null ? Math.Min(MaxLink,Bits(wagers[Pick.Kind].Fired)) : 0;
            int purse=(int)Math.Min(int.MaxValue,(long)Reserve+Stake+InsuranceFee);
            payout=new(){Purse=purse, Minimum=Math.Min(purse,Math.Max(MinStake,Down((long)purse*FloorOfPurse/100,StakeStep))),
                Flat=Math.Max(Forfeit,Math.Max(BankedPot,Pot)),Links=links,Factor=MatchCombo(links),ActiveSlots=FiredMask,
                Starter=Pick==null?0:wagers[Pick.Kind].StarterGold};
            return;
        }
        if(saved.Raw<0 || saved.Flat<0 || saved.Factor<1 || saved.Links is <0 or >MaxLink ||
            saved.Banked is int bank && (bank<0 || bank!=(long)saved.Raw*saved.Factor+saved.Flat) ||
            saved.OpeningOdds is <1 or >4000 ||
            saved.ActiveSlots is <0 or >=1<<MaxRack || (saved.RaisedSlots&~saved.ActiveSlots)!=0 ||
            Phase==Phase.Fight && saved.RaisedSlots!=0 ||
            saved.Purse<0 || saved.Minimum<0 || saved.Minimum>saved.Purse ||
            saved.Starter<0 || saved.Starter>Math.Max(StarterBonus,StarterBonusAmount) || saved.TableBonus<0 ||
            (long)saved.TableBonus+saved.Starter>saved.Flat ||
            saved.Previous<0 || saved.Previous>saved.Raw ||
            (saved.BySlot==null)!=(saved.Peak==null) || saved.BySlot!=null &&
            (saved.BySlot.Length!=MaxRack || saved.Peak.Length!=MaxRack ||
             Array.Exists(saved.BySlot,v=>v<0) || Array.Exists(saved.Peak,v=>v<0)) ||
            (long)saved.Raw*saved.Factor+saved.Flat>int.MaxValue ||
            (Phase==Phase.Fight && saved.Raw*(long)saved.Factor+saved.Flat!=Math.Max(Pot,Forfeit)))
            throw new InvalidDataException("Invalid payout");
        payout=saved.Snapshot();
        if(Phase==Phase.Fight)payout.ActiveSlots|=FiredMask;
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
        if(RawPot==0 && payout?.BySlot==null && low>=0 && StakeActive(Cautious))
        {
            rate*=StakeBoost(Cautious,CardLevels[low]);
            lit|=1<<low;
        }
        if(AllInBonus>0) lit|=1<<Slot(AllFunds);
        return (int)Math.Min(int.MaxValue,Math.Round(raw*rate,MidpointRounding.AwayFromZero));
    }

    public string NoteProgress
    {
        get
        {
            if(Pick is not {} f || Phase is not (Phase.Fight or Phase.Result))return "";
            bool final=Phase==Phase.Result;
            if(final && !string.IsNullOrEmpty(payout?.RedResult))return payout.RedResult;
            ref var w=ref wagers[f.Kind];
            if(Sworn(Oath.Fury))return f.Hits>=15?"연타 수당 ×3":$"정타 {f.Hits}/15 · 연타 "+(final?"수당 0":"보류");
            if(Sworn(Oath.FirstGuard))return w.FirstGuardWon?"반격 수당 ×3":w.WasHit || final?"반격 수당 0":"첫 피격 전 회피·패링";
            if(Sworn(Oath.Cliff))return w.SawCliff?"나락 수당 ×4":(final?"낙사 없음":"낙사 대기")+" · 수당 50%";
            if(Sworn(Oath.Plague))return Bits(w.StatusMask)>=2?"독 수당 ×4":$"상태이상 {Bits(w.StatusMask)}/2종"+(final?" · 독 수당 0":"");
            if(Sworn(Oath.Trio))return ChainLength>=3?"연계 배수 +2":$"연계 {ChainLength}/3 · 수당 "+(final?"0":"보류");
            if(Sworn(Oath.Glory))
            {
                int n=TitlesOf(f).Count;
                if(!final)return $"칭호 {n}/3 · 0개 몰수";
                return $"칭호 {n}개 · "+(!f.Alive?"탈락":n==0?"팟 몰수":n>=3?"팟 ×3":"팟 유지");
            }
            return "";
        }
    }
    bool Reprices => Has(Perk.FrenzyHits) || (Oaths&(Oath.Fury|Oath.FirstGuard|Oath.Cliff|Oath.Plague|Oath.Trio))!=0;
    double WageRate(int slot,Fighter f)
    {
        ref var w=ref wagers[f.Kind];
        if(Sworn(Oath.Trio) && w.LinkLen<3)return 0;
        string tag=SlotTag(slot);
        double rate=tag=="연타" && Has(Perk.FrenzyHits) && f.Hits>=20?2:1;
        if(Sworn(Oath.Fury) && tag=="연타")rate*=f.Hits>=15?3:0;
        if(Sworn(Oath.FirstGuard) && tag=="반격")rate*=w.FirstGuardWon?3:0;
        if(Sworn(Oath.Plague) && tag=="독")rate*=Bits(w.StatusMask)>=2?4:0;
        if(Sworn(Oath.Cliff))rate*=!w.SawCliff ? .5 : tag=="나락"?4:1;
        return rate;
    }
    // A condition can become true on an action without a paying card. Re-price
    // only the already booked wages; never trigger a seal, growth or a new link.
    int PriceBook(Fighter f)
    {
        double sum=payout.Previous;
        ref var w=ref wagers[f.Kind];
        for(int i=0;i<Cards.Count;i++)
        {
            if(payout.BySlot[i]<=0)continue;
            double rate=WageRate(i,f);
            sum+=rate*payout.BySlot[i];
            w.Best=Math.Max(w.Best,Rounded(rate*payout.Peak[i]));
        }
        return Math.Max(0,Rounded(sum)-RawPot);
    }
    void ReleaseHeld(Fighter f,string reason)
    {
        if(payout?.BySlot==null)return;
        int delta=PriceBook(f);
        if(delta==0)return;
        ref var w=ref wagers[f.Kind];
        CommitWages(f,reason,w.Fired,delta,$"{reason} · 기존 수당 +{delta}G",null,null,false,
            ChainFactor,w.LinkLen<2?null:Combos[w.LinkLen-2]);
    }
    void CreditCards(Fighter pick,string key,int mask,long other,ReadOnlySpan<long> values,string terms,Fighter opponent=null,string label=null,
        double growth=1,bool frenzied=false)
    {
        ref var w=ref wagers[pick.Kind];
        if(MadBonus(pick))
        {
            growth*=2;terms+=" · 광인의 계약 ×2";
        }
        int raw=ApplyStakeBonus(Rounded(other*growth),out int lit);
        if(raw==0)return;
        if(Phase==Phase.Fight && Match.Royal==4 && Side.GoldHits<3)
        {
            Side=Side with {GoldHits=Side.GoldHits+1};
            raw=(int)Math.Min(int.MaxValue,3L*raw);
            terms+=$" · 황금 {Side.GoldHits}/3 ×3";
        }
        payout.ActiveSlots|=mask|lit;
        int factor=Link(ref w,mask,out string name);
        for(int i=0;i<Cards.Count;i++)
            if((lit&(1<<i))!=0)
            {
                int id=Cards[i];
                terms+=$" · {Traits[id].Name} {(id==AllFunds?"+":"×")}{StakeBoost(id,CardLevels[i]):0.##}";
            }
        // Split a single simultaneous payment *after* applying shared boosts.
        // Rounding a cumulative fraction keeps the parts equal to the receipt.
        int allocated=0;
        long running=0;
        for(int i=0;i<Cards.Count;i++)
        {
            if(values[i]<=0)continue;
            running+=values[i];
            int next=Rounded(raw*(double)running/other);
            int part=next-allocated;
            allocated=next;
            if(Has(Perk.DeathCert) && opponent!=null && opponent!=pick && SlotTag(i)=="독")
            {
                ref var target=ref wagers[opponent.Kind];
                if(target.Afflicted)
                {
                    target.Certificate=(int)Math.Min(int.MaxValue,(long)target.Certificate+part);
                    target.CertificateMask|=1<<i;
                }
            }
            BookPart(pick,i,part);
        }
        if(Reprices)
        {
            raw=PriceBook(pick);
            if(NoteProgress!="")terms+=" · "+NoteProgress;
            if(Has(Perk.FrenzyHits) && pick.Hits>=20)terms+=" · 끝없는 난도질";
        }
        CommitWages(pick,key,mask|lit,raw,terms,opponent,label,frenzied,factor,name);
    }
    internal event Action<int,int> CardPart;
    void BookPart(Fighter f,int slot,int amount,bool copy=false)
    {
        CardPart?.Invoke(Cards[slot],amount);
        if(!Reprices)
        {
            if(!copy)wagers[f.Kind].Best=Math.Max(wagers[f.Kind].Best,amount);
            return;
        }
        if(payout.BySlot==null)
        {
            payout.BySlot=new int[MaxRack];
            payout.Peak=new int[MaxRack];
            payout.Previous=RawPot;
        }
        payout.BySlot[slot]=(int)Math.Min(int.MaxValue,(long)payout.BySlot[slot]+amount);
        if(!copy)payout.Peak[slot]=Math.Max(payout.Peak[slot],amount);
    }
    // A new line changes the value of the entire subtotal. Only the difference
    // is put in the tray; the survival payment later uses that tray exactly once.
    void CommitWages(Fighter pick,string key,int mask,int raw,string terms,Fighter opponent,string label,
        bool frenzied,int factor,string name)
    {
        ref var w=ref wagers[pick.Kind];
        long capacity=int.MaxValue-(long)Gold-FlatPot;
        long rawTotal=Math.Min((long)RawPot+raw,capacity/factor);
        // At the wallet limit the new factor can leave an indivisible remainder.
        // Keep already earned coins in the flat subtotal when that happens.
        long increase=rawTotal*factor-(Pot-FlatPot);
        if(increase<0)payout.Flat+=(int)-increase;
        int delta=(int)Math.Max(0,increase);
        int revalued=(int)Math.Min(delta,(long)RawPot*Math.Max(0,factor-ChainFactor));
        payout.Raw=(int)rawTotal;
        payout.Factor=factor;
        payout.Links=w.LinkLen;
        if(delta==0)return;
        terms+=$" → {raw}G";
        if(factor>1)terms+=$"  {(w.LinkLen<2?"최종 배수":name)} ×{factor}";
        if(revalued>0)terms+=$" + 기존 수당 증폭 {revalued}G";
        Pay(pick,key,raw,mask,label:label,opponent:opponent,terms:terms,combo:factor,comboName:name,
            cardDelta:delta,revalued:revalued,premult:true,frenzied:frenzied);
    }
}

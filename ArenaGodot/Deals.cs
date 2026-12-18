using System;
using System.Linq;

// The lender's one offer a day, the interest on money kept back, and the
// pawning of cards against the debt.
public sealed partial class Run
{
    public record Deal(string Name,string Line);
    // IDs are part of the saved contract.
    public const int QuickCash=0, BloodCard=1, DoubleLife=2, HitList=3, Usury=4, BloodPact=5, Extension=6;
    public static readonly Deal[] Deals =
    {
        new("목돈","“크게 놀고 싶다고? 큰돈은 원래 비싸.”"),
        new("피 묻은 카드","“전 주인은 이게 필요 없어졌어. 묻지는 말고.”"),
        new("목숨값 두 배","“자신 있다며. 그럼 두 배로 가지. 틀리면 그만큼 얹고.”"),
        new("살생부","“저 놈이 눈에 거슬려. 오늘 쓰러지면 내가 한턱 내지.”"),
        new("고리 예금","“돈이 돈을 낳게 해 주지. 수수료는 선불이야.”"),
        new("피의 계약","“네 놈이 죽인 만큼 더 쳐주지. 피 값은 장부에 올리고.”"),
        new("기한 연장","“하루 더 달라고? 시간도 내가 파는 물건이야.”")
    };
    // By contract.
    public static readonly int[] CashGain={40,60,100,180}, CashDebt={60,90,150,270},
        BloodDebt={35,55,90,150}, HitGain={40,60,100,180}, HitDebt={25,40,65,120}, UsuryDebt={15,25,40,70},
        PactDebt={20,35,60,100}, ExtendDebt={25,45,100,250};
    public const int InterestRate=10, InterestCap=20;

    // Debt added by deals in this pact.
    public int DealDebt { get; private set; }
    // Wagers with the lender that the next match settles.
    public bool Doubled { get; private set; }
    public bool Marked { get; private set; }
    // Doubles the interest and its cap until the pact ends.
    public bool Hoard { get; private set; }
    // Until the pact ends: kills pay double, and the deadline was pushed back a day.
    public bool Bloody { get; private set; }
    public bool Extended { get; private set; }
    // Gold kept out of the wager when the match began.
    public int Reserve { get; private set; }
    public Action<string,int> OnDebt;

    // The terms of the pact about to be signed.
    int NextRound => Math.Min(Round+1,Debts.Length-1);
    bool DealValid(int id) => id!=BloodCard || BloodTarget().Id>=0;
    // The red note of this renewal, or -1. It does not change when the desk is visited again.
    public int DealOffer
    {
        get
        {
            if(!OffersOpen) return -1;
            var rng=OfferDice(0x2c1b3c6d);
            var order=Enumerable.Range(0,Deals.Length).ToArray();
            rng.Shuffle(order);
            foreach(int id in order) if(DealValid(id)) return id;
            return -1;
        }
    }

    // The card on the table: a new one for a free slot, of an owned tag when
    // possible. With a full rack the lowest card is raised instead.
    public (int Id,int Slot) BloodTarget()
    {
        if(Cards.Count<MaxCards)
        {
            var free=Enumerable.Range(0,Traits.Length).Where(i=>!Cards.Contains(i)).ToArray();
            var kin=free.Where(i=>TagCountOf(Traits[i].Tag)>0).ToArray();
            var pool=kin.Length>0?kin:free;
            var rng=new Random(unchecked(seed ^ (Match.Day*0x3c6ef372) ^ 0x7f4a7c15));
            return (pool[rng.Next(pool.Length)],-1);
        }
        int low=-1;
        for(int i=0;i<Cards.Count;i++)
            if(CardLevels[i]<MaxCardLevel && (low<0 || CardLevels[i]<CardLevels[low])) low=i;
        return low<0 ? (-1,-1) : (Cards[low],low);
    }

    public string DealGain(int id) => id switch
    {
        QuickCash=>$"서명할 때 {CashGain[NextRound]}G 더",
        BloodCard=>BloodTarget() is var t && t.Slot<0 ? $"{Traits[t.Id].Name} Lv{MaxCardLevel} 한 장"
            : $"{Traits[t.Id].Name}  Lv{CardLevels[t.Slot]} → Lv{MaxCardLevel}",
        DoubleLife=>"다음 계약 첫 경기의 생존 보상 ×2",
        HitList=>$"다음 계약 첫 경기에서 전투력 1위가 탈락하면 {HitGain[NextRound]}G",
        BloodPact=>"다음 계약 동안 처치로 터진 카드 수당 ×2",
        Extension=>"다음 계약 상환 기한 +1일",
        _=>$"다음 계약 동안 예치 이자 {InterestRate*2}% · 상한 {InterestCap*2}G"
    };
    public string DealCost(int id) => id switch
    {
        QuickCash=>$"다음 계약 빚 +{CashDebt[NextRound]}G",
        BloodCard=>$"다음 계약 빚 +{BloodDebt[NextRound]}G",
        DoubleLife=>"지목 선수가 죽으면 빚 + 판돈의 50%",
        HitList=>$"1위가 살아남으면 빚 +{HitDebt[NextRound]}G",
        BloodPact=>$"다음 계약 빚 +{PactDebt[NextRound]}G",
        Extension=>$"다음 계약 빚 +{ExtendDebt[NextRound]}G",
        _=>$"다음 계약 빚 +{UsuryDebt[NextRound]}G"
    };

    void Owe(int gold,string why=null)
    {
        if(gold<=0) return;
        gold=(int)Math.Min(gold,(long)int.MaxValue/2-Due);
        Due+=gold;
        DealDebt+=gold;
        if(why!=null) OnDebt?.Invoke(why,gold);
    }

    void AcceptDeal(int id)
    {
        switch(id)
        {
            case QuickCash:
                Gold=(int)Math.Min(int.MaxValue,(long)Gold+CashGain[Round]);
                Owe(CashDebt[Round]);
                break;
            case BloodCard:
                var t=BloodTarget();
                // The rack may have filled up since the note was taken.
                if(t.Id<0) break;
                if(t.Slot<0) Grant(t.Id,-1);
                CardLevels[Cards.IndexOf(t.Id)]=MaxCardLevel;
                Owe(BloodDebt[Round]);
                break;
            case DoubleLife: Doubled=true; break;
            case HitList: Marked=true; break;
            case BloodPact: Bloody=true; Owe(PactDebt[Round]); break;
            case Extension: Extended=true; Deadline++; Owe(ExtendDebt[Round]); break;
            default: Hoard=true; Owe(UsuryDebt[Round]); break;
        }
    }

    public Fighter Favorite => Match.Fighters.MaxBy(f=>f.Power);

    // Interest needs both hands: money on the table and money held back.
    public int SavingsRate => InterestRate*(Hoard?2:1);
    public int SavingsCap => InterestCap*(Hoard?2:1);
    public static int SavingsOn(int staked,int kept,int rate,int cap) =>
        (int)Math.Min(cap,(long)Math.Min(staked,kept)*rate/100);
    // What the current wager would earn, for the betting screen.
    public int SavingsQuote => Phase==Phase.Betting ? SavingsOn(Stake,Gold-Stake,SavingsRate,SavingsCap)
        : SavingsOn(Stake,Reserve,SavingsRate,SavingsCap);

    void SettleDeals(Fighter pick)
    {
        if(Doubled)
        {
            Doubled=false;
            if(pick?.Alive!=true) Owe(TotalStake/2,"목숨값 두 배");
        }
        if(Marked)
        {
            Marked=false;
            if(!Favorite.Alive) Pay(null,"살생부",HitGain[Round],0);
            else Owe(HitDebt[Round],"살생부");
        }
        int interest=SavingsOn(Stake,Reserve,SavingsRate,SavingsCap);
        if(interest>0) Pay(null,"예치 이자",interest,0);
    }

    // Hand a card to the lender for half its price per level, off the debt.
    public int PawnValue(int slot) => (Traits[Cards[slot]].Price+(Rare(Cards[slot])?6:0))*CardLevels[slot]/2;
    public bool CanPawn(int slot) => Phase==Phase.Shop && Due>0 && slot>=0 && slot<Cards.Count;
    public bool Pawn(int slot)
    {
        if(!CanPawn(slot)) return false;
        Due-=Math.Min(Due,PawnValue(slot));
        Cards.RemoveAt(slot);
        CardLevels.RemoveAt(slot);
        Brands.RemoveAt(slot);
        Cancel();
        if(Due==0 && Round==Debts.Length-1) Phase=Phase.Won;
        return true;
    }
}

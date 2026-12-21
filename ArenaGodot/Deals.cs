using System;
using System.Linq;

// A single risky offer for the next contract. Retired IDs stay in the
// catalogue so an older saved signature never acquires a different meaning.
public sealed partial class Run
{
    public record Deal(string Name,string Line);
    // IDs are part of the saved contract.
    public const int QuickCash=0, BloodCard=1, DoubleLife=2, HitList=3, Usury=4, BloodPact=5, Extension=6,
        FirstBet=7, Unbeaten=8, LongShot=9, BeastNight=10, Bloodbath=11, Rebond=12, TicketLoan=13, Leash=14,
        FuryDeal=15, FirstGuardDeal=16, CliffDeal=17, PlagueDeal=18, GloryDeal=19, TrioDeal=20, DeliveryDeal=21;
    public static readonly Deal[] Deals =
    {
        new("목돈","“크게 놀고 싶다고? 큰돈은 원래 비싸.”"),
        new("피 묻은 카드","“전 주인은 이게 필요 없어졌어. 묻지는 말고.”"),
        new("목숨값 두 배","“자신 있다며. 그럼 두 배로 가지. 틀리면 그만큼 얹고.”"),
        new("살생부","“가장 강한 놈이 죽으면 네 빚을 깎아 주지.”"),
        new("고리 예금","“돈이 돈을 낳게 해 주지. 수수료는 선불이야.”"),
        new("피의 계약","“네 놈이 죽인 만큼 더 쳐주지. 피 값은 장부에 올리고.”"),
        new("기한 연장","“하루 더 달라고? 시간도 내가 파는 물건이야.”"),
        new("퍼스트킬 내기","“첫 피를 누가 보나 걸어 보지. 네 놈 선수 쪽에.”"),
        new("무패 서약","“세 판 내리 살려 내면 깎아 주지. 한 번이라도 죽이면 얹고.”"),
        new("역배 서약","“약한 놈만 골라. 살면 내가 얹어 주고, 죽으면 네가 얹어.”"),
        new("맹수의 밤","“우리 문을 매일 열어 두지. 사냥꾼에겐 웃돈을 쳐주고.”"),
        new("피바다 조항","“한 놈 덜 살려 보내라고 해 뒀어. 대신 판은 뜨거워질 거야.”"),
        new("되빚","“빚을 깎아 달라? 좋아. 대신 판마다 새끼를 칠 거야.”"),
        new("티켓 가불","“표가 모자라? 여섯 장 먼저 쥐여 주지. 값은 장부에.”"),
        new("목줄","“첫 판은 내가 골라 준 놈들 중에서 걸어. 살면 세 배, 죽으면 판돈만큼 더.”"),
        new("광인의 연격","“열다섯 번. 한 대라도 모자라면 빈손이야.”"),
        new("맞기 전에","“첫 상처가 나기 전에 솜씨를 보여 봐.”"),
        new("벼랑 끝 계약","“오늘은 누가 절벽 밑으로 사라질까?”"),
        new("역병의 시대","“독 하나만으론 모자라.”"),
        new("황제의 총애","“황제는 이름 없는 자에게 한 푼도 주지 않아.”"),
        new("셋 아니면 꽝","“카드가 세 장은 터져야 값어치가 있지.”"),
        new("한 발의 값","“어느 손에 들어가느냐에 네 돈이 달렸어.”")
    };
    // All percentages other than compound interest use the printed principal,
    // rounded to the nearest gold. Partial payments never change these amounts.
    static int DealShare(int principal,int percent)=>(int)(((long)principal*percent+50)/100);
    static int WinPct(int id)=>id switch
    {
        QuickCash or HitList=>20, FirstBet=>15, Unbeaten or Rebond=>25, _=>0
    };
    static int CostPct(int id)=>id switch
    {
        QuickCash=>30, BloodCard or HitList or Unbeaten or LongShot=>10,
        FirstBet=>5, BloodPact or Extension=>15, _=>0
    };
    static int[] Schedule(int percent)=>Debts.Select(d=>DealShare(d,percent)).ToArray();
    public static int[] CashGain=>Schedule(WinPct(QuickCash));
    public static int[] CashDebt=>Schedule(CostPct(QuickCash));
    public static int[] BloodDebt=>Schedule(CostPct(BloodCard));
    public static int[] HitGain=>Schedule(WinPct(HitList));
    public static int[] HitDebt=>Schedule(CostPct(HitList));
    public static int[] FirstBetGain=>Schedule(WinPct(FirstBet));
    public static int[] FirstBetDebt=>Schedule(CostPct(FirstBet));
    public static int[] PactDebt=>Schedule(CostPct(BloodPact));
    public static int[] ExtendDebt=>Schedule(CostPct(Extension));
    public static int[] UsuryDebt=>Schedule(0);

    // Debt added by deals in this pact.
    public int DealDebt { get; private set; }
    public int Waived { get; private set; }
    public int DealCard { get; private set; } = -1;
    // Wagers with the lender that the next match settles.
    public bool Doubled { get; private set; }
    public bool Marked { get; private set; }
    // Left from the retired usury deal; it no longer does anything.
    public bool Hoard { get; private set; }
    // Until the pact ends: kill payments are tripled, or an extra day was added.
    public bool Bloody { get; private set; }
    public bool Extended { get; private set; }
    // Gold kept out of the wager when the match began.
    public int Reserve { get; private set; }
    public Action<string,int> OnDebt;

    // The terms of the pact about to be signed.
    int NextRound => Math.Min(Round+1,ContractCount-1);
    int NextPrincipal=>FaceValue((Series?SeriesDebts:Debts)[NextRound]);
    int NextGain(int id)=>DealShare(NextPrincipal,WinPct(id));
    int NextCost(int id)=>DealShare(NextPrincipal,CostPct(id));
    public int NextLoan=>LoanAt(NextRound)+(Clause==QuickCash?NextGain(QuickCash):0);
    public int NextDue=>NextPrincipal+(Clause switch
    {
        QuickCash or BloodPact or Extension=>NextCost(Clause),
        BloodCard when BloodTarget().Id>=0=>NextCost(BloodCard),
        Rebond=>-NextGain(Rebond),_=>0
    });
    public string TermUnit=>Series?"일":"경기";
    public int NextTerm=>Term+(Clause==Extension?1:0);
    static bool KillCard(int id) => id is 3 or 13 or ContractKill or 32 or Spree or Keg or 35 or Deathbed or Bottom or HeadPrice;
    static bool DealPayer(int id)=>id==HeadPrice || Traits[id].Gain>0 && id is not (Obituary or Junker);
    bool TagPays(string tag)=>Enumerable.Range(0,Cards.Count).Any(i=>SlotTag(i)==tag && DealPayer(Cards[i]));
    bool DealValid(int id) => id switch
    {
        Usury or TicketLoan => false,
        // Gate.Merge combines these arena-wide costs once across all seats.
        BeastNight=>PendingRoyal is 0 or 3,
        Bloodbath=>PendingRoyal!=1 && Match.GoalOn(Match.Day+1)>1 && Cards.Any(DealPayer),
        BloodCard => BloodTarget().Id>=0,
        BloodPact => Cards.Any(KillCard),
        FuryDeal=>TagPays("연타"),
        FirstGuardDeal=>TagPays("반격"),
        CliffDeal=>TagPays("나락"),
        PlagueDeal=>TagPays("독"),
        GloryDeal=>IncomeSource,
        TrioDeal=>Cards.Count(DealPayer)>=3,
        DeliveryDeal=>Side.Ban==0 && PendingRoyal!=4 &&
            Enumerable.Range(0,Inventory.Length).Any(i=>Inventory[i]>0 && !Hostile(i)),
        _ => true
    };
    // The red note of this renewal, or -1. It does not change when the desk is visited again.
    public int DealOffer => Offers.FirstOrDefault(o=>o.Red)?.Arg ?? -1;
    int DealDraw(int draw,int skip)
    {
        var rng=OfferDice(0x2c1b3c6d,draw);
        var order=Enumerable.Range(0,Deals.Length).ToArray();
        rng.Shuffle(order);
        foreach(int id in order) if(id!=skip && DealValid(id)) return id;
        return -1;
    }

    // Reserve the upcoming early card's place. No automatic replacement and no
    // bait-and-switch if a shop purchase changes the rack before signature.
    public (int Id,int Slot) BloodTarget()
    {
        if(BonusCopies>0 && BonusNeedsExchange)return (-1,-1);
        int available=CardCap-Cards.Count-(BonusCopies>0 && !Cards.Contains(BonusTrait)?1:0);
        bool CanReceiveRare(int id)=>Rare(id) && !Banned.Contains(id) &&
            (available>0 || Cards.Contains(id) || BonusCopies>0 && id==BonusTrait) &&
            LevelOf(id)+(id==BonusTrait?BonusCopies:0)<MaxCardLevel;
        if(DealCard>=0)
            return CanReceiveRare(DealCard)?(DealCard,Cards.IndexOf(DealCard)):(-1,-1);
        var options=Catalogue.Where(CanReceiveRare).ToArray();
        if(Cards.Count==0)
        {
            // A starter rare must be able to earn on its own.
            options=options.Where(DealPayer).ToArray();
        }
        else options=options.Where(i=>TagCountOf(Traits[i].Tag)>0).ToArray();
        if(options.Length==0)return (-1,-1);
        var rng=OfferDice(0x7f4a7c15);
        rng.Shuffle(options);
        int chosen=options.OrderByDescending(i=>TagCountOf(Traits[i].Tag))
            .ThenBy(i=>LevelOf(i)).First();
        return (chosen,Cards.IndexOf(chosen));
    }

    string BloodGain()
    {
        var (id,slot)=BloodTarget();
        if(id<0)return "희귀 카드 획득 불가 · 특약 무효";
        if(slot<0)return $"희귀 카드 1장 · {Traits[id].Name}";
        int from=CardLevels[slot]+(id==BonusTrait?BonusCopies:0);
        return $"희귀 {Traits[id].Name}  Lv.{from} → {from+1}";
    }
    string DiscountText(int id)=>$"빚 −{NextGain(id)}G (원금 {WinPct(id)}%)";
    string SurchargeText(int id)=>$"빚 +{NextCost(id)}G (원금 {CostPct(id)}%)";
    public string DealGain(int id) => id switch
    {
        QuickCash=>$"서명 즉시 +{NextGain(id)}G (원금 {WinPct(id)}%)",
        BloodCard=>BloodGain(),
        FirstBet=>"첫 경기 베팅 선수가 첫 처치 시 "+DiscountText(id),
        Unbeaten=>"3경기 연속 생존 시 "+DiscountText(id),
        LongShot=>"생존 배당 ×1.5",
        BeastNight=>"베팅 선수가 맹수 처치 시 생존 배당 ×1.5",
        Bloodbath=>"모든 카드 수당 ×1.5",
        Rebond=>"서명 즉시 "+DiscountText(id),
        Leash=>"첫 경기 생존 배당 ×3",
        DoubleLife=>"첫 경기 생존 배당 ×2",
        HitList=>"첫 경기 전투력 1위 탈락 시 "+DiscountText(id),
        BloodPact=>"처치로 발동한 카드 수당 ×3",
        Extension=>"상환 기한 +1"+TermUnit,
        FuryDeal=>"정타 15회 이상 · 연타 수당 ×3",
        FirstGuardDeal=>"첫 피격 전 회피 또는 패링 · 반격 수당 ×3",
        CliffDeal=>"누구든 낙사 시 나락 수당 ×4",
        PlagueDeal=>"상태이상 2종 이상 유발 시 독 수당 ×4",
        GloryDeal=>"칭호 3개 이상 · 팟 ×3",
        TrioDeal=>"카드 3장 이상 발동 시 연계 배수 +2",
        DeliveryDeal=>"첫 지급형 후원품을 베팅 선수가 주우면 배당 ×2",
        _=>"폐지된 특약"
    };
    public string DealCost(int id) => id switch
    {
        BloodCard when BloodTarget().Id<0=>"추가 빚 없음",
        QuickCash or BloodCard or BloodPact or Extension=>"서명 즉시 "+SurchargeText(id),
        DoubleLife=>"첫 경기 탈락 시 판돈 50%만큼 빚 증가",
        HitList=>"전투력 1위 생존 시 "+SurchargeText(id),
        FirstBet=>"첫 처치 실패 시 "+SurchargeText(id),
        Unbeaten=>"첫 탈락 시 "+SurchargeText(id),
        LongShot=>$"5~8위만 베팅 · 탈락마다 빚 +{(NextPrincipal+9)/10}G (10%)",
        BeastNight=>SharedCalendar?"전원 적용 · 매 경기 맹수 난입":"매 경기 맹수 강제 난입",
        Bloodbath=>SharedCalendar?"전원 적용 · 매 경기 생존자 −1명 (최소 1명)":"매 경기 최종 생존자 −1명 · 최소 1명",
        Rebond=>"매 경기 종료 시 미납액에 이자 15%",
        Leash=>"첫 경기 4~6위만 베팅 · 탈락 시 판돈만큼 빚 증가",
        FuryDeal=>"정타 15회 미만 · 연타 수당 0",
        FirstGuardDeal=>"먼저 피격되면 반격 수당 0",
        CliffDeal=>"낙사 없으면 모든 카드 수당 절반",
        PlagueDeal=>"상태이상 2종 미만 · 독 수당 0",
        GloryDeal=>"칭호 0개 · 팟 몰수",
        TrioDeal=>"발동 카드 3장 미만 · 카드 수당 몰수",
        DeliveryDeal=>"가로채기·빗나감 시 배당 ×0.5 · 미투척 기본 배당",
        _=>"추가 빚 없음"
    };

    void Owe(int gold,string why=null)
    {
        gold=Math.Min(gold,int.MaxValue/2-Math.Max(Due,DealDebt));
        if(gold<=0)return;
        Due+=gold;
        DealDebt+=gold;
        if(why!=null) OnDebt?.Invoke(why,gold);
    }

    void Waive(int id,bool notify=true)
    {
        int cut=Math.Min(Due,DealShare(Principal,WinPct(id)));
        if(cut<=0)return;
        Due-=cut;
        Waived+=cut;
        if(notify)OnDebt?.Invoke(Deals[id].Name,-cut);
    }

    void AcceptDeal(int id)
    {
        switch(id)
        {
            case QuickCash: Owe(DealShare(Principal,CostPct(id))); break;
            case BloodCard:
                if(DealCard<0)break;
                Grant(DealCard,-1);
                Owe(DealShare(Principal,CostPct(id)));
                break;
            case FirstBet: Oaths|=Oath.FirstBlood; break;
            case Unbeaten: Oaths|=Oath.Unbeaten; break;
            case LongShot: Oaths|=Oath.LongShot; break;
            case BeastNight: Oaths|=Oath.BeastNight; break;
            case Bloodbath: Oaths|=Oath.Bloodbath; break;
            case Rebond: Oaths|=Oath.Rebond; Waive(id,false); break;
            case Leash: Oaths|=Oath.Leash; break;
            case DoubleLife: Doubled=true; break;
            case HitList: Marked=true; break;
            case BloodPact: Bloody=true; Owe(DealShare(Principal,CostPct(id))); break;
            case Extension: Extended=true; Deadline++; Owe(DealShare(Principal,CostPct(id))); break;
            case FuryDeal: Oaths|=Oath.Fury; break;
            case FirstGuardDeal: Oaths|=Oath.FirstGuard; break;
            case CliffDeal: Oaths|=Oath.Cliff; break;
            case PlagueDeal: Oaths|=Oath.Plague; break;
            case GloryDeal: Oaths|=Oath.Glory; break;
            case TrioDeal: Oaths|=Oath.Trio; break;
            case DeliveryDeal: Oaths|=Oath.Delivery; break;
        }
    }

    public Fighter Favorite => Match.Fighters.MaxBy(f=>f.Power);

    void SettleDeals(Fighter pick)
    {
        void Settle(int id,bool success)
        {
            if(success)Waive(id);
            else Owe(DealShare(Principal,CostPct(id)),Deals[id].Name);
        }
        if(Doubled)
        {
            Doubled=false;
            if(pick?.Alive!=true) Owe(TotalStake/2,"목숨값 두 배");
        }
        if(Marked)
        {
            Marked=false;
            Settle(HitList,!Favorite.Alive);
        }
        // Step increments PactMatches before coming here. Resolve at most
        // once, including a save resumed midway through the deciding fight.
        if(Sworn(Oath.FirstBlood))
        {
            Oaths&=~Oath.FirstBlood;
            if(PactMatches==1)Settle(FirstBet,pick!=null && Match.FirstBlood==pick.Kind);
        }
        if(Sworn(Oath.Unbeaten) && (PactDeaths>0 || PactMatches>=Term))
        {
            Oaths&=~Oath.Unbeaten;
            if(PactMatches<=Term && (PactDeaths==0 || PactDeaths==1 && pick?.Alive!=true))
                Settle(Unbeaten,PactDeaths==0);
        }
        if(Sworn(Oath.Rebond))Owe(RebondInterest(Due),"되빚");
    }

    // Hand a card to the lender for half its price per level, off the debt.
    public int PawnValue(int slot) => (int)Math.Min(int.MaxValue,
        (Traits[Cards[slot]].Price+(Rare(Cards[slot])?6L:0))*CardLevels[slot]/2);
    public bool CanPawn(int slot) => Phase==Phase.Shop && Due>0 && slot>=0 && slot<Cards.Count && Cards[slot]!=Plank && !BloodBound(Cards[slot]);
    public bool Pawn(int slot)
    {
        if(!CanPawn(slot)) return false;
        Due-=Math.Min(Due,PawnValue(slot));
        RemoveCard(slot);
        Cancel();
        if(Due==0 && FinalContract) Phase=Phase.Won;
        return true;
    }
}

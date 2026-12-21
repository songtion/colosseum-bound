using System;
using System.Linq;

// What the white notes leave for the rest of the run, what the red notes bind
// for one pact, and the two ways a patron can lean on a running match.
public sealed partial class Run
{
    [Flags] public enum Perk
    {
        BigSpender=1, FourthTier=2, Regular=4, Patron=8, BloodBounty=16, Scribe=32, MedalPay=64, Underdog=128,
        Tamer=256, Fans=512, Agitator=1024, Condolence=2048, Keepsake=4096, Tolerance=8192,
        // Save files contain the original bit mask, including three retired bits.
        Whetstone=1<<14, FrenzyHits=1<<15, CounterLaw=1<<16, GhostHand=1<<17, KillChain=1<<18,
        CliffTax=1<<19, Gravity=1<<20, Pollution=1<<21, DeathCert=1<<22, Miracle=1<<23,
        AllInPermit=1<<24, LeftHand=1<<25, Fence=1<<26, Undertaker=1<<27,
        Emperor=1<<28, Prison=1<<29, BloodBond=1<<30, EarlyDouble=1<<31
    }
    public static readonly (Perk Id,string Name,string Gain)[] PerkNotes =
    {
        (Perk.BigSpender,"큰손 대접","(폐지) 더 이상 나오지 않는다"),
        (Perk.FourthTier,"네 번째 구간","(폐지) 더 이상 나오지 않는다"),
        (Perk.Regular,"단골 대접","매일 첫 후원품 무료 · 나머지 후원품과 술·도구 30% 할인"),
        (Perk.Patron,"단골 진열","매일 첫 다시 뽑기 무료 · 계약마다 첫 생존 시 티켓 2장"),
        (Perk.BloodBounty,"선혈 현상금","베팅 선수가 첫 처치 달성 시 판돈의 50%를 팟에 추가"),
        (Perk.Scribe,"전속 기록원","베팅 선수의 칭호 1개마다 팟 배수 +0.15"),
        (Perk.MedalPay,"훈장 정산","칭호 3개 이상 획득 시 기록 카드 수당 ×3"),
        (Perk.Underdog,"약자 편애","기본 배당 ×4 이상인 선수에게 베팅 시 이변 수치 +10"),
        (Perk.Tamer,"조련사 친분","맹수 출현 확률 증가 · 베팅 선수가 맹수 처치 시 처치 수당 2회"),
        (Perk.Fans,"열성 팬","열기 150에 열광 · 열광 중 수당 ×2 · 베팅 선수 처치마다 2초 연장"),
        (Perk.Agitator,"선동가","(폐지) 더 이상 나오지 않는다"),
        (Perk.Condolence,"조의금 규약","지목 선수가 죽어도 판 위의 돈 25%를 건진다"),
        (Perk.Keepsake,"유품 상자","베팅 선수 사망 시 가장 큰 카드 수당 1회를 다음 경기 팟에 이월"),
        (Perk.Tolerance,"주량","하루에 술 2병까지 사용"),
        (Perk.Whetstone,"피 묻은 숫돌","정타 5회마다 이후 정타 수당 +25% · 경기마다 초기화"),
        (Perk.FrenzyHits,"끝없는 난도질","정타 20회 달성 시 해당 경기 연타 카드 수당 전체 ×2"),
        (Perk.CounterLaw,"반격의 법칙","패링 성공 후 다음 정타 수당 ×5"),
        (Perk.GhostHand,"유령의 손","회피와 패링으로 양쪽 카드 발동 조건을 모두 충족"),
        (Perk.KillChain,"연쇄 현상금","처치 수당이 처치 순서에 따라 ×1 → ×2 → ×3 → …"),
        (Perk.CliffTax,"절벽 통행세","낙사 1명마다 판돈의 20%를 팟에 추가"),
        (Perk.Gravity,"중력의 축복","베팅 선수가 직접 낙사시킨 상대 1명마다 팟 배수 +0.5"),
        (Perk.Pollution,"오염된 장부","베팅 선수가 건 상태이상 1종마다 상태이상 카드 수당 +50%"),
        (Perk.DeathCert,"사망 진단서","상태이상을 건 적이 죽으면 그 적에게서 얻은 상태이상 수당 1회 추가"),
        (Perk.Miracle,"기적의 증인","베팅 선수의 패시브 발동 시 생존 배당 ×1.5 · 경기당 1회"),
        (Perk.AllInPermit,"올인 허가증","판돈 한도 해제 · 보유 골드 전액 베팅 가능"),
        (Perk.LeftHand,"왼손잡이","맨 왼쪽 카드의 수당 ×2"),
        (Perk.Fence,"장물아비","후원품을 가로챈 선수의 이후 전투 카드 기본 수당 30% 획득"),
        (Perk.Undertaker,"관짝 장사","베팅 선수 사망 후 다음 자판기에서 카드 1장 무료"),
        (Perk.Emperor,"황제의 밀서","황제의 특별전에서 베팅 선수 생존 시 티켓 3장 추가"),
        (Perk.Prison,"단골 죄수","감옥의 무료 약속 성공 시 티켓 3장 · 즉시 구매는 1장"),
        (Perk.BloodBond,"피의 담보","잘린 손가락 하나마다 모든 카드 수당 +25%"),
        (Perk.EarlyDouble,"사채업자의 실수","조기 상환 추가 티켓과 보너스 카드 지급량 ×2")
    };
    public Perk Perks { get; private set; }
    public string NoteEffect(int index)=>Series && PerkNotes[index].Id==Perk.AllInPermit
        ? "판돈 한도 해제 · 매일 마지막 경기 생존 배당 +0.5배" : PerkNotes[index].Gain;
    public bool Has(Perk p) => (Perks & p)!=0;

    [Flags] public enum Oath
    {
        FirstBlood=1, Unbeaten=2, LongShot=4, BeastNight=8, Bloodbath=16, Rebond=32, Leash=64,
        Fury=128, FirstGuard=256, Cliff=512, Plague=1024, Glory=2048, Trio=4096, Delivery=8192
    }
    public Oath Oaths { get; private set; }
    public bool Sworn(Oath o) => (Oaths & o)!=0;
    // Matches played and picks lost under this pact.
    public int PactMatches { get; private set; }
    public int PactDeaths { get; private set; }
    public bool Leashed => Sworn(Oath.Leash) && PactMatches==0;

    // The first eligible *launch* wins the race. A faster second projectile
    // or a teammate's throw must never resolve the contract in its place.
    public int DeliveryItem { get; private set; }=-1;
    public int DeliveryResult { get; private set; }
    public string DeliveryStatus=>DeliveryResult switch
    {
        1=>"전달 성공 ×2", -1=>"가로챔 ×0.5", -2=>"빗나감 ×0.5",
        _=>DeliveryItem>=0?Items[DeliveryItem]+" 전달 대기":"첫 지급품 대기"
    };
    public void BeginDelivery(int item)
    {
        if(Phase==Phase.Fight && Sworn(Oath.Delivery) && DeliveryItem<0 &&
            (uint)item<Items.Length && !Hostile(item))DeliveryItem=item;
    }
    public void MissDelivery(int item)
    {
        if(item>=0 && item==DeliveryItem && DeliveryResult==0)DeliveryResult=-2;
    }
    int MatchOdds(Fighter f,int quote)
    {
        if(Series && !MoreBouts && Has(Perk.AllInPermit))quote=Math.Min(4000,quote+2);
        if(Paper==Forgery.Blood)quote=Math.Max(1,(quote*8+5)/10);
        if(f==null || f!=Pick || Phase!=Phase.Fight)return quote;
        ref var w=ref wagers[f.Kind];
        long value=quote;
        if(w.MiracleUsed)value=value*3/2;
        if(w.BeastHunted)value=value*3/2;
        if(DeliveryResult!=0)value=DeliveryResult>0?value*2:value/2;
        return (int)Math.Clamp(value,1,4000);
    }

    // The card that carries the repeat seal, and the fighter signed to the house.
    public int SealCard { get; private set; } = -1;
    public int Signed { get; private set; } = -1;
    public string SignedName { get; private set; }
    public int SignedPicks { get; private set; }
    public int SignedWins=>Math.Max(0,SignedPicks-(Phase==Phase.Fight && SignedTo(Pick)?1:0));
    public bool SignedTo(Fighter f) => f!=null && Signed==f.Kind && SignedName==f.Name;

    // Why this fighter cannot be backed under the clauses in force, or null.
    public string BetBlock(Fighter f)
    {
        if(f==null || !RestrictedPick) return null;
        int rank=Match.PowerRank(f);
        if(TiedBand)
        {
            // Preserve displayed ties unless they remove every legal pick.
            // LINQ's stable order breaks ties in the original seat order.
            int seat=Array.IndexOf(Match.Fighters.OrderByDescending(g=>g.Power).ToArray(),f)+1;
            return InBand(seat)?null:"공동 순위로 대상이 없어 표시된 좌석만 지목할 수 있어";
        }
        if(InBand(rank))return null;
        if(!Leashed && !Sworn(Oath.LongShot))return "광인의 계약 · 전투력 1~3위 베팅 금지";
        return Leashed?"목줄 · 첫 경기는 전투력 4~6위만 지목한다":"역배 서약 · 전투력 5위 이하만 지목한다";
    }
    public (int Min,int Max) PickBand=>Leashed?(4,6):Sworn(Oath.LongShot)?(5,8):(4,8);
    bool InBand(int rank) => rank>=PickBand.Min && rank<=PickBand.Max;
    public bool RestrictedPick => Leashed || Sworn(Oath.LongShot) || Paper==Forgery.Mad;
    public bool TiedBand => RestrictedPick && !Match.Fighters.Any(f=>InBand(Match.PowerRank(f)));

    public const int DoomTicks=720;
    public bool Doomed => Phase==Phase.Fight && Pick is {} p && Match.CurrentTick<wagers[p.Kind].DoomUntil;
    // A pot this large turns the nearest three on the pick, once a match.
    public int DoomLine => Math.Max(Principal/2,120);
    public Action OnDoom;
    void Lean()
    {
        var p=Pick;
        if(p==null || Match.Done) return;
        if(!p.Alive) return;
        int now=Match.CurrentTick;
        // Back from the lip within three seconds.
        float r=(p.Pos/Battle.ArenaBounds).LengthSquared();
        int edge=wagers[p.Kind].EdgeTick;
        if(r>=.81f) wagers[p.Kind].EdgeTick=now;
        else if(edge>0 && now-edge>180) wagers[p.Kind].EdgeTick=0;
        else if(edge>0 && r<.64f)
        {
            wagers[p.Kind].EdgeTick=0;
            Fire(p,"생환",null,id=>id==Return);
        }
    }

    // Orders given at the gate: bottles, clauses and curses that change the day.
    void OpenGate(Fighter pick)
    {
        if(Cards.Contains(Plank)) Match.Give(pick,Battle.PlankOrder);
        FinishGate();
        // The cooked ledger and the rolled-over debt grow with every match.
        if(Cards.Contains(Ledger)) Owe((Due*3+99)/100,"장부 조작");
    }

    // The wager: a share of the purse, and tiers measured against this pact's debt.
    static int Step5(long gold) => (int)Math.Min(int.MaxValue/2,(gold+StakeStep-1)/StakeStep*StakeStep);
}

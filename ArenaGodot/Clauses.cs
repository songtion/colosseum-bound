using System;
using System.Linq;

// What the white notes leave for the rest of the run, what the red notes bind
// for one pact, and the two ways a patron can lean on a running match.
public sealed partial class Run
{
    [Flags] public enum Perk
    {
        BigSpender=1, FourthTier=2, Regular=4, Patron=8, BloodBounty=16, Scribe=32, MedalPay=64, Underdog=128,
        Tamer=256, Fans=512, Agitator=1024, Condolence=2048, Keepsake=4096, Tolerance=8192
    }
    public static readonly (Perk Id,string Name,string Gain)[] PerkNotes =
    {
        (Perk.BigSpender,"큰손 대접","카드 ×2·×3 구간이 더 낮은 판돈에서 열린다 (빚의 20%, 45%)"),
        (Perk.FourthTier,"네 번째 구간","판돈이 빚의 120%를 넘으면 카드 ×4"),
        (Perk.Regular,"단골 대접","후원품과 술·도구 값 −30%, 예치 이자 15% · 상한 40G"),
        (Perk.Patron,"단골 진열","매일 첫 다시 뽑기 무료, 지목 선수가 살면 티켓 3장"),
        (Perk.BloodBounty,"선혈 현상금","내 선수의 퍼스트킬 보상 두 배, 남이 따내도 5G"),
        (Perk.Scribe,"전속 기록원","점수판 칭호 하나에 20G"),
        (Perk.MedalPay,"훈장 정산","내 선수가 칭호를 3개 이상 받으면 판 위의 돈 전체에 ×+0.5"),
        (Perk.Underdog,"약자 편애","배당 ×4 이상인 선수를 지목하면 이변 수치 +8"),
        (Perk.Tamer,"조련사 친분","돌발 이변이 두 경기에 한 번꼴로 터지고, 맹수 사냥 보상 두 배"),
        (Perk.Fans,"열성 팬","열기 150에서 열광이 터지고, 열광 중 카드 ×3"),
        (Perk.Agitator,"선동가","부추기기를 한 경기에 두 번 쓴다"),
        (Perk.Condolence,"조의금 규약","지목 선수가 죽어도 판 위의 돈 25%를 건진다"),
        (Perk.Keepsake,"유품 상자","판이 탈 때 가장 컸던 카드 발동 한 번의 값은 남는다"),
        (Perk.Tolerance,"주량","술을 하루에 두 병 마신다")
    };
    public Perk Perks { get; private set; }
    public bool Has(Perk p) => (Perks & p)!=0;

    [Flags] public enum Oath { FirstBlood=1, Unbeaten=2, LongShot=4, BeastNight=8, Bloodbath=16, Rebond=32, Leash=64 }
    public Oath Oaths { get; private set; }
    public bool Sworn(Oath o) => (Oaths & o)!=0;
    // Matches played and picks lost under this pact.
    public int PactMatches { get; private set; }
    public int PactDeaths { get; private set; }
    public bool Leashed => Sworn(Oath.Leash) && PactMatches==0;

    // The card that carries the repeat seal, and the fighter signed to the house.
    public int SealCard { get; private set; } = -1;
    public int Signed { get; private set; } = -1;
    public string SignedName { get; private set; }
    public bool SignedTo(Fighter f) => f!=null && Signed==f.Kind && SignedName==f.Name;

    // Why this fighter cannot be backed under the clauses in force, or null.
    public string BetBlock(Fighter f)
    {
        if(f==null) return null;
        int rank=Match.PowerRank(f);
        if(Leashed && rank is <4 or >6) return "목줄: 첫 경기는 전투력 4~6위만 지목한다";
        if(Sworn(Oath.LongShot) && rank<5) return "역배 서약: 전투력 5위 이하만 지목한다";
        return null;
    }

    // The patron goads the pick: ten seconds of doubled cards, and harder blows taken.
    public const int GoadTicks=600, DoomTicks=720;
    public int GoadsLeft => Phase==Phase.Fight && Pick is {Alive:true} p ? (Has(Perk.Agitator)?2:1)-wagers[p.Kind].Goads : 0;
    public bool Goading => Phase==Phase.Fight && Pick is {} p && Match.CurrentTick<wagers[p.Kind].GoadUntil;
    public bool Doomed => Phase==Phase.Fight && Pick is {} p && Match.CurrentTick<wagers[p.Kind].DoomUntil;
    public bool CanGoad => GoadsLeft>0 && !Goading && !Match.Done;
    public bool Goad()
    {
        if(!CanGoad) return false;
        var p=Pick;
        Match.Give(p,Battle.GoadOrder);
        wagers[p.Kind].Goads++;
        wagers[p.Kind].GoadUntil=Match.CurrentTick+GoadTicks;
        return true;
    }
    // A pot this large turns the nearest three on the pick, once a match.
    public int DoomLine => Math.Max(Principal/2,120);
    public Action OnDoom;
    bool giftDue;
    void Lean()
    {
        var p=Pick;
        if(p==null || Match.Done) return;
        if(giftDue)
        {
            giftDue=false;
            var any=Match.Fighters.Find(f=>f.Alive);
            if(any!=null) Match.Give(any,Battle.GiftOrder);
        }
        if(!p.Alive) return;
        int now=Match.CurrentTick;
        if(!wagers[p.Kind].Doomed && Pot>DoomLine)
        {
            wagers[p.Kind].Doomed=true;
            wagers[p.Kind].DoomUntil=now+DoomTicks;
            Match.Give(p,Battle.MarkBig);
            OnDoom?.Invoke();
        }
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
        int shift=GoalShift+(Sworn(Oath.Bloodbath)?-1:0);
        if(shift<0) Match.Give(pick,Battle.FewerOrder);
        else if(shift>0) Match.Give(pick,Battle.MoreOrder);
        if(Sworn(Oath.BeastNight)) Match.Give(pick,Battle.StirOrder+(int)Battle.HazardKind.Beast);
        else if(Match.Incident==null && (Stirred || (Has(Perk.Tamer) &&
            new Random(unchecked(seed*13+Match.Day*0x45d9f3b)).Next(2)==0))) Match.Give(pick,Battle.StirOrder);
        // The cooked ledger and the rolled-over debt grow with every match.
        if(Cards.Contains(Ledger)) Owe((Due*3+99)/100,"장부 조작");
        if(Sworn(Oath.Rebond)) Owe((Due*12+99)/100,"되빚");
    }

    // The wager: a share of the purse, and tiers measured against this pact's debt.
    static int Step5(long gold) => (int)Math.Min(int.MaxValue/2,(gold+StakeStep-1)/StakeStep*StakeStep);
    public int MaxTier => Has(Perk.FourthTier)?4:3;
    public int TierFloorOf(int tier) => tier<=1 ? 0 : Step5((long)Principal*(tier switch
    {
        2=>Has(Perk.BigSpender)?20:25, 3=>Has(Perk.BigSpender)?45:60, _=>120
    })/100);
    public int TierAt(int stake)
    {
        int t=1;
        while(t<MaxTier && stake>=TierFloorOf(t+1)) t++;
        return t;
    }
}

using System;

// The whole arena feeds one crowd gauge. When it fills, a short frenzy doubles
// every card payment. It runs on the battle clock, so a reload keeps its place.
public sealed partial class Run
{
    public const int HypeFull=200, FrenzyTicks=300, HypeDecayTicks=30, HornStart=100;
    int hype, hypeTick;
    public int FrenzyUntil { get; private set; }
    public bool Frenzy => Match.CurrentTick<FrenzyUntil;
    public int Hype => Frenzy ? HypeFull :
        Math.Max(0,hype-Math.Max(0,Match.CurrentTick-hypeTick)/HypeDecayTicks);
    public Action OnFrenzy;
    public Action<Battle.Hazard,bool> OnHazard;

    public static int HypeOf(string key) => key switch
    {
        "정타"=>1, "스킬"=>2, "회피"=>3, "상태이상"=>4, "패링"=>5,
        "패시브"=>15, "돌발 이벤트"=>15, "처치"=>20, "낙사"=>30, _=>0
    };

    void Cheer(string key)
    {
        int gain=HypeOf(key);
        if(gain==0 || Phase!=Phase.Fight || Frenzy) return;
        int now=Match.CurrentTick;
        hype=Hype+gain;
        hypeTick=now;
        if(hype<HypeFull) return;
        hype=0;
        FrenzyUntil=now+FrenzyTicks;
        hypeTick=FrenzyUntil;
        OnFrenzy?.Invoke();
    }

    public const int BeastBounty=30;
    public Action<Beast,Fighter,int,string> OnBeast;
    // The animal's blows cheer the crowd; the backed fighter who fells it earns a bounty.
    void BeastEvent(Beast m,Fighter f,int amount,string key)
    {
        OnBeast?.Invoke(m,f,amount,key);
        if(key=="쓰러짐")
        {
            Cheer("처치");
            if(f!=null && f.Alive && Bets.Contains(f))
                Pay(f,"맹수 사냥",BeastBounty,0,terms:$"{m.Name} 사냥 {BeastBounty}G");
        }
        else if(key=="맞음")Cheer("정타");
    }
    void Incident(Battle.Hazard h,bool strike)
    {
        if(strike) Cheer("돌발 이벤트");
        OnHazard?.Invoke(h,strike);
    }
}

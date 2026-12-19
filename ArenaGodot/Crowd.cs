using System;

// The whole arena feeds one crowd gauge. When it fills, a short frenzy doubles
// every card payment. It runs on the battle clock, so a reload keeps its place.
public sealed partial class Run
{
    public const int HypeFull=200, FrenzyTicks=300, HypeDecayTicks=30, HornStart=100;
    int hype, hypeTick;
    public int FrenzyUntil { get; private set; }
    public bool Frenzy => Match.CurrentTick<FrenzyUntil;
    public int HypeGoal => Has(Perk.Fans) ? 150 : HypeFull;
    public int Hype => Frenzy ? HypeFull :
        Math.Max(0,hype-Math.Max(0,Match.CurrentTick-hypeTick)/HypeDecayTicks);
    public Action OnFrenzy;
    public Action<Battle.Hazard,bool> OnHazard;

    public static int HypeOf(string key) => key switch
    {
        "정타"=>1, "스킬"=>2, "회피"=>3, "상태이상"=>4, "패링"=>5,
        "패시브"=>15, "돌발 이벤트"=>15, "처치"=>20, "낙사"=>30,
        "선취점"=>10, "퍼스트킬"=>60, "거인 사냥"=>30, "줍기"=>3, "꽃다발"=>80, _=>0
    };

    void Cheer(string key,int value=0)
    {
        int gain=key=="연속 처치" ? (value>=3?60:30) : key=="함정" && value==26 ? 80 : HypeOf(key);
        if(gain==0 || Phase!=Phase.Fight || Frenzy) return;
        hype=Hype+gain;
        hypeTick=Match.CurrentTick;
        if(hype>=HypeGoal) Ignite();
    }
    // The stands go wild: cards pay double for a while and gifts rain down.
    void Ignite()
    {
        if(Frenzy || Phase!=Phase.Fight) return;
        hype=0;
        FrenzyUntil=Match.CurrentTick+FrenzyTicks+(Trumpet?180:0);
        hypeTick=FrenzyUntil;
        giftDue=true;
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
            if(f!=null && f.Alive && Bets.Contains(f) && BeastRate>0)
                Pay(f,"맹수 사냥",BeastBounty*BeastRate,0,terms:$"{m.Name} 사냥 {BeastBounty*BeastRate}G");
        }
        else if(key=="맞음")Cheer("정타");
    }
    void Incident(Battle.Hazard h,bool strike)
    {
        if(strike)
        {
            Cheer("돌발 이벤트");
            Fire(Pick,"난장판",null,id=>id==Mayhem);
        }
        OnHazard?.Invoke(h,strike);
    }
}

using System;
using System.Linq;

public sealed partial class Run
{
    public static bool SharedBottle(int id)=>id is Bomb or Truce or Riot;
    public bool BottleClosed { get; private set; }
    public bool BottleOwner { get; private set; }
    public int BottleCost { get; private set; }
    public int BottlePaid { get; private set; }
    bool needsBallot,gatePrepared;

    // Only direct combat awards run through MatchMult. Survival and board awards do not.
    string CombatDrinkBlock=>Cards.Any(CombatPayout)?null:"전투 중 수당을 받는 카드가 없다";

    // Multiple copies of the same contract affect the arena only once. A forced beast
    // takes precedence over a natural incident or an incident drawn by a tamer.
    public enum EventPlan { None, Random, Beast }
    public readonly record struct Gate(int Goal,EventPlan Incident,int Royal=0)
    {
        public static Gate Merge(Gate a,Gate b)
        {
            int royal=Math.Max(a.Royal,b.Royal);
            return new(royal==1?1:Math.Min(a.Goal,b.Goal),
                royal!=0?EventPlan.None:(EventPlan)Math.Max((int)a.Incident,(int)b.Incident),royal);
        }
        public string Block(int id)=>id switch
        {
            Bomb or Truce when Royal==1=>"황제의 명령으로 한 명만 살아 나간다",
            Riot when Royal!=0=>"특별전에는 돌발 이변이 없다",
            Bomb when Goal<=1=>"이미 한 명만 살아 나간다",
            Truce when Goal>=4=>"이미 네 명이 살아 나간다",
            Riot when Incident!=EventPlan.None=>"오늘은 이미 이변이 잡혀 있다",
            _=>null
        };
    }
    public Gate ContractGate
    {
        get
        {
            int goal=Math.Max(1,Match.OpeningGoal-(Sworn(Oath.Bloodbath)?1:0));
            if(Match.Royal!=0)return new(Match.Royal==1?1:goal,EventPlan.None,Match.Royal);
            bool tamer=Match.Day>=2 && Has(Perk.Tamer) && new Random(unchecked(seed*13+Match.Day*0x45d9f3b)).Next(2)==0;
            return new(goal,Sworn(Oath.BeastNight) || tamer?EventPlan.Beast:
                Match.Incident!=null?EventPlan.Random:EventPlan.None);
        }
    }
    void ApplyGoal(int goal)
    {
        if(Match.Goal==goal)return;
        // These absolute orders replay the contract followed by the chosen bottle.
        int order=(goal-Match.OpeningGoal) switch
        {
            -2=>Battle.TwoFewerOrder, -1=>Battle.FewerOrder, 0=>Battle.ResetGoalOrder,
            1=>Battle.MoreOrder, _=>throw new ArgumentOutOfRangeException(nameof(goal))
        };
        Match.Apply(Match.Fighters[0].Kind,order);
    }
    void ApplyRiot()
    {
        int kind=1+new Random(unchecked(Match.Capture().Seed*29+Match.Day*0x2c1b3c6d)).Next(7);
        Match.Apply(Match.Fighters[0].Kind,Battle.StirOrder+kind);
    }
    public void PrepareGate(Gate gate)
    {
        if(Phase!=Phase.Betting || gatePrepared || BottleClosed)return;
        gatePrepared=true;
        if(Match.Royal!=0)gate=new Gate(Match.Royal==1?1:gate.Goal,EventPlan.None,Match.Royal);
        ApplyGoal(gate.Goal);
        if(gate.Incident==EventPlan.Beast)
            Match.Apply(Match.Fighters[0].Kind,Battle.StirOrder+(int)Battle.HazardKind.Beast);
        else if(gate.Incident==EventPlan.Random && Match.Incident==null)
            Match.Apply(Match.Fighters[0].Kind,Battle.StirOrder);

        // A legacy betting save may already have drunk a bottle before orders were recorded.
        if(GoalShift!=0 || Stirred)
        {
            if(gate.Block(GoalShift<0?Bomb:Truce)!=null)GoalShift=0;
            ApplyGoal(gate.Goal+GoalShift);
            if(gate.Royal!=0)Stirred=false;
            if(Stirred && Match.Incident==null)ApplyRiot();
            BottleClosed=true;
        }
    }
    string SharedBlock(int id)
    {
        if(GoalShift!=0 || Stirred)return "오늘 공용주 선택은 끝났다";
        var gate=gatePrepared ? new Gate(Match.Goal,Match.Incident==null?EventPlan.None:EventPlan.Random,Match.Royal) : ContractGate;
        return gate.Block(id) ?? (BottleClosed?"오늘 공용주 선택은 끝났다":Pick!=null?"지목 전에만 공용주를 고를 수 있다":null);
    }
    // -1 means no proposal won. Only the consenting owner supplies a pocket index.
    public bool ResolveBottle(int id=-1,int index=-1)
    {
        if(Phase!=Phase.Betting || BottleClosed)return false;
        if(!gatePrepared)PrepareGate(ContractGate);
        if(BottleClosed)return false;
        if(id!=-1)
        {
            if(!SharedBottle(id) || SharedBlock(id)!=null)return false;
            if(index>=0)
            {
                if(index>=Pocket.Count || Pocket[index]!=id || GoodBlock(index)!=null)return false;
                BottleCost=PocketPrice(index);
                BottleOwner=true;
                Drinks++;
                RemoveGood(index);
            }
            if(id==Riot){Stirred=true;ApplyRiot();}
            else {GoalShift=id==Bomb?-1:1;ApplyGoal(Match.Goal+GoalShift);}
        }
        BottleClosed=true;
        return true;
    }
    void FinishGate()
    {
        if(!BottleClosed)ResolveBottle();
    }
    void ClearBottle()
    {
        BottleClosed=BottleOwner=gatePrepared=false;
        BottleCost=BottlePaid=0;
    }

    public static int BombBonus(int finalGoal)=>finalGoal switch{3=>5,2=>10,1=>25,_=>0};
    static int PriceHalves(int finalGoal)=>finalGoal switch{3=>3,2=>4,1=>6,_=>0};
    public static int BombReward(int finalGoal,int cost)=>BombBonus(finalGoal)+cost*PriceHalves(finalGoal)/2;
    public int BottleReward=>GoalShift<0?BombReward(Match.Goal,BottleOwner?BottleCost:0):0;
    public string BottleDetail=>GoalShift>=0?"":!BottleOwner?$"폭탄주 적중 +{BombBonus(Match.Goal)}G":
        $"폭탄주 적중 {BombBonus(Match.Goal)}G + 병값 {BottleCost}G ×{PriceHalves(Match.Goal)/2m:0.#} (버림) = {BottleReward}G";
    public void SettleBottle(Fighter pick)
    {
        if(Phase!=Phase.Result || pick==null || pick!=Pick || !pick.Alive || BottlePaid!=0)return;
        BottlePaid=Math.Min(BottleReward,int.MaxValue-Gold);
        if(BottlePaid<=0)return;
        // The purchase was booked once at the machine. No further price, odds,
        // insurance or card multiplier belongs to this separate cash payment.
        Gold+=BottlePaid;
        Actions+=BottlePaid;
        OnPayment?.Invoke(new(pick,"폭탄주",BottlePaid,1,0,BottlePaid){Expression=BottleDetail});
    }
    public string GoodOffer(int id)
    {
        if(id!=Bomb)return Goods[id].Detail+(SharedBottle(id)?"  ·  지목 전 선택":Goods[id].Anytime?"":"  ·  베팅 화면에서 사용");
        int cost=GoodCost(id);
        return $"폭탄주 {cost}G · 생존 1명 감소 · 배당 유지 · 적중 시 병값 포함 수령액 "+
            $"4→3명 {BombReward(3,cost)}G / 3→2명 {BombReward(2,cost)}G / 2→1명 {BombReward(1,cost)}G";
    }
}

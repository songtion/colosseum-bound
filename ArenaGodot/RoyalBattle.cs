using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

public sealed partial class Fighter
{
    public int FirstDay { get; private set; }
    public int PersonId => FirstDay*8+Kind;
    public int Relic { get; internal set; }=-1;
    internal int RelicUntil;
    public bool Pressured { get; internal set; }

    internal void EnterPlan(int day,int royal,bool pressured,int seed)
    {
        if(!Returning)FirstDay=day;
        Pressured=pressured;
        if(royal==2) _entryHp=Hp=Math.Min(Hp,Math.Max(1,MaxHp*3/10));
        if(royal==5) Coating=new Random(unchecked(seed ^ day*0x3798bc5 ^ Kind*0x156f103)).Next(Elements.Length);
        if(pressured || royal==2)PriceStats();
    }
    int ModifiedDefense(int defense)
    {
        int percent=(Pressured?20:0)+(Relic==Battle.RelicStart+6?20:0);
        return percent==0 ? defense : defense-(Math.Abs(defense)*percent+50)/100;
    }
}

// A command belongs to one specific future match. Store the history alongside
// the pickup timeline so a restore can rebuild every previous roster as well.
public sealed partial class Battle
{
    public sealed record DayPlan(int Day,int Royal,int Freed,int Bribe,int Target,int Coerced);
    readonly List<DayPlan> _plans=new();
    readonly string[] _fallenNames=new string[8];
    internal string RelicOwner(int item)=>IsRelic(item)?_fallenNames[item-RelicStart]:null;
    public int Royal { get; private set; }
    public int Bribed { get; private set; }=-1;
    public int BribeTarget { get; private set; }=-1;
    public int Coerced { get; private set; }=-1;
    public readonly int[] DeathTicks=new int[8];
    int _freed=-1,_grudge=-1;
    bool _timedRelic;
    public float FloorScale=>Royal!=6 ? 1 : _ticks>=960 ? .8f : _ticks>=480 ? .9f : 1;

    static bool LegalPlan(DayPlan p) => p is {Day:>=2 and <=MaxReplayBouts,Royal:>=0 and <=6,
        Freed:>=-1 and <8, Bribe:>=-1 and <8, Target:>=-1 and <8, Coerced:>=-1 and <8}
        && (p.Bribe==-1 ? p.Target==-1 : p.Target>=0 && p.Bribe!=p.Target)
        && (p.Freed<0 || (p.Freed!=p.Bribe && p.Freed!=p.Target && p.Freed!=p.Coerced))
        && (p.Coerced<0 || p.Coerced!=p.Bribe);

    public void PlanDay(int royal,int freed,int bribe,int target,int coerced)
    {
        var plan=new DayPlan(Day+1,royal,freed,bribe,bribe<0?-1:target,coerced);
        if(!LegalPlan(plan))throw new ArgumentException("Invalid match plan");
        _plans.RemoveAll(p=>p.Day==Day+1);
        if(royal>0 || freed>=0 || bribe>=0 || coerced>=0)_plans.Add(plan);
    }

    void ReadPlans(State s)
    {
        if(s.Plans is {Length:>MaxReplayBouts} || s.OrderVersion is <0 or >1)throw new InvalidDataException("Invalid match timeline");
        if(s.Plans==null)return;
        int last=1;
        foreach(var p in s.Plans)
        {
            if(!LegalPlan(p) || p.Day<=last || p.Day>s.Day+1)throw new InvalidDataException("Invalid match plan");
            _plans.Add(p);
            last=p.Day;
        }
    }
    void BeginPlan()
    {
        Array.Fill(DeathTicks,-1);
        _echoes.Clear();
        _timedRelic=false;
        _grudge=-1;
        var plan=_plans.Find(p=>p.Day==Day);
        Royal=plan?.Royal??0;
        _freed=plan?.Freed??-1;
        Bribed=plan?.Bribe??-1;
        BribeTarget=plan?.Target??-1;
        Coerced=plan?.Coerced??-1;
    }
    Fighter OrderedTarget(Fighter f)
    {
        if(f.Kind!=Bribed || _ticks>360)return null;
        int kind=_grudge>=0?_grudge:BribeTarget;
        return Fighters.Find(g=>g.Alive && g.Kind==kind && g!=f);
    }
    void TickPlan()
    {
        if(_ticks==1 && Royal==2)
            foreach(var f in Fighters)TriggerPassive(f);
        if(_ticks==361 && (Bribed>=0 || Coerced>=0))
            foreach(var f in Fighters)
            {
                f.Pressured=false;
                if(f.Kind==Bribed && f.Personality!="집요함")f.Think=0;
            }
        if(Royal==6 && _ticks is 480 or 960)
        {
            Drops.RemoveAll(d=>(d.Pos/ArenaEdge).LengthSquared()>1);
            // If several fighters lose the floor on the same tick, those
            // furthest from safety fall first. Stop at the advertised cutoff.
            var edge=ArenaEdge;
            var outside=Fighters.FindAll(f=>f.Alive && (f.Pos/edge).LengthSquared()>1);
            outside.Sort((a,b)=>(b.Pos/edge).LengthSquared().CompareTo((a.Pos/edge).LengthSquared()));
            foreach(var f in outside)
            {
                if(Done){Bound(f);continue;}
                // A recent shove gets priority. Without one the opponent
                // contesting the nearest space gets the arena's kill.
                Fighter source=null;
                foreach(var enemy in Fighters)
                    if(enemy!=f && enemy.Alive && Time-f.Received[enemy.Kind]<=5 &&
                        (source==null || f.HitOrder[enemy.Kind]>f.HitOrder[source.Kind]))source=enemy;
                source??=NearestOther(f);
                f.Fallen=true;
                f.Hp=0;
                --Alive;
                CreditKill(source,f);
            }
            if(Done)return;
        }
        if(!_timedRelic)return;
        foreach(var f in Fighters)
            if(f.RelicUntil>0 && _ticks>=f.RelicUntil){f.Relic=-1;f.RelicUntil=0;}
        for(int i=_echoes.Count-1;i>=0 && !Done;i--)
        {
            var e=_echoes[i];
            if(_ticks<e.At)continue;
            _echoes.RemoveAt(i);
            OnEvent?.Invoke(e.Source,e.Source,"주문 잔향",e.Power);
            foreach(var other in Fighters)
            {
                if(Done)break;
                if(other.Alive && other!=e.Source && Vector2.DistanceSquared(other.Pos,e.Place)<=2.1f*2.1f)
                    Damage(e.Source,other,e.Power,relic:true);
            }
        }
    }

    public const int RelicStart=27;
    public static bool IsRelic(int item)=>item>=RelicStart && item<ItemKinds;
    public bool CanReceive(Fighter f,int item)=>!Done && f is { Alive:true } && item is >=0 and <OrderKinds &&
        (item>=ItemKinds || Royal!=4) && (!IsRelic(item) || f.Relic<0);
    readonly record struct SpellEcho(Fighter Source,int At,Vector2 Place,int Power);
    readonly List<SpellEcho> _echoes=new();
    void ArmEcho(Fighter f,Fighter g,int damage)
    {
        _timedRelic=true;
        f.RelicUntil=_ticks+12;
        _echoes.Add(new(f,f.RelicUntil,g.Pos,Math.Max(1,(damage+1)/2)));
        OnEvent?.Invoke(f,g,"유리 눈",0);
    }
    void TakeRelic(Fighter f,int item)
    {
        f.Relic=item;
        f.RelicUntil=0;
        OnEvent?.Invoke(f,f,"후원품",item);
        Fighter enemy=f.Target is {Alive:true}?f.Target:NearestOther(f);
        switch(item-RelicStart)
        {
            case 0:
                if(enemy==null)return;
                var facing=enemy.Target is {Alive:true} other ? other.Pos-enemy.Pos : f.Pos-enemy.Pos;
                var landing=enemy.Pos-Unit(facing)*1.45f;
                if((landing/ArenaEdge).LengthSquared()>.98f)return; // one dodge instead
                f.Relic=-1;
                f.Pos=landing;
                f.Push=f.Velocity=default;
                f.Target=enemy;
                OnEvent?.Invoke(f,enemy,"그림자 이동",0);
                break;
            case 1:
            case 6:
                _timedRelic=true;
                f.RelicUntil=_ticks+240;
                break;
            case 2:
                if(enemy!=null)RelicSlash(f,Unit(enemy.Pos-f.Pos),true);
                break;
            case 3:
                f.Relic=-1;
                // This branch can also replay without a Game or a renderer.
                int nearest=-1;
                float dist=6*6;
                for(int i=0;i<Drops.Count;i++)
                {
                    if(Drops[i].Kind==0)continue;
                    float d=Vector2.DistanceSquared(Drops[i].Pos,f.Pos);
                    if(d<dist){nearest=i;dist=d;}
                }
                if(nearest>=0)
                {
                    Drops[nearest]=Drops[nearest] with {Pos=f.Pos,Born=_ticks-30};
                    OnEvent?.Invoke(f,f,"잠금쇠",1);
                }
                else OnEvent?.Invoke(f,f,"잠금쇠",0);
                break;
        }
    }
    void RelicSlash(Fighter f,Vector2 dir,bool spear)
    {
        f.Relic=-1;
        OnEvent?.Invoke(f,f.Target??f,spear?"유품 찌르기":"유품 검기",0);
        foreach(var enemy in Fighters)
        {
            if(Done)break;
            if(!enemy.Alive || enemy==f)continue;
            var delta=enemy.Pos-f.Pos;
            float along=Vector2.Dot(delta,dir);
            if(along<=0 || along>(spear?6.6f:5.5f) ||
                Math.Abs(Vector2.Dot(delta,Across(dir)))>(spear?1.15f:1.55f))continue;
            int damage=(int)MathF.Round(f.Attack*(spear?1.55f:1.05f)*(1-.01f*enemy.Defense));
            Damage(f,enemy,damage,relic:true);
        }
    }
}

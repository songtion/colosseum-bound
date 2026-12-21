using System;
using System.Linq;
using System.Numerics;

public sealed partial class Battle
{
    // A gift can assign kill credit to the nearest fighter. Only that knockback
    // lacks the direct-finisher bonus. Do not change the kill event or RNG.
    internal bool GiftPush { get; private set; }
    void PushByGift(Fighter by,Fighter target,float force)
    {
        GiftPush=true;
        try { Knockback(by,target,Unit(target.Pos),force); }
        finally { GiftPush=false; }
    }
}

public sealed partial class Run
{
    const int Triple=0,Smoke=1,Mirror=4,Resonance=8,Abyss=10,Grail=11,SecondHeart=12;
    // Value state travels with the wager, including fractional G and unused marks.
    public struct Milestones
    {
        public int Blows {get;set;}
        public int EchoHits {get;set;}
        public int Hurt {get;set;}
        public bool Fast {get;set;}
        public int Dodge {get;set;}
        public bool Guard {get;set;}
        public int Cast {get;set;}
        public int Mana {get;set;}
        public int Revenge {get;set;}
        public int Plague {get;set;}
        public int Spread {get;set;}
        public int Collected {get;set;}
        public int OtherFalls {get;set;}
        public int Danger {get;set;}
        public bool Awakened {get;set;}
        public bool Saved {get;set;}
        // Independent twentieths for each card with a fractional rate.
        public long Fractions {get;set;}
        internal bool Valid => Blows is >=0 and <=1000000 && EchoHits is 0 or 1 && Hurt>=0 && Hurt<(Fast?4:5) &&
            Dodge is >=0 and <=1000000 && Cast is >=0 and <=1000000 && Mana is >=0 and <=1000000 &&
            (uint)(Revenge|Plague|Spread|Collected)<256 && (Plague&Spread)==0 && ((Plague|Spread)&Collected)==0 &&
            Danger is >=0 and <=2 && OtherFalls is >=0 and <=8 && Fractions is >=0 and <(1L<<35);
    }
    public static bool HasMilestone(int id)=>id is Triple or Pain or Mirror or Smoke or Resonance or Grail or Abyss or Narrow;
    static int FractionShift(int id)=>id switch {Pain=>0,Mirror=>5,Smoke=>10,Resonance=>15,Grail=>20,Abyss=>25,Narrow=>30,_=>-1};
    int AwardAmount(int id,int level,int units,ref Milestones m)
    {
        int shift=FractionShift(id);
        long unit=(long)Stake*LevelRate(level)*(TwinCard==id?2:1);
        long prior=shift<0?0:(m.Fractions>>shift)&31;
        if(unit>int.MaxValue*20L/units)return int.MaxValue;
        long total=unit*units+prior;
        if(shift>=0)m.Fractions=(m.Fractions&~(31L<<shift))|((total%20)<<shift);
        return (int)Math.Min(int.MaxValue,total/20);
    }

    // This runs just once per real event or conversion, before copy/boosts.
    // No combat events are emitted by a milestone.
    void AdvanceBuild(Fighter f,Fighter enemy,string key,Func<int,bool> matches,int source,Span<int> bonus)
    {
        ref var w=ref wagers[f.Kind];
        var m=w.Build;
        int bit=enemy==null?0:1<<enemy.Kind;
        int target=-1,units=0;
        bool real=source<0;
        if(m.Awakened && f.Hp*5<=f.MaxHp)m.Saved=true;
        if(real && key=="패시브" && Cards.Contains(SecondHeart))
        {
            m.Awakened=true;
            if(f.Hp*5<=f.MaxHp)m.Saved=true;
        }
        if(real && key=="정타")
        {
            if(enemy!=null && enemy!=f && InCliffZone(enemy) && Slot(Abyss) is >=0 and var cliff)
                bonus[cliff]=AwardAmount(Abyss,CardLevels[cliff],8,ref m);
            if(Cards.Contains(Acrobat) && matches(Acrobat))m.Guard=true;
            if((m.Revenge&bit)!=0)
            {
                m.Revenge&=~bit;
                int count=1;
                if(Cards.Contains(CounterJackpot) && matches(CounterJackpot) && m.Revenge!=0)
                {
                    m.Revenge&=m.Revenge-1;
                    count++;
                }
                int slot=Slot(Mirror);
                if(slot>=0)bonus[slot]=AwardAmount(Mirror,CardLevels[slot],12*count,ref m);
            }
        }
        if(real && key is ("피격" or "위기") && Slot(Narrow) is >=0 and var risk)
        {
            int tier=f.Hp*10<=f.MaxHp*4?2:f.Hp*10<=f.MaxHp*7?1:0;
            if(tier>m.Danger)
            {
                int paid=m.Danger==1?10:0;
                bonus[risk]=AwardAmount(Narrow,CardLevels[risk],(tier==2?30:10)-paid,ref m);
                m.Danger=tier;
            }
        }
        switch(key)
        {
            case "정타" when Cards.Contains(Triple):
                if(!real)
                {
                    if(source is not (Image or Shadow) || ++m.EchoHits<2)break;
                    m.EchoHits=0;
                }
                if(++m.Blows%12==0){target=Triple;units=20*(m.Blows/12);}
                break;
            case "피격" when real:
                if(m.Guard)m.Guard=false;else m.Dodge=0;
                if(++m.Hurt>=(m.Fast?4:5))
                {
                    bool danger=f.Hp*100<=f.MaxHp*35;
                    m.Hurt=0;m.Fast=danger && Cards.Contains(Steel);
                    target=Pain;units=danger?30:10;
                }
                break;
            case "회피" when real:
                target=Smoke;units=(++m.Dodge) switch {1=>5,2=>15,_=>40};
                break;
            case "패링" when real && Cards.Contains(Mirror):
                m.Revenge|=bit;
                break;
            case "스킬" when real:
                target=Resonance;
                units=(++m.Cast%3==0?20*(m.Cast/3):0)+10*(m.Mana/3);
                m.Mana%=3;
                break;
            case "스킬" when source==Spellblade:
                m.Mana++;
                break;
            case "상태이상" when real && enemy!=f && Cards.Contains(Grail) && (m.Collected&bit)==0:
                m.Plague|=bit;m.Spread&=~bit;
                break;
            case "처치" when real:
                m.Revenge&=~bit;
                if(((m.Plague|m.Spread)&bit)==0)break;
                bool direct=(m.Plague&bit)!=0;
                m.Plague&=~bit;m.Spread&=~bit;m.Collected|=bit;
                target=Grail;units=30;
                if(direct && Cards.Contains(Wake))
                {
                    int skip=m.Plague|m.Spread|m.Collected;
                    var next=Match.Fighters.Where(g=>g!=f && g.Alive && (skip&(1<<g.Kind))==0)
                        .MinBy(g=>Vector2.DistanceSquared(g.Pos,enemy.Pos));
                    if(next!=null)m.Spread|=1<<next.Kind;
                }
                break;
            case "낙사" when real && !Match.GiftPush:
                target=Abyss;units=20*(4+m.OtherFalls);m.OtherFalls=0;
                break;
            case "낙사" when real:
                target=Abyss;units=20;
                break;
            case "구경값" when real:
                target=Abyss;units=20;
                if(Cards.Contains(Gawk))m.OtherFalls++;
                break;
        }
        if(units>0 && Slot(target) is >=0 and var i)
            bonus[i]=AwardAmount(target,CardLevels[i],units,ref m);
        w.Build=m;
    }
    internal static bool InCliffZone(Fighter f)=>(f.Pos/Battle.ArenaBounds).LengthSquared()>=.75f*.75f;
    bool NarrowWin(Fighter f)=>Match.Brink[f.Kind] || Series && (f.Hp*10<=f.MaxHp || wagers[f.Kind].Build.Saved);
    long NarrowPay(Fighter f,int slot)
    {
        if(!NarrowWin(f))return 0;
        var m=wagers[f.Kind].Build;
        return (long)CardValue(slot)+(Series?AwardAmount(Narrow,CardLevels[slot],80,ref m):0);
    }
    public int BuildMarks(Fighter enemy)
    {
        if(!Series || Pick==null || !enemy.Alive)return 0;
        return BuildMarks(enemy.Kind);
    }
    int BuildMarks(int kind)
    {
        var m=wagers[Pick.Kind].Build;
        int bit=1<<kind;
        return ((m.Revenge&bit)!=0?1:0)|(((m.Plague|m.Spread)&bit)!=0?2:0);
    }
    public int DodgeRun=>Pick==null?0:wagers[Pick.Kind].Build.Dodge;
}

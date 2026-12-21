using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

// Ranks among today's fighters, short strength/weakness tags and how well each
// card in the hand suits a fighter. Read-only: nothing here touches the battle.
public partial class Game
{
    static readonly Color RankGood=new("7fdc6a"), RankBad=new("e0584f");
    Fighter[] Field8 => match.Fighters.Where(g=>g.Alive).ToArray();
    // 1 is best. Ties share the better rank.
    int RankOf(Fighter f,Func<Fighter,float> key)
    {
        float v=key(f);
        return 1+Field8.Count(g=>key(g)>v+1e-4f);
    }
    Color RankColor(int rank)=>rank<=2?RankGood:rank>=Field8.Length-1?RankBad:Soft;

    static readonly (string Strong,string Weak,Func<Fighter,float> Key)[] TagStats =
    {
        ("한방","약한 공격",f=>f.Attack),("장사","약골",f=>f.Strength),("날렵","둔함",f=>f.Agility),
        ("영리","우둔",f=>f.Intellect),("단단함","무름",f=>f.Defense),
        ("튼튼","허약",f=>f.MaxHp)
    };
    (string[] Strong,string Weak) Tags(Fighter f)
    {
        int n=Field8.Length;
        var strong=TagStats.Select(t=>(t.Strong,Rank:RankOf(f,t.Key))).Where(t=>t.Rank<=2)
            .OrderBy(t=>t.Rank).Take(2).Select(t=>t.Strong).ToArray();
        var weak=TagStats.Where(t=>t.Weak!="").Select(t=>(t.Weak,Rank:RankOf(f,t.Key))).Where(t=>t.Rank>=n-1)
            .OrderByDescending(t=>t.Rank).Select(t=>t.Weak).FirstOrDefault();
        return (strong,weak);
    }

    // 2 suits well, 1 ordinary, 0 hardly pays.
    int Fit(int card,Fighter f)
    {
        int n=Field8.Length;
        int ByRank(Func<Fighter,float> key)
        {
            int r=RankOf(f,key);
            return r<=Math.Max(1,n/3)?2:r>n-Math.Max(1,n/3)?0:1;
        }
        return card switch
        {
            Run.HighRoller when run.Series=>run.OddsQuarters(f)>=Run.BigPrice?2:0,
            Run.HeadPrice when run.Series=>ByRank(g=>g.Attack*g.Speed),
            Run.AllFunds or Run.Cautious when run.Series=>run.StakeActive(card)?2:0,
            Run.Pain or Run.Steel or Run.Heart or 87 => ByRank(g=>g.Strength),
            Run.Resolve or 83 or 89 => ByRank(g=>g.Parry),
            Run.Image or 84 => ByRank(g=>g.Dodge),
            Run.Shadow or 85 => ByRank(g=>g.Crit),
            Run.Accelerate or Run.Spellblade => ByRank(g=>g.Speed),
            Run.Rampage => ByRank(g=>g.Agility),
            Run.Forbidden => f.Imbued?2:0,
            Run.Archmage => ByRank(g=>g.Intellect),
            Run.Addiction or Run.Echo or 86 or 88 or 90 => ByRank(g=>-g.Cooldown),
            0 => ByRank(g=>g.Speed),
            1 or 14 => ByRank(g=>g.Dodge),
            2 => f.Crit>=.1199f?2:0,
            3 or 9 or 19 => ByRank(g=>g.Attack*g.Speed),
            4 or 15 => ByRank(g=>g.Parry),
            5 => ByRank(g=>g.MaxHp*(100f+g.Defense)),
            6 => run.OddsQuarters(f)>=16?2:0,
            7 => f.Agility>=25?2:0,
            8 => ByRank(g=>-g.Cooldown),
            10 => ByRank(g=>g.Attack),
            11 => f.Imbued?Math.Max(1,ByRank(g=>g.Speed)):0,
            13 => ByRank(g=>g.MoveSpeed),
            16 => f.Imbued && f.WeaponElement is 0 or 3?2:0,
            17 => f.Fire?2:1,
            20 => ByRank(g=>g.Power),
            21 => ByRank(g=>-g.Power),
            _ => 1
        };
    }

    // A stamp in the corner of each card in the hand for the fighter under the mouse.
    void FitStamps(Fighter f)
    {
        for(int i=0;i<run.Cards.Count && i<run.CardCap;i++)
        {
            var r=CardBtn(i);
            int fit=Fit(run.Cards[i],f);
            var c=fit==2?RankGood:fit==0?RankBad:White;
            var m=new V(r.End.X-20,r.Position.Y+20);
            pen.DrawCircle(m,17,new Color(.06f,.04f,.04f,.92f));
            if(fit==0)
            {
                V[] t={m+new V(0,-10),m+new V(10,7),m+new V(-10,7),m+new V(0,-10)};
                pen.DrawPolyline(t,c,3);
            }
            else
            {
                pen.DrawArc(m,11,0,Mathf.Tau,28,c,3);
                if(fit==2)pen.DrawArc(m,5,0,Mathf.Tau,18,c,3);
            }
            pen.DrawArc(m,17,0,Mathf.Tau,32,c,2);
        }
    }
}

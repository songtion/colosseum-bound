using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;

// The result sheet counts the money out step by step: what the cards left on
// the table, each settlement line added to it, the stake joining the pile, and
// last the odds stamped on the sum. A click or Space jumps to the end.
public partial class Game
{
    // Payments made while the gates close, in order. Empty after a restore,
    // in which case the sheet shows the finished count at once.
    readonly List<Run.Payment> settle=new();
    bool settleSkip;
    float settleShake;
    int settleFired;

    void ClearSettle(){settle.Clear();settleSkip=false;settleShake=0;settleFired=0;}

    // Lines that went onto the table at the end (cards, titles, records, pot multiplier).
    List<Run.Payment> PotLines=>settle.Where(p=>p.Pending).ToList();
    // Paid beside the table: interest, upsets, papers.
    List<Run.Payment> SideLines=>settle.Where(p=>!p.Pending && p.Key!="생존").ToList();

    const float SettleStart=.9f, LineGap=.38f;
    float SettleT=>settleSkip || settle.Count==0 ? 99 : resultTime-SettleStart;
    float LinesEnd=>.45f+LineGap*PotLines.Count;
    float SumAt=>LinesEnd+.25f;
    float StampAt=>SumAt+.7f;
    float SettleEnd=>StampAt+1.2f;
    bool Settling=>phase==Phase.Result && SettleT<SettleEnd;
    void SkipSettle(){settleSkip=true;settleShake=0;}

    // Sounds and card lifts as each step arrives.
    void TickSettle(float dt)
    {
        settleShake=Math.Max(0,settleShake-dt);
        if(phase!=Phase.Result || settle.Count==0 || settleSkip)return;
        float t=SettleT;
        var lines=PotLines;
        bool alive=run.Pick is {Alive:true};
        // Steps: 0 opening, 1..n the lines, n+1 the sum, n+2 the stamp.
        while(true)
        {
            int k=settleFired;
            float at=k==0?0:k<=lines.Count?.45f+LineGap*(k-1):k==lines.Count+1?SumAt:k==lines.Count+2?StampAt:float.MaxValue;
            if(t<at)break;
            if(k>=1 && k<=lines.Count)
            {
                var p=lines[k-1];
                if(p.Mask!=0)TriggerCards(p);
                sound.Play(p.Mask!=0?"combo":"gold",1+.05f*k);
            }
            else if(k==lines.Count+1 && alive)sound.Play("select",.8f);
            else if(k==lines.Count+2 && alive)
            {
                sound.Play("metal",.7f);sound.Play("combo",.85f);
                settleShake=.3f;
                Pour(run.Actions+run.Survival);
            }
            settleFired++;
            if(settleFired>lines.Count+2)break;
        }
    }

    static float Ease(float x)=>1-MathF.Pow(1-Math.Clamp(x,0,1),3);

    void DrawSettle(Fighter pick,bool alive)
    {
        float t=SettleT;
        var lines=PotLines;
        var shake=settleShake>0?new V(MathF.Sin(now*90)*7*settleShake/.3f,MathF.Cos(now*77)*4*settleShake/.3f):V.Zero;
        pen.DrawLine(new(270,356),new(1330,356),Bronze,2);
        pen.DrawLine(new(800,366),new(800,438),new Color(Bronze,.6f),1);

        // Left: the table. What the match left on it, then each closing line.
        int interest=Math.Min(run.Actions,run.SavingsQuote), rest=run.Actions-interest;
        if(!alive)
        {
            // The pick fell: the table burns, only papers and interest are left.
            int lost=run.Forfeit;
            float burn=Ease(t/.9f);
            Text("판 위의 돈",300,378,17,Soft,-1);
            var red=new Color(Red,1-.6f*burn);
            Text(lost+"G",770,378,24,red,1,200);
            if(lost>0)
            {
                float w=font.GetStringSize(lost+"G",HorizontalAlignment.Left,-1,24).X;
                pen.DrawLine(new(770-w*burn,380),new(770,380),Red,3);
                for(int i=0;i<10 && burn<1;i++)
                {
                    float sx=770-w*((i*.37f)%1), sy=372-(now*60+i*13)%40*burn;
                    pen.DrawRect(new Rect2(sx,sy,3,3),new Color(1,.5f,.1f,1-burn));
                }
            }
            if(t>.8f)Text("몰수",300,404,16,Red,-1);
            float y=430;
            if(t>1.1f && interest>0){Text($"예치 이자  +{interest}G",300,y,16,Cyan,-1,460);y+=22;}
            if(t>1.3f && rest>0)Text($"죽어도 건진 돈  +{rest}G",300,y,16,Cyan,-1,460);
            Text($"{pick?.Name} 탈락",1060,380,22,Red,0,460);
            if(t>.5f)Text($"판돈 {run.TotalStake}G 몰수",1060,410,18,Red,0,460);
            if(t>1.4f || settle.Count==0)Text("+"+(run.Actions+run.Survival)+"G",1180,478,36,run.Actions>0?Yellow:Soft);
            return;
        }

        int banked=run.BankedPot;
        int added=lines.Sum(p=>p.Gold);
        int start=settle.Count==0?banked:Math.Max(0,banked-added);
        // The running pot: everything shown so far.
        int shown=start;
        int visible=0;
        for(int i=0;i<lines.Count;i++)if(t>=.45f+LineGap*i){shown+=lines[i].Gold;visible++;}
        if(t>=SumAt)shown=banked;
        Text("판 위의 돈",300,374,17,Soft,-1);
        Text(shown+"G",770,374,24,Cyan,1,200);
        Text($"경기 중 카드  {start}G",300,398,15,Soft,-1,330);
        // The last few lines that arrived, newest at the bottom.
        int from=Math.Max(0,visible-2);
        for(int i=from;i<visible;i++)
        {
            var p=lines[i];
            float age=t-(.45f+LineGap*i);
            float y=420+(i-from)*20-8*(1-Ease(age/.25f));
            var c=new Color(p.Key=="판 곱"?Yellow:White,Ease(age/.2f));
            string label=p.Key=="판 곱"?"판 곱":p.Key;
            Text($"+ {label}",300,y,15,c,-1,120);
            Text($"+{p.Gold}G",770,y,15,c,1,140);
        }

        // Right: the stake and the table come together, then the odds land.
        int quarters=run.OddsQuarters(pick);
        string odds=Run.FormatOdds(quarters);
        int sum=(int)Math.Min(int.MaxValue,(long)run.TotalStake+banked);
        float slide=Ease((t-SumAt)/.45f);
        if(t<SumAt)
        {
            Text($"판돈 {run.TotalStake}G",1060,380,20,Yellow,0,460);
            Text($"배당 {odds}",1060,408,17,Soft,0,460);
        }
        else
        {
            // "판돈" from the right, "판 위" from the left, meeting in the middle.
            var o=shake;
            float gap=40*(1-slide);
            Text($"판돈 {run.TotalStake}G",960-gap+o.X,380+o.Y,19,Yellow,1,200);
            Text("+",970+o.X,380+o.Y,19,White);
            Text($"판 위 {banked}G",980+gap+o.X,380+o.Y,19,Cyan,-1,200);
            if(slide>.6f)Text($"= {sum}G",1060+o.X,408+o.Y,20,new Color(White,(slide-.6f)/.4f),0,300);
        }
        if(t>=StampAt)
        {
            float s=t-StampAt;
            float pop=s<.18f?2.6f-1.6f*(s/.18f):1;
            var at=new V(1240,394)+shake;
            pen.DrawCircle(at,34*pop,new Color("5a1d10",Math.Min(1,s*6)));
            pen.DrawArc(at,34*pop,0,Mathf.Tau,32,Yellow,3);
            Text(odds,at.X,at.Y,(int)(26*pop),Yellow,0,140);
            if(s<.12f)pen.DrawRect(new Rect2(246,74,1108,468),new Color(1,.85f,.5f,.25f*(1-s/.12f)));
        }
        // The final number rolls up from the sum to the payout.
        int final=run.Actions+run.Survival;
        if(t>=StampAt)
        {
            float roll=Ease((t-StampAt-.1f)/.7f);
            int value=(int)(sum+(final-sum)*(double)roll);
            int size=36+(int)(10*settleShake/.3f);
            Text("+"+value+"G",1180+shake.X,478+shake.Y,size,Yellow);
            if(t>StampAt+.8f)
            {
                float y=438;
                if(interest>0){Text($"예치 이자  +{interest}G",300,y+22,15,Cyan,-1,460);y+=20;}
                if(rest>0)Text($"그 밖의 돈  +{rest}G",300,y+22,15,Cyan,-1,460);
            }
        }
        else Text("정산 중…",1180,478,20,Soft);
        if(run.BoardTitles>0 && t<SumAt)Text($"칭호 {run.BoardTitles}개  ·  기록 카드는 여기서 터진다",1060,432,14,Soft,0,460);
    }
}

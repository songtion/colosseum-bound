using Godot;
using System;
using System.Collections.Generic;
using V=Godot.Vector2;

// The result sheet counts the money out step by step: what the cards left on
// the table, each settlement line added to it, the stake joining the pile, and
// last the odds stamped on the sum. A click or Space jumps to the end.
public partial class Game
{
    // Currency is settled exactly once, by Run. Only the reveal is timed.
    readonly List<Run.Payment> settle=new();
    readonly List<Run.Payment> PotLines=new();
    int recordedLines;
    bool settleSkip;
    float settleShake;
    int settleFired;

    void ClearSettle()
    {
        settle.Clear();PotLines.Clear();recordedLines=0;
        settleSkip=false;settleShake=0;settleFired=0;sparks.Clear();settleTick=0;ClearRecap();
    }

    // Closing cards are counted before applying the chain to all wages.
    // The flat bonuses are already booked separately by the rules.
    void CollectSettledCards()
    {
        while(recordedLines<settle.Count)
        {
            var p=settle[recordedLines++];
            if(p.Pending && p.Mask!=0 && p.Key!="판 곱")PotLines.Add(p);
            else if(p.Key=="판 곱" && p.Mask!=0)TriggerCards(p);
        }
    }

    const float SettleStart=.75f;
    float SettleT=>settleSkip ? 99 : resultTime-SettleStart;
    static float LineAt(int i){float t=.33f;for(int k=0;k<i;k++)t+=Math.Max(.15f,.36f-.06f*k);return t;}
    float MultiplyAt=>LineAt(PotLines.Count);
    float SumAt=>MultiplyAt+(run.RawPot>0?.58f:.14f);
    // Longer odds hold the breath a little longer before the stamp.
    float OddsHeat=>run.Pick is {} p ? Math.Clamp(MathF.Log2(run.OddsQuarters(p)/4f),0,4)/4 : 0;
    float StampAt=>SumAt+.75f+.45f*OddsHeat;
    float RollTime=>Math.Clamp(.45f+.18f*MathF.Log10(Math.Max(10,run.Actions+run.Survival)),.6f,1.4f);
    float SettleEnd=>run.Pick is {Alive:true}?StampAt+RollTime+.5f:1.85f;
    float settleTick;
    // Burst sparks thrown off by the stamp.
    readonly List<(V Dir,float Speed,float Size)> sparks=new();
    bool Settling=>phase==Phase.Result && SettleT<SettleEnd;
    void SkipSettle(){settleSkip=true;settleShake=0;}

    // Sounds and card lifts as each step arrives.
    void TickSettle(float dt)
    {
        settleShake=Math.Max(0,settleShake-dt);
        if(phase!=Phase.Result || settleSkip || run.Pick is not {Alive:true})return;
        CollectSettledCards();
        float t=SettleT;
        var lines=PotLines;
        // Reveal the closing wages, final chain, stake and odds in that order.
        while(true)
        {
            int k=settleFired;
            float at=k==0?0:k<=lines.Count?LineAt(k-1):k==lines.Count+1?MultiplyAt:k==lines.Count+2?SumAt:k==lines.Count+3?StampAt:float.MaxValue;
            if(t<at)break;
            if(k>=1 && k<=lines.Count)
            {
                var p=lines[k-1];
                if(p.Mask!=0)TriggerCards(p);
                // A semitone higher each time.
                sound.Play(p.Mask!=0?"combo":"gold",MathF.Pow(2,(k-1)/12f));
                settleShake=Math.Max(settleShake,.08f+.03f*Math.Min(k,6));
            }
            else if(k==lines.Count+1 && run.RawPot>0)
            {
                sound.Play("combo",1+.05f*Math.Min(run.ChainFactor,8));
                settleShake=run.ChainFactor>1?.2f:.08f;
            }
            else if(k==lines.Count+2){sound.Play("select",.8f);sound.Play("drop",.7f);}
            else if(k==lines.Count+3)
            {
                sound.Play("metal",.62f-.1f*OddsHeat);sound.Play("combo",.8f);sound.Play("kill",.9f);
                settleShake=.3f+.25f*OddsHeat;
                Pour(run.Actions+run.Survival);
                sparks.Clear();
                int n=14+(int)(18*OddsHeat);
                for(int i=0;i<n;i++)
                {
                    float a=i*Mathf.Tau/n+random.NextSingle()*.3f;
                    sparks.Add((new V(MathF.Cos(a),MathF.Sin(a)),160+random.Next(220)*(1+OddsHeat),2+random.Next(4)));
                }
            }
            settleFired++;
            if(settleFired>lines.Count+3)break;
        }
        if(t>StampAt+.1f && t<StampAt+.1f+RollTime)
        {
            settleTick-=dt;
            if(settleTick<=0)
            {
                float q=(t-StampAt-.1f)/RollTime;
                sound.Play("tally",.9f+.7f*q);
                settleTick=.055f;
            }
        }
    }

    static float Ease(float x)=>1-MathF.Pow(1-Math.Clamp(x,0,1),3);

    void DrawSettle(Fighter pick,bool alive)
    {
        float t=SettleT;
        var lines=PotLines;
        var shake=settleShake>0?new V(MathF.Sin(now*90)*7*settleShake/.3f,MathF.Cos(now*77)*4*settleShake/.3f):V.Zero;
        pen.DrawLine(new(270,356),new(1330,356),Bronze,2);
        if(!Settling){DrawReceipt(pick,alive);return;}

        int rest=run.Actions;
        if(!alive)
        {
            pen.DrawLine(new(800,366),new(800,438),new Color(Bronze,.6f),1);
            // The pick fell: the table burns, only papers are left.
            int lost=run.Forfeit;
            float burn=Ease(t/.9f);
            Text("판 위의 돈",300,378,17,Soft,-1);
            var red=new Color(Red,1-.6f*burn);
            Text(lost+"G",770,378,24,red,1,200);
            if(lost>0)
            {
                float w=UiForge.Face(24).GetStringSize(lost+"G",HorizontalAlignment.Left,-1,24).X;
                pen.DrawLine(new(770-w*burn,380),new(770,380),Red,3);
                for(int i=0;i<10 && burn<1;i++)
                {
                    float sx=770-w*((i*.37f)%1), sy=372-(now*60+i*13)%40*burn;
                    pen.DrawRect(new Rect2(sx,sy,3,3),new Color(1,.5f,.1f,1-burn));
                }
            }
            if(t>.8f)Text("몰수",300,404,16,Red,-1);
            float y=430;
            if(t>1.3f && rest>0)Text(CashDetail(),300,y-3,16,Cyan,-1,460);
            Text($"{pick?.Name} 탈락",1060,380,22,Red,0,460);
            if(t>.5f)Text($"판돈 {run.TotalStake}G 몰수",1060,410,18,Red,0,460);

            return;
        }

        int pot=run.SettledPot;
        long sum=(long)pot+run.TotalStake;
        double raw=run.RawPot;
        float lastHit=0;
        int visible=0;
        for(int i=0;i<lines.Count;i++)
        {
            float age=t-LineAt(i);
            raw-=lines[i].Base*(1d-Ease(age/.17f));
            if(age>=0){visible++;lastHit=Math.Max(lastHit,1-age/.22f);}
        }
        int wages=(int)Math.Max(0,Math.Round(raw));
        float mul=MultiplyAt,add=SumAt,stamp=StampAt;
        string odds=Run.FormatOdds(run.OddsQuarters(pick));
        bool showLink=run.RawPot>0;
        // The four slots are replaced in place by the four accounting totals
        // when the stamp lands. Keep the final receipt hidden until the roll.
        void Slot(int col,string label,string amount,Color ink,float at,float hit=0)
        {
            float x=404+264*col;
            if(col>0)pen.DrawLine(new(x-132,267),new(x-132,339),Bronze,1);
            float age=t-at;
            bool active=age>=0;
            float pop=Math.Max(hit,active?Math.Max(0,1-age/.23f):0);
            if(pop>0)Slab(new Rect2(x-124,263,248,80),new Color(ink,.17f*pop));
            Text(label,x,279,17,active?Soft:Bronze);
            var offset=shake*pop;
            Text(active?amount:"· · ·",x+offset.X,318+offset.Y,(int)(31+12*pop),
                active?ink.Lerp(White,pop):Bronze,0,228);
        }
        Slot(0,"특성 수당",wages+"G",White,0,lastHit);
        Slot(1,"최종 연계",showLink?"×"+run.ChainFactor:"—",Cyan,mul);
        Slot(2,"판돈","+"+run.TotalStake+"G",Brass,add);
        if(t<stamp)
        {
            Slot(3,run.RoundedSurvival?"배당 · 올림":"생존 배당",odds,Yellow,stamp);
            if(t>add)
            {
                float fill=(t-add)/(stamp-add);
                pen.DrawArc(new(1184,318),26,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*fill,36,Yellow,3);
            }
        }
        else
        {
            float s=t-stamp;
            float pop=1+(1.3f+OddsHeat)*(1-Ease(s/.28f));
            V center=new V(1184,303)+shake;
            foreach(var sp in sparks)
            {
                float life=1-s/.61f;
                if(life<=0)break;
                var head=center+sp.Dir*(sp.Speed*.54f)*Ease(s/.61f);
                // Keep sparks off the side sheets and the tab buttons.
                if(head.X>1335 || head.Y<145)continue;
                pen.DrawLine(head-sp.Dir*sp.Size*4*life,head,new Color(Yellow.Lerp(White,life),life),sp.Size);
            }
            float radius=43*pop;
            pen.DrawCircle(center,radius,new Color("5a1d10",Math.Min(1,s*10)));
            pen.DrawArc(center,radius,0,Mathf.Tau,44,Yellow,3);
            pen.DrawArc(center,radius-5,0,Mathf.Tau,44,Brass,1);
            Text(odds,center.X,center.Y,(int)(25*pop),Yellow,0,radius*1.7f);
            if(s<.12f)pen.DrawRect(new Rect2(246,74,1108,468),new Color(1,.85f,.5f,.22f*(1-s/.12f)));
        }

        string detail=t<mul ? visible>0?$"{lines[visible-1].Key}   ·   수당 +{lines[visible-1].Base}G"
                :showLink?"특성 수당 합산":"판돈 정산"
            :showLink || run.FlatPot>0?$"{PotDetail(wages)}  =  팟 {pot}G":$"팟 {pot}G";
        Text(detail,289,380,20,Cyan,-1,642);
        if(t>=add)
            Text($"팟 {pot}G + 판돈 {run.TotalStake}G"+(t>=stamp?$"    →    {sum}G {odds}  {(run.RoundedSurvival?"올림":"=")}  {run.Survival}G":$"  =  {sum}G"),
                289,417,19,White,-1,642);
        if(rest>0 && t>=stamp)Text(CashDetail(),1304,430,15,Cyan,1,352);
        if(t<0)return;
        // Carry the same subtotal through the chain and the wager before
        // rolling the survival return. Extras are added after the odds.
        long value=wages;
        string caption="특성 수당";
        if(t>=mul)
        {
            value=wages+(long)Math.Round((pot-wages)*(double)Ease((t-mul)/.36f));
            caption="최종 팟";
        }
        if(t>=add)
        {
            value=pot+(long)Math.Round(run.TotalStake*(double)Ease((t-add)/.37f));
            caption="배당 전";
        }
        if(t>=stamp)
        {
            float roll=Ease((t-stamp-.08f)/RollTime);
            value=sum+(long)Math.Round((run.Survival-sum)*(double)roll);
            caption="생존 수령";
            if(roll>=1){value+=rest;caption="총수령";}
        }
        float hit=Math.Max(0,1-Math.Abs(t-(stamp+.08f+RollTime))/.23f);
        Text(caption,1026,400,17,Soft,0,144);
        Text(value+"G",1304+shake.X,398+shake.Y,36+(int)(10*hit+17*settleShake),
            Yellow.Lerp(White,hit),1,203);
    }
}

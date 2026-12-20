using Godot;
using System;
using System.Collections.Generic;
using V=Godot.Vector2;

public partial class Game
{
    // Gold changes immediately in Run. The two counters and flying coins only
    // interpolate what the player sees. Re-entering a game cannot repay twice.
    int cashTarget,cashChange;
    float cashAge,cashDuration;
    double cashFrom,shownCash;
    sealed class CashFlight
    {
        public V Start,End;
        public System.Numerics.Vector2 Impact;
        public float Spread,Flip;
        public float Time,Arc,Size,Span;
        public bool Spend;
    }
    readonly List<CashFlight> flights=new();
    void ResetCash()
    {
        cashFrom=shownCash=cashTarget=run.Gold;
        cashAge=2;cashChange=0;
        flights.Clear();
    }
    void CashTrail(Fighter source,int gold,bool action=false)
    {
        if(action)
        {
            // Simultaneous wages (for example a hit and a kill) share one
            // spray at the point of impact, even with several chips in play.
            int nearby=0;
            foreach(var f in flights)
                if(f.Spread!=0 && f.Time<.18f && f.Impact==source.Pos)nearby++;
            int fan=Math.Min(7,2+(int)MathF.Sqrt(gold));
            for(int j=nearby;j<fan && flights.Count<56;j++)
            {
                int side=j%2==0?-1:1;
                flights.Add(new CashFlight{
                    Impact=source.Pos,Spread=side*(random.Next(94,121)+14*(j/2)),
                    Start=new V(side*random.Next(12,23),random.Next(-7,8)),
                    End=new(random.Next(1244,1538),phase==Phase.Fight?778:704),
                    Size=random.Next(8,12),Arc=random.Next(57,96),Flip=random.NextSingle()*Mathf.Tau,
                    Time=-.013f*j,Span=.56f+.11f*random.NextSingle()});
            }
            return;
        }
        var p=Screen(source.Pos,1.04f).Clamp(new V(30,80),new V(1570,480));
        int count=Math.Clamp((int)MathF.Sqrt(gold)+1,1,11);
        for(int j=0;j<count && flights.Count<56;j++)
            flights.Add(new CashFlight{
                Start=p+new V(random.Next(-18,19),random.Next(-12,13)),
                End=new(random.Next(1244,1538),phase==Phase.Fight?778:705),
                Size=random.Next(8,14),Arc=random.Next(79,151),
                Time=-.022f*j,Span=.39f+random.NextSingle()*.095f});
    }

    void Debit(int cost)
    {
        bool vendor=phase==Phase.Shop && station==Station.Machine;
        V at=vendor?new(1315,49):new(150,PurseY+26);
        V sink=vendor?new(422,342):new(810,474);
        int count=Math.Clamp((int)MathF.Sqrt(cost)*2,4,22);
        int drain=vendor?(int)Math.Ceiling(coins.Count*(float)cost/Math.Max(cost,cashTarget)):0;
        for(int i=0;i<count;i++)
        {
            var from=at;
            if(drain>0 && coins.Count>0)
            {
                int k=coins.Count-1;
                var d=coins[k];from=new(d.X,d.Y);
                coins.RemoveAt(k);drain--;
            }
            flights.Add(new CashFlight{
                Spend=true,Start=from,End=sink+new V(random.Next(-19,19),random.Next(-19,19)),
                Size=random.Next(9,16),Arc=from.Y<100?-random.Next(22,104):random.Next(42,127),
                Time=-i*.017f,Span=.44f+random.NextSingle()*.09f});
        }
        if(drain>0 && coins.Count>=drain)coins.RemoveRange(coins.Count-drain,drain);
    }
    void TickCash(float dt)
    {
        // The balance waits until the lender has pushed the money across.
        if(loanNote && !loanPaid)return;
        // The payout lands with the odds stamp on the result sheet.
        if(Settling && run.Pick is {Alive:true} && SettleT<StampAt+.1f)return;
        int delta=run.Gold-cashTarget;
        if(delta!=0)
        {
            cashChange=cashAge<.22f && Math.Sign(delta)==Math.Sign(cashChange)?cashChange+delta:delta;
            if(delta<0)Debit(-delta);
            cashTarget=run.Gold;
            cashFrom=shownCash;
            cashDuration=Math.Clamp(.18f+.036f*MathF.Sqrt(Math.Abs(cashChange)),.22f,.72f);
            cashAge=0;
        }
        cashAge+=dt;
        float q=Math.Min(1,cashAge/Math.Max(.001f,cashDuration));
        int prev=(int)shownCash;
        shownCash=cashTarget+(cashFrom-cashTarget)*(1-q)*(1-q);
        if((int)shownCash!=prev && Math.Abs(cashChange)>4 && q<1)
            sound.Play("tally",cashChange<0?1.15f-.36f*q:.91f+.54f*q);
        for(int i=flights.Count-1;i>=0;i--)
            if((flights[i].Time+=dt)>flights[i].Span+.13f || (!arena.Visible && flights[i].Spread!=0))
                flights.RemoveAt(i);
    }
    int CashNumber=>(int)Math.Round(shownCash);
    Color CashHue=>cashAge>.54f?Yellow:cashChange<0?Red:White;
    float CashKick=>Math.Max(0,1-cashAge*2.8f);
    void DrawBalance(float x,float y)
    {
        Text(CashNumber+"G",x+CashKick*MathF.Cos(81*cashAge)*4,y+CashKick*MathF.Sin(61*cashAge)*6,
            27+(int)(10*CashKick),CashHue,1,126);
    }
    // The old earnings are enhanced too. The additional coins visibly leave
    // the cards which already paid, independently of the fighter's new wage.
    void RevalueTrail(Run.Payment payment)
    {
        if(payment.Revalued<=0)return;
        int old=run.FiredMask & ~payment.Mask;
        for(int i=0;i<run.Cards.Count;i++)
        {
            if((old & 1<<i)==0)continue;
            var card=CardBtn(i);
            int count=Math.Clamp((int)MathF.Sqrt(payment.Revalued),1,4);
            for(int k=0;k<count && flights.Count<56;k++)
                flights.Add(new CashFlight{
                    Start=new(card.GetCenter().X+(k%2==0?27:-27),727),
                    End=new(1264+((41*i+79*k)%251),782),
                    Size=9+k,Arc=140+22*k,Flip=i+k*.58f,
                    Time=-.034f*(i+k),Span=.43f+.03f*k
                });
        }
    }
    void DrawCashFlights()
    {
        foreach(var f in flights)
        {
            if(f.Time<0)continue;
            float p=f.Time/f.Span;
            if(p<1)
            {
                bool spray=f.Spread!=0;
                // Reproject the hit for the whole fan, including its trails.
                // The camera can move substantially during the first 150 ms.
                var origin=spray?Screen(f.Impact,.82f).Clamp(new V(30,92),new V(1570,480))+f.Start:f.Start;
                V At(float u)
                {
                    if(!spray)return origin.Lerp(f.End,u*u)-V.Down*(f.Arc*Mathf.Sin(u*Mathf.Pi));
                    float t=Math.Min(1,u*2), pull=Mathf.SmoothStep(.43f,1,u);
                    float peak=Math.Clamp(origin.Y-195,10,f.Arc);
                    float lift=Mathf.Sin(t*Mathf.Pi);
                    var tossed=origin+new V(f.Spread*t*(2-t),-peak*lift*lift);
                    return tossed.Lerp(f.End,pull)-V.Down*(f.Arc*.58f*Mathf.Sin(pull*Mathf.Pi));
                }
                var center=At(p);
                var tint=f.Spend?Red:Yellow;
                float tail=spray?.049f:.09f;
                pen.DrawLine(At(Math.Max(0,p-tail)),center,new Color(tint,.36f),4);
                pen.DrawLine(At(Math.Max(0,p-tail*.54f)),center,new Color(tint,.75f),2);
                float scale=f.Spend?1-p*p*.7f:1;
                float angle=f.Flip+(spray?22:16)*p;
                float face=Math.Abs(MathF.Cos(angle));
                pen.DrawSetTransform(center,f.Flip+p*6,new V(.19f+.81f*face,1)*scale);
                Coin(V.Zero,f.Size);
                pen.DrawSetTransform(V.Zero);
                if(spray && p<.54f && face>.86f)
                {
                    float glint=(face-.86f)*7;
                    var spark=center+new V(.63f,-.68f)*f.Size;
                    V x=V.Right*glint*6, y=V.Down*glint*9;
                    pen.DrawLine(spark-x,spark+x,new Color(Yellow,glint),2);
                    pen.DrawLine(spark-y,spark+y,new Color(White,glint),2);
                }
            }
            else
            {
                float t=Math.Min(1,(p-1)*4);
                for(int i=0;i<5;i++)
                {
                    V d=V.Right.Rotated(i*1.2566f+f.Arc);
                    pen.DrawLine(f.End+d*(4+t*18),f.End+d*(6+t*34),new Color(f.Spend?Red:White,1-t),2);
                }
            }
        }
    }
    void DrawCash()
    {
        if(phase!=Phase.Fight)DrawCashFlights();
        if(cashAge>=1.07f || cashChange==0)return;
        bool spent=cashChange<0;
        // The result sheet starts at y=74. Keep its date unobscured.
        bool result=phase==Phase.Result;
        V pos=result?new(424,41):!arena.Visible && station==Station.Machine?new(515,177):new(380,PurseY+20);
        float fade=Math.Min(1,(1.07f-cashAge)*3.4f);
        pos.Y-=Math.Min(result?10:18,16*cashAge);
        var color=spent?Red:Yellow;
        float kick=CashKick;
        if(spent)pen.DrawRect(new(0,0,1600,900),new Color(.64f,.03f,.01f,kick*.085f));
        pen.DrawSetTransform(pos,kick*(result?.03f:.12f)*MathF.Sin(60*cashAge),V.One*(1+kick*.33f));
        pen.DrawRect(new(-81,-21,162,44),new Color(Ink,.85f*fade));
        pen.DrawRect(new(-80,-20,160,41),new Color(color,fade*.7f),false,2);
        Text((spent?"":"+")+cashChange+"G",0,0,30,new Color(color,fade),0,150);
        pen.DrawSetTransform(V.Zero);
    }
}

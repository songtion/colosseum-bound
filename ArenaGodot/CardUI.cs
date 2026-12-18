using System;
using Godot;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    Texture2D oaths,seals;

    // The same 5x5 plate supplies the shelf, the hand and the enlarged inspection.
    // The plate holds the first 23 cards. The rest wear a stand-in until they are drawn.
    const int Etched=23;
    void DrawEtching(int id,Rect2 frame,Color trim)
    {
        if(id<Etched)DrawPrint(oaths,5,id,frame,trim);
        else DrawStandIn(id,frame,trim);
    }
    void DrawSeal(int id,Rect2 frame,Color trim)=>DrawPrint(seals,3,id,frame,trim);
    void DrawPrint(Texture2D plate,int count,int id,Rect2 frame,Color trim)
    {
        var cell=plate.GetSize()/count;
        var source=new Rect2(new V(id%count,id/count)*cell,cell).Grow(-2);
        pen.DrawRect(frame,Colors.Black);
        pen.DrawTextureRectRegion(plate,frame.Grow(-4),source);
        pen.DrawRect(frame,trim,false,1);
        for(int i=0;i<4;i++)
        {
            float dx=i%2==0?1:-1,dy=i<2?1:-1;
            var p=frame.GetCenter()-frame.Size*new V(dx,dy)*.5f;
            pen.DrawLine(p+new V(dx*9,0),p+new V(0,dy*9),trim,1);
        }
    }
    bool ShowCardTips=>!title && !pauseMenu && !help && !PactModal && aim<0 && run!=null &&
        (phase is Phase.Betting or Phase.Fight || phase==Phase.Shop && station==Station.Machine);

    void DrawCardTip()
    {
        if(phase==Phase.Shop)
            for(int i=0;i<run.Sale.Length;i++)
                if(SaleBtn(i).HasPoint(mouse) && run.Sale[i]>=0)
                { CardPopup(run.Sale[i],SaleBtn(i),true);return; }
        for(int i=0;i<run.Cards.Count;i++)
            if(CardBtn(i).HasPoint(mouse))
            { CardPopup(run.Cards[i],CardBtn(i),false);return; }
    }
    void CardPopup(int id,Rect2 anchor,bool shop)
    {
        var c=Run.Traits[id];
        float cx=anchor.GetCenter().X;
        // Keep the formula and the source card visible even during a payout.
        var r=phase==Phase.Shop ? new Rect2(shop?1045:159,shop?120:369,540,159)
            : new Rect2(Math.Clamp(cx-270,18,1042),377,540,159);
        float x=r.Position.X, y=r.Position.Y;
        Slab(new Rect2(r.Position+new V(5,6),r.Size).Grow(5),new Color(0,0,0,.6f));
        Box(r,new Color("1c1411"),Brass);
        DrawEtching(id,new(x+14,y+14,131,131),Bronze);
        int owned=run.Cards.IndexOf(id);
        int same=run.Cards.Count(k=>Run.Traits[k].Tag==c.Tag);
        string status="["+c.Tag+"]"+(owned>=0?$"  Lv{run.CardLevels[owned]}"+(run.CardLevels[owned]>1?$" (수당 ×{Run.LevelRate(run.CardLevels[owned])})":""):"")+(same>1 && owned>=0?"  ×"+same:"");
        Text(c.Name,x+163,y+34,25,White,-1,177);
        Text(status,x+519,y+34,19,same>1 && owned>=0?Yellow:Cyan,1,171);
        pen.DrawLine(new(x+162,y+58),new(x+520,y+58),Bronze,2);
        string text=c.Explain;
        const int size=19;
        float Width(string str)=>font.GetStringSize(str,HorizontalAlignment.Left,-1,size).X;
        if(Width(text)<=354)Text(text,x+163,y+100,size,White,-1,354);
        else
        {
            // Break the sentence at the most balanced word boundary.
            float best=float.MaxValue;
            int mid=text.Length/2;
            for(int j=1;j<text.Length-1;j++)
            {
                if(text[j]!=' ')continue;
                float w=Math.Max(Width(text[..j]),Width(text[(j+1)..]));
                if(w<best){mid=j;best=w;}
            }
            Text(text[..mid],x+163,y+86,size,White,-1,354);
            Text(text[(mid+1)..],x+163,y+118,size,White,-1,354);
        }
    }

    // Greedy word wrap for card text. Lines beyond the limit shrink into the last one.
    void Paragraph(string text,float x,float y,int size,float max,Color tint,int lines,float leading)
    {
        float Width(string str)=>font.GetStringSize(str,HorizontalAlignment.Left,-1,size).X;
        var words=text.Split(' ');
        string line="";
        int row=0;
        foreach(var word in words)
        {
            string next=line.Length==0?word:line+" "+word;
            if(Width(next)<=max || line.Length==0 || row==lines-1){line=next;continue;}
            Text(line,x,y+row*leading,size,tint,-1,max);
            row++;line=word;
        }
        Text(line,x,y+row*leading,size,tint,-1,max);
    }

    const float PulseDuration=.56f, ReceiptDuration=.94f, LiftTime=.13f;
    readonly float[] receiptTime=new float[Run.MaxCards];
    readonly int[] receiptGold=new int[Run.MaxCards];
    void ResetCards()
    {
        Array.Clear(cardPulse);
        Array.Clear(receiptTime);
        Array.Clear(receiptGold);
    }
    void TriggerCards(Run.Payment p)
    {
        // All contributing cards move. A payment has exactly one total, shown
        // over the last card in the chain. Closely spaced ticks add together.
        int end=-1;
        for(int i=0;i<run.Cards.Count;i++)
        {
            if((p.Mask & 1<<i)==0)continue;
            cardPulse[i]=PulseDuration;
            end=i;
        }
        if(end<0)return;
        receiptGold[end]=p.Gold+(receiptTime[end]>.57f?receiptGold[end]:0);
        // The total waits for the lift, unless one is already showing.
        receiptTime[end]=receiptTime[end]>.57f && receiptTime[end]<=ReceiptDuration?ReceiptDuration:ReceiptDuration+LiftTime;
    }
    void TickCards(float dt)
    {
        for(int i=0;i<cardPulse.Length;i++)
        {
            cardPulse[i]=Math.Max(0,cardPulse[i]-dt);
            receiptTime[i]=Math.Max(0,receiptTime[i]-dt);
        }
    }
    bool HasReceiptAt(float x)
    {
        for(int i=0;i<receiptTime.Length;i++)
            if(receiptTime[i]>0 && Math.Abs(CardBtn(i).GetCenter().X-x)<111)return true;
        return false;
    }
    void DrawOwnedCard(int i,Rect2 r)
    {
        int id=run.Cards[i];
        var trait=Run.Traits[id];
        bool hot=ShowCardTips && r.HasPoint(mouse);
        float pulse=cardPulse[i]/PulseDuration, elapsed=PulseDuration-cardPulse[i];
        var center=r.GetCenter();
        // The card lifts off the rack, flares, and only then the money lands.
        float lift=Mathf.SmoothStep(0,LiftTime,elapsed)*(1-Mathf.SmoothStep(.36f,PulseDuration,elapsed));
        float flare=elapsed-LiftTime;
        if(pulse>0)
        {
            center+=new V(0,-26*lift);
            pen.DrawSetTransform(center,.035f*MathF.Sin(elapsed*40)*lift,V.One*(1+.075f*lift));
            r.Position=-r.Size*.5f;
        }
        else if(hot)r.Position-=new V(0,8);
        bool pickable=run.Selection>=0 || goodAim>=0 || swapFrom>=0;
        var trim=pulse>0?Yellow:goodCard==i || swapFrom==i?Red:hot?White:pickable?Cyan:Brass;
        var pos=r.Position;
        float x=r.GetCenter().X, y=pos.Y;
        Slab(new Rect2(pos+new V(3,4),r.Size).Grow(2),new Color(0,0,0,.65f));
        if(pulse>0)Slab(r.Grow(7+5*lift),new Color(Yellow,lift*.7f));
        if(pulse>0 && flare is >0 and <.12f)Slab(r.Grow(12),new Color(White,.8f*(1-flare/.12f)));
        if(hot || pickable)Slab(r.Grow(4),trim);
        Box(r,pulse>0?new("4a170e"):hot?new("322016"):new("160e0c"),trim,false);
        DrawEtching(id,new Rect2(pos+new V(9,9),new V(119,119)),pulse>0?Yellow:Bronze);
        for(int side=-1;side<=1;side+=2)
        {
            pen.DrawLine(new(x+side*36,y+141),new(x+side*52,y+141),trim,1);
            DrawOrnament(new(x+side*52,y+141),trim);
        }
        int level=run.CardLevels[i], tag=run.TagMates(i);
        string badge=trait.Gain>0?run.CardValue(i)+"G":trait.Badge;
        Text(badge,x,y+141,22,pulse>0?White:Yellow,0,66);
        bool branded=i<run.Brands.Count && run.Brands[i]>=0;
        Text(run.SlotTag(i)+(tag>1?" "+tag+"줄":""),pos.X+13,y+185,14,branded?Red:tag>1?Yellow:Cyan,-1,70);
        if(run.TwinCard==id)Text("쌍둥이 ×2",x,y+12,14,Cyan,0,110);
        if(level>1)
        {
            // A leveled card says so, and what it is worth, at a glance.
            var tab=new Rect2(r.End.X-74,y-9,80,24);
            Slab(tab.Grow(1),Ink,5);
            Slab(tab,level>=Run.MaxCardLevel?Yellow:Brass,4);
            Text("Lv"+level+"  ×"+Run.LevelRate(level),tab.GetCenter().X,tab.GetCenter().Y,15,Ink,0,72);
        }
        Text(trait.Name,x,y+164,19,White,0,118);
        if(pulse<=0)return;
        pen.DrawSetTransform(V.Zero);
        if(flare<=0)return;
        float fade=1-flare/(PulseDuration-LiftTime);
        for(int k=0;k<14;k++)
        {
            V dir=V.Right.Rotated(k*Mathf.Tau/14+.24f);
            dir.Y*=1.5f;
            var p=center+dir*(70+flare*150);
            pen.DrawLine(p,p+dir*(18*fade),new Color(k%2==0?Yellow:White,fade),3);
        }
    }
    void DrawOrnament(V center,Color c)
    {
        pen.DrawColoredPolygon(new[]{center+V.Up*4,center+V.Right*3,center+V.Down*4,center+V.Left*3},c);
    }
    void DrawCardReceipts()
    {
        for(int i=0;i<run.Cards.Count;i++)
        {
            if(receiptTime[i]<=0 || receiptTime[i]>ReceiptDuration)continue;
            float life=receiptTime[i]/ReceiptDuration;
            float opacity=Math.Min(1,life*4);
            float rise=1-life*life;
            float x=CardBtn(i).GetCenter().X,y=663-36*rise;
            int size=29+(int)(8*MathF.Sin(MathF.Min(1,(1-life)*4)*Mathf.Pi));
            string value="+"+receiptGold[i]+"G";
            float width=Math.Min(128,font.GetStringSize(value,HorizontalAlignment.Left,-1,size).X);
            Slab(new Rect2(x-width/2-9,y-17,width+18,36),new Color(Ink,.95f*opacity));
            Text(value,x,y,size,new Color(Yellow,opacity),0,128);
        }
    }
}

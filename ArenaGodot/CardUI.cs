using System;
using Godot;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    Texture2D oaths,seals,stakes;

    // The shelf, hand and inspection share the original plate and a 2×2 wager plate.
    const int Etched=23;
    void DrawEtching(int id,Rect2 frame,Color trim)
    {
        if(id<Etched)DrawPrint(oaths,5,id,frame,trim);
        else if(IsStakeCard(id))DrawPrint(stakes??=GD.Load<Texture2D>("res://Art/Stakes.png"),2,id-Run.HighRoller,frame,trim);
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
            { CardPopup(run.Cards[i],CardBtn(i));return; }
    }
    static string StarterAction(int id,bool shortForm=false) => id switch
    {
        0=>shortForm?"이후 스킬":"세 번째 정타 → 이후 스킬",
        1=>shortForm?"이후 정타":"회피 → 이후 정타",
        3=>shortForm?"이후 정타":"처치 → 경기 종료 전 정타",
        4=>shortForm?"이후 반격":"패링 → 같은 상대에게 첫 반격 적중",
        _=>""
    };
    string LastAction(int id)
    {
        var f=run.Pick;
        if(f==null)return "";
        string action=id switch
        {
            0=>$"정타 {f.Hits}회",1=>$"회피 {f.Dodges}회",
            3=>$"처치 {f.Kills}회",4=>$"패링 {f.Parries}회",_=>""
        };
        return $"직전 경기   {f.Name} · {action}";
    }
    void DrawCardGuide()
    {
        if(run.Selection>=0 || goodAim>=0)return;
        string guide=null;
        if(run.StarterOffer(0) || run.StarterOffer(1))
            guide="시작 두 칸 중 먼저 산 한 장만  ·  다음 경기 첫 연계에 판돈의 40% 추가";
        else if(run.FirstPurchase is {Card:var id} && run.StarterReady(id))
            guide=$"{Run.Traits[id].Name}  ·  {StarterAction(id)}  ·  다음 경기 1회 판돈의 40% 추가";
        else if(run.PartnerOf(run.SuggestedCard) is >=0 and var partner)
            guide=$"연계 추천   {Run.Traits[partner].Name} + {Run.Traits[run.SuggestedCard].Name}  ·  한 경기에서 둘 다 발동";
        if(guide!=null)Text(guide,790,585,20,Yellow,0,716);
    }
    static bool IsStakeCard(int id) => id is >=Run.HighRoller and <=Run.Cautious;
    string StakeEffect(int id,int level) => id switch
    {
        Run.HeadPrice=>level==1?"판돈 10%":$"10% ×{Run.LevelRate(level)}",
        Run.AllFunds=>$"연계 +{run.StakeBoost(id,level)}",
        Run.Cautious=>$"첫 ×{run.StakeBoost(id,level)}",
        _=>$"×{run.StakeBoost(id,level):0.##}"
    };
    string CardUpgrade(int id,int level) => IsStakeCard(id)
        ? $"Lv{level} 강화  ·  {StakeEffect(id,level)}"
        : $"Lv{level} 강화  ·  수당 ×{Run.LevelRate(level)}";

    // Conditions are live while wagering and locked to the opening purse in combat.
    (string,Color) StakeCondition(int id)
    {
        if(phase==Phase.Betting && !run.CanStartStake)return ("보험료 부족",Red);
        if(run.StakeActive(id))
        {
            if(id==Run.HeadPrice)return ("처치마다 지급",Cyan);
            if(id==Run.Cautious && run.RawPot>0)return ("첫 수당 지급됨",Soft);
            return (phase==Phase.Betting?"조건 충족":id==Run.Cautious?"첫 수당 대기":"적용 중",Cyan);
        }
        if(phase!=Phase.Betting)return ("조건 미달",Soft);
        int half=(int)((run.Gold+1L)/2);
        return id switch
        {
            Run.HighRoller=>half>run.StakeLimit?("판돈 한도 부족",Soft):($"{half}G 이상",Soft),
            Run.AllFunds=>run.Insured?("보험 가입 중",Soft):run.Gold>run.StakeLimit?("올인 불가",Soft):($"{run.Gold}G 올인",Soft),
            _=>($"최소 {run.StakeFloor}G",Soft)
        };
    }

    void StakeCardTip(int id,Rect2 r,int owned,bool buying)
    {
        int current=owned<0?0:run.CardLevels[owned];
        int level=Math.Clamp(current+(buying?1:0),1,Run.MaxCardLevel);
        string rarity=Run.Traits[id].Rarity switch {2=>"희귀",1=>"고급",_=>"일반"};
        string status=buying && current>0 && level>current?$"Lv{current} → Lv{level}":$"{rarity} · Lv{level}";
        string boost=StakeEffect(id,level);
        string line=id switch
        {
            Run.HighRoller=>$"보유금의 절반 이상을 걸면 수당 {boost}",
            Run.HeadPrice=>"처치마다 판돈의 10% 지급  ·  최소 1G",
            Run.AllFunds=>$"올인하면 연계 배수 +{run.StakeBoost(id,level)}",
            _=>$"최소 판돈을 걸면 첫 수당 ×{run.StakeBoost(id,level)}"
        };
        string note=id switch
        {
            Run.HighRoller=>"경기 중 보유금이 바뀌어도 유지",
            Run.HeadPrice=>level==1?"1G 단위로 반올림  ·  판돈 15G면 기본 2G":$"반올림 후 레벨 배수 ×{Run.LevelRate(level)} 적용",
            Run.AllFunds=>"보유금을 전부 걸면 첫 수당부터 적용",
            _=>"동시에 터진 첫 수당은 모두 적용"
        };
        float x=r.Position.X,y=r.Position.Y;
        Text(status,x+519,y+34,19,Cyan,1,171);
        Text(line,x+163,y+82,19,White,-1,354);
        Text(note,x+163,y+112,17,Soft,-1,354);
        pen.DrawLine(new(x+15,y+155),new(x+520,y+155),Bronze);
        bool head=id==Run.HeadPrice;
        string link=head?"연계에 포함":"연계 카드 수는 그대로";
        if(phase==Phase.Shop)
        {
            string offer=buying && current>0?$"{StakeEffect(id,current)} → {boost}":boost;
            Text($"{offer}  ·  {link}",x+270,y+176,17,Yellow,0,506);
            return;
        }
        var (state,tint)=StakeCondition(id);
        string result=head && owned>=0?$"처치마다 {run.CardValue(owned)}G":state;
        Text($"판돈 {run.Stake}G  ·  {result}  ·  {link}",x+270,y+176,17,tint,0,506);
    }

    void CardPopup(int id,Rect2 anchor,bool shop=false)
    {
        var c=Run.Traits[id];
        float cx=anchor.GetCenter().X;
        int saleSlot=shop && station==Station.Machine ? Array.IndexOf(run.Sale,id) : -1;
        bool offer=run.StarterOffer(saleSlot), lesson=offer || !shop && run.StarterReady(id);
        bool example=lesson && phase==Phase.Shop;
        int partner=saleSlot>=0?run.PartnerOf(id):-1;
        float height=IsStakeCard(id)?198:lesson?226:partner>=0?192:159;
        // Keep the formula and the source card visible even during a payout.
        // Put the shelf inspection to the right of the glass so all prices
        // and the other two cards remain visible when comparing them.
        var r=saleSlot>=0 ? new Rect2(1038,106,540,height)
            : phase==Phase.Shop ? PopupNear(new V(540,height))
            : new Rect2(Math.Clamp(cx-270,18,1042),536-height,540,height);
        float x=r.Position.X, y=r.Position.Y;
        Slab(new Rect2(r.Position+new V(5,6),r.Size).Grow(5),new Color(0,0,0,.6f));
        Box(r,new Color("1c1411"),Brass);
        DrawEtching(id,new(x+14,y+14,131,131),Bronze);
        int owned=run.Cards.IndexOf(id);
        Text(c.Name,x+163,y+34,25,White,-1,177);
        pen.DrawLine(new(x+162,y+58),new(x+520,y+58),Bronze,2);
        if(IsStakeCard(id)){StakeCardTip(id,r,owned,saleSlot>=0);return;}
        string status=owned>=0?$"Lv{run.CardLevels[owned]}"+(run.CardLevels[owned]>1?$" (수당 ×{Run.LevelRate(run.CardLevels[owned])})":""):(Run.Rare(id)?"희귀":"");
        if(offer)status=$"시작 · {c.Tag} · 티켓 2장";
        Text(status,x+519,y+34,19,Cyan,1,171);
        if(lesson)
        {
            if(example)Text(LastAction(id),x+163,y+82,18,Soft,-1,356);
            Text(c.Explain,x+163,y+(example?111:86),18,White,-1,356);
            Text(StarterAction(id),x+163,y+(example?139:116),18,Yellow,-1,356);
            pen.DrawLine(new(x+15,r.End.Y-68),new(x+521,r.End.Y-68),Bronze);
            Text((example?"다음 경기 1회 · 판돈의 40%":$"이번 경기 1회 · 판돈의 40% (+{run.StarterBonusAmount}G)")+" · 생존 배당 적용",x+270,r.End.Y-46,18,Cyan,0,505);
            string note=id==3?"마지막 처치로 경기가 끝나면 추가금 없음":
                offer?"시작 두 칸 중 먼저 산 한 장에만 적용":"일반 카드 수당은 계속 지급";
            Text(note,x+270,r.End.Y-20,16,Soft,0,505);
            return;
        }
        if(partner>=0)Text($"연계 추천  ·  {Run.Traits[partner].Name}와 같은 경기에서 발동",x+270,r.End.Y-24,18,Cyan,0,510);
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
    readonly float[] receiptTime=new float[Run.MaxRack];
    readonly int[] receiptGold=new int[Run.MaxRack];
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
        float plate=Math.Min(119,r.Size.X-16);
        DrawEtching(id,new Rect2(new V(x-plate/2,y+68-plate/2),new V(plate,plate)),pulse>0?Yellow:Bronze);
        if(run.BloodBound(id))Text("혈인",x,y+15,14,Red);
        for(int side=-1;side<=1;side+=2)
        {
            pen.DrawLine(new(x+side*36,y+141),new(x+side*52,y+141),trim,1);
            DrawOrnament(new(x+side*52,y+141),trim);
        }
        int level=run.CardLevels[i];
        bool fixedAmount=trait.Gain>0 || (id==Run.HeadPrice && phase!=Phase.Shop);
        string badge=fixedAmount?run.CardValue(i)+"G":IsStakeCard(id)?StakeEffect(id,level):trait.Badge;
        Text(badge,x,y+141,22,pulse>0?White:Yellow,0,66);
        if(run.TwinCard==id)Text("쌍둥이 ×2",x,y+12,14,Cyan,0,110);
        if(level>1)
        {
            // A leveled card says so, and what it is worth, at a glance.
            var tab=new Rect2(r.End.X-74,y-9,80,24);
            Slab(tab.Grow(1),Ink,5);
            Slab(tab,level>=Run.MaxCardLevel?Yellow:Brass,4);
            string rank=IsStakeCard(id) && id!=Run.HeadPrice?"Lv"+level:"Lv"+level+"  ×"+Run.LevelRate(level);
            Text(rank,tab.GetCenter().X,tab.GetCenter().Y,15,Ink,0,72);
        }
        Text(trait.Name,x,y+164,19,White,0,118);
        if(IsStakeCard(id) && phase is Phase.Betting or Phase.Fight)
        {
            var (state,tint)=StakeCondition(id);
            Text(state,x,y+185,15,tint,0,121);
        }
        else if(run.StarterReady(id))
            Text(StarterAction(id,true)+" +40%",x,y+185,15,Cyan,0,121);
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

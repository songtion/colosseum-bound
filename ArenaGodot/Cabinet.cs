using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    static readonly Color Ink=new("0c0c0a"), Wine=new("350a09"), Dark=new("161310"), Bronze=new("8e6946"),
        Brass=new("c7a468"), Yellow=new("ffc24b"), Red=new("ff3829"), White=new("eadfc2"),
        Soft=new("b8a688"), Cyan=new("9acbc0"), Green=new("c0cc84"), Violet=new("c8b29b");
    Rect2 MainBtn=>QuickBar?new(1432,556,148,60):new(1300,556,272,60);
    static readonly Rect2 EndBtn=new(943,537,428,76);
    static readonly Rect2 StakeMinus=new(362,559,54,54),StakeBox=new(423,559,212,54),
        StakePlus=new(642,559,54,54),StakeAll=new(703,559,83,54);
    static Color ChipColor(int i)=>i==0?Cyan:i==1?Yellow:new Color("d79bea");
    // Raise or lower the wager in steps up to the limit, or jump to the limit.
    bool StakeClick()
    {
        int before=run.Stake;
        if(StakeMinus.HasPoint(mouse))run.RaiseStake(-run.StakeStepNow);
        else if(StakePlus.HasPoint(mouse))run.RaiseStake(run.StakeStepNow);
        else if(run.Series && StakeBox.HasPoint(mouse))run.SetStake(run.DefaultStake);
        else if(StakeAll.HasPoint(mouse))run.SetStake(run.Stake>=run.StakeLimit?run.StakeFloor:run.StakeLimit);
        else return false;
        StakeSound(before,!StakeMinus.HasPoint(mouse));
        return true;
    }
    // A small admission ticket: notched ends and a torn perforation.
    void TicketGlyph(V c,float w,Color fill,Color cut)
    {
        float h=w*.6f;
        var r=new Rect2(c.X-w/2,c.Y-h/2,w,h);
        pen.DrawRect(r,fill);
        pen.DrawCircle(new V(r.Position.X,c.Y),h*.22f,cut);
        pen.DrawCircle(new V(r.End.X,c.Y),h*.22f,cut);
        float px=r.Position.X+w*.68f;
        for(float y=r.Position.Y+2;y<r.End.Y-1;y+=h/5)pen.DrawRect(new Rect2(px-1,y,2,h/10),cut);
        pen.DrawRect(new Rect2(r.Position.X+w*.18f,c.Y-h*.12f,w*.38f,h*.24f),new Color(cut,.55f));
    }
    // Ticket gains pop beside the ticket counter.
    float ticketAge=9;int ticketGain;string ticketWhy;
    void TicketFx(int n,string why)
    {
        ticketAge=ticketAge<1.6f && ticketWhy==why?Math.Min(ticketAge,.2f):0;
        ticketGain=ticketAge>0?ticketGain+n:n;ticketWhy=why;
        sound.Play("buy",1.25f);
    }
    // The same block on every screen, top left: the debt on top, gold and
    // tickets beneath it. Tickets are only shown here, never spent at the bet.
    const float WalletW=270;
    void DrawWallet()
    {
        Box(new(12,LedgerY,WalletW,50),new("300e17"),Bronze);
        Text(run.Series?$"{run.Round+1}/{run.ContractCount}차 상환금":"상환금",26,LedgerY+16,17,Red,-1,102);
        Text(run.Due==0?"완납":run.Remaining==0?"오늘 마감":$"{run.Deadline}일 차 마감",26,LedgerY+36,13,run.Due==0?Green:Soft,-1,110);
        Text(run.Due+"G",12+WalletW-12,LedgerY+25,30,Red,1,150);
        float pulse=ticketAge<.5f?1-ticketAge*2:0;
        Box(new(12,PurseY,166,52),Ink,Bronze);
        Coin(new(36,PurseY+26),13);
        DrawBalance(166,PurseY+26);
        Box(new(184,PurseY,98,52),Ink,pulse>0?Yellow.Lerp(Bronze,1-pulse):Bronze);
        TicketGlyph(new V(206,PurseY+26),26*(1+.25f*pulse),Yellow,Ink);
        Text(run.Tickets+"장",274,PurseY+26,23,Yellow,1,52);
        if(ticketAge<2.2f)
        {
            float a=Math.Min(1,(2.2f-ticketAge)*2);
            var box=new Rect2(12,PurseY+58,WalletW,28);
            pen.DrawRect(box,new Color(Ink,.85f*a));
            pen.DrawRect(box,new Color(Yellow,.7f*a),false,2);
            Text($"티켓 +{ticketGain}장  ·  {ticketWhy}",box.GetCenter().X,box.GetCenter().Y,15,new Color(Yellow,a),0,WalletW-12);
        }
    }
    // Gold and tickets side by side, for the cellar.
    void DrawPurse(float x,float y)
    {
        float pulse=ticketAge<.5f?1-ticketAge*2:0;
        Box(new(x,y,330,58),Ink,pulse>0?Yellow.Lerp(Bronze,1-pulse):Bronze);
        Coin(new V(x+26,y+29),13);
        Text(CashNumber+"G",x+150,y+29,25,CashHue,1,100);
        pen.DrawLine(new V(x+165,y+12),new V(x+165,y+46),Bronze,2);
        TicketGlyph(new V(x+192,y+29),28*(1+.25f*pulse),Yellow,Ink);
        Text("티켓",x+212,y+29,16,Soft,-1);
        Text(run.Tickets+"장",x+318,y+29,25,Yellow,1,62);
        if(ticketAge<2.2f)
        {
            float a=Math.Min(1,(2.2f-ticketAge)*2);
            var box=new Rect2(x+165,y+64,165,30);
            pen.DrawRect(box,new Color(Ink,.85f*a));
            pen.DrawRect(box,new Color(Yellow,.7f*a),false,2);
            Text($"+{ticketGain}장  ·  {ticketWhy}",box.GetCenter().X,box.GetCenter().Y,15,new Color(Yellow,a),0,155);
        }
    }
    void DrawTickets(float x,float y)
    {
        float pulse=ticketAge<.5f?1-ticketAge*2:0;
        Box(new(x,y,160,52),Ink,pulse>0?Yellow.Lerp(Bronze,1-pulse):Bronze);
        TicketGlyph(new V(x+30,y+26),30*(1+.25f*pulse),Yellow,Ink);
        Text("티켓",x+52,y+26,18,Soft,-1);
        Text(run.Tickets+"장",x+148,y+26,24,Yellow,1,70);
        if(ticketAge<2.2f)
        {
            float a=Math.Min(1,(2.2f-ticketAge)*2);
            float lift=Math.Min(10,ticketAge*14);
            var box=new Rect2(x,y+56+10-lift,160,30);
            pen.DrawRect(box,new Color(Ink,.85f*a));
            pen.DrawRect(box,new Color(Yellow,.7f*a),false,2);
            Text($"+{ticketGain}장  ·  {ticketWhy}",box.GetCenter().X,box.GetCenter().Y,15,new Color(Yellow,a),0,150);
        }
    }
    void StakeSound(int before,bool up=true)
    {
        if(run.Stake==before)
        {
            if(run.Series){Say($"판돈 범위 {run.StakeFloor}~{run.StakeLimit}G · 가운데를 누르면 기본 판돈으로 돌아가.");return;}
            Say(!up?$"최소 판돈은 {run.StakeFloor}G야. {Run.MinStake}G와 가진 돈의 {Run.FloorOfPurse}% 중 큰 쪽이지.":run.StakeLimit>=run.Gold?"잔액을 전부 걸었어."
                :run.TableBound?$"이 계약 판 한도는 빚의 {Run.TableShares[run.StakeCap]}%, {run.TableCap}G야."
                :run.BaseBound?$"기본 한도는 빚의 {Run.BaseShare}%, {run.BaseLimit}G야. 돈이 불어나면 가진 돈의 {Run.StakeShares[run.StakeCap]}%까지 열려."
                :$"지금 한도는 가진 돈의 {Run.StakeShares[run.StakeCap]}%, {run.StakeLimit}G야.");
            return;
        }
        sound.Play(run.Stake>before?"select":"remove",1+.04f*Math.Min(10,run.Stake/Run.StakeStep));
        stakePulse=.3f;
    }
    void StakeWheel(int direction)
    {
        int before=run.Stake;
        run.RaiseStake(direction*run.StakeStepNow);
        StakeSound(before,direction>0);
    }
    // Arena hotkeys share their hit boxes with the visible item strip. The vendor keeps its pouch.
    Rect2 SupplyBtn(int i)
    {
        if(QuickBar)return GiftBox(i);
        float step=Math.Min(84,336f/Math.Max(1,HotSlots));
        return new(1222+i*step,744,Math.Min(70,step-6),62);
    }
    // Old saves may hold more kinds than slots; never hide what was bought.
    int HotSlots=>run.PouchSlots;
    Rect2 CardBtn(int i)=>run.CardCap>5?new(418+i*126,672,118,201):new(420+i*151,672,137,201);
    void Text(string s,float x,float y,int size,Color c,int anchor=0,float max=1000)
    {
        if(string.IsNullOrEmpty(s)) return;
        float w=font.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        if(w>max){size=(int)MathF.Floor(size*max/w);w=font.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;}
        V pos=new V(x-(anchor==0?w*.5f:anchor>0?w:0),y+(font.GetAscent(size)-font.GetDescent(size))/2).Round();
        pen.DrawStringOutline(font,pos,s,HorizontalAlignment.Left,-1,size,size>=26?7:4,new Color(.055f,.023f,.065f,c.A*.95f));
        pen.DrawString(font,pos,s,HorizontalAlignment.Left,-1,size,c);
    }
    void Slab(Rect2 r,Color c,float d=6)
    {
        float x=r.Position.X,y=r.Position.Y,a=r.End.X,b=r.End.Y;
        pen.DrawColoredPolygon(new V[]{new(x+d,y),new(a-d,y),new(a,y+d),new(a,b-d),new(a-d,b),new(x+d,b),new(x,b-d),new(x,y+d)},c);
    }
    void Box(Rect2 r,Color fill,Color trim,bool studs=true)=>UiSkin.Panel(pen,r,fill,trim,studs);
    void Button(Rect2 r,string text,Color tint,int size=22,bool enabled=true)
    {
        bool hot=enabled && r.HasPoint(mouse) && !help, held=hot && Input.IsMouseButtonPressed(MouseButton.Left);
        if(!enabled)tint=new("6f625a");
        if(hot)pen.DrawRect(r.Grow(3),new Color(1,.74f,.32f,.16f));
        UiSkin.Key(pen,held?r.Grow(-1):r,tint.Darkened(!enabled?.55f:hot?.05f:.24f),hot?new Color("ffe2a0"):enabled?Brass:Bronze.Darkened(.3f));
        Text(text,r.GetCenter().X,r.GetCenter().Y+(held?1:-1),size,enabled?White:Soft,0,r.Size.X-19);
    }
    void Coin(V p,float r)=>SpinCoin(p,r,.30f);
    void FlatCoin(V p,float r)
    {
        pen.DrawCircle(p,r+1.5f,Ink);pen.DrawCircle(p,r,new Color("dc720b"));pen.DrawCircle(p-new V(0,1),r*.89f,Yellow);
        pen.DrawCircle(p-new V(0,1),r*.66f,new Color("f59912"));
        pen.DrawLine(p-new V(r*.28f,r*.49f),p+new V(-r*.28f,r*.17f),White,Math.Max(1,r*.23f));
        pen.DrawCircle(p+new V(r*.51f,-r*.58f),r*.17f,White);
    }
    void Chip(V p,Color c,float r)
    {
        pen.DrawCircle(p+new V(0,2),r+2,Ink);pen.DrawCircle(p,r,c.Darkened(.25f));
        for(int i=0;i<6;i++)pen.DrawArc(p,r*.8f,i*Mathf.Tau/6,i*Mathf.Tau/6+.51f,5,White,r*.31f);
        pen.DrawCircle(p,r*.66f,Ink);pen.DrawCircle(p,r*.54f,c);
    }
    void Banner(string s,Color c)
    {
        UiSkin.Band(pen,new(0,205,1600,150),new Color(.05f,.015f,.03f,.86f));
        float w=font.GetStringSize(s,HorizontalAlignment.Left,-1,49).X/2+46;
        foreach(int q in new[]{-1,1})
        {
            // A gilded rule and a lozenge on each side of the words.
            pen.DrawPolygon(new V[]{new(800+q*w,278),new(800+q*(w+340),280),new(800+q*w,282)},new[]{Brass,new Color(Brass,0),Brass});
            var o=new V(800+q*(w-8),280);pen.DrawColoredPolygon(new V[]{o+new V(0,-9),o+new V(9,0),o+new V(0,9),o+new V(-9,0)},Brass);
            pen.DrawColoredPolygon(new V[]{o+new V(0,-5),o+new V(5,0),o+new V(0,5),o+new V(-5,0)},Red);
        }
        Text(s,800,280,49,c);
    }
    void DrawTop()
    {
        DrawWallet();
        Box(new(589,7,422,60),Dark,Brass);
        Text($"{run.CalendarDay}일 차",657,37,25,Yellow);
        Text(run.Series?$"{run.Bout}/{run.BoutsToday} 경기":phase==Phase.Betting?"베팅 중":$"생존 {match.Alive}인",794,37,23,White);
        Text("최종 "+match.Goal+"인",929,37,21,Cyan);
        pen.DrawLine(new(721,24),new(721,51),Bronze,2);pen.DrawLine(new(862,24),new(862,51),Bronze,2);
        Button(MenuButton,"메뉴",Bronze,18);
        DrawViewerButton();
    }
    const float LedgerY=12,PurseY=68;
    // The pact line sits in the arena's lower left corner, just above the cabinet.
    const float PactY=500;
    void DrawStrip()
    {
        if(phase==Phase.Betting)
        {
            var pick=run.Pick;
            Chip(new V(46,585),Cyan,16);
            if(pick==null)Text("검투사 한 명을 지목해",74,585,20,White,-1,272);
            else
            {
                Text(pick.Name+"  ·  "+pick.Job,74,573,20,Cyan,-1,268);
                Text("배당 "+Run.FormatOdds(run.OddsQuarters(pick)),74,598,18,Yellow,-1,268);
            }
            Button(StakeMinus,"−"+run.StakeStepNow,Bronze,21,run.Stake>run.StakeFloor);
            Box(StakeBox,Dark,stakePulse>0?Yellow:Brass,false);
            Coin(new(StakeBox.Position.X+27,586),13);
            Text($"판돈 {run.TotalStake}G",StakeBox.GetCenter().X+14,578,23,Yellow,0,178);
            DrawNotch();
            Button(StakePlus,"+"+run.StakeStepNow,Bronze,21,run.Stake<run.StakeLimit);
            Button(StakeAll,run.Stake>=run.StakeLimit?"최소":run.StakeLimit>=run.Gold?"올인":"최대",Red,21,run.StakeLimit>run.StakeFloor);
            DrawBetOutcomes();
            Button(MainBtn,"개전   ▶",Red,27,run.Bets.Count>0 && run.CanStartStake);
        }
        else
        {
            if(aim>=0)DrawPower();
            else if(quickGift && !paused)
                Text($"{Run.Items[run.FirstGift]} 준비  ·  경기장에서 좌클릭을 꾹 눌렀다 놓기",731,585,17,Yellow,0,514);
            else if(recent!=null && comboTime>0)
            {
                var combo=recent.ActionName!=null?rewards[recent.Who.Kind]:null;
                bool grouped=combo?.Last==recent && combo.Terms!=null;
                string expr=grouped?combo.Label+"   "+combo.Terms:recent.Expression;
                if(!grouped && recent.Revalued>0 && (long)recent.Base*recent.Factor+recent.Revalued==recent.Gold)
                    expr=$"{recent.ActionName??recent.Key}  {recent.Base}G ×{recent.Factor}  +  기존 수당 증가분 {recent.Revalued}G";
                float scale=1+Math.Max(0,comboTime-.97f)*1.05f;
                string tail="  =  "+(grouped?combo.Gold:recent.Gold)+"G";
                int sz=(int)(32*scale);
                float width=font.GetStringSize(expr+tail,HorizontalAlignment.Left,-1,sz).X;
                float limit=phase==Phase.Fight?524:682, center=phase==Phase.Fight?733:817;
                if(width>limit)
                {
                    sz=(int)(sz*limit/width);
                    if(sz<18)
                    {
                        expr=grouped?combo.Label:recent.ActionName??recent.Key;
                        sz=24;
                    }
                    width=font.GetStringSize(expr+tail,HorizontalAlignment.Left,-1,sz).X;
                }
                Text(expr,center-width/2,584,sz,recent.Mask!=0?Cyan:White,-1);
                Text(tail,center+width/2,584,sz,Yellow,1);
            }
            else if(phase==Phase.Fight && feedTime>0)
                Text(feedText,733,585,21,feedTint,0,518);
            else Text(phase==Phase.Fight && run.Inventory.Any(n=>n>0)?$"숫자키로 들기  ·  경기장을 꾹 눌렀다 놓기":StakeLine(),phase==Phase.Fight?733:860,586,20,White,0,phase==Phase.Fight?518:600);
            if(phase==Phase.Fight)
            {
                Button(MainBtn,paused?"계속  ▶":aim>=0?"내려놓기":"일시 정지  II",Red,19);
            }
            else Button(MainBtn,run.MoreBouts?"다음 베팅  ▶":"사채업자에게  ▶",Red,21);
        }
    }
    string StakeLine()
    {
        var pick=run.Pick;
        if(pick==null)return $"최종 {match.Goal}인에 들면 (판돈 + 수당 × 최종 연계 + 보너스) × 배당";
        if(phase==Phase.Result)
        {
            if(!pick.Alive)
                return $"판돈 {run.TotalStake}G + 팟 {run.Forfeit}G 몰수"+(run.Actions>0?"    ·    "+CashDetail():"");
            if(Settling && SettleT<StampAt)return $"{pick.Name} 생존  ·  정산 중";
            if(run.Actions>0)return $"생존 배당 {run.Survival}G    ·    {CashDetail()}    →    총 {(long)run.Survival+run.Actions}G";
            return $"(판돈 {run.TotalStake}G + 팟 {run.BankedPot}G) {Run.FormatOdds(run.OddsQuarters(pick))} {(run.RoundedSurvival?"→ 올림":"=")} {run.Survival}G";
        }
        return pick.Alive?$"{pick.Name} 생존 시 {run.SurvivalReturn(pick)}G"
            :$"{pick.Name} 탈락  ·  판돈 {run.TotalStake}G"+(run.Forfeit>0?$"와 판 위의 돈 {run.Forfeit}G":"")+" 몰수";
    }
    // The wager, its tier and the possible return, in place of the old allowance list.
    void DrawStakePanel()
    {
        var frame=new Rect2(31,672,344,194);
        if(autoTab && phase==Phase.Betting){panelTab=0;autoTab=false;}
        if(ChainTab){DrawBuildTable();return;}
        bool lit=stakePulse>0 && phase==Phase.Fight;
        Box(frame,Ink,new Color("69482e"),false);
        var pick=run.Pick;
        void Row(int i,string key,string value,Color tint,bool glow=false)
        {
            float y=694+i*38;
            if(glow)pen.DrawRect(new(37,y-17,332,34),new Color("6a3420"));
            Text(key,49,y,18,Soft,-1,120);
            Text(value,357,y,22,tint,1,206);
            if(i<4)pen.DrawLine(new(47,y+19),new(359,y+19),new Color("3d2a1f"),1);
        }
        if(phase==Phase.Shop)
        {
            Row(0,"빈손이면",$"급전 {run.RushPaid}G · 빚 +{run.RushCost}G",Yellow);
            Row(1,"생존 보상","(판돈 + 팟) × 배당",Cyan);
            Row(2,"탈락","판돈 몰수",Red);
            Row(3,"도장 +1","카드 발동 경기마다",White);
            Row(4,"레벨 +1",$"도장 {Run.TrainingGoal}개 또는 재구매",Yellow);
            return;
        }
        if(phase==Phase.Betting)
        {
            if(run.Series)Row(0,run.MoreBouts?"첫 경기":"마지막 경기",run.MoreBouts?"이후 한 경기 더":"이후 지하실",Cyan);
            else Row(0,run.Has(Run.Perk.AllInPermit)?"올인 허가증":"판돈 범위",$"{run.StakeFloor}~{run.StakeLimit}G",White);
            if(run.Insured) Row(1,"보험료",$"−{run.InsuranceFee}G · 탈락 시 +{run.InsuranceRefund}G",Cyan);
            else if(run.TiedBand) Row(1,"공동 순위","표시된 좌석만 가능",Green);
            else if(run.RestrictedPick) Row(1,"계약 조건",$"{run.PickBand.Min}~{run.PickBand.Max}위만 베팅",Red);
            else if(run.SignedTo(pick)) Row(1,"전속 계약",$"카드 수당 +{50*(run.SignedWins+1)}%",Cyan);
            else if(run.KeepsakeGold>0) Row(1,"유품 상자",$"팟 +{run.KeepsakeGold}G 이월",Cyan);
            else Row(1,"계산 기준",match.Day==1?"생존 배당만":"카드·기록 제외",Soft);
            if(pick==null || !run.CanStartStake)
            {
                Row(2,"상환까지",run.OpeningDebt+"G",Yellow);
                Row(3,"생존 시",pick==null?"선수 선택":"판돈 조정",Soft);
                Row(4,"탈락 시","—",Soft);
            }
            else
            {
                bool rounded=run.Series && ((run.Stake+(long)run.KeepsakeGold)*run.OddsQuarters(pick))%4!=0;
                Row(2,"생존 수령",(run.WinBalance-run.Gold+run.Stake+run.InsuranceFee)+"G"+(rounded?" · 올림":""),Yellow);
                Row(3,"생존 시",RemainingText(run.WinBalance,run.OpeningDebt),run.WinBalance>=run.OpeningDebt?Green:White);
                Row(4,"탈락 시",RemainingText(run.LossBalance,run.LossDebt),run.LossBalance>=run.LossDebt?Green:Red);
            }
            return;
        }
        if(phase==Phase.Result)
        {
            bool won=pick is {Alive:true};
            Row(0,"판돈",run.TotalStake+"G",White);
            Row(1,"수당 × 연계",run.RawPot>0?$"{run.RawPot}G ×{run.ChainFactor}":"0G",Cyan);
            Row(2,won?"최종 팟":"몰수한 팟",run.SettledPot+"G",won?Cyan:Red);
            Row(3,"배당",won?Run.FormatOdds(run.OddsQuarters(pick))+(run.RoundedSurvival?" · 올림":""):"미지급",won?Brass:Soft);
            Row(4,"정산 후 잔액",won && Settling && SettleT<StampAt?"정산 중":$"{run.Gold}G",Yellow);
            return;
        }
        Row(0,"지목",pick==null?"없음":pick.Name,pick==null?Soft:Cyan);
        Row(1,"판돈",run.TotalStake+"G",Yellow);
        Row(2,"판 위의 돈",run.Pot+"G",run.Pot>0?Cyan:White,lit);
        if(pick==null)
        {
            Row(3,"배당","선수 선택",Soft);
            Row(4,"생존 시","-",Soft);
        }
        else if(pick.Alive)
        {
            Row(3,"배당",Run.FormatOdds(run.OddsQuarters(pick)),White);
            Row(4,"생존 시","+"+run.SurvivalReturn(pick)+"G",Yellow);
        }
        else
        {
            Row(3,"배당",Run.FormatOdds(run.OddsQuarters(pick)),Soft);
            Row(4,"탈락","판돈 몰수",Red);
        }
    }
    class Drop {public float X,Y,Speed,Stop,Radius,Angle; public int Bounce;}
    readonly List<Drop> coins=new();
    void Pour(int value)
    {
        int n=Math.Min(25,1+(int)MathF.Sqrt(value)*2);
        for(int i=0;i<n;i++)
        {
            if(coins.Count>175)coins.RemoveAt(0);
            float x=random.Next(1236,1541);
            coins.Add(new Drop{X=x,Y=663-random.Next(10,125),Speed=random.Next(40,210),
                Radius=random.Next(10,16),Angle=random.Next(10),Stop=852-random.Next(1,6)-Math.Min(62,coins.Count*.55f)*(1-Math.Abs(x-1387)/280)});
        }
    }
    void TickCoins(float dt)
    {
        bool hit=false;
        foreach(var d in coins)
        {
            if(d.Bounce>=2)continue;
            d.Speed+=1730*dt;d.Y+=d.Speed*dt;d.Angle+=dt*13;
            if(d.Y>=d.Stop){d.Speed*=-.28f;d.Y=d.Stop;d.Bounce++;hit=true;}
        }
        if(hit)sound.Play("drop",1.18f);
    }
    void DrawCabinet()
    {
        UiSkin.Stone(pen,new(0,548,1600,352),new Color("2a211c"));
        UiSkin.Stone(pen,new(0,553,1600,65),new Color("15100f"));
        UiSkin.Beam(pen,new(-20,545,1640,9),Brass);
        UiSkin.Beam(pen,new(-20,616,1640,7),Bronze);
        Box(new(16,628,374,260),Dark,Bronze);
        Box(new(400,628,780,260),Dark,Bronze);
        Box(new(1190,628,394,260),Dark,Bronze);
        Text(phase==Phase.Result?"베팅 결과":ChainTab?"행동 · 연계":"판   돈",ChainTab?160:205,650,ChainTab?21:23,Brass);
        if(phase is Phase.Betting or Phase.Fight)DrawPanelTab();
        if(!HasReceiptAt(789))Text("카   드",789,650,23,Brass);
        if(!HasReceiptAt(1112))Text(run.Cards.Count+" / "+run.CardCap,1112,651,17,Soft);
        if(phase!=Phase.Fight && run.CanThrow)Text("내  주머니",1387,650,21,Brass);
        DrawStakePanel();
        if(phase==Phase.Fight && run.LastRoute is {} path && match.CurrentTick-run.RouteTick<110)
        {
            var ribbon=new Rect2(604,495,392,38);
            Box(ribbon,new Color("15100e"),Brass,false);
            Text(path,800,514,20,Yellow,0,368);
        }
        for(int i=0;i<run.CardCap;i++)
        {
            var r=CardBtn(i);
            if(i>=run.Cards.Count)
            {
                Box(r,Ink,new Color("493225"),false);
                Text("0"+(i+1),r.GetCenter().X,r.Position.Y+28,17,new Color("765b41"));
                var m=r.GetCenter();pen.DrawCircle(m,29,Ink);pen.DrawArc(m,27,0,Mathf.Tau,36,new Color("76472e"),2);
                Text("+",m.X,m.Y-2,32,Bronze);
                continue;
            }
            DrawOwnedCard(i,r);
        }
        DrawChainMarks();
        DrawCardReceipts();
        DrawPouchBag();DrawHoard();
        foreach(var d in coins)
        {
            if(d.Y<697)continue;
            if(d.Bounce==2) LyingCoin(new(d.X,d.Y),d.Radius,(int)(d.X*3));
            else SpinCoin(new(d.X,d.Y),d.Radius,d.Angle);
        }
        int subtotal=phase==Phase.Shop?CashNumber:Math.Max(0,run.Actions+run.Survival-run.Gold+CashNumber);
        if(run.OpeningChoice)return;
        if(phase==Phase.Fight)
        {
            // Incoming coins fall behind the figures. They must not cover the bet.
            DrawCashFlights();
            DrawPot();
        }
        else
        {
            Text((phase==Phase.Shop?"":"+")+subtotal+"G",1386,700-(CashKick*5),38+(int)(10*CashKick),CashHue,0,310);
            Text(phase==Phase.Shop?"잔액":"이번 경기에 번 돈",1386,729,14,Soft);
        }
    }
}

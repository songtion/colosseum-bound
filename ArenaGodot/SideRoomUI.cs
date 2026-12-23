using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
using K=Run.SideKind;
using P=Run.Proposal;

public partial class Game
{
    static string[] SiteNames=>RoyalStation.Names;
    string NextSiteLabel=>run.Round<SiteNames.Length?$"서명 시 개방  ·  {SiteNames[run.Round]}":
        run.Round+2==run.ContractCount?"서명 후 마지막 계약":"지하실 전 구역 개방 완료";
    static readonly Vector3[] SiteView={Vector3.Left,Vector3.Back,Vector3.Right,new Vector3(-1,0,1).Normalized(),Vector3.Forward};
    static readonly Rect2 DealOk=new(1126,732,382,65),DealBack=new(949,732,160,65),
        DealLess=new(952,253,88,57),DealMore=new(1416,253,88,57),
        PromiseBet=new(949,246,558,122),PromisePay=new(949,379,558,122);
    P deal;
    int dealArg,dealDrop;
    float pressedFor;
    bool holdingDeal,armedDeal;
    bool SideLit(int id)=>id==3?run.PendingRoyal!=0:run.ProposalAt(id)!=null;
    Fighter SideSubject(int id)
    {
        var p=run.ProposalAt(id)??(run.Side.Accepted?.Place==id?run.Side.Accepted:null);
        if(p!=null)return run.SideFighter(p.Person);
        if(id==0 && run.FreedKind>=0)return run.SideFighter(run.FreedKind);
        // The first visit can also be the deadline. Models must be ready
        // for a renewal that takes place without reloading the room.
        return id==2 && run.Pick is {Alive:false}?run.Pick:id==0?match.Fighters.Where(f=>f.Alive)
            .OrderByDescending(f=>f==run.Pick).ThenByDescending(f=>f.Kind==run.Side.Killer)
            .ThenByDescending(f=>run.Souvenir(f)>=0).ThenByDescending(f=>f.Kills).FirstOrDefault():null;
    }
    void ResetSidePanel()
    {
        visitingCell=-1;
        deal=null;dealArg=dealDrop=-1;
        armedDeal=holdingDeal=false;pressedFor=0;
    }
    Station NearbySide()
    {
        var forward=new Vector3(-Mathf.Sin(yaw),0,-Mathf.Cos(yaw));
        for(int i=0;i<5;i++)
        {
            if(i is 0 or 3 || !run.Unlocked(i))continue;
            var d=RoyalStation.Positions[i]-feet;
            if(d.Length()<2.45f && d.Normalized().Dot(forward)>.65f)return Station.Jail+i;
        }
        return Station.Walk;
    }
    void LookSide(int id)
    {
        if(station!=Station.Walk || !run.Unlocked(id) || Nearest()!=Station.Jail+id ||
           id==3 || (id==0 && CellInReach()!=0))return;
        if(run.ProposalAt(id) is not {} p)
        {
            Say(run.Side.Accepted!=null?"오늘 거래는 이미 끝났다.":run.Remaining==0?"먼저 사채업자와 재계약해야 한다.":id switch
            {
                1 when run.Side.Closed==match.Day=>"옆방 도박꾼이 자리를 비웠다.",
                1=>"본 베팅에 쓸 돈 외에 옆방 판돈 5G가 필요하다.",
                2 when run.PendingRoyal==4 || run.Side.Ban>0=>"다음 경기에는 유품을 던질 수 없다.",
                2=>$"유품을 가져가려면 {Run.RelicFee}G가 필요하다.",
                _=>"더 맡길 손가락이 없거나 이번 계약에서 이미 이용했다."
            });
            return;
        }
        ResetSidePanel();deal=p;
        CaptureMouse(false);messageTime=0;station=Station.Jail+id;
        if(p.Kind==K.Neighbor)dealArg=Math.Min(10,run.MaxSideStake);
        var at=RoyalStation.Positions[id];var normal=SiteView[id];
        cam.Position=at+normal*(id==2?2.88f:id is 0 or 3?2.98f:2.54f)+Vector3.Up*(id==2?1.85f:id==4?1.98f:1.56f);
        cam.Fov=id switch{0=>65,1=>62,3=>74,4=>65,_=>58};
        cam.LookAt(at+Vector3.Up*(id switch{0=>1.43f,1=>1.43f,2=>.94f,3=>1.52f,_=>1.32f}));
        cam.RotateY(-Mathf.Atan(.79f*Mathf.Tan(Mathf.DegToRad(cam.Fov*.5f))));
        sound.Play(id switch{0=>"keys",1=>"desk",2=>"drop",3=>"metal",_=>"gate"},.8f);
    }
    bool SideInput(InputEvent ev)
    {
        if(visitingCell>=0)return VisitInput(ev);
        if(station<Station.Jail)return false;
        if(ev is InputEventMouseButton b)
        {
            mouse=b.Position;
            if(!b.Pressed){holdingDeal=false;pressedFor=0;return true;}
            if(b.ButtonIndex==MouseButton.Right){BackSide();return true;}
            if(b.ButtonIndex==MouseButton.Left)SideClick();
        }
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(k.Keycode is Key.E or Key.Tab or Key.Escape)BackSide();
            else if(k.Keycode is Key.Space or Key.Enter && deal is {Hold:false})ConfirmSide();
        }
        return true;
    }
    void BackSide()
    {
        if(armedDeal){armedDeal=holdingDeal=false;pressedFor=0;}
        else ReturnToWalk();
    }
    bool DropItem=>deal.Kind==K.Relic && run.ItemKindsHeld>=run.ItemCap;
    bool DropTrait=>deal.Kind==K.RareCard && run.Cards.Count>=run.CardCap;
    int[] DealChoices()=>deal.Kind switch
    {
        K.Release=>run.Cards.Where(run.CanHonor).ToArray(),
        K.Bribe=>match.Fighters.Where(f=>f.Alive && f.Kind!=deal.Person).Select(f=>f.Kind).ToArray(),
        K.RareCard=>new[]{deal.A,deal.B},_=>Array.Empty<int>()
    };
    int[] DropChoices()=>DropItem?Enumerable.Range(0,run.ItemKindsHeld).Select(run.ItemSlot).ToArray():
        DropTrait?Enumerable.Range(0,run.Cards.Count).ToArray():Array.Empty<int>();
    static Rect2 OptionBtn(int i,int count,bool lower)
    {
        int cols=Math.Min(3,Math.Max(1,count));float w=560f/cols;
        return new(949+i%cols*w,(lower?504:382)+i/cols*51,w-6,45);
    }
    void SideClick()
    {
        if(deal==null || SideVotePending)return;
        if(DealBack.HasPoint(mouse)){BackSide();return;}
        if(DealOk.HasPoint(mouse)){ConfirmSide();return;}
        if(armedDeal)return;
        if(deal.Kind==K.Promise && (PromiseBet.HasPoint(mouse) || PromisePay.HasPoint(mouse)))
        {
            dealArg=PromisePay.HasPoint(mouse)?1:-1;
            sound.Play("select");return;
        }
        if(deal.Kind==K.Neighbor && (DealLess.HasPoint(mouse)||DealMore.HasPoint(mouse)))
        {
            dealArg=Math.Clamp(dealArg+(DealMore.HasPoint(mouse)?5:-5),5,Math.Max(5,run.MaxSideStake));
            sound.Play("select");
        }
        foreach(bool low in new[]{false,true})
        {
            var options=low?DropChoices():DealChoices();
            for(int i=0;i<options.Length;i++)if(OptionBtn(i,options.Length,low).HasPoint(mouse))
            {
                if(low)dealDrop=options[i];else dealArg=options[i];
                sound.Play("select");return;
            }
        }
    }
    void ConfirmSide()
    {
        if(deal==null || run.SideBlock(deal,dealArg,dealDrop)!=null || SideVotePending)return;
        if(!armedDeal){armedDeal=true;sound.Play("desk");return;}
        if(deal.Hold){holdingDeal=true;pressedFor=0;return;}
        CommitSide();
    }
    void TickSidePanel(float dt)
    {
        if(visitingCell>=0){if(prisoners[visitingCell]==null)ReturnToWalk();return;}
        if(station<Station.Jail || deal==null)return;
        if(run.ProposalAt(deal.Place)!=deal){ReturnToWalk();return;}
        if(!holdingDeal)return;
        if(!Input.IsMouseButtonPressed(MouseButton.Left) || !DealOk.HasPoint(mouse) || !GetWindow().HasFocus())
        {
            holdingDeal=false;pressedFor=0;return;
        }
        pressedFor+=dt;
        if(pressedFor>=1)CommitSide();
    }
    void CommitSide()
    {
        holdingDeal=false;pressedFor=0;
        if(deal.Shared)
        {
            var (f,b,t,c)=Run.Orders(deal,dealArg);
            if(ProposeSide(f,b,t,c))return;
        }
        ResolveSide(true);
    }
    void ResolveSide(bool accepted)
    {
        armedDeal=holdingDeal=false;
        if(!accepted || deal==null)return;
        if(!run.AcceptSide(deal,dealArg,dealDrop)){Say("조건이 달라져 거래를 취소했다.");return;}
        if(deal.Kind==K.Release)AddFreedName(deal.Name);
        sound.Play(deal.Kind switch{K.Release=>"gate",_ when deal.Cuts>0=>"rend",_=>"buy"},.82f);
        ReturnToWalk();
        PlaceCamera();
        Say(run.Side.Receipt);
        SaveNow();
    }
    // Memorials live outside the current contract. They never confer rewards.
    string releasedNames;
    void AddFreedName(string fighter)
    {
        if(IsCheck)return;
        var names=FreedNames();
        releasedNames=string.Join("  ·  ",new[]{fighter}.Concat(names.Split("  ·  ",StringSplitOptions.RemoveEmptyEntries))
            .Distinct().Take(24));
        using var file=FileAccess.Open("user://freed-seats.txt",FileAccess.ModeFlags.Write);
        file?.StoreString(releasedNames);
    }
    string FreedNames()=>releasedNames??=IsCheck || !FileAccess.FileExists("user://freed-seats.txt")?"":
        FileAccess.GetFileAsString("user://freed-seats.txt");

    string SideGateLine()
    {
        string order=run.FreedKind>=0?"석방 · "+run.SideFighter(run.FreedKind).Name:
            run.BribeKind>=0?"매수 · "+run.SideFighter(run.BribeKind).Name:run.CoercedKind>=0?"협박 · "+run.SideFighter(run.CoercedKind).Name:"";
        if(run.Side.Accepted is {Shared:true})order="";
        if(run.PendingRoyal>0)order=("칙령 · "+Run.RoyalTitle(run.PendingRoyal)+"  "+order).TrimEnd();
        return string.Join("    /    ",new[]{run.Side.Receipt,order,run.Side.Ban>0?$"투척 봉인 {run.Side.Ban}경기":""}.Where(s=>s!=""));
    }
    // Every offer shows the decision, its outcome and the payment separately.
    // The full promise rows are clickable; confirming twice still commits once.
    void DrawPromise(P p)
    {
        bool buying=dealArg==1;
        void Option(Rect2 r,bool paid)
        {
            bool selected=buying==paid;
            var tint=selected?Cyan:Bronze;
            var fill=selected?new Color("162522"):new Color("1b1310");
            Box(r,fill,!armedDeal && r.HasPoint(mouse)?White:tint,false);
            float y=r.Position.Y;
            pen.DrawCircle(new(973,y+26),8,Ink);
            pen.DrawArc(new(973,y+26),8,0,Mathf.Tau,24,tint,2);
            if(selected)pen.DrawCircle(new(973,y+26),4,Cyan);
            Text(paid?"즉시 구매":"다음 경기",994,y+26,18,selected?Cyan:Brass,-1);
            Text(paid?"베팅 조건 없음":p.Name+"에게 베팅",971,y+62,24,White,-1,354);
            Text(paid?"거래 확정 즉시 지급":p.Name+"   2명 이상 처치 + 생존",971,y+95,18,selected?White:Soft,-1,355);
            Text(paid?$"{run.PromisePrice}G":"무료",1326,y+26,20,paid && run.Gold<run.PromisePrice?Red:Yellow,1,136);
            pen.DrawLine(new(1344,y+16),new(1344,y+106),tint,1);
            TicketGlyph(new(1424,y+39),46,Yellow);
            Text($"티켓 +{(paid?1:run.PromiseTickets)}장",1424,y+84,22,Yellow,0,141);
        }
        Option(PromiseBet,false);Option(PromisePay,true);
        Text(buying?"다음 경기에서 누구에게 베팅해도 티켓 유지":"다른 선수에게 베팅하거나 조건 미달 시 티켓 없음",
            1228,530,17,buying?Cyan:Soft,0,550);
    }

    void DrawNeighbor(P p)
    {
        int gross=p.Return(dealArg);
        string refund=p.Event switch
        {
            Run.SideBet.Duel=>"두 선수 모두 생존 또는 동시 탈락",
            Run.SideBet.Cliff=>"동시 첫 탈락의 원인이 다르거나 예언주 사용",
            Run.SideBet.DuelKills=>"같은 선수에게 베팅 또는 처치 수 동률",
            _=>null
        };
        Button(DealLess,"−5G",Bronze,21,!armedDeal && dealArg>5);
        Button(DealMore,"+5G",Bronze,21,!armedDeal && dealArg<run.MaxSideStake);
        Text("판돈",1141,281,19,Brass);
        Text($"{dealArg}G",1248,281,34,Yellow,0,173);
        Text($"최대 {run.MaxSideStake}G   /   배당 {Run.FormatOdds(p.Factor)}"+(dealArg*p.Factor%4==0?"":"   ·   1G 미만 버림"),1228,335,18,White);
        int count=refund==null?2:3;
        void Outcome(int index,string label,string amount,string result,Color tint)
        {
            float gap=568f/count, x=949+index*gap, mid=x+(gap-10)/2;
            Slab(new(x,365,gap-10,122),Ink.Lerp(tint,.095f));
            pen.DrawRect(new(x+7,365,gap-24,3),tint);
            Text(label,mid,391,18,tint);
            Text(amount,mid,428,28,tint,0,gap-22);
            Text(result,mid,465,17,White,0,gap-20);
        }
        Outcome(0,"적중 수익",$"+{gross-dealArg}G",$"총 {gross}G 지급",Yellow);
        Outcome(1,"실패 손실",$"−{dealArg}G","지급 없음",Red);
        if(refund!=null)Outcome(2,"무효","0G",$"{dealArg}G 반환",Cyan);
        string rule=refund!=null?"무효 조건   "+refund:p.Event==Run.SideBet.Dry?
            "지난 경기 처치왕의 이번 경기 처치 수 기준":p.Name+" 탈락 시 적중   ·   낙사 포함";
        Text(rule,1228,527,18,refund!=null?Cyan:White,0,550);
        Text("본 베팅과 별도 정산   ·   카드 효과 제외",1228,573,17,Soft);
    }

    void DealRow(float y,string label,string value,Color hue)
    {
        Slab(new(949,y-27,558,54),Ink.Lerp(hue,.075f));
        pen.DrawRect(new(949,y-21,4,42),hue);
        Text(label,970,y,17,hue,-1,100);
        Text(value,1081,y,22,White,-1,409);
    }
    void DrawDealTerms(P p)
    {
        var f=run.SideFighter(p.Person);
        switch(p.Kind)
        {
            case K.Promise:
                DrawPromise(p);
                break;
            case K.Bribe:
                DealRow(272,"다음 경기","베팅 대상 자유",Cyan);
                DealRow(338,"개전 6초",p.Name+" → "+(dealArg<0?"공격할 표적 선택":run.FighterName(run.SideFighter(dealArg))),Yellow);
                Text(f.Personality switch
                {
                    "앙심"=>"앙심   ·   피격 시 공격자에게 표적 변경 가능",
                    "집요함"=>"집요함   ·   6초 이후에도 추격 가능",
                    _=>"선택한 표적 우선 공격   ·   처치 보장 없음"
                },1228,530,17,Soft,0,548);
                break;
            case K.Threat:
                DealRow(272,"다음 경기","베팅 대상 자유",Cyan);
                DealRow(338,"개전 6초",p.Name+" 근접전 우선",Yellow);
                DealRow(404,"불이익",p.Name+" 방어력 −20%",Red);
                Text("6초 후 근접전 우선 및 방어력 감소 해제",1228,486,18,Soft);
                break;
            case K.Release:
                DealRow(272,"석방 결과",p.Name+" 퇴장 → 같은 직업 신인 출전",Cyan);
                DealRow(338,"즉시 보상","지난 경기 발동 카드 1장  Lv. +1",Yellow);
                Text(run.SignedTo(f)?"영구 퇴장   ·   전속 계약 종료":"이번 도전에서 영구 퇴장",1228,530,18,Red);
                break;
            case K.Neighbor:
                DrawNeighbor(p);
                break;
            case K.Relic:
                DealRow(272,"유품 효과",Run.ItemInfo[Run.RelicStart+p.Person],Yellow);
                DealRow(338,"다음 경기","직접 투척   ·   다른 선수도 획득 가능",Cyan);
                ItemIcon(Run.RelicStart+p.Person,new(1228,422),84);
                Text(DropItem?"경기 후 소멸   /   버릴 후원품 1개 선택":"사용하지 않아도 경기 후 소멸",1228,482,17,DropItem?Red:Soft);
                break;
            case K.Delay:
                DealRow(272,"남은 경기",$"1 → 2경기   ·   미납액 {run.Due}G 유지",Yellow);
                DealRow(338,"제한","추가 경기에는 조기 상환 보상 없음",Soft);
                break;
            case K.Note:
                DealRow(272,"쪽지 효과",run.NoteEffect(p.A),Yellow);
                DealRow(338,"적용 기간","지금부터 이번 도전 종료까지",Cyan);
                break;
            case K.Sixth:
                DealRow(272,"카드 칸","5 → 6칸   ·   이번 도전 종료까지",Yellow);
                DealRow(338,"적용 효과","6장 모두 수당 지급   ·   연계 최대 5줄",Cyan);
                break;
            case K.RareCard:
                DealRow(272,"즉시 보상","희귀 카드 1장 선택",Yellow);
                DealRow(338,"제한","선택한 카드 판매 및 전당 금지",Red);
                int peek=OptionBtn(0,2,false).HasPoint(mouse)?p.A:OptionBtn(1,2,false).HasPoint(mouse)?p.B:dealArg;
                Text(peek>=0?CardDescription(peek,1):"카드에 마우스를 올려 효과 확인",1228,454,16,White,0,548);
                if(DropTrait)Text("교체할 카드 1장 선택",1228,486,16,Red);
                break;
        }
        foreach(bool low in new[]{false,true})
        {
            var options=low?DropChoices():DealChoices();
            for(int i=0;i<options.Length;i++)
            {
                int key=options[i];var rect=OptionBtn(i,options.Length,low);
                string label=low?DropItem?Run.Items[key]:Run.Traits[run.Cards[key]].Name:
                    p.Kind==K.Bribe?run.FighterName(run.SideFighter(key)):Run.Traits[key].Name;
                bool chosen=(low?dealDrop:dealArg)==key;
                Button(rect,label,chosen?Yellow:Bronze,17,!armedDeal || chosen);
            }
        }
        if(p.Place==0)
        {
            Text($"{f.Job}   /   {f.Personality}   /   {match.Day-f.FirstDay+1}경기 생존   /   현재 체력 {f.Hp}/{f.MaxHp}",
                1228,579,18,Cyan,0,546);
            if(FreedNames().Length>0)Text("석방자    "+FreedNames(),437,814,18,Brass,0,700);
        }
        if(p.Cuts>0 && p.Kind!=K.RareCard)
        {
            Text($"남은 손가락   {10-run.Fingers} → {10-run.Fingers-p.Cuts}",1228,440,28,Red);
            Text("봉인 중에도 후원품 보관   ·   진통주로 봉인 해제 불가",1228,510,18,Soft,0,546);
            Text("봉인 해제 후에도 조준선은 절반만 표시",1228,552,17,Soft);
        }
    }
    string DealPrice(P p)
    {
        if(p.Cuts>0)return $"손가락 {p.Cuts}개 절단   ·   투척 봉인 {run.Side.Ban+p.Cuts}경기";
        int price=p.Kind==K.Neighbor?dealArg:p.Kind==K.Promise && dealArg==1?run.PromisePrice:p.Fee;
        if(price==0)return "무료   ·   오늘의 거래 기회 사용";
        return price>run.Gold?$"필요 {price}G   ·   보유 {run.Gold}G":$"지불 {price}G   ·   잔액 {run.Gold}G → {run.Gold-price}G";
    }
    string DetailChoice(P p)
    {
        if(p.Kind==K.Promise)return dealArg==1?"즉시 티켓 +1장":p.Name+"에게 베팅 후 2명 이상 처치 + 생존";
        if(DropTrait && dealDrop>=0)return Run.Traits[run.Cards[dealDrop]].Name+" 포기 → "+Run.Traits[dealArg].Name;
        if(DropItem && dealDrop>=0)return Run.Items[dealDrop]+" 폐기 → "+p.Title;
        if(p.Kind==K.RareCard && dealArg>=0)return Run.Traits[dealArg].Name+" 획득";
        if(p.Kind==K.Release && dealArg>=0)return Run.Traits[dealArg].Name+$"  Lv.{run.LevelOf(dealArg)} → {run.LevelOf(dealArg)+1}";
        if(p.Kind==K.Bribe && dealArg>=0)return p.Name+" → "+run.FighterName(run.SideFighter(dealArg));
        return p.Kind==K.Neighbor?$"적중 시 총 {p.Return(dealArg)}G 지급":p.Title;
    }

    void DrawSidePanel()
    {
        if(visitingCell>=0){DrawVisit();return;}
        if(deal is not {} p)return;
        var accent=p.Cuts>0?Red:p.Place==0?Cyan:Yellow;
        const float cx=1228;
        Box(new(910,86,636,746),new Color("100d0bf8"),Bronze);
        string context=p.Shared && CoopLive?"공동 투표":p.Kind switch
        {
            K.Promise=>"두 방식 중 하나 선택",K.Neighbor=>"다음 경기 적중 조건",_=>"오늘의 제안"
        };
        Text(SiteNames[p.Place]+"    /    "+context,950,138,18,accent,-1,536);
        Text(p.Title,950,191,34,White,-1,552);
        pen.DrawLine(new(950,227),new(1502,227),Bronze,2);
        DrawDealTerms(p);
        pen.DrawLine(new(950,618),new(1502,618),Bronze,2);
        string why=run.SideBlock(p,dealArg,dealDrop);
        Text(DealPrice(p),cx,652,22,accent,0,554);
        Text(why??(armedDeal?"최종 확인   /   "+DetailChoice(p):"하루 1회 거래   ·   확정 후 다른 거래 불가"),cx,695,17,why==null?White:Red,0,556);
        Button(DealBack,armedDeal?"취소":"돌아가기",Bronze,19);
        string action=p.Kind==K.Promise?(dealArg==1?"티켓 구매":"베팅 약속"):p.Kind==K.Neighbor?"옆방 내기":"거래";
        Button(DealOk,!armedDeal?action+" 확인":p.Hold?"1초간 누르기":p.Shared && CoopLive?"투표 요청":action+" 확정",accent,22,why==null);
        if(holdingDeal)pen.DrawRect(new(DealOk.Position.X,DealOk.End.Y-6,DealOk.Size.X*pressedFor,6),Red);
    }
    void DrawRoyalOrder()
    {
        pen.DrawRect(new(0,0,1600,52),Colors.Black);
        pen.DrawRect(new(0,735,1600,165),new Color("090706f9"));
        pen.DrawLine(new(0,735),new(1600,735),Bronze,2);
        Text($"제 1 번 석     /     황 제 의   명 령",800,760,16,Brass);
        Text(Run.RoyalTitle(match.Royal),800,803,35,Yellow);
        Text(Run.RoyalRule(match.Royal)+(run.RoyalTickets==0?"":$"    ·    적중 시 티켓 +{run.RoyalTickets}"),800,853,21,White);
    }
    void DrawSideStatus()
    {
        if(phase is not (Phase.Betting or Phase.Fight) || EntryLive || hover!=null || aim>=0)return;
        string line=run.Side.Receipt;
        if(run.Side.Accepted is {Kind:K.Promise} p)
        {
            var f=run.SideFighter(p.Person);
            line=run.Side.PaidPromise?"티켓 1장 구매 완료  ·  베팅 대상 자유":
                run.Pick==null?p.Name+$"에게 베팅  ·  2명 이상 처치 + 생존 시 티켓 +{run.PromiseTickets}장":
                run.Pick.Kind!=p.Person?p.Name+"에게 베팅 안 함  ·  약속 보상 없음":
                !f.Alive?p.Name+" 탈락  ·  약속 보상 없음":
                p.Name+$"   {f.Kills}명 처치  ·  "+(f.Kills>=2?"":$"{2-f.Kills}명 추가 처치 + ")+$"생존 시 티켓 +{run.PromiseTickets}장";
        }
        if(run.Side.Accepted is {Kind:K.Neighbor,Event:Run.SideBet.DuelKills} wager && run.Pick?.Kind==wager.Person)
            line=$"같은 선수에게 베팅  ·  옆방 판돈 {run.Side.Amount}G 반환";
        if(match.Bribed>=0 && run.Side.Accepted?.Kind!=K.Bribe)
            line+="  "+run.SideFighter(match.Bribed).Name+" → "+run.SideFighter(match.BribeTarget).Name+" · 매수";
        if(match.Coerced>=0 && run.Side.Accepted?.Kind!=K.Threat)
            line+="  "+run.SideFighter(match.Coerced).Name+" · 협박";
        if(match.Royal>0)
        {
            string effect=match.Royal==4?$"황금 수당 {run.Side.GoldHits}/3":Run.RoyalRule(match.Royal);
            line=Run.RoyalTitle(match.Royal)+"  ·  "+effect+(line!=""?"   /   "+line:"");
        }
        if(line!="" && run.GoalShift==0 && !run.Stirred)
        {
            var details=line.Split("  ·  ",2);
            Box(new(293,12,281,51),Ink,Bronze,false);
            Text(details[0],434,details.Length==1?37:28,16,Yellow,0,260);
            if(details.Length>1)Text(details[1],434,48,14,White,0,260);
            return;
        }
        if(line=="" || ShowingCall || messageTime>0 || (run.GoalShift!=0 || run.Stirred) && new Rect2(293,12,281,51).HasPoint(mouse))return;
        float width=Math.Min(826,UiForge.Face(16).GetStringSize(line,HorizontalAlignment.Left,-1,16).X+38);
        Slab(new(800-width/2,88,width,30),new Color("100d0ced"),6);
        Text(line,800,103,16,Brass,0,width-25);
    }
}

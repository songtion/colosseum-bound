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
        if(id>=Run.Pain)DrawBuildMark(id,frame,trim);
        else if(id<Etched)DrawPrint(oaths,5,id,frame,trim);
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
        Run.Pain=>shortForm?"이후 정타":"피격 → 이후 정타",
        8=>shortForm?"이후 정타":"스킬 → 이후 정타",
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
            Run.Pain=>$"받은 피해 {match.Taken[f.Kind]}",8=>$"스킬 {f.Casts}회",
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
        else guide="같은 카드를 사면 도장은 유지되고 즉시 레벨 +1  ·  카드를 팔거나 교체하면 성장 초기화";
        Text(guide,790,585,20,Yellow,0,716);
    }
    static bool IsStakeCard(int id) => id is >=Run.HighRoller and <=Run.Cautious;
    string StakeEffect(int id,int level) => id switch
    {
        Run.HeadPrice when run.Series=>run.HeadValue(level)+"G",
        Run.HeadPrice=>level==1?"판돈 10%":$"10% ×{Run.LevelRate(level)}",
        Run.AllFunds=>$"연계 +{run.StakeBoost(id,level)}",
        Run.Cautious=>$"첫 ×{run.StakeBoost(id,level)}",
        _=>$"×{run.StakeBoost(id,level):0.##}"
    };
    static int NextCardLevel(int level)=>(int)Math.Min(Run.MaxCardLevel,(long)level+1);

    // Compare the unit that changes: a proc's wage, a multiplier step, or a
    // non-gold reward. A multiplier card doesn't earn a flat wage of its own.
    string CardEffect(int id,int level)
    {
        if(id is Run.Rampage or Run.Echo)return $"{Run.CopyChance(id,level)}%";
        if(run.Series && id is 24 or 40 or 44 or 63 or 65 or Run.Heart or Run.Archmage)
            return $"+{100*Run.SeriesBonus(id,1,Run.LevelBoost(level)):0.##}%";
        if(id is Run.Heart or Run.Archmage)return $"+{50*Run.LevelBoost(level):0.#}%";
        if(id==Run.HeadPrice && phase!=Phase.Shop && run.Cards.IndexOf(id) is >=0 and var head)
            return run.CardValueAtLevel(head,level)+"G";
        if(IsStakeCard(id))return StakeEffect(id,level);
        var trait=run.CardSpec(id);
        if(trait.Gain>0)
        {
            int slot=run.Cards.IndexOf(id);
            long wage=slot>=0?run.CardValueAtLevel(slot,level):Math.Min(int.MaxValue,(long)trait.Gain*Run.LevelRate(level));
            return wage+"G";
        }
        double boost=Run.LevelBoost(level);
        return id switch
        {
            21=>level<=4?$"{20+10*level}%":$"{Run.SalvageCap}% + 판돈 {10L*(level-4)}%",
            24 or 40 or 65=>$"+{.5*boost:0.###}",
            30 or 36=>$"×{1+boost:0.###}",
            31=>$"티켓 {level}장",
            37=>$"×{1+.5*boost:0.###}",
            44=>$"+{5*boost:0.##}%",
            50 or 56 or 60=>$"+{.25*boost:0.###}",
            51=>$"+{.04*boost:0.###}",
            59=>$"복제 ×{boost:0.##}",
            61=>$"+{15L*level}G",
            62 or 64=>$"×{1L+level}",
            63=>$"+{boost:0.##}",
            _=>trait.Badge
        };
    }
    // Match the body to the current unit payout. Only the first gold token
    // is a wage; later amounts can be a permanent increment or a refund.
    string SeriesCondition(int id)=>id switch
    {
        Run.HighRoller=>$"개전 배당 {Run.FormatOdds(Run.BigPrice)} 이상",
        Run.HeadPrice=>"처치마다",
        Run.AllFunds=>"오늘 마지막 경기",
        _=>"오늘 첫 경기 또는 직전 베팅 실패"
    };
    string CardDescription(int id,int level)
    {
        var trait=run.CardSpec(id);
        string effect=CardEffect(id,level),text=trait.Explain;
        if(Run.Route(id) is {} route)return $"{route} 판정 추가 · {effect} 지급. 실제 피해 없이 카드만 발동";
        if(run.Series && Run.HasMilestone(id))return $"{BaseTrigger(id)} +{effect} · {Run.MilestoneRule(id)} (레벨 ×{Run.LevelRate(level)})";
        if(run.Series && id is 24 or 40 or 44 or 63 or 65 or Run.Heart or Run.Archmage)
            return id switch
            {
                24=>$"정타 10회마다 모든 수당 {effect} · 경기당 최대 +25%",
                40=>$"내 선수가 낙사시킬 때마다 판 전체 배수 {effect}",
                44=>$"상태이상마다 카드 수당 {effect} · 최대 +20%",
                63=>$"수당 지급마다 다음 수당 {effect} · 경기당 최대 +25%",
                65=>$"연속 생존마다 수당 {effect} · 최대 +25% · 탈락 시 초기화",
                Run.Heart=>$"힘 10당 피격 수당 {effect} · 최대 +25%",
                _=>$"지능 10당 스킬 수당 {effect} · 최대 +25%"
            };
        if(id==Run.Pain)return $"내 선수가 정타를 맞거나 피격 판정이 생길 때마다 {effect}";
        if(id==Run.Heart)return $"힘 10당 피격 수당 {effect} · 패링을 피격으로 바꿔도 적용";
        if(id==Run.Archmage)return $"지능 10당 스킬 수당 {effect} · 카드로 만든 스킬에도 적용";
        if(id==Run.Rampage)return $"민첩 10당 {effect} 확률로 한 행동의 수당 2배 · 복제 중첩 불가";
        if(id==Run.Echo)return $"{effect} 확률로 스킬 수당 2배 · 복제 중첩 불가";
        if(run.Series && IsStakeCard(id))
        {
            string condition=SeriesCondition(id);
            return id switch
            {
                Run.HighRoller=>$"{condition}이면 카드 수당 {effect}",
                Run.HeadPrice=>$"처치마다 판돈 ×1.6 반올림 후 ×{Run.LevelRate(level)}",
                Run.AllFunds=>$"{condition}에 {effect} · 첫 수당부터 적용",
                _=>$"{condition} 시 첫 카드 수당 ×{run.StakeBoost(id,level)}"
            };
        }
        if(trait.Gain>0)
        {
            string wage=trait.Gain+"G";
            int at=text.IndexOf(wage,StringComparison.Ordinal);
            if(at>=0)text=text[..at]+effect+text[(at+wage.Length)..];
        }
        if(level<=1)return text;
        double boost=Run.LevelBoost(level);
        return id switch
        {
            21=>$"탈락 시 판 위의 돈 {effect} 회수. 판돈 보너스는 회수액이 있을 때 지급",
            24=>$"정타 10번마다 이번 경기 모든 카드 배수 {effect}",
            30=>$"바로 왼쪽 카드 수당 {effect}. 대신 경기마다 남은 빚 +3%",
            31=>$"한 경기에서 3줄 이상 연계하면 {effect} 지급",
            33=>$"8초 내 연속 처치 시 {effect}. 더블이면 모든 카드 ×{1+boost:0.##}, 트리플이면 ×{1+3*boost:0.##}",
            36=>$"경기장 바깥 20%에 서 있는 동안 모든 카드 {effect}",
            37=>$"모든 카드 {effect}. 밀려나는 거리 1.5배. 분쇄·담보 불가",
            40=>$"상대를 낙사시킬 때마다 판 위의 돈 전체 배수 {effect}",
            41=>$"상태이상 2종이 동시에 걸리면 {effect}. 이후 그 경기 모든 카드 ×{1+boost:0.##}",
            44=>$"상태이상 1회당 카드 수당 {effect}. 20회까지 누적",
            48=>$"마지막 처치 시 {effect} · 단독 생존 시 판돈의 {750L*Run.LevelRate(level)}% 추가",
            50=>$"처치 1회당 점수판 배수 {effect}. 한 경기 4회까지 적용",
            51=>$"피해 100을 줄 때마다 판 위의 돈 전체 배수 {effect}",
            54=>$"도움 1회당 {effect} · 도움왕이면 판돈의 {150L*Run.LevelRate(level)}% 추가",
            56=>$"연속 생존 1회당 다음 점수판 배수 {effect}. 4회 누적. 탈락 시 초기화",
            59=>$"바로 왼쪽 기록 카드의 점수판 수당 {effect}. 배수 카드는 제외",
            60=>$"잘린 손가락 1개마다 모든 카드 배수 {effect}",
            61=>$"다른 카드를 팔 때 판매 카드 레벨당 {effect} 지급",
            62=>$"급전 수령액 {effect}. 추가 빚과 잘리는 손가락 수는 그대로",
            63=>$"카드 지급마다 다음 카드 수당 배수 {effect}. 다음 경기에는 ×1로 초기화",
            64=>$"4줄 이상 연계하고 생존하면 이번 경기 카드 수익 {effect}",
            65=>$"연속 생존 1회당 카드 수당 배수 {effect}. 탈락하면 ×1로 초기화",
            _=>text
        };
    }
    string CardUpgrade(int id,int level)=>$"Lv{level} 강화  ·  {CardEffect(id,level)}";
    bool PendingSeal(int slot)=>phase==Phase.Fight && slot>=0 && (run.TrainingMask & 1<<slot)!=0;
    void SealMarks(V center,int id,bool pending)
    {
        int count=run.Training[id];
        for(int i=0;i<Run.TrainingGoal;i++)
        {
            var p=center+V.Right*(i-(Run.TrainingGoal-1)*.5f)*15;
            bool earned=i<count, active=pending && i>=count && i<count+run.StampsFor(id);
            var tint=active?Cyan:earned?Yellow:Brass;
            pen.DrawColoredPolygon(new[]{p+V.Up*6,p+V.Right*5,p+V.Down*6,p+V.Left*5},tint);
            DrawOrnament(p,active?Cyan:earned?Yellow:Ink);
        }
    }
    void CardGrowthTip(int id,Rect2 r,int slot,bool buying)
    {
        int level=slot<0?1:run.CardLevels[slot],next=NextCardLevel(level);
        bool pending=PendingSeal(slot);
        int marks=run.Training[id];
        bool ready=pending && marks+run.StampsFor(id)>=Run.TrainingGoal;
        float x=r.Position.X,y=r.End.Y-68;
        pen.DrawLine(new(x+15,y),new(x+520,y),Bronze);
        Text("도장",x+23,y+21,16,Soft,-1);
        SealMarks(new(x+88,y+21),id,pending);
        pen.DrawLine(new(x+126,y+10),new(x+126,y+32),Bronze);
        Text($"Lv{level}  {CardEffect(id,level)}",x+216,y+21,18,White,0,162);
        Text("→",x+322,y+21,18,Brass);
        Text($"Lv{next}  {CardEffect(id,next)}",x+430,y+21,18,ready?Cyan:Yellow,0,178);
        string rule=buying && slot>=0?$"같은 카드 구매 시 즉시 Lv{next}  ·  도장 유지"
            :id is 61 or 62?$"{(id==61?"다른 카드 판매":"급전 수령")}마다 도장 +{run.StampsFor(id)}  ·  {Run.TrainingGoal}개 모으면 레벨 +1"
            :pending?ready?"이번 경기 발동  ·  정산 시 레벨 +1":$"이번 경기 발동  ·  탈락해도 정산 시 도장 +{run.StampsFor(id)}"
            :$"탈락해도 발동한 경기마다 도장 +{run.StampsFor(id)}  ·  {Run.TrainingGoal}개 모으면 레벨 +1";
        if(run.Paper==Run.Forgery.Condemned && !pending && !(buying && slot>=0))
        {
            string action=id==61?"다른 카드 판매":id==62?"급전 수령":"발동 경기";
            rule=$"{action}마다 {run.StampRule}  ·  다음 +{run.StampsFor(id)}  ·  {Run.TrainingGoal}개 모으면 레벨 +1";
        }
        Text(rule,x+270,y+47,16,pending?Cyan:Soft,0,496);
    }

    // Conditions are live while wagering and locked on entry.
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
        if(run.Series)return id switch
        {
            Run.HighRoller=>($"배당 {Run.FormatOdds(Run.BigPrice)} 이상",Soft),
            Run.AllFunds=>($"오늘 {run.BoutsToday}경기째",Soft),
            _=>("첫 경기·패배 후",Soft)
        };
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
        int level=buying?NextCardLevel(current):Math.Max(current,1);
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
        if(run.Series)
        {
            line=CardDescription(id,level);
            note=id switch
            {
                Run.HighRoller=>"개전 후 배당이 달라져도 조건 유지",
                Run.HeadPrice=>$"제{run.Round+1}계약  ·  처치당 {boost}",
                Run.AllFunds=>"하루에 한 번  ·  추가 판돈 없음",
                _=>"동시에 발동한 첫 수당은 모두 적용"
            };
        }
        float x=r.Position.X,y=r.Position.Y;
        if(run.Series)status=Run.PathName(id)+" · "+(owned>=0?$"Lv{run.CardLevels[owned]}":status);
        Text(status,x+519,y+34,19,run.Series?BuildTint(id):Cyan,1,171);
        Text(line,x+163,y+82,19,White,-1,354);
        Text(note,x+163,y+112,17,Soft,-1,354);
        pen.DrawLine(new(x+15,y+155),new(x+520,y+155),Bronze);
        bool head=id==Run.HeadPrice;
        string link=head?"연계에 포함":"연계 카드 수는 그대로";
        if(phase==Phase.Shop)
        {
            Text($"{boost}  ·  {link}",x+270,y+176,17,Yellow,0,506);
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
        string linked=run.Series?run.LinkedNames(id):null;
        bool bonus=run.Series && Run.HasMilestone(id);
        float height=bonus?(lesson?295:id is 10 or 46?260:236):IsStakeCard(id)?198:lesson?226:partner>=0 || linked!=null?192:159;
        // Keep the formula and the source card visible even during a payout.
        // Put the shelf inspection to the right of the glass so all prices
        // and the other two cards remain visible when comparing them.
        float total=height+68;
        var r=saleSlot>=0 ? new Rect2(1038,106,540,total)
            : phase==Phase.Shop ? PopupNear(new V(540,total))
            : new Rect2(Math.Clamp(cx-270,18,1042),536-total,540,total);
        float x=r.Position.X, y=r.Position.Y;
        Slab(new Rect2(r.Position+new V(5,6),r.Size).Grow(5),new Color(0,0,0,.6f));
        Box(r,new Color("1c1411"),Brass);
        DrawEtching(id,new(x+14,y+14,131,131),Bronze);
        int owned=run.Cards.IndexOf(id);
        CardGrowthTip(id,r,owned,saleSlot>=0);
        r.Size=new V(r.Size.X,height);
        Text(c.Name,x+163,y+34,25,White,-1,177);
        pen.DrawLine(new(x+162,y+58),new(x+520,y+58),Bronze,2);
        if(IsStakeCard(id)){StakeCardTip(id,r,owned,saleSlot>=0);return;}
        string status=owned>=0?$"{c.Tag}  ·  Lv{run.CardLevels[owned]}":c.Rarity switch{2=>"희귀",1=>"고급",_=>"일반"};
        if(owned>=0 && saleSlot>=0)status=$"보유 Lv{run.CardLevels[owned]}  ·  강화";
        if(offer)status=$"시작 · {(run.Series?Run.PathName(id):c.Tag)} · 티켓 2장";
        if(run.Series && !offer)status=Run.PathName(id)+" · "+(owned>=0?run.SlotTag(owned):c.Tag)+" · "+
            (owned>=0?$"Lv{run.CardLevels[owned]}":status);
        if(saleSlot>=0 && !run.FreeCard && run.OpeningDiscount(id))status="첫날 할인 · 티켓 2장";
        Text(status,x+519,y+34,19,run.Series?BuildTint(id):Cyan,1,171);
        if(bonus){BonusTip(id,r,owned>=0?run.CardLevels[owned]:1,lesson,example);return;}
        string text=CardDescription(id,owned>=0?run.CardLevels[owned]:1);
        if(lesson)
        {
            if(example)Text(LastAction(id),x+163,y+82,18,Soft,-1,356);
            Text(text,x+163,y+(example?111:86),18,White,-1,356);
            Text(StarterAction(id),x+163,y+(example?139:116),18,Yellow,-1,356);
            pen.DrawLine(new(x+15,r.End.Y-68),new(x+521,r.End.Y-68),Bronze);
            Text((example?"다음 경기 1회 · 판돈의 40%":$"이번 경기 1회 · 판돈의 40% (+{run.StarterBonusAmount}G)")+" · 생존 배당 적용",x+270,r.End.Y-46,18,Cyan,0,505);
            string note=id==3?"마지막 처치로 경기가 끝나면 추가금 없음":
                offer?"시작 두 칸 중 먼저 산 한 장에만 적용":"일반 카드 수당은 계속 지급";
            Text(note,x+270,r.End.Y-20,16,Soft,0,505);
            return;
        }
        if(linked!=null)Text("카드 연계    "+linked,x+270,r.End.Y-24,18,Cyan,0,510);
        else if(partner>=0)Text($"연계 추천  ·  {Run.Traits[partner].Name}와 같은 경기에서 발동",x+270,r.End.Y-24,18,Cyan,0,510);
        if(Run.Route(id) is {} route)
        {
            Text($"{route}  ·  {CardEffect(id,owned>=0?run.CardLevels[owned]:1)}",x+163,y+86,21,Yellow,-1,354);
            Text("추가 판정은 카드만 발동 · 실제 피해 없음",x+163,y+118,16,White,-1,354);
            return;
        }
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
        var trait=run.CardSpec(id);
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
        string badge=id==21 && level>4?$"+{10L*(level-4)}%":CardEffect(id,level);
        Text(badge,x,y+141,22,pulse>0?White:Yellow,0,66);
        if(run.TwinCard==id)Text("쌍둥이 ×2",x,y+12,14,Cyan,0,110);
        // Chain, sale and fighter-fit marks all share the top edge. Put the
        // level and a pending cyan seal on the foot of the etching instead.
        bool pending=PendingSeal(i);
        var tab=new Rect2(x-47,y+106,94,22);
        Slab(tab.Grow(1),pending?Cyan:level>1?Brass:Bronze,5);
        Slab(tab,Ink,4);
        Text($"Lv{level}",x-22,y+117,15,level>1?Yellow:White,0,40);
        SealMarks(new(x+21,y+117),id,pending);
        Text(trait.Name,x,y+164,19,White,0,118);
        bool showGoal=run.Series && Run.HasMilestone(id) && phase is Phase.Betting or Phase.Fight;
        if(showGoal)Text(run.BuildProgress(id,level,compact:true),x,y+185,15,Cyan,0,122);
        else if(IsStakeCard(id) && phase is Phase.Betting or Phase.Fight)
        {
            var (state,tint)=StakeCondition(id);
            Text(state,x,y+185,15,tint,0,121);
        }
        else if(run.StarterReady(id))
            Text(StarterAction(id,true)+" +40%",x,y+185,15,Cyan,0,121);
        if(!showGoal && run.Series && !IsStakeCard(id) && !run.StarterReady(id))
            Text(Run.Route(id)??Run.PathName(id),x,y+185,15,BuildTint(id),0,120);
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

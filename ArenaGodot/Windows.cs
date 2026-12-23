using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    void ShopClick()
    {
        if(ShopExtrasClick())return;
        if(RefreshBtn.HasPoint(mouse))
        {
            if(run.Shuffle()){sound.Play("buy");messageTime=0;}
            else Say("다시 뽑기에는 골드가 필요해.");
            return;
        }
        for(int i=0;i<run.Sale.Length;i++)
        {
            int slot=i,id=run.Sale[i];
            if(id<0 || !SaleBtn(i).HasPoint(mouse))continue;
            var t=Run.Traits[id];
            int price=run.CardPrice(id);
            // For a full hand, quote only after the player picks the old card.
            if(run.NeedsExchange(slot))
            {
                if(!run.BuyTrait(slot,run.Tickets<price))Say("티켓 부족  ·  "+CreditStatus);
                else sound.Play("select");
            }
            else Purchase(run.LevelOf(id)>0?t.Name+" 레벨 업":t.Name,price,credit=>run.BuyTrait(slot,credit));
            return;
        }
        var stock=run.ItemStock;
        for(int i=0;i<stock.Length;i++)
        {
            int item=stock[i];
            if(!GoodsBtn(i).HasPoint(mouse))continue;
            if(run.Inventory[item]>0){Say("같은 후원품은 하나만 들고 간다.");sound.Play("remove");return;}
            if(run.ItemKindsHeld>=run.ItemCap)
            {Say($"후원품 {run.ItemCap}칸 모두 사용 중"+(run.ItemCap<Run.MaxItemSlots?"  ·  확장 주머니로 칸 추가 가능":""));sound.Play("remove");return;}
            Purchase(Run.Items[item],run.ItemCost(item),credit=>run.BuyItem(item,credit),gold:true);return;
        }
        if(run.Selection<0){CardSwapClick();return;}
        for(int i=0;i<run.Cards.Count;i++)
        {
            int slot=i;
            if(!CardBtn(slot).HasPoint(mouse))continue;
            var t=Run.Traits[run.Sale[run.Selection]];
            Purchase(Run.Traits[run.Cards[slot]].Name+" → "+t.Name,run.CardPrice(run.Sale[run.Selection]),credit=>run.Replace(slot,credit));return;
        }
    }
    void DrawShop()
    {
        Box(new(724,75,850,532),new("22141b"),Bronze);
        Box(new(730,10,686,55),Ink,Brass);
        Text("지하 자판기",759,38,24,White,-1);
        Text($"{run.CalendarDay}일 차   /   계약 {run.Round+1} · {run.ContractCount}",1040,38,20,Soft);
        Coin(new(1248,38),15);DrawBalance(1392,38);
        Text("카드 매입",754,116,25,Brass,-1);
        Text("카드 3장 동시 교체",1304,116,17,Soft,1);
        Button(RefreshBtn,run.ShuffleCost==0?"다시 뽑기  무료":"다시 뽑기  "+run.ShuffleCost+"G",Bronze,20,run.Gold>=run.ShuffleCost);
        Box(new(32,23,563,57),Ink,Bronze);
        Text("빚 "+run.Due+"G",53,51,21,Red,-1,148);
        Text(CreditStatus,570,51,19,run.CanCredit?White:Soft,1,350);
        for(int i=0;i<run.Sale.Length;i++)
        {
            var r=SaleBtn(i);
            bool hot=run.Selection==i || r.HasPoint(mouse);
            Box(r,hot?Wine:Ink,hot?Yellow:Bronze,false);
            if(run.Sale[i]<0){Text("판매 완료",r.GetCenter().X,r.GetCenter().Y,21,Soft);continue;}
            int id=run.Sale[i];
            var c=Run.Traits[id];
            int price=run.CardPrice(id), level=run.LevelOf(id);
            float x=r.Position.X, y=r.Position.Y;
            DrawEtching(id,new Rect2(x+12,y+12,112,112),hot?Yellow:Bronze);
            Text(c.Name,x+136,y+30,22,White,-1,114);
            if(Run.Rare(id))Text("희귀",x+136,y+62,18,Yellow,-1,114);
            Text(run.FreeCard?"첫 장 무료":"티켓 "+price+"장",x+136,y+101,25,run.FreeCard?Cyan:run.Tickets<price?Red:Yellow,-1,114);
            pen.DrawLine(new(x+14,y+137),new(r.End.X-14,y+137),Bronze);
            Paragraph(CardDescription(id,Math.Max(1,level)),x+16,y+162,17,229,White,3,25);
            // What the purchase changes for this rack.
            string note=level>0?CardUpgrade(id,NextCardLevel(level)):"새 카드";
            pen.DrawRect(new(x+10,r.End.Y-41,165,31),new Color("241916"));
            Text(note,x+92,r.End.Y-26,16,level>0?Yellow:Soft,0,157);
            Button(ShredBtn(i),run.ShredPrice==0?"분쇄":"분쇄 "+run.ShredPrice+"장",new Color("7d7468"),14,run.CanShred(i) && run.Tickets>=run.ShredPrice);
        }
        string tip=run.Selection>=0?"아래에서 교체할 카드 선택  ·  우클릭 취소":$"발동한 경기마다 {run?.StampRule??"도장 1개"}  ·  도장 {Run.TrainingGoal}개 또는 같은 카드 구매 시 레벨 +1";
        DrawGoodsRow(ref tip);
        Text(tip,1152,575,18,run.Selection>=0 || goodAim>=0?Yellow:Soft,0,790);
    }
    void DrawEnding()
    {
        if(phase==Phase.Lost){DrawExecution();return;}
        Box(new(791,211,733,444),Dark,Brass);
        Text(run.Series?$"{run.ContractCount}차 전액 상환":"전액 상환",1157,299,51,Yellow);
        Text(!run.Series?"빚은 끝났어. 오늘부턴 자네 돈이야.":
            run.NextTarget>run.ContractCount?$"다음 도전 해금  ·  {run.NextTarget}차까지 상환":"최고 목표 달성  ·  8차까지 모두 갚았다.",1157,397,25,White);
        Text($"{run.CalendarDay}일 차   ·   남은 빚 {run.Due}G   ·   잔액 {run.Gold}G",1157,run.Series?436:464,22,Soft);
        if(run.Series)Button(WinVault,HeirloomNames[run.ContractCount-5]+"  ·  금고 열기",Bronze,23);
        Button(EndBtn,"시작 메뉴",Red,29);
    }
    void DrawHelp()
    {
        pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.71f));
        var sheet=new Rect2(299,106,1002,679);
        UiSkin.Hang(pen,sheet);Box(sheet,Ink,Brass);UiSkin.Stakes(pen,544,1056,113);
        Text("콜로세움 바운드",800,165,36,Yellow);
        string[] rows={
            "선수 위에 마우스를 올려 정보를 확인해. 클릭하면 베팅과 함께 정보창이 고정돼. 빈 곳을 클릭하면 창만 닫혀.",
            "전투력은 스킬과 성격을 빼고 계산해. 약할수록 배당이 높아.",
            "상성: 힘(강타·중갑) > 민첩(관통·경갑) > 지능(마법·천옷) > 힘. 유리하면 피해 ×1.2, 불리하면 ×0.85.",
            run?.Series==true?"하루 2경기. 첫 계약은 기본 20G, 최대 40G. +/− 버튼이나 휠로 조절한다. 기본 배당은 전투력 순위와 생존 인원으로 정해진다.":$"한 선수에게 베팅. 기본 판돈은 최소 {Run.MinStake}G 또는 잔액 {Run.FloorOfPurse}% 중 큰 금액부터. 올인 허가증을 받으면 잔액 전부 베팅 가능.",
            "생존 보상은 (판돈 + 카드 수당 × 최종 연계 + 판 위 보너스) × 배당. 판돈 비례 보상은 베팅이 확정된 금액 기준.",
            "첫 상점에서 먼저 산 시작 카드의 동작을 이으면 다음 경기 한 번, 판돈의 40%가 판 위에 추가돼.",
            $"카드가 발동한 경기마다 탈락해도 {run?.StampRule??"도장 1개"}. {Run.TrainingGoal}개 모으면 레벨 +1. 같은 카드를 또 사면 도장은 그대로 두고 즉시 레벨 +1.",
            run?.Series==true?"카드 계열은 직업 제한이 없어. 잔상으로 회피를 정타로, 마력검으로 정타 3회를 스킬로 이어 공명을 터뜨려.":"관중 열기가 가득 차면 열광이 터져. 앵콜 같은 열광 카드와 조항이 이때 돈을 벌어.",
            run?.Series==true?"추가 판정은 카드만 발동해. 변환 카드는 행동당 한 번, 수당 복제는 최대 두 배. 능력치 증가는 그 경기만 유지돼.":"경기가 끝나면 점수판에서 기록 카드가 터져. 칭호는 관련 카드나 조항이 있을 때만 돈이 돼.",
            "재계약마다 쪽지 3장 중 1장 선택. 흰 쪽지는 계속 유지되고 붉은 쪽지는 다음 계약에 적용돼. 밀랍에 마우스를 올리면 효과 확인.",
            "한 경기에서 서로 다른 수당이 터지면 ×2 → ×3 → ×4 → ×6. 먼저 쌓은 수당까지 전부 새 배수를 받아. 다음 경기부터 다시 시작해.",
            "공용주는 지목 전에 골라. 협동은 과반이 동의해야 해. 폭탄주를 낸 사람은 맞히면 병값에도 배당을 받아.",
            "첫 경기 무료 후원품은 연막 구슬 또는 돌풍 부채. 선수 발밑을 조준하고 왼쪽 버튼을 흰 선까지 눌렀다 떼면 투척.",
            "지하실에서 WASD로 이동하고 E로 책상, 자판기, 철문을 이용해. 책상에 카드를 맡겨 빚을 깔 수도 있어.",
            "돈이 모자라면 마감 전 한 번 외상으로 후원품과 술을 살 수 있어. 정가의 1.5배가 빚에 더해져.",
            run?.Series==true?"잔액이 5G 미만이면 손가락을 담보로 급전을 받는다. 급전의 1.5배가 빚에 더해진다.":$"잔액이 {Run.MinStake}G 미만이면 손가락을 담보로 빚의 {Run.RushShare}%를 빌려. 급전의 1.5배가 빚에 더해지고 투척 궤적은 절반만 보여.",
            "기본 재계약 보상은 티켓 1장. 건너뛴 경기당 1장 추가. 재계약으로 카드는 받지 않아.",
            "마지막 빚을 갚으면 승리해. 상환금에 마우스를 올리면 계약 조건이 보여."};
        for(int i=0;i<rows.Length;i++)Text(rows[i],800,204+27*i,19,i%2==0?White:Soft,0,940);
        Text("Esc  메뉴    스페이스  개전·정지    휠·↑↓  판돈    1~4  투척    F11  전체 화면",800,680,20,Cyan);
        Text("클릭해서 닫기",800,725,22,Yellow);
    }
}

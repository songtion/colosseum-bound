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
            {Say($"후원품 칸 {run.ItemCap}칸이 가득 찼다. 재계약 쪽지로 칸을 늘릴 수 있다.");sound.Play("remove");return;}
            Purchase(Run.Items[item],Run.ItemPrice[item],credit=>run.BuyItem(item,credit),gold:true);return;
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
        Text($"{match.Day}일 차   /   계약 {run.Round+1} · 4",1040,38,20,Soft);
        Coin(new(1248,38),15);DrawBalance(1392,38);
        Text("카드 매입",754,116,25,Brass,-1);
        Text("카드 3장 동시 교체",1304,116,17,Soft,1);
        Button(RefreshBtn,"다시 뽑기  티켓 "+run.ShufflePrice+"장",Bronze,20,run.Tickets>=run.ShufflePrice);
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
            Text("["+c.Tag+"]"+(Run.Rare(id)?" 희귀":""),x+136,y+62,18,Run.Rare(id)?Yellow:Cyan,-1,114);
            Text("티켓 "+price+"장",x+136,y+101,25,run.Tickets<price?Red:Yellow,-1,114);
            pen.DrawLine(new(x+14,y+137),new(r.End.X-14,y+137),Bronze);
            Paragraph(c.Explain,x+16,y+162,17,229,White,3,25);
            // What the purchase changes for this rack.
            int same=run.Cards.Count(k=>Run.Traits[k].Tag==c.Tag);
            string note=level>=Run.MaxCardLevel?"최대 레벨":level>0?$"Lv{level+1} 강화  ·  수당 ×{Run.LevelRate(level+1)}"
                :same>0?$"{c.Tag} 카드 {same+1}장  →  서로 ×{same+1}":"새 태그";
            pen.DrawRect(new(x+10,r.End.Y-41,165,31),new Color("241916"));
            Text(note,x+92,r.End.Y-26,16,level>0 || same>0?Yellow:Soft,0,157);
            Button(ShredBtn(i),run.ShredPrice==0?"분쇄":"분쇄 "+run.ShredPrice+"장",new Color("7d7468"),14,run.CanShred(i) && run.Tickets>=run.ShredPrice);
        }
        string tip=run.Selection>=0?"아래에서 교체할 카드 선택  ·  우클릭 취소":"같은 태그는 서로 곱해지고, 같은 카드는 레벨이 올라";
        DrawGoodsRow(ref tip);
        Text(tip,1152,575,18,run.Selection>=0 || goodAim>=0?Yellow:Soft,0,790);
    }
    void Inspect(Fighter f)
    {
        // Laid out on a 688×510 sheet, then drawn at K so it covers less of the arena.
        const float K=.77f,w=688,h=510;
        var p=actors[f.Kind].Base;
        float gap=56,x=p.X>800?p.X-w*K-gap:p.X+gap,y=140;
        V At(float px,float py)=>new(x+px*K,y+py*K);
        void Fill(float px,float py,float pw,float ph,Color c)=>pen.DrawRect(new(At(px,py),new V(pw,ph)*K),c);
        void Put(string s,float px,float py,int size,Color c,int anchor=0,float max=1000)
        {
            var a=At(px,py);
            Text(s,a.X,a.Y,Mathf.RoundToInt(size*K),c,anchor,max*K);
        }
        Box(new(x,y,w*K,h*K),new("1a1213"),Brass);
        Put((f.Legend?"★ ":"")+f.Name+(f.Survived>0?" "+Roman(f.Survived+1):"")+"  ·  "+f.Job,24,32,25,f.Legend?LegendGold:White,-1,300);
        Put(f.Profile+"  /  "+f.Weapon,w-21,32,18,Soft,1,330);
        // What the bet pays comes first.
        Put($"배당 {Run.FormatOdds(run.OddsQuarters(f))}",24,76,30,Yellow,-1,220);
        Put($"판돈 {run.TotalStake}G  →  생존 시 {run.SurvivalReturn(f)}G",w-21,76,23,Yellow,1,420);
        int power=RankOf(f,g=>g.Power),life=RankOf(f,g=>g.MaxHp);
        Put($"전투력 {f.Power}",24,120,21,White,-1,140);
        Put($"({power}위)",172,120,21,RankColor(power),-1,70);
        Fill(256,106,360,28,Ink);
        Fill(259,109,354f*f.Hp/f.MaxHp,22,new Color("99212f"));
        Put($"HP {f.Hp} / {f.MaxHp}",436,120,17,White);
        Put($"({life}위)",w-21,120,19,RankColor(life),1,60);
        var tags=Tags(f);
        float tx=24;
        void Chip(string s,Color c)
        {
            float cw=24+s.Length*17;
            Fill(tx,146,cw,30,new Color(c.R*.25f,c.G*.25f,c.B*.25f));
            Fill(tx,146,cw,2,c);
            Put(s,tx+cw/2,161,17,c,0,cw);
            tx+=cw+10;
        }
        if(f.Legend)Chip("전설",LegendGold);
        foreach(var t in tags.Strong)Chip(t,RankGood);
        if(tags.Weak!=null)Chip(tags.Weak,RankBad);
        if(!f.Legend && tags.Strong.Length==0 && tags.Weak==null)Chip("평범",Soft);
        pen.DrawLine(At(22,192),At(w-22,192),Bronze,2);
        void Stat(int i,string key,string value,Func<Fighter,float> rank)
        {
            float sx=i<4?24:w/2+14,sy=220+(i%4)*32;
            int r=RankOf(f,rank);
            Put(key,sx,sy,18,Soft,-1,100);
            Put(value,sx+186,sy,20,White,1,80);
            Put($"({r}위)",sx+200,sy,18,RankColor(r),-1,70);
        }
        Stat(0,"공격력",f.Attack.ToString(),g=>g.Attack);
        Stat(1,"공격 속도",f.Speed.ToString("0.00"),g=>g.Speed);
        Stat(2,"치명타",$"{f.Crit*100:F0}%",g=>g.Crit);
        Stat(3,"사거리",$"{f.Reach:F1}",g=>g.Reach);
        Stat(4,"방어",f.Defense+"%",g=>g.Defense);
        Stat(5,"회피",$"{f.Dodge*100:F0}%",g=>g.Dodge);
        Stat(6,"패링",$"{f.Parry*100:F0}%",g=>g.Parry);
        Stat(7,"이동 속도",f.MoveSpeed.ToString("0.00"),g=>g.MoveSpeed);
        pen.DrawLine(At(22,334),At(w-22,334),Bronze,2);
        void Ability(int i,string label,string name,string detail,Color tint)
        {
            float sy=362+45*i;
            Fill(16,sy-20,w-32,40,i%2==0?Ink:new Color("241916"));
            Fill(16,sy-19,4,38,tint);
            Put(label,31,sy,17,Soft,-1,74);
            Put(name,112,sy,19,tint,-1,170);
            Put(detail,294,sy,17,White,-1,372);
        }
        if(f.HasArt)
            Ability(0,"무기",f.ArtName+"  "+f.ArtCooldown.ToString("0.#")+"초",f.ArtDesc,ArtTint);
        else
            Ability(0,"무기",f.ElementName+"  누적",f.ElementDesc,AilmentFxColors[f.WeaponElement]);
        Ability(1,"스킬",f.Skill+"  "+f.Cooldown.ToString("0.#")+"초",f.SkillDesc,Brass);
        Ability(2,"패시브",f.EquippedPassive+(f.PassiveSpent?" · 소진":" · 1회"),f.EquippedTrigger,PassiveTint);
        Ability(3,"성격",f.Personality,f.PersonalityDesc,Cyan);
        if(run.Cards.Count>0)FitStamps(f);
    }
    void DrawResult()
    {
        pen.DrawRect(new Rect2(0,0,1600,548),new Color(0,0,0,.5f));
        Box(new(416,87,768,446),Dark,Brass);
        Text($"{match.Day}일 차   ·   최종 {match.Goal}인",800,129,29,White);
        int i=0;
        foreach(var f in match.Fighters.Where(f=>f.Alive))
        {
            float step=match.Goal>=4?184:211, half=match.Goal>=4?86:95;
            float x=800+(i++-(match.Goal-1)*.5f)*step;
            var color=run.Bets.Contains(f)?Mark(f):White;
            Box(new(x-half,163,half*2,129),Ink,color==White?Bronze:color,false);
            Text(f.Name,x,191,23,color,0,half*2-12);
            Text(f.Job+"   "+f.Hp+" HP",x,227,17,White,0,half*2-14);
            Text(f.Kills+" 처치   "+f.Assists+" 도움",x,263,17,Soft,0,half*2-14);
        }
        var pick=run.Pick;
        pen.DrawLine(new(463,308),new(1137,308),Bronze,2);
        // Interest on the gold held back is paid whatever happens to the pick.
        int interest=Math.Min(run.Actions,run.SavingsQuote), rest=run.Actions-interest;
        bool alive=pick is {Alive:true};
        Text(alive?$"판 위의 돈  +{rest}G":"판 위의 돈  0G"+(run.Forfeit>0?"  (몰수)":""),595,interest>0||(!alive && rest>0)?330:344,20,alive?Cyan:Red,0,255);
        if(interest>0)Text($"예치 이자  +{interest}G",595,358,17,Cyan,0,255);
        if(!alive && rest>0)Text($"보험·유언장 등  +{rest}G",595,interest>0?382:358,17,Cyan,0,255);
        if(pick!=null && pick.Alive)
            Text($"생존  판돈 {run.TotalStake}G {Run.FormatOdds(run.OddsQuarters(pick))} = {run.Survival}G",937,344,22,White,0,381);
        else Text($"{pick?.Name} 탈락  ·  판돈 {run.TotalStake}G 몰수",937,344,22,Red,0,381);
        Text("+"+(run.Actions+run.Survival)+"G",800,397,42,Yellow);
        Button(ResultBtn,"사채업자에게  ▶",Red,23);
    }
    void DrawEnding()
    {
        if(phase==Phase.Lost){DrawExecution();return;}
        Box(new(791,211,733,444),Dark,Brass);
        Text("전액 상환",1157,299,51,Yellow);
        Text("빚은 끝났어. 오늘부턴 자네 돈이야.",1157,397,25,White);
        Text($"{match.Day}일 차   ·   남은 빚 {run.Due}G   ·   잔액 {run.Gold}G",1157,464,22,Soft);
        Button(EndBtn,"시작 메뉴",Red,29);
    }
    void DrawHelp()
    {
        pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.71f));
        Box(new(299,106,1002,679),Dark,Brass);
        Text("검투장 8번석",800,165,36,Yellow);
        string[] rows={
            "검투사 위에 마우스를 올려 기술을 확인해. 지목한 선수가 죽이거나 죽을 때 화면이 다가가며 느려져.",
            "전투력은 스킬과 성격을 빼고 계산해. 약할수록 배당이 높아.",
            $"계약마다 사채업자가 밑천을 빌려줘. 한 명만 지목하고 판돈은 그 계약 빚의 {Run.StakeShares[0]}%까지 걸어. 재계약 쪽지로 {Run.StakeShares[1]}%, 올인까지 열려.",
            "최종 3명과 2명이 번갈아 생존해. 살아남으면 판돈 × 배당, 죽으면 판돈을 잃어.",
            "카드로 번 돈은 판 위에 쌓여. 지목 선수가 살아남아야 받고, 죽으면 전부 날아가.",
            "같은 태그 카드는 서로 곱해지고, 같은 카드를 또 사면 레벨이 올라. Lv2는 수당 3배, Lv3은 5배야.",
            $"판돈이 {Run.TierFloor[1]}G부터 카드 수당 ×2, {Run.TierFloor[2]}G부터 ×3이야. 판돈과 남긴 돈이 둘 다 있으면 이자가 붙어.",
            "관중 열기가 가득 차면 잠깐 카드 수당이 두 배야. 둘째 날부터는 돌발 이벤트가 터져.",
            "빚을 다 갚고 재계약할 때 쪽지 셋 중 하나를 골라. 붉은 쪽지는 다음 계약에 붙는 특약이야.",
            "한 경기에 같은 태그 카드가 여러 장 터지면 그때부터 연계 배수가 붙어. 순서와 자리는 상관없어. 이변은 지목 선수의 운이야.",
            "자판기 암거래 물건은 주머니에 넣었다가 베팅 화면에서 써. 안 살 카드는 분쇄할 수 있어.",
            "후원품은 칸마다 하나, 처음 2칸이고 쪽지로 4칸까지 늘어. 숫자키나 칸으로 집고, 떨어뜨릴 곳을 좌클릭으로 길게 눌렀다 떼. 붉은 함정은 떨어진 곳 주변 선수에게 걸려.",
            "지하실에서 WASD로 이동하고 E로 책상, 자판기, 철문을 이용해. 책상에 카드를 맡겨 빚을 깔 수도 있어.",
            "잔액이 모자라면 마감 전 한 번 외상으로 살 수 있어. 정가의 1.5배가 빚에 더해져.",
            "완납 후 남은 경기를 건너뛰면 압류품을 받아. 계약을 갱신하면 새 돈을 빌려 다음 판으로 가.",
            "마지막 빚을 갚으면 승리해. 상환금에 마우스를 올리면 계약 조건이 보여."};
        for(int i=0;i<rows.Length;i++)Text(rows[i],800,204+29*i,19,i%2==0?White:Soft,0,940);
        Text("Esc  메뉴    스페이스  개전·정지    휠·↑↓  판돈    1~4  투척    F11  전체 화면",800,680,20,Cyan);
        Text("클릭해서 닫기",800,725,22,Yellow);
    }
}

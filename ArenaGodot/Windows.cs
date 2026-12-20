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
        Text($"{match.Day}일 차   /   계약 {run.Round+1} · {Run.Debts.Length}",1040,38,20,Soft);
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
            Paragraph(c.Explain,x+16,y+162,17,229,White,3,25);
            // What the purchase changes for this rack.
            string note=level>=Run.MaxCardLevel?"최대 레벨":level>0?CardUpgrade(id,level+1):"새 카드";
            pen.DrawRect(new(x+10,r.End.Y-41,165,31),new Color("241916"));
            Text(note,x+92,r.End.Y-26,16,level>0?Yellow:Soft,0,157);
            Button(ShredBtn(i),run.ShredPrice==0?"분쇄":"분쇄 "+run.ShredPrice+"장",new Color("7d7468"),14,run.CanShred(i) && run.Tickets>=run.ShredPrice);
        }
        string tip=run.Selection>=0?"아래에서 교체할 카드 선택  ·  우클릭 취소":"한 경기에서 서로 다른 카드가 터지면 연계가 올라. 같은 카드를 사면 레벨이 올라";
        DrawGoodsRow(ref tip);
        Text(tip,1152,575,18,run.Selection>=0 || goodAim>=0?Yellow:Soft,0,790);
    }
    void Inspect(Fighter f)
    {
        const float K=.77f,w=688;
        bool enchanted=match.Royal==5 && f.HasArt;
        bool ordered=f.Pressured || f.Kind==match.Bribed;
        float extra=(enchanted || ordered) ? 45 : 0,h=532+extra;
        var p=actors[f.Kind].Base;
        float gap=56,x=Math.Clamp(p.X>800?p.X-w*K-gap:p.X+gap,10,1590-w*K),y=126-extra*K;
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
            float sx=i<4?24:w/2+14,sy=214+(i%4)*28;
            int r=RankOf(f,rank);
            Put(key,sx,sy,18,Soft,-1,100);
            Put(value,sx+186,sy,20,White,1,80);
            Put($"({r}위)",sx+200,sy,18,RankColor(r),-1,70);
        }
        Stat(0,"공격력",f.Attack.ToString(),g=>g.Attack);
        Stat(1,"방어력",f.Defense+"%",g=>g.Defense);
        Stat(2,"체력",f.MaxHp.ToString(),g=>g.MaxHp);
        Stat(4,"힘",f.Strength.ToString(),g=>g.Strength);
        Stat(5,"민첩",f.Agility.ToString(),g=>g.Agility);
        Stat(6,"지능",f.Intellect.ToString(),g=>g.Intellect);
        Put($"힘 체력{f.MaxHp}·패링{f.Parry*100:F0}%   민첩 공속{f.Speed:0.00}·회피{f.Dodge*100:F0}%·이속{f.MoveSpeed:0.0}   지능 치명{f.Crit*100:F0}%·사거리{f.Reach:F1}",24,294,14,Soft,-1,640);
        // Class matchup against today's field: 힘 > 민첩 > 지능 > 힘.
        string Foes(int edge)=>string.Join("·",match.Fighters.Where(g=>g!=f && f.Edge(g)==edge).Select(g=>g.Job));
        Put(Fighter.Groups[f.Group]+" "+f.TypeLabel,24,318,15,Brass,-1,130);
        Put("▲ "+Foes(1),160,318,15,RankGood,-1,250);
        Put("▽ "+Foes(-1),424,318,15,RankBad,-1,240);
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
            Ability(0,"공격",f.ArtName+"  "+f.ArtCooldown.ToString("0.#")+"초",f.ArtDesc,ArtTint);
        else
            Ability(0,"공격",f.ElementName+"  누적",f.ElementDesc,AilmentFxColors[f.WeaponElement]);
        Ability(1,"스킬",f.Skill+"  "+f.Cooldown.ToString("0.#")+"초",f.SkillDesc,Brass);
        Ability(2,"패시브",f.EquippedPassive+(f.PassiveSpent?" · 소진":" · 1회"),f.EquippedTrigger,PassiveTint);
        Ability(3,"성격",f.Personality,f.PersonalityDesc,Cyan);
        if(enchanted)
            Ability(4,"무기고",f.ElementName+"  누적",f.ElementDesc,AilmentFxColors[f.WeaponElement]);
        else if(ordered)
        {
            var target=match.Fighters.Find(g=>g.Kind==match.BribeTarget);
            if(f.Pressured)
                Ability(4,"거래","협박","첫 6초간 근접 우선 · 방어력 −20%",Red);
            else
                Ability(4,"거래","매수","첫 6초간 "+target?.Name+" 추격"+(f.Personality=="앙심"?" · 피격 시 보복":""),Yellow);
        }
        if(run.Cards.Count>0)FitStamps(f);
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
        Text("콜로세움 바운드",800,165,36,Yellow);
        string[] rows={
            "검투사 위에 마우스를 올려 기술을 확인해. 지목한 선수가 죽이거나 죽을 때 화면이 다가가며 느려져.",
            "전투력은 스킬과 성격을 빼고 계산해. 약할수록 배당이 높아.",
            "상성: 힘(강타·중갑) > 민첩(관통·경갑) > 지능(마법·천옷) > 힘. 유리하면 피해 ×1.2, 불리하면 ×0.85.",
            $"한 선수에게 베팅. 기본 판돈은 최소 {Run.MinStake}G 또는 잔액 {Run.FloorOfPurse}% 중 큰 금액부터. 올인 허가증을 받으면 잔액 전부 베팅 가능.",
            "생존 보상은 (판돈 + 카드 수당 × 최종 연계 + 판 위 보너스) × 배당. 판돈 비례 보상은 베팅이 확정된 금액 기준.",
            "첫 상점에서 먼저 산 시작 카드의 동작을 이으면 다음 경기 한 번, 판돈의 40%가 판 위에 추가돼.",
            "같은 카드를 또 사면 레벨이 올라. 큰손·전 재산·소심한 도박꾼은 판돈에 따라 배수를 올려. 목숨값은 처치할 때마다 연계 수당을 더해.",
            "관중 열기가 가득 차면 열광이 터져. 앵콜 같은 열광 카드와 조항이 이때 돈을 벌어.",
            "경기가 끝나면 점수판에서 기록 카드가 터져. 칭호는 관련 카드나 조항이 있을 때만 돈이 돼.",
            "재계약마다 쪽지 3장 중 1장 선택. 흰 쪽지는 계속 유지되고 붉은 쪽지는 다음 계약에 적용돼. 밀랍에 마우스를 올리면 효과 확인.",
            "한 경기에서 서로 다른 수당이 터지면 ×2 → ×3 → ×4 → ×6. 먼저 쌓은 수당까지 전부 새 배수를 받아. 다음 경기부터 다시 시작해.",
            "공용주는 지목 전에 골라. 협동은 과반이 동의해야 해. 폭탄주를 낸 사람은 맞히면 병값에도 배당을 받아.",
            "첫 경기 무료 후원품은 연막 구슬 또는 돌풍 부채. 선수 발밑을 조준하고 왼쪽 버튼을 흰 선까지 눌렀다 떼면 투척.",
            "지하실에서 WASD로 이동하고 E로 책상, 자판기, 철문을 이용해. 책상에 카드를 맡겨 빚을 깔 수도 있어.",
            "돈이 모자라면 마감 전 한 번 외상으로 후원품과 술을 살 수 있어. 정가의 1.5배가 빚에 더해져.",
            $"잔액이 {Run.MinStake}G 미만이면 손가락을 담보로 빚의 {Run.RushShare}%를 빌려. 급전의 1.5배가 빚에 더해지고 투척 궤적은 절반만 보여.",
            "기본 재계약 보상은 티켓 1장. 건너뛴 경기당 1장 추가. 두 경기 이상 남기면 압류품 카드도 받아.",
            "마지막 빚을 갚으면 승리해. 상환금에 마우스를 올리면 계약 조건이 보여."};
        for(int i=0;i<rows.Length;i++)Text(rows[i],800,204+27*i,19,i%2==0?White:Soft,0,940);
        Text("Esc  메뉴    스페이스  개전·정지    휠·↑↓  판돈    1~4  투척    F11  전체 화면",800,680,20,Cyan);
        Text("클릭해서 닫기",800,725,22,Yellow);
    }
}

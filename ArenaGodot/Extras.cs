using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;

// Screens for what sits beside the cards: the pocket of one-shot goods, the
// money on the table, the build table, and the lender's notes and pawn counter.
public partial class Game
{
    int goodAim=-1, goodCard=-1, swapFrom=-1, panelTab, comboRow=-1;
    // The chain table was opened by a chain, not by the player; it turns back for the next bet.
    bool autoTab;
    float comboAt=-9;
    float potFlash;
    // Black-market goods lie on the lower row of the pouch.
    static Rect2 PocketBtn(int i)=>new(1222+i*84,828,78,50);
    static readonly Rect2 PanelTab=new(292,691,86,22);

    static string Josa(string word,string closed,string open)
    {
        if(string.IsNullOrEmpty(word))return open;
        char c=word[^1];
        return c>=0xAC00 && c<=0xD7A3 && (c-0xAC00)%28!=0 ? closed : open;
    }
    static string With(string word,string closed,string open)=>word+Josa(word,closed,open);

    bool PocketShown=>phase==Phase.Betting || phase==Phase.Shop && station==Station.Machine;
    int PocketAt()
    {
        if(!PocketShown)return -1;
        for(int i=0;i<run.Pocket.Count;i++) if(PocketBtn(i).HasPoint(mouse))return i;
        return -1;
    }
    bool CancelGood()
    {
        if(goodAim<0 && swapFrom<0)return false;
        goodAim=goodCard=swapFrom=-1;sound.Play("remove");messageTime=0;
        return true;
    }
    bool PocketClick()
    {
        int i=PocketAt();
        if(i<0)return false;
        if(goodAim==i){CancelGood();return true;}
        goodAim=goodCard=swapFrom=-1;
        if(!Run.Goods[run.Pocket[i]].Card){UseGood(i,-1,-1);return true;}
        string block=run.GoodBlock(i);
        if(block!=null && !block.Contains("골라야")){Say(block);sound.Play("remove");return true;}
        goodAim=i;sound.Play("select");
        Say(run.Pocket[i]==Run.Brand?"낙인을 찍을 카드를 골라 줘  ·  우클릭 취소":"아래에서 카드를 골라 줘  ·  우클릭 취소");
        return true;
    }
    bool PocketDrop()
    {
        int i=PocketAt();
        if(i<0)return false;
        string name=Run.Goods[run.Pocket[i]].Name;
        goodAim=goodCard=-1;
        if(run.DropGood(i)){sound.Play("remove");Say(With(name,"을","를")+" 버렸다.");}
        return true;
    }
    void UseGood(int i,int card,int source)
    {
        int id=run.Pocket[i];
        string block=run.GoodBlock(i,card,source);
        if(block!=null){Say(block);sound.Play("remove");return;}
        string cardName=card>=0?Run.Traits[run.Cards[card]].Name:"";
        if(!run.UseGood(i,card,source))return;
        goodAim=goodCard=-1;
        sound.Play("buy");stakePulse=.4f;
        var doomed=run.Tip>=0?match.Fighters.FirstOrDefault(f=>f.Kind==run.Tip):null;
        Say(id switch
        {
            Run.Scale=>"저울을 기울였다  ·  오늘 배당 ×1.5",
            Run.Tipoff=>doomed==null?"쪽지: 오늘은 아무도 장담 못 한다":"쪽지: "+With(doomed.Name,"이","가")+" 가장 먼저 쓰러진다",
            Run.Books=>"배짱주  ·  오늘 전투 중 카드 수당 ×+0.5",
            Run.Policy=>$"보험 증서  ·  개전 전 {run.InsuranceFee}G 지불  ·  탈락 시 {run.InsuranceRefund}G 반환",
            Run.TwinSeal=>cardName+"  ·  오늘 수당 ×2",
            Run.Gilding=>cardName+"  ·  Lv"+run.CardLevels[card],
            Run.Bundle=>"장물: "+Run.Traits[run.Cards[^1]].Name+" 획득",
            Run.Horn=>"앵콜주  ·  관중 열기가 절반에서 시작",
            Run.Rabbit=>"행운주  ·  오늘 이변 수치 +"+Run.CharmLuck,
            Run.Bloodwine_=>"선혈주  ·  첫 처치 보너스 "+(run.Has(Run.Perk.BloodBounty)?"(판돈 75% + 현상금 50%)":"판돈 75%")+" ×3",
            Run.Bomb or Run.Truce or Run.Riot=>BottleSummary,
            Run.Painkiller=>"진통주  ·  오늘 투척 포물선이 끝까지 보인다",
            Run.FingerJar=>$"손가락주  ·  전투 중 카드 수당 ×+{.2*run.Fingers:0.#}",
            Run.Cup=>"기록원의 잔  ·  오늘 점수판 배수 +1",
            _=>cardName
        });
    }
    // A click on the rack while a card good is held.
    bool CardPick()
    {
        if(goodAim<0 || goodAim>=run.Pocket.Count){goodAim=goodCard=-1;return false;}
        for(int slot=0;slot<run.Cards.Count;slot++)
        {
            if(!CardBtn(slot).HasPoint(mouse))continue;
            if(run.Pocket[goodAim]!=Run.Brand){UseGood(goodAim,slot,-1);return true;}
            if(goodCard<0)
            {
                if(run.Brands[slot]>=0){Say("이미 낙인이 찍힌 카드다");sound.Play("remove");return true;}
                goodCard=slot;sound.Play("select");
                Say("이제 태그를 따올 카드를 골라 줘");
                return true;
            }
            UseGood(goodAim,goodCard,slot);
            return true;
        }
        return false;
    }
    // A plain click on the rack picks a card up, and a second one swaps the two.
    bool CardSwapClick()
    {
        for(int slot=0;slot<run.Cards.Count;slot++)
        {
            if(!CardBtn(slot).HasPoint(mouse))continue;
            if(swapFrom<0)
            {
                if(run.Cards.Count<2)return true;
                swapFrom=slot;sound.Play("select");
                Say("자리를 바꿀 카드를 골라 줘  ·  순서는 연계와 상관없다");
            }
            else if(swapFrom==slot)CancelGood();
            else
            {
                if(run.SwapCards(swapFrom,slot)){sound.Play("buy");cardPulse[slot]=cardPulse[swapFrom]=.2f;messageTime=0;}
                swapFrom=-1;
            }
            return true;
        }
        if(swapFrom>=0){CancelGood();return true;}
        return false;
    }
    // Distinct active slots stay lit through the match. No countdown.
    void DrawChainMarks()
    {
        if(phase!=Phase.Fight)return;
        int fired=run.FiredMask, n=run.ChainLength;
        for(int i=0;i<run.Cards.Count;i++)
        {
            var r=CardBtn(i);
            int id=run.Cards[i];
            bool paid=(fired & 1<<i)!=0;
            if(n==0 || id is Run.HighRoller or Run.AllFunds or Run.Cautious)continue;
            if(paid && ChainGlow>0)
            {
                // Every earlier contributor flashes again when the whole pot grows.
                float g=ChainGlow;
                Slab(r.Grow(7*g),new Color(Yellow,.12f*g));
                pen.DrawRect(r.Grow(4),new Color(Yellow,.9f*g),false,2+2*g);
            }
            // A lifted card and its floating receipt share this header space.
            if(cardPulse[i]>0 || receiptTime[i]>.36f)continue;
            string mark=paid?(run.ChainFactor>1?$"{n}줄 ×{run.ChainFactor}":"발동")
                :n+1+"줄 대기";
            Color tint=paid?Yellow:Soft;
            Slab(new Rect2(r.GetCenter().X-39,r.Position.Y+1,78,18),new Color(Ink,.88f),4);
            Text(mark,r.GetCenter().X,r.Position.Y+10,14,tint,0,r.Size.X-8);
            if(paid)
                pen.DrawRect(new(r.Position.X+8,r.Position.Y+19,r.Size.X-16,2),new Color(tint,.86f));
        }
    }
    void DrawPocket()
    {
        bool live=PocketShown;
        int hot=PocketAt();
        // Small stitched loops mark the room left in the pouch; no slot boxes.
        for(int i=0;i<run.PocketCap;i++)
        {
            var r=PocketBtn(i);
            if(i>=run.Pocket.Count)
            {
                pen.DrawArc(new V(r.GetCenter().X,r.End.Y-6),7,0,Mathf.Tau,14,new Color(.55f,.42f,.6f,.55f),2);
                continue;
            }
            int id=run.Pocket[i];
            var g=Run.Goods[id];
            string held=run.GoodBlock(i);
            bool ready=held==null || held.Contains("골라야");
            float lift=hot==i||goodAim==i?-6:0;
            var c=r.GetCenter()+new V(0,lift);
            pen.DrawCircle(new V(c.X+2,r.End.Y-2),16,new Color(0,0,0,.35f));
            GoodBottle(id,new V(c.X,r.End.Y-2+lift),54,live&&ready?1:.55f);
            if(goodAim==i || hot==i)pen.DrawArc(new V(c.X,c.Y+2),32,0,Mathf.Tau,24,goodAim==i?Yellow:White,2);
        }
        if(hot<0)return;
        var good=Run.Goods[run.Pocket[hot]];
        string why=run.GoodBlock(hot);
        bool usable=why==null || why.Contains("골라야");
        Box(new(960,560,616,64),Ink,Bronze,false);
        string cost=Run.SharedBottle(run.Pocket[hot])?$"  {run.PocketPrice(hot)}G":"";
        Text(good.Name+cost+"  ·  "+good.Detail,1268,581,16,White,0,590);
        if(usable && run.HasOmenBet && run.Pocket[hot]==Run.Tipoff){Text($"마시면 옆방 내기 취소 · {run.Side.Amount}G 반환",1268,606,16,Red);return;}
        Text(usable?"좌클릭 사용   ·   우클릭 버리기":why+"   ·   우클릭 버리기",1268,606,15,usable?Soft:Red,0,590);
    }
    // A leather pouch, open at the top: coins pour into it and the goods rattle around inside.
    void DrawPouchBag()
    {
        var body=new Rect2(1206,709,361,178);
        Slab(body,new Color("3b2618"),14);
        Slab(body.Grow(-6),new Color("4a3020"),12);
        for(int i=0;i<24;i++)
        {
            float x=1218+i*14.6f;
            pen.DrawRect(new(x,717,6,2),new Color("b08a5a"));
            pen.DrawRect(new(x,877,6,2),new Color("b08a5a"));
        }
        pen.DrawRect(new(1226,768,321,2),new Color(0,0,0,.25f));
        pen.DrawRect(new(1226,824,321,2),new Color(0,0,0,.25f));
    }
    void DrawPouchItems()
    {
        for(int i=0;i<HotSlots;i++)
        {
            var r=SupplyBtn(i);
            int item=run.ItemSlot(i);
            var ring=new V(r.GetCenter().X,r.End.Y-4);
            if(item<0)
            {
                pen.DrawArc(ring,8,0,Mathf.Tau,14,new Color(.78f,.64f,.41f,.6f),2);
                Text((i+1)+"",ring.X,ring.Y-22,13,new Color(.6f,.5f,.38f,.6f));
                continue;
            }
            bool held=aim==item, hot=aim<0 && r.HasPoint(mouse) && phase==Phase.Fight;
            float lift=held||hot?-7:0;
            var c=r.GetCenter()+new V(0,lift-4);
            pen.DrawCircle(c+new V(3,22),24,new Color(0,0,0,.35f));
            ItemIcon(item,c,48);
            if(held)pen.DrawArc(c,34,0,Mathf.Tau,24,Cyan,3);
            Text((i+1)+"",r.Position.X+4,r.Position.Y+6,13,Soft,-1);
            if(run.Inventory[item]>1)Text("×"+run.Inventory[item],r.End.X-2,r.End.Y-10,15,White,1);
            if(hot)
            {
                Box(new(876,560,700,64),Ink,Run.Hostile(item)?Red:Bronze);
                Text(run.ItemLabel(item)+(item>=Run.RelicStart?"  ·  유품":Run.Hostile(item)?"  ·  함정":"  ·  후원"),893,578,19,Run.Hostile(item)?Red:Yellow,-1,660);
                Text(item==22 && match.Royal==3?"황제 전용 우리 · 열쇠 사용 불가":Run.ItemInfo[item],893,605,16,White,-1,660);
            }
        }
    }
    // What is in force for today's match, under the contract line.
    void DrawDayEffects()
    {
        if(phase is not (Phase.Betting or Phase.Fight))return;
        var parts=new System.Collections.Generic.List<string>();
        if(run.Paper==Run.Forgery.Mad)parts.Add("광인의 계약  ·  전투력 5~8위 카드 수당 ×2");
        else if(run.Paper!=Run.Forgery.None)parts.Add(Run.ForgedTerms[(int)run.Paper].Name);
        if(match.Day==1 && match.Recalled is {} recalled)parts.Add("가면 복귀  "+recalled.Name);
        if(run.GoalShift!=0 || run.Stirred)DrawBottleStatus();
        var pact=PactSeals().FirstOrDefault();
        if(pact!=null)
        {
            string progress=PactProgress;
            string subject=run.Marked?" "+run.Favorite.Name:"";
            parts.Add(pact.Name+subject+(progress==""?"":"  "+progress));
        }
        if(run.SignedTo(run.Pick))parts.Add($"전속 +{50*(run.SignedWins+1)}%");
        if(run.Rigged)parts.Add("저울 배당 ×1.5");
        if(run.DoubleBooks)parts.Add("배짱주");
        if(run.Insured)parts.Add("보험");
        if(run.Trumpet)parts.Add("나팔");
        if(run.TwinCard>=0)parts.Add("쌍둥이 "+Run.Traits[run.TwinCard].Name);
        int luck=phase==Phase.Betting?run.LuckFor(run.Pick):run.Pick?.Luck??0;
        if(luck>0)parts.Add("이변 +"+luck);
        if(parts.Count==0)return;
        string line="오늘  ·  "+string.Join("  ·  ",parts);
        float y=PurseY+(ticketAge<2.2f?102:68);
        float w=Math.Min(560,UiForge.Face(15).GetStringSize(line,HorizontalAlignment.Left,-1,15).X);
        Slab(new(13,y-13,w+28,26),new Color(.04f,.024f,.02f,.86f),5);
        Text(line,27,y,15,pact!=null?Yellow:Cyan,-1,560);
    }

    bool TabClick()
    {
        if(phase==Phase.Shop || !PanelTab.HasPoint(mouse))return false;
        panelTab^=1;autoTab=false;sound.Play("select");
        return true;
    }
    // The machine has no wager to show, so the chain table stays up there.
    bool ChainTab=>phase==Phase.Shop || panelTab==1 && phase!=Phase.Result;
    void DrawPanelTab()=>Button(PanelTab,panelTab==0?"연계판":"판돈",Bronze,13);
    // The chain multipliers and the luck that the nightly notes raise, and the
    // lender's terms in force for this pact.
    void DrawBuildTable()
    {
        Box(new(31,711,344,176),Ink,new Color("69482e"),false);
        bool playing=phase==Phase.Fight && run.Pick is {Alive:true};
        string info=playing && run.ChainFactor>1 ? $"{run.ChainLength}줄 ×{run.ChainFactor}  ·  누적 수당 전체에 적용" : "같은 경기에서 다른 카드가 터질 때마다 연계 상승";
        for(int i=0;i<Run.Combos.Length;i++)
        {
            float y=724+i*18;
            int factor=i<Run.Upheaval && phase is (Phase.Fight or Phase.Betting or Phase.Result) ? run.MatchCombo(i+2) : run.ComboLevels[i];
            bool up=factor>Run.ComboStart[i];
            if(new Rect2(37,y-10,160,20).HasPoint(mouse))
            {
                pen.DrawRect(new(37,y-10,160,20),new Color("3a2318"));
                info=Run.Combos[i]+"  ·  "+Run.ComboInfo[i];
            }
            float glow=i==comboRow?Math.Max(0,1-(now-comboAt)/1.6f):0;
            if(i<Run.Upheaval && run.ChainLength==i+2) glow=Math.Max(glow,.55f);
            if(glow>0)
            {
                pen.DrawRect(new(37,y-10,160,20),new Color(Yellow,.45f*glow));
                pen.DrawRect(new(37,y-10,160,20),new Color(Yellow,glow),false,2);
            }
            Text(Run.Combos[i],45,y,15,up || glow>0?White:Soft,-1,100);
            Text("×"+factor,190,y,15,up?Yellow:Cyan,1,46);
        }
        pen.DrawLine(new(200,719),new(200,playing?800:858),new Color("3d2a1f"),1);
        int fortune=phase==Phase.Fight?run.Pick?.Luck??0:run.LuckFor(run.Pick);
        Text("이변",211,726,15,fortune>0?White:Soft,-1,100);
        Text("+"+fortune,280,726,15,fortune>0?Yellow:new Color("6d5a48"),1,46);
        if(new Rect2(204,716,86,20).HasPoint(mouse))
            info="이변 1당 힘·민첩·지능 +0.5  ·  기본 배당 ×4 이상이면 +"+(run.Has(Run.Perk.Underdog)?10:Run.UnderdogLuck);
        var terms=PactSeals().Take(playing?2:5).ToArray();
        Text(terms.Length>0?"이번 계약":"적용 중인 특약 없음",211,746,13,Soft,-1,150);
        for(int i=0;i<terms.Length;i++)
        {
            float y=765+i*18;
            if(new Rect2(204,y-10,166,20).HasPoint(mouse))
            {
                pen.DrawRect(new(204,y-10,166,20),new Color("3a2318"));
                info=terms[i].Detail;
            }
            Text(terms[i].Name,211,y,15,Red,-1,150);
        }
        if(terms.Length==1 && playing)Text(PactProgress,211,784,14,Yellow,-1,153);
        if(playing)
        {
            pen.DrawLine(new(41,805),new(365,805),new Color("3d2a1f"),1);
            bool rise=now-comboAt<1.85f && revaluedGold>0;
            if(ChainGlow>0)Slab(new(38,806,330,50),new Color(Yellow,.18f*ChainGlow));
            Text("판 위의 돈",47,819,16,Soft,-1);
            Text(run.Pot+"G",359,819,22+(int)(6*ChainGlow),Yellow,1,196);
            int boost=run.MatchCombo(1)-1;
            string sub=rise?"기존 수당 증가분":run.FlatPot>0?FlatLabel():boost>0?"전 재산 적용":"누적 수당 × 연계";
            string figure=rise?$"+{revaluedGold}G":run.FlatPot>0?$"+{run.FlatPot}G":boost>0?$"연계 +{boost}":$"{run.RawPot}G ×{run.ChainFactor}";
            Text(sub,47,844,15,Soft,-1,166);
            Text(figure,359,844,17,rise?Yellow:Cyan,1,139);
        }
        pen.DrawLine(new(41,859),new(365,859),new Color("3d2a1f"),1);
        Text(info,203,872,13,Soft,0,326);
    }

    // Card money waits on the table until the pick walks out alive.
    string FlatLabel()
    {
        if(run.StarterPot==run.FlatPot)return "첫 연계";
        string label=journal.LastOrDefault(e=>e.Kind==Moment.Pot && e.Amount==run.FlatPot &&
            e.Source is "맹수 사냥" or "퍼스트킬" or "칭호" or "절벽 통행세" or "유품 상자" or "장물아비")?.Source;
        return label??"연계 외 보너스";
    }
    void DrawPot()
    {
        var pick=run.Pick;
        if(pick==null)return;
        float kick=Math.Clamp(potFlash*2,0,1);
        if(!pick.Alive)
        {
            Text($"{pick.Name} 탈락",1386,728,21,Red);
            Text($"판돈 {run.TotalStake}G  +  판 위 {run.Forfeit}G 몰수",1386,758,17,Soft,0,326);
            Text(run.Actions>0?$"별도 수령 +{run.Actions}G":"생존 수령  0G",1386,782,19,run.Actions>0?Cyan:Red,0,318);
            return;
        }
        // Show the same survival amount even while the left tab displays the chain.
        // A starter bonus is additive, so it gets its own term outside the product.
        float glow=ChainGlow;
        bool flat=run.FlatPot>0;
        var panel=new Rect2(1205,709,363,101);
        Slab(panel,new Color("241810"));
        Slab(new Rect2(1206,710,361,52),new Color("100d0b"));
        if(glow>0)
        {
            pen.DrawRect(panel.Grow(1),new Color(Yellow,glow*.9f),false,2);
            pen.DrawRect(new(1207,762,359,46),new Color(Yellow,.24f*glow));
        }
        pen.DrawLine(new(1213,762),new(1560,762),Bronze.Lerp(Yellow,glow),2);
        void Term(float x,string label,string value,float width,Color hue,float bump=0)
        {
            Text(label,x,721,14,Soft,0,width);
            Text(value,x,746,23+(int)(6*bump),hue.Lerp(White,bump),0,width);
        }
        void Op(float x,string sign)=>Text(sign,x,746,21,Brass);
        Op(1217,"(");
        Term(flat?1244:1255,"판돈",run.TotalStake.ToString(),flat?39:54,White);
        Op(flat?1274:1294,"+");
        Term(flat?1314:1341,"수당",run.RawPot.ToString(),flat?58:69,Yellow,kick);
        Op(flat?1354:1387,"×");
        Term(flat?1380:1415,"연계",run.ChainFactor.ToString(),flat?32:37,Cyan,glow);
        if(flat)
        {
            Op(1405,"+");
            Term(1432,"보너스",run.FlatPot.ToString(),41,Green);
        }
        Op(flat?1457:1447,")");
        Op(flat?1473:1467,"×");
        Term(1520,"배당",Run.FormatOdds(run.OddsQuarters(pick))[1..],73,White);
        Text("생존 시",1225,run.Actions>0?776:786,18,White,-1);
        if(run.Actions>0)Text($"확정 +{run.Actions}G 별도",1225,798,13,Cyan,-1,111);
        Text(run.SurvivalReturn(pick)+"G",1547,785-2*kick,32+(int)(5*kick+4*glow),
            Yellow.Lerp(White,kick),1,run.Actions>0?203:227);
    }
    void ForfeitFx(int gold)
    {
        coins.Clear();flights.Clear();
        potFlash=1;sound.Play("remove",.7f);
        Say($"지목 선수 탈락  ·  판 위의 돈 {gold}G 몰수");
    }
    void BankFx(int gold)
    {
        potFlash=1;
    }
    void DebtFx(string why,int gold)=>Say($"{why}  ·  "+(gold<0?$"빚 {-(long)gold}G 감면":$"빚 +{gold}G"));

    void TryShred(int slot)
    {
        string name=Run.Traits[run.Sale[slot]].Name;
        if(!run.CanShred(slot)){Say($"자판기에 카드가 {Run.MinPool}종은 남아야 한다");sound.Play("remove");return;}
        if(run.Tickets<run.ShredPrice){Say($"분쇄 수수료 티켓 {run.ShredPrice}장이 모자라");sound.Play("remove");return;}
        if(!run.Shred(slot))return;
        sound.Play("metal",1.3f);
        Say(name+" 분쇄  ·  이번 도전에는 다시 안 나온다");
    }
    bool ShopExtrasClick()
    {
        if(TabClick() || PocketClick())return true;
        if(goodAim>=0){if(!CardPick())CancelGood();return true;}
        if(SellClick())return true;
        for(int i=0;i<run.Sale.Length;i++)
            if(run.Sale[i]>=0 && ShredBtn(i).HasPoint(mouse)){TryShred(i);return true;}
        for(int j=0;j<run.GoodsSale.Length;j++)
        {
            if(!BlackBtn(j).HasPoint(mouse))continue;
            int id=run.GoodsSale[j],slot=j;
            if(id<0)return true;
            if(run.Pocket.Count>=run.PocketCap)
            {Say("주머니가 가득 찼다. 우클릭으로 하나 버릴 수 있다.");sound.Play("remove");return true;}
            Purchase(Run.Goods[id].Name,run.GoodCost(id),credit=>run.BuyGood(slot,credit),gold:true);
            return true;
        }
        return false;
    }
    void DrawGoodsRow(ref string tip)
    {
        Text("후원품",754,456,25,Brass,-1);
        Text("암거래",1188,456,25,Brass,-1);
        Text($"주머니 {run.Pocket.Count} / {run.PocketCap}",1548,456,17,Soft,1);
        Text($"오늘 3종  ·  칸 {run.ItemKindsHeld}/{run.ItemCap}",1177,456,15,Soft,1);
        var stock=run.ItemStock;
        for(int j=0;j<stock.Length;j++)
        {
            int i=stock[j];
            var r=GoodsBtn(j);
            bool owned=run.Inventory[i]>0, room=run.ItemKindsHeld<run.ItemCap;
            Button(r,"",Run.Hostile(i)?new Color("7a3a30"):new Color("865438"),20,run.Gold>=run.ItemCost(i) && !owned && room);
            ItemIcon(i,r.Position+new V(29,31),46);
            Text(Run.Items[i],r.Position.X+58,r.Position.Y+19,15,White,-1,76);
            Text(run.FreeItem?"무료":run.ItemCost(i)+"G",r.Position.X+58,r.Position.Y+42,16,run.FreeItem?Cyan:Yellow,-1);
            if(owned)Text("보유",r.End.X-8,r.Position.Y+42,14,Cyan,1);
            if(r.HasPoint(mouse))tip=(Run.Hostile(i)?"[함정] ":"[후원] ")+Run.ItemInfo[i]+
                (Run.ItemMode[i] switch{0=>"  ·  먼저 줍는 선수 차지",1=>"  ·  처음 밟는 선수",3=>"  ·  떨어진 곳에서 가장 가까운 한 명",_=>"  ·  떨어진 곳 주변 모두"});
        }
        for(int j=0;j<run.GoodsSale.Length;j++)
        {
            var r=BlackBtn(j);
            int id=run.GoodsSale[j];
            if(id<0){Box(r,Ink,new Color("493225"),false);Text("판매 완료",r.GetCenter().X,r.GetCenter().Y,16,Soft);continue;}
            var g=Run.Goods[id];
            Button(r,"",new Color("6a4763"),20,run.Gold>=run.GoodCost(id));
            PaintIcon(GoodsStart+id,new Rect2(r.Position+new V(6,8),new V(44,44)),Brass);
            Text(g.Name,r.GetCenter().X+22,r.Position.Y+21,17,White,0,r.Size.X-58);
            Text(run.GoodCost(id)+"G",r.GetCenter().X+22,r.Position.Y+43,17,Yellow);
            if(r.HasPoint(mouse))tip=run.GoodOffer(id);
        }
        for(int i=0;i<run.Sale.Length;i++)
            if(run.Sale[i]>=0 && ShredBtn(i).HasPoint(mouse))
                tip="이 카드를 갈아 버린다. 이번 도전에는 다시 나오지 않는다.  ·  하루 한 번 무료";
        if(goodAim>=0)tip="아래에서 카드 선택  ·  우클릭 취소";
    }

    // ---- The lender's desk: three notes a night, and the pawn counter. ----
    enum Desk { None, Notes, Pawn }
    Desk desk;
    int deskChoice=-1;
    static readonly Rect2 OldDeskLeft=new(250,726,300,58), OldDeskOk=new(650,726,300,58), OldDeskClose=new(1050,726,300,58);
    // The bundle of notes and the pawn box lie on the desk; a chosen paper is confirmed by touching it again.
    Rect2 NotesOpen=>DeskLive?PropRect(PBundle):new(281,763,225,64);
    Rect2 PawnOpen=>DeskLive?PropRect(PBox):new(1116,763,204,64);
    Rect2 DeskLeft=>DeskLive?PropRect(PBundle):OldDeskLeft;
    Rect2 DeskClose=>DeskLive?DeskBackRect:OldDeskClose;
    Rect2 DeskOk=>!DeskLive?OldDeskOk:deskChoice<0?new Rect2(-100,-100,1,1):PropRect(desk==Desk.Notes?PNote:PCard,deskChoice);
    Rect2 NoteBtn(int i)=>DeskLive?PropRect(PNote,i):new(250+i*372,408,356,300);
    Rect2 PawnBtn(int i)=>DeskLive?PropRect(PCard,i):new(250+i*222,408,206,300);
    void OpenDesk(Desk what)
    {
        ClearPactPanels();GoToDesk();
        desk=what;deskChoice=-1;messageTime=0;sound.Play("desk");
    }
    bool LedgerExtrasClick()
    {
        if(NotesOpen.HasPoint(mouse))
        {
            if(run.OffersOpen)OpenDesk(Desk.Notes);else Say(run.CanRenew?"이번 쪽지는 이미 골랐다.":"쪽지는 빚을 다 갚고 재계약할 때 나온다.");
            return true;
        }
        if(PawnOpen.HasPoint(mouse))
        {
            if(run.Due>0 && run.Cards.Count>0)OpenDesk(Desk.Pawn);
            else Say(run.Due==0?"갚을 빚이 없다.":"맡길 카드가 없다.");
            return true;
        }
        return false;
    }
    void DeskKey(Key key)
    {
        int n=desk==Desk.Notes?run.Offers.Length:run.Cards.Count;
        if(key>=Key.Key1 && key<=Key.Key5 && (int)key-(int)Key.Key1<n){deskChoice=(int)key-(int)Key.Key1;sound.Play("select");}
        else if(key is Key.Enter or Key.KpEnter or Key.Space)DeskConfirm();
    }
    void DeskClick()
    {
        if(DeskClose.HasPoint(mouse)){ClearPactPanels();sound.Play("remove");return;}
        if(DeskLive)
        {
            if(PropAt(mouse) is not {} p)return;
            if(desk==Desk.Notes && p.Kind==PBundle)
            {
                if(run.Redial()){deskChoice=-1;sound.Play("buy");}
                else Say(run.CanRedial?$"다시 받으려면 티켓 {Run.RedialFee}장이 필요하다":"이미 한 번 물렀다");
            }
            else if(desk==Desk.Pawn && p.Kind==PBox){ClearPactPanels();sound.Play("remove");}
            else if(desk==Desk.Notes && p.Kind==PBox && run.Due>0 && run.Cards.Count>0)OpenDesk(Desk.Pawn);
            else if(p.Kind==(desk==Desk.Notes?PNote:PCard))
            {
                if(deskChoice==p.Index)DeskConfirm();
                else{deskChoice=p.Index;sound.Play("select");}
            }
            return;
        }
        if(DeskOk.HasPoint(mouse)){DeskConfirm();return;}
        if(desk==Desk.Notes)
        {
            if(DeskLeft.HasPoint(mouse))
            {
                if(run.Redial()){deskChoice=-1;sound.Play("buy");}
                else Say(run.CanRedial?$"다시 받으려면 티켓 {Run.RedialFee}장이 필요하다":"이미 한 번 물렀다");
                return;
            }
            for(int i=0;i<run.Offers.Length;i++)
                if(NoteBtn(i).HasPoint(mouse))
                {
                    if(deskChoice==i)DeskConfirm();
                    else{deskChoice=i;sound.Play("select");}
                    return;
                }
        }
        else
            for(int i=0;i<run.Cards.Count;i++)
                if(PawnBtn(i).HasPoint(mouse)){deskChoice=i;sound.Play("select");return;}
    }
    void DeskConfirm()
    {
        if(deskChoice<0)return;
        if(desk==Desk.Notes)
        {
            var offers=run.Offers;
            if(deskChoice>=offers.Length)return;
            var o=offers[deskChoice];
            if(!run.TakeOffer(deskChoice))return;
            sound.Play(o.Red?"repay":"buy");
            Say(o.Red?$"{o.Name}  ·  다음 계약서에 적었다":o.Name+"  ·  장부에 적었다");
            if(run.OffersOpen){deskChoice=-1;return;}
            ClearPactPanels();
            // The notes are answered on the way to the next pact.
            if(run.CanRenew){renewing=true;messageTime=0;}
            return;
        }
        if(deskChoice>=run.Cards.Count || !run.CanPawn(deskChoice))return;
        string name=Run.Traits[run.Cards[deskChoice]].Name;
        int before=run.Due;
        if(!run.Pawn(deskChoice))return;
        ClearPactPanels();
        sound.Play(phase==Phase.Won?"win":"repay");
        if(phase==Phase.Shop)Say($"{name} 압류  ·  빚 {before}G → {run.Due}G");
    }
    void DrawDesk()
    {
        pen.DrawRect(new(0,0,1600,900),new Color(.018f,.009f,.006f,.62f));
        Box(new(214,296,1172,512),new("1a100e"),Brass);
        bool notes=desk==Desk.Notes;
        Text(notes?"재계약 쪽지":"카드 맡기기",800,336,30,Yellow);
        Text(notes?"쪽지 1장 선택   /   흰 쪽지는 계속 유지   ·   붉은 쪽지는 다음 계약에 적용":"맡긴 카드의 가치만큼 빚 감면   ·   카드 회수 불가",800,378,19,Soft,0,1080);
        if(notes)
        {
            var offers=run.Offers;
            for(int i=0;i<offers.Length;i++)
            {
                var r=NoteBtn(i);
                DrawNoteFace(offers[i],r,i,r.HasPoint(mouse));
            }
            Button(DeskLeft,run.CanRedial?$"다시 받기  티켓 {Run.RedialFee}장":"다시 받기 완료",Bronze,20,run.CanRedial && run.Tickets>=Run.RedialFee);
            Button(DeskOk,deskChoice<0?"쪽지 1장 선택":"선택 확정",Red,22,deskChoice>=0);
            Button(DeskClose,"나중에",Bronze,20);
            return;
        }
        for(int i=0;i<run.Cards.Count;i++)
        {
            var r=PawnBtn(i);
            int id=run.Cards[i];
            bool chosen=deskChoice==i,hot=r.HasPoint(mouse);
            if(chosen)Slab(r.Grow(5),Yellow);
            Box(r,chosen?new("39160f"):hot?new("261813"):Ink,chosen?Yellow:hot?White:Bronze,false);
            float cx=r.GetCenter().X,y=r.Position.Y;
            DrawEtching(id,new(cx-60,y+16,120,120),Bronze);
            Text(Run.Traits[id].Name,cx,y+160,20,White,0,190);
            Text($"Lv{run.CardLevels[i]}  ·  도장 {run.Training[id]}/{Run.TrainingGoal}",cx,y+192,16,Cyan,0,190);
            pen.DrawLine(new(r.Position.X+18,y+216),new(r.End.X-18,y+216),Bronze,1);
            Text("빚 −"+Math.Min(run.Due,run.PawnValue(i))+"G",cx,y+252,24,Yellow,0,190);
        }
        int cut=deskChoice>=0 && deskChoice<run.Cards.Count?Math.Min(run.Due,run.PawnValue(deskChoice)):0;
        Text($"남은 빚 {run.Due}G"+(cut>0?$"  →  {run.Due-cut}G":""),400,755,21,cut>0?Yellow:Soft,0,290);
        Button(DeskOk,deskChoice<0?"카드를 골라":"맡긴다",Red,22,deskChoice>=0);
        Button(DeskClose,"돌아가기",Bronze,20);
    }
    // Dark ink on paper reads badly through the usual outline.
    void PlainText(string s,float x,float y,int size,Color c,float max)
    {
        float w=UiForge.Face(size).GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        if(w>max){size=(int)MathF.Floor(size*max/w);w=UiForge.Face(size).GetStringSize(s,HorizontalAlignment.Left,-1,size).X;}
        pen.DrawString(UiForge.Face(size),new V(x-w*.5f,y+(UiForge.Face(size).GetAscent(size)-UiForge.Face(size).GetDescent(size))/2).Round(),s,HorizontalAlignment.Left,-1,size,c);
    }
    // Break before a whole "(원금 15%)" or "수당 ×3", never inside it.
    static IEnumerable<string> DeskWords(string text)
    {
        int start=0,depth=0;
        for(int i=0;i<text.Length;i++)
        {
            if(text[i]=='(')depth++;
            if(text[i]==')' && depth>0)depth--;
            if(text[i]!=' ' || depth>0)continue;
            if(i+2<text.Length && text[i+1] is ('×' or '+' or '−') && char.IsDigit(text[i+2]))continue;
            yield return text[start..i];
            start=i+1;
        }
        if(start<text.Length)yield return text[start..];
    }
    void PlainParagraph(string text,float x,float y,int size,float max,Color tint,int lines,float leading)
    {
        float Width(string str)=>UiForge.Face(size).GetStringSize(str,HorizontalAlignment.Left,-1,size).X;
        string line="";
        int row=0;
        foreach(var word in DeskWords(text))
        {
            string next=line.Length==0?word:line+" "+word;
            if(Width(next)<=max || line.Length==0 || row==lines-1){line=next;continue;}
            PlainText(line,x+Math.Min(max,Width(line))/2,y+row*leading,size,tint,max);
            row++;line=word;
        }
        PlainText(line,x+Math.Min(max,Width(line))/2,y+row*leading,size,tint,max);
    }
}

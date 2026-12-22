using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;
using V3=Godot.Vector3;

// The lender's room without windows: the stock sits behind the vending machine's
// glass and drops into its tray, and every paper of the pact lies on the desk.
// Flat things are drawn as sheets in the room's own perspective.
public partial class Game
{
    // ---- Sheets in perspective ----
    // Page coordinates (0..px, 0..py) map onto a world rectangle centred on c.
    Transform2D Sheet(V3 c,V3 x,V3 u,float w,float h,float px,float py)
    {
        var cc=cam.UnprojectPosition(c);
        var ax=(cam.UnprojectPosition(c+x*w*.5f)-cam.UnprojectPosition(c-x*w*.5f))/px;
        var ay=(cam.UnprojectPosition(c-u*h*.5f)-cam.UnprojectPosition(c+u*h*.5f))/py;
        return new Transform2D(ax,ay,cc-ax*px*.5f-ay*py*.5f);
    }
    static Rect2 Bounds(Transform2D t,Rect2 page)
    {
        V a=t*page.Position,b=t*new V(page.End.X,page.Position.Y),c=t*new V(page.Position.X,page.End.Y),d=t*page.End;
        var lo=new V(Math.Min(Math.Min(a.X,b.X),Math.Min(c.X,d.X)),Math.Min(Math.Min(a.Y,b.Y),Math.Min(c.Y,d.Y)));
        var hi=new V(Math.Max(Math.Max(a.X,b.X),Math.Max(c.X,d.X)),Math.Max(Math.Max(a.Y,b.Y),Math.Max(c.Y,d.Y)));
        return new Rect2(lo,hi-lo);
    }
    static bool OnPage(Transform2D t,float px,float py,V p)
    {
        var l=t.AffineInverse()*p;
        return l.X>=0 && l.Y>=0 && l.X<=px && l.Y<=py;
    }
    void Page(Transform2D t)=>pen.DrawSetTransformMatrix(t);
    void EndPage()=>pen.DrawSetTransform(V.Zero);
    static readonly Color Paper=new("d6c39d"), PaperDark=new("b8a07a"), InkBrown=new("2a1a10"), InkRed=new("8e1414");

    // ======================= The vending machine =======================
    static V3 VendorPoint(float x,float y,float z)=>new(-5.25f+z,y,-.8f-x);
    static readonly V3 VendorX=new(0,0,-1);
    const float GlassL=-.929f, GlassW=1.47f, SlotPy=190;
    static int RowCols(int row)=>row==0?2:3;
    static float ShelfY(int row)=>.7f+row*.469f;
    static float ColW(int row)=>GlassW/RowCols(row);
    static float SlotPx(int row)=>(ColW(row)-.03f)/.38f*SlotPy;
    static float SlotX(int row,int col)=>GlassL+ColW(row)*(col+.5f);
    Transform2D SlotXf(int row,int col)=>
        Sheet(VendorPoint(SlotX(row,col),ShelfY(row)+.05f+.19f,.84f),VendorX,V3.Up,ColW(row)-.03f,.38f,SlotPx(row),SlotPy);
    Transform2D TagXf(int row,int col)
    {
        float w=ColW(row)-.08f;
        return Sheet(VendorPoint(SlotX(row,col),ShelfY(row),.875f),VendorX,V3.Up,w,.072f,w/.072f*34,34);
    }
    Rect2 SlotRect(int row,int col)=>Bounds(SlotXf(row,col),new Rect2(0,0,SlotPx(row),SlotPy));
    // Cards on the top shelf, gifts and traps in the middle, black-market bottles below.
    Rect2 SaleBtn(int i)=>SlotRect(2,i);
    Rect2 GoodsBtn(int i)=>SlotRect(1,i);
    Rect2 BlackBtn(int i)=>SlotRect(0,i);
    Rect2 ShredBtn(int i)=>Bounds(SlotXf(2,i),new Rect2(SlotPx(2)-70,4,66,30));
    Transform2D ButtonXf=>Sheet(VendorPoint(.763f,1.36f,.84f),VendorX,V3.Up,.3f,.5f,150,250);
    Transform2D ScreenXf=>Sheet(VendorPoint(.763f,1.86f,.84f),VendorX,V3.Up,.3f,.27f,150,135);
    Rect2 RefreshBtn=>Bounds(ButtonXf,new Rect2(0,0,150,250));
    static readonly Rect2 DoneShop=new(12,150,250,44);
    // At the machine the arena's own card rack and pocket stay on screen.
    bool handShown;
    bool PouchFront=>!title && !pauseMenu && run!=null && !(phase==Phase.Result && resultTime>.6f) &&
        (arena.Visible || phase==Phase.Shop && cellar!=null && station==Station.Machine && handShown);
    bool HandWanted=>true;
    void VendorCamera()
    {
        cam.Position=new(-1.3f,1.47f,-1.24f);cam.Fov=53;
        cam.LookAt(new V3(-4.45f,.95f,-1.24f));
    }

    // What left the machine since the last frame becomes something falling.
    struct VendDrop { public int Kind,Id; public V From,Tray,To; public float Size,Age; public bool Landed; }
    readonly List<VendDrop> drops=new();
    int[] seenSale, seenGoods, seenInv;
    int seenBanned=-1;
    float reelAge=9;
    void ResetVendor()
    {
        drops.Clear();
        seenSale=(int[])run.Sale.Clone();seenGoods=(int[])run.GoodsSale.Clone();seenInv=(int[])run.Inventory.Clone();
        seenBanned=run.Banned.Count;reelAge=9;
    }
    V TrayAt(int row,int col)
    {
        var p=cam.UnprojectPosition(VendorPoint(Math.Clamp(SlotX(row,col),-.8f,.8f),.36f,.86f));
        return new V(p.X,Math.Min(p.Y,880));
    }
    // Without the rack on screen a purchase drops out of the bottom, into your hands.
    V HandAt(V target)=>handShown?target:new V(1390,990);
    void WatchVendor(float dt)
    {
        reelAge+=dt;
        handShown=HandWanted;
        for(int i=drops.Count-1;i>=0;i--)
        {
            var d=drops[i];d.Age+=dt;
            if(!d.Landed && d.Age>.32f){d.Landed=true;sound.Play(d.Kind==3?"metal":"drop",d.Kind==3?.7f:1.1f);}
            if(d.Age>1.05f)drops.RemoveAt(i);else drops[i]=d;
        }
        if(seenSale==null || seenSale.Length!=run.Sale.Length || seenBanned<0){ResetVendor();return;}
        bool reel=false;
        for(int i=0;i<run.Sale.Length;i++)
        {
            int was=seenSale[i],now=run.Sale[i];
            if(was==now)continue;
            var r=SaleBtn(i);
            if(was>=0 && now<0)
            {
                bool shred=run.Banned.Count>seenBanned;
                int at=run.Cards.IndexOf(was);
                drops.Add(new VendDrop{Kind=shred?3:0,Id=was,From=r.GetCenter(),Tray=TrayAt(2,i),
                    To=shred?TrayAt(2,i)+new V(0,40):HandAt(CardBtn(Math.Max(0,at)).GetCenter()),Size=r.Size.X*.55f});
            }
            else if(now>=0)reel=true;
        }
        if(reel)reelAge=0;
        for(int j=0;j<run.GoodsSale.Length && j<seenGoods.Length;j++)
            if(seenGoods[j]>=0 && run.GoodsSale[j]<0)
            {
                var r=BlackBtn(j);
                drops.Add(new VendDrop{Kind=2,Id=seenGoods[j],From=r.GetCenter(),Tray=TrayAt(0,j),
                    To=HandAt(PocketBtn(Math.Max(0,run.Pocket.Count-1)).GetCenter()),Size=r.Size.Y*.7f});
            }
        var stock=run.ItemStock;
        for(int k=0;k<stock.Length;k++)
        {
            int item=stock[k];
            if(item<0 || item>=seenInv.Length || run.Inventory[item]<=seenInv[item])continue;
            var r=GoodsBtn(k);
            drops.Add(new VendDrop{Kind=1,Id=item,From=r.GetCenter(),Tray=TrayAt(1,k),To=HandAt(SupplyBtn(Math.Max(0,Enumerable.Range(0,HotSlots).FirstOrDefault(s=>run.ItemSlot(s)==item))).GetCenter()),Size=r.Size.Y*.55f});
        }
        seenSale=(int[])run.Sale.Clone();seenGoods=(int[])run.GoodsSale.Clone();seenInv=(int[])run.Inventory.Clone();
        seenBanned=run.Banned.Count;
    }
    void GoodBottle(int id,V bottom,float h,float alpha=1)
    {
        if(drinkArt is {Ready:true})
        {
            // Drawn from the model on the machine's shelf.
            float w3=h*1.08f;pen.DrawCircle(bottom+new V(2,-1),h*.20f,new Color(0,0,0,.30f*alpha));
            drinkArt.Draw(pen,id,new Rect2(bottom.X-w3*.375f,bottom.Y-w3*.96f,w3*.75f,w3),new Color(1,1,1,alpha));return;
        }
        var glass=Color.FromHsv((id*.137f+.05f)%1f,.55f,.62f,alpha);
        float w=h*.46f;
        var body=new Rect2(bottom.X-w*.5f,bottom.Y-h*.62f,w,h*.62f);
        pen.DrawRect(new Rect2(body.Position+new V(-2,-2),body.Size+new V(4,4)),new Color(0,0,0,.55f*alpha));
        pen.DrawRect(body,glass);
        pen.DrawRect(new Rect2(bottom.X-h*.09f,bottom.Y-h*.86f,h*.18f,h*.25f),glass.Darkened(.25f));
        pen.DrawRect(new Rect2(bottom.X-h*.11f,bottom.Y-h*.96f,h*.22f,h*.11f),new Color(.66f,.51f,.31f,alpha));
        pen.DrawRect(new Rect2(body.Position.X+w*.12f,body.Position.Y+body.Size.Y*.3f,w*.76f,body.Size.Y*.34f),new Color(.85f,.8f,.69f,alpha));
        pen.DrawRect(new Rect2(body.Position.X+w*.14f,body.Position.Y+4,w*.12f,body.Size.Y*.8f),new Color(1,1,1,.22f*alpha));
    }
    void DrawVendor()
    {
        string tip=null;
        // Cards.
        for(int i=0;i<run.Sale.Length && i<3;i++)
        {
            var t=SlotXf(2,i);float px=SlotPx(2);
            int id=run.Sale[i];
            bool hot=SaleBtn(i).HasPoint(mouse) && goodAim<0, chosen=run.Selection==i;
            Page(t);
            if(!HeroModels.Enabled)pen.DrawRect(new Rect2(0,0,px,SlotPy),new Color("140b0d"));
            if(id<0)
            {
                PlainText("판매 완료",px/2,SlotPy/2,22,new Color("6d5a48"),px-20);
                EndPage();continue;
            }
            float slide=reelAge<.45f?(1-reelAge/.45f):0;
            float lift=hot||chosen?-6:0;
            var card=new Rect2(px/2-78,8+lift-slide*170,156,176);
            if(card.Position.Y<0){card.Size=new V(card.Size.X,card.Size.Y+card.Position.Y);card.Position=new V(card.Position.X,0);}
            if(card.Size.Y>40)
            {
                pen.DrawRect(card.Grow(3),chosen?Yellow:hot?White:new Color("6a4a30"));
                pen.DrawRect(card,new Color("1f1512"));
                if(slide<=0)
                {
                    DrawEtching(id,new Rect2(card.Position.X+16,card.Position.Y+8,124,112),chosen||hot?Yellow:Bronze);
                    var c=Run.Traits[id];
                    Text(c.Name,px/2,card.Position.Y+136,19,White,0,146);
                    if(run.LevelOf(id) is >0 and var ownedLevel)Text($"강화   Lv{ownedLevel} → Lv{NextCardLevel(ownedLevel)}",px/2,card.Position.Y+160,15,Yellow,0,146);
                    else if(run.StarterOffer(i))Text($"시작 · {(run.Series?Run.PathName(id):c.Tag)} · 판돈 40%",px/2,card.Position.Y+160,15,Cyan,0,146);
                    else if(run.PartnerOf(id)>=0)Text(Run.Rare(id)?"희귀 · 연계 추천":"연계 추천",px/2,card.Position.Y+160,15,Cyan,0,146);
                    else if(run.Series)Text((Run.Rare(id)?"희귀 · ":"")+(Run.Route(id)??Run.PathName(id)),px/2,card.Position.Y+160,15,BuildTint(id),0,146);
                    else if(Run.Rare(id))Text("희귀",px/2,card.Position.Y+160,15,Yellow,0,146);
                }
            }
            if(slide<=0)
            {
                bool can=run.CanShred(i) && run.Tickets>=run.ShredPrice;
                var sb=new Rect2(px-70,4,66,30);
                bool sh=ShredBtn(i).HasPoint(mouse);
                pen.DrawRect(sb,sh&&can?new Color("6b2a20"):new Color("2c2320"));
                pen.DrawRect(sb,can?new Color("a08868"):new Color("514538"),false,2);
                Text(run.ShredPrice==0?"분쇄":"분쇄 "+run.ShredPrice+"장",sb.GetCenter().X,sb.GetCenter().Y,13,can?White:Soft,0,60);
                if(sh)tip="이 카드를 갈아 버린다. 이번 도전에는 다시 나오지 않는다.  ·  하루 한 번 무료";
            }
            EndPage();
            PriceTag(2,i,run.CardPrice(id),run.Tickets>=run.CardPrice(id),run.FreeCard?"첫 장 무료":null);
            if(hot && !ShredBtn(i).HasPoint(mouse))
            {
                int level=run.LevelOf(id);
                tip=level>0?CardUpgrade(id,NextCardLevel(level)):"새 카드  ·  눌러서 구매";
                if(run.FreeCard)tip="관짝 장사  ·  카드 1장 무료   /   "+tip;
            }
        }
        // Gifts and traps.
        var stock=run.ItemStock;
        for(int j=0;j<stock.Length && j<3;j++)
        {
            int item=stock[j];
            var t=SlotXf(1,j);float px=SlotPx(1);
            bool owned=run.Inventory[item]>0, room=run.ItemKindsHeld<run.ItemCap, hot=GoodsBtn(j).HasPoint(mouse);
            Page(t);
            if(!HeroModels.Enabled)pen.DrawRect(new Rect2(0,0,px,SlotPy),new Color("0f0c0e"));
            if(owned)
            {
                PlainText("보유 중",px/2,SlotPy/2,22,Cyan,px-20);
                EndPage();PriceTag(1,j,run.ItemCost(item),false,"보유");continue;
            }
            float bob=hot?-6:0;
            if(!HeroModels.Enabled)ItemIcon(item,new V(px/2,78+bob),hot?112:104);
            else UiSkin.Panel(pen,new Rect2(8,143,px-16,32),new Color("2a0d10"),hot?Yellow:Brass,false);
            Text(Run.Items[item],px/2,158,19,Run.Hostile(item)?new Color("ff9a86"):White,0,px-16);
            if(!room)pen.DrawRect(new Rect2(0,0,px,SlotPy),new Color(0,0,0,.45f));
            EndPage();
            PriceTag(1,j,run.ItemCost(item),run.Gold>=run.ItemCost(item) && room,run.FreeItem?"첫 구매 무료":null,gold:true);
            if(hot)tip=(Run.Hostile(item)?"[함정] ":"[후원] ")+Run.ItemInfo[item]+
                (Run.ItemMode[item] switch{0=>"  ·  먼저 줍는 선수 차지",1=>"  ·  처음 밟는 선수",3=>"  ·  떨어진 곳에서 가장 가까운 한 명",_=>"  ·  떨어진 곳 주변 모두"})+
                (!room?$"  ·  후원품 칸 {run.ItemCap}칸이 가득":run.FreeItem?"  ·  단골 대접으로 1개 무료":"");
        }
        // Black-market bottles.
        for(int j=0;j<run.GoodsSale.Length && j<2;j++)
        {
            int id=run.GoodsSale[j];
            var t=SlotXf(0,j);float px=SlotPx(0);
            bool hot=BlackBtn(j).HasPoint(mouse);
            Page(t);
            if(!HeroModels.Enabled)pen.DrawRect(new Rect2(0,0,px,SlotPy),new Color("120a10"));
            if(id<0){PlainText("판매 완료",px/2,SlotPy/2,22,new Color("6d5a48"),px-20);EndPage();continue;}
            var g=Run.Goods[id];
            if(!HeroModels.Enabled)GoodBottle(id,new V(px*.27f,178+(hot?-6:0)),150);
            else UiSkin.Panel(pen,new Rect2(px*.47f,46,px*.50f,82),new Color("2a0d10"),hot?Yellow:Brass,false);
            float nameX=px*(HeroModels.Enabled?.72f:.62f),nameW=px*(HeroModels.Enabled?.45f:.66f);
            Text(g.Name,nameX,70,21,White,0,nameW);
            Text(Run.SharedBottle(id)?"지목 전 선택":g.Anytime?"언제든 사용":"베팅 때 사용",nameX,104,15,Soft,0,nameW);
            EndPage();
            PriceTag(0,j,run.GoodCost(id),run.Gold>=run.GoodCost(id) && run.Pocket.Count<run.PocketCap,gold:true);
            if(hot)tip=run.GoodOffer(id)+(run.Pocket.Count>=run.PocketCap?"  ·  주머니가 가득":"");
        }
        // The side panel: a counter and the reroll button.
        Page(ScreenXf);
        pen.DrawRect(new Rect2(0,0,150,135),new Color("0b0d09"));
        pen.DrawRect(new Rect2(0,0,150,135),new Color("3a4a2c"),false,3);
        Text("돈",22,22,15,new Color("7fae62"),-1);
        Text(run.Gold+"G",140,22,22,new Color("ffd36a"),1,100);
        Text("티켓",22,54,15,new Color("7fae62"),-1);
        Text(run.Tickets+"장",140,54,22,new Color("b9f08a"),1,90);
        pen.DrawLine(new V(10,76),new V(140,76),new Color("3a4a2c"),2);
        Text("빚 "+run.Due+"G",75,96,16,new Color("f07a5a"),0,136);
        Text(run.CanCredit?"외상 가능":run.CreditDebt>0?"외상 사용":"외상 불가",75,121,13,run.CanCredit?Yellow:new Color("6f8a5a"),0,136);
        EndPage();
        bool canRoll=run.Gold>=run.ShuffleCost, rollHot=RefreshBtn.HasPoint(mouse);
        Page(ButtonXf);
        if(!HeroModels.Enabled)pen.DrawRect(new Rect2(0,0,150,250),new Color("2a1512"));
        Text("다시 뽑기",75,30,19,Brass,0,140);
        if(!HeroModels.Enabled)
        {
        pen.DrawCircle(new V(75,112),52,Ink);
        pen.DrawCircle(new V(75,112+(rollHot?4:0)),46,canRoll?(rollHot?new Color("ff5a3c"):new Color("c8261a")):new Color("5a2a22"));
        pen.DrawCircle(new V(66,100+(rollHot?4:0)),14,new Color(1,1,1,.25f));
        }
        else if(!canRoll)pen.DrawCircle(new V(75,112),47,new Color(.05f,.02f,.02f,.62f));
        Text((run.ShuffleCost==0?"무료":run.ShuffleCost+"G"),75,200,24,canRoll?Yellow:Soft,0,130);
        Text("카드 3장",75,230,14,Soft,0,140);
        EndPage();
        if(rollHot)tip="버튼을 누르면 카드 칸 3장이 한꺼번에 바뀐다.";
        DrawCabinet();
        DrawCardGuide();
        DrawSellTags();
        // The tray at the bottom catches whatever was bought.
        foreach(var d in drops)
        {
            float a=d.Age;
            V p;float s=d.Size,alpha=1;
            if(a<.32f){float u=a/.32f;p=d.From.Lerp(d.Tray,u*u);}
            else if(a<.62f){float u=(a-.32f)/.3f;p=d.Tray-new V(0,MathF.Abs(MathF.Sin(u*9))*14*(1-u));}
            else
            {
                float u=Math.Clamp((a-.62f)/.4f,0,1);u=u*u*(3-2*u);
                p=d.Tray.Lerp(d.To,u)-new V(0,MathF.Sin(u*MathF.PI)*130);s*=1-.35f*u;
                if(d.Kind==3)alpha=1-u;
            }
            if(d.Kind is 0 or 3)
            {
                var r=new Rect2(p-new V(s,s*1.12f)*.5f,new V(s,s*1.12f));
                pen.DrawRect(r.Grow(3),new Color(.42f,.29f,.19f,alpha));
                pen.DrawRect(r,new Color(.12f,.08f,.07f,alpha));
                if(d.Kind==0)DrawEtching(d.Id,new Rect2(r.Position+new V(6,6),new V(s-12,s-12)),Yellow);
                else for(int k=0;k<6;k++)pen.DrawRect(new Rect2(r.Position.X+k*s/6,r.Position.Y,s/6-3,r.Size.Y*(1-.3f*(k%2))),new Color(.75f,.66f,.5f,alpha));
            }
            else if(d.Kind==1)
            {
                if(itemArt?[d.Id]!=null)pen.DrawTextureRect(itemArt[d.Id],new Rect2(p-new V(s,s)*.65f,new V(s,s)*1.3f),false);
                else ItemIcon(d.Id,p,s);
            }
            else GoodBottle(d.Id,p+new V(0,s*.5f),s);
        }
        if(run.Selection>=0)tip="아래 카드 칸에서 바꿀 카드를 골라  ·  우클릭 취소";
        if(goodAim>=0)tip="아래에서 카드 선택  ·  우클릭 취소";
        bool cardTip=ShowCardTips && run.Sale.Where((id,i)=>id>=0 && SaleBtn(i).HasPoint(mouse)).Any() && run.Selection<0 && goodAim<0;
        if(tip!=null && !cardTip)
        {
            // Beside the cursor, like every other tip at the machine.
            bool order=run.Selection>=0||goodAim>=0;
            var box=PopupNear(new V(560,58));
            if(order)box=new Rect2(535,600,530,50);
            Slab(new Rect2(box.Position+new V(4,5),box.Size),new Color(0,0,0,.5f));
            Slab(box,new Color(.05f,.03f,.025f,.94f));
            pen.DrawRect(box,new Color(Brass,.7f),false,1);
            Paragraph(tip,box.Position.X+14,box.Position.Y+22,16,box.Size.X-28,order?Yellow:White,2,20);
        }
    }
    // The cards already owned, beside the machine: which one a purchase would
    // level up, and a button to sell each back for tickets.
    int sellPick=-1;
    // A sell tag sits on top of each card of the rack.
    Rect2 SellBtn(int i){var c=CardBtn(i);return new(c.Position.X+22,c.Position.Y-34,c.Size.X-44,28);}
    // A popup of this size beside the cursor, kept on screen.
    Rect2 PopupNear(V size)
    {
        float x=mouse.X+22, y=mouse.Y-size.Y-14;
        if(x+size.X>1590)x=mouse.X-22-size.X;
        if(y<8)y=mouse.Y+26;
        return new Rect2(Math.Clamp(x,8,1592-size.X),Math.Clamp(y,8,892-size.Y),size.X,size.Y);
    }
    void DrawSellTags()
    {
        if(run.Selection>=0 || goodAim>=0)return;
        for(int i=0;i<run.Cards.Count;i++)
        {
            var sb=SellBtn(i);
            bool can=run.CanSell(i), hot=sb.HasPoint(mouse), armed=sellPick==i;
            pen.DrawRect(sb,armed?new Color("6b4a10"):hot&&can?new Color("3a2a18"):new Color(.08f,.05f,.04f,.92f));
            pen.DrawRect(sb,armed?Yellow:can?new Color("a08868"):new Color("514538"),false,2);
            Text(!can?"못 팖":armed?"정말 팔기":"팔기  티켓 "+run.SellValue(i)+"장",sb.GetCenter().X,sb.GetCenter().Y,14,armed?Yellow:can?White:Soft,0,sb.Size.X-6);
        }
    }
    bool SellClick()
    {
        if(station!=Station.Machine || goodAim>=0 || run.Selection>=0)return false;
        for(int i=0;i<run.Cards.Count;i++)
        {
            if(!SellBtn(i).HasPoint(mouse))continue;
            string name=Run.Traits[run.Cards[i]].Name;
            if(!run.CanSell(i)){Say(run.BloodBound(run.Cards[i])?"절단기로 받은 카드는 판매할 수 없다":name+"은(는) 저주라 팔 수 없다");sound.Play("remove");return true;}
            int bonus=run.SaleBonus(i);
            string reward=$"티켓 {run.SellValue(i)}장"+(bonus>0?$"  ·  고물상 +{bonus}G":"");
            if(sellPick!=i){sellPick=i;sound.Play("select");Say($"{name}  ·  한 번 더 누르면 판매  ·  {reward}");return true;}
            if(run.Sell(i)){sellPick=-1;sound.Play("buy");Say($"{name} 판매  ·  {reward}");}
            return true;
        }
        sellPick=-1;
        return false;
    }
    void DrawOwnedCards()
    {
        int hoverId=-1;
        for(int i=0;i<run.Sale.Length;i++)if(run.Sale[i]>=0 && SaleBtn(i).HasPoint(mouse))hoverId=run.Sale[i];
        if(run.Selection>=0)hoverId=run.Sale[run.Selection];
        float top=500;
        var frame=new Rect2(1092,top,488,52+Math.Max(1,run.Cards.Count)*62);
        Box(frame,new Color(.05f,.03f,.025f,.93f),Bronze);
        Text("내 카드",1110,top+22,20,Brass,-1);
        Text($"{run.Cards.Count} / {run.CardCap}",1564,top+22,16,Soft,1);
        if(run.Cards.Count==0){Text("아직 카드가 없다",1336,top+72,17,Soft);return;}
        for(int i=0;i<run.Cards.Count;i++)
        {
            int id=run.Cards[i],level=run.CardLevels[i];
            var row=new Rect2(1102,top+44+i*62,468,56);
            bool same=id==hoverId;
            pen.DrawRect(row,same?new Color("4a3510"):new Color("1a1210"));
            if(same)pen.DrawRect(row,Yellow,false,2);
            DrawEtching(id,new Rect2(row.Position.X+6,row.Position.Y+4,48,48),same?Yellow:Bronze);
            var t=Run.Traits[id];
            Text(t.Name,row.Position.X+64,row.Position.Y+17,18,White,-1,170);
            if(Run.Rare(id))Text("희귀",row.Position.X+64,row.Position.Y+40,14,Yellow,-1,90);
            Text($"Lv{level}  ·  도장 {run.Training[id]}/{Run.TrainingGoal}",row.Position.X+202,row.Position.Y+17,16,White,-1,136);
            Text(CardEffect(id,level),row.Position.X+202,row.Position.Y+40,14,Soft,-1,136);
            if(same)Text($"사면 Lv{NextCardLevel(level)}",row.End.X-104,row.GetCenter().Y,16,Yellow,1,110);
            var sb=SellBtn(i);
            bool can=run.CanSell(i), hot=sb.HasPoint(mouse) && !handShown, armed=sellPick==i;
            pen.DrawRect(sb,armed?new Color("6b4a10"):hot&&can?new Color("3a2a18"):new Color("231a14"));
            pen.DrawRect(sb,armed?Yellow:can?new Color("a08868"):new Color("514538"),false,2);
            Text(!can?"못 팖":armed?"정말 팔기":"팔기 "+run.SellValue(i)+"장",sb.GetCenter().X,sb.GetCenter().Y,14,armed?Yellow:can?White:Soft,0,84);
        }
    }
    void PriceTag(int row,int col,int price,bool affordable,string label=null,bool gold=false)
    {
        var t=TagXf(row,col);
        float w=(ColW(row)-.08f)/.072f*34;
        Page(t);
        pen.DrawRect(new Rect2(0,0,w,34),new Color("efe2c2"));
        pen.DrawRect(new Rect2(0,0,w,34),new Color("5b4634"),false,2);
        if(label!=null)PlainText(label,w/2,17,22,new Color("2d6a60"),w-10);
        else
        {
            var ink=affordable?InkBrown:InkRed;
            // Gold for consumables, tickets for cards: each tag says which.
            if(gold){Coin(new V(w/2-26,17),9);PlainText(price+"G",w/2+12,17,22,ink,w-40);}
            else
            {
                string s="티켓 "+price+"장";
                float tw=font.GetStringSize(s,HorizontalAlignment.Left,-1,20).X, left=w/2-(tw+30)/2;
                TicketGlyph(new V(left+11,17),22,ink,new Color("efe2c2"));
                PlainText(s,left+30+tw/2,17,20,ink,w-40);
            }
        }
        EndPage();
    }

    // ======================= The lender's desk =======================
    bool DeskLive=>cellar!=null && run!=null && phase==Phase.Shop && station==Station.Ledger;
    readonly record struct DeskProp(int Kind,int Index,V3 C,float W,float D,float Px,float Py,float Base,float Peak);
    const int PLedger=0,PBundle=1,PBox=2,PNote=3,PCard=4,PSlip=5,PContract=6;
    readonly Dictionary<int,float> lifts=new();
    int hotProp=-1;
    static int PropKey(DeskProp p)=>p.Kind*16+p.Index;
    void DeskCamera()
    {
        cam.Position=new(0,2.42f,-2.82f);cam.Fov=52;
        cam.LookAt(new V3(0,1.1f,-3.66f));
    }
    // Opening a pact from the gate walks back to the desk.
    void GoToDesk()
    {
        if(cellar==null || station==Station.Ledger)return;
        station=Station.Ledger;CaptureMouse(false);DeskCamera();
    }
    // The ledger's pages, the bundle's top sheet and the chest's lid are the
    // surfaces of the modelled props in Cellar; the game writes on them.
    static readonly DeskProp LedgerProp=new(PLedger,0,new(Cellar.LedgerAt.X,Cellar.LedgerTop,Cellar.LedgerAt.Z),.88f,.66f,740,555,0,0);
    static readonly DeskProp BundleProp=new(PBundle,0,new(Cellar.BundleAt.X,Cellar.BundleTop,Cellar.BundleAt.Z),.3f,.21f,240,168,0,0);
    static readonly DeskProp BoxProp=new(PBox,0,new(Cellar.ChestAt.X,Cellar.ChestTop,Cellar.ChestAt.Z),.37f,.27f,240,175,0,0);
    static readonly DeskProp ContractProp=new(PContract,0,new(0,1.23f,-3.82f),.86f,.74f,640,550,.45f,.45f);
    List<DeskProp> DeskProps()
    {
        var list=new List<DeskProp>();
        if(!renewing)
        {
            list.Add(LedgerProp);list.Add(BundleProp);list.Add(BoxProp);
        }
        if(desk==Desk.Notes)
        {
            int n=run.Offers.Length;
            for(int i=0;i<n;i++)list.Add(new(PNote,i,new((i-(n-1)*.5f)*.58f,1.235f,-3.6f),.5f,.42f,356,300,deskChoice==i?.55f:.45f,0));
        }
        else if(desk==Desk.Pawn)
        {
            int n=run.Cards.Count;
            for(int i=0;i<n;i++)list.Add(new(PCard,i,new((i-(n-1)*.5f)*.27f,1.235f,-3.6f),.24f,.35f,206,300,deskChoice==i?.55f:.45f,0));
        }
        if(renewing)
        {
            if(MustExchange)
            {
                int n=run.Cards.Count;
                for(int i=0;i<n;i++)list.Add(new(PCard,i,new((i-n*.5f)*.25f,1.1f,-3.25f),.21f,.263f,206,258,.05f,.9f));
                list.Add(new(PSlip,0,new((n-n*.5f)*.25f+.02f,1.1f,-3.25f),.21f,.149f,206,146,.05f,.8f));
            }
            list.Add(ContractProp);
        }
        // Lifted papers on top; otherwise loose papers above the ledger, box and bundle.
        return list.OrderBy(p=>Lift(p)>.04f?1+Lift(p):p.Kind>=PNote?.5f:0).ToList();
    }
    // While papers are out, only they (and the bundle or box that put them there) answer the hand.
    bool Touchable(DeskProp p)=>desk==Desk.None && !renewing || p.Kind>=PNote ||
        desk==Desk.Notes && p.Kind is PBundle or PBox || desk==Desk.Pawn && p.Kind==PBox;
    float Lift(DeskProp p)=>lifts.TryGetValue(PropKey(p),out var l)?l:p.Base;
    Transform2D PropXf(DeskProp p)
    {
        var (c,x,u)=PropFrame(p);
        return Sheet(c,x,u,p.W,p.D,p.Px,p.Py);
    }
    // Centre, page-right and page-up directions of a prop's paper in the room.
    (V3 C,V3 X,V3 U) PropFrame(DeskProp p)
    {
        V3 c=p.C,x=V3.Right,u=V3.Forward;
        float lift=Lift(p);
        if(lift>0)
        {
            var b=cam.GlobalTransform.Basis;
            var rest=cam.UnprojectPosition(p.C);
            var aim=new V(Math.Clamp(rest.X,p.Px*.5f+16,1584-p.Px*.5f),Math.Clamp(rest.Y-170,p.Py*.5f+(p.Kind==PContract?222:150),884-p.Py*.5f));
            float depth=450*p.W/(p.Px*MathF.Tan(Mathf.DegToRad(cam.Fov)*.5f));
            var up=cam.ProjectPosition(aim,depth);
            float s=lift*lift*(3-2*lift);
            c=c.Lerp(up,s);x=x.Lerp(b.X,s).Normalized();u=u.Lerp(b.Y,s).Normalized();
        }
        return (c,x,u);
    }
    // Where the mouse ray meets a paper, in the page's own pixels, or null.
    V? PropLocal(DeskProp p,V at)
    {
        var (c,x,u)=PropFrame(p);
        var n=x.Cross(u);
        var o=cam.ProjectRayOrigin(at);var d=cam.ProjectRayNormal(at);
        float den=d.Dot(n);
        if(Math.Abs(den)<1e-6f)return null;
        float t=(c-o).Dot(n)/den;
        if(t<0)return null;
        var h=o+d*t-c;
        float lx=h.Dot(x)/p.W, ly=-h.Dot(u)/p.D;
        if(Math.Abs(lx)>.5f || Math.Abs(ly)>.5f)return null;
        return new V((lx+.5f)*p.Px,(ly+.5f)*p.Py);
    }
    bool OnProp(DeskProp p,V at)=>PropLocal(p,at)!=null;
    Rect2 PropRect(DeskProp p)=>Bounds(PropXf(p),new Rect2(0,0,p.Px,p.Py));
    DeskProp? PropAt(V at)
    {
        DeskProp? hit=null;
        foreach(var p in DeskProps())
            if(Touchable(p) && OnProp(p,at))hit=p;
        return hit;
    }
    Rect2 PropRect(int kind,int index=0)
    {
        foreach(var p in DeskProps())if(p.Kind==kind && p.Index==index)return PropRect(p);
        return new Rect2(-100,-100,1,1);
    }
    float lidOpen;
    void WatchDesk(float dt)
    {
        if(cellar!=null)
        {
            // The chest opens while cards are offered for pawn.
            float want=DeskLive && desk==Desk.Pawn?1:0;
            lidOpen+=(want-lidOpen)*Math.Min(1,dt*9);
            if(cellar.PawnLid!=null)cellar.PawnLid.Rotation=new(-1.25f*lidOpen,0,0);
            // The claws step back off the desk while the player works at it.
            cellar.ShowHands(!DeskLive);
        }
        hotProp=-1;
        if(!DeskLive){lifts.Clear();UpdatePapers();return;}
        var props=DeskProps();
        if(!help && !pauseMenu && creditOffer==null)
            foreach(var p in props)if(Touchable(p) && OnProp(p,mouse))hotProp=PropKey(p);
        foreach(var p in props)
        {
            int k=PropKey(p);
            // Papers stay put under the mouse; the lender explains them instead.
            float target=p.Base;
            float l=Lift(p);
            lifts[k]=l+(target-l)*Math.Min(1,dt*11);
        }
        UpdatePapers();
    }
    static readonly Rect2 DeskBackRect=new(1362,828,222,56);

    void DrawDeskScene()
    {
        // The papers themselves are textured quads in the room (Papers).
        string line=renewing?(MustExchange?"카드 자리가 꽉 찼군. 하나 내놓든지, 새 카드를 포기하든지.":"도장만 찍으면 돼. 돈은 바로 내주지.")
            :desk==Desk.Notes?"쪽지 1장 선택   /   흰 쪽지는 계속 유지   ·   붉은 쪽지는 다음 계약에 적용"
            :desk==Desk.Pawn?"쓸 만하면 장부에서 까 주지. 돌려받을 생각은 마."
            :run.CanRenew?(run.RewardDays>0 && !FinalPact?"지금 끝내면 압류품을 주지. 더 벌고 싶으면 철문으로 가게.":"약속한 돈은 다 받았어. 이제 다음 계약서에 서명하게.")
            :run.Remaining==0?"오늘이 마지막 밤이야. 목숨값은 챙겨 왔겠지.":"갚을 만큼 가져와. 완납하면 남은 경기를 건너뛸 수 있어.";
        if(run.Rings==3 && match.Royal!=0 && desk==Desk.None && !renewing)line="그분도 한때는 네 자리에 앉으셨지.";
        if(run.CanRenew && run.Side.Accepted!=null && desk==Desk.None)line="계약을 갈아도 이미 한 거래는 다음 경기까지 유효해.";
        var (title,body,foot)=DeskTalk();
        // Notices at the desk come out of the lender's mouth too.
        if(messageTime>0 && title==null)line=message;
        else if(messageTime>0)foot=message;
        DrawBubble(title,body??line,foot);
        bool back=DeskBackRect.HasPoint(mouse);
        Text((desk!=Desk.None||renewing?"내려놓기  E":"물러나기  E")+"  ▶",DeskBackRect.End.X-12,DeskBackRect.GetCenter().Y,19,back?Yellow:new Color(Soft,.75f),1);
    }
    // What the lender says about the thing under the mouse.
    (string Title,string Body,string Foot) DeskTalk()
    {
        int kind=hotProp/16, i=hotProp%16;
        if(hotProp<0)return (null,null,null);
        switch(kind)
        {
            case PNote when i<run.Offers.Length:
            {
                var o=run.Offers[i];
                string action=deskChoice==i?"다시 클릭해 확정":"클릭해 선택";
                return (o.Name+"   /   "+(o.Red?"다음 계약 특약":o.Label),o.Gain,
                    (o.Red?"대가   "+o.Cost:o.Foot)+"     ·     "+action);
            }
            case PCard when i<run.Cards.Count:
            {
                var c=Run.Traits[run.Cards[i]];
                string head=$"{c.Name}   Lv{run.CardLevels[i]}  ·  {CardEffect(run.Cards[i],run.CardLevels[i])}  ·  도장 {run.Training[run.Cards[i]]}/{Run.TrainingGoal}";
                string effect=CardDescription(run.Cards[i],run.CardLevels[i]);
                if(desk==Desk.Pawn)return (head,effect,$"맡기면 빚 −{Math.Min(run.Due,run.PawnValue(i))}G  ·  "+(deskChoice==i?"한 번 더 누르면 맡긴다":"누르면 고른다"));
                return (head,effect,"이 카드를 내주고 "+Run.Traits[run.BonusTrait].Name+"를 받는다");
            }
            case PSlip: return ("새 카드 포기","압류품 카드 "+Run.Traits[run.BonusTrait].Name+"는 받지 않고 지금 카드를 그대로 둔다.",null);
            case PContract:
            {
                bool seal=SignButton.HasPoint(mouse);
                string terms=$"밑천 {run.NextLoan}G 수령   ·   서명 직후 빚 {run.NextDue}G   ·   기한 {run.NextTerm}{run.TermUnit}";
                if(seal)return ("서명",CanSign?terms:"교체할 보유 카드 또는 ‘새 카드 포기’ 선택 필요",NextSiteLabel);
                if(run.BonusCopies>0)return (Run.Traits[run.BonusTrait].Name,CardDescription(run.BonusTrait,1),"조기 상환 보상   ·   "+BonusSummary());
                return ("재계약서",terms,NextSiteLabel);
            }
            case PLedger:
            {
                int pay=Math.Min(run.Gold,run.Due);
                string act=run.CanRenew?"누르면 재계약":pay>0?$"누르면 {pay}G 상환":run.Due==0?"완납":"낼 돈이 없다";
                return ($"장부  ·  남은 빚 {run.Due}G",$"원금 {run.Principal}G  ·  외상 {run.CreditDebt}G  ·  거래·급전 {run.DealDebt+run.RushDebt}G  ·  감면 {run.Waived}G  ·  상환 {run.Prepaid}G  ·  가진 돈 {run.Gold}G",act);
            }
            case PBundle:
                return ("재계약 쪽지",desk==Desk.Notes?(run.CanRedial?$"마음에 안 들면 티켓 {Run.RedialFee}장 내고 세 장을 다시 받는다.":"다시 받기는 이미 썼다.")
                    :run.OffersOpen?"빚을 다 갚았으니 세 장 중 하나를 고를 수 있다.":run.CanRenew?"이번 쪽지는 이미 골랐다.":"빚을 다 갚으면 풀린다.",
                    desk==Desk.Notes?(run.CanRedial?"누르면 다시 받기":null):run.OffersOpen?"누르면 펼친다":null);
            case PBox:
                return ("전당함",desk==Desk.Pawn?"맡기지 않고 닫는다.":run.Due>0 && run.Cards.Count>0?"카드를 맡기면 그 값만큼 빚을 깎아 준다. 돌려받을 수 없다.":"맡길 것이 없다.",
                    desk==Desk.Pawn?"누르면 닫기":run.Due>0 && run.Cards.Count>0?"누르면 카드를 펼친다":null);
        }
        return (null,null,null);
    }
    // A speech bubble from the lender at the top of the view, laid out like a popup.
    void DrawBubble(string title,string body,string foot)
    {
        const float w=860,x=800-w/2,y=26;
        int size=19;
        float Width(string str)=>font.GetStringSize(str,HorizontalAlignment.Left,-1,size).X;
        // Wrap the body to at most three lines.
        var lines=new List<string>();string cur="";
        foreach(var word in DeskWords(body))
        {
            string next=cur.Length==0?word:cur+" "+word;
            if(Width(next)<=w-60 || cur.Length==0){cur=next;continue;}
            lines.Add(cur);cur=word;
        }
        if(cur.Length>0)lines.Add(cur);
        if(lines.Count>3)lines=new List<string>{lines[0],lines[1],string.Join(" ",lines.Skip(2))};
        float h=30+(title!=null?38:0)+lines.Count*28+(foot!=null?32:0);
        var r=new Rect2(x,y,w,h);
        pen.DrawColoredPolygon(new[]{new V(770,y+2),new V(830,y+2),new V(812,y-24)},new Color("2a1a10"));
        pen.DrawColoredPolygon(new[]{new V(776,y+6),new V(824,y+6),new V(811,y-17)},new Color("efe2c2"));
        Slab(r.Grow(3),new Color("2a1a10"),12);
        Slab(r,new Color("efe2c2"),10);
        float ty=y+28;
        if(title!=null)
        {
            PlainText(title,800,ty,24,InkRed,w-50);
            pen.DrawLine(new(x+40,ty+20),new(x+w-40,ty+20),new Color("b8a07a"),2);
            ty+=40;
        }
        foreach(var l in lines){PlainText(l,800,ty,size,InkBrown,w-50);ty+=28;}
        if(foot!=null)PlainText(foot,800,ty+4,16,new Color("7a5a2a"),w-50);
    }
    void DrawLedgerBook(bool hot)
    {
        pen.DrawRect(new Rect2(0,0,370,555),Paper);pen.DrawRect(new Rect2(370,0,370,555),Paper);
        AgePaper(new Rect2(0,0,370,555));AgePaper(new Rect2(740,0,-370,555));
        // Shade into the spine so the two pages read as curved paper.
        for(int i=0;i<10;i++)
        {
            var shade=new Color(PaperDark,.5f*(1-i/10f));
            pen.DrawRect(new Rect2(370-(i+1)*4,0,4,555),shade);
            pen.DrawRect(new Rect2(370+i*4,0,4,555),shade);
        }
        if(hot){pen.DrawRect(new Rect2(0,0,740,555),Yellow,false,5);}
        int extra=run.DealDebt+run.RushDebt;
        PlainText($"제{run.Round+1}계약  /  {run.ContractCount}",188,52,30,InkBrown,320);
        pen.DrawLine(new(40,90),new(336,90),InkBrown,2);
        void Row(float y,string a,string b,Color c){PlainText(a,110,y,28,InkBrown,150);PlainText(b,270,y,30,c,150);}
        Row(128,"원금",run.Principal+"G",InkBrown);
        Row(178,"외상","+"+run.CreditDebt+"G",run.CreditDebt>0?InkRed:InkBrown);
        Row(228,"거래·급전","+"+extra+"G",extra>0?InkRed:InkBrown);
        Row(278,"감면","−"+run.Waived+"G",run.Waived>0?new Color("2d6a60"):InkBrown);
        Row(328,"상환",run.Prepaid+"G",new Color("2d6a60"));
        pen.DrawLine(new(40,368),new(336,368),InkBrown,2);
        bool early=run.RewardDays>0 && !FinalPact;
        PlainText(early?$"{run.RewardDays}일 포기 시":"계약 만료 시",188,410,26,InkBrown,320);
        PlainText(BonusSummary(),188,456,26,InkRed,320);
        if(early && run.BonusCopies>0)DrawEtching(run.BonusTrait,new Rect2(148,478,80,58),Bronze);
        PlainText(run.CanRenew?"완납 증서":"남은 빚",552,60,34,InkBrown,320);
        pen.DrawLine(new(400,100),new(704,100),InkBrown,2);
        if(run.Due==0)
        {
            pen.DrawArc(new V(552,230),92,0,Mathf.Tau,40,InkRed,8);
            PlainText("완 납",552,230,64,InkRed,170);
        }
        else PlainText(run.Due+"G",552,226,96,InkRed,320);
        PlainText($"남은 기간 {run.Remaining}일  ·  가진 돈 {run.Gold}G",552,360,26,InkBrown,330);
        int pay=Math.Min(run.Gold,run.Due);
        string act=run.CanRenew?(early?"조기 종료 · 재계약":"재계약하기"):pay>0?$"{pay}G 갚기":run.Due==0?"":"갚을 돈이 없다";
        if(act.Length>0)
        {
            var b=new Rect2(410,420,284,80);
            pen.DrawRect(b,hot?new Color("7a1a12"):new Color("5c140f"));
            pen.DrawRect(b,new Color("2a0a08"),false,4);
            PlainText(act,552,460,32,new Color("f2d9a8"),260);
        }
    }
    void DrawBundle(bool hot)
    {
        bool live=run.OffersOpen || desk==Desk.Notes;
        // The bundle itself is modelled; only a highlight and a slip of a tag are drawn.
        if(hot)pen.DrawRect(new Rect2(0,0,240,168),Yellow,false,6);
        else if(live)pen.DrawRect(new Rect2(0,0,240,168),new Color(Yellow,.35f+.25f*MathF.Sin(now*4)),false,4);
    }
    void DrawPawnBox(bool hot)
    {
        if(hot)pen.DrawRect(new Rect2(0,0,240,175),Yellow,false,6);
    }
    void DrawNote(int i,bool hot)
    {
        var offers=run.Offers;
        if(i>=offers.Length)return;
        DrawNoteFace(offers[i],new Rect2(0,0,356,300),i,hot);
    }
    // The physical slips and the flat desk share the same printable area.
    // Keep both the selection border and the confirm hint inside the texture.
    void DrawNoteFace(Run.Offer o,Rect2 r,int i,bool hot)
    {
        bool chosen=deskChoice==i;
        float x=r.Position.X,y=r.Position.Y,cx=r.GetCenter().X;
        Color ink=o.Red?White:new Color("251910"), dim=o.Red?new Color("efb4a6"):new Color("5b4634");
        Color banner=o.Red?new Color("320907"):new Color("382419");
        Slab(r,chosen?Yellow:hot?White:new Color("0a0706"),6);
        Slab(r.Grow(chosen? -6: -4),o.Red?new Color("5b1613"):new Color("e2d3af"),4);
        AgePaper(r.Grow(-5),o.Red?.8f:1);
        pen.DrawRect(new(x+11,y+11,334,34),banner);
        Text($"{i+1}",x+28,y+28,16,Soft);
        Text(o.Red?"붉은 쪽지  ·  다음 계약":o.Label,cx,y+28,17,o.Red?Yellow:White,0,270);
        PlainText(o.Name,cx,y+74,28,ink,314);
        pen.DrawLine(new(x+21,y+99),new(x+335,y+99),dim,1);
        if(o.Red)
        {
            PlainParagraph(o.Gain,x+22,y+120,18,312,ink,3,22);
            pen.DrawRect(new(x+12,y+179,332,74),banner);
            PlainText("대가",x+47,y+200,16,dim,53);
            PlainParagraph(o.Cost,x+85,y+198,17,248,Yellow,3,21);
        }
        else
        {
            PlainParagraph(o.Gain,x+24,y+130,20,308,ink,4,27);
            pen.DrawLine(new(x+24,y+230),new(x+332,y+230),dim,1);
        }
        if(chosen)pen.DrawRect(new(x+12,y+257,332,32),banner);
        PlainText(chosen?"다시 눌러 확정":o.Red?Run.Deals[o.Arg].Line:o.Foot,cx,y+272,chosen?17:15,chosen?Yellow:dim,314);
    }
    void DrawDeskCard(int i,bool hot)
    {
        if(i>=run.Cards.Count)return;
        int id=run.Cards[i];
        bool pawn=desk==Desk.Pawn;
        float h=pawn?300:258;
        var r=new Rect2(0,0,206,h);
        bool chosen=pawn?deskChoice==i:replaceSlot==i;
        if(chosen)Slab(r.Grow(5),Yellow);
        Box(r,chosen?new("39160f"):hot?new("261813"):Ink,chosen?Yellow:hot?White:Bronze,false);
        DrawEtching(id,new(43,14,120,120),Bronze);
        Text(Run.Traits[id].Name,103,156,20,White,0,190);
        Text($"Lv{run.CardLevels[i]}  ·  도장 {run.Training[id]}/{Run.TrainingGoal}",103,186,16,Cyan,0,190);
        if(pawn)
        {
            pen.DrawLine(new(18,214),new(188,214),Bronze,1);
            Text("빚 −"+Math.Min(run.Due,run.PawnValue(i))+"G",103,252,24,Yellow,0,190);
            if(chosen){Slab(new Rect2(10,-46,186,38),new Color("3a1a08"),5);Text("한 번 더 눌러 맡기기",103,-27,15,Yellow,0,176);}
        }
        else Text(chosen?"이 카드를 내준다":"교체",103,226,17,chosen?Yellow:Soft,0,190);
    }
    void DrawSlip(bool hot)
    {
        var r=new Rect2(0,0,206,146);
        bool chosen=replaceSlot==-2;
        if(chosen)Slab(r.Grow(5),Yellow);
        Slab(r,chosen?new Color("4d100e"):hot?new Color("3a1512"):new Color("2a0f0d"),5);
        PlainText("새 카드",103,48,24,White,190);
        PlainText("포기",103,92,30,chosen?Yellow:new Color("ff9a86"),190);
    }
    Rect2 SealOnContract=>new(640-206,550-150,190,136);
    void DrawContract()
    {
        var r=new Rect2(0,0,640,550);
        // The scroll and its wax are modelled (LenderDesk); only the writing is drawn.
        bool model=HeroModels.Enabled;
        if(!model){Slab(r.Grow(4),new Color("2a1a10"),6);Slab(r,Paper,5);}
        PlainText($"제{run.Round+2}계약",90,40,22,new Color("5b4634"),160);
        PlainText("재 계 약 서",320,42,36,InkBrown,300);
        PlainText($"{run.ContractCount}계약 중",560,40,20,new Color("5b4634"),140);
        pen.DrawLine(new(30,74),new(610,74),InkBrown,2);
        string[] heads={"받을 밑천","서명 직후 빚","상환 기한"};
        string[] values={run.NextLoan+"G",run.NextDue+"G",run.NextTerm+run.TermUnit};
        for(int i=0;i<3;i++)
        {
            float x=110+i*210;
            PlainText(heads[i],x,104,18,new Color("5b4634"),190);
            PlainText(values[i],x,144,36,i==1?InkRed:InkBrown,190);
        }
        pen.DrawLine(new(30,178),new(610,178),new Color("8a7356"),1);
        if(run.Clause>=0)
        {
            PlainText(Run.Deals[run.Clause].Name+"  ·  "+run.DealGain(run.Clause),320,200,18,InkBrown,590);
            PlainText("대가  ·  "+run.DealCost(run.Clause),320,225,18,InkRed,590);
        }
        else PlainText("카드와 흰 쪽지의 효과는 다음 계약에도 유지",320,211,18,InkBrown,590);
        PlainText((run.RewardDays>0?$"{run.RewardDays}일 포기":"정상 만료")+"  ·  "+BonusSummary(),320,258,19,InkBrown,590);
        if(MustExchange)
        {
            PlainText(Run.Traits[run.BonusTrait].Name+"  ·  "+CardDescription(run.BonusTrait,1),320,290,16,InkBrown,590);
            PlainText("자리가 꽉 찼다. 책상 앞 카드 중 내줄 카드를 고르거나 새 카드를 포기.",320,326,17,InkRed,590);
            DrawEtching(run.BonusTrait,new Rect2(40,350,110,110),Bronze);
        }
        else if(run.BonusCopies>0)
        {
            DrawEtching(run.BonusTrait,new Rect2(40,280,110,110),Bronze);
            PlainText(Run.Traits[run.BonusTrait].Name,290,300,24,InkBrown,260);
            PlainParagraph(CardDescription(run.BonusTrait,1),166,336,17,260,InkBrown,3,24);
        }
        else PlainText("서명 후 지하실을 둘러보고 철문으로 나가면 된다.",320,320,18,new Color("5b4634"),590);
        PlainText(NextSiteLabel,290,477,18,InkRed,262);
        pen.DrawLine(new(40,500),new(380,500),InkBrown,2);
        PlainText("빌리는 자 서명",120,522,16,new Color("5b4634"),200);
        var seal=SealOnContract;
        bool hot=SignButton.HasPoint(mouse) && hotProp==PContract*16;
        var c=seal.GetCenter();
        if(!model)
        {
            pen.DrawCircle(c+new V(3,5),62,new Color(0,0,0,.25f));
            pen.DrawCircle(c,hot&&CanSign?64:60,CanSign?new Color(hot?"c42a1a":"9a1c12"):new Color("6d5a48"));
            pen.DrawArc(c,48,0,Mathf.Tau,32,new Color(1,1,1,.18f),3);
        }
        PlainText(CanSign?"서명":"카드 먼저",c.X,c.Y-2,CanSign?30:20,new Color("f4dcc0"),110);
    }
}

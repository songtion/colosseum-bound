using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    int recapTab,sponsorPage;
    const int BoardTab=0, ReceiptTab=1, SponsorRows=2;
    static readonly string[] RecapTabs={"점수판","정산"};
    static Rect2 RecapButton(int i)=>new(268+169*i,88,161,44);
    static readonly Rect2 SponsorBand=new(272,443,1056,83),
        SponsorPrev=new(281,484,39,34),SponsorNext=new(395,484,39,34);

    // An area throw can reach several fighters. Show each landing once.
    Entry[] sponsorRows;
    Entry[] Sponsors=>sponsorRows??=journal.Where(r=>r.Kind is Moment.Delivery or Moment.Miss).ToArray();
    int SponsorPages=>Math.Max(1,(Sponsors.Length+SponsorRows-1)/SponsorRows);

    void SelectRecap(int tab)
    {
        if(tab==recapTab)return;
        recapTab=tab;
        sound.Play("select");
    }

    bool RecapInput(InputEvent ev)
    {
        if(resultTime<=.6f || help || title || pauseMenu)return false;
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Tab})
        {
            SelectRecap(recapTab==BoardTab?ReceiptTab:BoardTab);
            return true;
        }
        if(recapTab!=ReceiptTab || SponsorPages<=1 ||
            ev is not InputEventMouseButton {Pressed:true} wheel ||
            wheel.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown) ||
            !SponsorBand.HasPoint(wheel.Position))return false;
        int d=wheel.ButtonIndex==MouseButton.WheelUp?-1:1;
        sponsorPage=Math.Clamp(sponsorPage+d,0,SponsorPages-1);
        return true;
    }

    bool RecapClick()
    {
        if(resultTime<=.6f)return false;
        for(int i=0;i<RecapTabs.Length;i++)
        {
            if(!RecapButton(i).HasPoint(mouse))continue;
            SelectRecap(i);
            return true;
        }
        if(recapTab!=ReceiptTab || SponsorPages<=1)return false;
        if(SponsorPrev.HasPoint(mouse))sponsorPage=Math.Max(0,sponsorPage-1);
        else if(SponsorNext.HasPoint(mouse))sponsorPage=Math.Min(SponsorPages-1,sponsorPage+1);
        else return false;
        sound.Play("select");
        return true;
    }

    void DrawRecap(Fighter pick,bool alive)
    {
        for(int i=0;i<RecapTabs.Length;i++)
        {
            var b=RecapButton(i);
            if(i==recapTab)
            {
                Slab(b,new Color("533d1f"));
                pen.DrawRect(new(b.Position.X+3,b.End.Y-3,b.Size.X-6,3),Yellow);
                Text(RecapTabs[i],b.GetCenter().X,b.GetCenter().Y,22,Yellow);
            }
            else Button(b,RecapTabs[i],Bronze,19);
        }
        Text(match.Royal!=0?Run.RoyalTitle(match.Royal)+$" · {match.Alive}명":$"{run.CalendarDay}일 차   ·   {match.Fighters.Count(f=>f.Alive)}명 생존",637,110,19,White,-1,186);
        pen.DrawLine(new(841,95),new(841,125),Bronze,1);
        Text($"내 베팅   {pick.Kind+1}번 {pick.Name}",863,110,18,White,-1,170);
        Text(alive?"적중":"실패",1070,110,21,alive?Cyan:Red);
        if(recapTab==BoardTab)
        {
            DrawBoardPayout(alive);
            DrawScoreboard(pick);
            return;
        }
        Text($"판돈 {run.TotalStake}G   {Run.FormatOdds(run.OddsQuarters(pick))}",1324,110,19,Brass,1,208);
        DrawHighlight(pick,alive);
        DrawSettle(pick,alive);
        DrawSponsors();
    }

    // This line is independent of the gold receipt, including on a lost bet.
    void DrawGrowthReceipt()
    {
        int active=run.TrainingMask,raised=run.RaisedMask;
        int count=System.Numerics.BitOperations.PopCount((uint)active);
        float width=Math.Min(218,917f/count);
        Text(raised!=0?"특성 강화":"성장 도장",281,510,17,raised!=0?Yellow:Cyan,-1,106);
        int col=0;
        for(int i=0;i<run.Cards.Count;i++)
        {
            if((active&(1<<i))==0)continue;
            int id=run.Cards[i],level=run.CardLevels[i];
            bool up=(raised&(1<<i))!=0;
            float x=400+width*col++;
            var tint=up?Yellow:Cyan;
            float flash=Mathf.Clamp((1.65f-resultTime)*1.4f,0,1);
            Slab(new(x,495,width-5,30),tint.Darkened(.84f-.18f*flash),3);
            string amount=up?$"Lv{level-1} → {level}":$"{run.Training[id]}/{Run.TrainingGoal}";
            Text(Run.Traits[id].Name+"  "+amount,x+(width-5)/2,510,16,tint,0,width-16);
        }
    }

    // Both tabs follow the same clock. Looking at details never restarts a payout.
    void DrawBoardPayout(bool alive)
    {
        var total=(long)run.Survival+run.Actions;
        if(alive && SettleT<StampAt)
        {
            Text("배당",1158,110,17,Soft);
            Text(Run.FormatOdds(run.OddsQuarters(run.Pick)),1324,110,25,Brass,1,124);
            return;
        }
        float roll=alive?Ease((SettleT-StampAt-.08f)/RollTime):1;
        long amount=roll<1?(long)Math.Round(run.Survival*(double)roll):total;
        Text("총수령",1158,110,17,Soft);
        Text(amount+"G",1324,110,28,amount>0?Yellow:Soft,1,125);
    }
    string NoteReceipt(bool alive)
    {
        if(!alive && run.KeepsakeGold>0)return $"유품 상자   다음 경기 +{run.KeepsakeGold}G";
        if(run.Sworn(Run.Oath.Delivery))return run.DeliveryItem<0?"한 발의 값   미투척 · 기본 배당":"한 발의 값   "+run.DeliveryStatus;
        if(alive && run.NoteProgress!="")return run.NoteProgress;
        var debt=journal.LastOrDefault(e=>e.Kind==Moment.Debt);
        return debt!=null?$"{debt.Title}   빚 {debt.Amount:+#;-#;0}G":"";
    }
    // A loss stakes the whole pot on one moment. Otherwise highlight the
    // biggest payment before odds. A cardless debut can still show a real hit.
    void DrawHighlight(Fighter pick,bool alive)
    {
        var best=alive ? journal.Where(e=>e.Kind is Moment.Pot or Moment.Cash).MaxBy(e=>e.Amount) ?? strongest
            : journal.LastOrDefault(e=>e.Kind==Moment.Out);
        var tint=alive?Cyan:Red;
        var band=new Rect2(272,148,1056,100);
        Slab(band,tint.Darkened(.83f));
        int card=best?.Card??-1;
        if(card>=0)DrawEtching(card,new(285,157,82,82),Brass);
        else
        {
            Chip(new(326,198),tint,35);
            Text((pick.Kind+1).ToString(),326,198,27,White);
        }
        string when=Seconds(best?.Tick??match.CurrentTick);
        string note=NoteReceipt(alive);
        Text($"{pick.Name}  ·  {(alive?"생존":"탈락")}      /      {when}",392,176,19,tint,-1,note==""?580:320);
        if(note!="")Text(note,1007,176,17,Brass,1,289);
        string title=best?.Title??$"{pick.Name}  ·  최종 {match.Goal}인 "+(alive?"생존":"탈락");
        Text(title,392,214,27,White,-1,635);
        string impact=best?.Kind switch
        {
            Moment.Pot=>$"팟 +{best.Amount}G",
            Moment.Cash=>$"별도 +{best.Amount}G",
            Moment.Strike=>"최대 정타",
            _=>alive?$"배당 {Run.FormatOdds(run.OddsQuarters(pick))}":"판돈 · 팟 몰수"
        };
        Text(impact,1300,202,29,alive?Yellow:Red,1,254);
        if(alive && Settling)return;
        int shortfall=Math.Max(0,run.Due-run.Gold);
        long lost=alive?0:(long)run.TotalStake+run.Forfeit;
        void Sum(int col,string label,long value,Color ink)
        {
            float x=404+264*col;
            if(col>0)pen.DrawLine(new(x-132,268),new(x-132,335),Bronze,1);
            Text(label,x,280,18,Soft);
            Text(value+"G",x,319,32,ink,0,235);
        }
        Sum(0,"총수령",(long)run.Survival+run.Actions,Yellow);
        Sum(1,"몰수",lost,lost>0?Red:Soft);
        Sum(2,"잔액",run.Gold,White);
        Sum(3,shortfall>0?"상환 부족액":"상환 후 남는 돈",Math.Abs(run.Gold-run.Due),shortfall>0?Red:Cyan);
    }
    // Show where a bonus came from, and which side of the odds it belongs on.
    // Older journals have no Source field, so retain the recorded title.
    string FlatDetail()
    {
        if(run.FlatPot<=0)return "";
        int remaining=run.FlatPot;
        var items=new List<string>();
        void Add(string label,int amount)
        {
            if(amount<=0 || amount>remaining)return;
            items.Add($"{label} {amount}G");remaining-=amount;
        }
        Add("첫 연계",run.StarterPot);
        foreach(string key in new[]{"퍼스트킬","맹수 사냥","칭호","절벽 통행세","유품 상자","장물아비"})
            Add(key,journal.Where(e=>e.Kind==Moment.Pot && (e.Source==key ||
                e.Source==null && e.Title.StartsWith(key,StringComparison.Ordinal))).Sum(e=>e.Amount));
        if(run.TableBonus>0)
        {
            var row=journal.LastOrDefault(e=>e.Kind==Moment.Pot && e.Title.StartsWith("판 곱",StringComparison.Ordinal));
            Add(run.PotMultiplierNames!="" ? run.PotMultiplierNames :
                row?.Source is not (null or "판 곱") ? row.Source : "팟 보너스",run.TableBonus);
        }
        Add("이월 팟",remaining);
        return string.Join(" + ",items);
    }
    string CashDetail()
    {
        if(run.Actions<=0)return "";
        var items=new List<string>();
        int remaining=run.Actions;
        foreach(var g in journal.Where(e=>e.Kind==Moment.Cash).GroupBy(e=>e.Source??e.Title.Split("   /")[0]))
        {
            int amount=g.Sum(e=>e.Amount);
            if(amount<=0 || amount>remaining)continue;
            items.Add($"{(g.Key=="보험 증서"?"보험 환급":g.Key)} +{amount}G");remaining-=amount;
        }
        if(remaining>0)items.Add($"별도 수령 +{remaining}G");
        return string.Join("   ·   ",items);
    }
    string PotDetail(int wages)
    {
        string wage=wages>0?$"수당 {wages}G ×{run.ChainFactor}":"";
        if(run.FlatPot==0)return wages>0?wage:"팟 0G";
        return (wages>0?wage+" + ":"")+FlatDetail();
    }
    void DrawReceipt(Fighter pick,bool alive)
    {
        string parts=PotDetail(run.RawPot);
        string split=alive
            ? $"(판돈 {run.TotalStake}G + {parts}) {Run.FormatOdds(run.OddsQuarters(pick))}"+(run.RoundedSurvival?" → 올림 ":" = ")+$"{run.Survival}G"
            : $"판돈 {run.TotalStake}G + {parts} = {(long)run.TotalStake+run.SettledPot}G 몰수";
        Text(split,288,380,21,alive?Yellow:Red,-1,755);
        Text($"빚 {run.Due}G    ·    {run.Deadline}일 차 마감",1311,380,17,White,1,255);
        string fee=run.Insured?$"보험료 {run.InsuranceFee}G 선납    ·    ":"";
        string side=CashDetail();
        if(side=="")side=alive?$"생존 배당 {Run.FormatOdds(run.OddsQuarters(pick))} 적용":"생존 배당 미지급";
        bool extra=run.Side.Result.Length>0;
        Text($"최종 팟 {run.SettledPot}G    ·    "+fee+side,288,415,17,Soft,-1,extra?530:1024);
        if(extra)Text(run.Side.Result,1311,415,17,Cyan,1,478);
    }

    void DrawSponsors()
    {
        var rows=Sponsors;
        Slab(SponsorBand,new Color("201b17"));
        pen.DrawLine(new(445,452),new(445,517),Bronze,1);
        Text("후원 기록",358,SponsorPages>1?465:484,20,Brass);
        if(SponsorPages>1)
        {
            Button(SponsorPrev,"◀",Bronze,15,sponsorPage>0);
            Text($"{sponsorPage+1}/{SponsorPages}",357,501,15,Soft,0,66);
            Button(SponsorNext,"▶",Bronze,15,sponsorPage+1<SponsorPages);
        }
        if(rows.Length==0)
        {
            Text("이번 경기에는 후원 기록이 없어.",470,484,18,Soft,-1,835);
            return;
        }
        int start=sponsorPage*SponsorRows,count=Math.Min(SponsorRows,rows.Length-start);
        if(count>1)pen.DrawLine(new(463,484),new(1310,484),new Color(Bronze,.45f),1);
        for(int i=0;i<count;i++)
        {
            var row=rows[start+i];
            bool miss=row.Kind==Moment.Miss;
            float y=count==1?484:464+41*i;
            bool hover=new Rect2(450,y-19,870,38).HasPoint(mouse);
            if(hover)pen.DrawRect(new(450,y-19,870,38),new Color(Brass,.11f));
            Text(Seconds(row.Tick),463,y,15,Soft,-1,78);
            ItemIcon(row.Item,new(561,y),31);
            Text(row.Source??Run.Items[row.Item],586,y,17,White,-1,153);
            string who=miss?"빗나감":row.Title;
            Text(who,750,y,17,miss?Red:Cyan,-1,245);
            string effect=row.Note;
            if(hover)
            {
                var thrown=row.Mine?journal.LastOrDefault(e=>e.Kind==Moment.Throw && e.Item==row.Item && e.Tick<=row.Tick):null;
                string at=thrown!=null?$"{Seconds(thrown.Tick)} 투척   ·   ":"";
                effect=at+(row.Amount!=0?$"팟 {row.Pot}G → {row.Pot+row.Amount}G":$"당시 팟 {row.Pot}G");
            }
            else if(row.Amount>0)effect+=$"   ·   팟 +{row.Amount}G";
            Text(effect,1308,y,16,hover?Yellow:Soft,1,302);
        }
    }
}

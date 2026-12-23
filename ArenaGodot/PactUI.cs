using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    bool renewing;
    static readonly Rect2 OldSign=new(815,754,372,64), OldBack=new(413,754,381,64);
    Rect2 RenewButton=>HallOk;
    // On the desk: the wax seal on the contract.
    Rect2 SignButton=>DeskLive?Bounds(PropXf(ContractProp),SealOnContract):OldSign;
    Rect2 SealBack=>DeskLive?DeskBackRect:OldBack;

    bool PactModal=>!title && !pauseMenu && (renewing || creditOffer!=null || loanNote || desk!=Desk.None);
    bool FinalPact=>run.FinalContract;

    void ClearPactPanels()
    {
        creditOffer=null;renewing=false;loanNote=false;lifts.Clear();
        desk=Desk.None;deskChoice=-1;
    }
    void OpenRenewal()
    {
        if(!run.CanRenew)return;
        GoToDesk();
        // First the three notes, then the signature.
        if(run.OffersOpen){OpenDesk(Desk.Notes);return;}
        ClearPactPanels();renewing=true;
        messageTime=0;sound.Play("desk");
    }
    // No state is committed while the next pact is on the table. Quitting or
    // cancelling returns to precisely the same paid ledger.
    void SignPact()
    {
        if(!run.Renew())return;
        TickSideRooms(0);
        sound.Play("repay");
        // The lender hands over the new loan at his desk; the next match waits
        // until the player walks to the gate.
        CellarLoan();
    }
    bool PactInput(InputEvent e)
    {
        if(e is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(k.Keycode is Key.F11 or Key.M)return false;
            if(loanNote)
            { if(k.Keycode is Key.Enter or Key.KpEnter or Key.Space or Key.E)LoanAdvance();else if(k.Keycode==Key.Escape)TakeLoan(); }
            else if(k.Keycode is Key.Escape or Key.E or Key.Tab)
            { ClearPactPanels();sound.Play("remove"); }
            else if(desk!=Desk.None)DeskKey(k.Keycode);
            else if(k.Keycode is Key.Enter or Key.KpEnter or Key.Space)
            {
                if(renewing)SignPact();
                else if(creditOffer!=null)CreditAnswer(true);
            }
        }
        if(e is InputEventMouseButton {Pressed:true} b)
        {
            mouse=b.Position;
            if(loanNote){if(b.ButtonIndex==MouseButton.Left)LoanAdvance();}
            else if(b.ButtonIndex==MouseButton.Right){ClearPactPanels();sound.Play("remove");}
            else if(b.ButtonIndex==MouseButton.Left)PactClick();
        }
        return true;
    }
    void PactClick()
    {
        if(desk!=Desk.None){DeskClick();return;}
        if(creditOffer!=null){CreditClick();return;}
        if(loanNote){LoanAdvance();return;}
        if(!renewing)return;
        if(SealBack.HasPoint(mouse)){ClearPactPanels();sound.Play("remove");return;}
        if(DeskLive)
        {
            var hit=PropAt(mouse);
            if(hit is not {} p)return;
            if(p.Kind==PContract && PropLocal(p,mouse) is V seal && SealOnContract.HasPoint(seal))SignPact();
            return;
        }
        if(SignButton.HasPoint(mouse))SignPact();
    }
    string BonusSummary()=>FinalPact?"마지막 빚을 갚으면 석방":"티켓 "+(run.RepayTickets+run.BonusTickets)+"장";
    void DrawLedger()
    {
        // Leave the top half clear for the lender's face and counter.
        var panel=new Rect2(244,470,1112,390);
        Box(panel,new("160f0d"),Brass);
        Text($"제{run.Round+1}계약   /   {run.ContractCount}",281,509,21,Soft,-1);
        Text(run.CanRenew?"완납 증서":"사채업자의 장부",800,508,28,run.CanRenew?Yellow:White);
        Text($"남은 기간  {run.Remaining}일",1318,509,20,Soft,1);
        pen.DrawLine(new(280,543),new(1320,543),Bronze,2);
        int extra=run.DealDebt+run.RushDebt;
        Text("원금 "+run.Principal+"G",303,575,21,Soft,-1);
        Text("외상 +"+run.CreditDebt+"G",540,575,20,run.CreditDebt>0?Red:Soft);
        Text("거래·급전 +"+extra+"G",735,575,20,extra>0?Red:Soft);
        Text($"상환 {run.Prepaid}G"+(run.Waived>0?$" · 감면 {run.Waived}G":""),965,575,20,Cyan,0,221);
        Text("남은 빚 "+run.Due+"G",1301,575,23,run.Due==0?Green:Red,1,252);
        Box(new(282,610,1036,70),Ink,Bronze,false);
        bool early=run.RewardDays>0 && !FinalPact;
        Text(early?$"{run.RewardDays}일 포기 시":"계약 만료 시",309,645,21,Brass,-1,184);
        Text(BonusSummary(),531,645,22,Yellow,-1,484);
        Text(FinalPact?"석방":"",1285,645,21,White,1);
        string line=run.CanRenew
            ? (early?"지금 끝내면 티켓을 더 얹어 주지. 더 벌고 싶으면 철문으로 가게.":"약속한 돈은 다 받았어. 이제 다음 계약서에 서명하게.")
            : (run.Remaining==0?"오늘이 마지막 밤이야. 목숨값은 챙겨 왔겠지.":"갚을 만큼 가져와. 완납하면 남은 경기를 건너뛸 수 있어.");
        Text(line,800,718,21,White,0,1020);
        int pay=Math.Min(run.Gold,run.Due);
        Button(HallOk,run.CanRenew?(early?"조기 종료  ·  재계약":"재계약"):$"{pay}G  상환",Red,22,run.CanRenew||pay>0);
        Button(HallBack,early && run.CanRenew?"경기 계속":"돌아가기",Bronze,20);
        Button(NotesOpen,run.OffersOpen?"재계약 쪽지":run.CanRenew?"쪽지 선택 완료":"쪽지는 재계약 때",run.OffersOpen?Yellow:Bronze,19,run.OffersOpen);
        Button(PawnOpen,"카드 맡기기",Bronze,19,run.Due>0 && run.Cards.Count>0);
    }

    void DrawRenewal()
    {
        pen.DrawRect(new(0,0,1600,900),new Color(.015f,.006f,.005f,.83f));
        Box(new(175,300,1250,552),new("170e0c"),Brass);
        Text($"제{run.Round+2}계약",219,346,24,Brass,-1);
        Text("재계약",800,344,34,Yellow);
        Text($"{run.ContractCount}계약 중",1382,346,21,Soft,1);
        pen.DrawLine(new(215,378),new(1385,378),Bronze,2);
        string[] heads={"받을 밑천","서명 직후 빚","상환 기한"};
        string[] values={run.NextLoan+"G",run.NextDue+"G",run.NextTerm+run.TermUnit};
        for(int i=0;i<3;i++)
        {
            float x=420+i*380;
            Text(heads[i],x,420,19,Soft);
            Text(values[i],x,462,32,i==1?Red:i==0?Yellow:Cyan);
        }
        if(run.Clause>=0)
            Text("특약   "+Run.Deals[run.Clause].Name+"   ·   "+run.DealGain(run.Clause)+"   ·   "+run.DealCost(run.Clause),800,515,19,Red,0,1130);
        else Text("“판이 커졌어. 내 몫도 그만큼 커졌고. 카드와 쪽지로 불린 건 그대로 들고 가.”",800,515,19,White,0,1130);
        Text((run.RewardDays>0?$"{run.RewardDays}일 포기":"정상 만료")+"  ·  "+BonusSummary(),800,559,22,Brass,0,1130);
        Text(NextSiteLabel,800,627,21,Soft);
        Button(SealBack,"돌아가기",Bronze,22);
        Button(SignButton,"계약서에 서명하기",Red,22);
    }
}

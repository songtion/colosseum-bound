using System;
using Godot;
using V=Godot.Vector2;

public partial class Game
{
    sealed record CreditQuote(string Name,int Price,Func<bool,bool> Purchase,bool Gold);
    CreditQuote creditOffer;
    static readonly Rect2 CreditOk=new(811,573,284,62), CreditBack=new(505,573,279,62);

    string CreditStatus=>run.CreditDebt>0?$"외상 사용  ·  빚에 {run.CreditDebt}G 포함":
        run.Due==0?"완납한 계약":run.Remaining==0?"마감일  ·  외상 불가":"돈이 모자라면 한 번 외상 가능";

    // Keep the quote separate from the actual purchase. Esc, right-click and
    // saving during a confirmation never consume the one line of credit.
    void Purchase(string name,int price,Func<bool,bool> purchase,bool gold=false)
    {
        if((gold?run.Gold:run.Tickets)>=price)
        {
            if(purchase(false))
            {
                sound.Play("buy");messageTime=0;
                if(price==0)Say((gold?"단골 대접":"관짝 장사")+"  ·  "+name+" 무료 획득");
            }
            else {Say("구매할 수 없는 상품이다.");sound.Play("remove");}
            return;
        }
        if(!gold){Say("티켓 부족  ·  티켓은 외상으로 살 수 없다");sound.Play("remove");return;}
        if(!run.CanCredit)
        {
            Say((gold?"돈 부족  ·  ":"티켓 부족  ·  ")+CreditStatus);sound.Play("remove");return;
        }
        creditOffer=new(name,price,purchase,gold);
        messageTime=0;sound.Play("desk");
    }
    void CreditAnswer(bool yes)
    {
        var quote=creditOffer;creditOffer=null;
        if(!yes){sound.Play("remove");return;}
        if(quote!=null && quote.Purchase(true))
        {
            sound.Play("buy");
            Say($"외상 서명  ·  빚 +{run.CreditDebt}G   /   남은 빚 {run.Due}G");
        }
        else Say("거래 조건이 바뀌었다. 상품을 다시 골라 줘.");
    }
    void CreditClick()
    {
        if(CreditOk.HasPoint(mouse))CreditAnswer(true);
        else if(CreditBack.HasPoint(mouse))CreditAnswer(false);
    }
    void DrawCredit()
    {
        var q=creditOffer;
        int extra=Run.CreditCost(q.Price,q.Gold);
        pen.DrawRect(new(0,0,1600,900),new Color(.018f,.009f,.006f,.79f));
        Box(new(415,193,770,483),new("1e110f"),Brass);
        Text("외상 증서",800,246,35,Yellow);
        Text($"제{run.Round+1}계약   ·   {run.Deadline}일 차 마감   ·   계약당 한 번",800,293,20,Soft);
        pen.DrawLine(new(460,321),new(1140,321),Bronze,2);
        PaintIcon(DebtIcon,new(464,347,116,116),Bronze);
        Text(q.Name,608,364,25,White,-1,334);
        Text(q.Gold?"정가  "+q.Price+"G":"정가  티켓 "+q.Price+"장",1134,364,21,Soft,1,162);
        Text("상환금",608,420,21,Soft,-1);
        Text($"{run.Due}G  →  {run.Due+extra}G",1134,418,31,Red,1,390);
        pen.DrawLine(new(460,486),new(1140,486),Bronze,2);
        Text(q.Gold?$"잔액 {run.Gold}G 유지    /    외상 {extra}G 추가    ·    정가의 1.5배, 소수점 올림"
            :$"티켓 {run.Tickets}장 유지    /    빚 {extra}G 추가    ·    티켓 1장 {Run.TicketGold}G의 1.5배",800,526,21,White,0,682);
        Button(CreditBack,"그만두기",Bronze,22);
        Button(CreditOk,$"서명하기   +{extra}G",Red,22);
    }
}

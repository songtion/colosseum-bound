using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    // Every contract opens in the cellar: the lender speaks from behind his
    // desk and pushes the money across. An empty purse brings the player back
    // there for an advance at his price. The scene only presents what Run
    // already applied, so it is never saved.
    bool loanNote, loanPaid;
    int loanLine;
    float loanTime, lineTime, paidTime;
    const float TypeRate=34, LineRest=1.5f;
    bool RushNote=>run.Rushed;
    int LoanAmount=>RushNote?run.RushGold:run.Loan;

    string[] LoanLines()
    {
        bool first=run.Round==0;
        return RushNote?new[]{
            "“벌써 빈손인가.”",
            $"“{run.RushGold}G 더 얹어 주지. 장부에는 {run.RushCost}G로 적는다.”",
            $"“{run.Deadline}일 차까지 {run.Due}G다. 잊지 마라.”"}
        :new[]{
            first?"“빈손이군. 밑천은 내가 빌려주지.”":"“또 왔나. 이번엔 더 크게 빌려주지.”",
            $"“{run.Loan}G다. 걸든 쓰든 네 마음이고, 딴 돈도 네 거다.”",
            $"“대신 {run.Deadline}일 차까지 {run.Due}G. 못 가져오면 네 목으로 받는다.”"};
    }
    bool LineDone=>lineTime*TypeRate>=LoanLines()[loanLine].Length;

    // The loan of a renewal is talked through in the cellar right after signing.
    bool loanInCellar;
    Run loanRun;int loanRound=-1;
    void CellarLoan()
    {
        ClearPactPanels();
        loanRun=run;loanRound=run.Round;
        cashFrom=shownCash=cashTarget=run.Gold-run.Loan;
        if(proof!=null && checkMode!="loan"){FinishCellarLoan();return;}
        loanInCellar=loanNote=true;
        loanPaid=false;loanLine=0;loanTime=lineTime=paidTime=0;
        station=Station.Walk;
        UpdatePapers();
        CaptureMouse(false);
        LoanCamera();
        sound.Play("desk");
    }
    void FinishCellarLoan()
    {
        loanInCellar=loanNote=false;loanPaid=true;
        ReturnToWalk();
        feet=new(0,0,-1.75f);yaw=pitch=0;
        PlaceCamera();
        ResetCash();
        Say($"제{run.Round+1}계약  ·  {run.Loan}G를 빌렸다  ·  철문으로 가면 다음 경기가 시작된다");
    }
    void OfferLoan()
    {
        loanNote=(proof==null || checkMode=="loan") && run.Phase==Phase.Betting && run.Bets.Count==0 &&
            (run.Rushed || (run.Due>0 && run.Remaining==Run.Term-1 && !run.Extended && !(loanRun==run && loanRound==run.Round)));
        if(!loanNote)return;
        loanRun=run;loanRound=run.Round;
        loanPaid=false;loanLine=0;loanTime=lineTime=paidTime=0;
        // The arena waits behind the cellar until the money has changed hands.
        arena.Visible=false;
        foreach(var a in actors)a.Show(false);
        if(cellar==null)AddChild(cellar=new Cellar());
        cellar.Visible=true;
        station=Station.Ledger;
        cashFrom=shownCash=cashTarget=run.Gold-LoanAmount;
        LoanCamera();
        if(!title)sound.Play("desk");
    }
    void LoanCamera()
    {
        // Walk up to the desk and stop.
        float t=Math.Clamp(loanTime/1.8f,0,1);
        t=1-(1-t)*(1-t)*(1-t);
        cam.Fov=58;
        cam.Position=new(0,1.51f+.006f*MathF.Sin(now*1.4f),Mathf.Lerp(-.75f,-2.12f,t));
        cam.LookAt(new Vector3(0,1.64f,-4.6f));
    }
    void TickLoan(float dt)
    {
        loanTime+=dt;
        if(loanTime>.7f)lineTime+=dt;
        if(loanPaid)paidTime+=dt;
        // He pays as he names the sum.
        if(loanLine==1 && !loanPaid && lineTime>.45f)PayLoan();
        if(loanLine<2 && lineTime>LoanLines()[loanLine].Length/TypeRate+LineRest)NextLoanLine();
        LoanCamera();
    }
    void PayLoan()
    {
        loanPaid=true;paidTime=0;
        sound.Play("gold");
    }
    void NextLoanLine()
    {
        loanLine++;lineTime=0;
        sound.Play("select");
    }
    // A click or a key finishes the line, then moves on. The last one takes the money.
    void LoanAdvance()
    {
        if(!LineDone){lineTime=1000;if(loanLine>=1 && !loanPaid)PayLoan();return;}
        if(loanLine<2){NextLoanLine();return;}
        TakeLoan();
    }
    void TakeLoan()
    {
        if(loanInCellar){FinishCellarLoan();return;}
        bool rush=RushNote;
        loanNote=false;loanPaid=true;
        LeaveHall();
        arena.Visible=true;
        foreach(var f in match.Fighters) actors[f.Kind].Reset(f);
        BeginEntry();
        RefreshActors(0);
        ResetGaze();
        ResetCash();
        curtain=.28f;
        stakePulse=.46f;
        sound.Play("gate");
        Say(rush?$"급전 {run.RushGold}G를 받았다. 빚이 {run.Due}G로 늘었다.":$"밑천 {run.Loan}G를 받았다. 살아남을 한 명을 지목해.");
    }
    void DrawLoan()
    {
        bool rush=RushNote;
        DrawWallet();
        Box(new(1184,21,387,60),Ink,Bronze);
        Text($"제{run.Round+1}계약    /    {run.Deadline}일 차 마감",1378,51,22,White);

        if(loanPaid)
        {
            // The money lands on the counter, coin by coin.
            int amount=LoanAmount, count=Math.Clamp(amount/8,6,26);
            for(int i=0;i<count;i++)
            {
                float t=Math.Clamp((paidTime-i*.035f)/.26f,0,1);
                if(t<=0)continue;
                int column=i%7, layer=i/7;
                float x=800+(column-3)*27+(layer%2)*13, y=624-layer*11;
                float fall=(1-t)*(1-t)*230, bounce=t>=1?0:MathF.Sin(t*Mathf.Pi)*6;
                Coin(new(x,y-fall-bounce),13);
            }
            float rise=Math.Min(1,paidTime/.5f), fade=Math.Clamp(2.6f-paidTime,0,1);
            if(fade>0)Text("+"+amount+"G",800,560-40*rise,44,new Color(Yellow,fade));
        }

        pen.DrawRect(new(0,668,1600,232),new Color(.012f,.006f,.005f,.72f));
        pen.DrawRect(new(0,666,1600,2),new Color(Bronze,.6f));
        Text("사채업자",330,706,20,Red,-1);
        var lines=LoanLines();
        string line=lines[loanLine];
        int shown=Math.Clamp((int)(lineTime*TypeRate),0,line.Length);
        Text(line[..shown],330,752,30,White,-1,960);
        if(loanLine==2 || loanPaid && loanLine==1)
        {
            string terms=(rush?"받은 급전 ":"빌린 밑천 ")+LoanAmount+"G     ·     "+
                (rush?"남은 경기 "+(run.Remaining+1):"기한 "+Run.Term)+"경기     ·     갚을 돈 "+run.Due+"G";
            Text(terms,330,806,19,Soft,-1,960);
        }
        bool last=loanLine==2 && LineDone;
        if(last)Text((rush?"급전":"밑천")+"을 챙겨 검투장으로   ▶",1270,852,22,Yellow.Lerp(White,.5f+.5f*MathF.Sin(now*5)),1,420);
        else if(LineDone)Text("▶",1270,852,20,new Color(White,.5f+.5f*MathF.Sin(now*6)),1);
        Text("클릭 · 스페이스",330,852,16,new Color("6d5a48"),-1);
    }
}

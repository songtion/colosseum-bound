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
    float loanTime, lineTime, paidTime, cutTime;
    const float TypeRate=34, LineRest=1.5f;
    bool RushNote=>run.Rushed;
    int LoanAmount=>RushNote?run.RushPaid:run.LastLoan;

    string[] LoanLines()
    {
        string opening=run.Round switch
        {
            1=>"“검투사 감옥을 열어 뒀다. 오른쪽 통로 끝이야.”",
            2=>"“자판기 옆 창구가 열렸어. 옆방 놈이 널 찾더군.”",
            3=>"“시체 운반대가 들어왔다. 죽은 놈 물건도 돈이 돼.”",
            4=>"“이제 황금종이 울리면 황제가 경기 규칙을 정한다.”",
            5=>"“등 뒤에 절단기 보이지? 이번엔 손가락도 받지.”",
            6=>"“이제 지하실에 잠긴 문은 없어. 어디서든 돈을 구해 와.”",
            7=>"“마지막 장이다. 이 빚까지 갚으면 장부에서 네 이름을 지워 주지.”",
            _=>"“빈손이군. 밑천은 내가 빌려주지.”"
        };
        return RushNote?new[]{
            "“벌써 빈손인가. 손 올려. 담보는 받아야지.”",
            $"“{LoanAmount}G 얹어 주지. 장부에는 {run.RushCost}G로 적고, 이건 내가 보관한다.”",
            $"“{run.Deadline}일 차까지 {run.Due}G다. 손가락은 {run.Fingers}개 맡아 뒀다.”"}
        :new[]{
            opening,
            $"“{LoanAmount}G다. 걸든 쓰든 네 마음이고, 딴 돈도 네 거다.”",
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
        cashFrom=shownCash=cashTarget=run.Gold-LoanAmount;
        if(proof!=null && checkMode!="loan"){FinishCellarLoan();return;}
        loanInCellar=loanNote=true;
        loanPaid=false;loanLine=0;loanTime=lineTime=paidTime=cutTime=0;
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
        string site=run.Round>0 && run.Round<=SiteNames.Length?$"  ·  {SiteNames[run.Round-1]} 개방":"";
        Say($"제{run.Round+1}계약  ·  밑천 {LoanAmount}G 수령{site}");
    }
    void OfferLoan()
    {
        loanNote=(proof==null || checkMode is "loan" or "cut") && run.Phase==Phase.Betting && run.Bets.Count==0 &&
              (run.Rushed || (run.Bout==1 && run.Due>0 && run.Remaining==Run.Term-1 && !run.Extended && !(loanRun==run && loanRound==run.Round)));
        if(!loanNote)return;
        loanRun=run;loanRound=run.Round;
        loanPaid=false;loanLine=0;loanTime=lineTime=paidTime=cutTime=0;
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
        bool rush=RushNote;
        if(rush)
        {
            // The hand goes on the desk at his word; the cleaver waits for the second line.
            float was=cutTime;
            if(loanTime>.9f)cutTime+=dt;
            if(loanLine==0)cutTime=Math.Min(cutTime,1f);
            bool Cross(float time)=>was<time && cutTime>=time;
            if(Cross(.35f))sound.Play("desk",.6f);
            if(Cross(1.36f))sound.Play("metal",.6f);
            if(Cross(1.97f))sound.Play("edge",.7f);
            if(Cross(Cellar.CutHit)){sound.Play("rend",.75f);sound.Play("kill",.5f);sound.Play("remove",.6f);}
        }
        // He pays as he names the sum, or once the finger is his.
        if(loanLine==1 && !loanPaid && (rush?cutTime>=Cellar.CutPay:lineTime>.45f))PayLoan();
        if(loanLine<2 && lineTime>LoanLines()[loanLine].Length/TypeRate+LineRest && (!rush || loanLine==0 || cutTime>=Cellar.CutDone))NextLoanLine();
        LoanCamera();
        if(rush)cellar.FingerCut(cam,cutTime,run.Fingers);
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
        if(!LineDone){lineTime=1000;if(loanLine>=1 && !loanPaid && !RushNote)PayLoan();return;}
        // A second press cuts the scene short, never the finger.
        if(RushNote && loanLine==1 && cutTime<Cellar.CutDone)
        {
            if(cutTime<Cellar.CutHit){sound.Play("rend",.75f);sound.Play("remove",.6f);}
            cutTime=Cellar.CutDone;
            if(!loanPaid)PayLoan();
            return;
        }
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
        Say(rush?$"급전 {run.RushPaid}G를 받았다. 빚이 {run.Due}G로 늘었다.":$"밑천 {LoanAmount}G를 받았다. 살아남을 한 명을 지목해.");
    }
    // The cut itself is the cellar's 3D scene; the page only adds the flash.
    void DrawFingerCut()
    {
        float hit=cutTime-Cellar.CutHit;
        if(hit<0)return;
        pen.DrawRect(new Rect2(0,0,1600,900),new Color(.7f,0,0,.4f*MathF.Exp(-hit*4)));
        if(cutTime<Cellar.CutDone)Text($"잘린 손가락 {run.Fingers}",800,120,22,new Color("ff9a86"));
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

        if(rush)DrawFingerCut();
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
                (rush?"남은 기한 "+(run.Remaining+1):"기한 "+(Run.Term+(run.Extended?1:0)))+run.TermUnit+"     ·     갚을 돈 "+run.Due+"G";
            Text(terms,330,806,19,Soft,-1,960);
        }
        bool last=loanLine==2 && LineDone;
        if(last)Text((rush?"급전":"밑천")+"을 챙겨 검투장으로   ▶",1270,852,22,Yellow.Lerp(White,.5f+.5f*MathF.Sin(now*5)),1,420);
        else if(LineDone)Text("▶",1270,852,20,new Color(White,.5f+.5f*MathF.Sin(now*6)),1);
        Text("클릭 · 스페이스",330,852,16,new Color("6d5a48"),-1);
    }
}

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
    int LoanAmount=>RushNote?run.RushPaid:run.Loan;

    string[] LoanLines()
    {
        bool first=run.Round==0;
        return RushNote?new[]{
            "“벌써 빈손인가. 손 올려. 담보는 받아야지.”",
            $"“{LoanAmount}G 얹어 주지. 장부에는 {run.RushCost}G로 적고, 이건 내가 보관한다.”",
            $"“{run.Deadline}일 차까지 {run.Due}G다. 손가락은 {run.Fingers}개 맡아 뒀다.”"}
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
        if(loanPaid)
        {
            paidTime+=dt;
            if(RushNote && paidTime>=CutAt && paidTime-dt<CutAt){sound.Play("metal",.45f);sound.Play("remove",.6f);}
        }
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
        Say(rush?$"급전 {run.RushPaid}G를 받았다. 빚이 {run.Due}G로 늘었다.":$"밑천 {run.Loan}G를 받았다. 살아남을 한 명을 지목해.");
    }
    // An advance costs a finger: the hand on the counter, the cleaver, the flash.
    const float CutAt=.32f;
    void DrawFingerCut()
    {
        int cut=Math.Min(5,run.Fingers)-1;
        if(cut<0)return;
        float t=loanPaid?paidTime:-1;
        var skin=new Color("b47554"); var shade=new Color("865039"); var blood=new Color("7a0f0c");
        V palm=new(520,590);
        // Pinky, ring, middle, index from the left; the thumb on the right.
        V[] root={palm+new V(-46,-38),palm+new V(-18,-46),palm+new V(12,-48),palm+new V(40,-42),palm+new V(62,4)};
        V[] dir={new(-.12f,-1),new(-.04f,-1),new(0,-1),new(.08f,-1),new(.85f,-.53f)};
        float[] len={44,58,64,58,46}, wid={16,19,20,19,22};
        pen.DrawRect(new Rect2(palm.X-64,palm.Y-48,128,92),shade);
        pen.DrawRect(new Rect2(palm.X-60,palm.Y-46,120,86),skin);
        pen.DrawRect(new Rect2(palm.X-58,palm.Y+40,116,40),new Color("4a3a30"));
        for(int i=0;i<5;i++)
        {
            bool gone=i<cut || i==cut && t>=CutAt;
            V a=root[i], d=dir[i].Normalized(), n=new V(-d.Y,d.X)*wid[i]*.5f;
            float l=gone?10:len[i];
            pen.DrawColoredPolygon(new[]{a+n,a-n,a-n+d*l,a+n+d*l},skin);
            pen.DrawPolyline(new[]{a+n,a+n+d*l,a-n+d*l,a-n},shade,2);
            if(gone)pen.DrawCircle(a+d*l,wid[i]*.42f,i==cut?blood:new Color("5a2a22"));
            else pen.DrawRect(new Rect2(a+d*(l-10)-new V(5,3),new V(10,7)),new Color("c49f7f"));
        }
        // The severed finger skids across the counter.
        if(t>=CutAt)
        {
            float s=Math.Min(1,(t-CutAt)/.5f);
            V d=dir[cut].Normalized(), n=new V(-d.Y,d.X)*wid[cut]*.5f;
            V a=root[cut]+d*10+new V(150*s,30*s*(1-s)*-2+40*s);
            float ang=s*2.4f;
            V R(V v)=>new(v.X*MathF.Cos(ang)-v.Y*MathF.Sin(ang),v.X*MathF.Sin(ang)+v.Y*MathF.Cos(ang));
            float l=len[cut]-10;
            pen.DrawColoredPolygon(new[]{a+R(n),a+R(-n),a+R(-n+d*l),a+R(n+d*l)},skin);
            pen.DrawCircle(a,wid[cut]*.42f,blood);
            for(int k=0;k<7;k++)
            {
                float fly=Math.Min(1,(t-CutAt)/.35f);
                V drop=root[cut]+d*12+new V((k-3)*14*fly,-40*fly*(1-fly)*4+fly*28+k%3*6);
                pen.DrawCircle(drop,3+k%3,blood);
            }
        }
        // The cleaver falls, rests in the wood, then lifts away.
        if(t>=0)
        {
            float drop=t<CutAt?t/CutAt:1;
            drop*=drop;
            float lift=t>1.1f?Math.Min(1,(t-1.1f)/.4f):0;
            V tip=root[cut]+dir[cut].Normalized()*14;
            float y=Mathf.Lerp(-260,tip.Y,drop)-lift*320;
            var blade=new Rect2(tip.X-70,y-120,140,120);
            pen.DrawRect(blade,new Color("8f969c"));
            pen.DrawRect(new Rect2(blade.Position.X,blade.End.Y-10,140,10),new Color("d8dde0"));
            pen.DrawRect(new Rect2(blade.Position.X+20,blade.Position.Y-70,26,74),new Color("3a2418"));
            pen.DrawCircle(new V(blade.Position.X+100,blade.Position.Y+28),9,new Color("2a2a2a"));
            if(t>=CutAt)pen.DrawRect(new Rect2(blade.Position.X,blade.End.Y-26,140,16),new Color(blood,.8f));
        }
        if(t>=CutAt)
        {
            float flash=Math.Max(0,1-(t-CutAt)/.55f);
            pen.DrawRect(new Rect2(0,0,1600,900),new Color(.7f,0,0,.38f*flash));
        }
        Text($"잘린 손가락 {run.Fingers}",520,470,18,new Color("ff9a86"),0,240);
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
                (rush?"남은 경기 "+(run.Remaining+1):"기한 "+Run.Term)+"경기     ·     갚을 돈 "+run.Due+"G";
            Text(terms,330,806,19,Soft,-1,960);
        }
        bool last=loanLine==2 && LineDone;
        if(last)Text((rush?"급전":"밑천")+"을 챙겨 검투장으로   ▶",1270,852,22,Yellow.Lerp(White,.5f+.5f*MathF.Sin(now*5)),1,420);
        else if(LineDone)Text("▶",1270,852,20,new Color(White,.5f+.5f*MathF.Sin(now*6)),1);
        Text("클릭 · 스페이스",330,852,16,new Color("6d5a48"),-1);
    }
}

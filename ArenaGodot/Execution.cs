using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    static readonly Rect2 DeathMenu=new(648,670,304,63);
    static readonly Rect2 RetrySame=new(655,528,237,58),RetryChange=new(904,528,237,58);
    // New co-op fights start through the shared lobby. A choice made there
    // only travels to the next co-op game in this session, never a solo save.
    Run.RetryChoice coopRetry;
    void UseCoopRetry()
    {
        run.BeginRetry(coopRetry);
        coopRetry=null;
    }
    bool RetryClick()
    {
        if(Executing || !run.CanRetryStarter)return false;
        bool change=RetryChange.HasPoint(mouse);
        if(!change && !RetrySame.HasPoint(mouse))return false;
        var choice=run.ClaimRetry(change);
        if(coopRun)
        {
            coopRetry=choice;
            Primary();
            Say("다음 협동 계약의 첫 상점에 적용됩니다.");
        }
        else BeginNew(choice);
        return true;
    }
    void DrawRetry()
    {
        var pick=run.FirstPurchase;
        var card=Run.Traits[pick.Card];
        Box(new(405,402,790,238),Dark,Bronze);
        DrawEtching(pick.Card,new(438,423,147,147),Brass);
        Text(card.Name,512,598,23,Yellow,0,166);
        Text(coopRun?"다음 협동 계약에 예약 · 게임 종료 시 소멸":"새 계약으로 재도전",898,439,24,White,0,520);
        Text("첫 상점 · 시작 두 칸만 적용 · 구매는 티켓 2장",898,476,19,Brass,0,522);
        Text($"{pick.Slot+1}번 칸에 같은 카드 또는 다른 계열을 진열합니다.",898,505,17,Soft,0,538);
        Button(RetrySame,"다시 보기",Bronze,23);
        Button(RetryChange,"바꾸기",Red.Darkened(.21f),23);
        Text("세 번째 칸은 자유 추첨 · 이번에 선택하면 다음 예약은 불가",898,611,16,Soft,0,530);
    }
    float deathClock=5;
    bool Executing=>!title && run?.Phase==Phase.Lost && deathClock<4.1f;
    void BeginExecution()
    {
        deathClock=0;leaving=paused=help=false;
        curtain=.21f;messageTime=0;
        CaptureMouse(false);
        sound.Play("gate",.77f);
        cellar.Execution(cam,0);
    }
    void SkipExecution()
    {
        deathClock=4.5f;cellar.Execution(cam,3.5f);
    }
    void TickExecution(float dt)
    {
        if(deathClock>=4.8f)return;
        float was=deathClock;
        deathClock+=dt;
        bool Cross(float time)=>was<time && deathClock>=time;
        if(Cross(.45f))sound.Play("keys",.72f);
        if(Cross(1.30f))sound.Play("metal",.67f);
        if(Cross(2.18f))sound.Play("edge",.71f);
        if(Cross(2.42f)){sound.Play("kill",.62f);sound.Play("rend",.71f);}
        if(Cross(2.8f))sound.Play("lose",.83f);
        cellar.Execution(cam,Math.Min(3.5f,deathClock));
    }

    void DrawExecution()
    {
        float t=deathClock;
        var black=new Color("070505");
        var screen=new Rect2(0,0,1600,900);
        pen.DrawRect(new(0,0,1600,56),black);
        pen.DrawRect(new(0,844,1600,56),black);
        if(t<2.42f)
        {
            if(t>.24f && t<2.12f)Text("모자란 값은 목숨으로 받지.",800,773,29,White);
            Text("Space  건너뛰기",1461,870,17,Soft);
            return;
        }
        float hit=t-2.42f;
        pen.DrawRect(screen,new Color(.66f,.014f,.012f,.56f*MathF.Exp(-hit*4)));
        float close=Mathf.SmoothStep(.33f,1.33f,hit)*450;
        pen.DrawRect(new(0,0,1600,close),black);
        pen.DrawRect(new(0,900-close,1600,close),black);
        pen.DrawRect(screen,new Color(black,Mathf.SmoothStep(.46f,1.42f,hit)));
        float fade=Mathf.SmoothStep(3.51f,4.1f,t);
        if(fade>0)
        {
            int dy=run.CanRetryStarter?-193:0;
            pen.DrawLine(new(505,325+dy),new(1095,325+dy),new Color(Bronze,fade),2);
            Text("사   망",800,405+dy,82,new Color(Red,fade));
            pen.DrawLine(new(505,478+dy),new(1095,478+dy),new Color(Bronze,fade),2);
            Text($"{run.CalendarDay}일 차    ·    미납 {run.Due}G    ·    잔액 {run.Gold}G",800,538+dy,24,new Color(Soft,fade));
        }
        if(Executing)return;
        if(run.CanRetryStarter)DrawRetry();
        Button(DeathMenu,run.CanRetryStarter?"시작 메뉴 · 무작위":"시작 메뉴",run.CanRetryStarter?Bronze:Red,24);
    }
}

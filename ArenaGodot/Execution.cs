using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    static readonly Rect2 DeathMenu=new(648,670,304,63);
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
            pen.DrawLine(new(505,325),new(1095,325),new Color(Bronze,fade),2);
            Text("사   망",800,405,82,new Color(Red,fade));
            pen.DrawLine(new(505,478),new(1095,478),new Color(Bronze,fade),2);
            Text($"{match.Day}일 차    ·    미납 {run.Due}G    ·    잔액 {run.Gold}G",800,538,24,new Color(Soft,fade));
        }
        if(!Executing)Button(DeathMenu,"시작 메뉴",Red,24);
    }
}

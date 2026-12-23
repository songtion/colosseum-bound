using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    bool title, pauseMenu;
    enum Prompt { None, Overwrite, Erase }
    Prompt prompt;
    int focus;
    static readonly Rect2 MenuButton=new(1479,12,109,53);
    static readonly Rect2 ConfirmButton=new(802,503,241,62), CancelButton=new(557,503,226,62);
    static Rect2 TitleRow(int i)=>new(146,384+i*89,490,72);
    static Rect2 PauseRow(int i)=>new(579,329+i*88,442,66);
    static string PhaseLabel(Phase p)=>p switch
    {
        Phase.Betting=>"베팅",Phase.Fight=>"경기 중",Phase.Result=>"정산",Phase.Shop=>"지하실",_=>"종료"
    };
    void ShowTitle()
    {
        CloseViewerRoom();
        title=true;help=pauseMenu=paused=leaving=false;
        ClearThrows();prompt=Prompt.None;
        CaptureMouse(false);
        arena.Visible=false;
        foreach(var a in actors)a.Show(false);
        if(cellar!=null){ClearPapers();cellar.QueueFree();}
        AddChild(cellar=new Cellar());
        cam.Fov=61;TitleCamera();
        run=null;
        ReadSeriesRecord();ReadVault();
        ReadProgress();
        focus=0;
        messageTime=0;curtain=.28f;
    }
    void TitleCamera()
    {
        cam.Position=new(.31f+.065f*MathF.Sin(now*.32f),1.58f+.018f*MathF.Sin(now*.79f),-1.52f);
        cam.LookAt(new Vector3(-1.37f,1.72f,-4.53f));
    }
    void EnterPause()
    {
        if(title || leaving)return;
        if(!Active){if(FinishRecord())ShowTitle();return;}
        CancelAim();pauseMenu=true;focus=0;help=false;
        CaptureMouse(false);SaveNow();
    }
    void Unpause()
    {
        pauseMenu=false;help=false;
        if(phase==Phase.Shop && station==Station.Walk)CaptureMouse(!IsCheck);
    }
    void BeginNew(Run.RetryChoice retry=null)
    {
        title=pauseMenu=false;
        restored=null;saved=null;saveBroken=false;lastJson=null;
        speed=1;
        Reset();
        run.BeginRetry(retry);
        SaveNow();
        sound.Play("start");
    }
    void StartWithVault()
    {
        if(seriesTrial && bestSeries>=5)OpenVault(Math.Min(2,bestSeries-5),true);
        else BeginNew();
    }
    void MenuAction(int line)
    {
        if(!title)
        {
            if(line==0)Unpause();
            if(line==1 && SaveNow())ShowTitle();
            if(line==2 && SaveNow())GetTree().Quit();
            return;
        }
        if(prompt!=Prompt.None)
        {
            var selected=prompt;
            prompt=Prompt.None;focus=0;
            if(line==0)return;
            if(selected==Prompt.Overwrite)StartWithVault();
            else if(Forget()){sound.Play("metal");Say("진행 기록을 초기화했습니다.");}
            return;
        }
        if(line==3){GetTree().Quit();return;}
        if(line==2)
        {
            if(HasRecord){prompt=Prompt.Erase;focus=0;sound.Play("keys");}
            return;
        }
        if(line==(saved!=null ? 0:1))
        {
            if(saved!=null)LoadContract();
            return;
        }
        if(HasRecord){prompt=Prompt.Overwrite;focus=0;sound.Play("keys");}
        else StartWithVault();
    }
    bool RowAllowed(int i)=>!title || prompt!=Prompt.None ||
        (i!=1 || saved!=null) && (i!=2 || HasRecord);
    int Rows=>prompt!=Prompt.None?2:title?4:3;
    Rect2 MenuRow(int i)=>prompt!=Prompt.None?(i==0?CancelButton:ConfirmButton):title?TitleRow(i):PauseRow(i);
    void MenuBack()
    {
        if(help){help=false;return;}
        if(prompt!=Prompt.None){prompt=Prompt.None;focus=0;return;}
        if(pauseMenu)Unpause();
    }
    void MenuClick()
    {
        if(help){help=false;return;}
        if(title && seriesTrial && prompt==Prompt.None && TitleVault.HasPoint(mouse)){OpenVault();return;}
        for(int i=0;i<Rows;i++)
            if(MenuRow(i).HasPoint(mouse) && RowAllowed(i)){MenuAction(i);return;}
    }
    bool HandleNavigation(InputEvent ev)
    {
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(title && seriesTrial && !help && prompt==Prompt.None && k.Keycode==Key.V){OpenVault();return true;}
            switch(k.Keycode)
            {
                case Key.F11:
                    GetWindow().Mode=GetWindow().Mode==Window.ModeEnum.Fullscreen?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen;
                    return true;
                case Key.M: sound.Muted=!sound.Muted;return true;
                case Key.F1 when prompt==Prompt.None: if(aim>=0)CancelAim();help=!help;return true;
                case Key.Escape:
                    if(title || pauseMenu || help)MenuBack();
                    else if(aim>=0)CancelAim();
                    else if(pinnedFighter!=null)CloseInspection();
                    else if(phase==Phase.Shop && station!=Station.Walk)return false;
                    else EnterPause();
                    return true;
            }
            if(title || pauseMenu)
            {
                if(help){help=false;return true;}
                switch(k.Keycode)
                {
                    case Key.Up: case Key.Left: case Key.Down: case Key.Right: case Key.Tab:
                        int d=k.Keycode is Key.Up or Key.Left ? -1:1;
                        do focus=(focus+d+Rows)%Rows;while(!RowAllowed(focus));
                        sound.Play("select");break;
                    case Key.Enter: case Key.KpEnter: case Key.Space:
                        MenuAction(focus);break;
                }
            }
        }
        if(!title && !pauseMenu)return false;
        if(ev is InputEventMouseMotion mm)
        {
            mouse=mm.Position;
            for(int i=0;i<Rows;i++)if(MenuRow(i).HasPoint(mouse) && RowAllowed(i))focus=i;
        }
        if(ev is InputEventMouseButton {Pressed:true} mb)
        {
            mouse=mb.Position;
            if(mb.ButtonIndex==MouseButton.Left) MenuClick();
            if(mb.ButtonIndex==MouseButton.Right)MenuBack();
        }
        return true;
    }
    void DrawMenu()
    {
        if(title)
        {
            // Darken the contract side without flattening the moving 3D backdrop.
            pen.DrawPolygon(new V[]{new(0,0),new(1060,0),new(1060,900),new(0,900)},
                new Color[]{new(.013f,.012f,.01f,.997f),new(.01f,.005f,0,0),new(.01f,.005f,0,0),new(.013f,.012f,.01f,.997f)});
            pen.DrawRect(new(0,0,1600,35),Ink);pen.DrawRect(new(0,865,1600,35),Ink);
            // The menu hangs from the ceiling on two chains, with the name nailed on above it.
            var frame=new Rect2(104,352,574,404);
            UiSkin.Hang(pen,frame,35);UiSkin.Panel(pen,frame,Ink,Bronze,true);UiSkin.Stakes(pen,196,586,359);
            foreach(var (drop,tint) in new[]{(5,new Color("1c0f06")),(2,new Color("7a4a12")),(-1,new Color("fff0a8")),(0,new Color("eeb42c"))})Text("콜로세움",139,227+drop,92,tint,-1);
            pen.DrawSetTransform(new(640,228),-.072f);
            Box(new(-112,-57,224,114),new Color("460b09"),new Color("b0291c"));
            Text("바운드",0,-3,67,new("fc4b2f"));
            pen.DrawSetTransform(V.Zero);
            Text(seriesTrial?"하루 2경기  ·  첫 계약 기본 판돈 20G":"살아남을 한 명에게 골드를 걸어라.",149,301,21,White,-1);
            for(int i=0;i<4;i++)
            {
                bool resume=i==(saved!=null?0:1);
                string label=i==2?(seriesTrial?"현재 계약 삭제":"기록 초기화"):i==3?"게임 종료":resume?"이어하기":"새 계약";
                var r=TitleRow(i);
                float y=r.GetCenter().Y;
                bool active=focus==i && prompt==Prompt.None && !help;
                UiSkin.Menu=true;UiSkin.Key(pen,r,Bronze,RowAllowed(i),active,active && Input.IsMouseButtonPressed(MouseButton.Left));
                if(active)UiSkin.Arrow(pen,new(r.Position.X+16,y));
                var tint=!RowAllowed(i)?new Color("8d8a86"):active?White:Yellow;
                Text(label,201,y,27,tint,-1);
                if(seriesTrial && i<2 && !resume)
                    Text($"목표  {SeriesGoal}차 상환",612,y,19,Yellow,1,250);
                if(resume)
                {
                    string status=saved==null?(saveBroken?"기록 오류":"기록 없음"):
                        $"{(saved.Contract.Calendar>0?saved.Contract.Calendar:saved.Contract.Battle.Day)}일 차 · {PhaseLabel(saved.Contract.Phase)} · {saved.Contract.Gold}G";
                    if(restored?.Series==true)status=$"{restored.Round+1}/{restored.ContractCount}차 · {restored.CalendarDay}일 차 · {PhaseLabel(restored.Phase)}";
                    Text(status,612,y,17,RowAllowed(i)?White:tint,1,265);
                }
            }
            if(seriesTrial)
                Text(bestSeries==Run.SeriesDebts.Length?"8차 완주  ·  최고 목표 달성":
                    bestSeries>0?$"최고 기록  {bestSeries}차 완주  ·  8차까지 도전 가능":"완주할 때마다 다음 목표가 8차까지 늘어나.",1218,682,18,Brass,0,490);
            if(seriesTrial)Button(TitleVault,"압류품 금고     "+Math.Max(0,bestSeries-4)+" / 4       [V]",Bronze,24);
            Text("↑ ↓  선택      Enter  확인      F1  조작법",148,800,18,Soft,-1);
        }
        else
        {
            pen.DrawRect(new(0,0,1600,900),new Color(.016f,.008f,.006f,.75f));
            var sheet=new Rect2(512,180,576,494);
            UiSkin.Hang(pen,sheet);Box(sheet,Ink,Bronze);UiSkin.Stakes(pen,656,944,187);
            Text("일시 정지",800,242,36,Yellow);
            Text($"{run.CalendarDay}일 차    ·    {PhaseLabel(phase)}    ·    {run.Gold}G",800,294,19,Brass);
            for(int i=0;i<3;i++)Button(PauseRow(i),i==0?"계속하기":i==1?"저장 후 시작 메뉴":"저장 후 종료",i==focus?Red:Bronze,23);
            Text("Esc   돌아가기",800,616,18,Soft);
        }
        if(prompt!=Prompt.None)
        {
            pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.76f));
            var sheet=new Rect2(451,296,698,314);
            UiSkin.Hang(pen,sheet);Box(sheet,Ink,Bronze);
            bool replace=prompt==Prompt.Overwrite;
            Text(replace?"새 계약을 시작할까?":"진행 기록을 초기화할까?",800,356,30,White);
            Text(replace?"기존 진행 기록을 새 계약으로 덮어씁니다.":"저장된 계약과 구매 기록을 모두 지웁니다.",800,420,22,Soft);
            Text(seriesTrial?"완주 기록과 해금한 목표는 유지됩니다.":"이 작업은 되돌릴 수 없습니다.",800,456,18,seriesTrial?Yellow:Red);
            Button(CancelButton,"취소",focus==0?Brass:Bronze);
            Button(ConfirmButton,replace?"새 계약 시작":"기록 초기화",focus==1?Red:Red.Darkened(.31f));
        }
    }
}

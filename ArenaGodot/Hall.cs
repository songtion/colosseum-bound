using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    Cellar cellar;
    enum Station { Walk, Ledger, Machine, Exit, Jail, Neighbor, Cart, Imperial, Cutter }
    Station station;
    Vector3 feet;
    float yaw, pitch, pace, footTime, gateTime;
    static readonly Rect2 ExitOk=new(521,763,366,64), ExitBack=new(906,763,196,64);
    // At the desk the ledger itself is the button, and stepping back is a small tab.
    Rect2 HallOk=>DeskLive?PropRect(PLedger):ExitOk;
    Rect2 HallBack=>DeskLive?DeskBackRect:ExitBack;
    bool leaving;
    static void CaptureMouse(bool capture)
    {
        if(capture && OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--coop-bot=")))return;
        Input.MouseMode=capture?Input.MouseModeEnum.Captured:Input.MouseModeEnum.Visible;
    }
    void EnterHall()
    {
        if(cellar==null)AddChild(cellar=new Cellar());
        cellar.Visible=true;
        BuildSideRooms();
        if(run.Series)RefreshVault();
        feet=new(0,0,3.45f);
        yaw=pitch=pace=footTime=gateTime=0;
        leaving=false;
        ReturnToWalk();
        PlaceCamera();
    }
    void LeaveHall()
    {
        CaptureMouse(false);
        if(cellar!=null)
        {
            // The gate tween and its shader belong to one visit.
            cellar.Visible=false;
            ClearPapers();
            cellar.QueueFree();
            cellar=null;
        }
        ultTime=0;
    }
    void ReturnToWalk()
    {
        ClearPactPanels();
        ResetSidePanel();
        station=Station.Walk;
        goodAim=goodCard=swapFrom=-1;
        run.Cancel();
        help=false;
        CaptureMouse(!IsCheck);
    }
    void PlaceCamera()
    {
        cam.Fov=75;
        cam.Position=feet+new Vector3(0,1.64f+.022f*MathF.Sin(pace)+.009f*MathF.Sin(now*1.5f),0);
        cam.Rotation=new Vector3(pitch,yaw,0);
    }
    Station Nearest()
    {
        if(feet.X>5.2f)return CellInReach()>=0?Station.Jail:Station.Walk;
        if(feet.Z<-1.30f && Math.Abs(feet.X)<2.16f)return Station.Ledger;
        if(feet.X< -2.55f && Math.Abs(feet.Z+.8f)<1.95f)return Station.Machine;
        if(feet.X>3.18f && Math.Abs(feet.Z+.8f)<2.08f)return Station.Exit;
        return NearbySide();
    }
    void EnterStation()
    {
        if(leaving)return;
        if(VaultNear){OpenVault(bestSeries>=6?1:0);return;}
        var dest=Nearest();
        if(dest==Station.Jail){MeetPrisoner();return;}
        if(dest>=Station.Jail){LookSide((int)dest-(int)Station.Jail);return;}
        if(dest==Station.Walk){Say("대상 가까이 다가가서 바라보자.");return;}
        CaptureMouse(false);
        messageTime=0;station=dest;
        if(dest==Station.Ledger)
        {
            sound.Play("desk");lifts.Clear();DeskCamera();
        }
        else if(dest==Station.Machine)
        {
            sound.Play("keys");VendorCamera();ResetVendor();
        }
        else
        {
            sound.Play("metal");cam.Position=new(3.26f,1.63f,-.8f);cam.Fov=72;cam.LookAt(new Vector3(6,1.64f,-.8f));
        }
    }
    void HallConfirm()
    {
        if(leaving || help)return;
        if(station==Station.Ledger)
        {
            if(run.CanRenew){OpenRenewal();return;}
            int sum=Math.Min(run.Gold,run.Due);
            if(run.Repay())
            {
                sound.Play(phase==Phase.Won?"win":"repay");
                if(phase==Phase.Shop)Say(sum+"G 상환 완료");
            }
            else Say(run.Due==0?"이미 전액을 갚았다.":"남은 돈이 없다.");
        }
        else if(station==Station.Exit)
        {
            if(run.CanRenew && run.Remaining==0){OpenRenewal();return;}
            if(run.DeadlinePassed){ Primary();return; }
            leaving=true;cellar.OpenGate();sound.Play("gate");
        }
        else ReturnToWalk();
    }
    bool HallInput(InputEvent ev)
    {
        if(leaving)return true;
        if(help)
        {
            if(ev is InputEventMouseButton {Pressed:true} || ev is InputEventKey {Pressed:true,Echo:false})help=false;
            return true;
        }
        if(SideInput(ev))return true;
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(k.Keycode==Key.F1) {help=true;return true;}
            if(k.Keycode==Key.Escape || k.Keycode==Key.Tab)
            {
                if(station==Station.Walk)EnterPause();
                else if(CancelGood()){}
                else if(run.Selection>=0)run.Cancel();else ReturnToWalk();
                return true;
            }
            if(k.Keycode is Key.E or Key.Enter or Key.Space)
            {
                if(station==Station.Walk) EnterStation();else if(k.Keycode==Key.E) ReturnToWalk();else HallConfirm();
                return true;
            }
        }
        if(station==Station.Walk && ev is InputEventMouseMotion m)
        {
            yaw-=m.ScreenRelative.X*.00225f;
            pitch=Math.Clamp(pitch-m.ScreenRelative.Y*.00225f,-1.18f,1.18f);
            return true;
        }
        if(ev is InputEventMouseButton mb && mb.Pressed)
        {
            if(station==Station.Walk)
            {
                if(mb.ButtonIndex==MouseButton.Left)EnterStation();
                return true;
            }
            if(mb.ButtonIndex==MouseButton.Right)
            {
                mouse=mb.Position;
                if(CancelGood() || PocketDrop()){}
                else if(run.Selection>=0)run.Cancel();else ReturnToWalk();
                return true;
            }
        }
        return false;
    }
    void HallClick()
    {
        if(station==Station.Exit && run.CanVeto && SealGate.HasPoint(mouse))
        {
            if(CoopLive)
            {
                if(Coop.I.VetoEdict(match.Day)){run.UseSharedSeal();SaveNow();sound.Play("metal");}
                else Say("이번에는 모두에게 적용 가능한 다른 명령이 없습니다.");
            }
            else if(run.Veto()){sound.Play("metal");Say("명령 교체  ·  "+Run.RoyalTitle(run.PendingRoyal));}
            return;
        }
        if(station>=Station.Jail){SideClick();return;}
        if(station==Station.Machine)
        {
            if(DoneShop.HasPoint(mouse)) ReturnToWalk();
            else ShopClick();
        }
        else if(station==Station.Ledger && LedgerExtrasClick()){}
        else if(station==Station.Ledger && run.CanRenew && RenewButton.HasPoint(mouse)) OpenRenewal();
        else if(HallBack.HasPoint(mouse))ReturnToWalk();
        else if(HallOk.HasPoint(mouse))HallConfirm();
    }
    void MoveFeet(V d,float dt)
    {
        var delta=new Vector3(d.X,0,d.Y).LimitLength(1)*dt*4.65f;
        var n=feet+delta;
        ConstrainHall(ref n);
        void Block(float x1,float x2,float z1,float z2)
        {
            if(n.X<=x1 || n.X>=x2 || n.Z<=z1 || n.Z>=z2)return;
            if(feet.X<=x1 || feet.X>=x2)n.X=feet.X<=x1?x1:x2;
            else n.Z=feet.Z<=z1?z1:z2;
        }
        Block(-2.22f,2.22f,-6,-2.81f);
        Block(-6,-4.05f,-2.36f,.77f);
        Block(8.21f,14.56f,-1f,1.42f);
        Block(9.8f,13.02f,5.13f,7.51f);
        Block(13.55f,16.1f,1.81f,4.69f);
        Block(-5.14f,-2.86f,-6,-4.25f);
        Block(-6,-3.89f,1.68f,4.52f);
        Block(3.67f,6,-4.97f,-2.83f);
        Block(.54f,2.66f,4.43f,6);
        if(run.Series)Block(-3.56f,.4f,4.19f,6);
        if(n.DistanceSquaredTo(feet)>.000001f)
        {
            pace+=dt*14;footTime-=dt;
            if(footTime<=0){sound.Play("footsteps",.9f+random.NextSingle()*.17f);footTime=.38f;}
        }
        feet=n;
    }
    void WalkHall(float dt)
    {
        TickSideRooms(dt);
        TickSidePanel(dt);
        if(station==Station.Machine)WatchVendor(dt);
        WatchDesk(dt);
        if(leaving)
        {
            gateTime+=dt;cam.Position=new(3.26f+3.4f*gateTime*gateTime,1.63f,-.8f);
            if(gateTime>=.88f){leaving=false;Primary();}
            return;
        }
        if(station!=Station.Walk)return;
        int KeyAxis(Key k,Key a)=>Input.IsPhysicalKeyPressed(k)||Input.IsKeyPressed(a)?1:0;
        var d=new V(KeyAxis(Key.D,Key.Right)-KeyAxis(Key.A,Key.Left),KeyAxis(Key.S,Key.Down)-KeyAxis(Key.W,Key.Up));
        if(!IsCheck) MoveFeet(d.Rotated(-yaw),dt);
        PlaceCamera();
    }
    void DrawHall()
    {
        if(station>=Station.Jail){DrawSidePanel();return;}
        if(leaving){pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,Math.Clamp((gateTime-.38f)*2,0,1)));return;}
        if(station==Station.Machine)
        {
            // Nothing but the machine: balance, debt and credit live on its little screen.
            DrawVendor();
            if(run.Side.Ban>0 || run.PendingRoyal==4)Text(run.PendingRoyal==4?"다음 경기 투척 금지":$"투척 봉인 {run.Side.Ban}경기 · 구매품 보관",800,50,19,Red);
            DrawWallet();
            Text("카드 · 분쇄 = 티켓     후원품 · 술 · 다시 뽑기 = 돈",1576,30,15,new Color(Soft,.9f),1,520);
            bool back=DoneShop.HasPoint(mouse);
            Text("◀  나가기  E",30,DoneShop.GetCenter().Y,19,back?Yellow:new Color(Soft,.75f),-1);
            return;
        }
        // At the desk the ledger carries the numbers; the hall itself keeps a small status.
        if(station==Station.Ledger){DrawDeskScene();DrawWallet();return;}
        DrawWallet();
        Box(new(1184,21,387,60),Ink,Bronze);
        Text($"{run.CalendarDay}일 차    /    "+(run.Due==0?"상환 완료":run.Remaining==0?"오늘 자정 마감":run.Deadline+"일 차 마감"),1378,51,22,White);
        if(station==Station.Walk)
        {
            void Tag(Vector3 p,string label)
            {
                if(cam.IsPositionBehind(p))return;
                var q=cam.UnprojectPosition(p);
                if(q.X<0 || q.X>1600 || q.Y<103 || q.Y>758)return;
                Text(label,q.X,q.Y,19,Soft);
            }
            DrawPrisonWay();
            var spot=Nearest();
            if(spot==Station.Walk && feet.X<5.2f)
            {
                Tag(new(0,2.98f,-3.95f),"사채업자");
                Tag(new(-4.39f,2.75f,-.8f),"자판기");
                Tag(new(4.8f,2.88f,-.8f),"검투장");
            }
            pen.DrawCircle(new(800,450),4,Ink);pen.DrawCircle(new(800,450),2.6f,White);
            string action=spot switch{Station.Ledger=>run.CanRenew?"사채업자와 재계약":"사채업자에게 빚 상환",Station.Machine=>"카드 · 후원품 구매",Station.Exit=>"다음 경기 보러 가기",Station.Jail=>PrisonPrompt(),Station.Neighbor=>"옆방 도박꾼에게 말 걸기",Station.Cart=>"시체 운반대 살펴보기",Station.Cutter=>"손가락 절단기 살펴보기",_=>""};
            if(VaultNear)action="압류품 금고 살펴보기";
            else if(run.Series && feet.X<5.2f)
            {
                Tag(new(Cellar.VaultX,3.53f,4.9f),"압류품 금고");
                if(cam.IsPositionBehind(new(Cellar.VaultX,1.7f,5.2f)))
                    Text("입구 뒷벽  ·  압류품 금고",40,799,17,Brass,-1);
            }
            if(action.Length>0){Box(new(542,672,516,61),Ink,Bronze);Text("[E]  "+action,800,702,23,Yellow);}
            Text("WASD  이동     마우스  시점     E  상호작용     Esc  메뉴",800,850,20,White);
            return;
        }
        if(station==Station.Ledger){DrawDeskScene();return;}
        if(run.CanVeto)Button(SealGate,"황제의 인장  ·  명령 거부하고 무작위로 교체",Red,21);
        bool renew=run.CanRenew && run.Remaining==0;
        Box(new(255,598,1090,257),new Color("110e0d"),Bronze);
        Text("검투장 입구",800,638,28,Red);
        string line=run.DeadlinePassed?(run.Gold<run.Due?"빚을 못 갚았다. 이 문을 열면 사채업자가 네 목숨을 거둔다.":"오늘이 기한이다. 사채업자에게 먼저 빚을 갚아야 한다.")
            :renew?"이 계약의 마지막 경기였다. 다음 계약서에 서명하자."
            :run.PendingRoyal>0?$"제{run.CalendarDay+1}일    /    {Run.RoyalRule(run.PendingRoyal)}"
            :run.CanRenew?$"다음 경기를 치르면 조기 종료 보상이 줄어든다.   ·   남은 기간 {run.Remaining}일"
            :$"제{run.CalendarDay+1}일   /   기본 생존 {match.GoalOn(match.Day+1)}명  ·  입장 후 계약과 공용주 적용";
        Text(line,800,700,22,White,0,1008);
        if(!run.DeadlinePassed)Text(SideGateLine(),800,737,17,Cyan,0,985);
        Button(HallOk,renew?"재계약":run.DeadlinePassed?"미납한 채 나가기":"철문 열기",Red,23,!run.DeadlinePassed||run.Gold<run.Due);
        Button(HallBack,"돌아가기",Bronze,20);
    }
    void InitScreen()
    {
        var layer=new CanvasLayer{Layer=8};AddChild(layer);
        screenFilter=new ShaderMaterial{Shader=GD.Load<Shader>("res://Art/Screen.gdshader")};
        var fx=new ColorRect{MouseFilter=Control.MouseFilterEnum.Ignore,Material=screenFilter};
        layer.AddChild(fx);fx.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }
    public override void _ExitTree()
    {
        if(Active)SaveNow();
        CloseViewerRoom();
        CaptureMouse(false);
    }
}

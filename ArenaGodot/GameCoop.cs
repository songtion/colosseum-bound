using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;

// Online co-op on the game side: the lobby, the shared cellar, loans between players,
// the gate everyone must reach, and the one fight everybody watches.
public partial class Game
{
    CoopLayer coopLayer;
    bool coopRun, lobby, coopReady, lockSent, fightGo;
    int coopDay=-1, lendTo=-1, lendAmount;
    string soloPath;
    readonly List<int> gateOrders=new();
    CanvasLayer lobbyLayer;
    LineEdit nameEdit, addrEdit;
    Label lobbyInfo, lobbyList;
    Button hostBtn, joinBtn, startBtn, leaveBtn;
    Node3D ghostRoot;
    readonly Dictionary<int,Node3D> ghosts=new();
    static readonly Rect2 CoopBtn=new(146,733,490,46);
    static readonly Color[] MateHues={new("d9a441"),new("5fb4c9"),new("c8463c"),new("7d68b8"),new("74af61"),new("e07a3a"),new("cfc7b0"),new("d49ab0")};
    static Color Hue(int id)=>MateHues[(int)((uint)id%MateHues.Length)];
    bool CoopLive=>coopRun && run!=null && !title && Coop.I.Online;

    internal void AttachCoop()
    {
        if(IsCheck || lookBook!=null)return;
        AddChild(coopLayer=new CoopLayer(this));
        var c=Coop.I;
        c.Snapshot=CoopSelf;
        c.OnBegin=CoopBegin;
        c.OnGo=CoopGo;
        c.OnEdict=CoopEdict;
        c.OnLent=CoopLent;
        c.OnRefund=(from,g)=>{ if(coopRun)run?.CoopReceive(g,true); Say($"{c.NameOf(from)}에게 보낸 {g}G가 돌아왔다."); };
        c.OnClosed=()=>{ if(coopRun && !title)Say("방이 닫혔다. 혼자 계속한다."); };
        c.OnFight=CoopFight;
        c.OnGate=ReceiveGate;
        c.OnProposal=ReceiveProposal;
        c.OnDecision=ReceiveDecision;
        c.OnAudience=ReceiveAudience;
        c.OnAllLocked=()=>{lastAudience=null;PublishAudience();};
        c.OnPace=(day,tick)=>{ if(CoopLive && fightGo && match.Day==day)match.TickLimit=Math.Max(match.TickLimit,tick); };
        c.OnDo=(day,tick,kind,item,sender)=>{ if(coopRun && run!=null && match.Day==day)match.Schedule(tick,kind,item,sender==c.Me,sender); };
    }

    Coop.Self CoopSelf()
    {
        if(!coopRun || run==null || title) return new(lobby?-1:-2,0,0,0,-1,0,0,0,false,false,true);
        bool hall=phase==Phase.Shop && cellar!=null;
        int pick=run.Pick?.Kind ?? -1;
        return new((int)phase,run.Gold,run.Due,match.Day,pick,feet.X,feet.Z,yaw,hall,coopReady,phase is Phase.Lost or Phase.Won,
            run.Round,hall?run.RoyalOptions:0);
    }

    void CoopBegin(int fightSeed,Fighter.Mould face)
    {
        CloseLobby();
        if(!coopRun)soloPath=savePath;
        coopRun=true;
        // A co-op contract never touches the solo save.
        savePath=ProjectSettings.GlobalizePath($"user://coop-run-{System.Environment.ProcessId}.json");
        title=pauseMenu=false;
        restored=null;saved=null;saveBroken=false;lastJson=null;
        speed=1;coopDay=-1;coopReady=false;lendTo=-1;
        run=TestSides?Run.ForClassicCoop(random.Next(),fightSeed):Run.ForCoop(random.Next(),fightSeed,SeriesGoal);
        if(run.Series)run.TakeHeirlooms(bestSeries>=5?vault.Wallet:-1,face,
            bestSeries>=7?vault.Paper:Run.Forgery.None,Coop.I.Host && bestSeries>=8);
        UseCoopRetry();
        BindRun();
        sound.Play("start");
    }
    void EndCoopRun()
    {
        Forget();
        coopRun=coopReady=false;lendTo=-1;coopDay=-1;
        if(soloPath!=null)savePath=soloPath;
        if(seriesTrial){ReadSeriesRecord();ReadVault();}
        ReadProgress();
        // The host keeps the room open for the others until the game is closed.
        if(!Coop.I.Host)Coop.I.Close();
    }
    void CoopEdict(int day,int round,int rule)
    {
        if(!CoopLive || phase!=Phase.Shop || match.Day!=day || !run.SyncRoyal(round,rule))return;
        Say("황제의 명령 · "+Run.RoyalTitle(rule));
        SaveNow();
    }
    void CoopGo(int day,int round,int rule)
    {
        if(!CoopLive || phase!=Phase.Shop || leaving || match.Day!=day)return;
        CoopEdict(day,round,rule);
        coopReady=false;
        leaving=true;cellar.OpenGate();sound.Play("gate");
    }
    bool CoopLent(int from,int gold)
    {
        if(!coopRun || run==null || title || phase!=Phase.Shop || !run.CoopReceive(gold))return false;
        Say($"{Coop.I.NameOf(from)}에게서 {gold}G를 받았다.");
        sound.Play("gold");
        return true;
    }
    // Orders made on this machine: at the gate they wait for everyone's, in the fight the host times them.
    void CoopOutbox(int kind,int item)
    {
        if(!lockSent && phase==Phase.Betting){gateOrders.Add(kind);gateOrders.Add(item);return;}
        Coop.I.SendOrder(match.Day,kind,item);
    }
    void CoopFight(int day,int[] orders,Coop.Wager[] bets)
    {
        if(!CoopLive || match.Day!=day || phase!=Phase.Fight || fightGo)return;
        lockedBets=bets;
        localPeer=Coop.I.Me;
        // Everyone's gate orders land in the same order on every machine.
        for(int i=0;i+1<orders.Length;i+=2)run.GateOrder(orders[i],orders[i+1]);
        fightGo=true;
        match.TickLimit=0;
        startTime=.85f;sound.Play("start");
    }

    void PrepareCoopDay()
    {
        ResetBottleTable();
        if(!CoopLive){SoloGate();return;}
        SeedBottleBot();
        coopDay=match.Day;gateOrders.Clear();lockSent=fightGo=false;
        match.ClearOrders();match.TickLimit=0;match.Outbox=CoopOutbox;
    }

    internal void CoopTick(float dt)
    {
        var c=Coop.I;
        if(c==null)return;
        CoopBot(dt);
        if(lobby)RefreshLobby();
        if(coopRun && title)EndCoopRun();
        // A host who went back to a solo contract closes the room.
        if(!coopRun && c.Host && c.Started && !title && run!=null)c.Close();
        if(coopRun && run!=null && !title)
        {
            if(!c.Online)
            {
                match.Outbox=null;match.TickLimit=int.MaxValue;
                if(run.SharedCalendar)run.LeaveBallot();
                if(GatePending && (gateSent || !gateReceived))
                {
                    ResetBottleTable();
                    SoloGate();
                    if(!GatePending && room!=null)OpenViewerDay();
                }
                coopReady=false;
                if(lendTo>=0)CloseLend();
            }
            else
            {
                if(match.Day!=coopDay)PrepareCoopDay();
                if(GatePending && !RoyalIntro && !gateSent && !loanNote && !pauseMenu && arena.Visible)
                {
                    gateSent=true;
                    c.DeclareGate(match.Day,run.ContractGate);
                }
                if(phase==Phase.Fight && !lockSent)
                {
                    c.Lock(match.Day,run.Pick.Kind,gateOrders.ToArray());
                    lockSent=true;
                }
                if(coopReady && (phase!=Phase.Shop || station!=Station.Exit))coopReady=false;
                if(lendTo>=0 && (phase!=Phase.Shop || !c.Mates.TryGetValue(lendTo,out var m) || !m.Hall))CloseLend();
            }
        }
        TickGhosts(dt);
    }

    internal bool CoopInput(InputEvent ev)
    {
        if(lobby)
        {
            if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape}){LeaveLobby();return true;}
            return false;
        }
        if(title && !vaultOpen && !pauseMenu && prompt==Prompt.None && !help &&
           ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} b && CoopBtn.HasPoint(b.Position))
        { OpenLobby();return true; }
        if(!CoopLive || pauseMenu || SideVotePending)return false;
        if(phase==Phase.Fight && !fightGo && !help)
        {
            // Waiting players may already pick up or put down an item. Never
            // send a throw until the host has opened this match's timeline.
            if(ev is InputEventKey {Pressed:true,Keycode:Key.Space or Key.Enter})return true;
            if(ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} b0 &&
               !MenuButton.HasPoint(b0.Position) && !Enumerable.Range(0,HotSlots).Any(i=>SupplyBtn(i).HasPoint(b0.Position)))
                return true;
        }
        if(lendTo>=0)return LendInput(ev);
        if(phase!=Phase.Shop || help || PactModal || leaving)return false;
        bool use=ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.E} ||
            ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left};
        if(station==Station.Walk && use && CellInReach()<0 && Facing() is var who && who>=0){OpenLend(who);return true;}
        if(station==Station.Exit && !run.DeadlinePassed && !(run.CanRenew && run.Remaining==0))
        {
            bool confirm=ev is InputEventKey {Pressed:true,Echo:false} k && k.Keycode is Key.Enter or Key.Space ||
                ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} m && HallOk.HasPoint(m.Position);
            if(confirm)
            {
                if(!coopReady){coopReady=true;sound.Play("metal");}
                return true;
            }
        }
        return false;
    }

    // ---- Loans between players ----
    int Facing()
    {
        var ahead=new V(-MathF.Sin(yaw),-MathF.Cos(yaw));
        int best=-1;float near=2.3f;
        foreach(var (id,m) in Coop.I.Mates)
        {
            if(!m.Hall || m.Out)continue;
            var d=new V(m.X-feet.X,m.Z-feet.Z);
            float len=d.Length();
            if(len>near || len<.01f || d/len is var dir && dir.Dot(ahead)<.82f)continue;
            best=id;near=len;
        }
        return best;
    }
    void OpenLend(int who)
    {
        lendTo=who;
        int owe=-Coop.I.OwedBy(who);
        lendAmount=Math.Min(run.Gold,owe>0?owe:10);
        paused=true;
        sound.Play("keys");
    }
    void CloseLend(){lendTo=-1;paused=false;}
    void LendBy(int d){lendAmount=Math.Clamp(lendAmount+d,0,run.Gold);sound.Play("select");}
    void ConfirmLend()
    {
        int who=lendTo,gold=lendAmount;
        CloseLend();
        if(gold<=0)return;
        if(!run.CoopSend(gold)){Say("보낼 돈이 없다.");return;}
        Coop.I.Send(who,gold);
        Say($"{Coop.I.NameOf(who)}에게 {gold}G를 건넸다.");
        sound.Play("gold");
    }
    bool LendInput(InputEvent ev)
    {
        if(ev is InputEventKey {Pressed:true} k)
        {
            switch(k.Keycode)
            {
                case Key.Up: case Key.W: LendBy(5);break;
                case Key.Down: case Key.S: LendBy(-5);break;
                case Key.Right: case Key.D: LendBy(50);break;
                case Key.Left: case Key.A: LendBy(-50);break;
                case Key.Enter: case Key.KpEnter: case Key.Space: case Key.E: if(!k.Echo)ConfirmLend();break;
                case Key.Escape: case Key.Tab: case Key.Q: if(!k.Echo)CloseLend();break;
            }
            return true;
        }
        if(ev is InputEventMouseButton {Pressed:true} mb)
        {
            if(mb.ButtonIndex==MouseButton.WheelUp)LendBy(5);
            else if(mb.ButtonIndex==MouseButton.WheelDown)LendBy(-5);
            else if(mb.ButtonIndex==MouseButton.Left)ConfirmLend();
            else if(mb.ButtonIndex==MouseButton.Right)CloseLend();
            return true;
        }
        return ev is InputEventMouseMotion;
    }
    static string Ledger(int owed)=>owed>0?$"나에게 갚을 돈 {owed}G":owed<0?$"내가 갚을 돈 {-owed}G":"";

    // ---- Other players standing in the cellar ----
    void TickGhosts(float dt)
    {
        bool show=CoopLive && cellar!=null && phase==Phase.Shop;
        if(ghostRoot!=null && (!IsInstanceValid(ghostRoot) || !show || ghostRoot.GetParent()!=cellar))
        {
            if(IsInstanceValid(ghostRoot))ghostRoot.QueueFree();
            ghostRoot=null;ghosts.Clear();
        }
        if(!show)return;
        if(ghostRoot==null)cellar.AddChild(ghostRoot=new Node3D());
        var mates=Coop.I.Mates;
        foreach(var id in ghosts.Keys.ToList())
            if(!mates.TryGetValue(id,out var gone) || !gone.Hall || gone.Out){ghosts[id].QueueFree();ghosts.Remove(id);}
        foreach(var (id,m) in mates)
        {
            if(!m.Hall || m.Out)continue;
            var to=new Vector3(m.X,0,m.Z);
            if(!ghosts.TryGetValue(id,out var g)){ghostRoot.AddChild(g=MakeGhost(id));g.Position=to;ghosts[id]=g;}
            float k=Math.Min(1,dt*12);
            g.Position=g.Position.Lerp(to,k);
            g.Rotation=new Vector3(0,Mathf.LerpAngle(g.Rotation.Y,m.Yaw,k),0);
        }
    }
    static Node3D MakeGhost(int id)
    {
        if(HeroModels.Enabled)return HeroMate.Figure(id,Hue(id));
        var root=new Node3D();
        var cloth=new StandardMaterial3D{AlbedoColor=Hue(id).Darkened(.5f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        var trim=new StandardMaterial3D{AlbedoColor=Hue(id).Darkened(.15f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        var skin=new StandardMaterial3D{AlbedoColor=new Color("8f6a4c"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        root.AddChild(new MeshInstance3D{Mesh=new CapsuleMesh{Radius=.27f,Height=1.42f},Position=new(0,.71f,0),MaterialOverride=cloth});
        root.AddChild(new MeshInstance3D{Mesh=new CylinderMesh{TopRadius=.2f,BottomRadius=.28f,Height=.08f},Position=new(0,.95f,0),MaterialOverride=trim});
        root.AddChild(new MeshInstance3D{Mesh=new SphereMesh{Radius=.15f,Height=.3f},Position=new(0,1.56f,-.02f),MaterialOverride=skin});
        root.AddChild(new MeshInstance3D{Mesh=new CylinderMesh{TopRadius=0,BottomRadius=.21f,Height=.34f},Position=new(0,1.74f,.02f),MaterialOverride=cloth});
        return root;
    }

    // ---- Drawing ----
    internal void CoopDraw(CanvasItem layer)
    {
        var old=pen;pen=layer;
        try
        {
            if(title && !vaultOpen && !lobby && !pauseMenu && prompt==Prompt.None && !help)
            {
                Button(CoopBtn,"함께하기  ·  온라인 최대 8명",Bronze,21);
                return;
            }
            if(lobby){pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.55f));return;}
            if(!CoopLive || pauseMenu || help || OverAudience || RoyalIntro || GatePending || SideVotePending)return;
            if(phase is Phase.Betting or Phase.Fight && arena.Visible && hover==null && !viewerPanel)DrawMateChips();
            if(phase==Phase.Fight && !fightGo)
            {
                int done=Coop.I.LockedFor(match.Day),all=Coop.I.Playing;
                Box(new(470,150,660,62),Ink,Bronze);
                Text($"모두 베팅을 마치면 개전   {done} / {all}",800,181,23,Yellow);
            }
            if(phase==Phase.Shop && cellar!=null && !leaving && station<Station.Jail)DrawCellarMates();
        }
        finally{pen=old;}
    }
    void DrawMateChips()
    {
        var piles=new Dictionary<int,int>();
        var seats=lockedBets.Length>0
            ? lockedBets.Where(b=>b.Id!=localPeer)
            : Coop.I.Mates.Where(p=>!p.Value.Out && p.Value.Day==match.Day && p.Value.Pick>=0 && p.Value.Phase is 0 or 1)
                .OrderBy(p=>p.Key).Select(p=>new Coop.Wager(p.Key,p.Value.Name,p.Value.Pick));
        foreach(var (id,name,kind) in seats)
        {
            var f=match.Fighters.Find(g=>g.Kind==kind);
            if(f==null || !f.Alive || phase==Phase.Betting && !Arrived(f))continue;
            piles.TryGetValue(f.Kind,out int j);piles[f.Kind]=j+1;
            var a=actors[f.Kind];
            var at=new V(Math.Clamp(a.Base.X,62,1538),a.Base.Y-(phase==Phase.Betting?59:4)-19*j);
            Chip(at-new V(45,0),Hue(id),8);
            Text(name,at.X+9,at.Y,15,Hue(id),0,88);
        }
    }
    void DrawCellarMates()
    {
        var mates=Coop.I.Mates;
        if(station==Station.Walk)
        {
            foreach(var (id,m) in mates)
            {
                if(!m.Hall || m.Out || !ghosts.TryGetValue(id,out var g))continue;
                var p=g.Position+new Vector3(0,2.12f,0);
                if(cam.IsPositionBehind(p))continue;
                var q=cam.UnprojectPosition(p);
                Text(m.Name,q.X,q.Y-20,20,Hue(id));
                Text($"{m.Gold}G   ·   빚 {m.Due}G",q.X,q.Y+1,15,Soft);
                string owe=Ledger(Coop.I.OwedBy(id));
                if(owe.Length>0)Text(owe,q.X,q.Y+20,15,Coop.I.OwedBy(id)>0?Yellow:Red);
            }
            int who=lendTo<0?Facing():-1;
            if(who>=0)
            {
                Box(new(542,598,516,61),Ink,Bronze);
                Text($"[E]  {Coop.I.NameOf(who)}에게 "+(Coop.I.OwedBy(who)<0?"돈 갚기":"돈 빌려주기"),800,628,23,Yellow);
            }
        }
        // Who is where: everyone's purse, debt and whether they stand at the gate.
        var rows=mates.OrderBy(p=>p.Key).ToList();
        var panel=new Rect2(1184,92,387,44+30*rows.Count);
        Box(panel,Ink,Bronze,false);
        Text($"함께하는 사람들  {rows.Count+1}명",1377,113,17,Brass);
        for(int i=0;i<rows.Count;i++)
        {
            var (id,m)=rows[i];
            float y=144+30*i;
            Text(m.Name,1200,y,17,Hue(id),-1,120);
            Text(MateState(m),1352,y,15,m.Ready?Yellow:Soft,0,120);
            Text(m.Out?"":m.Gold+"G",1556,y,17,White,1,80);
        }
        if(station==Station.Exit)
        {
            int ready=(coopReady?1:0)+rows.Count(p=>!p.Value.Out && p.Value.Ready);
            int all=Coop.I.Playing;
            Box(new(430,520,740,62),Ink,coopReady?Yellow:Bronze);
            Text(run.PendingRoyal>0?$"황제의 명령 · {Run.RoyalTitle(run.PendingRoyal)}   {ready} / {all}":
                coopReady?$"모두 철문 앞에 서면 열린다   {ready} / {all}":"모두 철문 앞에 서야 다음 경기가 시작된다",800,551,22,coopReady?Yellow:White,0,700);
        }
        if(lendTo>=0)DrawLend();
    }
    static string MateState(Coop.Mate m)=>m.Out?(m.Phase==(int)Phase.Lost?"탈락":m.Phase==(int)Phase.Won?"완납":"나감"):
        m.Phase switch{0=>"베팅 중",1=>"경기 중",2=>"정산 중",3=>m.Ready?"철문 앞":"지하실",_=>"대기"};
    void DrawLend()
    {
        string name=Coop.I.NameOf(lendTo);
        int owed=Coop.I.OwedBy(lendTo);
        var r=new Rect2(470,250,660,330);
        pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.5f));
        Box(r,Dark,Bronze);
        Text(name+(owed<0?"에게 돈 갚기":"에게 돈 빌려주기"),800,300,30,Hue(lendTo));
        string line=Ledger(owed);
        Text(line.Length>0?line:"서로 빌린 돈이 없다",800,343,19,owed>0?Yellow:owed<0?Red:Soft);
        Text(lendAmount+"G",800,412,56,Yellow);
        Text($"내 돈 {run.Gold}G   →   보낸 뒤 {run.Gold-lendAmount}G",800,468,19,White);
        Text("↑↓ 5G    ←→ 50G    Enter 보내기    Esc 취소",800,540,18,Soft);
    }

    // ---- Lobby ----
    void OpenLobby()
    {
        lobby=true;
        SetProcessInput(false);
        sound.Play("select");
        if(lobbyLayer==null)BuildLobby();
        lobbyLayer.Visible=true;
        RefreshLobby();
    }
    void CloseLobby()
    {
        lobby=false;
        SetProcessInput(true);
        if(lobbyLayer!=null)lobbyLayer.Visible=false;
    }
    void LeaveLobby()
    {
        Coop.I.Close();Coop.I.Status="";
        CloseLobby();
        sound.Play("remove");
    }
    void BuildLobby()
    {
        AddChild(lobbyLayer=new CanvasLayer{Layer=7});
        var theme=new Theme{DefaultFont=font,DefaultFontSize=21};
        var frame=new StyleBoxFlat{BgColor=Dark,BorderColor=Bronze};
        frame.SetBorderWidthAll(3);frame.SetContentMarginAll(26);frame.SetCornerRadiusAll(6);
        var box=new PanelContainer{Theme=theme,Position=new(1000,120),CustomMinimumSize=new(540,0)};
        box.AddThemeStyleboxOverride("panel",frame);
        lobbyLayer.AddChild(box);
        var col=new VBoxContainer();col.AddThemeConstantOverride("separation",10);
        box.AddChild(col);
        Label Caption(string s,int size=19,Color? c=null)
        {
            var l=new Label{Text=s,AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(488,0)};
            l.AddThemeFontSizeOverride("font_size",size);
            l.AddThemeColorOverride("font_color",c??Soft);
            col.AddChild(l);return l;
        }
        Caption("함께하기",32,White);
        Caption("하루 2경기 · 기본 판돈 20G. 카드와 계약은 각자 선택하고, 데스마스크와 인장은 방장 설정을 따른다.",17);
        Caption("이름");
        col.AddChild(nameEdit=new LineEdit{Text="검투객"+new Random().Next(10,100),MaxLength=12});
        Caption("방장 주소  (참가할 때만)");
        col.AddChild(addrEdit=new LineEdit{Text="127.0.0.1",MaxLength=64});
        var row=new HBoxContainer();row.AddThemeConstantOverride("separation",10);col.AddChild(row);
        row.AddChild(hostBtn=new Button{Text="방 만들기",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill});
        row.AddChild(joinBtn=new Button{Text="참가하기",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill});
        lobbyInfo=Caption("",17,Yellow);
        lobbyList=Caption("",19,White);
        col.AddChild(startBtn=new Button{Text="경기 시작"});
        col.AddChild(leaveBtn=new Button{Text="뒤로"});
        string Name()=>string.IsNullOrWhiteSpace(nameEdit.Text)?"검투객":nameEdit.Text.Trim();
        hostBtn.Pressed+=()=>{var e=Coop.I.HostRoom(Name());if(e!=null)Coop.I.Status=e;sound.Play("select");};
        joinBtn.Pressed+=()=>{var e=Coop.I.Join(addrEdit.Text,Name());if(e!=null)Coop.I.Status=e;sound.Play("select");};
        startBtn.Pressed+=()=>Coop.I.Start(bestSeries>=6 && vault.Selected>=0?vault.Wall[vault.Selected].Face:null);
        leaveBtn.Pressed+=LeaveLobby;
    }
    void RefreshLobby()
    {
        var c=Coop.I;
        bool busy=c.Online || c.Connecting;
        nameEdit.Editable=addrEdit.Editable=!busy;
        hostBtn.Disabled=joinBtn.Disabled=busy;
        startBtn.Visible=c.Host && c.Online;
        leaveBtn.Text=busy?"방 나가기":"뒤로";
        string info=c.Status;
        if(c.Host && c.Online)
            info+="\n내 주소: "+string.Join(",  ",Coop.Addresses())+"   (포트 "+Coop.Port+")"+
                "\n다른 집 친구라면 공유기에서 UDP "+Coop.Port+" 포트를 열거나 Tailscale 같은 가상 네트워크로 연결하자.";
        lobbyInfo.Text=info;
        if(!c.Online){lobbyList.Text="";return;}
        var names=new List<string>{c.PlayerName+(c.Host?"  (방장)":"")+"  ← 나"};
        names.AddRange(c.Mates.OrderBy(p=>p.Key).Select(p=>p.Value.Name+(p.Key==1?"  (방장)":"")));
        lobbyList.Text=$"참가자 {c.Count} / {Coop.MaxPlayers}\n"+string.Join("\n",names);
    }
}

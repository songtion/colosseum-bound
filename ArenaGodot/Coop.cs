using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Online co-op. Everyone plays their own contract; the lender's cellar is shared.
/// Players see each other there, lend each other gold, and the next match only starts
/// once every player still in the game has stepped up to the arena gate.</summary>
public partial class Coop : Node
{
    public const int Port=24680, MaxPlayers=8;
    public static Coop I { get; private set; }

    public sealed class Mate
    {
        public string Name="?";
        public int Phase=-1, Gold, Due, Day, Pick=-1, LockDay=-1;
        public int[] Orders=Array.Empty<int>();
        public float X, Z, Yaw;
        public bool Hall, Ready, Out;
    }
    // What this player shows the others. Phase -2 is the title, -1 the lobby.
    public record struct Self(int Phase,int Gold,int Due,int Day,int Pick,float X,float Z,float Yaw,bool Hall,bool Ready,bool Out);

    public readonly Dictionary<int,Mate> Mates=new();
    // Positive: that player owes me. Negative: I owe them.
    public readonly Dictionary<int,int> Owed=new();
    public string PlayerName="";
    public string Status="";
    public bool Host { get; private set; }
    public bool Started { get; private set; }
    public Func<Self> Snapshot;
    public Action OnGo, OnClosed;
    public Func<int,int,bool> OnLent;
    public Action<int> OnBegin;
    public Action<int,int[]> OnFight;
    public Action<int,int> OnPace;
    public Action<int,int,int,int> OnDo;
    // Host only: the shared fight clock, in 60 Hz ticks since the gate opened.
    double clock;
    int clockDay=-1, fightDay=-1, myLockDay=-1;
    int[] myLock=Array.Empty<int>();
    public Action<int,int> OnRefund;
    float shareClock;
    bool goSent;
    Game game;

    public bool Online => Multiplayer.MultiplayerPeer is ENetMultiplayerPeer p &&
        p.GetConnectionStatus()==MultiplayerPeer.ConnectionStatus.Connected;
    public bool Connecting => Multiplayer.MultiplayerPeer is ENetMultiplayerPeer p &&
        p.GetConnectionStatus()==MultiplayerPeer.ConnectionStatus.Connecting;
    public int Me => Multiplayer.GetUniqueId();
    public int Count => Mates.Count+1;
    public string NameOf(int id) => Mates.TryGetValue(id,out var m) ? m.Name : "누군가";
    public int OwedBy(int id) => Owed.TryGetValue(id,out int g) ? g : 0;

    public override void _Ready()
    {
        I=this;
        ProcessMode=ProcessModeEnum.Always;
        Multiplayer.PeerDisconnected+=id=>Mates.Remove((int)id);
        Multiplayer.ConnectedToServer+=()=>Status="방에 들어왔다. 방장이 시작하기를 기다린다.";
        Multiplayer.ConnectionFailed+=()=>{Close();Status="들어가지 못했다. 주소를 확인하거나, 이미 시작한 방인지 물어보자.";};
        Multiplayer.ServerDisconnected+=()=>{bool was=Started;Close();Status="방이 닫혔다.";if(was)OnClosed?.Invoke();};
    }

    public string HostRoom(string name)
    {
        Close();
        var peer=new ENetMultiplayerPeer();
        var err=peer.CreateServer(Port,MaxPlayers-1);
        if(err!=Error.Ok) return "방을 열지 못했다. 포트 "+Port+"를 다른 프로그램이 쓰고 있을 수 있다.";
        Multiplayer.MultiplayerPeer=peer;
        Host=true;
        PlayerName=name;
        Status="방을 열었다. 친구에게 아래 주소를 알려 주자.";
        return null;
    }
    public string Join(string address,string name)
    {
        Close();
        var peer=new ENetMultiplayerPeer();
        var err=peer.CreateClient(address.Trim(),Port);
        if(err!=Error.Ok) return "주소가 올바르지 않다.";
        Multiplayer.MultiplayerPeer=peer;
        Host=false;
        PlayerName=name;
        Status="접속 중...";
        return null;
    }
    public void Close()
    {
        if(Multiplayer.MultiplayerPeer is ENetMultiplayerPeer p) p.Close();
        Multiplayer.MultiplayerPeer=null;
        Mates.Clear();Owed.Clear();
        Host=Started=goSent=false;
        clockDay=fightDay=myLockDay=-1;
    }
    public void Start()
    {
        if(!Host || !Online || Started) return;
        if(Multiplayer.MultiplayerPeer is ENetMultiplayerPeer p) p.RefuseNewConnections=true;
        Rpc(MethodName.Begin,new Random().Next());
    }
    public void Send(int to,int amount)
    {
        if(!Online || amount<=0) return;
        Owed[to]=OwedBy(to)+amount;
        RpcId(to,MethodName.Lend,amount);
    }
    // This player's orders at the gate: blessings and clauses for the day's fight.
    public void Lock(int day,int[] orders)
    {
        myLockDay=day;myLock=orders;
        if(Online) Rpc(MethodName.Locked,day,orders);
    }
    // A thrown item reaching the stone: the host picks the tick it lands on for everyone.
    public void SendOrder(int day,int kind,int item)
    {
        if(Host) Order(day,kind,item);
        else RpcId(1,MethodName.Order,day,kind,item);
    }
    public int LockedFor(int day) => (myLockDay==day?1:0)+Mates.Values.Count(m=>!m.Out && m.LockDay==day);
    public int Playing => Mates.Values.Count(m=>!m.Out)+(Snapshot!=null && !Snapshot().Out?1:0);
    public static IEnumerable<string> Addresses() =>
        IP.GetLocalAddresses().Where(a=>a.Contains('.') && !a.StartsWith("127.") && !a.StartsWith("169.254."));

    public override void _Process(double delta)
    {
        if(game==null && GetTree().CurrentScene is Game g){game=g;g.AttachCoop();}
        if(!Online || Snapshot==null) return;
        var me=Snapshot();
        shareClock-=(float)delta;
        if(shareClock<=0)
        {
            shareClock=.1f;
            Rpc(MethodName.Share,PlayerName,me.Phase,me.Gold,me.Due,me.Day,me.Pick,me.X,me.Z,me.Yaw,me.Hall,me.Ready,me.Out);
        }
        if(!Host || !Started) return;
        if(clockDay>=0)
        {
            clock+=delta*60;
            Rpc(MethodName.Pace,clockDay,(int)clock);
        }
        // The fight opens once everyone still playing has locked a bet for the same day.
        int day=Math.Max(me.Out?-1:myLockDay,Mates.Values.Where(m=>!m.Out).Select(m=>m.LockDay).DefaultIfEmpty(-1).Max());
        if(day>fightDay && (me.Out || myLockDay==day) && Mates.Values.All(m=>m.Out || m.LockDay==day))
        {
            fightDay=day;
            var orders=new List<int>();
            if(!me.Out) orders.AddRange(myLock);
            foreach(var id in Mates.Keys.OrderBy(k=>k)) if(!Mates[id].Out) orders.AddRange(Mates[id].Orders);
            clock=0;clockDay=day;
            Rpc(MethodName.Fight,day,orders.ToArray());
        }
        // The host calls the gate once everyone still playing is standing at it.
        bool all=me.Out || me.Ready;
        int playing=me.Out?0:1;
        foreach(var m in Mates.Values)
        {
            if(m.Out) continue;
            playing++;
            all&=m.Ready;
        }
        if(!all || playing==0){goSent=false;return;}
        if(goSent) return;
        goSent=true;
        clockDay=-1;
        Rpc(MethodName.Go);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    void Share(string name,int phase,int gold,int due,int day,int pick,float x,float z,float yaw,bool hall,bool ready,bool gone)
    {
        int from=Multiplayer.GetRemoteSenderId();
        if(!Mates.TryGetValue(from,out var m)) Mates[from]=m=new Mate();
        m.Name=string.IsNullOrWhiteSpace(name)?"플레이어"+from%1000:name.Length>12?name[..12]:name;
        m.Phase=phase;m.Gold=gold;m.Due=due;m.Day=day;m.Pick=pick;
        m.X=Math.Clamp(x,-6,6);m.Z=Math.Clamp(z,-6,6);m.Yaw=yaw;
        m.Hall=hall;m.Ready=ready;m.Out=gone;
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Begin(int fightSeed)
    {
        Started=true;
        OnBegin?.Invoke(fightSeed);
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Locked(int day,int[] orders)
    {
        int from=Multiplayer.GetRemoteSenderId();
        if(!Mates.TryGetValue(from,out var m)) Mates[from]=m=new Mate();
        if(orders.Length%2!=0 || orders.Length>64) return;
        m.LockDay=day;m.Orders=orders;
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Fight(int day,int[] orders) => OnFight?.Invoke(day,orders);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Pace(int day,int tick) => OnPace?.Invoke(day,tick);
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Order(int day,int kind,int item)
    {
        if(!Host || day!=clockDay) return;
        // A few ticks ahead of the clock, so no one has already played past it.
        Rpc(MethodName.Do,day,(int)clock+8,kind,item);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Do(int day,int tick,int kind,int item) => OnDo?.Invoke(day,tick,kind,item);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Go() => OnGo?.Invoke();
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Lend(int amount)
    {
        int from=Multiplayer.GetRemoteSenderId();
        if(amount>0 && OnLent!=null && OnLent(from,amount)) Owed[from]=OwedBy(from)-amount;
        else RpcId(from,MethodName.Refund,amount);
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Refund(int amount)
    {
        int from=Multiplayer.GetRemoteSenderId();
        Owed[from]=OwedBy(from)-amount;
        OnRefund?.Invoke(from,amount);
    }
}

/// <summary>Draws and listens on top of the game for the co-op layer.</summary>
public partial class CoopLayer : Node2D
{
    Game game;
    public CoopLayer() {}
    public CoopLayer(Game g) { game=g; }
    public override void _Process(double delta) { game?.CoopTick((float)delta); QueueRedraw(); }
    public override void _Draw() => game?.CoopDraw(this);
    public override void _Input(InputEvent ev) { if(game!=null && game.CoopInput(ev)) GetViewport().SetInputAsHandled(); }
}

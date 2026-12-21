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
        public int Phase=-1, Gold, Due, Day, Pick=-1, LockDay=-1, LockedPick=-1;
        public int[] Orders=Array.Empty<int>();
        public float X, Z, Yaw;
        public bool Hall, Ready, Out;
        public int Round,RoyalOptions;
    }
    // What this player shows the others. Phase -2 is the title, -1 the lobby.
    public record struct Self(int Phase,int Gold,int Due,int Day,int Pick,float X,float Z,float Yaw,bool Hall,bool Ready,bool Out,int Round=0,int RoyalOptions=0);

    public readonly Dictionary<int,Mate> Mates=new();
    // Positive: that player owes me. Negative: I owe them.
    public readonly Dictionary<int,int> Owed=new();
    public string PlayerName="";
    public string Status="";
    public bool Host { get; private set; }
    public bool Started { get; private set; }
    public Func<Self> Snapshot;
    public Action OnClosed;
    public Action<int,int,int> OnGo,OnEdict;
    RoomCalendar calendar;
    public Func<int,int,bool> OnLent;
    public Action<int,Fighter.Mould> OnBegin;
    public record struct Wager(int Id,string Name,int Kind);
    public Action<int,int[],Wager[]> OnFight;
    public Action<int,string> OnAudience;
    public Action OnAllLocked;
    public Action<int,Run.Gate> OnGate;
    public Action<int,int,string,int,int,int> OnProposal;
    public Action<int,int,int> OnDecision;
    readonly Dictionary<int,(int Day,Run.Gate Rules)> gateEntries=new();
    BottleBallot ballot;
    int ballotDay=-1;
    static long NowMs=>(long)Time.GetTicksMsec();
    public void BroadcastViewers(int day,string json)
    {
        if(Host && Online && Started)Rpc(MethodName.Audience,day,json);
    }
    public Action<int,int> OnPace;
    public Action<int,int,int,int,int> OnDo;
    // Host only: the shared fight clock, in 60 Hz ticks since the gate opened.
    double clock;
    int clockDay=-1, fightDay=-1, myLockDay=-1, myPick=-1;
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
        Multiplayer.PeerDisconnected+=id=>{
            Mates.Remove((int)id);
            gateEntries.Remove((int)id);
            ballot?.Leave((int)id);
            sideBallot?.Leave((int)id);
        };
        Multiplayer.ConnectedToServer+=()=>Status="방에 들어왔다. 방장이 시작하기를 기다린다.";
        Multiplayer.ConnectionFailed+=()=>{Close();Status="들어가지 못했다. 주소를 확인하거나, 이미 시작한 방인지 물어보자.";};
        Multiplayer.ServerDisconnected+=()=>{bool was=Started;Close();Status="방이 닫혔다.";if(was)OnClosed?.Invoke();};
    }

    public string HostRoom(string name)
    {
        Close();
        var peer=new ENetMultiplayerPeer();
        if(OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--coop-bot=")))peer.SetBindIP("127.0.0.1");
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
        gateEntries.Clear();ballot=null;ballotDay=-1;
        ResetSideHost();
        Host=Started=goSent=false;
        clockDay=fightDay=myLockDay=-1;
    }
    public void Start(Fighter.Mould face=null)
    {
        if(!Host || !Online || Started) return;
        if(Multiplayer.MultiplayerPeer is ENetMultiplayerPeer p) p.RefuseNewConnections=true;
        // The two test ballots both need at least two returning fighters.
        bool testing=OS.GetCmdlineUserArgs().Contains("--coop-sides");
        Rpc(MethodName.Begin,testing?1:OS.GetCmdlineUserArgs().Contains("--coop-series")?347:new Random().Next(),face==null?"":System.Text.Json.JsonSerializer.Serialize(face));
    }
    public void Send(int to,int amount)
    {
        if(!Online || amount<=0) return;
        Owed[to]=OwedBy(to)+amount;
        RpcId(to,MethodName.Lend,amount);
    }
    // This player's orders at the gate: blessings and clauses for the day's fight.
    public void Lock(int day,int kind,int[] orders)
    {
        myLockDay=day;myLock=orders;myPick=kind;
        if(Online) Rpc(MethodName.Locked,day,kind,PlayerName,orders);
    }
    // A thrown item reaching the stone: the host picks the tick it lands on for everyone.
    public void SendOrder(int day,int kind,int item)
    {
        if(Host) RelayOrder(day,kind,item,Me);
        else RpcId(1,MethodName.Order,day,kind,item);
    }
    public int LockedFor(int day) => (myLockDay==day?1:0)+Mates.Values.Count(m=>!m.Out && m.LockDay==day);
    public int Playing => Mates.Values.Count(m=>!m.Out)+(Snapshot!=null && !Snapshot().Out?1:0);
    // Resolve the whole table's contracts before accepting public bottles.
    // Do not race the unreliable presence snapshots with any of these decisions.
    public void DeclareGate(int day,Run.Gate rules)
    {
        if(Host)RegisterGate(Me,day,rules.Goal,(int)rules.Incident,rules.Royal);
        else RpcId(1,MethodName.GateEntry,day,rules.Goal,(int)rules.Incident,rules.Royal);
    }
    void RegisterGate(int peer,int day,int goal,int incident,int royal)
    {
        if(!Host || !Started || day<=ballotDay || goal is <1 or >4 || incident is <0 or >2 || royal is <0 or >6)return;
        if(peer!=Me && !Mates.ContainsKey(peer))return;
        gateEntries[peer]=(day,new Run.Gate(goal,(Run.EventPlan)incident,royal));
    }
    public void Volunteer(int day,int id,int price)
    {
        if(Host)RecordOffer(Me,day,id,price);
        else RpcId(1,MethodName.BottleOffer,day,id,price);
    }
    void RecordOffer(int peer,int day,int id,int price)
    {
        if(!Host || ballot?.Day!=day || !ballot.Offer(peer,id,price,NowMs) || id<0)return;
        Rpc(MethodName.Proposal,day,peer,peer==Me?PlayerName:NameOf(peer),id,price,ballot.Count);
    }
    public void VoteBottle(int day,bool yes)
    {
        if(Host)RecordVote(Me,day,yes);
        else RpcId(1,MethodName.BottleVote,day,yes);
    }
    void RecordVote(int peer,int day,bool yes)
    {
        if(Host && ballot?.Day==day)ballot.Vote(peer,yes,NowMs);
    }
    void UpdateBallot(Self me)
    {
        if(ballot==null)
        {
            int[] active=Mates.Where(p=>!p.Value.Out).Select(p=>p.Key).Concat(me.Out?Array.Empty<int>():new[]{Me}).ToArray();
            if(active.Length==0 || !gateEntries.TryGetValue(active[0],out var first) || first.Day<=ballotDay ||
               !active.All(peer=>gateEntries.TryGetValue(peer,out var entry) && entry.Day==first.Day))return;
            ballotDay=first.Day;
            ballot=new BottleBallot(ballotDay,active.ToDictionary(peer=>peer,peer=>gateEntries[peer].Rules));
            Rpc(MethodName.GateRules,ballotDay,ballot.Rules.Goal,(int)ballot.Rules.Incident,ballot.Rules.Royal);
        }
        foreach(var (peer,m) in Mates)if(m.Out)ballot.Leave(peer);
        if(me.Out)ballot.Leave(Me);
        var decision=ballot.Result(NowMs);
        if(decision==BottleBallot.Decision.Waiting)return;
        Rpc(MethodName.BottleResult,ballotDay,ballot.Owner,decision==BottleBallot.Decision.Accepted?ballot.Good:-1);
        ballot=null;
    }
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
            Rpc(MethodName.Share,PlayerName,me.Phase,me.Gold,me.Due,me.Day,me.Pick,me.X,me.Z,me.Yaw,me.Hall,me.Ready,me.Out,me.Round,me.RoyalOptions);
        }
        if(!Host || !Started) return;
        if(sideBallot!=null){UpdateSideHost(me);return;}
        UpdateBallot(me);
        if(clockDay>=0)
        {
            clock+=delta*60;
            Rpc(MethodName.Pace,clockDay,(int)clock);
        }
        // The fight opens once everyone still playing has locked a bet for the same day.
        int day=Math.Max(me.Out?-1:myLockDay,Mates.Values.Where(m=>!m.Out).Select(m=>m.LockDay).DefaultIfEmpty(-1).Max());
        if(day>fightDay && day==ballotDay && ballot==null && (me.Out || myLockDay==day) && Mates.Values.All(m=>m.Out || m.LockDay==day))
        {
            fightDay=day;goSent=false;
            var orders=new List<int>();
            var bets=new List<Wager>();
            if(!me.Out){orders.AddRange(myLock);bets.Add(new(Me,PlayerName,myPick));}
            foreach(var (id,m) in Mates.OrderBy(p=>p.Key))
            {
                if(m.Out)continue;
                orders.AddRange(m.Orders);
                bets.Add(new(id,m.Name,m.LockedPick));
            }
            clock=0;clockDay=day;
            if(!me.Out)OnAllLocked?.Invoke();
            Rpc(MethodName.Fight,day,orders.ToArray(),bets.Select(b=>b.Id).ToArray(),
                bets.Select(b=>b.Name).ToArray(),bets.Select(b=>b.Kind).ToArray());
        }
        UpdateCellar(me);
    }

    public bool VetoEdict(int day)
    {
        if(!Host || goSent || calendar==null || day!=fightDay || calendar.Rule==0)return false;
        int options=Snapshot().RoyalOptions;
        foreach(var m in Mates.Values)
        {
            if(m.Out)continue;
            if(!m.Hall || m.Day!=day)return false;
            options&=m.RoyalOptions;
        }
        options&=~(1<<calendar.Rule);
        if(options==0 || !calendar.Update(day,calendar.Round,options))return false;
        Rpc(MethodName.Edict,day,calendar.Round,calendar.Rule);
        return true;
    }
    void UpdateCellar(Self me)
    {
        if(goSent || fightDay<1 || !me.Out && (!me.Hall || me.Day!=fightDay))return;
        // A ready flag travels in the same snapshot as that player's latest
        // renewal and eligibility. A stale snapshot from yesterday cannot vote.
        int common=me.Out?int.MaxValue:me.Round;
        int options=me.Out?RoomCalendar.All:me.RoyalOptions;
        bool ready=me.Out || me.Ready;
        foreach(var m in Mates.Values)
        {
            if(m.Out)continue;
            if(!m.Hall || m.Day!=fightDay)return;
            common=Math.Min(common,m.Round);
            options&=m.RoyalOptions;
            ready&=m.Ready;
        }
        if(common==int.MaxValue)return;
        if(calendar.Update(fightDay,common,options))
            Rpc(MethodName.Edict,fightDay,calendar.Round,calendar.Rule);
        if(!ready)return;
        goSent=true;
        clockDay=-1;
        // Repeat the final authoritative decision with the gate command.
        Rpc(MethodName.Go,fightDay,calendar.Round,calendar.Rule);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    void Share(string name,int phase,int gold,int due,int day,int pick,float x,float z,float yaw,bool hall,bool ready,bool gone,int round,int options)
    {
        int from=Multiplayer.GetRemoteSenderId();
        if(!Mates.TryGetValue(from,out var m)) Mates[from]=m=new Mate();
        m.Name=string.IsNullOrWhiteSpace(name)?"플레이어"+from%1000:name.Length>12?name[..12]:name;
        // A pre-game lobby update can arrive after the reliable start packet.
        if(Started && phase==-1)return;
        m.Phase=phase;m.Gold=gold;m.Due=due;m.Day=day;m.Pick=pick;
        m.X=Math.Clamp(x,-6,16);m.Z=Math.Clamp(z,-6,8);m.Yaw=yaw;
        m.Hall=hall;m.Ready=ready;m.Out=gone;
        m.Round=Math.Clamp(round,0,Run.SeriesDebts.Length-1);
        m.RoyalOptions=(options&RoomCalendar.All)|(1<<3);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Begin(int fightSeed,string mask)
    {
        Fighter.Mould face=null;
        if(!string.IsNullOrEmpty(mask))
        {
            if(mask.Length>4096)return;
            try{face=System.Text.Json.JsonSerializer.Deserialize<Fighter.Mould>(mask);}
            catch(System.Text.Json.JsonException){return;}
            if(face is not {Valid:true})return;
        }
        Started=true;
        calendar=new RoomCalendar(fightSeed);
        foreach(int id in Multiplayer.GetPeers())
        {
            if(!Mates.TryGetValue(id,out var m))Mates[id]=m=new Mate();
            m.Out=m.Ready=false;
        }
        OnBegin?.Invoke(fightSeed,face);
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void GateEntry(int day,int goal,int incident,int royal)=>RegisterGate(Multiplayer.GetRemoteSenderId(),day,goal,incident,royal);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void GateRules(int day,int goal,int incident,int royal)=>OnGate?.Invoke(day,new Run.Gate(goal,(Run.EventPlan)incident,royal));
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void BottleOffer(int day,int id,int price)=>RecordOffer(Multiplayer.GetRemoteSenderId(),day,id,price);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Proposal(int day,int owner,string name,int id,int price,int count)=>OnProposal?.Invoke(day,owner,name,id,price,count);
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void BottleVote(int day,bool yes)=>RecordVote(Multiplayer.GetRemoteSenderId(),day,yes);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void BottleResult(int day,int owner,int id)=>OnDecision?.Invoke(day,owner,id);
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Locked(int day,int kind,string name,int[] orders)
    {
        int from=Multiplayer.GetRemoteSenderId();
        if(!Mates.TryGetValue(from,out var m)) Mates[from]=m=new Mate();
        if(!Started || kind is <0 or >=8 || day<=m.LockDay || orders.Length%2!=0 || orders.Length>64)return;
        bool growth=false;
        for(int i=1;i<orders.Length;i+=2)
        {
            if(orders[i-1]!=kind)return;
            if(orders[i]==Battle.PlankOrder || orders[i]>Battle.FavorItem && orders[i]<=Battle.FavorItem+Battle.MaxFavor)continue;
            if(growth || Run.DecodeGrowth(orders[i])==null)return;
            growth=true;
        }
        m.Name=string.IsNullOrWhiteSpace(name)?"플레이어"+from%1000:name.Length>12?name[..12]:name;
        m.LockDay=day;m.LockedPick=kind;m.Orders=orders;
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Fight(int day,int[] orders,int[] ids,string[] names,int[] kinds)
    {
        if(ids.Length>MaxPlayers || names.Length!=ids.Length || kinds.Length!=ids.Length)return;
        OnFight?.Invoke(day,orders,ids.Select((id,i)=>new Wager(id,names[i],kinds[i])).ToArray());
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Audience(int day,string json)=>OnAudience?.Invoke(day,json);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Pace(int day,int tick) => OnPace?.Invoke(day,tick);
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Order(int day,int kind,int item)=>RelayOrder(day,kind,item,Multiplayer.GetRemoteSenderId());
    void RelayOrder(int day,int kind,int item,int sender)
    {
        if(!Host || day!=clockDay || kind is <0 or >=8 || item<0 || item>=Battle.ItemKinds && item is not (Battle.GiftOrder or Battle.GoadOrder or Battle.MarkBig or Battle.MarkShort)) return;
        // A few ticks ahead of the clock, so no one has already played past it.
        Rpc(MethodName.Do,day,(int)clock+8,kind,item,sender);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Do(int day,int tick,int kind,int item,int sender) => OnDo?.Invoke(day,tick,kind,item,sender);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Edict(int day,int round,int rule)=>OnEdict?.Invoke(day,round,rule);
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void Go(int day,int round,int rule)=>OnGo?.Invoke(day,round,rule);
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

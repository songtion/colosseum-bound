using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using V=Godot.Vector2;

// One prediction per participant. The audience is independent of the player's purse.
// The host sends the same pre-score snapshot to every peer before locking the fight.
public partial class Game
{
    sealed record Tally(int Hit=0,int Total=0)
    {
        public Tally Add(bool hit)=>new(Hit+(hit?1:0),Total+1);
        public string Percent=>Total==0?"—":$"{Math.Round(100d*Hit/Total)}%";
    }
    sealed record Ticket(string Name,int Kind);
    sealed record Audience(bool Live,bool Scored,Ticket[] Picks,Dictionary<string,Tally> Records,string[] Pool=null);
    readonly Dictionary<string,Tally> viewerRecord=new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<int,Tally> peerRecord=new();
    Coop.Wager[] lockedBets=Array.Empty<Coop.Wager>();
    int localPeer;
    ViewerRoom room;
    bool viewerPanel,liveViewers,audienceLocked,viewerWaiting;
    float viewerPoll;
    string lastAudience;
    string RecordKey(string name)=>(liveViewers?"live/":"demo/")+name;
    Tally RecordOf(string name)=>viewerRecord.GetValueOrDefault(RecordKey(name)) ?? new Tally();
    bool GuestAudience=>CoopLive && !Coop.I.Host;
    void CloseViewerRoom()
    {
        viewerPanel=viewerWaiting=false;
        room?.Dispose();
        room=null;
    }
    void ResetAudienceSession()
    {
        CloseViewerRoom();
        peerRecord.Clear();viewerRecord.Clear();
        liveViewers=false;
        viewerPool=null;
    }
    string ViewerFixture=>run.Series?$"{run.CalendarDay}일 차 · {run.Bout}/{run.BoutsToday}경기":$"{run.CalendarDay}일 차";
    void OpenViewerDay()
    {
        viewerWaiting=RoyalIntro || GatePending;
        if(viewerWaiting)
        {
            room.WaitForGate(match.Day,RoyalIntro?"황제가 다음 경기의 규칙을 발표해. 잠시 후 지목이 열려.":
                RoyalNotice+"계약과 공용주를 정하고 있어. 곧 지목할 수 있어.",ViewerFixture);
            return;
        }
        room.Open(match.Day,match.Goal,match.Fighters.OrderBy(f=>f.Kind)
            .Select(f=>new ViewerRoom.Seat(f.Kind,f.Name,f.Job,Run.FormatOdds(run.OddsQuarters(f)))).ToArray(),AudienceConditions(),ViewerFixture);
    }
    void StartViewerRoom(bool loopback=false)
    {
        if(GuestAudience || room!=null || phase!=Phase.Betting || RoyalIntro || GatePending || audienceLocked)return;
        try
        {
            room=new ViewerRoom(loopback);
            OpenViewerDay();
            foreach(var key in viewerRecord.Keys.Where(k=>k.StartsWith("live/")).ToList())viewerRecord.Remove(key);
            liveViewers=true;viewerBets.Clear();viewerPoll=0;
            PublishAudience();
        }
        catch(Exception ex)
        {
            CloseViewerRoom();Say("참여방을 열 수 없어. 다른 방이 열려 있는지 확인해 줘.");
            GD.PushWarning(ex.Message);
        }
    }
    Audience CaptureAudience(bool wire=false)
    {
        var records=wire ? viewerBets.ToDictionary(b=>RecordKey(b.Id),b=>RecordOf(b.Id)) : viewerRecord;
        return new(liveViewers,viewerScored,viewerBets.Select(b=>new Ticket(b.Id,b.Pick.Kind)).ToArray(),
            records,wire?null:viewerPool?.ToArray());
    }
    void RestoreAudience(Audience data,bool wire=false)
    {
        if(data?.Picks==null || data.Records==null || data.Picks.Length>256 || data.Records.Count>1024)return;
        if(data.Picks.Any(t=>t==null || string.IsNullOrWhiteSpace(t.Name) || t.Name.Length>24 || t.Kind is <0 or >=8))return;
        liveViewers=data.Live;
        viewerScored=!wire && data.Scored && phase!=Phase.Betting;
        if(!wire && data.Pool is {Length:90} && data.Pool.All(n=>!string.IsNullOrWhiteSpace(n) && n.Length<=24)
            && data.Pool.Distinct(StringComparer.OrdinalIgnoreCase).Count()==90)viewerPool=data.Pool.ToList();
        foreach(var (key,r) in data.Records)
            if(r!=null && r.Hit>=0 && r.Total>=r.Hit && r.Total<10000000)viewerRecord[key]=r;
        SetPicks(data.Picks);
        if(!wire && phase==Phase.Betting && liveViewers && viewerBets.Count>0)audienceLocked=true;
    }
    void SetPicks(IEnumerable<Ticket> tickets)
    {
        var old=viewerBets.ToDictionary(b=>b.Id,StringComparer.OrdinalIgnoreCase);
        viewerBets.Clear();
        foreach(var t in tickets.DistinctBy(t=>t.Name,StringComparer.OrdinalIgnoreCase))
        {
            var pick=match.Fighters.Find(f=>f.Kind==t.Kind);
            if(pick==null)continue;
            viewerBets.Add(old.TryGetValue(t.Name,out var b) && b.Pick==pick ? b : new ViewerBet{Id=t.Name,Pick=pick});
        }
    }
    void PublishAudience()
    {
        if(!CoopLive || !Coop.I.Host)return;
        string json=JsonSerializer.Serialize(CaptureAudience(true));
        if(json==lastAudience)return;
        Coop.I.BroadcastViewers(match.Day,json);
        lastAudience=json;
    }
    void ReceiveAudience(int day,string json)
    {
        if(!GuestAudience || day!=match.Day || fightGo || json==null || json.Length>100000)return;
        try{RestoreAudience(JsonSerializer.Deserialize<Audience>(json),true);}
        catch(JsonException ex){GD.PushWarning(ex.Message);}
    }
    void PollRoom(bool close=false)
    {
        if(room!=null)SetPicks(room.Read(close).Select(b=>new Ticket(b.Name,b.Kind)));
        PublishAudience();
    }
    void LockAudience()
    {
        viewerPanel=false;audienceLocked=true;
        if(!GuestAudience)PollRoom(true);
    }
    void ScoreAudience()
    {
        if(viewerScored || phase!=Phase.Result)return;
        viewerScored=true;
        foreach(var b in viewerBets)viewerRecord[RecordKey(b.Id)]=RecordOf(b.Id).Add(b.Pick.Alive);
        foreach(var b in lockedBets)
            peerRecord[b.Id]=(peerRecord.GetValueOrDefault(b.Id) ?? new Tally()).Add(AlivePick(b.Kind));
        room?.Finish(match.Fighters.Where(f=>f.Alive).Select(f=>f.Kind).ToArray());
    }
    bool AlivePick(int kind)=>match.Fighters.Any(f=>f.Kind==kind && f.Alive);
    sealed class ViewerBet { public string Id; public Fighter Pick; public float Age; }
    readonly List<ViewerBet> viewerBets=new();
    readonly Random viewerRng=new();
    List<string> viewerPool;
    float viewerClock;
    int viewerGoal;
    bool viewerScored;
    static readonly string[] IdHead={"모래","철검","피바람","금화","야수","새벽","돌주먹","빚쟁이","관중석","콜로","검은방패","황소","붉은깃","늑대","전차","투구","흑표","사자굴","잿빛","도박꾼"};
    static readonly string[] IdTail={"러버","왕","팬","덕후","장인","귀신","냥","맨","대장","단골","요정","킹","충","형","누나","각"};
    static readonly string[] IdLatin={"gladi","sandy","ironfist","lucky","bloodbet","arena","nox","kkk","doge","rookie","maxbet","pit","roar","coin","duel"};

    void ResetViewers()
    {
        if(viewerPool==null)
        {
            var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while(ids.Count<90)
                ids.Add(viewerRng.Next(3)==0
                    ? IdLatin[viewerRng.Next(IdLatin.Length)]+"_"+viewerRng.Next(10,1000)
                    : IdHead[viewerRng.Next(IdHead.Length)]+IdTail[viewerRng.Next(IdTail.Length)]+(viewerRng.Next(2)==0?"":viewerRng.Next(1,100).ToString()));
            viewerPool=ids.ToList();
        }
        viewerBets.Clear();
        viewerScored=false;
        viewerPage=0;showEveryone=false;fanPage=0;fanKind=-1;
        lockedBets=Array.Empty<Coop.Wager>();
        viewerPanel=audienceLocked=false;
        viewerPoll=0;lastAudience=null;
        if(room!=null && phase==Phase.Betting)OpenViewerDay();
        viewerGoal=viewerRng.Next(34,61);
        viewerClock=.8f;
    }


    void TickViewers(float dt)
    {
        foreach(var b in viewerBets)b.Age+=dt;
        if(phase==Phase.Result){ScoreAudience();return;}
        if(phase!=Phase.Betting || RoyalIntro || GatePending || GuestAudience || audienceLocked)return;
        if(viewerWaiting && room!=null)OpenViewerDay();
        if((viewerPoll-=dt)<=0){viewerPoll=.25f;PollRoom();}
        if(liveViewers || viewerBets.Count>=viewerGoal || !streamerMode)return;
        if((viewerClock-=dt)>0)return;
        viewerClock=.08f+.22f*viewerRng.NextSingle();
        var open=match.Fighters.Where(f=>f.Alive && Arrived(f)).ToList();
        if(open.Count==0)return;
        // Short odds draw a bigger crowd, but every fighter gets some.
        var weight=open.Select(f=>.6f+8f/Math.Max(4,run.OddsQuarters(f))).ToList();
        float roll=viewerRng.NextSingle()*weight.Sum();
        int pick=0;
        while(pick<open.Count-1 && (roll-=weight[pick])>0)pick++;
        string id=viewerPool.Where(v=>viewerBets.All(b=>b.Id!=v)).OrderBy(_=>viewerRng.Next()).FirstOrDefault();
        if(id==null)return;
        viewerBets.Add(new ViewerBet{Id=id,Pick=open[pick]});
    }

}

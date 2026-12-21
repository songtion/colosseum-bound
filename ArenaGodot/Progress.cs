using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using V = Godot.Vector2;

public partial class Game
{
    // The replay includes collected items. In-flight throws have not reached the
    // simulation yet, so their trajectory and remaining time travel separately.
    sealed record Flight(float X,float Z,int Item,float Time,float StartX,float StartY,
        float StartZ=0,float Duration=0,float Scale=1,bool Fell=false);
    sealed record Progress(int Version, Run.State Contract, int Speed, bool Muted,
        Flight[] Flights, float X, float Z, float Yaw, float Pitch, Station Location, Audience Viewers=null, MatchRecap Recap=null);

    string savePath;
    Progress saved;
    Run restored;
    bool saveBroken;
    float saveClock;
    Phase lastPhase;
    string lastJson;
    bool Active => !title && run!=null && phase is not (Phase.Won or Phase.Lost);
    bool HasRecord => saved!=null || saveBroken;

    // Keep the best completed run separate from the disposable current contract.
    string ProfilePath=>coopRun && soloPath!=null?soloPath:savePath;
    string SeriesRecordPath=>ProfilePath+".best";
    int bestSeries;
    int SeriesGoal=>Math.Clamp(bestSeries+1,Run.FirstTarget,Run.SeriesDebts.Length);
    void ReadSeriesRecord()
    {
        bestSeries=0;
        if(!seriesTrial || !File.Exists(SeriesRecordPath))return;
        try
        {
            if(!int.TryParse(File.ReadAllText(SeriesRecordPath),out int n) ||
               n<Run.FirstTarget || n>Run.SeriesDebts.Length)throw new InvalidDataException();
            bestSeries=n;
        }
        catch(Exception ex){GD.PushWarning("연전 완주 기록을 읽지 못했습니다. "+ex.Message);}
    }
    bool FinishRecord()
    {
        if(phase==Phase.Won && run.Series && run.ContractCount>bestSeries)
        {
            try
            {
                // Retrying after an interrupted save can never advance two targets.
                string tmp=SeriesRecordPath+"."+System.Environment.ProcessId+".tmp";
                File.WriteAllText(tmp,run.ContractCount.ToString());
                File.Move(tmp,SeriesRecordPath,true);
                bestSeries=run.ContractCount;
            }
            catch(Exception ex)
            {
                GD.PushWarning("연전 완주 기록 저장 실패 "+ex.Message);
                Say("완주 기록 저장 실패. 디스크 공간과 권한을 확인하세요.");
                return false;
            }
        }
        return ArchiveRun() && Forget();
    }

    void ReadProgress()
    {
        saved=null;restored=null;lastJson=null;
        saveBroken=false;
        // Contracts from before the card and stake rules stay on disk untouched
        // under their old names. Their economy cannot continue under these rules.
        string origin=savePath;
        bool importing=seriesTrial && !IsCheck && !coopRun && !File.Exists(origin)
            && !File.Exists(savePath+".imported") && !File.Exists(SeriesRecordPath);
        if(importing)origin=ProjectSettings.GlobalizePath("user://contract-v8.json");
        if(!File.Exists(origin))return;
        try
        {
            if(new FileInfo(origin).Length>4_000_000)throw new InvalidDataException();
            var json=File.ReadAllText(origin);
            var p=JsonSerializer.Deserialize<Progress>(json);
            if(p==null || p.Version!=8 || p.Speed is not (1 or 2 or 4) ||
               p.Flights is null or { Length:>8192 } || !Enum.IsDefined(p.Location) ||
               !float.IsFinite(p.X+p.Z+p.Yaw+p.Pitch) || !ValidHallPosition(p.X,p.Z) || Math.Abs(p.Pitch)>1.2f ||
               p.Flights.Any(f=>f==null || f.Item<0 || f.Item>=Run.Items.Length || f.Time<0 || f.Time>(Run.ItemMode[f.Item]==1?16:8) ||
                   !float.IsFinite(f.Time+f.X+f.Z+f.StartX+f.StartY+f.StartZ+f.Duration+f.Scale) ||
                   Math.Abs(f.X)>34 || Math.Abs(f.Z)>34 ||
                   f.Duration is <.1f or >2 || f.Scale is <=0 or >16 ||
                   Math.Abs(f.StartX)+Math.Abs(f.StartY)+Math.Abs(f.StartZ)>70))
                throw new InvalidDataException();
            restored=Run.Restore(p.Contract);
            if(importing)
            {
                // Keep the original save intact. A locked wager finishes before conversion.
                restored.UpgradeSolo(SeriesGoal);
                p=p with {Contract=restored.Capture()};
                json=JsonSerializer.Serialize(p);
                File.WriteAllText(savePath+".tmp",json);
                File.Move(savePath+".tmp",savePath);
                File.WriteAllText(savePath+".imported","contract-v8");
            }
            saved=p;lastJson=json;
            if(!IsCheck)sound.Muted=p.Muted;
        }
        catch(Exception ex)
        {
            // Corrupt or unknown data stays intact until the player confirms a replacement.
            saveBroken=true;
            GD.PushWarning("계약 저장 파일을 읽지 못했습니다. "+ex.Message);
        }
    }
    Progress Snapshot()
    {
        bool inHall=phase==Phase.Shop;
        var moving=phase==Phase.Fight
            ? shots.Select(s=>new Flight(s.Pos.X,s.Pos.Y,s.Item,s.Time,s.From.X,s.From.Y,s.From.Z,s.Duration,s.Scale,s.Fell)).ToArray()
            : Array.Empty<Flight>();
        return new(8,run.Capture(),speed,sound.Muted,moving,inHall?feet.X:0,inHall?feet.Z:0,
            inHall?yaw:0,inHall?pitch:0,inHall ? station:Station.Walk,CaptureAudience(),SaveRecap());
    }
    bool SaveNow()
    {
        if(!Active)return true;
        saveClock=0;lastPhase=phase;
        try
        {
            var json=JsonSerializer.Serialize(Snapshot());
            if(json==lastJson && File.Exists(savePath))return true;
            string temporary=savePath+"."+System.Environment.ProcessId+".tmp";
            File.WriteAllText(temporary,json);
            File.Move(temporary,savePath,true);
            lastJson=json;
            return true;
        }
        catch(Exception ex)
        {
            GD.PushWarning("저장 실패 "+ex.Message);
            Say("저장할 수 없습니다. 디스크 공간과 권한을 확인하세요.");
            return false;
        }
    }
    bool Forget()
    {
        try
        {
            File.Delete(savePath);
            saved=null;restored=null;lastJson=null;saveBroken=false;
            return true;
        }
        catch(Exception ex)
        {
            GD.PushWarning("초기화 실패 "+ex.Message);
            Say("기록 초기화 실패");
            return false;
        }
    }
    void AutoSave(float dt)
    {
        if(run==null || title)return;
        if(!Active)
        {
            if(phase!=lastPhase && FinishRecord())lastPhase=phase;
            return;
        }
        saveClock+=dt;
        if(phase!=lastPhase || saveClock>=1)SaveNow();
    }
    void LoadContract()
    {
        if(restored==null || saved==null)return;
        var data=saved;
        title=false;pauseMenu=false;
        run=restored;
        restored=null;saved=null;
        // Combat runs at one speed now; older saves may still carry ×2 or ×4.
        speed=1;
        BindRun();
        RestoreRecap(data.Recap);
        RestoreAudience(data.Viewers);
        if(phase==Phase.Result)ScoreAudience();
        foreach(var f in match.Fighters.Where(f=>!f.Alive))
        {
            actors[f.Kind].Death=1;
            actors[f.Kind].Show(phase is Phase.Fight or Phase.Result && !f.Fallen);
        }
        if(phase==Phase.Fight)
        {
            foreach(var p in data.Flights)
                SpawnShot(new Shot{Pos=new(p.X,p.Z),Item=p.Item,Time=p.Time,
                    From=new Vector3(p.StartX,p.StartY,p.StartZ),Duration=p.Duration,Scale=p.Scale,Fell=p.Fell});
            // Let the player locate their bets before the first live frame.
            paused=true;
        }
        if(phase==Phase.Result)resultTime=1;
        if(phase==Phase.Shop)
        {
            arena.Visible=false;
            foreach(var a in actors)a.Show(false);
            EnterHall();
            // Old saves may be behind the gate before the first renewal.
            // Conversations always require fresh input, even on a reload.
            if(data.X<=5.2f || run.Unlocked(0))
            {
                feet=new(data.X,0,data.Z);yaw=data.Yaw;pitch=data.Pitch;
                PlaceCamera();
                if(data.Location is >Station.Walk and <Station.Jail && Nearest()==data.Location)EnterStation();
            }
        }
        int income=run.Actions+run.Survival;
        if(income>0)Pour(income);
        lastPhase=phase;saveClock=0;
        sound.Play(phase==Phase.Shop?"shop":"select");
    }
}

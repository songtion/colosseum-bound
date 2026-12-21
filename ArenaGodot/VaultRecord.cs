using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;

public partial class Game
{
    sealed record VaultData
    {
        public int Best {get;init;}
        public int Wallet {get;init;}=-1;
        public int[] Deck {get;init;}=Array.Empty<int>();
        public Run.DeathMask[] Wall {get;init;}=new Run.DeathMask[3];
        public Run.DeathMask[] Casts {get;init;}=Array.Empty<Run.DeathMask>();
        public int Selected {get;init;}=-1;
        public Run.Forgery Paper {get;init;}
        public bool Free {get;init;}
    }
    VaultData vault=new();
    bool vaultError;
    Run filedRun;
    string VaultFile=>ProfilePath+".vault";
    void ReadVault()
    {
        vault=new();vaultError=false;filedRun=null;
        if(!seriesTrial || !File.Exists(VaultFile))return;
        try
        {
            if(new FileInfo(VaultFile).Length>1000000)throw new InvalidDataException();
            var data=JsonSerializer.Deserialize<VaultData>(File.ReadAllText(VaultFile));
            if(data==null || data.Best is <5 or >8 || data.Wallet< -1 || data.Wallet>=Run.Traits.Length ||
               data.Deck==null || data.Deck.Length>Run.MaxRack || data.Deck.Any(i=>i<0 || i>=Run.Traits.Length) ||
               data.Wall is not {Length:3} || data.Wall.Any(m=>m is {Valid:false}) ||
               data.Casts is not {Length:<=128} || data.Casts.Any(m=>m is not {Valid:true}) ||
               data.Selected is < -1 or >2 || data.Selected>=0 && data.Wall[data.Selected]==null ||
               !Enum.IsDefined(data.Paper))throw new InvalidDataException();
            vault=data;
            bestSeries=Math.Max(bestSeries,data.Best);
        }
        catch(Exception ex)
        {
            vaultError=true;
            GD.PushWarning("금고 기록 오류 "+ex.Message);
        }
    }
    bool WriteVault(VaultData data)
    {
        if(vaultError)return false;
        try
        {
            string path=VaultFile+"."+System.Environment.ProcessId+".tmp";
            File.WriteAllText(path,JsonSerializer.Serialize(data));
            File.Move(path,VaultFile,true);
            vault=data;
            return true;
        }
        catch(Exception ex)
        {
            GD.PushWarning("금고 저장 실패 "+ex.Message);
            Say("금고 저장 실패. 디스크 공간을 확인해 줘.");
            return false;
        }
    }
    Run.DeathMask[] CastsNow()=>!title && run?.Series==true && run.Fallen.Count>0
        ?run.Fallen.OrderByDescending(m=>m.Gold).ThenByDescending(m=>m.Kills).ToArray():vault.Casts;
    static Run.DeathMask[] FillWall(Run.DeathMask[] current,Run.DeathMask[] candidates)
    {
        var wall=(Run.DeathMask[])current.Clone();
        foreach(var cast in candidates)
        {
            int free=Array.IndexOf(wall,null);
            if(free<0)break;
            if(!wall.Any(m=>m?.Face==cast.Face))wall[free]=cast;
        }
        return wall;
    }
    bool ArchiveRun()
    {
        if(run==filedRun || !run.Series || bestSeries<5 || vaultError)return true;
        var data=vault with {Best=bestSeries};
        if(phase==Phase.Won)data=data with {Deck=run.Cards.ToArray()};
        if(bestSeries>=6 && run.Fallen.Count>0)
        {
            var casts=CastsNow();
            data=data with {Casts=casts,Wall=FillWall(data.Wall,casts)};
        }
        if(!WriteVault(data))return false;
        filedRun=run;
        return true;
    }
    void PrepareLegacy()
    {
        run.BeginSeries(SeriesGoal);
        run.TakeHeirlooms(bestSeries>=5?vault.Wallet:-1,
            bestSeries>=6 && vault.Selected>=0?vault.Wall[vault.Selected].Face:null,
            bestSeries>=7?vault.Paper:Run.Forgery.None,bestSeries>=8);
    }
}

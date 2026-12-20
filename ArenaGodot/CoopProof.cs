using Godot;
using System;
using System.Linq;

// Co-op smoke test: run one copy with --coop-bot=host and one with --coop-bot=join.
// Both play two days on their own, lend once and print each fight's ending to compare.
public partial class Game
{
    string coopBot;
    float botClock;
    int botDay, botLent, botThrow;
    Phase botPhase=(Phase)(-1);
    internal void CoopBot(float dt)
    {
        coopBot??=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--coop-bot="))?[11..] ?? "";
        if(coopBot.StartsWith("shot:"))
        {
            // Lobby screenshot: host a room and save what the screen shows.
            botClock+=dt;
            if(botClock>1.5f && !lobby){OpenLobby();Coop.I.HostRoom("방장");}
            if(botClock>3.5f){GetViewport().GetTexture().GetImage().SavePng(coopBot[5..]);GetTree().Quit();}
            return;
        }
        if(coopBot.Length==0)return;
        var c=Coop.I;
        botClock+=dt;
        if(title && !coopRun)
        {
            if(!lobby){OpenLobby();botClock=0;}
            if(!c.Online && !c.Connecting && botClock>.5f)
            {
                botClock=-3;
                GD.Print("COOP "+(coopBot=="host"?c.HostRoom("방장봇"):c.Join("127.0.0.1","손님봇"))??"connecting");
            }
            if(coopBot=="host" && c.Online && c.Mates.Count>0 && botClock>1)c.Start();
            if(botClock>60){GD.Print("COOP FAIL no start");GetTree().Quit(1);}
            return;
        }
        if(run==null)return;
        if(phase!=botPhase)
        {
            if(botPhase==Phase.Fight)
                GD.Print($"COOP {coopBot} day={match.Day} tick={match.CurrentTick} alive="+
                    string.Join(",",match.Fighters.Where(f=>f.Alive).Select(f=>f.Kind+":"+f.Hp))+$" gold={run.Gold}");
            botPhase=phase;botClock=0;
        }
        loanNote=false;
        switch(phase)
        {
            case Phase.Betting:
                if(match.Day>=3){GD.Print($"COOP {coopBot} DONE gold={run.Gold} owed={string.Join(",",c.Owed.Select(p=>p.Key+":"+p.Value))}");GetTree().Quit();return;}
                if(botClock>1 && run.Bets.Count==0)
                {
                    var f=match.Fighters.Where(g=>g.Alive).ElementAt(coopBot=="host"?0:1);
                    run.Bet(f);Primary();
                }
                break;
            case Phase.Fight:
                // Thrown goods landing mid-fight: both sides must see them on the same tick.
                if(botLent>=0 && fightGo && botClock>(coopBot=="host"?4:6) && run.Pick is {Alive:true} p && botThrow!=match.Day)
                {
                    botThrow=match.Day;
                    match.Give(p,coopBot=="host"?1:13);
                }
                break;
            case Phase.Result:
                if(botClock>3)Primary();
                break;
            case Phase.Shop:
                if(coopBot=="join" && botLent<match.Day && botClock>1 && c.Mates.TryGetValue(1,out var h) && h.Hall)
                {
                    botLent=match.Day;
                    if(run.CoopSend(10)){c.Send(1,10);GD.Print($"COOP join lent 10 gold={run.Gold}");}
                }
                if(botClock>2.5f && station!=Station.Exit){station=Station.Exit;coopReady=true;}
                if(botClock>40){GD.Print("COOP FAIL stuck at gate");GetTree().Quit(1);}
                break;
            case Phase.Lost: case Phase.Won:
                GD.Print($"COOP {coopBot} ended {phase}");GetTree().Quit();break;
        }
        if(botDay!=match.Day){botDay=match.Day;}
    }
}

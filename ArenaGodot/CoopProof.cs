using Godot;
using System;
using System.Linq;

// Co-op smoke test: run one copy with --coop-bot=host and one with --coop-bot=join.
// Both play two days on their own, lend once and print each fight's ending to compare.
public partial class Game
{
    string coopBot;
    float botClock;
    string coopReport;
    bool roomStarted;
    int lastBetImage, lastResultImage;
    void BotImage(string part)
    {
        if(coopReport==null || DisplayServer.GetName()=="headless")return;
        using var screen=GetViewport().GetTexture().GetImage();
        screen.SavePng(System.IO.Path.Combine(coopReport,$"{coopBot}-{match.Day}-{part}.png"));
    }
    int botDay, botLent, botThrow;
    int botPollImage, botDecision;
    bool TestDrinks=>coopBot is "host" or "join" && OS.GetCmdlineUserArgs().Contains("--coop-drinks");
    void SeedBottleBot()
    {
        if(TestDrinks && match.Day<=2 && run.Pocket.Count==0)
            run.Pocket.Add(match.OpeningGoal==1?Run.Truce:Run.Bomb);
    }
    bool CheckBotVote()
    {
        if(GatePending)
        {
            if(TestDrinks && match.Day<=2)
            {
                if(gateReceived && !offerSent && proposal==null && botClock>.6f)OfferBottle(0);
                if(proposal is {} p)
                {
                    ulong elapsed=Time.GetTicksMsec()-p.Start;
                    if(elapsed>400 && botPollImage!=match.Day){BotImage("poll");botPollImage=match.Day;}
                    // Approve the first proposal and let the second expire tied.
                    if(elapsed>900 && match.Day==1 && voted==null)Vote(true);
                }
            }
            if(botClock>35){GD.PrintErr("COOP FAIL gate timeout");GetTree().Quit(1);}
            return true;
        }
        if(botDecision==match.Day)return false;
        botDecision=match.Day;botClock=0;
        if(!TestDrinks || match.Day>2)return false;
        bool first=match.Day==1,used=first && proposal?.Owner==Coop.I.Me;
        if(proposal==null || run.Drinks!=(used?1:0) || run.Pocket.Count!=(used?0:1) ||
            match.Goal!=match.OpeningGoal-(first?1:0) || run.BottleReward!=(first?5:0) || viewerBets.Count!=0)
        {GD.PrintErr("COOP FAIL bottle resolution");GetTree().Quit(1);return true;}
        GD.Print($"BOTTLE {coopBot} day={match.Day} owner={proposal.Name} drinks={run.Drinks} goal={match.Goal} reward={run.BottleReward}");
        return false;
    }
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
        if(coopReport==null && OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--coop-report=")) is {} arg)
        {
            coopReport=arg["--coop-report=".Length..];
            System.IO.Directory.CreateDirectory(coopReport);
        }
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
        if(loanNote)TakeLoan();
        if(phase==Phase.Betting && !arena.Visible){GD.PrintErr("COOP FAIL missing arena");GetTree().Quit(1);return;}
        switch(phase)
        {
            case Phase.Betting:
                if(match.Day>=3){GD.Print($"COOP {coopBot} DONE gold={run.Gold} owed={string.Join(",",c.Owed.Select(p=>p.Key+":"+p.Value))}");GetTree().Quit();return;}
                if(CheckBotVote())return;
                if(coopReport!=null && coopBot=="host" && !roomStarted)
                {
                    roomStarted=true;
                    StartViewerRoom(true);
                    if(room==null){GD.PrintErr("COOP FAIL room");GetTree().Quit(1);return;}
                    System.IO.File.WriteAllText(System.IO.Path.Combine(coopReport,"local.url.txt"),room.Url);
                }
                if(coopReport!=null && lastBetImage<match.Day && botClock>4)
                {lastBetImage=match.Day;BotImage("bets");}
                if(botClock>(coopReport==null?1:coopBot=="host"?6:5) && run.Bets.Count==0)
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
                if(TestDrinks && run.BottlePaid!=(run.Pick.Alive?run.BottleReward:0))
                {GD.PrintErr("COOP FAIL bottle payout");GetTree().Quit(1);return;}
                if(lastResultImage<match.Day && botClock>(coopBot=="host"?3.55f:2.2f))
                {
                    lastResultImage=match.Day;
                    if(!viewerScored || lockedBets.Length<2 || lockedBets.Any(b=>!peerRecord.TryGetValue(b.Id,out var r) || r.Total!=match.Day))
                    {GD.PrintErr("COOP FAIL missing result");GetTree().Quit(1);return;}
                    GD.Print("SCORES day="+match.Day+" peers="+string.Join(",",lockedBets.Select(b=>b.Name+"/"+b.Kind+"/"+peerRecord[b.Id].Percent))
                        +" viewers="+string.Join(",",viewerBets.Select(b=>b.Id+"/"+b.Pick.Kind+"/"+RecordOf(b.Id).Percent)));
                    BotImage("results");
                }
                if(botClock>(coopBot=="join"?2.5f:3.8f))Primary();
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

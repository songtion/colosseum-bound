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
    int botGiftStep;
    // Exercise both input layers. The guest can prepare the free item as
    // soon as its bet is locked, but only a fresh press after Fight may fire.
    void CheckBotOpening()
    {
        if(!TestSides || coopBot!="join" || match.Day!=1 || botGiftStep==4)return;
        void Send(InputEvent ev)
        {
            using(ev)if(!CoopInput(ev))HandlePlayInput(ev);
        }
        void Left(bool down)=>Send(new InputEventMouseButton
            {ButtonIndex=MouseButton.Left,Pressed=down,Position=new Vector2(1530,505)});
        int gift=run.FirstGift;
        switch(botGiftStep)
        {
            case 0:
                Verify(CoopLive && phase==Phase.Fight && !fightGo && run.GiftOnLoan && run.ItemSlot(0)==gift,
                    "COOP FAIL missing opening slot");
                Send(new InputEventKey{Keycode=Key.Key1,Pressed=true});
                Verify(aim==gift && hand.Visible && !charging,"COOP FAIL hotkey while waiting");
                Left(true);
                Verify(!charging,"COOP FAIL pre-match charge");
                Left(false);
                Verify(aim==gift && run.Inventory[gift]==1 && shots.Count==0,"COOP FAIL pre-match throw");
                botGiftStep++;
                break;
            case 1 when fightGo:
                Left(true);
                Verify(charging && aim==gift && run.Inventory[gift]==1,"COOP FAIL opening charge");
                botGiftStep++;
                break;
            case 2:
                Verify(charging && startTime>.25f,"COOP FAIL late opening charge");
                if(charge<.12f)break;
                Left(false);
                Verify(!charging && shots.Count==1 && shots[0].Item==gift && run.Inventory[gift]==0,
                    "COOP FAIL opening release");
                botGiftStep++;
                break;
            case 3:
                Verify(startTime>.25f && shots.Count==1 && shots[0].Time>0 && shots[0].Model.Position!=shots[0].From,
                    "COOP FAIL frozen opening flight");
                GD.Print($"OPENING THROW OK {coopBot} held while waiting, blocked early, launched once, first frame={shots[0].Time:F4}s tick={match.CurrentTick}");
                botGiftStep++;
                break;
        }
    }
    int sideRequestDay,sideResolvedDay,sideOpenDay,botPrice,botRenewDay;
    bool TestSides=>coopBot is "host" or "join" && OS.GetCmdlineUserArgs().Contains("--coop-sides");
    bool CheckBotDeal()
    {
        if(!TestSides || sideResolvedDay==match.Day)return false;
        int day=match.Day;
        if(botClock>32){GD.PrintErr("COOP FAIL side vote timeout");GetTree().Quit(1);return true;}
        if(botRenewDay!=day)
        {
            botRenewDay=day;
            if(day==1 && (run.SideAvailable || Enumerable.Range(0,5).Any(run.Unlocked)))
            {GD.PrintErr("COOP FAIL early unlock");GetTree().Quit(1);return true;}
            // The guest is one pact ahead of the host. Only their common
            // fourth renewal can ring the bell, and the host requires beasts.
            int wanted=Math.Min(5,day-(coopBot=="host"?1:0));
            if(run.Round<wanted && !run.BotRenew(coopBot=="host" && wanted==4) ||
                run.Round!=wanted || Enumerable.Range(0,5).Any(i=>run.Unlocked(i)!=(wanted>i)))
            {GD.PrintErr("COOP FAIL personal unlock order");GetTree().Quit(1);return true;}
        }
        if(day>=3)
        {
            if(day>=5 && run.PendingRoyal==0)return true;
            if(day<5 && run.PendingRoyal!=0 || day==5 && run.PendingRoyal!=3 || !run.SideAvailable)
            {GD.PrintErr("COOP FAIL renewal decree");GetTree().Quit(1);return true;}
            GD.Print($"CALENDAR {coopBot} day={day} round={run.Round} reserved={run.PendingRoyal} oath={run.Sworn(Run.Oath.BeastNight)}");
            sideResolvedDay=day;
            return false;
        }
        if(dealVote is {Opened:true} v)
        {
            ulong elapsed=Time.GetTicksMsec()-v.Start;
            if(elapsed>350 && sideOpenDay!=day){BotImage("cellar");sideOpenDay=day;}
            if(elapsed>700 && !v.Mine && day==1 && v.Vote==null)
                HandlePlayInput(new InputEventKey{Pressed=true,Keycode=Key.Y});
            return true;
        }
        if(SideVotePending)return true;
        bool propose=coopBot==(day==1?"join":"host");
        if(sideOpenDay==day)
        {
            bool ok=day==1?run.BribeKind>=0 && (run.Side.Accepted?.Kind==Run.SideKind.Bribe)==propose
                : run.BribeKind<0 && run.SideAvailable;
            if(!ok || propose && run.Gold!=botPrice-(day==1?10:0))
            {GD.PrintErr("COOP FAIL side resolution");GetTree().Quit(1);return true;}
            GD.Print($"SIDE {coopBot} day={day} bribe={run.BribeKind} target={run.BribeTarget} accepted={run.Side.Accepted?.Kind}");
            sideResolvedDay=day;
            return false;
        }
        if(propose && sideRequestDay!=day && botClock>1.8f && Coop.I.Mates.Values.All(m=>m.Hall && m.Day==day))
        {
            sideRequestDay=day;
            botPrice=run.Gold;
            run.BotBribe();
            feet=new Vector3(12,0,3.25f);yaw=-Mathf.Pi/2;
            TickSideRooms(0);
            LookSide(0);
            if(deal==null){GD.PrintErr("COOP FAIL missing prisoner");GetTree().Quit(1);return true;}
            dealArg=DealChoices().First();
            for(int k=0;k<2 && !SideVotePending;k++)
                HandlePlayInput(new InputEventKey{Pressed=true,Keycode=Key.Enter});
        }
        return true;
    }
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
            if(TestSides && match.Day>=3 && gateReceived && !offerSent)OfferBottle(-1);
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
                if(TestSides && match.Day==2 && (match.Royal!=0 || match.Bribed<0))
                {GD.PrintErr("COOP FAIL missing bribe");GetTree().Quit(1);return;}
                if(TestSides && (match.Day<6 && match.Royal!=0 || match.Day==6 && match.Royal!=3 ||
                    match.Day==7 && (match.Royal==0 || run.Rings!=2)))
                {GD.PrintErr("COOP FAIL shared renewal ruling");GetTree().Quit(1);return;}
                bool seriesProbe=OS.GetCmdlineUserArgs().Contains("--coop-series");
                if(seriesProbe && (run.Stake!=Math.Min(run.Gold,run.DefaultStake) || run.BoutsToday!=2 || !run.Series))
                {GD.PrintErr("COOP FAIL series rules");GetTree().Quit(1);return;}
                if(seriesProbe && match.Day==1 && run.Cards.Count==0)
                {
                    foreach(int id in coopBot=="host"?new[]{Run.Image,Run.Accelerate,Run.Spellblade,Run.Addiction}:new[]{Run.Steel,Run.Resolve,Run.Addiction})
                    {run.Cards.Add(id);run.CardLevels.Add(1);run.Brands.Add(-1);}
                }
                if(seriesProbe?run.CalendarDay>1:match.Day>=(TestSides?7:3))
                {
                    if(TestSides && (RoyalIntro || CheckBotVote() || botClock<1))return;
                    GD.Print($"COOP {coopBot} DONE day={match.Day} royal={match.Royal} gold={run.Gold} owed={string.Join(",",c.Owed.Select(p=>p.Key+":"+p.Value))}");
                    GetTree().Quit();return;
                }
                if(RoyalIntro || CheckBotVote())return;
                if(seriesProbe && botClock==0)GD.Print($"SERIES day={run.CalendarDay} match={run.Bout}/{run.BoutsToday} stake={run.Stake}");
                if(coopReport!=null && coopBot=="host" && !roomStarted)
                {
                    roomStarted=true;
                    StartViewerRoom(true);
                    if(TestSides)streamerMode=true;
                    if(room==null){GD.PrintErr("COOP FAIL room");GetTree().Quit(1);return;}
                    System.IO.File.WriteAllText(System.IO.Path.Combine(coopReport,"local.url.txt"),room.Url);
                }
                if(coopReport!=null && lastBetImage<match.Day && botClock>4)
                {lastBetImage=match.Day;BotImage("bets");}
                if(botClock>(coopReport==null?1:coopBot=="host"?6:5) && run.Bets.Count==0)
                {
                    var f=match.Fighters.Where(g=>g.Alive).ElementAt(coopBot=="host"?0:1);
                    run.Bet(f);Primary();
                    CheckBotOpening();
                }
                break;
            case Phase.Fight:
                CheckBotOpening();
                // Thrown goods landing mid-fight: both sides must see them on the same tick.
                if(botLent>=0 && fightGo && botClock>(coopBot=="host"?4:6) && run.Pick is {Alive:true} p && botThrow!=match.Day)
                {
                    botThrow=match.Day;
                    match.Give(p,TestSides && coopBot=="host"?Battle.RelicStart+6:coopBot=="host"?1:13);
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
                if(CheckBotDeal())return;
                if(botClock>2.5f && station!=Station.Exit){station=Station.Exit;coopReady=true;}
                if(botClock>40){GD.Print("COOP FAIL stuck at gate");GetTree().Quit(1);}
                break;
            case Phase.Lost: case Phase.Won:
                GD.Print($"COOP {coopBot} ended {phase}");GetTree().Quit();break;
        }
        if(botDay!=match.Day){botDay=match.Day;}
    }
}

// Deterministic fixtures for --coop-sides. The host alone signs the beast
// clause so both clients must receive the same override from the host.
public sealed partial class Run
{
    internal void BotBribe()
    {
        var f=Match.Fighters.First(x=>x.Alive);
        Side=Side with {Left=new Proposal(0,SideKind.Bribe,f.Kind,Fee:Tariff,Name:f.Name)};
    }
    internal bool BotRenew(bool beasts)
    {
        if(beasts)Clause=BeastNight;
        return CoopReceive(Due) && Repay() && Renew(RewardDays>=2 && BonusNeedsExchange?-2:-1);
    }
}

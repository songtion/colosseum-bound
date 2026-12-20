using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NV=System.Numerics.Vector2;

// Proof mode "items": every sponsor item thrown the way a player throws it
// (at the pick, at empty sand, and during a frenzy), and every pocket good
// used from the pocket before a match, each followed by a save and a restore.
// Prints one line per case for the report.
public partial class Game
{
    int itemCase=-1;
    readonly List<string> itemLog=new();
    readonly List<string> caseEvents=new();
    int pickupsBefore, hypeBefore, frenzyBefore;
    float caseClock;
    static readonly MethodInfo IgniteMethod=typeof(Run).GetMethod("Ignite",BindingFlags.NonPublic|BindingFlags.Instance);

    int ItemCases=>Run.Items.Length*3;
    int GoodCases=>Run.Goods.Length;

    void Hook()
    {
        var events=run.OnEvent;
        run.OnEvent=(a,b,k,v)=>{caseEvents.Add(k+(v!=0?":"+v:""));events?.Invoke(a,b,k,v);};
    }

    void BeginCase(int c)
    {
        itemCase=c;caseEvents.Clear();caseClock=0;firstDead=-1;
        title=false;loanNote=false;help=false;paused=false;
        ClearThrows();
        int seed=7100+c;
        if(c>=ItemCases+GoodCases)return;
        if(c<ItemCases)
        {
            int item=c/3;
            var inv=new int[Run.Items.Length];inv[item]=1;
            run=Run.Restore(new Run(seed).Capture() with {Gold=300,Inventory=inv});
        }
        else
        {
            int good=c-ItemCases;
            run=Run.Restore(new Run(seed).Capture() with
                {Gold=300,Cards=new[]{23,33,50,57},CardLevels=new[]{1,1,1,1},Brands=null,Pocket=new[]{good},
                 Fingers=good is Run.Painkiller or Run.FingerJar?1:0,Oaths=good==Run.Truce?(int)Run.Oath.Bloodbath:0});
        }
        BindRun();Hook();
        foreach(var f in match.Fighters)actors[f.Kind].Reset(f);
        if(c<ItemCases || !Run.SharedBottle(c-ItemCases))
            run.Bet(match.Fighters.OrderByDescending(f=>f.Power).First());
        GD.Print($"CASE {c} begin");
    }

    NV EmptySand()
    {
        NV best=NV.Zero;float far=-1;
        for(float x=-5;x<=5;x+=.5f)for(float y=-3.5f;y<=3.5f;y+=.5f)
        {
            var p=new NV(x,y);
            if((p/Battle.ArenaBounds).LengthSquared()>.55f)continue;
            float d=match.Fighters.Where(f=>f.Alive).Min(f=>NV.Distance(f.Pos,p));
            if(match.Monster is {Alive:true} m)d=Math.Min(d,NV.Distance(m.Pos,p));
            if(d>far){far=d;best=p;}
        }
        return best;
    }

    void CheckItems()
    {
        caseClock+=.016667f;
        if(run!=null && firstDead<0 && phase==Phase.Fight)foreach(var f in match.Fighters)if(!f.Alive){firstDead=f.Kind;break;}
        if(itemCase<0){BeginCase(int.TryParse(System.Environment.GetEnvironmentVariable("ITEM_START"),out int first)?first:0);step=0;return;}
        int c=itemCase;
        if(c>=ItemCases+GoodCases)
        {
            foreach(var line in itemLog)GD.Print(line);
            GD.Print("ITEMS DONE");GetTree().Quit();return;
        }
        if(c<ItemCases)ItemCaseStep(c/3,c%3);
        else GoodCaseStep(c-ItemCases);
    }

    void NextCase(string line)
    {
        itemLog.Add(line);
        GD.Print(line);
        BeginCase(itemCase+1);step=0;
    }

    void ItemCaseStep(int item,int variant)
    {
        string name=Run.Items[item];
        // ITEM_SHOTS=1: only the plain throw of each item, with a screenshot of its effect.
        bool shots1=System.Environment.GetEnvironmentVariable("ITEM_SHOTS")=="1";
        if(shots1 && variant!=0){NextCase($"ITEM {item} skip");return;}
        if(shots1 && step==2 && !itemSnapped && (itemBlasts.Count>0 && itemBlasts[0].Age>.35f || caseClock>1.9f))
        {
            itemSnapped=true;
            cam.Fov=Mathf.Max(30,cam.Fov);
            SnapshotView($"item-{item:00}");
        }
        if(step!=2)itemSnapped=false;
        switch(step)
        {
            case 0 when caseClock>.2f:
                Primary();speed=1;
                if(phase!=Phase.Fight){NextCase($"ITEM {item} {name} v{variant} FAIL no fight");return;}
                step++;break;
            case 1 when match.Time>2.5f:
                if(variant==2)
                {
                    IgniteMethod.Invoke(run,null);
                    if(!run.Frenzy){NextCase($"ITEM {item} {name} v{variant} FAIL frenzy did not start");return;}
                }
                pickupsBefore=run.Capture().Battle.Pickups?.Length??0;
                hypeBefore=run.Hype;frenzyBefore=run.FrenzyUntil;
                var pick=run.Pick;
                var target=variant==1?EmptySand():pick.Pos;
                caseEvents.Clear();
                Supply(0);
                if(aim!=item){NextCase($"ITEM {item} {name} v{variant} FAIL not in hand (aim {aim})");return;}
                mouse=Screen(target);
                Click();UpdateHand(.62f);ReleaseThrow();
                if(run.Inventory[item]!=0 || shots.Count!=1){NextCase($"ITEM {item} {name} v{variant} FAIL inventory {run.Inventory[item]} shots {shots.Count}");return;}
                if(!SaveNow()){NextCase($"ITEM {item} {name} v{variant} FAIL save in flight");return;}
                step++;caseClock=0;break;
            case 2 when (shots.Count==0 || caseClock>8) && (itemSnapped || !shots1):
            {
                var s=run.Capture();
                int after=s.Battle.Pickups?.Length??0;
                string given=after>pickupsBefore?string.Join(",",s.Battle.Pickups.Skip(pickupsBefore).Select(p=>match.Fighters.First(f=>f.Kind==p.Kind).Name+(p.Kind==run.Pick.Kind?"(내 선수)":""))):"없음";
                string restore;
                try{Run.Restore(System.Text.Json.JsonSerializer.Deserialize<Run.State>(System.Text.Json.JsonSerializer.Serialize(s)));restore="ok";}
                catch(Exception e){restore="FAIL "+e.Message;}
                string ev=string.Join(" ",caseEvents.Distinct().Take(8));
                NextCase($"ITEM {item} {name} v{variant} shots={shots.Count} given={given} hype {hypeBefore}->{run.Hype} frenzy={(run.Frenzy?"on":"off")} inv={run.Inventory[item]} restore={restore} events=[{ev}]");
                break;
            }
        }
    }

    bool itemSnapped;
    int firstDead=-1;
    int goalBefore, tierBefore, oddsBefore, levelBefore, cardsBefore;
    readonly List<string> hazardsSeen=new();
    void GoodCaseStep(int good)
    {
        string name=Run.Goods[good].Name;
        switch(step)
        {
            case 0 when caseClock>.2f:
            {
                goalBefore=match.Goal;oddsBefore=run.OddsQuarters(run.Pick??match.Fighters.OrderByDescending(f=>f.Power).First());
                levelBefore=run.CardLevels[0];cardsBefore=run.Cards.Count;
                hazardsSeen.Clear();
                var hazard=run.OnHazard;
                run.OnHazard=(h,strike)=>{if(strike)hazardsSeen.Add(h.Name);hazard?.Invoke(h,strike);};
                bool card=Run.Goods[good].Card;
                if(Run.SharedBottle(good)){OfferBottle(0);run.Bet(match.Fighters.OrderByDescending(f=>f.Power).First());}
                else if(good==Run.Brand)UseGood(0,1,0);
                else UseGood(0,card?0:-1,-1);
                if(run.Pocket.Count!=0){NextCase($"GOOD {good} {name} FAIL still in pocket: {message}");return;}
                step++;caseClock=0;break;
            }
            case 1 when caseClock>.2f:
                Primary();speed=1;
                if(phase!=Phase.Fight){NextCase($"GOOD {good} {name} FAIL no fight");return;}
                step++;caseClock=0;break;
            case 2 when phase==Phase.Fight && match.Time>1:
            {
                string effect=good switch
                {
                    Run.Scale=>$"odds {oddsBefore}->{run.OddsQuarters(run.Pick)} quarters",
                    Run.Tipoff=>$"tip={run.Tip}",
                    Run.Books=>$"books={run.DoubleBooks}",
                    Run.Policy=>$"insured={run.Insured}",
                    Run.TwinSeal=>$"twin={run.TwinCard} (card {run.Cards[0]})",
                    Run.Gilding=>$"level {levelBefore}->{run.CardLevels[0]}",
                    Run.Bundle=>$"cards {cardsBefore}->{run.Cards.Count}",
                    Run.Horn=>$"hype at start {run.Hype} (expect ~{Run.HornStart})",
                    Run.Brand=>$"brand slot1={run.SlotTag(1)} slot0={run.SlotTag(0)}",
                    Run.Rabbit=>$"pick luck {run.Pick.Luck}",
                    Run.Bloodwine_=>$"bloodwine={run.Bloodwine}",
                    Run.Bomb=>$"goal {goalBefore}->{match.Goal}",
                    Run.Truce=>$"goal {goalBefore}->{match.Goal}",
                    Run.Riot=>$"stirred={run.Stirred}",
                    Run.Cup=>$"scribecup={run.ScribeCup}",
                    _=>""
                };
                itemLog.Add($"GOOD {good} {name} start: {effect}");
                if(good==Run.Horn){IgniteMethod.Invoke(run,null);itemLog.Add($"GOOD {good} {name} frenzy ticks {run.FrenzyUntil-match.CurrentTick} (expect {Run.FrenzyTicks+180})");}
                step++;caseClock=0;break;
            }
            case 3 when phase==Phase.Result || caseClock>90:
            {
                string tail=good switch
                {
                    Run.Tipoff=>$"first dead kind={firstDead} tip={run.Tip}",
                    Run.Riot=>$"hazards struck: {string.Join(",",hazardsSeen)}",
                    Run.Policy=>$"pick alive={run.Pick.Alive} actions={run.Actions}",
                    _=>""
                };
                string restore;
                try{Run.Restore(System.Text.Json.JsonSerializer.Deserialize<Run.State>(System.Text.Json.JsonSerializer.Serialize(run.Capture())));restore="ok";}
                catch(Exception e){restore="FAIL "+e.Message;}
                NextCase($"GOOD {good} {name} end phase={phase} {tail} restore={restore}");
                break;
            }
        }
    }
}

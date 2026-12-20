using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;

// Viewer bets: stand-in viewers drop grey chips on fighters one by one during
// betting, and the result sheet lists the ones whose pick survived. Display only;
// nothing here touches the player's money. Groundwork for a streamer mode where
// real chat viewers place these chips.
public partial class Game
{
    sealed class ViewerBet { public string Id; public Fighter Pick; public float Age; }
    readonly List<ViewerBet> viewerBets=new();
    readonly Random viewerRng=new();
    List<string> viewerPool;
    float viewerClock;
    int viewerGoal;
    bool viewerScored;
    // Each viewer's record across the session: picks that survived, picks made.
    readonly Dictionary<string,(int Hit,int Bet)> viewerRecord=new();
    static readonly Color ViewerGrey=new("a8a39b");
    static readonly string[] IdHead={"모래","철검","피바람","금화","야수","새벽","돌주먹","빚쟁이","관중석","콜로","검은방패","황소","붉은깃","늑대","전차","투구","흑표","사자굴","잿빛","도박꾼"};
    static readonly string[] IdTail={"러버","왕","팬","덕후","장인","귀신","냥","맨","대장","단골","요정","킹","충","형","누나","각"};
    static readonly string[] IdLatin={"gladi","sandy","ironfist","lucky","bloodbet","arena","nox","kkk","doge","rookie","maxbet","pit","roar","coin","duel"};

    void ResetViewers()
    {
        if(viewerPool==null)
        {
            var ids=new HashSet<string>();
            while(ids.Count<90)
                ids.Add(viewerRng.Next(3)==0
                    ? IdLatin[viewerRng.Next(IdLatin.Length)]+"_"+viewerRng.Next(10,1000)
                    : IdHead[viewerRng.Next(IdHead.Length)]+IdTail[viewerRng.Next(IdTail.Length)]+(viewerRng.Next(2)==0?"":viewerRng.Next(1,100).ToString()));
            viewerPool=ids.ToList();
        }
        viewerBets.Clear();
        viewerScored=false;
        viewerGoal=viewerRng.Next(34,61);
        viewerClock=.8f;
    }

    void TickViewers(float dt)
    {
        foreach(var b in viewerBets)b.Age+=dt;
        if(phase==Phase.Result && !viewerScored)
        {
            viewerScored=true;
            foreach(var b in viewerBets)
            {
                viewerRecord.TryGetValue(b.Id,out var r);
                viewerRecord[b.Id]=(r.Hit+(b.Pick.Alive?1:0),r.Bet+1);
            }
        }
        if(phase!=Phase.Betting || viewerBets.Count>=viewerGoal)return;
        if((viewerClock-=dt)>0)return;
        viewerClock=.08f+.22f*viewerRng.NextSingle();
        var open=match.Fighters.Where(f=>f.Alive && Arrived(f)).ToList();
        if(open.Count==0)return;
        // Short odds draw a bigger crowd, but every fighter gets some.
        var weight=open.Select(f=>.6f+8f/Math.Max(4,run.OddsQuarters(f))).ToList();
        float roll=viewerRng.NextSingle()*weight.Sum();
        int pick=0;
        while(pick<open.Count-1 && (roll-=weight[pick])>0)pick++;
        string id=viewerPool.Where(v=>viewerBets.All(b=>b.Id!=v)).OrderBy(_=>viewerRng.Next()).First();
        viewerBets.Add(new ViewerBet{Id=id,Pick=open[pick]});
    }

    // Grey pile at the fighter's feet, the newest bettor's ID rising off it.
    void DrawViewerPile(Fighter f,float x,float cy)
    {
        var mine=viewerBets.Where(b=>b.Pick==f).ToList();
        if(mine.Count==0)return;
        float px=x-34;
        int pile=Math.Min(10,mine.Count);
        for(int j=0;j<pile;j++)Chip(new V(px,cy+3-5*j),ViewerGrey,9);
        Text("시청자 "+mine.Count,px+12,cy+22,14,Soft,1);
        var last=mine[^1];
        if(last.Age<1.1f)
        {
            float k=last.Age/1.1f;
            Text(last.Id,px,cy-5*pile-10-24*k,14,new Color(White,1-k*k),0,140);
        }
    }

    // Beside the score sheet: every viewer whose pick is still standing.
    void DrawViewerWinners()
    {
        if(viewerBets.Count==0)return;
        var right=viewerBets.Where(b=>b.Pick.Alive).Select(b=>b.Id).ToList();
        var panel=new Rect2(1362,74,230,468);
        Box(panel,Dark,Brass,false);
        Text("정답 시청자",1477,96,19,Yellow);
        Text($"{right.Count} / {viewerBets.Count}명  ·  누적 적중률",1477,118,14,Soft);
        pen.DrawLine(new(1374,132),new(1580,132),Bronze,1);
        const int rows=19;
        int shown=Math.Min(right.Count,rows*2-(right.Count>rows*2?1:0));
        for(int i=0;i<shown;i++)
        {
            float cx=1373+(i/rows)*110,cy=148+(i%rows)*20.5f;
            viewerRecord.TryGetValue(right[i],out var r);
            Text(right[i],cx,cy,13,White,-1,72);
            if(r.Bet>0)Text(100*r.Hit/r.Bet+"%",cx+104,cy,12,Yellow,1,34);
        }
        if(shown<right.Count)Text($"외 {right.Count-shown}명",1483,148+(rows-1)*20.5f,13,Soft,-1,104);
        if(right.Count==0)Text("아무도 못 맞힘",1477,160,15,Soft);
    }
}

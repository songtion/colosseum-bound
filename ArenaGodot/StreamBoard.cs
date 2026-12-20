using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    // A fixed row per fighter keeps the broadcast legible as the lead changes.
    bool streamerMode=true;
    int fanKind=-1,fanPage;
    static readonly Rect2 StreamButton=new(1046,12,240,53);
    static readonly Rect2 AudienceBoard=new(12,158,204,333);
    static readonly Color AudienceMint=new("8ddcc9");
    static Rect2 AudienceRow(int kind)=>new(20,204+kind*32,188,32);
    bool OverAudience=>streamerMode && phase==Phase.Betting && AudienceBoard.HasPoint(mouse);
    void AudienceEye(V pos,float r,Color tint)
    {
        V At(float x,float y)=>pos+new V(x,y)*r;
        pen.DrawPolyline(new[]{At(-1,0),At(-.55f,-.47f),At(0,-.6f),At(.55f,-.47f),At(1,0),
            At(.55f,.47f),At(0,.6f),At(-.55f,.47f),At(-1,0)},tint,2,true);
        pen.DrawCircle(pos,r*.35f,tint);
    }
    void DrawStreamBoard()
    {
        if(!streamerMode || phase!=Phase.Betting || viewerPanel || !arena.Visible)return;
        var panel=AudienceBoard;
        int total=viewerBets.Count;
        Box(panel,Dark,liveViewers?AudienceMint:Bronze,false);
        AudienceEye(new(36,182),11,AudienceMint);
        Text(liveViewers?"시청자":"모의 관객",56,182,17,White,-1,85);
        Text(total+"명",198,182,19,AudienceMint,1,65);
        pen.DrawLine(new V(23,199),new V(205,199),Bronze,1);
        int hot=-1;
        foreach(var f in match.Fighters)
        {
            var r=AudienceRow(f.Kind);
            float y=r.GetCenter().Y-2;
            int n=viewerBets.Count(b=>b.Pick==f);
            float ratio=(float)n/Math.Max(1,total);
            float flash=1-Math.Min(1,viewerBets.LastOrDefault(b=>b.Pick==f)?.Age*2.5f??1);
            bool focus=r.HasPoint(mouse);
            if(focus)hot=f.Kind;
            if(focus || f==run.Pick || flash>0)
                pen.DrawRect(r,new Color(focus || f==run.Pick?Yellow:AudienceMint,focus?.18f:f==run.Pick?.11f:.2f*flash));
            Text((f.Kind+1).ToString(),33,y,14,Brass);
            Text(f.Name,50,y,15,f==run.Pick?Yellow:White,-1,55);
            Text(n+"명",150,y,15,AudienceMint,1,46);
            Text($"{ratio:P0}".Replace(" ",""),201,y,14,Soft,1,43);
            pen.DrawRect(new Rect2(28,y+12,172,3),new Color("392d26"));
            if(n>0)pen.DrawRect(new Rect2(28,y+12,Math.Max(2,172*ratio),3),AudienceMint.Lerp(White,flash));
        }
        Text(hot<0?"이름 위에서 참여자 보기":"휠로 명단 넘기기",114,473,13,Soft);
        if(hot!=fanKind){fanKind=hot;fanPage=0;}
        if(hot<0)return;
        var fans=viewerBets.Where(b=>b.Pick.Kind==hot).ToList();
        int pages=Math.Max(1,(fans.Count+9)/10);
        fanPage=Math.Clamp(fanPage,0,pages-1);
        var list=fans.Skip(fanPage*10).Take(10).ToList();
        var pop=new Rect2(220,Math.Min(AudienceRow(hot).Position.Y,500-(82+22*Math.Max(1,list.Count))),225,82+22*Math.Max(1,list.Count));
        float top=pop.Position.Y;
        Box(pop,Ink,AudienceMint,false);
        Text(match.Fighters.First(f=>f.Kind==hot).Name+"  ·  "+fans.Count+"명",332,top+24,18,AudienceMint);
        pen.DrawLine(new(234,top+43),new(430,top+43),Bronze,1);
        if(fans.Count==0)Text("아직 지목이 없어",332,top+61,15,Soft);
        for(int i=0;i<list.Count;i++)
        {
            var b=list[i];float y=top+60+22*i;
            Text(b.Id,236,y,15,White,-1,133);
            Text(RecordOf(b.Id).Percent,427,y,15,Yellow,1,54);
        }
        Text($"누적 적중률    ·    {fanPage+1}/{pages}",332,pop.End.Y-17,13,Soft);
    }
}

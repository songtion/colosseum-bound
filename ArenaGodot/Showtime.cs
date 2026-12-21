using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;
using NV=System.Numerics.Vector2;

// What makes a match worth watching from the seat: the crowd gauge, arena
// incidents, close-ups on the pick, an announcer and the fighters' own words.
// None of it changes the result. It only reads Run and Battle.
public partial class Game
{
    // ---- Announcer ----
    string callText="";
    float callTime;
    int callRank;
    Color callTint;
    void Call(string text,Color tint,float seconds=2,int rank=1)
    {
        if(callTime>.5f && rank<callRank)return;
        callText=text;callTint=tint;callTime=seconds;callRank=rank;
    }
    bool ShowingCall=>callTime>0 && messageTime<=0 && ultTime<=0 &&
        (phase==Phase.Fight || phase==Phase.Result && resultTime<=.6f);
    Rect2 CallPlate()
    {
        float w=Math.Min(900,font.GetStringSize(callText,HorizontalAlignment.Left,-1,20).X);
        return new(800-w/2-20,86,w+40,34);
    }
    void DrawCall()
    {
        if(!ShowingCall)return;
        float fade=Math.Min(1,callTime*3);
        var box=CallPlate();
        Slab(box.Grow(1),new Color(callTint,.55f*fade),7);
        Slab(box,new Color(.05f,.025f,.03f,.9f*fade),6);
        Text(callText,800,103,20,new Color(callTint,fade),0,900);
    }

    // ---- Fighters' lines ----
    sealed class Bubble { public Fighter Who; public string Text; public float Life, Delay; }
    readonly List<Bubble> bubbles=new();
    static readonly string[][] Taunts =
    {
        new[]{"등 뒤를 조심해.","소리 없이 끝내 주지."},
        new[]{"신이 지켜보신다.","무릎 꿇어라."},
        new[]{"내 창 끝까지 와 봐.","가까이 오면 죽는다."},
        new[]{"주머니는 내가 챙길게.","다들 느려 터졌군."},
        new[]{"두 자루면 충분해.","춤 한번 출까."},
        new[]{"검은 정직하다.","한 합이면 된다."},
        new[]{"전부 부숴 주마!","피 냄새가 좋아!"},
        new[]{"불타는 게 보고 싶군.","멀리서 끝내 주지."}
    };
    static readonly string[][] KillLines =
    {
        new[]{"하나.","못 봤지?"},
        new[]{"편히 잠들라.","심판은 끝났다."},
        new[]{"꿰뚫었다.","다음."},
        new[]{"이건 내가 가져간다.","미안하게 됐어."},
        new[]{"박자가 안 맞았군.","다음 상대는?"},
        new[]{"좋은 승부였다.","베었다."},
        new[]{"더! 더 데려와!","으하하하!"},
        new[]{"재가 되어라.","계산대로군."}
    };
    static readonly string[] Vows={"{0}, 넌 내가 죽인다.","{0}… 기억해 뒀다.","갚아 주마, {0}."};
    static readonly string[] LastWords={"여기까지인가…","제길…","돈 건 놈들한테… 미안하군.","아직… 안 끝났…"};
    readonly float[,] wounds=new float[8,8];
    readonly bool[,] vowed=new bool[8,8];
    bool firstBlood, lowShown;
    void Speak(Fighter f,string text,float delay=0)
    {
        if(bubbles.Count>=3 && delay==0)bubbles.RemoveAt(0);
        bubbles.RemoveAll(b=>b.Who==f);
        bubbles.Add(new Bubble{Who=f,Text=text,Life=1.9f,Delay=delay});
    }
    void DrawBubbles()
    {
        if(phase!=Phase.Fight)return;
        foreach(var b in bubbles)
        {
            if(b.Delay>0)continue;
            var a=actors[b.Who.Kind];
            float fade=Math.Min(1,b.Life*2.5f);
            float w=Math.Min(260,font.GetStringSize(b.Text,HorizontalAlignment.Left,-1,15).X)+20;
            V top=b.Who.Alive?a.Top:Screen(b.Who.Pos,1.5f);
            float x=Math.Clamp(top.X+w*.5f+18,10+w/2,1590-w/2),y=Math.Clamp(top.Y-58,128,500);
            var r=new Rect2(x-w/2,y-13,w,26);
            for(int k=0;k<3;k++)
            {
                bool clash=false;
                foreach(var taken in occupied)if(taken.Intersects(r)){clash=true;break;}
                if(!clash)break;
                r.Position-=new V(0,30);
            }
            if(r.Position.Y<124)continue;
            Slab(r.Grow(1),new Color(Ink,fade),6);
            Slab(r,new Color(.92f,.88f,.78f,.94f*fade),5);
            var tail=new V(r.Position.X+12,r.End.Y);
            pen.DrawColoredPolygon(new[]{tail,tail+new V(12,0),tail+new V(-4,9)},new Color(.92f,.88f,.78f,.94f*fade));
            PlainText(b.Text,r.GetCenter().X,r.GetCenter().Y,15,new Color(.1f,.07f,.05f,fade),w-14);
            occupied.Add(r);
        }
    }

    // ---- Close-ups ----
    float closeAge=9, closeSpan=1, closeDip;
    Fighter closeOn, closeWith;
    float CloseEnv
    {
        get
        {
            if(closeOn==null || closeAge>=closeSpan || ThrowView)return 0;
            float t=closeAge/closeSpan;
            return Mathf.SmoothStep(0,.2f,t)*(1-Mathf.SmoothStep(.7f,1,t));
        }
    }
    // The one camera move in a match: in close and slow while the pick kills
    // or dies, then straight back to the seat.
    void Close(Fighter on,Fighter with,float seconds,float dip)
    {
        if(ThrowView || phase!=Phase.Fight)return;
        if(CloseEnv>.2f && dip<=closeDip)return;
        closeOn=on;closeWith=with!=on && with!=null?with:null;closeAge=0;closeDip=dip;
        closePoint=Pos(on.Pos,1);
        if(closeWith!=null)closePoint=closePoint.Lerp(Pos(closeWith.Pos,1),.5f);
        closeSpan=speed==4?seconds*.5f:seconds;
    }

    // ---- Crowd and incidents ----
    float frenzyAge=9, strikeAge=9;
    Battle.Hazard struck;
    void FrenzyFx()
    {
        frenzyAge=0;sound.Play("crowd",1.15f);
        Call($"관중이 일어섰습니다!  {Run.FrenzyTicks/60}초 동안 카드 수당 두 배!",Yellow,2.6f,3);
    }
    void HazardFx(Battle.Hazard h,bool strike)
    {
        if(!strike)
        {
            sound.Play("metal",.7f);
            Call("돌발!  "+h.Name+(h.Kind==Battle.HazardKind.Shower?"  ·  관중이 무기를 던집니다!":h.Kind==Battle.HazardKind.Beast?"  ·  철창이 열립니다!":"  ·  피하세요!"),Red,2.4f,3);
            return;
        }
        struck=h;strikeAge=0;
        sound.Play(h.Kind==Battle.HazardKind.Shower?"drop":"kill",.8f);
    }
    int announcedLinks,revaluedGold;
    float ChainGlow=>Mathf.Clamp(1-(now-comboAt)/.75f,0,1);
    void ComboFx(Run.Payment p)
    {
        // Repeated payouts keep their multiplier without interrupting the action.
        if(run.ChainLength<=announcedLinks)return;
        announcedLinks=run.ChainLength;
        revaluedGold=p.Revalued;
        sound.Play("combo",.84f+.1f*announcedLinks);
        RevalueTrail(p);
        Pop(p.Who,p.Combo+"!",Cyan,25,1f,92);
        Call($"{p.Who.Name}, {p.Combo}!  누적 수당 전체 ×{p.Factor}",Cyan,1.6f,2);
        // Turn the stake panel to the chain table and light the row that paid.
        if(panelTab==0){panelTab=1;autoTab=true;}
        comboRow=Array.IndexOf(Run.Combos,p.Combo);comboAt=now;
    }
    void ResetShow()
    {
        bubbles.Clear();
        // Resuming a match must not announce an already activated tier again.
        announcedLinks=run.ChainLength;
        comboRow=-1;comboAt=-9;revaluedGold=0;
        Array.Clear(wounds);Array.Clear(vowed);
        firstBlood=lowShown=false;
        callTime=0;callRank=0;
        closeAge=frenzyAge=strikeAge=9;closeOn=closeWith=null;struck=null;
        potFlash=0;
    }
    void TickShow(float dt)
    {
        callTime-=dt;closeAge+=dt;frenzyAge+=dt;strikeAge+=dt;potFlash-=dt*2.2f;
        for(int i=bubbles.Count-1;i>=0;i--)
        {
            var b=bubbles[i];
            if(b.Delay>0){b.Delay-=dt;continue;}
            if((b.Life-=dt)<=0)bubbles.RemoveAt(i);
        }
    }
    void OpeningCall()
    {
        Call(match.Goal==1?$"제{run.CalendarDay}일!  이번엔 단 한 명만 걸어 나갑니다!":$"제{run.CalendarDay}일!  여덟 중 {match.Goal}명만 걸어 나갑니다!",match.Goal==1?Red:White,2.4f,2);
        var order=match.Fighters.OrderBy(_=>random.Next()).Take(2).ToArray();
        for(int i=0;i<order.Length;i++)
            Speak(order[i],Taunts[order[i].Kind][random.Next(2)],1.1f+1.2f*i);
    }
    // Commentary hooks on the same events that drive the combat effects.
    void ShowEvent(Fighter f,Fighter g,string key,int amount)
    {
        if(phase!=Phase.Fight)return;
        var pick=run.Pick;
        switch(key)
        {
            case "정타":
                if(f==g)break;
                wounds[f.Kind,g.Kind]+=amount;
                if(g.Alive && !vowed[g.Kind,f.Kind] && wounds[f.Kind,g.Kind]>=g.MaxHp*.3f)
                {
                    vowed[g.Kind,f.Kind]=true;
                    if(bubbles.Count<2)Speak(g,string.Format(Vows[random.Next(Vows.Length)],f.Name));
                }
                if(g==pick && g.Alive && !lowShown && g.Hp<g.MaxHp*.25f)
                {
                    lowShown=true;
                    Call($"{g.Name}, 위험합니다!  판 위의 돈 {run.Pot}G가 흔들립니다!",Red,2.2f,2);
                }
                break;
            case "패링":
                if(random.Next(4)==0)Call(With(f.Name,"이","가")+" 받아냅니다!",White,1.2f,0);
                break;
            case "낙사":
                Call(g.Name+", 나락으로 떨어집니다!",Yellow,2,2);
                break;
            case "돌발":
                Pop(f,"−"+amount,Red,24,.8f,24);
                actors[f.Kind].Hit=.17f;
                actors[f.Kind].Body.React("stagger");
                break;
            case "처치":
                int left=match.Fighters.Count(x=>x.Alive && x!=g);
                bool final=left<=match.Goal;
                if(g==pick)
                {
                    Call(g.Name+" 탈락!  8번석이 조용해집니다.",Red,2.6f,4);
                    Speak(g,LastWords[random.Next(LastWords.Length)]);
                }
                else if(final)
                    Call("끝났습니다!  "+string.Join(", ",match.Fighters.Where(x=>x.Alive && x!=g).Select(x=>x.Name))+" 생존!",Yellow,3,4);
                else if(!firstBlood)
                    Call("첫 피!  "+With(f.Name,"이","가")+" "+With(g.Name,"을","를")+" 쓰러뜨립니다!",White,2.2f,2);
                else if(f!=g)
                    Call(random.Next(3) switch
                    {
                        0=>With(g.Name,"이","가")+" 쓰러집니다!  남은 건 "+left+"명!",
                        1=>f.Name+"의 "+f.Weapon+"!  "+g.Name+" 탈락!",
                        _=>With(f.Name,"이","가")+" 또 하나를 지웁니다.  "+left+"명 남았습니다."
                    },White,2,1);
                firstBlood=true;
                if(f!=g && f.Alive)
                {
                    if(vowed[f.Kind,g.Kind])Speak(f,"빚은 갚았다.");
                    else if(f==pick || random.Next(2)==0)Speak(f,KillLines[f.Kind][random.Next(2)]);
                }
                if(g==pick)Close(g,f,1.5f,.65f);
                else if(f==pick)Close(g,f,1.2f,.6f);
                break;
        }
    }

    V Ground(NV p)=>Screen(p,.03f);
    void DrawHazard()
    {
        if(phase!=Phase.Fight)return;
        var h=match.Incident;
        if(h==null)return;
        int tick=match.CurrentTick;
        if(tick<h.Tick-Battle.HazardWarning || tick>h.Tick+48)return;
        bool warn=tick<h.Tick;
        float pulse=.55f+.45f*MathF.Sin(now*14);
        float after=(tick-h.Tick)/48f;
        var red=new Color(Red,warn?.16f+.1f*pulse:.3f*(1-after));
        var edge=new Color(Red,warn?.5f+.4f*pulse:1-after);
        V[] Ring(NV c,float radius,int n=28)
        {
            var pts=new V[n];
            for(int i=0;i<n;i++)
                pts[i]=Ground(c+new NV(MathF.Cos(i*MathF.Tau/n),MathF.Sin(i*MathF.Tau/n))*radius);
            return pts;
        }
        void Area(V[] pts)
        {
            pen.DrawColoredPolygon(pts,red);
            pen.DrawPolyline(pts.Append(pts[0]).ToArray(),edge,3);
        }
        switch(h.Kind)
        {
            case Battle.HazardKind.Beast:
                // Only the spot where the animal will leap in is marked.
                if(warn)
                {
                    var spot=h.A/Battle.ArenaBounds;
                    if(spot.Length()>.9f)spot*=.9f/spot.Length();
                    spot*=Battle.ArenaBounds;
                    Area(Ring(spot,1.4f));
                    Text(Battle.BeastName(h.Animal),Ground(spot).X,Ground(spot).Y,20,edge);
                }
                break;
            case Battle.HazardKind.Spikes:
                Area(Ring(h.A,Battle.SpikeRadius));
                if(warn)Text("함정",Ground(h.A).X,Ground(h.A).Y,20,edge);
                else
                {
                    float rise=Math.Min(1,after*5)*(1-Mathf.SmoothStep(.6f,1,after));
                    for(int i=0;i<16;i++)
                    {
                        float angle=i*2.4f,reach=Battle.SpikeRadius*MathF.Sqrt((i+.5f)/16);
                        var foot=Ground(h.A+new NV(MathF.Cos(angle),MathF.Sin(angle))*reach);
                        pen.DrawColoredPolygon(new[]{foot+new V(-7,0),foot+new V(7,0),foot+new V(0,-46*rise-1)},new Color("d8d2c4"));
                        pen.DrawLine(foot+new V(-7,0),foot+new V(0,-46*rise-1),Ink,1);
                    }
                }
                break;
            default:
                if(!warn)break;
                foreach(var spot in new[]{h.A,h.B})
                {
                    var ring=Ring(spot,1.1f,18);
                    pen.DrawPolyline(ring.Append(ring[0]).ToArray(),new Color(Green,.5f+.4f*pulse),3);
                    var p=Ground(spot);
                    Text("▼",p.X,p.Y-34-8*pulse,22,Green);
                }
                break;
        }
    }
    void DrawHype()
    {
        if(phase is not (Phase.Fight or Phase.Result))return;
        var bar=new Rect2(589,70,422,10);
        float fill=run.Hype/(float)Run.HypeFull;
        bool frenzy=run.Frenzy;
        pen.DrawRect(bar.Grow(2),Ink);
        pen.DrawRect(bar,new Color("2a1d18"));
        if(frenzy)
        {
            float left=Math.Clamp((run.FrenzyUntil-match.CurrentTick)/(float)Run.FrenzyTicks,0,1);
            BurningGauge(bar,left);
            float blink=.6f+.4f*MathF.Sin(now*20);
            Text("열광",579,75,15,new Color(1,.85f,.4f).Lerp(White,blink*.5f),1);
            Text("카드 수당 ×2",1021,76,15,Yellow,-1);
        }
        else
        {
            pen.DrawRect(new Rect2(bar.Position,new V(bar.Size.X*fill,bar.Size.Y)),Bronze.Lerp(Yellow,fill));
            Text("열기",579,75,14,fill>.75f?Yellow:Soft,1);
        }
        if(frenzyAge<.5f)pen.DrawRect(new(0,68,1600,480),new Color(1,.45f,.1f,.12f*(1-frenzyAge*2)));
        if(strikeAge<.3f && struck!=null && struck.Kind!=Battle.HazardKind.Shower)
            pen.DrawRect(new(0,68,1600,480),new Color(Red,.14f*(1-strikeAge/.3f)));
    }
    // The heat gauge goes up in flames while the crowd is in a frenzy.
    void BurningGauge(Rect2 bar,float left)
    {
        float t=now;
        float burst=Math.Clamp(1-frenzyAge/.6f,0,1);
        float w=bar.Size.X*left, x0=bar.Position.X, y=bar.Position.Y;
        // Heat haze behind the bar.
        for(int i=0;i<3;i++)
            pen.DrawRect(new Rect2(x0-6-i*4,y-6-i*5,w+12+i*8,bar.Size.Y+12+i*9),new Color(1,.3f,.05f,.09f+.04f*burst));
        // Molten core of the bar.
        pen.DrawRect(new Rect2(x0,y,w,bar.Size.Y),new Color(.75f,.12f,.03f));
        for(float x=0;x<w;x+=6)
        {
            float k=.5f+.5f*MathF.Sin(x*.21f-t*17)*MathF.Sin(x*.07f+t*5.3f);
            pen.DrawRect(new Rect2(x0+x,y+1,Math.Min(6,w-x),bar.Size.Y-2),new Color(1,.45f+.45f*k,.08f+.35f*k*k));
        }
        // Tongues of fire licking up off the bar, three layers from red to white-hot.
        (Color c,float h,float wd)[] layers={(new Color(.85f,.12f,.03f,.85f),30,15),(new Color(1,.5f,.06f,.9f),21,11),(new Color(1,.9f,.45f,.95f),12,6)};
        foreach(var (c,h,wd) in layers)
        {
            for(float x=4;x<w-2;x+=wd*.8f)
            {
                float seed=x*12.9898f;
                float flick=.55f+.45f*MathF.Sin(t*(9+seed%5)+seed)*MathF.Sin(t*13.7f+seed*.3f);
                float tall=h*(.5f+.7f*flick)*(1+1.2f*burst);
                float sway=5*MathF.Sin(t*6+seed*.17f);
                float bx=x0+x, by=y+bar.Size.Y*.5f;
                pen.DrawColoredPolygon(new V[]{
                    new(bx-wd*.6f,by),
                    new(bx-wd*.45f+sway*.3f,by-tall*.45f),
                    new(bx+sway,by-tall),
                    new(bx+wd*.45f+sway*.4f,by-tall*.5f),
                    new(bx+wd*.6f,by)},c);
            }
        }
        // Embers drifting up off the flames.
        for(int i=0;i<26;i++)
        {
            float ph=(t*.9f+i*.6180339f)%1;
            float ex=x0+((i*97.31f)%1*w)+9*MathF.Sin(t*3+i);
            float ey=y-6-ph*(58+20*burst);
            float a=(1-ph)*(.9f);
            pen.DrawRect(new Rect2(ex,ey,2.4f,2.4f),new Color(1,.55f+.4f*(1-ph),.15f,a));
        }
        // Glowing rim on the frame.
        pen.DrawRect(bar.Grow(2),new Color(1,.5f,.1f,.6f+.3f*MathF.Sin(t*14)),false,2);
    }
    void DrawCloseBars()
    {
        float env=CloseEnv;
        if(env<=0)return;
        pen.DrawRect(new(0,68,1600,26*env),new Color(0,0,0,.9f));
        pen.DrawRect(new(0,548-26*env,1600,26*env),new Color(0,0,0,.9f));
    }
}

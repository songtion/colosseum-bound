using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
using NV=System.Numerics.Vector2;

// Screens of the expansion: the scoreboard after a match, what lies on the
// sand, the patron's goading, and stand-in plates for cards without art.
public partial class Game
{
    static readonly Rect2 GoadBtn=new(1300,488,272,50);
    static readonly Color[] TagHues={new("d9a441"),new("5fb4c9"),new("c8463c"),new("7d68b8"),new("74af61"),new("e07a3a"),new("cfc7b0")};

    // New arena events: announcer lines and marks over the fighters.
    void ExpansionFx(Fighter f,Fighter g,string key,int amount)
    {
        bool mine=run.Bets.Contains(f);
        switch(key)
        {
            case "선취점":
                Pop(f,"선취점",White,19,.7f,40);
                break;
            case "퍼스트킬":
                Pop(f,"퍼스트킬!",Yellow,28,1.3f,70);
                Call("퍼스트킬!  "+f.Name+(mine?"  ·  8번석이 일어섭니다!":""),mine?Yellow:White,2.4f,3);
                sound.Play("combo",.8f);
                break;
            case "연속 처치":
                Pop(f,amount>=3?"트리플 킬!":"더블 킬!",Yellow,amount>=3?32:27,1.3f,96);
                Call(f.Name+(amount>=3?"  ·  트리플 킬!":"  ·  더블 킬!"),Yellow,2.2f,3);
                break;
            case "거인 사냥":
                Pop(f,"거인 사냥",Cyan,23,1.1f,120);
                Call("이변입니다!  "+f.Name+", 한참 위의 "+g.Name+"을(를) 잡습니다!",Cyan,2.4f,3);
                break;
            case "줍기":
                Pop(f,amount switch{0=>"전리품",1=>"무기 +15%",_=>"관중의 선물"},amount==0?Yellow:Cyan,18,.8f,44);
                sound.Play("gold",1.1f);
                break;
            case "표적":
                Pop(f,"표적!",Red,27,1.4f,60);
                if(mine)Call("판이 너무 커졌습니다.  모두가 "+f.Name+"을(를) 노립니다!",Red,2.6f,3);
                sound.Play("metal",.55f);
                break;
            case "부추기기":
                Pop(f,"부추기기!",Yellow,24,1.2f,60);
                break;
            case "엄지":
                Pop(f,amount==1?"황제의 자비":"황제의 엄지 ↓",amount==1?Green:Red,24,1.6f,60);
                Call(amount==1?"황제가 엄지를 올립니다.  "+f.Name+", 숨을 돌립니다."
                    :"황제가 엄지를 내립니다.  "+f.Name+", 10초간 받는 피해 +50%!",amount==1?Green:Red,2.6f,3);
                break;
            case "사슬":
                Pop(f,"사슬",Soft,22,1.4f,60);Pop(g,"사슬",Soft,22,1.4f,60);
                Call("사슬 결투!  "+f.Name+" 대 "+g.Name+", 10초간 서로만 봅니다.",White,2.6f,3);
                break;
            case "현상금":
                Pop(g,"현상금 지급",Yellow,21,1f,40);
                break;
            case "왕관":
                Pop(f,"왕관 승계",Yellow,22,1.1f,60);
                break;
        }
    }
    void DoomFx()
    {
        Say($"판 위의 돈이 {run.DoomLine}G를 넘었다  ·  12초 버티면 그동안 카드 ×2");
    }

    // Purses, weapons and gifts on the sand, and the marks fighters carry.
    void DrawDrops()
    {
        if(phase!=Phase.Fight)return;
        foreach(var d in match.Drops)
        {
            var p=Screen(d.Pos,.12f);
            if(p.Y is <70 or >545)continue;
            float left=1-(match.CurrentTick-d.Born)/(float)(d.Kind==1?Battle.WeaponLife:Battle.DropLife);
            float bob=MathF.Sin(now*5+d.Born)*2;
            var tint=d.Kind switch{0=>Yellow,1=>new Color("c9d3da"),_=>new Color("e889a8")};
            pen.DrawCircle(p+new V(0,4),11,new Color(0,0,0,.45f));
            p.Y+=bob;
            switch(d.Kind)
            {
                case 0:
                    pen.DrawCircle(p,8,new Color("7a5330"));
                    pen.DrawRect(new Rect2(p.X-4,p.Y-11,8,5),new Color("5b3c22"));
                    pen.DrawCircle(p+new V(0,1),3,tint);
                    break;
                case 1:
                    pen.DrawLine(p+new V(-9,8),p+new V(8,-9),tint,3);
                    pen.DrawLine(p+new V(-7,2),p+new V(-2,7),new Color("6b4226"),3);
                    break;
                default:
                    pen.DrawRect(new Rect2(p.X-7,p.Y-7,14,14),tint);
                    pen.DrawLine(p+new V(0,-7),p+new V(0,7),White,2);
                    pen.DrawLine(p+new V(-7,0),p+new V(7,0),White,2);
                    break;
            }
            pen.DrawArc(p,12,-MathF.PI/2,-MathF.PI/2+MathF.Tau*Math.Clamp(left,0,1),16,new Color(tint,.7f),1.5f);
        }
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            string mark=f.Crown?"♛":null;
            if(f.Bounty)mark=(mark==null?"":mark+" ")+"현상금";
            if(f.Flag>0)mark=(mark==null?"":mark+" ")+"깃발";
            if(f.Doom>0)mark=(mark==null?"":mark+" ")+"엄지↓";
            if(match.MarkedOne==f)mark=(mark==null?"":mark+" ")+"표적";
            if(f.Goad>0)mark=(mark==null?"":mark+" ")+"부추김";
            if(mark==null)continue;
            var at=Screen(f.Pos,2.35f);
            if(at.Y is <70 or >540)continue;
            Text(mark,at.X,at.Y,15,match.MarkedOne==f || f.Doom>0?Red:Yellow,0,160);
        }
        if(match.Storm)
        {
            pen.DrawRect(new(0,68,1600,480),new Color(.78f,.62f,.36f,.16f+.04f*MathF.Sin(now*9)));
            Text("모래폭풍  ·  공격 30% 빗나감",800,140,18,new Color("f0d9a8"),0,500);
        }
    }

    bool GoadShown=>phase==Phase.Fight && run.Pick is {Alive:true} && (run.GoadsLeft>0 || run.Goading);
    void DrawGoad()
    {
        if(!GoadShown)return;
        if(run.Goading)
        {
            Slab(GoadBtn,new Color("5a1d10"),6);
            Text("부추기는 중  ·  카드 ×2 · 받는 피해 +30%",GoadBtn.GetCenter().X,GoadBtn.GetCenter().Y,15,Yellow,0,260);
            return;
        }
        Button(GoadBtn,"부추기기 (G)  ·  "+run.GoadsLeft+"회",Red,18,run.CanGoad);
        if(GoadBtn.HasPoint(mouse))
        {
            Box(new(1040,430,532,50),Ink,Bronze,false);
            Text("10초간 카드 수당 ×2, 대신 내 선수가 받는 피해 +30%",1306,455,16,White,0,512);
        }
    }
    bool GoadClick()
    {
        if(!GoadShown || !GoadBtn.HasPoint(mouse))return false;
        TryGoad();
        return true;
    }
    void TryGoad()
    {
        if(run.Goad()){sound.Play("combo",.7f);Call("8번석이 소리칩니다.  "+run.Pick.Name+", 앞으로!",Yellow,2,2);}
        else if(phase==Phase.Fight)Say(run.Goading?"이미 부추기는 중이다":"부추기기는 이번 경기에 더 못 쓴다");
    }

    // The board: every fighter's match on one sheet, the titles, then the money.
    void DrawResult()
    {
        pen.DrawRect(new Rect2(0,0,1600,548),new Color(0,0,0,.55f));
        var sheet=new Rect2(246,74,1108,468);
        Box(sheet,Dark,Brass);
        var pick=run.Pick;
        bool alive=pick is {Alive:true};
        Text($"{match.Day}일 차 점수판   ·   최종 {match.Goal}인",800,100,24,White);
        float[] cols={300,470,560,650,740,830,920,1010};
        string[] heads={"선수","처치","도움","준 피해","받은 피해","회피·패링","주운 것","칭호"};
        for(int c=0;c<heads.Length;c++)Text(heads[c],cols[c],130,14,Soft,c==0 || c==7?-1:0,120);
        pen.DrawLine(new(270,143),new(1330,143),Bronze,1);
        var order=match.Fighters.OrderByDescending(f=>f.Alive).ThenByDescending(f=>f.Kills).ThenByDescending(f=>match.Dealt[f.Kind]).ToList();
        string tip=null;
        for(int r=0;r<order.Count;r++)
        {
            var f=order[r];
            float y=160+r*24;
            bool mine=f==pick;
            var ink=!f.Alive?new Color("7d6a5c"):mine?Mark(f):White;
            if(mine)pen.DrawRect(new Rect2(262,y-12,1076,24),new Color(Yellow,.10f));
            Text((f.Alive?"":"✝ ")+f.Name+"  "+f.Job,cols[0],y,16,ink,-1,160);
            int[] v={f.Kills,f.Assists,match.Dealt[f.Kind],match.Taken[f.Kind],f.Dodges+f.Parries,match.Picked[f.Kind]};
            for(int c=0;c<v.Length;c++)
            {
                int k=c;
                bool top=v[c]>0 && order.All(o=>Value(o,k)<=v[k]);
                Text(v[c].ToString(),cols[c+1],y,16,top?Yellow:ink,0,80);
            }
            var titles=run.TitlesOf(f);
            float tx=cols[7];
            foreach(int t in titles)
            {
                string name=Run.TitleNames[t];
                float w=font.GetStringSize(name,HorizontalAlignment.Left,-1,13).X+12;
                var tag=new Rect2(tx,y-10,w,20);
                Slab(tag,mine?new Color("7a5a12"):new Color("3a2c22"),4);
                Text(name,tag.GetCenter().X,y,13,mine?Yellow:Soft,0,w);
                if(tag.HasPoint(mouse))tip=name+"  ·  "+Run.TitleInfo[t];
                tx+=w+5;
            }
        }
        pen.DrawLine(new(270,356),new(1330,356),Bronze,2);
        // Interest on the gold held back is paid whatever happens to the pick.
        int interest=Math.Min(run.Actions,run.SavingsQuote), rest=run.Actions-interest;
        Text(alive?$"판 위의 돈  +{rest}G":"판 위의 돈  0G"+(run.Forfeit>0?$"  ({run.Forfeit}G 몰수)":""),520,380,19,alive?Cyan:Red,0,300);
        if(interest>0)Text($"예치 이자  +{interest}G",520,404,16,Cyan,0,300);
        if(!alive && rest>0)Text($"죽어도 건진 돈  +{rest}G",520,interest>0?426:404,16,Cyan,0,300);
        if(alive)
        {
            Text($"생존  판돈 {run.TotalStake}G {Run.FormatOdds(run.OddsQuarters(pick))} = {run.Survival}G",1010,380,20,White,0,420);
            if(run.BoardTitles>0)Text($"칭호 {run.BoardTitles}개  ·  기록 카드는 여기서 터진다",1010,404,15,Soft,0,420);
        }
        else Text($"{pick?.Name} 탈락  ·  판돈 {run.TotalStake}G 몰수",1010,380,20,Red,0,420);
        Text("+"+(run.Actions+run.Survival)+"G",800,424,36,Yellow);
        Button(ResultBtn,"사채업자에게  ▶",Red,23);
        if(tip!=null)
        {
            Box(new(540,512,520,30),Ink,Bronze,false);
            Text(tip,800,527,15,White,0,500);
        }
        int Value(Fighter o,int c)=>c switch{0=>o.Kills,1=>o.Assists,2=>match.Dealt[o.Kind],3=>match.Taken[o.Kind],4=>o.Dodges+o.Parries,_=>match.Picked[o.Kind]};
    }

    // A stand-in plate for cards that have no etching yet: the tag's colour,
    // a plain emblem and the first letters of the name.
    void DrawStandIn(int id,Rect2 frame,Color trim)
    {
        var c=Run.Traits[id];
        int tag=Math.Max(0,Array.IndexOf(Run.Tags,c.Tag));
        var hue=TagHues[tag];
        pen.DrawRect(frame,Colors.Black);
        var inner=frame.Grow(-4);
        pen.DrawRect(inner,hue.Darkened(.72f));
        // Hatching, so the plate reads as unfinished on purpose.
        for(float k=-inner.Size.Y;k<inner.Size.X;k+=9)
        {
            V a=inner.Position+new V(Math.Max(0,k),Math.Max(0,-k)), b=inner.Position+new V(Math.Min(inner.Size.X,k+inner.Size.Y),Math.Min(inner.Size.Y,inner.Size.X-k));
            pen.DrawLine(a,b,new Color(hue,.10f),1);
        }
        var m=inner.GetCenter()-new V(0,inner.Size.Y*.08f);
        float s=inner.Size.X*.27f;
        switch(tag)
        {
            case 0: for(int i=-1;i<=1;i++)pen.DrawLine(m+new V(i*s*.55f-s*.3f,s*.7f),m+new V(i*s*.55f+s*.3f,-s*.7f),hue,3);break;
            case 1: pen.DrawArc(m,s*.75f,MathF.PI*.15f,MathF.PI*1.85f,24,hue,3);pen.DrawLine(m,m+new V(s*.9f,-s*.5f),hue,3);break;
            case 2: pen.DrawLine(m+new V(-s*.7f,-s*.7f),m+new V(s*.7f,s*.7f),hue,4);pen.DrawLine(m+new V(s*.7f,-s*.7f),m+new V(-s*.7f,s*.7f),hue,4);break;
            case 3: pen.DrawColoredPolygon(new[]{m+new V(-s*.8f,-s*.6f),m+new V(s*.8f,-s*.6f),m+new V(0,s*.8f)},new Color(hue,.85f));break;
            case 4: pen.DrawCircle(m+new V(0,s*.15f),s*.5f,hue);pen.DrawColoredPolygon(new[]{m+new V(-s*.42f,0),m+new V(s*.42f,0),m+new V(0,-s*.9f)},hue);break;
            case 5: pen.DrawArc(m,s*.7f,MathF.PI*.4f,MathF.PI*2.1f,24,hue,4);pen.DrawColoredPolygon(new[]{m+new V(s*.35f,-s*.95f),m+new V(s*1.0f,-s*.45f),m+new V(s*.3f,-s*.3f)},hue);break;
            default: for(int i=0;i<3;i++)pen.DrawRect(new Rect2(m.X-s*.8f+i*s*.6f,m.Y+s*.6f-(i+1)*s*.45f,s*.42f,(i+1)*s*.45f),hue);break;
        }
        string glyph=c.Name.Replace(" ","");
        glyph=glyph[..Math.Min(2,glyph.Length)];
        Text(glyph,inner.GetCenter().X,inner.End.Y-inner.Size.Y*.17f,(int)Math.Max(11,inner.Size.X*.2f),new Color(1,1,1,.92f),0,inner.Size.X-6);
        if(inner.Size.X>70)Text("임시",inner.End.X-4,inner.Position.Y+10,11,new Color(1,1,1,.5f),1,40);
        pen.DrawRect(frame,trim,false,1);
        if(c.Rarity>0)
        {
            var gem=frame.Position+new V(10,10);
            pen.DrawColoredPolygon(new[]{gem+new V(0,-6),gem+new V(6,0),gem+new V(0,6),gem+new V(-6,0)},c.Rarity==2?Yellow:Cyan);
        }
    }
}

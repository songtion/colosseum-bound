using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
using NV=System.Numerics.Vector2;

// Screens of the expansion: the scoreboard after a match, what lies on the
// sand and the patron's goading.
public partial class Game
{
    // Only this client owns its throws until delivery. In co-op a pulled
    // gift will still go through the usual host-confirmed pickup path.
    bool PullLooseGift(Fighter f)
    {
        if(match.IsRemoteThrow)return false;
        int nearest=-1;
        float best=36;
        for(int i=0;i<shots.Count;i++)
        {
            var s=shots[i];
            if(s.Time<s.Duration || s.Fell || !s.OnStone || Run.Hostile(s.Item) || Battle.IsRelic(s.Item))continue;
            float d=NV.DistanceSquared(s.Here,f.Pos);
            if(d<best){best=d;nearest=i;}
        }
        if(nearest<0)return false;
        var gift=shots[nearest];
        shots[nearest]=new Shot{Item=gift.Item,Model=gift.Model,Scale=1,From=Pos(gift.Here,.31f),Pos=f.Pos,Duration=.12f};
        return true;
    }

    // New arena events: announcer lines and marks over the fighters.
    void ExpansionFx(Fighter f,Fighter g,string key,int amount)
    {
        bool mine=run.Bets.Contains(f);
        switch(key)
        {
            case "성표":
                Pop(f,"성표 · 체력 1",Green,22,1.2f,37);
                sound.Play("awakening",1.2f);
                break;
            case "잠금쇠":
                if(amount>0 || PullLooseGift(f))
                {
                    claspEffect="바닥 후원품 끌어당김";
                    Pop(f,"끌어당김",Cyan,19,.78f,42);
                }
                else if(!match.IsRemoteThrow)
                {
                    claspEffect="주변에 후원품 없음";
                    Pop(f,claspEffect,Soft,17,.95f,42);
                }
                break;
            case "유품 찌르기":case "유품 검기":
                actors[f.Kind].Body.React(key=="유품 찌르기"?"thrust":"heavy");
                sound.Play("metal",1.25f);
                Pop(f,key,Brass,19,.78f,42);
                break;
            case "그림자 이동":case "주문 잔향":
                sound.Play("skill",1.28f);
                Pop(f,key,PassiveTint,19,.78f,42);
                break;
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
                Pop(g,"현상금 처치",Yellow,21,1f,40);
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
            if(p.Y is <70 or >Shelf-15)continue;
            float left=1-(match.CurrentTick-d.Born)/(float)(d.Kind==1?Battle.WeaponLife:Battle.DropLife);
            float bob=MathF.Sin(now*5+d.Born)*2;
            var tint=d.Kind switch{0=>Yellow,1=>new Color("c9d3da"),_=>new Color("e889a8")};
            pen.DrawCircle(p+new V(0,4),11,new Color(0,0,0,.45f));
            p.Y+=bob;
            PaintIcon(DropStart+d.Kind,new Rect2(p-V.One*10,V.One*20),tint);
            pen.DrawArc(p,12,-MathF.PI/2,-MathF.PI/2+MathF.Tau*Math.Clamp(left,0,1),16,new Color(tint,.7f),1.5f);
        }
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            var at=Screen(f.Pos,2.35f);
            if(at.Y is <70 or >Shelf-20)continue;
            int count=(f.Crown?1:0)+(f.Bounty?1:0)+(f.Flag>0?1:0)+(f.Doom>0?1:0)+(match.MarkedOne==f?1:0);
            float left=at.X-11*count;
            void Mark(int index,Color trim)
            {
                PaintIcon(index,new Rect2(left,at.Y-10,20,20),trim);
                left+=22;
            }
            if(f.Crown)Mark(SupplyStart+18,Yellow);
            if(f.Bounty)Mark(SupplyStart+19,Yellow);
            if(f.Flag>0)Mark(SupplyStart+17,Brass);
            if(f.Doom>0)Mark(DoomIcon,Red);
            if(match.MarkedOne==f)Mark(TargetIcon,Red);
        }
        if(match.Storm)
        {
            pen.DrawRect(new(0,68,1600,480),new Color(.78f,.62f,.36f,.16f+.04f*MathF.Sin(now*9)));
            Text("모래폭풍  ·  공격 30% 빗나감",800,140,18,new Color("f0d9a8"),0,500);
        }
    }

    // The board: every fighter's match on one sheet, the titles, then the money.
    void DrawResult()
    {
        pen.DrawRect(new Rect2(0,0,1600,Shelf-13),new Color(0,0,0,.55f));
        var sheet=new Rect2(246,74,1108,468);
        Box(sheet,Dark,Brass);
        var pick=run.Pick;
        bool alive=pick is {Alive:true};
        DrawRecap(pick,alive);
        DrawViewerWinners();
    }
    void DrawScoreboard(Fighter pick)
    {
        // No podium ranks: everyone above the cut survived the same wager.
        var order=match.Fighters.OrderByDescending(f=>f.Alive).ThenByDescending(f=>f.Kills)
            .ThenByDescending(f=>match.Dealt[f.Kind]).ThenBy(f=>f.Kind).ToArray();
        int maxDamage=order.Max(f=>match.Dealt[f.Kind]);
        int maxKills=order.Max(f=>f.Kills);
        int maxAssists=order.Max(f=>f.Assists);
        var muted=new Color("ae9686");
        var fallen=new Color("d58673");
        void Head(string label,float x,int anchor=0)=>Text(label,x,156,16,Soft,anchor);
        Head("결과",305);Head("검투사",354,-1);
        Head("처치",607);Head("도움",670);Head("준 피해",768);Head("받은 피해",890);
        Head("회피 / 패링",982);Head("줍기",1064);Head("칭호",1108,-1);
        pen.DrawLine(new(269,173),new(1331,173),Bronze,1);
        string tip=null;
        for(int i=0;i<order.Length;i++)
        {
            var f=order[i];
            bool mine=f==pick;
            float y=195+39*i;
            var row=new Rect2(268,y-18,1064,36);
            bool hover=row.HasPoint(mouse);
            var ink=mine?White:f.Alive?White:muted;
            var tint=f.Alive?Cyan:fallen;
            if(i>0 && order[i-1].Alive!=f.Alive)
                pen.DrawLine(new(268,y-20),new(1332,y-20),Brass,2);
            if(mine || f.Alive || i%2==0)
                pen.DrawRect(row,mine?new Color("42321c"):f.Alive?new Color("1a2723"):new Color("201a16"));
            if(hover)pen.DrawRect(row,new Color(Brass,.12f));
            if(mine)pen.DrawRect(new(row.Position.X,row.Position.Y,4,row.Size.Y),Yellow);
            Slab(new(279,y-12,52,24),f.Alive?new Color("25473d"):new Color("36211e"),3);
            Text(f.Alive?"생존":f.Fallen?"낙사":"탈락",305,y,16,tint);
            Text((f.Kind+1).ToString(),359,y,18,mine?Yellow:Soft);
            Text(f.Name,384,y,19,mine?Yellow:ink,-1,75);
            Text(f.Job,464,y,16,mine || f.Alive?Soft:muted,-1,63);
            if(mine)Text("내 픽",555,y,16,Yellow,0,49);
            void Stat(int value,float x,bool leader=false)
            {
                Text(value.ToString(),x,y,18,leader && value>0?Yellow:value==0?new Color("8e7968"):ink,0,53);
            }
            Stat(f.Kills,607,f.Kills==maxKills);
            Stat(f.Assists,670,f.Assists==maxAssists);
            int damage=match.Dealt[f.Kind];
            pen.DrawRect(new(710,y-3,72,6),Ink);
            if(damage>0)pen.DrawRect(new(710,y-3,Math.Max(1,72f*damage/maxDamage),6),
                damage==maxDamage?Yellow:mine?Brass:f.Alive?Cyan:new Color("866b56"));
            Text(damage.ToString(),831,y,18,damage>0 && damage==maxDamage?Yellow:ink,1,43);
            Stat(match.Taken[f.Kind],890);
            Text($"{f.Dodges} / {f.Parries}",982,y,17,ink,0,86);
            Stat(match.Picked[f.Kind],1064);

            var titles=run.TitlesOf(f);
            if(hover)
            {
                string awards=titles.Count==0?"":"    ·    "+string.Join("   ",titles.Select(t=>Run.TitleNames[t]));
                tip=$"{f.Kind+1}번 {f.Name}    ·    남은 체력 {Math.Max(0,f.Hp)}/{f.MaxHp}    ·    정타 {f.Hits}회    ·    스킬 {f.Skill}"+awards;
            }
            float x=1108;
            for(int j=0;j<titles.Count;j++)
            {
                int t=titles[j];
                string name=Run.TitleNames[t];
                float w=UiForge.Face(15).GetStringSize(name,HorizontalAlignment.Left,-1,15).X+32;
                if(x+w+(j+1<titles.Count?38:0)>1324)
                {
                    Text($"+{titles.Count-j}",x+15,y,15,Brass);
                    break;
                }
                var tag=new Rect2(x,y-12,w,24);
                bool hot=tag.HasPoint(mouse);
                Slab(tag,hot || mine?new Color("60421a"):new Color("382d23"),4);
                PaintIcon(TitleStart+t,new Rect2(x+2,y-10,20,20),Brass);
                Text(name,tag.GetCenter().X+10,y,15,hot || mine?Yellow:White,0,w-26);
                if(hot)tip=name+"    ·    "+Run.TitleInfo[t];
                x+=w+5;
            }
        }
        pen.DrawLine(new(269,489),new(1331,489),Bronze,1);
        if(tip!=null)Text(tip,800,510,16,White,0,1028);
        else if(run.TrainingMask!=0)DrawGrowthReceipt();
        else
        {
            Text("처치 · 도움 · 준 피해 최댓값은 금색으로 표시",281,510,15,Brass,-1);
            Text("선수에 마우스를 올리면 상세 기록    ·    칭호에 올리면 획득 조건",1319,510,15,Soft,1);
        }
    }
}

using System;
using Godot;
using V=Godot.Vector2;

public sealed partial class Run
{
    public string BuildProgress(int id,int level,bool compact=false)
    {
        var m=Phase==Phase.Fight && Pick!=null?wagers[Pick.Kind].Build:default;
        int hurt=m.Fast?4:5;
        string progress;int units;
        switch(id)
        {
            case Triple:
                progress=$"정타 {m.Blows}/{(m.Blows/12+1)*12}";units=TripleUnits(m.Blows/12+1);break;
            case Pain:
                progress=$"피격 {m.Hurt}/{hurt}";units=PainUnits(Phase==Phase.Fight && Pick!=null && Pick.Hp*100<=Pick.MaxHp*35);break;
            case Mirror:
                progress=$"반격 {Bits(m.Revenge)}명";units=MirrorUnits;break;
            case Smoke:
                int left=2-m.Evaded%2;
                progress=$"회피 {m.Evaded%2}/2";
                if(!compact)progress+=$" · {m.Dodge}연속"+(m.Guard?" 보호":"");
                units=DodgeUnits(m.Dodge+left);break;
            case Resonance:
                int charge=m.Mana/3;
                int need=(m.Cast/3+1)*3;
                progress=$"시전 {m.Cast}/{(charge>0?m.Cast+1:need)}";
                units=(charge==0 || m.Cast+1==need?CastUnits(need/3):0)+charge*10;break;
            case Grail:
                progress=$"표식 {Bits(m.Plague|m.Spread)}명";units=GrailUnits;break;
            case Abyss:
                progress="직접 ×"+(DirectFall+m.OtherFalls);units=20*(DirectFall+m.OtherFalls);break;
            case Narrow:
                if(Phase==Phase.Fight && Pick!=null && NarrowWin(Pick)){progress="생존 시";units=NarrowUnits;}
                else if(m.Danger==0){progress="체력 70%↓";units=WarningUnits;}
                else if(m.Danger==1){progress="체력 40%↓";units=CriticalUnits-WarningUnits;}
                else {progress=m.Awakened?"20%↓ 생존":"10%↓ 생존";units=NarrowUnits;}
                break;
            default:return "";
        }
        return $"{progress}  +{AwardAmount(id,level,units,ref m):N0}G";
    }
    public static string ComboText(int id)=>id switch
    {
        Triple=>"잔상·그림자  |  전환 정타 2회당 목표 1칸 진행",
        Pain=>"강철의 육체  |  위기 보상 직후 목표가 4회로 감소",
        Mirror=>"카운터 잭팟  |  반격 성공 시 다른 표식 하나도 회수",
        Smoke=>"곡예사  |  발동 시 다음 피격에도 연속 회피 유지",
        Resonance=>"마력검  |  전환 시전 3회당 다음 실제 시전에 0.5배 추가",
        Grail=>"조의금  |  직접 건 표식을 가까운 적에게 한 번 전파",
        Abyss=>"구경값  |  남이 낙사시킬 때마다 다음 직접 낙사 +1배",
        Narrow=>"두 번째 심장  |  패시브 발동 후 기준이 20%로 완화",
        _=>""
    };
    public bool Paired(int id)=>id switch
    {
        Triple=>Cards.Contains(Image)||Cards.Contains(Shadow),Pain=>Cards.Contains(Steel),
        Mirror=>Cards.Contains(CounterJackpot),Smoke=>Cards.Contains(Acrobat),
        Resonance=>Cards.Contains(Spellblade),Grail=>Cards.Contains(Wake),
        Abyss=>Cards.Contains(Gawk),Narrow=>Cards.Contains(SecondHeart),_=>false
    };
    public static string MilestoneRule(int id)=>id switch
    {
        Triple=>"정타 12회마다 판돈 1 → 1.75 → 2.5배…",
        Pain=>"피격 5회마다 0.95배 · 체력 35% 이하면 2.4배",
        Mirror=>"패링한 적에게 다음 정타 적중 시 판돈 0.4배",
        Smoke=>"지급 시 연속 회피 1 / 2 / 3회 이상 → 0.2 / 0.6 / 1.7배",
        Resonance=>"실제 스킬 3회마다 판돈 0.8 → 1.45 → 2.1배…",
        Grail=>"상태이상을 건 적이 죽으면 판돈 0.85배 · 적마다 한 번",
        Abyss=>"외곽 적 정타 0.55배 · 직접 낙사 5배 · 남의 낙사 0.85배",
        Narrow=>"체력 70%↓ 1배 · 40%↓ 추가 1.5배 · 10%↓ 생존 5.5배",
        _=>""
    };
}

public partial class Game
{
    string BaseTrigger(int id)=>id switch
    {
        0=>"정타 3회",Run.Pain=>"피격",4=>"패링",1=>"실제 회피 2회",8=>"스킬",11=>"상태이상",10=>"낙사",46=>"빈사 생존",_=>""
    };
    void BonusTip(int id,Rect2 r,int level,bool lesson,bool example)
    {
        float x=r.Position.X,y=r.Position.Y;
        Text($"{BaseTrigger(id)}  +{CardEffect(id,level)}",x+163,y+79,18,White,-1,350);
        Text(run.BuildProgress(id,level),x+163,y+108,21,Yellow,-1,350);
        Text($"추가 수당  ·  판돈 배수에 레벨 ×{Run.LevelRate(level)} 적용",x+163,y+135,15,Soft,-1,352);
        pen.DrawLine(new(x+16,y+157),new(x+522,y+157),Bronze);
        Text(Run.MilestoneRule(id),x+270,y+181,18,White,0,505);
        bool extra=id is 10 or 46;
        if(extra)Text(id==10?"바깥 25%의 적에게 표식 표시 · 후원품 낙사는 1배":
            "피해를 받으면 단계별로 경기당 한 번 · 회복해도 유지",x+270,y+209,16,Soft,0,504);
        Text(Run.ComboText(id),x+270,y+(extra?239:213),17,run.Paired(id)?Cyan:Brass,0,505);
        if(!lesson)return;
        Text(StarterAction(id),x+270,y+248,17,Yellow,0,502);
        Text((example?"첫 구매 시 다음 경기":"이번 경기")+"  ·  첫 연계 1회 판돈의 40% 추가",x+270,y+274,16,Soft,0,504);
    }
    void BuildTargets(Fighter f,V left,float width)
    {
        int marks=run.BuildMarks(f);
        if(run.Series && f!=run.Pick && run.Pick is {Alive:true} && run.Cards.Contains(10) && Run.InCliffZone(f))marks|=4;
        for(int i=0;i<3;i++)
        {
            if((marks&(1<<i))==0)continue;
            var rect=new Rect2(left+new V(width+4,-5),new V(22,22));
            DrawEtching(i==0?4:i==1?11:10,rect,i==0?Yellow:i==1?Cyan:Red);
            occupied.Add(rect);
            width+=24;
        }
    }
}

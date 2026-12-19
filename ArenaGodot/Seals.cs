using Godot;
using System;
using System.Collections.Generic;
using V=Godot.Vector2;

// What the renewals have granted, kept on screen as wax seals along the bottom
// left of the arena. Hovering a seal names the clause. Everything is read from the run.
public partial class Game
{
    record Seal(int Shape,Color Wax,string Name,string Detail,int Count);
    List<Seal> Seals()
    {
        var list=new List<Seal>();
        if(run.StakeCap>0)
            list.Add(new(0,new("b0242b"),run.AllIn?"올인 허가":$"판돈 한도 {Run.StakeShares[run.StakeCap]}%",
                run.AllIn?$"잔액 전부를 걸 수 있다 (빚의 {Run.TableShares[run.StakeCap]}%까지)":$"판돈을 가진 돈의 {Run.StakeShares[run.StakeCap]}%(적어도 빚의 {Run.BaseShare}%), 빚의 {Run.TableShares[run.StakeCap]}%까지 걸 수 있다",run.StakeCap));
        if(run.ItemBonus>0)
            list.Add(new(1,new("3d7a3a"),$"후원품 칸 +{run.ItemBonus}",$"경기에 들고 가는 후원품 {Run.BaseItemSlots}칸 → {run.ItemCap}칸",run.ItemBonus));
        if(run.PocketBonus>0)
            list.Add(new(2,new("2c5b8f"),$"안주머니 +{run.PocketBonus}",$"소모품 주머니 {run.PocketCap}칸",run.PocketBonus));
        if(run.Fortune>0)
            list.Add(new(3,new("6b3a8c"),$"이변 +{run.Fortune}",$"지목 선수의 회피·패링·치명타 +{run.Fortune*.5f:0.#}%p",(run.Fortune+Run.FortuneStep-1)/Run.FortuneStep));
        int chains=run.ComboLevels[0]-Run.ComboStart[0];
        if(chains>0)
            list.Add(new(4,new("a8741e"),$"연계 강화 ×+{chains}",
                $"2줄 ×{run.ComboLevels[0]} · 3줄 ×{run.ComboLevels[1]} · 4줄 ×{run.ComboLevels[2]} · 5줄 ×{run.ComboLevels[3]} · 대이변 ×{run.ComboLevels[Run.Upheaval]}",chains));
        // Standing favours from the white notes, each in its own wax.
        for(int i=0;i<Run.PerkNotes.Length;i++)
            if(run.Has(Run.PerkNotes[i].Id))
                list.Add(new(i%5,Color.FromHsv((i*.19f+.07f)%1f,.62f,.62f),Run.PerkNotes[i].Name,Run.PerkNotes[i].Gain,1));
        if(run.SealCard>=0)
            list.Add(new(2,new("c9a227"),"재발동 인장",Run.Traits[run.SealCard].Name+": 경기마다 처음 세 번의 발동이 두 배",1));
        if(run.Signed>=0)
            list.Add(new(0,new("1f6f6a"),"전속 계약",run.SignedName+"을(를) 지목한 경기는 모든 카드 ×1.5 · 죽으면 끝",1));
        // Clauses of the pact in force, in the lender's red.
        (Run.Oath Id,string Name,string Detail)[] oaths=
        {
            (Run.Oath.FirstBlood,"퍼스트킬 내기","내 선수가 따내면 돈, 남이 따내면 빚"),
            (Run.Oath.Unbeaten,"무패 서약","세 경기 무사망이면 다음 빚 −15%, 죽으면 빚 +10%"),
            (Run.Oath.LongShot,"역배 서약","생존 배당 ×1.5 · 전투력 5위 이하만 지목"),
            (Run.Oath.BeastNight,"맹수의 밤","매 경기 맹수 난입 · 사냥 보상 ×3"),
            (Run.Oath.Bloodbath,"피바다 조항","모든 카드 ×1.5 · 생존자 한 명 감소"),
            (Run.Oath.Rebond,"되빚","경기마다 남은 빚 +12%"),
            (Run.Oath.Leash,"목줄","첫 경기 배당 ×3 · 전투력 4~6위만 지목")
        };
        foreach(var o in oaths)
            if(run.Sworn(o.Id))list.Add(new(4,new("8e1414"),o.Name,o.Detail,1));
        // Red notes that hold until the pact ends or the next match settles.
        var red=new Color("8e1414");
        if(run.Hoard)list.Add(new(0,red,"고리 예금",$"이번 계약 동안 예치 이자 {Run.InterestRate*2}% · 상한 {Run.InterestCap*2}G",1));
        if(run.Bloody)list.Add(new(4,red,"피의 계약","이번 계약 동안 처치로 터진 카드 수당 ×2",1));
        if(run.Extended)list.Add(new(3,red,"기한 연장","이번 계약 상환 기한 +1일",1));
        if(run.Doubled)list.Add(new(0,red,"목숨값 두 배","이번 경기 생존 보상 ×2 · 죽으면 빚 + 판돈의 50%",1));
        if(run.Marked)list.Add(new(3,red,"살생부","이번 경기 전투력 1위가 탈락하면 돈, 살아남으면 빚",1));
        // Signed at the desk but not yet in force.
        if(run.Clause>=0)
            list.Add(new(2,new("5a2020"),"다음 계약 특약 · "+Run.Deals[run.Clause].Name,run.DealGain(run.Clause)+" · "+run.DealCost(run.Clause),1));
        return list;
    }
    // One row along the bottom left of the arena, just above the betting strip;
    // a long list wraps upward.
    const int SealsPerRow=12;
    static V SealAt(int i)=>new(38+i%SealsPerRow*52,518-i/SealsPerRow*54);
    const float SealR=22;

    void DrawSeals()
    {
        if(help || phase==Phase.Result)return;
        var list=Seals();
        for(int i=0;i<list.Count;i++)WaxSeal(SealAt(i),list[i],(mouse-SealAt(i)).Length()<SealR+4);
    }
    void DrawSealTip()
    {
        if(help || phase==Phase.Result)return;
        var list=Seals();
        for(int i=0;i<list.Count;i++)
        {
            if((mouse-SealAt(i)).Length()>=SealR+4)continue;
            var s=list[i];
            float w=Math.Max(240,Math.Min(560,22+Math.Max(s.Detail.Length,s.Name.Length)*15));
            var at=new V(Math.Clamp(SealAt(i).X-30,8,1592-w),SealAt(i).Y-SealR-76);
            Box(new(at,new V(w,62)),new Color("17110d"),s.Wax.Lightened(.35f),false);
            Text(s.Name,at.X+14,at.Y+19,18,s.Wax.Lightened(.55f),-1,w-28);
            Text(s.Detail,at.X+14,at.Y+44,16,White,-1,w-28);
            return;
        }
    }

    // A pooled blob of wax with a ragged rim, a pressed ring and the clause's mark.
    void WaxSeal(V m,Seal s,bool hot)
    {
        float r=SealR*(hot?1.12f:1);
        var rim=new V[22];
        for(int k=0;k<rim.Length;k++)
        {
            float a=k*Mathf.Tau/rim.Length;
            float wob=1+.09f*MathF.Sin(k*2.7f+s.Shape*1.3f)+.06f*MathF.Sin(k*5.1f+s.Shape);
            rim[k]=m+new V(MathF.Cos(a),MathF.Sin(a))*r*wob;
        }
        pen.DrawColoredPolygon(Shift(rim,new V(2,3)),new Color(0,0,0,.45f));
        pen.DrawColoredPolygon(rim,s.Wax.Darkened(.25f));
        var edge=new V[rim.Length+1];rim.CopyTo(edge,0);edge[^1]=rim[0];
        pen.DrawPolyline(edge,hot?Yellow:s.Wax.Lightened(.45f),hot?2.5f:1.5f);
        pen.DrawCircle(m,r*.8f,s.Wax);
        pen.DrawCircle(m+new V(-r*.25f,-r*.3f),r*.28f,new Color(1,1,1,.14f));
        var dark=s.Wax.Darkened(.5f);
        pen.DrawArc(m,r*.68f,0,Mathf.Tau,32,dark,2);
        float e=r*.42f;
        switch(s.Shape)
        {
            case 0: // a coin stamped with a bar
                pen.DrawArc(m,e*.8f,0,Mathf.Tau,24,dark,2.5f);
                pen.DrawLine(m+new V(0,-e*.55f),m+new V(0,e*.55f),dark,3);
                break;
            case 1: // a crate
                pen.DrawRect(new Rect2(m-new V(e*.75f,e*.75f),new V(e*1.5f,e*1.5f)),dark,false,2.5f);
                pen.DrawLine(m-new V(e*.75f,0),m+new V(e*.75f,0),dark,2);
                break;
            case 2: // a pouch
                pen.DrawPolyline(new[]{m+new V(-e*.7f,-e*.5f),m+new V(e*.7f,-e*.5f),m+new V(e*.5f,e*.75f),m+new V(-e*.5f,e*.75f),m+new V(-e*.7f,-e*.5f)},dark,2.5f);
                pen.DrawLine(m+new V(-e*.35f,-e*.85f),m+new V(e*.35f,-e*.85f),dark,2.5f);
                break;
            case 3: // a star
            {
                var p=new V[11];
                for(int k=0;k<11;k++){float a=-Mathf.Pi/2+k*Mathf.Pi/5;float rr=k%2==0?e:e*.42f;p[k]=m+new V(MathF.Cos(a),MathF.Sin(a))*rr;}
                pen.DrawPolyline(p,dark,2.5f);
                break;
            }
            default: // two links of chain
                pen.DrawArc(m+new V(-e*.38f,0),e*.48f,0,Mathf.Tau,18,dark,2.5f);
                pen.DrawArc(m+new V(e*.38f,0),e*.48f,0,Mathf.Tau,18,dark,2.5f);
                break;
        }
        if(s.Count>1)
        {
            var b=m+new V(r*.72f,r*.72f);
            pen.DrawCircle(b,9,new Color("17110d"));
            pen.DrawArc(b,9,0,Mathf.Tau,18,s.Wax.Lightened(.4f),1.5f);
            Text(s.Count.ToString(),b.X,b.Y,13,White);
        }
    }
    static V[] Shift(V[] p,V by){var q=new V[p.Length];for(int i=0;i<p.Length;i++)q[i]=p[i]+by;return q;}
}

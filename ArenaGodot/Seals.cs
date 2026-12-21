using Godot;
using System;
using System.Collections.Generic;
using V=Godot.Vector2;

// What the renewals have granted, kept on screen as wax seals along the bottom
// left of the arena. Hovering a seal names the clause. Everything is read from the run.
public partial class Game
{
    record Seal(int Shape,Color Wax,string Name,string Detail,int Count);
    // Active terms use this contract's numbers. The desk preview quotes the next one.
    IEnumerable<Seal> PactSeals()
    {
        static Seal RedNote(int id,string terms,int mark=4)=>new(mark,new("8e1414"),Run.Deals[id].Name,terms,1);
        if(run.Doubled)yield return RedNote(Run.DoubleLife,"첫 경기 생존 배당 ×2 · 탈락하면 판돈의 50%만큼 빚 추가",0);
        if(run.Marked)yield return RedNote(Run.HitList,$"첫 경기 {run.Favorite.Name} 탈락 시 원금 20% 감면 · 생존 시 원금 10% 추가",3);
        if(run.Bloody)yield return RedNote(Run.BloodPact,"처치 카드 수당 ×3 · 서명 시 원금의 15%를 빚에 추가");
        if(run.Extended)yield return RedNote(Run.Extension,$"상환 기한 +1{run.TermUnit} · {run.Deadline}일 차 마감",3);
        if(run.Sworn(Run.Oath.FirstBlood) && run.PactMatches==0)
            yield return RedNote(Run.FirstBet,"첫 경기 베팅 선수가 첫 처치 달성 시 원금 15% 감면 · 실패 시 원금 5% 추가");
        if(run.Sworn(Run.Oath.Unbeaten) && run.PactMatches<Run.Term && run.PactDeaths==0)
            yield return RedNote(Run.Unbeaten,$"연속 생존 {run.PactMatches}/{Run.Term}경기 · 성공 시 원금 25% 감면 · 탈락 시 원금 10% 추가");
        if(run.Sworn(Run.Oath.LongShot))yield return RedNote(Run.LongShot,"전투력 5~8위만 베팅 · 생존 배당 ×1.5 · 탈락마다 원금 10% 추가");
        if(run.Sworn(Run.Oath.BeastNight))yield return RedNote(Run.BeastNight,"매 경기 맹수 난입 · 베팅 선수가 맹수 처치 시 생존 배당 ×1.5");
        if(run.Sworn(Run.Oath.Bloodbath))yield return RedNote(Run.Bloodbath,"카드 수당 ×1.5 · 최종 생존자 1명 감소");
        if(run.Sworn(Run.Oath.Rebond))yield return RedNote(Run.Rebond,"서명 시 원금 25% 감면 · 매 경기 종료 후 남은 빚에 이자 15% 추가");
        if(run.Leashed)yield return RedNote(Run.Leash,"첫 경기 전투력 4~6위만 베팅 · 생존 배당 ×3 · 탈락 시 판돈만큼 빚 추가");
        if(run.Sworn(Run.Oath.Fury))yield return RedNote(Run.FuryDeal,"정타 15회 이상이면 연타 수당 ×3 · 미달 시 연타 수당 0");
        if(run.Sworn(Run.Oath.FirstGuard))yield return RedNote(Run.FirstGuardDeal,"첫 피격 전 회피 또는 패링 성공 시 반격 수당 ×3 · 실패 시 반격 수당 0");
        if(run.Sworn(Run.Oath.Cliff))yield return RedNote(Run.CliffDeal,"낙사 발생 시 나락 수당 ×4 · 낙사가 없으면 전체 카드 수당 절반");
        if(run.Sworn(Run.Oath.Plague))yield return RedNote(Run.PlagueDeal,"상태이상 2종 이상 유발 시 독 수당 ×4 · 미달 시 독 수당 0");
        if(run.Sworn(Run.Oath.Glory))yield return RedNote(Run.GloryDeal,"칭호 3개 이상이면 팟 ×3 · 칭호가 없으면 팟 몰수");
        if(run.Sworn(Run.Oath.Trio))yield return RedNote(Run.TrioDeal,"서로 다른 카드 3장 발동 시 연계 +2 · 미달 시 카드 수당 몰수");
        if(run.Sworn(Run.Oath.Delivery))yield return RedNote(Run.DeliveryDeal,"첫 지급형 후원품을 베팅 선수가 주우면 배당 ×2 · 가로채기·빗나감 ×0.5 · 미투척 기본 배당");
    }
    string PactProgress=>run.Sworn(Run.Oath.Delivery)?run.DeliveryStatus:run.NoteProgress;
    List<Seal> Seals()
    {
        var list=new List<Seal>();
        if(run.StakeCap>0 && !run.Has(Run.Perk.AllInPermit))
            list.Add(new(0,new("b0242b"),run.AllIn?"올인 허가":$"판돈 한도 {Run.StakeShares[run.StakeCap]}%",
                run.AllIn?$"잔액 전부를 걸 수 있다 (빚의 {Run.TableShares[run.StakeCap]}%까지)":$"판돈을 가진 돈의 {Run.StakeShares[run.StakeCap]}%(적어도 빚의 {Run.BaseShare}%), 빚의 {Run.TableShares[run.StakeCap]}%까지 걸 수 있다",run.StakeCap));
        if(run.ItemBonus>0 || run.PocketBonus>0)
            list.Add(new(1,new("3d7a3a"),"확장 주머니",$"후원품 {run.ItemCap}칸 · 술과 도구 {run.PocketCap}칸",Math.Max(run.ItemBonus,run.PocketBonus)));
        if(run.Fortune>0)
            list.Add(new(3,new("6b3a8c"),"행운의 흉터",$"이변 +{run.Fortune} · 베팅 선수의 힘·민첩·지능 +{run.Fortune*.5f:0.#}",(run.Fortune+Run.FortuneStep-1)/Run.FortuneStep));
        int chains=run.ComboLevels[0]-Run.ComboStart[0];
        if(chains>0)
            list.Add(new(4,new("a8741e"),$"위조 계약서 · 연계 +{chains}",
                $"2줄 ×{run.ComboLevels[0]} · 3줄 ×{run.ComboLevels[1]} · 4줄 ×{run.ComboLevels[2]} · 5줄 ×{run.ComboLevels[3]} · 대이변 ×{run.ComboLevels[Run.Upheaval]}",chains));
        // Standing favours from the white notes, each in its own wax.
        for(int i=0;i<Run.PerkNotes.Length;i++)
        {
            var note=Run.PerkNotes[i];
            if(!run.Has(note.Id) || note.Id is Run.Perk.Agitator or Run.Perk.BigSpender or Run.Perk.FourthTier)continue;
            string suffix=note.Id switch
            {
                Run.Perk.LeftHand when run.Cards.Count>0=>" · "+Run.Traits[run.Cards[0]].Name,
                Run.Perk.BloodBond=>$" · 현재 +{25*run.Fingers}%",
                Run.Perk.Tolerance=>$" · 오늘 {run.Drinks}/{run.DrinkCap}병",
                Run.Perk.Regular when run.FreeItem=>" · 무료 1개 남음",
                Run.Perk.Undertaker when run.FreeCard=>" · 무료 1장 남음",
                Run.Perk.Keepsake when run.KeepsakeGold>0=>$" · 이월 {run.KeepsakeGold}G",
                _=>""
            };
            list.Add(new(i%5,Color.FromHsv((i*.19f+.07f)%1f,.62f,.62f),note.Name+suffix,run.NoteEffect(i),1));
        }
        if(run.SealCard>=0)
            list.Add(new(2,new("c9a227"),"재발동 인장",Run.Traits[run.SealCard].Name+" · 매 경기 첫 3회 수당 ×2",1));
        if(run.Signed>=0)
            list.Add(new(0,new("1f6f6a"),"전속 계약 · "+run.SignedName,$"재베팅 시 수당 +{50*(run.SignedWins+1)}% · 재베팅마다 +50% 누적 · 사망 시 종료",1));
        list.AddRange(PactSeals());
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
            float textWidth=font.GetStringSize(s.Detail,HorizontalAlignment.Left,-1,17).X;
            float w=Mathf.Clamp(32+Mathf.Max(textWidth,font.GetStringSize(s.Name,HorizontalAlignment.Left,-1,18).X),240,558);
            int rows=textWidth>w-28?2:1;
            float h=43+rows*22;
            var at=new V(Math.Clamp(SealAt(i).X-30,8,1592-w),SealAt(i).Y-SealR-h-10);
            Box(new(at,new V(w,h)),new Color("17110d"),s.Wax.Lightened(.35f),false);
            Text(s.Name,at.X+14,at.Y+19,18,s.Wax.Lightened(.55f),-1,w-28);
            Paragraph(s.Detail,at.X+14,at.Y+44,17,w-28,White,rows,22);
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

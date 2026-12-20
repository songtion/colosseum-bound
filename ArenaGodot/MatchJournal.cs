using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    // Only the events are saved. All balances and awards belong to Run.
    enum Moment { Throw, Miss, Delivery, Pot, Cash, Debt, Out, Dodge, Strike, Exit, Risk }
    sealed record Entry(int Tick,Moment Kind,string Title,string Note,int Pot,int Amount=0,
        int Item=-1,int Card=-1,bool Mine=false,int Sender=0,string Source=null);
    sealed record MatchRecap(Entry[] Rows,Entry Strike,int[] Smoke);
    readonly List<Entry> journal=new();
    readonly int[] smokeUntil=new int[8];
    Entry strongest;
    string finalBlow;
    const int JournalLimit=2048;

    void ClearRecap()
    {
        journal.Clear();
        strongest=landing=null; finalBlow=null;
        recapTab=BoardTab;sponsorPage=0;
        sponsorRows=null;
        Array.Clear(smokeUntil);
        match.OnDelivery-=LogDelivery;
        match.OnDelivery+=LogDelivery;
    }
    MatchRecap SaveRecap()=>phase is Phase.Fight or Phase.Result
        ? new(journal.ToArray(),strongest,smokeUntil) : null;
    void RestoreRecap(MatchRecap data)
    {
        if(phase==Phase.Result)SkipSettle();
        if(data==null || phase is not (Phase.Fight or Phase.Result))return;
        sponsorRows=null;
        bool Valid(Entry e)=>e is {Tick:>=0,Title:{Length:<=160},Note:{Length:<=768},Item:>=-1,Card:>=-1}
            && e.Source is not {Length:>96} && e.Tick<=match.CurrentTick && e.Item<Run.Items.Length && e.Card<Run.Traits.Length && Enum.IsDefined(e.Kind)
            && (e.Item>=0)==(e.Kind is Moment.Throw or Moment.Miss or Moment.Delivery);
        if(data.Rows is {Length:<=JournalLimit} && data.Rows.All(Valid))journal.AddRange(data.Rows);
        if(Valid(data.Strike))strongest=data.Strike;
        if(data.Smoke is {Length:8})data.Smoke.CopyTo(smokeUntil,0);
    }
    void Append(Entry row)
    {
        sponsorRows=null;
        if(journal.Count==JournalLimit)journal.RemoveAt(0);
        journal.Add(row);
    }
    static string Seconds(int tick)=>$"{tick/60d:0.00}초";
    string MySeat=>lockedBets.FirstOrDefault(b=>b.Id==localPeer).Name ?? "나";
    void LogDebt(string why,int gold)
    {
        if(phase is Phase.Betting or Phase.Fight or Phase.Result)
            Append(new(match.CurrentTick,Moment.Debt,why,$"빚 {gold:+#;-#;0}G · 남은 빚 {run.Due}G",run.Pot,gold));
        DebtFx(why,gold);
    }
    void LogPayment(Run.Payment p)
    {
        if(p.Key=="생존")return;
        int card=-1;
        var names=new List<string>();
        for(int i=0;i<run.Cards.Count;i++)
        {
            if((p.Mask & (1<<i))==0)continue;
            int id=run.Cards[i];
            names.Add(Run.Traits[id].Name);
            if(card<0 || card is Run.HighRoller or Run.Cautious or Run.AllFunds)card=id;
        }
        string title=p.ActionName??p.Key;
        if(p.Key==Run.StarterAward && run.FirstPurchase is {Card:var starter})
        {
            card=starter;
            title+=$"   /   {Run.Traits[starter].Name} → "+(starter==4?"반격":starter==0?"스킬":"정타");
        }
        if(p.Opponent!=null && p.Opponent!=p.Who && p.Pending)title+="  ·  "+p.Opponent.Name;
        if(names.Count>0)title+="   /   "+string.Join(" · ",names);
        // The receipt is a delta. A bigger chain has already increased the
        // previous awards, so no separate payment is added for that increase.
        if(p.Combo!=null)title+=$"    {p.Combo} ×{p.Factor}";
        if(p.Revalued>0)title+=" ↑";
        string source=p.Key switch
        {
            "판 곱"=>run.PotMultiplierNames!=""?run.PotMultiplierNames:"판 곱",
            "유언장" when run.Has(Run.Perk.Condolence)=>p.Mask==0?"조의금 규약":"유언장·조의금 규약",
            _=>p.Key
        };
        if(p.Key=="유언장" && source!=p.Key)title=source;
        Append(new(match.CurrentTick,p.Pending?Moment.Pot:Moment.Cash,title,p.Expression??p.Key,run.Pot,p.Gold,Card:card,Source:source));
    }
    void LogCombat(Fighter actor,Fighter other,string action,int amount)
    {
        if(phase!=Phase.Fight)return;
        int tick=match.CurrentTick;
        var pick=run.Pick;
        if(action=="회피" && smokeUntil[actor.Kind]>tick)
        {
            smokeUntil[actor.Kind]=0;
            Append(new(tick,Moment.Dodge,actor.Name+" 회피",other.Name+"의 공격",run.Pot));
        }
        if(action=="처치" && other==pick)
        {
            string title=pick.Fallen?"경기장 밖으로 추락":finalBlow??$"처치 기록  ·  {actor.Name}";
            Append(new(tick,Moment.Out,title,$"판돈 {run.TotalStake}G + 팟 {run.Pot}G 몰수",0,run.Pot));
        }
        else if(action=="처치" && (other.Fallen || actor==pick))
        {
            // A shove can be credited to a nearby fighter. Report the fall
            // without assigning a cause to a preceding throw.
            string title=other.Fallen?$"{other.Name} 낙사":$"{actor.Name} → {other.Name} 처치";
            Append(new(tick,Moment.Exit,title,$"생존 {match.Alive}명",run.Pot));
        }
        if(action is not ("정타" or "지속 피해" or "돌발" or "유품 타격"))return;
        if(other==pick && !pick.Alive)
            finalBlow=$"{actor.Name} → {pick.Name}    {action} {amount}    ·    체력 0";
        if(action=="정타" && actor==pick && amount>(strongest?.Amount??0))
            strongest=new(tick,Moment.Strike,$"{actor.Name} → {other.Name}   정타 {amount} 피해",
                $"상대 체력 {other.Hp} / {other.MaxHp}",run.Pot,amount);
        // An observed low-health moment, not a claim that any throw could save a pick.
        if(other==pick && pick.Alive && pick.Hp*4<=pick.MaxHp && run.ItemKindsHeld>0)
        {
            journal.RemoveAll(r=>r.Kind==Moment.Risk);
            string held=string.Join(" · ",Enumerable.Range(0,run.Inventory.Length).Where(i=>run.Inventory[i]>0).Select(run.ItemLabel));
            Append(new(tick,Moment.Risk,$"{pick.Name} 체력 {pick.Hp}/{pick.MaxHp}   ·   손에 남은 {held}",
                "체력이 25% 이하일 때 손에 후원품이 남아 있었어.",run.Pot));
        }
    }

    // Match settlement consumes the contract. Keep its name on the receipt,
    // including when the throw came from a teammate.
    string ItemReceipt(int item)=>match.RelicOwner(item) is string name
        ? name+"의 "+Run.Items[item] : run.ItemLabel(item);
    void LogThrow(int item)=>Append(new(match.CurrentTick,Moment.Throw,$"{MySeat}   ·   {run.ItemLabel(item)} 투척",
        "투척 시점",run.Pot,Item:item,Mine:true,Source:ItemReceipt(item)));
    void LogMiss(int item,string note)
    {
        run.MissDelivery(item);
        Append(new(match.CurrentTick,Moment.Miss,$"{MySeat}   ·   {ItemReceipt(item)} 빗나감",
            note,run.Pot,Item:item,Mine:true,Source:ItemReceipt(item)));
    }

    // Only changes between the two callbacks come directly from this delivery.
    // Any later card procs are separate rows in simulation order.
    Entry landing;
    string claspEffect;
    int hpBefore,attackBefore;
    float stunBefore,poisonBefore;
    System.Numerics.Vector2 pushBefore;
    void LogDelivery(Fighter f,int item,int sender,bool begin)
    {
        if(phase!=Phase.Fight)return;
        if(begin)
        {
            string name=sender==0?MySeat:lockedBets.FirstOrDefault(b=>b.Id==sender).Name ?? "협동 선수";
            string receipt=Run.ItemMode[item]==0 && !match.IsRemoteThrow && !run.Bets.Contains(f)?" 가로챔":"";
            landing=new(match.CurrentTick,Moment.Delivery,$"{name} → {f.Name}{receipt}",Run.Items[item],run.Pot,
                Item:item,Mine:!match.IsRemoteThrow,Sender:sender,Source:ItemReceipt(item));
            claspEffect=null;
            hpBefore=f.Hp;attackBefore=f.AttackUp;poisonBefore=f.Ailments[0];stunBefore=f.Stun;pushBefore=f.Push;
            Append(landing);
            return;
        }
        if(landing==null)return;
        if(item==8)smokeUntil[f.Kind]=match.CurrentTick+300;
        string effect=item switch
        {
            0=>$"체력 +{f.Hp-hpBefore}",
            1=>"공격 +40% · 화상",
            2=>"피해 감소 +35%p",
            3=>"무기에 중독 누적",
            4=>"무기에 동상 누적",
            5=>"무기에 감전 누적",
            6=>"8초간 이속·공속 +35%",
            7=>"공속 +30% · 방어력 −15",
            8=>"5초 안에 첫 공격 회피",
            9=>"패링 확률 +15%p",
            10=>"2.5초 동안 이동 불가",
            11=>"6초간 방어력 −20",
            12=>"7초간 미끄러짐",
            13=>f.Stun>stunBefore?"1.2초 기절":"기절 연장 없음",
            14=>"8초간 받는 피해 +30%",
            15=>"3초간 이동 불가",
            16=>"4초간 공격 40% 빗나감",
            17=>"12초간 집중 표적",
            18=>"받는 피해 −15%",
            19=>"10초간 현상금 표적",
            20 or 25=>f.Fallen?"낙사":pushBefore==f.Push?"밀림 없음":item==20?"바깥쪽으로 끌림":"바깥쪽으로 밀림",
            21=>f.Hp>hpBefore?$"체력 +{f.Hp-hpBefore}":f.AttackUp>attackBefore?"공격 +30%":
                f.Stun>stunBefore?"2초 기절":f.Ailments[0]!=poisonBefore?"중독":"확인된 변화 없음",
            22=>"맹수 우리 개방",
            23=>$"체력 −{hpBefore-f.Hp}",
            24=>"무기 2개 · 주머니 2개",
            27=>f.Relic==27?"안전한 땅 없음 · 다음 피격 회피":"적 뒤로 이동",
            28=>"4초간 치명상 1회 방지",
            29=>"관통 찌르기",
            30=>claspEffect??"바닥 후원품 탐색",
            31=>"다음 기본 공격 추가타",
            32=>"다음 기본 공격 전방 검기",
            33=>"4초간 공속 +40% · 방어 −20%",
            34=>"다음 주문 절반 위력으로 복제",
            _=>Run.ItemInfo[item]
        };
        int index=journal.LastIndexOf(landing);
        if(index>=0)journal[index]=landing with {Note=effect,Amount=run.Pot-landing.Pot};
        landing=null;
    }
    // An unconfirmed throw can still be rolling when the last victim falls.
    void FinishThrows()
    {
        foreach(var sent in journal.Where(r=>r.Kind==Moment.Throw).ToArray())
            if(!journal.Any(r=>r.Mine && r.Item==sent.Item && r.Tick>=sent.Tick && r.Kind is Moment.Delivery or Moment.Miss))
                LogMiss(sent.Item,"경기 종료까지 적용 기록 없음");
    }

    void DrawDelivery()
    {
        var row=journal.LastOrDefault(e=>e.Item>=0);
        if(row==null)return;
        ItemIcon(row.Item,new(42,585),46);
        bool landed=row.Kind==Moment.Delivery;
        var first=row;
        int count=1;
        if(landed && Run.ItemMode[row.Item]==2)
        {
            count=0;
            foreach(var e in journal)
                if(e.Kind==Moment.Delivery && e.Tick==row.Tick && e.Item==row.Item && e.Sender==row.Sender)
                {
                    if(count++==0)first=e;
                }
        }
        string who=landed?$"{row.Title}  ·  {row.Source??Run.Items[row.Item]}":row.Title;
        Text(Seconds(row.Tick),77,572,14,Soft,-1,73);
        Text(who+(count>1?$" 외 {count-1}명":""),153,572,17,landed?Cyan:White,-1,300);
        Text(row.Kind==Moment.Throw?"적용 대기":row.Note,77,598,15,row.Kind==Moment.Miss?Red:Soft,-1,209);
        int after=row.Pot+row.Amount;
        string pot=first.Pot==after?$"당시 팟 {first.Pot}G":$"팟 {first.Pot} → {after}G";
        Text(pot,455,598,16,first.Pot==after?Soft:Yellow,1,161);
    }
}

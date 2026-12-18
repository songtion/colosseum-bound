using System;
using System.Linq;
using System.Numerics;

public sealed partial class Battle
{
    // The pickup log distinguishes a thrown potion from a fighter's own healing.
    internal bool HasSupply(Fighter f) => _pickups.Exists(p=>p.Day==Day && p.Kind==f.Kind && p.Item<FavorItem && !Run.Hostile(p.Item));
    internal int CurrentTick => _ticks;
}

public sealed partial class Run
{
    // Stable positions in Run.Traits, also used as IDs in saved contracts.
    const int Upset=6, Acrobat=14, CounterJackpot=15, Collection=16, Betrayal=18,
        ContractKill=19, GroupSurvival=20, Will=21, LastBreath=22;

    public struct Wager
    {
        public int DodgeUntil { get; set; }
        public int PassiveUntil { get; set; }
        public int Earned { get; set; }
        // 0 = no counter. A positive kind+1 awaits the first attack, negative
        // means it has started.
        public int Counter { get; set; }
        // Cards that have paid in this match, by slot. Older saves kept a
        // positional chain in LinkSlot, LinkLen and LinkTick; those are unused.
        public int Fired { get; set; }
        public int LinkSlot { get; set; }
        public int LinkLen { get; set; }
        public int LinkTick { get; set; }
    }
    readonly Wager[] wagers = new Wager[8];

    // A duplicate is worth more than a second card: Lv2 pays triple, Lv3 five times.
    public static readonly int[] LevelPay={1,3,5};
    public static int LevelRate(int level) => LevelPay[Math.Clamp(level,1,MaxCardLevel)-1];
    public int CardValue(int slot) => (int)Math.Min(int.MaxValue,
        (long)Traits[Cards[slot]].Gain*LevelRate(CardLevels[slot])*(Cards[slot]==TwinCard?2:1));

    // Tags and chains are one rule. Within one match, every card of one tag
    // that has paid at least once joins that tag's chain; order, timing and
    // place in the rack do not matter. A payment is multiplied by the longest
    // chain among the cards that fire with it. A brand counts as the card's tag.
    public const int MaxLink=5;
    // Cards in the rack that share this slot's tag, itself included.
    public int TagMates(int slot)
    {
        int n=0;
        for(int i=0;i<Cards.Count;i++) if(SlotTag(i)==SlotTag(slot)) n++;
        return Math.Min(MaxLink,n);
    }
    int ChainOf(int fired,int slot)
    {
        int n=0;
        for(int i=0;i<Cards.Count;i++) if((fired & 1<<i)!=0 && SlotTag(i)==SlotTag(slot)) n++;
        return Math.Min(MaxLink,n);
    }
    int Link(ref Wager w,int mask,out string name)
    {
        name=null;
        w.Fired|=mask;
        int length=0;
        for(int i=0;i<Cards.Count;i++) if((mask & 1<<i)!=0) length=Math.Max(length,ChainOf(w.Fired,i));
        if(length<2) return 1;
        name=Combos[length-2];
        return ComboLevels[length-2];
    }
    // Slots of the backed fighter's cards that have paid in this match.
    public int FiredMask => Phase==Phase.Fight && Pick is {} p ? wagers[p.Kind].Fired : 0;
    public int ChainNow(int slot) => ChainOf(FiredMask,slot);

    void ActionEvent(Fighter a,Fighter b,string key,int value)
    {
        OnEvent?.Invoke(a,b,key,value);
        if(key=="역전기") key="패시브"; // Finishers also emit their own single skill event.
        Cheer(key);
        if(key is "회피" or "패링") wagers[b.Kind].Counter=0; // Opponent's strike failed.
        if(key=="처치" && Bets.Contains(b)) Bereave(b,a);
        // Card money rides on the pick. Once it is dead nothing more is earned,
        // not even from the poison it left behind.
        if(!Bets.Contains(a) || !a.Alive) return;
        ref var w=ref wagers[a.Kind];
        int now=Match.CurrentTick;
        if(key is "공격" or "스킬")
        {
            // A second windup, a miss or a change of target forfeits the counter.
            w.Counter=w.Counter==b.Kind+1 ? -w.Counter : 0;
        }
        bool dot=key=="지속 피해" && a.DamageElement is 0 or 3;
        int mask=0;
        long total=0;
        var parts=new System.Collections.Generic.List<string>();
        for(int i=0;i<Cards.Count;i++)
        {
            int id=Cards[i];
            bool matches=id switch
            {
                Acrobat=>key=="정타" && w.DodgeUntil>0 && now<=w.DodgeUntil,
                CounterJackpot=>key=="정타" && w.Counter!=0 && Math.Abs(w.Counter)==b.Kind+1,
                Collection=>dot,
                Betrayal=>key=="정타" && !Bets.Contains(b) && Match.HasSupply(b),
                ContractKill=>key=="처치" && a!=b && b.Power==Match.Fighters.Max(f=>f.Power),
                LastBreath=>key is "정타" or "스킬" && now<w.PassiveUntil,
                GroupSurvival or Will or Upset=>false,
                // Ticks are paid only by the collection card. They never count
                // as an actual hit, consume a dodge or advance a hit streak.
                _=>!dot && Traits[id].When(a,key)
            };
            if(!matches) continue;
            long gold=CardValue(i);
            if(gold<=0) continue;
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+gold+"G");
        }
        string comboNames=null;
        int combo=total>0 ? Link(ref w,mask,out comboNames) : 1;
        if(total>0)
            Pay(a,dot?"지속 피해":key,(int)Math.Min(int.MaxValue,total),mask,
                label:dot?"독촉장":null,opponent:b,terms:string.Join(" + ",parts),combo:combo,comboName:comboNames);
        // Record windows even if no card listens to their opening event yet.
        switch(key)
        {
            case "회피": w.DodgeUntil=now+120; break;
            case "패시브": w.PassiveUntil=now+240; break;
            case "패링": w.Counter=b.Kind+1; break;
            case "정타":
                w.DodgeUntil=0;
                w.Counter=0;
                break;
        }
    }

    // The pick died. The stake and the whole pot are gone. Only a will saves a share.
    void Bereave(Fighter pick,Fighter killer)
    {
        int will=Cards.IndexOf(Will);
        int earned=Pot;
        Forfeit=Pot;
        Pot=0;
        if(Forfeit>0) OnForfeit?.Invoke(Forfeit);
        if(will>=0 && earned>0)
        {
            int share=50*CardLevels[will]*(TwinCard==Will?2:1);
            Pay(pick,"유언장",(int)Math.Min(int.MaxValue,(long)earned*share/100),1<<will,opponent:killer,
                terms:$"카드 수익 {earned}G × {share}%");
        }
        int policy=Insured ? TotalStake/2 : 0;
        if(policy>0) Pay(pick,"보험 증서",policy,0,opponent:killer,terms:$"판돈 {TotalStake}G × 50%");
    }

    void SurvivalCards(Fighter pick)
    {
        int mask=0;
        long total=0;
        var parts=new System.Collections.Generic.List<string>();
        for(int i=0;i<Cards.Count;i++)
        {
            int id=Cards[i];
            long gold=id switch
            {
                GroupSurvival=>(long)CardValue(i)*(Match.Alive-1),
                Upset=>BaseOdds(pick)>=UpsetOdds ? CardValue(i) : 0,
                _=>Traits[id].When(pick,"생존") ? CardValue(i) : 0
            };
            if(gold<=0) continue;
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+gold+"G");
        }
        if(total>0) Pay(pick,"생존 카드",(int)Math.Min(int.MaxValue,total),mask,terms:string.Join(" + ",parts));
        // The weakest fighter of the day lived. Everything the cards earned is paid again.
        int earned=wagers[pick.Kind].Earned;
        if(earned>0 && pick.Power==Match.Fighters.Min(f=>f.Power))
            Pay(pick,"대이변",(int)Math.Min(int.MaxValue,(long)earned*(ComboLevels[Upheaval]-1)),0,
                terms:$"카드 수익 {earned}G ×{ComboLevels[Upheaval]}");
    }

    // Every card payment of the match is multiplied by the betting tier.
    // Survival returns stake × odds. Refunds are flat.
    void Pay(Fighter who,string key,int basis,int mask,string label=null,Fighter opponent=null,
        string terms=null,int quarters=0,int combo=1,string comboName=null)
    {
        bool survival=key=="생존", frenzied=false;
        bool extra=key is "유언장" or "보험 증서" or "살생부" or "예치 이자" or "대이변";
        long gold=basis;
        string expression;
        if(key=="예치 이자") expression=$"예치 이자   건 돈 {Stake}G · 남긴 돈 {Reserve}G 중 적은 쪽 ×{SavingsRate}%";
        else if(key=="살생부") expression=$"살생부   {Favorite.Name} 탈락";
        else if(survival)
        {
            gold=gold*quarters/4;
            expression=$"생존   판돈 {basis}G {FormatOdds(quarters)}";
        }
        else expression=(label??key)+"   "+(terms??basis+"G");
        if(!extra && !survival)
        {
            int tier=Tier;
            if(tier>1) { gold*=tier; expression+=" ×"+tier; }
            if(key=="처치" && Bloody) { gold*=2; expression+=" ×2 피의 계약"; }
            if(combo>1) { gold*=combo; expression+=$" ×{combo} {comboName}"; }
            if(Frenzy) { gold*=2; expression+=" ×2 열광"; frenzied=true; }
        }
        // Card money waits in the pot until the pick is among the survivors.
        bool pending=!extra && !survival;
        int credited=(int)Math.Min(int.MaxValue-Gold-(pending?Pot:0),gold);
        if(credited<=0) return;
        if(credited<gold) expression+=" (상한)";
        if(pending)
        {
            Pot+=credited;
            if(who!=null) wagers[who.Kind].Earned+=credited;
        }
        else
        {
            if(survival) Survival+=credited;
            else Actions+=credited;
            Gold+=credited;
        }
        OnPayment?.Invoke(new(who,key,basis,1,mask,credited)
        {
            Expression=expression, Opponent=opponent, Frenzy=frenzied, Pending=pending, Combo=combo>1?comboName:null, Factor=combo,
            ActionName=who==null || key is "생존" or "생존 카드" ? null :
                label=="독촉장" ? Fighter.Elements[who.DamageElement] : label??key
        });
    }
}

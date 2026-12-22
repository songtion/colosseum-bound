using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

public sealed partial class Battle
{
    // The pickup log distinguishes a thrown potion from a fighter's own healing.
    internal bool HasSupply(Fighter f) => _pickups.Exists(p=>p.Day==Day && p.Kind==f.Kind && p.Item<Run.Items.Length && !Run.Hostile(p.Item));
    internal int CurrentTick => _ticks;
}

public sealed partial class Run
{
    // Stable positions in Run.Traits, also used as IDs in saved contracts.
    const int Upset=6, Acrobat=14, CounterJackpot=15, Collection=16, Betrayal=18,
        ContractKill=19, GroupSurvival=20, Will=21, LastBreath=22,
        Kindling=24, Whetstone=25, Encore=26, Whiff=28, Ledger=30, Scalper=31, Spree=33, Keg=34,
        CliffTrade=36, Plank=37, Return=38, Gawk=39, Plunge=40, Cocktail=41, Wake=42, Deathbed=43, Culture=44, Trapper=45,
        Narrow=46, Mayhem=47, Monopoly=48, Bottom=49, Billboard=50, Receipt=51, Throne=52, Butcher=53, Supporting=54,
        FreeRide=55, Attendance=56, Medals=57, Obituary=58, Ghostwriter=59,
        Stump=60, Junker=61, Collateral=62, Snowball=63, Jackpot=64, Streak=65;

    public struct Wager
    {
        public Milestones Build {get;set;}
        public int VirtualHits {get;set;}
        public int Incoming {get;set;}
        public int Rerolls {get;set;}
        public int DodgeUntil { get; set; }
        public bool StarterArmed { get; set; }
        public int StarterGold { get; set; }
        public int PassiveUntil { get; set; }
        public int Earned { get; set; }
        // 0 = no counter. A positive kind+1 awaits the first attack, negative
        // means it has started.
        public int Counter { get; set; }
        // Cards that have paid in this match, by slot. Older saves kept a
        // positional chain. Only LinkLen is used for match-end awards.
        public int Fired { get; set; }
        public int LinkSlot { get; set; }
        public int LinkLen { get; set; }
        public int LinkTick { get; set; }
        // The pick landed the first blow; two ailments met on one opponent.
        public bool FirstHit { get; set; }
        public bool Mix { get; set; }
        // Opponents thrown over the edge, the last tick of poison or fire and on whom.
        public int Falls { get; set; }
        public int DotTick { get; set; }
        public int DotVictim { get; set; }
        // When the pick last stood on the outer tenth.
        public int EdgeTick { get; set; }
        // Goading by the patron, and the arena turning on a big pot.
        public int Goads { get; set; }
        public int GoadUntil { get; set; }
        public int DoomUntil { get; set; }
        public bool Doomed { get; set; }
        // The largest single card payment, and uses of the repeat seal.
        public int Best { get; set; }
        public int SealUses { get; set; }
        // Per-seat, value-only fields so a checkpoint of an active fight is immutable.
        public bool Stolen { get; set; }
        public int StolenTenths { get; set; }
        public bool MiracleUsed { get; set; }
        public bool BeastHunted { get; set; }
        public bool CounterArmed { get; set; }
        public bool FirstGuardWon { get; set; }
        public bool WasHit { get; set; }
        public bool SawCliff { get; set; }
        public int StatusMask { get; set; }
        public bool Afflicted { get; set; }
        public int Certificate { get; set; }
        public int CertificateMask { get; set; }
    }
    readonly Wager[] wagers = new Wager[8];
    // What a card remembers across matches, by card ID: the whetstone's edge,
    // the keg's fuse, the culture's strength, the attendance streak.
    public readonly int[] Memo = new int[Traits.Length];

    // One training step per active match, independent of how many fighters, hits or
    // repricings were involved. Progress belongs to the owned card, not its slot.
    public const int TrainingGoal=3;
    public readonly int[] Training=new int[Traits.Length];
    public int TrainingMask => Phase is Phase.Fight or Phase.Result ? payout?.ActiveSlots??0 : 0;
    public int RaisedMask => Phase==Phase.Result ? payout?.RaisedSlots??0 : 0;
    readonly bool[] extraStampDue=new bool[Traits.Length];
    public int StampsFor(int id)=>Paper==Forgery.Condemned && extraStampDue[id]?2:1;
    public string StampRule=>Paper==Forgery.Condemned?"도장 +1, +2 교대":"도장 1개";
    void ResetTraining(int id)
    {
        Training[id]=0;
        extraStampDue[id]=false;
    }
    bool TrainCard(int id)
    {
        int slot=Slot(id);
        if(slot<0 || CardLevels[slot]>=MaxCardLevel)return false;
        Training[id]+=StampsFor(id);
        if(Paper==Forgery.Condemned)extraStampDue[id]=!extraStampDue[id];
        if(Training[id]<TrainingGoal)return false;
        Training[id]-=TrainingGoal;
        return RaiseCard(slot);
    }

    // Duplicates and training use the same progression. Each level adds two shares.
    public static int LevelRate(int level) => (int)Math.Clamp(2L*level-1,1,int.MaxValue);
    public int CardValue(int slot) => CardValueFor(slot,Pick);
    public int CardValueAtLevel(int slot,int level) => CardValueFor(slot,Pick,level);
    int CardValueFor(int slot,Fighter fighter,int? level=null)
    {
        int id=Cards[slot];
        long gain=id==HeadPrice?HeadUnit(Stake):CardSpec(id).Gain+(id==Whetstone?Memo[id]:0);
        if(id!=23 && Phase==Phase.Fight && fighter!=null && wagers[fighter.Kind].FirstHit && Cards.Contains(23)) gain++;
        return (int)Math.Min(int.MaxValue,gain*LevelRate(level??CardLevels[slot])*(id==TwinCard?2:1));
    }
    // Cards without a wage grow by half a step a level.
    public static double LevelBoost(int level) => 1+.5*(Math.Max(1,level)-1);
    public double Boost(int slot) => LevelBoost(CardLevels[slot]);
    // Only the contribution from this one multiplier is capped. Card wages still level up.
    internal static double SeriesBonus(int id,int count,double boost) => id switch
    {
        Culture=>Math.Min(.20,count*.02*boost),
        Snowball=>Math.Min(.25,count*.01*boost),
        Kindling or Heart or Archmage or Streak=>Math.Min(.25,.1*count*boost),
        Plunge=>.65*count*boost,
        _=>throw new ArgumentOutOfRangeException(nameof(id))
    };
    double Bonus(int slot,int count) => Series ? SeriesBonus(Cards[slot],count,Boost(slot))
        : Cards[slot] switch
        {
            Culture=>count*.05*Boost(slot),
            Snowball=>count*Boost(slot),
            _=>.5*count*Boost(slot)
        };
    int Slot(int id) => Cards.IndexOf(id);

    // A paid slot joins once for this match. Further payments, including
    // settlement cards, use the attained multiplier. NextMatch clears wagers.
    public const int MaxLink=5;
    static int Bits(int mask){int n=0;for(;mask!=0;mask&=mask-1)n++;return n;}
    int Link(ref Wager w,int mask,out string name)
    {
        name=null;
        w.Fired|=mask;
        Memo[Snowball]=Math.Min(10_000,Memo[Snowball]+1);
        int length=Math.Min(MaxLink,Bits(w.Fired));
        w.LinkLen=Math.Max(w.LinkLen,length);
        int factor=MatchCombo(length);
        name=length>=2?Combos[length-2]:factor>1?"전 재산":null;
        return factor;
    }
    // Slots of the backed fighter's running chain.
    public int FiredMask => Phase==Phase.Fight && Pick is {} p ? wagers[p.Kind].Fired : 0;
    public int ChainLength => Phase==Phase.Fight ? Math.Min(MaxLink,Bits(FiredMask)) : Phase==Phase.Result ? payout?.Links??0 : 0;

    // The ordinary additive bonuses stack first. A note marked × then scales
    // the actual payment, including the part due to other cards.
    public bool Frenzied3 => Has(Perk.Fans);
    double NoteMult(int slot,Fighter pick,List<string> why=null)
    {
        double rate=1;
        void Apply(double factor,string name)
        {
            rate*=factor;
            if(why!=null && !why.Contains(name))why.Add(name);
        }
        if(Has(Perk.LeftHand) && slot==0)Apply(2,"왼손잡이");
        if(Has(Perk.BloodBond) && Fingers>0)Apply(1+.25*Fingers,"피의 담보");
        if(SignedTo(pick))Apply(1+.5*Math.Max(1,SignedPicks),"전속 계약");
        if(Sworn(Oath.Bloodbath))Apply(1.5,"피바다 조항");
        return rate;
    }
    double MatchMult(int slot,Fighter pick,string key,ref Wager w,ref int used,List<string> why)
    {
        double extra=0;
        int now=Match.CurrentTick, s, lit=0;
        void Add(double x,string name,int by=-1)
        {
            if(x<=0) return;
            extra+=x;
            if(by>=0) lit|=1<<by;
            if(why!=null && !why.Contains(name)) why.Add(name);
        }
        if((s=Slot(CliffTrade))>=0 && Edge(pick)) Add(Boost(s),"벼랑 장사",s);
        if((s=Slot(Plank))>=0) Add(.5*Boost(s),"외나무다리",s);
        if((s=Slot(Stump))>=0 && Fingers>0) Add(.25*Fingers*Boost(s),"잘린 손가락",s);
        if(FingerWine && Fingers>0) Add(.2*Fingers,"손가락주");
        if(DoubleBooks) Add(.5,"배짱주");
        if((s=Slot(Kindling))>=0) Add(Bonus(s,(pick.Hits+w.VirtualHits)/10),"불쏘시개",s);
        if((s=Slot(Spree))>=0 && Match.BestStreak[pick.Kind]>=2)
            Add((Match.BestStreak[pick.Kind]>=3?3:1)*Boost(s),"연쇄 살인",s);
        if((s=Slot(Cocktail))>=0 && w.Mix) Add(Boost(s),"칵테일",s);
        if((s=Slot(Culture))>=0) Add(Bonus(s,Memo[Culture]),"맹독 배양",s);
        if(slot+1<Cards.Count && Cards[slot+1]==Ledger) Add(Boost(slot+1),"장부 조작",slot+1);
        double rate=(1+extra)*NoteMult(slot,pick,why);
        void Multiply(double factor,string name)
        {
            rate*=factor;
            if(!why.Contains(name))why.Add(name);
        }
        if(key=="피격" && (s=Slot(Heart))>=0 && pick.Strength>=10)
        {
            Multiply(1+Bonus(s,pick.Strength/10),"거인의 심장");lit|=1<<s;
        }
        if(key=="스킬" && (s=Slot(Archmage))>=0 && pick.Intellect>=10)
        {
            Multiply(1+Bonus(s,pick.Intellect/10),"대마법사");lit|=1<<s;
        }
        if(Paper==Forgery.Coward)
        {
            if(key is "회피" or "패링")Multiply(2.5,"겁쟁이의 계약");
            if(key=="정타")Multiply(.5,"겁쟁이의 계약");
        }
        if(SealCard==Cards[slot] && w.SealUses<3){Multiply(2,"재발동 인장");w.SealUses++;}
        if(key=="맹수 사냥")Multiply(2,"조련사 친분");
        if(Frenzy && Has(Perk.Fans))Multiply(2,"열성 팬");
        if(key=="정타")
        {
            if(Has(Perk.Whetstone) && pick.Hits>5)Multiply(1+.25*((pick.Hits-1)/5),"피 묻은 숫돌");
            if(w.CounterArmed)Multiply(5,"반격의 법칙");
        }
        if(key is "처치" or "퍼스트킬" or "연속 처치" or "거인 사냥" or "맹수 사냥")
        {
            if(Bloody)Multiply(3,"피의 계약");
            if(Paper==Forgery.Blood)Multiply(3,"위조 · 피의 계약");
            if(Has(Perk.KillChain) && pick.Kills>1)Multiply(pick.Kills,"연쇄 현상금");
        }
        if(Has(Perk.Pollution) && SlotTag(slot)=="독" && w.StatusMask!=0)
            Multiply(1+.5*Bits(w.StatusMask),"오염된 장부");
        used|=lit;
        return rate;
    }

    // Pays every card of the rack that the test accepts, as one payment.
    void Fire(Fighter pick,string key,Fighter opponent,Func<int,bool> matches,string label=null,int copyMask=0,int source=-1)
    {
        if(pick==null || !pick.Alive || Phase!=Phase.Fight) return;
        ref var w=ref wagers[pick.Kind];
        int mask=0, used=0;
        bool thief=pick!=Pick;
        Span<int> bonus=stackalloc int[MaxRack];
        bonus.Clear();
        if(Series && !thief)AdvanceBuild(pick,opponent,key,matches,source,bonus);
        long total=0;
        Span<long> values=stackalloc long[MaxRack];
        values.Clear();
        var parts=new List<string>();
        var why=new List<string>();
        for(int i=0;i<Cards.Count;i++)
        {
            int id=Cards[i];
            bool pays=matches(id);
            if(Series && id==Smoke && source<0 && w.Build.Evaded%2!=0)pays=false;
            if(!pays && bonus[i]==0)continue;
            long value=(pays?(long)CardValueFor(i,pick):0)+bonus[i];
            if(value<=0) continue;
            if(thief){total+=value;continue;}
            double m=MatchMult(i,pick,key,ref w,ref used,why);
            values[i]=Rounded(value*m);
            total+=values[i];
            mask|=1<<i;
            parts.Add(Traits[id].Name+(bonus[i]>0?" ★ ":" ")+value+"G"+(m!=1?$" ×{m:0.##}":""));
        }
        if(total<=0)return;
        if(copyMask!=0)
        {
            used|=copyMask;
            for(int i=0;i<Cards.Count;i++)if((copyMask&(1<<i))!=0)why.Add(Traits[Cards[i]].Name+" ×2");
            total*=2;
            for(int i=0;i<Cards.Count;i++)values[i]*=2;
        }
        if(thief)
        {
            // A thief earns only the base price of actions performed after
            // taking a gift. No links, seals, growth counters or recursion.
            long tenths=w.StolenTenths+total*3;
            w.StolenTenths=(int)(tenths%10);
            Pay(Pick,"장물아비",(int)Math.Min(int.MaxValue,tenths/10),0,opponent:pick,
                terms:$"{pick.Name} · 기본 수당 {total}G ×30%",premult:true);
            return;
        }
        // Growth cards multiply the whole payment, past the match cap.
        double grow=1;
        int gs;
        if((gs=Slot(Snowball))>=0 && w.Fired!=0 && Memo[Snowball]>0) { grow*=1+Bonus(gs,Memo[Snowball]); used|=1<<gs; why.Add("눈덩이"); }
        if((gs=Slot(Streak))>=0 && Memo[Streak]>0) { grow*=1+Bonus(gs,Memo[Streak]); used|=1<<gs; why.Add("연승 장부"); }
        if(grow>1) parts.Add($"성장 ×{grow:0.##}");
        CreditCards(pick,key,mask|used,total,values,
            string.Join(" + ",parts)+(why.Count>0?"  ("+string.Join("·",why)+")":""),
            opponent,label,grow,Frenzy);
    }

    void ActionEvent(Fighter a,Fighter b,string key,int value)
    {
        if(growthSeats.Count!=0)SharedGrowth(a,b,key,value);
        OnEvent?.Invoke(a,b,key,value);
        if(key=="역전기") key="패시브"; // Finishers also emit their own single skill event.
        if(key=="처치" && Bets.Contains(a) && a.Alive)ExtendFrenzy();
        Cheer(key,value);
        if(key is "회피" or "패링" && b!=null) wagers[b.Kind].Counter=0; // Opponent's strike failed.
        if(key is "정타" or "유품 타격" or "지속 피해" or "돌발" && b!=null)wagers[b.Kind].WasHit=true;
        if(key=="처치" && Bets.Contains(b))
        {
            Side=Side with {Killer=a.Kind};
            Bereave(b,a);
        }
        var pick=Pick;
        // Card money rides on the pick. Once it is dead nothing more is earned,
        // not even from the poison it left behind.
        if(pick==null || !pick.Alive || Phase!=Phase.Fight)return;
        if(Series && b==pick && pick.Hp*5<=pick.MaxHp && wagers[pick.Kind].Build.Awakened)
        {
            var progress=wagers[pick.Kind].Build;
            progress.Saved=true;
            wagers[pick.Kind].Build=progress;
        }
        Arena(pick,a,b,key,value);
        if(Series && key=="처치" && a!=pick && b!=null && BuildMarks(b.Kind)!=0)
            Fire(pick,"처치",b,_=>false,"병든 성배");
        if(Series && key=="정타" && b==pick && a!=pick && value>0)
        {
            ChainAction(pick,"피격",a,null);
            if(FirstPurchase?.Card==Pain)FollowStarter(pick,a,"피격",ref wagers[pick.Kind]);
        }
        else if(Series && b==pick && value>0 && key is ("유품 타격" or "지속 피해" or "돌발") && Cards.Contains(Narrow))
            Fire(pick,"위기",a,_=>false,"구사일생");
        bool mine=a==pick;
        if(a.Alive && (mine || Has(Perk.Fence) && wagers[a.Kind].Stolen))
            ScoreAction(a,b,key,value,mine);
        // NoteKill emits 병사 after 처치 if an ailment is still active.
        // Include both the lethal DOT and any wages paid for these last events.
        if(Has(Perk.DeathCert) && b!=null && b!=pick && wagers[b.Kind].Afflicted &&
            (key=="병사" || key=="처치" && !b.Ailments.Any(x=>x>0)))
            SettleCertificate(pick,b);
    }
    void ScoreAction(Fighter a,Fighter b,string key,int value,bool mine)
    {
        ref var w=ref wagers[a.Kind];
        int now=Match.CurrentTick;
        bool guard=key is "회피" or "패링";
        bool ghost=guard && Has(Perk.GhostHand) && mine;
        if(mine && guard && Sworn(Oath.FirstGuard) && !w.FirstGuardWon && !w.WasHit && Match.Taken[a.Kind]==0)
        {
            w.FirstGuardWon=true;
            ReleaseHeld(a,"맞기 전에");
        }
        if(mine && key=="패시브" && Has(Perk.Miracle))w.MiracleUsed=true;
        if(mine && key=="정타" && (a.Hits==15 && Sworn(Oath.Fury) || a.Hits==20 && Has(Perk.FrenzyHits)))
            ReleaseHeld(a,a.Hits==15?"광인의 연격":"끝없는 난도질");
        if(key is "공격" or "스킬")
        {
            // A second windup, a miss or a change of target forfeits the counter.
            w.Counter=b!=null && w.Counter==b.Kind+1 ? -w.Counter : 0;
        }
        bool dot=key=="지속 피해" && a.DamageElement is 0 or 3;
        if(dot) { w.DotTick=now; w.DotVictim=b.Kind+1; }
        if(key=="선취점") w.FirstHit=true;
        if(key=="낙사") w.Falls++;
        bool mixed=false;
        if(key=="상태이상")
        {
            if(mine && Cards.Contains(Culture)) Memo[Culture]=Math.Min(20,Memo[Culture]+1);
            if(mine)
            {
                if((uint)value<Fighter.Elements.Length)w.StatusMask|=1<<value;
                wagers[b.Kind].Afflicted=true;
                if(Sworn(Oath.Plague) && Bits(w.StatusMask)==2)ReleaseHeld(a,"역병의 시대");
            }
            mixed=b.Ailments.Count(x=>x>0)>=2;
        }
        int dodgeUntil=w.DodgeUntil, counter=w.Counter, passiveUntil=w.PassiveUntil, dotTick=w.DotTick, dotVictim=w.DotVictim;
        bool frenzy=Frenzy;
        bool MatchCard(int id)=>id switch
        {
            Acrobat=>key=="정타" && dodgeUntil>0 && now<=dodgeUntil,
            CounterJackpot=>key=="정타" && counter!=0 && Math.Abs(counter)==b.Kind+1,
            Collection=>dot,
            Betrayal=>key=="정타" && !Bets.Contains(b) && Match.HasSupply(b),
            ContractKill=>key=="처치" && a!=b && b.Power==Match.Fighters.Max(f=>f.Power),
            LastBreath=>key is "정타" or "스킬" && now<passiveUntil,
            Encore=>key=="정타" && frenzy,
            Whiff=>guard && b?.SkillAttack==true,
            1 or 4 when ghost=>true,
            Keg=>key=="처치" && Memo[Keg]<5,
            Cocktail=>mixed,
            Deathbed=>key=="처치" && dotTick==now && dotVictim==b.Kind+1,
            Bottom=>key is "처치" or "패시브" && Match.PowerRank(a)>=6,
            GroupSurvival or Will or Upset or Return or Gawk or Wake or Trapper or Narrow or Mayhem or Monopoly
                or Throne or Butcher or Supporting or FreeRide or Medals or Obituary=>false,
            // Ticks are paid only by the collection card. They never count
            // as an actual hit, consume a dodge or advance a hit streak.
            _=>!dot && Traits[id].When(a,key)
        };
        if(mine && Series && key is ("회피" or "패링" or "정타" or "스킬" or "상태이상" or "치명타"))
            ChainAction(a,key,b,MatchCard);
        else Fire(a,dot?"지속 피해":key,b,MatchCard,dot?"독촉장":null);
        if(mine)
        {
            string starterKey=ghost?FirstPurchase?.Card switch {1=>"회피",4=>"패링",_=>key}:key;
            FollowStarter(a,b,starterKey,ref w);
        }
        if(mine && key=="처치" && Cards.Contains(Keg) && Memo[Keg]<5) Memo[Keg]++;
        if(mixed) w.Mix=true;
        // Record windows even if no card listens to their opening event yet.
        if(guard)
        {
            if(key=="회피" || ghost)w.DodgeUntil=now+120;
            if((key=="패링" || ghost) && b!=null)w.Counter=b.Kind+1;
            if(mine && Has(Perk.CounterLaw) && key=="패링")w.CounterArmed=true;
        }
        switch(key)
        {
            case "패시브": w.PassiveUntil=now+240; break;
            case "정타":
                w.CounterArmed=false;
                w.DodgeUntil=0;
                w.Counter=0;
                break;
        }
    }

    void SettleCertificate(Fighter pick,Fighter opponent)
    {
        ref var victim=ref wagers[opponent.Kind];
        int award=victim.Certificate, mask=victim.CertificateMask;
        victim.Certificate=victim.CertificateMask=0;
        victim.Afflicted=false;
        if(award==0 || mask==0)return;
        // Replay only this opponent's status wages, already priced.
        // It cannot add a link, advance a counter or copy itself.
        ref var player=ref wagers[pick.Kind];
        int slot=BitOperations.TrailingZeroCount((uint)mask);
        BookPart(pick,slot,award,copy:true);
        int raw=Reprices?PriceBook(pick):award;
        CommitWages(pick,"사망 진단서",mask,raw,$"{opponent.Name} 상태이상 수당 한 번 더",opponent,null,false,
            ChainFactor,player.LinkLen<2?null:Combos[player.LinkLen-2]);
    }
    // What the pick earns from things that happen to others.
    void Arena(Fighter pick,Fighter a,Fighter b,string key,int value)
    {
        if(key=="낙사")
        {
            wagers[pick.Kind].SawCliff=true;
            if(Sworn(Oath.Cliff))ReleaseHeld(pick,"벼랑 끝 계약");
            if(Has(Perk.CliffTax))Pay(pick,"절벽 통행세",ScaledGold(4),0,opponent:b,
                terms:$"낙사 · 판돈 {Stake}G ×20%",premult:true);
        }
        switch(key)
        {
            case "낙사" when a!=pick && b!=pick: Fire(pick,"구경값",b,id=>id==Gawk); break;
            case "병사" when b!=pick: Fire(pick,"조의금",b,id=>id==Wake); break;
            case "함정" when !Match.IsRemoteThrow && a!=pick && value<Items.Length && Hostile(value):
                Fire(pick,"함정꾼",a,id=>id==Trapper); break;
            case "퍼스트킬" when a==pick && (Has(Perk.BloodBounty) || Bloodwine):
                int basis=Bloodwine?(Has(Perk.BloodBounty)?75:45):10;
                Pay(pick,"퍼스트킬",ScaledGold(basis),0,opponent:b,premult:true,
                    terms:$"{(Bloodwine?"선혈주":"선혈 현상금")} · 판돈 {Stake}G ×{basis*5}%");
                if(Bloodwine)Ignite();
                break;
        }
    }

    // The pick died. The stake and the whole pot are gone. Only a few papers save a share.
    public const int SalvageCap=60;
    public int KeepsakeGold {get;private set;}
    void ApplyKeepsake(Fighter pick)
    {
        int amount=KeepsakeGold;
        KeepsakeGold=0;
        if(amount>0)Pay(pick,"유품 상자",amount,0,terms:$"지난 경기 최대 카드 수당 {amount}G 이월",premult:true);
    }
    void Bereave(Fighter pick,Fighter killer)
    {
        int will=Slot(Will), earned=Pot-wagers[pick.Kind].StarterGold;
        int best=wagers[pick.Kind].Best;
        Forfeit=Pot;
        Pot=0;
        if(Forfeit>0) OnForfeit?.Invoke(Forfeit);
        int willLevel=will>=0?CardLevels[will]:0;
        int share=(int)Math.Min(SalvageCap,(will>=0?20+10L*willLevel:0)+(Has(Perk.Condolence)?25:0));
        int recovered=(int)((long)earned*share/100);
        if(recovered>0)
        {
            // Keep the salvage limit. Higher ranks pay an independent stake bonus.
            long bonus=((long)TotalStake*Math.Max(0,willLevel-4)+(Series?9:5))/10;
            Pay(pick,"유언장",(int)Math.Min(int.MaxValue,recovered+bonus),will>=0?1<<will:0,opponent:killer,
                terms:$"판 위의 돈 {earned}G × {share}%"+(bonus>0?$" + 판돈 보너스 {bonus}G":""));
        }
        // A single card's wage travels to tomorrow, not the link multiplier
        // or a second guaranteed refund. Never carry money already recovered.
        if(Has(Perk.Keepsake))KeepsakeGold=Math.Min(best,Math.Max(0,earned-recovered));
        int obit=Slot(Obituary);
        if(obit>=0)
        {
            int bonus=Match.FirstDeath==pick.Kind?ScaledGold(30):0;
            int gold=Rounded(((long)CardValue(obit)*pick.Kills+bonus)*NoteMult(obit,pick));
            if(gold>0) Pay(pick,"부고",gold,1<<obit,opponent:killer,
                terms:$"처치 {pick.Kills}번 × {CardValue(obit)}G"+(bonus>0?$" + 첫 탈락 {bonus}G":""));
        }
        int policy=InsuranceRefund;
        if(policy>0) Pay(pick,"보험 증서",policy,0,opponent:killer,terms:$"보험료 {InsuranceFee}G 반환 + 보전 {TotalStake/4}G");
        Memo[Attendance]=0;
        PactDeaths++;
        if(Sworn(Oath.LongShot)) Owe((Principal+9)/10,"역배 서약");
        if(Leashed) Owe(TotalStake,"목줄");
    }

    // The titles a fighter holds on today's board.
    public static readonly string[] TitleNames = {"첫 피","킬왕","딜왕","도움왕","철벽","맷집왕","유령","결승타","사냥꾼"};
    public static readonly string[] TitleInfo =
    {
        "그 경기 첫 처치","단독 최다 처치","준 피해 1위","단독 최다 어시스트","생존자 중 받은 피해 최소",
        "받은 피해 1위","회피와 패링 합계 1위","마지막 처치","맹수를 쓰러뜨림"
    };
    public List<int> TitlesOf(Fighter f)
    {
        var all=Match.Fighters;
        var titles=new List<int>();
        bool Sole(Func<Fighter,int> score) => score(f)>0 && all.All(g=>g==f || score(g)<score(f));
        bool Top(Func<Fighter,int> score) => score(f)>0 && all.All(g=>score(g)<score(f) || (score(g)==score(f) && g.Kind>=f.Kind));
        if(Match.FirstBlood==f.Kind) titles.Add(0);
        if(Sole(g=>g.Kills)) titles.Add(1);
        if(Top(g=>Match.Dealt[g.Kind])) titles.Add(2);
        if(Sole(g=>g.Assists)) titles.Add(3);
        if(Match.Done && f.Alive && all.Where(g=>g.Alive).All(g=>g==f || Match.Taken[g.Kind]>Match.Taken[f.Kind] ||
            (Match.Taken[g.Kind]==Match.Taken[f.Kind] && g.Kind>f.Kind))) titles.Add(4);
        if(Top(g=>Match.Taken[g.Kind])) titles.Add(5);
        if(Top(g=>g.Dodges+g.Parries)) titles.Add(6);
        if(Match.LastKill==f.Kind) titles.Add(7);
        if(Match.BeastSlayer==f.Kind) titles.Add(8);
        return titles;
    }

    // Multipliers of the board: the billboard, the attendance streak and the scribe's cup.
    public double BoardMult(Fighter pick)
    {
        double extra=0;
        int s;
        if((s=Slot(Billboard))>=0) extra+=.25*Math.Min(4,pick.Kills)*Boost(s);
        if((s=Slot(Attendance))>=0) extra+=.25*Memo[Attendance]*Boost(s);
        if(ScribeCup) extra+=1;
        return 1+extra;
    }
    public double PotMult(Fighter pick,int titles)
    {
        double extra=0;
        int s;
        if((s=Slot(Plunge))>=0) extra+=Bonus(s,wagers[pick.Kind].Falls);
        if((s=Slot(Receipt))>=0) extra+=.04*(Match.Dealt[pick.Kind]/100)*Boost(s);
        if(Has(Perk.Scribe))extra+=.15*titles;
        if(Has(Perk.Gravity))extra+=.5*wagers[pick.Kind].Falls;
        return (1+extra)*(Sworn(Oath.Glory) && titles>=3?3:1);
    }

    void SurvivalCards(Fighter pick)
    {
        Span<long> values=stackalloc long[MaxRack];
        values.Clear();
        int mask=0;
        long total=0;
        var parts=new List<string>();
        for(int i=0;i<Cards.Count;i++)
        {
            int id=Cards[i];
            long gold=id switch
            {
                GroupSurvival=>(long)CardValue(i)*(Match.Alive-1),
                Upset=>BaseOdds(pick)>=UpsetOdds ? CardValue(i) : 0,
                Narrow=>NarrowPay(pick,i),
                Monopoly=>(Match.LastKill==pick.Kind ? CardValue(i) : 0)+(Match.Alive==1 ? (long)ScaledGold(150)*LevelRate(CardLevels[i]) : 0),
                _=>Traits[id].When(pick,"생존") ? CardValue(i) : 0
            };
            if(gold<=0) continue;
            gold=values[i]=Rounded(gold*NoteMult(i,pick));
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+gold+"G");
        }
        if(total>0) CreditCards(pick,"생존 카드",mask,total,values,string.Join(" + ",parts));
    }

    // All paying cards, including record cards, have now joined the final chain.
    void SettleCardExtras(Fighter pick)
    {
        long earned=(long)RawPot*ChainFactor;
        if(earned<=0)return;
        if(pick.Power==Match.Fighters.Min(f=>f.Power))
        {
            Pay(pick,"대이변",(int)Math.Min(int.MaxValue,earned*(ComboLevels[Upheaval]-1)),0,
                terms:$"카드 수익 {earned}G ×{ComboLevels[Upheaval]}");
        }
        int js=Slot(Jackpot);
        if(js>=0 && payout.Links>=4)
        {
            Pay(pick,"대박 정산",(int)Math.Min(int.MaxValue,earned*CardLevels[js]),1<<js,
                terms:$"카드 수익 {earned}G ×{CardLevels[js]+1L}");
        }
    }

    // The board after the match: titles, the record cards, then the whole pot at once.
    public int BoardTitles { get; private set; }
    void Scoreboard(Fighter pick)
    {
        ref var w=ref wagers[pick.Kind];
        var titles=TitlesOf(pick);
        BoardTitles=titles.Count;
        if(Sworn(Oath.Glory) && titles.Count==0)
        {
            // Only the stake will enter the survival payout. A waived table
            // cannot trigger the jackpot or count as an additional lost stake.
            payout.Raw=payout.Flat=payout.Starter=payout.Previous=payout.TableBonus=Pot=0;
            payout.TableNames="황제의 총애 · 칭호 없음";
            return;
        }
        double board=BoardMult(pick);
        if(Has(Perk.MedalPay) && titles.Count>=3)board*=3;
        int mask=0;
        long total=0;
        Span<long> values=stackalloc long[MaxRack];
        values.Clear();
        var parts=new List<string>();
        long Record(int id,int slot)
        {
            long v=CardValue(slot);
            return id switch
            {
                Throne=>titles.Contains(2)?v:0,
                Butcher=>titles.Contains(1)?v:0,
                Supporting=>v*pick.Assists+(titles.Contains(3)?(long)ScaledGold(30)*LevelRate(CardLevels[slot]):0),
                FreeRide=>pick.Kills==0 && Match.Fighters.Where(g=>g.Alive).All(g=>g==pick || Match.Dealt[g.Kind]>=Match.Dealt[pick.Kind])?v:0,
                Medals=>v*titles.Count,
                _=>0
            };
        }
        for(int i=0;i<Cards.Count;i++)
        {
            int id=Cards[i];
            long gold=Record(id,i);
            // The ghostwriter signs the card to its left a second time.
            if(id==Ghostwriter && i>0) gold=(long)Math.Min(int.MaxValue,Record(Cards[i-1],i-1)*Boost(i));
            else if(id==Billboard && pick.Kills>0 || id==Attendance && Memo[Attendance]>0) { mask|=1<<i; continue; }
            if(gold<=0) continue;
            gold=values[i]=Rounded(gold*board*NoteMult(i,pick));
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+gold+"G");
        }
        if(total>0) CreditCards(pick,"기록",mask,total,values,
            string.Join(" + ",parts)+(board>1?$"  (점수판 ×{board:0.##})":""));
        double pot=PotMult(pick,titles.Count);
        int eligible=Pot-w.StarterGold;
        if(pot>1 && eligible>0)
        {
            int bonus=Math.Min(int.MaxValue-Gold-Pot,Rounded(eligible*(pot-1)));
            if(bonus>0)
            {
                int used=0;
                var names=new List<string>();
                void AddCard(int id)
                {
                    if(Slot(id)<0)return;
                    names.Add(Traits[id].Name);
                    used|=1<<Slot(id);
                }
                if(w.Falls>0)AddCard(Plunge);
                if(Match.Dealt[pick.Kind]>=100)AddCard(Receipt);
                if(Has(Perk.Scribe) && titles.Count>0)names.Add("전속 기록원");
                if(Has(Perk.Gravity) && w.Falls>0)names.Add("중력의 축복");
                if(Sworn(Oath.Glory) && titles.Count>=3)names.Add("황제의 총애");
                payout.TableNames=string.Join("·",names);
                payout.ActiveSlots|=used;
                RememberCards(used);
                payout.Flat+=bonus;
                payout.TableBonus=bonus;
                Pot+=bonus;
                OnPayment?.Invoke(new(pick,"판 곱",bonus,1,used,bonus)
                    { Expression=$"{payout.TableNames} · 대상 금액 {eligible}G ×{pot:0.##}", Pending=true });
            }
        }
    }

    // What the cards keep or lose once the gates close, whoever walked out.
    void AfterMatch(Fighter pick)
    {
        if(pick==null) return;
        payout.RedResult=NoteProgress;
        ref var w=ref wagers[pick.Kind];
        if(Cards.Contains(Whetstone)) Memo[Whetstone]=Math.Min(99,Memo[Whetstone]+(pick.Hits+w.VirtualHits)/30);
        if(pick.Alive && Cards.Contains(Attendance)) Memo[Attendance]=Math.Min(4,Memo[Attendance]+1);
        if(Cards.Contains(Streak)) Memo[Streak]=pick.Alive?Math.Min(99,Memo[Streak]+1):0;
        int s=Slot(Scalper);
        if(s>=0 && w.LinkLen>=3)
        {
            GainTickets(CardLevels[s],"암표상");
            payout.ActiveSlots|=1<<s;
            RememberCards(1<<s);
        }
        s=Slot(Keg);
        if(s>=0 && Memo[Keg]>=5)
        {
            // Remove the spent slot before granting progress to its neighbours.
            int lower=(1<<s)-1;
            payout.ActiveSlots=(payout.ActiveSlots&lower)|((payout.ActiveSlots>>1)&~lower);
            RemoveCard(s);
            GainTickets(2,"화약통 환급");
        }
        for(int i=0;i<Cards.Count;i++)
            if((payout.ActiveSlots&(1<<i))!=0 && TrainCard(Cards[i]))payout.RaisedSlots|=1<<i;
    }
    void RemoveCard(int slot)
    {
        ResetTraining(Cards[slot]);
        Memo[Cards[slot]]=0;
        if(SealCard==Cards[slot]) SealCard=-1;
        UnbindCard(Cards[slot]);
        Cards.RemoveAt(slot);
        CardLevels.RemoveAt(slot);
        Brands.RemoveAt(slot);
    }

    // The stake no longer multiplies card payments; it only enters the survival return.
    // Survival returns (stake + pot) × odds. Refunds are flat.
    void Pay(Fighter who,string key,int basis,int mask,string label=null,Fighter opponent=null,
        string terms=null,int quarters=0,int combo=1,string comboName=null,bool premult=false,bool frenzied=false,int pot=0,
        int cardDelta=0,int revalued=0)
    {
        bool survival=key=="생존";
        bool extra=key is "유언장" or "보험 증서" or "대이변" or "대박 정산" or "부고";
        long gold=basis;
        string expression;
        if(survival)
        {
            gold=SurvivalGold(gold,quarters);
            expression=pot>0?$"생존   (판돈 {basis-pot}G + 판 위 {pot}G) {FormatOdds(quarters)}":$"생존   판돈 {basis}G {FormatOdds(quarters)}";
        }
        else expression=(label??key)+"   "+(terms??basis+"G");
        if(!extra && !survival)
        {
            if(cardDelta>0) gold=cardDelta;
            if(!premult)
            {
                if(key=="처치" && Bloody) { gold*=3; expression+=" ×3 피의 계약"; }
                if(Frenzy && Has(Perk.Fans)) { gold*=2; expression+=" ×2 열성 팬"; frenzied=true; }
            }
        }
        // Card money waits in the pot until the pick is among the survivors.
        bool pending=!extra && !survival;
        int credited=(int)Math.Min(int.MaxValue-Gold-(pending?Pot:0),gold);
        if(credited<=0) return;
        if(credited<gold) expression+=" (상한)";
        if(pending)
        {
            Pot+=credited;
            if(cardDelta==0)payout.Flat+=credited;
            if(key==StarterAward) payout.Starter=wagers[who.Kind].StarterGold=credited;
            else if(who!=null) wagers[who.Kind].Earned+=credited;
        }
        else
        {
            if(survival) Survival+=credited;
            else Actions+=credited;
            Gold+=credited;
        }
        RememberCards(mask);
        if(payout!=null)payout.ActiveSlots|=mask;
        OnPayment?.Invoke(new(who,key,basis,1,mask,credited)
        {
            Expression=expression, Opponent=opponent, Frenzy=frenzied, Pending=pending, Combo=combo>1?comboName:null, Factor=combo, Revalued=revalued,
            ActionName=who==null || key is "생존" or "생존 카드" or "기록" or "칭호" or "판 곱" ? null :
                label=="독촉장" ? Fighter.Elements[who.DamageElement] : label??key
        });
    }
}

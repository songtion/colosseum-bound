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
    }
    readonly Wager[] wagers = new Wager[8];
    // What a card remembers across matches, by card ID: the whetstone's edge,
    // the keg's fuse, the culture's strength, the attendance streak.
    public readonly int[] Memo = new int[Traits.Length];

    // A duplicate is worth more than a second card: Lv2 pays triple, Lv3 five times.
    public static readonly int[] LevelPay={1,3,5};
    public static int LevelRate(int level) => LevelPay[Math.Clamp(level,1,MaxCardLevel)-1];
    public int CardValue(int slot)
    {
        int id=Cards[slot];
        long gain=Traits[id].Gain+(id==Whetstone?Memo[id]:0);
        if(id!=23 && Phase==Phase.Fight && Pick is {} p && wagers[p.Kind].FirstHit && Cards.Contains(23)) gain++;
        return (int)Math.Min(int.MaxValue,gain*LevelRate(CardLevels[slot])*(id==TwinCard?2:1));
    }
    // Cards without a wage grow by half a step a level.
    public double Boost(int slot) => 1+.5*(Math.Clamp(CardLevels[slot],1,MaxCardLevel)-1);
    int Slot(int id) => Cards.IndexOf(id);

    // Chains need no tags and no neighbours: any different cards that pay
    // within ChainWindow ticks of the previous card payment join one chain.
    // A longer pause starts a new one. Fired holds the slots of the running
    // chain, LinkTick its last payment, LinkLen the longest chain of the match.
    public const int MaxLink=5, ChainWindow=180;
    static int Bits(int mask){int n=0;for(;mask!=0;mask&=mask-1)n++;return n;}
    bool ChainLive(in Wager w) => w.Fired!=0 && Match.CurrentTick-w.LinkTick<=ChainWindow;
    int Link(ref Wager w,int mask,out string name)
    {
        name=null;
        if(!ChainLive(w)) { w.Fired=0; Memo[Snowball]=0; }
        w.Fired|=mask;
        Memo[Snowball]=Math.Min(10_000,Memo[Snowball]+1);
        w.LinkTick=Match.CurrentTick;
        int length=Math.Min(MaxLink,Bits(w.Fired));
        w.LinkLen=Math.Max(w.LinkLen,length);
        if(length<2) return 1;
        name=Combos[length-2];
        return ComboLevels[length-2];
    }
    // Slots of the backed fighter's running chain.
    public int FiredMask => Phase is Phase.Fight && Pick is {} p && ChainLive(wagers[p.Kind]) ? wagers[p.Kind].Fired : 0;
    public int ChainLength => Math.Min(MaxLink,Bits(FiredMask));
    // How much of the chain window is left, 0 to 1.
    public float ChainLeft => FiredMask==0 ? 0 : 1-(Match.CurrentTick-wagers[Pick.Kind].LinkTick)/(float)ChainWindow;

    // The multipliers of a running match add up and stop at five.
    public const double MatchCap=5, BoardCap=3, PotCap=3;
    public bool Frenzied3 => Has(Perk.Fans);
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
        if(Frenzy) Add(Has(Perk.Fans)?2:1,"열광");
        if(now<w.DoomUntil) Add(1,"표적");
        if(SignedTo(pick)) Add(.5,"전속 계약");
        if(Sworn(Oath.Bloodbath)) Add(.5,"피바다");
        if(key=="처치" && Bloody) Add(1,"피의 계약");
        if((s=Slot(CliffTrade))>=0 && Edge(pick)) Add(Boost(s),"벼랑 장사",s);
        if((s=Slot(Plank))>=0) Add(.5*Boost(s),"외나무다리",s);
        if((s=Slot(Stump))>=0 && Fingers>0) Add(.25*Fingers*Boost(s),"잘린 손가락",s);
        if(FingerWine && Fingers>0) Add(.2*Fingers,"손가락주");
        if((s=Slot(Kindling))>=0) Add(.5*(pick.Hits/10)*Boost(s),"불쏘시개",s);
        if((s=Slot(Spree))>=0 && Match.BestStreak[pick.Kind]>=2)
            Add((Match.BestStreak[pick.Kind]>=3?3:1)*Boost(s),"연쇄 살인",s);
        if((s=Slot(Cocktail))>=0 && w.Mix) Add(Boost(s),"칵테일",s);
        if((s=Slot(Culture))>=0) Add(Memo[Culture]*.05,"맹독 배양",s);
        if(slot+1<Cards.Count && Cards[slot+1]==Ledger) Add(Boost(slot+1),"장부 조작",slot+1);
        if(SealCard==Cards[slot] && w.SealUses<3) { Add(1,"재발동 인장"); w.SealUses++; }
        used|=lit;
        return Math.Min(MatchCap,1+extra);
    }

    // Pays every card of the rack that the test accepts, as one payment.
    void Fire(Fighter pick,string key,Fighter opponent,Func<int,bool> matches,string label=null)
    {
        if(pick==null || !pick.Alive || Phase!=Phase.Fight) return;
        ref var w=ref wagers[pick.Kind];
        int mask=0, used=0;
        long total=0;
        var parts=new List<string>();
        var why=new List<string>();
        for(int i=0;i<Cards.Count;i++)
        {
            int id=Cards[i];
            if(!matches(id)) continue;
            long value=CardValue(i);
            if(value<=0) continue;
            double m=MatchMult(i,pick,key,ref w,ref used,why);
            long gold=(long)Math.Round(value*m);
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+value+"G"+(m>1?$" ×{m:0.##}":""));
        }
        if(total<=0) return;
        // Growth cards multiply the whole payment, past the match cap.
        double grow=1;
        int gs;
        if((gs=Slot(Snowball))>=0 && ChainLive(w) && Memo[Snowball]>0) { grow*=1+Memo[Snowball]*Boost(gs); used|=1<<gs; why.Add("눈덩이"); }
        if((gs=Slot(Streak))>=0 && Memo[Streak]>0) { grow*=1+.5*Memo[Streak]*Boost(gs); used|=1<<gs; why.Add("연승 장부"); }
        if(grow>1) { total=(long)Math.Min(int.MaxValue,Math.Round(total*grow)); parts.Add($"성장 ×{grow:0.##}"); }
        mask|=used;
        int combo=Link(ref w,mask,out string comboNames);
        Pay(pick,key,(int)Math.Min(int.MaxValue,total),mask,label:label,opponent:opponent,
            terms:string.Join(" + ",parts)+(why.Count>0?"  ("+string.Join("·",why)+")":""),
            combo:combo,comboName:comboNames,premult:true,frenzied:Frenzy);
    }

    void ActionEvent(Fighter a,Fighter b,string key,int value)
    {
        OnEvent?.Invoke(a,b,key,value);
        if(key=="역전기") key="패시브"; // Finishers also emit their own single skill event.
        Cheer(key,value);
        if(key is "회피" or "패링") wagers[b.Kind].Counter=0; // Opponent's strike failed.
        if(key=="처치" && Bets.Contains(b)) Bereave(b,a);
        var pick=Pick;
        if(pick!=null && pick.Alive && Phase==Phase.Fight) Arena(pick,a,b,key,value);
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
        if(dot) { w.DotTick=now; w.DotVictim=b.Kind+1; }
        if(key=="선취점") w.FirstHit=true;
        if(key=="낙사") w.Falls++;
        bool mixed=false;
        if(key=="상태이상")
        {
            if(Cards.Contains(Culture)) Memo[Culture]=Math.Min(20,Memo[Culture]+1);
            mixed=b.Ailments.Count(x=>x>0)>=2;
        }
        int dodgeUntil=w.DodgeUntil, counter=w.Counter, passiveUntil=w.PassiveUntil, dotTick=w.DotTick, dotVictim=w.DotVictim;
        bool frenzy=Frenzy;
        Fire(a,dot?"지속 피해":key,b,id=>id switch
        {
            Acrobat=>key=="정타" && dodgeUntil>0 && now<=dodgeUntil,
            CounterJackpot=>key=="정타" && counter!=0 && Math.Abs(counter)==b.Kind+1,
            Collection=>dot,
            Betrayal=>key=="정타" && !Bets.Contains(b) && Match.HasSupply(b),
            ContractKill=>key=="처치" && a!=b && b.Power==Match.Fighters.Max(f=>f.Power),
            LastBreath=>key is "정타" or "스킬" && now<passiveUntil,
            Encore=>key=="정타" && frenzy,
            Whiff=>key is "회피" or "패링" && b.SkillAttack,
            Keg=>key=="처치" && Memo[Keg]<5,
            Cocktail=>mixed,
            Deathbed=>key=="처치" && dotTick==now && dotVictim==b.Kind+1,
            Bottom=>key is "처치" or "패시브" && Match.PowerRank(a)>=6,
            GroupSurvival or Will or Upset or Return or Gawk or Wake or Trapper or Narrow or Mayhem or Monopoly
                or Throne or Butcher or Supporting or FreeRide or Medals or Obituary=>false,
            // Ticks are paid only by the collection card. They never count
            // as an actual hit, consume a dodge or advance a hit streak.
            _=>!dot && Traits[id].When(a,key)
        },dot?"독촉장":null);
        if(key=="처치" && Cards.Contains(Keg) && Memo[Keg]<5) Memo[Keg]++;
        if(mixed) w.Mix=true;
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

    // What the pick earns from things that happen to others.
    void Arena(Fighter pick,Fighter a,Fighter b,string key,int value)
    {
        switch(key)
        {
            case "낙사" when a!=pick && b!=pick: Fire(pick,"구경값",b,id=>id==Gawk); break;
            case "병사" when b!=pick: Fire(pick,"조의금",b,id=>id==Wake); break;
            case "함정" when a!=pick && value<Items.Length && Hostile(value): Fire(pick,"함정꾼",a,id=>id==Trapper); break;
            case "퍼스트킬":
                if(a==pick)
                {
                    int gold=(FirstBloodGold+(Has(Perk.BloodBounty)?15:0))*(Bloodwine?3:1);
                    Pay(pick,"퍼스트킬",gold,0,opponent:b,terms:$"첫 처치 {gold}G");
                    if(Bloodwine) Ignite();
                    if(Sworn(Oath.FirstBlood)) Pay(null,"퍼스트킬 내기",FirstBetGain[Round],0);
                }
                else
                {
                    if(Has(Perk.BloodBounty)) Pay(pick,"퍼스트킬",5,0,terms:"남의 첫 처치 5G");
                    if(Sworn(Oath.FirstBlood)) Owe(FirstBetDebt[Round],"퍼스트킬 내기");
                }
                break;
            case "현상금":
                int bounty=a==pick?40:10;
                Pay(pick,"현상금",bounty,0,opponent:b,terms:$"현상금 벽보 {bounty}G");
                break;
        }
    }
    public const int FirstBloodGold=15, TitleGold=10, CrownGold=60;

    // The pick died. The stake and the whole pot are gone. Only a few papers save a share.
    public const int SalvageCap=60;
    void Bereave(Fighter pick,Fighter killer)
    {
        int will=Slot(Will), earned=Pot, best=wagers[pick.Kind].Best;
        Forfeit=Pot;
        Pot=0;
        if(Forfeit>0) OnForfeit?.Invoke(Forfeit);
        int share=(will>=0?30+10*(CardLevels[will]-1):0)+(Has(Perk.Condolence)?25:0);
        share=Math.Min(SalvageCap,share);
        if(share>0 && earned>0)
            Pay(pick,"유언장",(int)Math.Min(int.MaxValue,(long)earned*share/100),will>=0?1<<will:0,opponent:killer,
                terms:$"판 위의 돈 {earned}G × {share}%");
        if(Has(Perk.Keepsake) && best>0) Pay(pick,"유품 상자",Math.Min(best,earned),0,opponent:killer,terms:$"가장 컸던 한 번 {Math.Min(best,earned)}G");
        int obit=Slot(Obituary);
        if(obit>=0)
        {
            int gold=CardValue(obit)*pick.Kills+(Match.FirstDeath==pick.Kind?30:0);
            if(gold>0) Pay(pick,"부고",gold,1<<obit,opponent:killer,
                terms:$"처치 {pick.Kills}번 × {CardValue(obit)}G"+(Match.FirstDeath==pick.Kind?" + 첫 탈락 30G":""));
        }
        int policy=Insured ? TotalStake/2 : 0;
        if(policy>0) Pay(pick,"보험 증서",policy,0,opponent:killer,terms:$"판돈 {TotalStake}G × 50%");
        Memo[Attendance]=0;
        PactDeaths++;
        if(Sworn(Oath.Unbeaten)) Owe((Principal+9)/10,"무패 서약");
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
        if((s=Slot(Billboard))>=0) extra+=Math.Min(1,.25*pick.Kills*Boost(s));
        if((s=Slot(Attendance))>=0) extra+=Math.Min(1,.25*Memo[Attendance]*Boost(s));
        if(ScribeCup) extra+=1;
        return Math.Min(BoardCap,1+extra);
    }
    public double PotMult(Fighter pick,int titles)
    {
        double extra=0;
        int s;
        if((s=Slot(Plunge))>=0) extra+=.5*wagers[pick.Kind].Falls*Boost(s);
        if((s=Slot(Receipt))>=0) extra+=.04*(Match.Dealt[pick.Kind]/100)*Boost(s);
        if(Has(Perk.MedalPay) && titles>=3) extra+=.5;
        return Math.Min(PotCap,1+extra);
    }

    void SurvivalCards(Fighter pick)
    {
        ref var w=ref wagers[pick.Kind];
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
                Narrow=>Match.Brink[pick.Kind] ? CardValue(i) : 0,
                Monopoly=>(Match.LastKill==pick.Kind ? CardValue(i) : 0)+(Match.Alive==1 ? 150L*LevelRate(CardLevels[i]) : 0),
                _=>Traits[id].When(pick,"생존") ? CardValue(i) : 0
            };
            if(gold<=0) continue;
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+gold+"G");
        }
        if(total>0)
        {
            int combo=Link(ref w,mask,out string comboName);
            Pay(pick,"생존 카드",(int)Math.Min(int.MaxValue,total),mask,terms:string.Join(" + ",parts),combo:combo,comboName:comboName,premult:true);
        }
        // The weakest fighter of the day lived. Everything the cards earned is paid again.
        int earned=w.Earned;
        if(earned>0 && pick.Power==Match.Fighters.Min(f=>f.Power))
            Pay(pick,"대이변",(int)Math.Min(int.MaxValue,(long)earned*(ComboLevels[Upheaval]-1)),0,
                terms:$"카드 수익 {earned}G ×{ComboLevels[Upheaval]}");
        int js=Slot(Jackpot);
        earned=w.Earned;
        if(js>=0 && earned>0 && w.LinkLen>=4)
            Pay(pick,"대박 정산",(int)Math.Min(int.MaxValue,(long)earned*CardLevels[js]),1<<js,
                terms:$"카드 수익 {earned}G ×{CardLevels[js]+1}");
        if(pick.Crown) Pay(pick,"왕관",CrownGold,0,terms:$"왕관을 쓰고 생존 {CrownGold}G");
    }

    // The board after the match: titles, the record cards, then the whole pot at once.
    public int BoardTitles { get; private set; }
    void Scoreboard(Fighter pick)
    {
        ref var w=ref wagers[pick.Kind];
        var titles=TitlesOf(pick);
        BoardTitles=titles.Count;
        // Titles pay nothing by themselves: only the scribe clause and the medal card turn them into gold.
        int each=Has(Perk.Scribe)?TitleGold*2:0;
        if(titles.Count>0 && each>0)
            Pay(pick,"칭호",each*titles.Count,0,terms:string.Join(" · ",titles.Select(t=>TitleNames[t]))+$"  {titles.Count}개 × {each}G",premult:true);
        double board=BoardMult(pick);
        int mask=0;
        long total=0;
        var parts=new List<string>();
        long Record(int id,int slot)
        {
            long v=CardValue(slot);
            return id switch
            {
                Throne=>titles.Contains(2)?v:0,
                Butcher=>titles.Contains(1)?v:0,
                Supporting=>v*pick.Assists+(titles.Contains(3)?30L*LevelRate(CardLevels[slot]):0),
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
            if(id==Ghostwriter && i>0) gold=(long)(Record(Cards[i-1],i-1)*Boost(i));
            else if(id is Billboard or Attendance && board>1) { mask|=1<<i; continue; }
            if(gold<=0) continue;
            gold=(long)Math.Round(gold*board);
            mask|=1<<i;
            total+=gold;
            parts.Add(Traits[id].Name+" "+gold+"G");
        }
        if(total>0)
        {
            int combo=Link(ref w,mask,out string comboName);
            Pay(pick,"기록",(int)Math.Min(int.MaxValue,total),mask,
                terms:string.Join(" + ",parts)+(board>1?$"  (점수판 ×{board:0.##})":""),combo:combo,comboName:comboName,premult:true);
        }
        double pot=PotMult(pick,titles.Count);
        if(pot>1 && Pot>0)
        {
            int bonus=(int)Math.Min(int.MaxValue-Gold-Pot,(long)Math.Round(Pot*(pot-1)));
            if(bonus>0)
            {
                int used=0;
                foreach(int id in new[]{Plunge,Receipt}) if(Slot(id)>=0) used|=1<<Slot(id);
                Pot+=bonus;
                OnPayment?.Invoke(new(pick,"판 곱",bonus,1,used,bonus)
                    { Expression=$"판 곱   판 위의 돈 {Pot-bonus}G ×{pot:0.##}", Pending=true });
            }
        }
    }

    // What the cards keep or lose once the gates close, whoever walked out.
    void AfterMatch(Fighter pick)
    {
        if(pick==null) return;
        ref var w=ref wagers[pick.Kind];
        if(Cards.Contains(Whetstone)) Memo[Whetstone]=Math.Min(99,Memo[Whetstone]+pick.Hits/30);
        if(pick.Alive && Cards.Contains(Attendance)) Memo[Attendance]=Math.Min(4,Memo[Attendance]+1);
        if(Cards.Contains(Streak)) Memo[Streak]=pick.Alive?Math.Min(99,Memo[Streak]+1):0;
        int s=Slot(Scalper);
        if(s>=0)
        {
            if(w.LinkLen>=3) GainTickets(CardLevels[s],"암표상");
        }
        s=Slot(Keg);
        if(s>=0 && Memo[Keg]>=5)
        {
            RemoveCard(s);
            GainTickets(2,"화약통 환급");
        }
    }
    void RemoveCard(int slot)
    {
        Memo[Cards[slot]]=0;
        if(SealCard==Cards[slot]) SealCard=-1;
        Cards.RemoveAt(slot);
        CardLevels.RemoveAt(slot);
        Brands.RemoveAt(slot);
    }

    // Every card payment of the match is multiplied by the betting tier.
    // Survival returns (stake + pot) × odds. Refunds are flat.
    void Pay(Fighter who,string key,int basis,int mask,string label=null,Fighter opponent=null,
        string terms=null,int quarters=0,int combo=1,string comboName=null,bool premult=false,bool frenzied=false,int pot=0)
    {
        bool survival=key=="생존";
        bool extra=key is "유언장" or "보험 증서" or "살생부" or "대이변" or "대박 정산" or "부고" or "유품 상자" or "퍼스트킬 내기";
        long gold=basis;
        string expression;
        if(key=="살생부") expression=$"살생부   {Favorite.Name} 탈락";
        else if(key=="퍼스트킬 내기") expression="퍼스트킬 내기   내 선수의 첫 처치";
        else if(survival)
        {
            gold=gold*quarters/4;
            expression=pot>0?$"생존   (판돈 {basis-pot}G + 판 위 {pot}G) {FormatOdds(quarters)}":$"생존   판돈 {basis}G {FormatOdds(quarters)}";
        }
        else expression=(label??key)+"   "+(terms??basis+"G");
        if(!extra && !survival)
        {
            int tier=Tier;
            if(tier>1) { gold*=tier; expression+=" ×"+tier; }
            if(combo>1) { gold*=combo; expression+=$" ×{combo} {comboName}"; }
            if(!premult)
            {
                if(key=="처치" && Bloody) { gold*=2; expression+=" ×2 피의 계약"; }
                if(Frenzy) { gold*=Has(Perk.Fans)?3:2; expression+=Has(Perk.Fans)?" ×3 열광":" ×2 열광"; frenzied=true; }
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
            if(who!=null)
            {
                wagers[who.Kind].Earned+=credited;
                if(mask!=0 && credited>wagers[who.Kind].Best) wagers[who.Kind].Best=credited;
            }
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
            ActionName=who==null || key is "생존" or "생존 카드" or "기록" or "칭호" or "판 곱" ? null :
                label=="독촉장" ? Fighter.Elements[who.DamageElement] : label??key
        });
    }
}

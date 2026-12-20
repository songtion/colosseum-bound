using System;
using System.Linq;

// One private receipt per actual trip downstairs. The public battle plan is
// separate: another player's proposal never consumes this player's receipt.
public sealed partial class Run
{
    public const int RelicStart=Battle.RelicStart, MaxRack=6;
    public enum SideKind { Promise, Bribe, Threat, Release, Neighbor, Relic, RareCard=7, Note, Sixth, Delay }
    public enum SideBet { Death, Dry, Duel, Cliff, DuelKills }
    public sealed record Proposal(int Place,SideKind Kind,int Person=-1,int Rival=-1,int Fee=0,int Factor=0,
        SideBet Event=SideBet.Death,int A=-1,int B=-1,string Name="",string Other="")
    {
        public int Cuts=>Kind is SideKind.Delay or SideKind.Sixth?2:Kind is SideKind.Note or SideKind.RareCard?1:0;
        public bool Shared=>Kind is SideKind.Release or SideKind.Bribe or SideKind.Threat;
        public bool Hold=>Kind==SideKind.Release || Cuts>0;
        public int Return(int money)=>money*Factor/4;
        public string Condition=>Event switch
        {
            SideBet.Death=>Name+" 탈락", SideBet.Dry=>Name+" 처치 0회",
            SideBet.Duel=>Name+" 탈락이 "+Other+"보다 먼저",
            SideBet.Cliff=>"첫 탈락 원인은 낙사", _=>"베팅한 선수의 처치 수 > "+Name+"의 처치 수"
        };
        public string Title=>Kind switch
        {
            SideKind.Promise=>Name+"의 약속", SideKind.Bribe=>Name+" 매수", SideKind.Threat=>Name+" 협박",
            SideKind.Release=>Name+" 석방", SideKind.Neighbor=>Condition, SideKind.Relic=>Name+"의 "+Items[RelicStart+Person],
            SideKind.Note=>PerkNotes[A].Name, SideKind.RareCard=>"희귀 카드 두 장 중 하나",
            SideKind.Delay=>"마지막 유예", _=>"여섯 번째 카드 칸"
        };
    }
    // Never mutate a snapshot. Capture() may be held by a peer or a save
    // writer while play continues.
    public sealed record SideState
    {
        public Proposal Left {get;init;}
        public Proposal Right {get;init;}
        public Proposal Cart {get;init;}
        public Proposal Cutter {get;init;}
        public Proposal Accepted {get;init;}
        public int Amount {get;init;}
        // A zero-cost promise settles after the fight. A bought ticket is final now.
        public bool PaidPromise=>Accepted?.Kind==SideKind.Promise && Amount>0;
        public string Receipt {get;init;}="";
        public int BellRound {get;init;}=-1;
        public int ReleaseRound {get;init;}=-1;
        public int CutRound {get;init;}=-1;
        public int DelayRound {get;init;}=-1;
        public int Rings {get;init;}
        public int NextRoyal {get;init;}
        public int Freed {get;init;}=-1;
        public int Bribe {get;init;}=-1;
        public int Target {get;init;}=-1;
        public int Coerced {get;init;}=-1;
        public int Cuts {get;init;}
        public int Ban {get;init;}
        public int GoldHits {get;init;}
        public bool Sixth {get;init;}
        public int Bound {get;init;}=-1;
        public int Bound2 {get;init;}=-1;
        public int Last {get;init;}=-1;
        public int Killer {get;init;}=-1;
        public ulong Souvenirs {get;init;}
        public string RelicName {get;init;}="";
        public int Streak {get;init;}
        public int Losses {get;init;}
        public int Wins {get;init;}
        public int Closed {get;init;}
        public int Neighbor {get;init;}
        public ulong Lit {get;init;}
        public ulong LitHigh {get;init;}
        public int Paid {get;init;}
        public bool Omen {get;init;}
        public string Result {get;init;}="";
    }
    public SideState Side {get;private set;}=new();
    public bool SharedCalendar {get;internal set;}
    public int PendingRoyal=>Side.NextRoyal;
    public int FreedKind=>Side.Freed;
    public int BribeKind=>Side.Bribe;
    public int BribeTarget=>Side.Target;
    public int CoercedKind=>Side.Coerced;
    public int Rings=>Side.Rings;
    public int CardCap=>Side.Sixth?MaxRack:MaxCards;
    public int RewardDays=>Math.Max(0,Remaining-(Side.DelayRound==Round?1:0));
    public bool BloodBound(int id)=>id>=0 && (Side.Bound==id || Side.Bound2==id);
    void UnbindCard(int id)
    {
        if(BloodBound(id))Side=Side with {Bound=Side.Bound==id?-1:Side.Bound,Bound2=Side.Bound2==id?-1:Side.Bound2};
    }
    public bool CanThrow=>Side.Ban==0 && Match.Royal!=4;
    public string ThrowBlock=>Match.Royal==4?"황금 투기장 · 모두 투척 금지":Side.Ban>0?$"투척 봉인 · {Side.Ban}경기 남음":"";
    public string ItemLabel(int id)=>id>=RelicStart && Side.RelicName!=""?Side.RelicName+"의 "+Items[id]:Items[id];
    // Each byte stores the last gift actually caught by that seat, plus one.
    public int Souvenir(Fighter f)=>(int)((Side.Souvenirs>>(8*f.Kind))&255)-1;
    void RememberDelivery(Fighter f,int item,int sender,bool begin)
    {
        if(!begin || Match.IsRemoteThrow || Hostile(item))return;
        BeginDelivery(item);
        if(item==DeliveryItem && DeliveryResult==0)DeliveryResult=f==Pick?1:-1;
        if(f!=Pick && Has(Perk.Fence))wagers[f.Kind].Stolen=true;
        int shift=f.Kind*8;
        Side=Side with {Souvenirs=(Side.Souvenirs&~(255UL<<shift))|((ulong)(item+1)<<shift)};
    }
    public static string RoyalTitle(int n)=>n switch
    {
        1=>"마지막 한 명",2=>"피의 축제",3=>"맹수의 만찬",4=>"황금 투기장",5=>"무기고",6=>"무너지는 원형장",_=>"일반 경기"
    };
    public static string RoyalRule(int n)=>n switch
    {
        1=>"전원 중 단 한 명만 생존",2=>"전원 시작 체력 최대 30%",3=>"4초 · 9초 · 14초에 맹수 한 마리씩 난입",
        4=>"첫 전투 수당 3회 ×3 · 전원 투척 금지",5=>"여덟 명 모두 무기에 무작위 인챈트",
        6=>"8초와 16초에 바깥쪽 10%씩 붕괴",_=>""
    };
    public int SideLimit=>Round switch {0=>10,1=>20,2=>50,_=>100};
    public int PromisePrice=>StagePrice(TicketGold);
    public int PromiseTickets=>Has(Perk.Prison)?3:1;
    public int RoyalTickets=>Match.Royal==0?0:(Match.Royal==4?0:1)+(Has(Perk.Emperor)?3:0);
    public int MaxSideStake=>Math.Min(SideLimit,Math.Max(0,Gold-MinStake-(Insured?2:0))/5*5);
    public Fighter SideFighter(int kind)=>Match.Fighters.FirstOrDefault(f=>f.Kind==kind);
    // Round counts signatures after the initial loan. A calendar day or a
    // payment alone never opens a room. IDs follow the physical station order.
    public bool Unlocked(int place)=>place is >=0 and <5 && place<Round;
    public bool SideAvailable=>Unlocked(0) && Phase==Phase.Shop && Remaining>0 && Side.Accepted==null;
    public Proposal ProposalAt(int place)
    {
        if(!SideAvailable || !Unlocked(place))return null;
        var offer=place switch {0=>Side.Left,1=>Side.Right,2=>Side.Cart,4=>Side.Cutter,_=>null};
        return offer?.Place==place?offer:null;
    }
    bool PublicFree=>FreedKind<0 && BribeKind<0 && CoercedKind<0;
    bool Returned(int k)=>k>=0 && k!=FreedKind && SideFighter(k) is {Alive:true};
    // The emperor acts independently of the player's trade. In co-op the
    // host issues one common decree after every active seat qualifies.
    void AnnounceRoyal()
    {
        if(SharedCalendar || !Unlocked(3) || Side.BellRound==Round ||
           PendingRoyal!=0 || Remaining<=0 || Phase!=Phase.Shop)return;
        bool beast=Sworn(Oath.BeastNight);
        bool last=Match.GoalOn(Match.Day+1)>(Sworn(Oath.Bloodbath)?2:1);
        bool relic=Sworn(Oath.Delivery) || Inventory.Skip(RelicStart).Any(n=>n>0);
        var choices=Enumerable.Range(1,6).Where(n=>(n!=1 || last) && (n!=4 || !relic) && n!=Match.Royal).ToArray();
        var dice=new Random(unchecked(Match.Capture().Seed*131+Match.Day*0x297a2d39+997));
        int rule=beast?3:choices[dice.Next(choices.Length)];
        Side=Side with {NextRoyal=rule,Rings=Rings+1,BellRound=Round};
    }
    public bool CanShareDay(int royal,int freed,int bribe,int target,int coerced)
    {
        if(Phase!=Phase.Shop || (!SharedCalendar && !Unlocked(0)) || !PublicFree || (freed>=0?1:0)+(bribe>=0?1:0)+(coerced>=0?1:0)!=1 ||
            royal!=0 || freed< -1 || bribe< -1 || coerced< -1 || target< -1 || (bribe>=0)!=(target>=0))return false;
        if(bribe>=0)return Returned(bribe) && Returned(target) && bribe!=target;
        if(coerced>=0)return Returned(coerced) && SideFighter(coerced).Personality!="소심함";
        var p=Side.Accepted;
        return Returned(freed) && (Signed!=freed || Side.Left is {Kind:SideKind.Release} offer && offer.Person==freed && p==null)
            && (p==null || Side.PaidPromise || (p.Person!=freed && p.Rival!=freed));
    }
    public void ShareDay(int royal,int freed,int bribe,int target,int coerced)
    {
        if(!CanShareDay(royal,freed,bribe,target,coerced))return;
        if(freed>=0 && Signed==freed){Signed=-1;SignedName=null;SignedPicks=0;}
        Side=Side with {Freed=freed,Bribe=bribe,Target=target,Coerced=coerced};
        if(Side.Accepted==null)OfferSides();
    }
    void RememberCards(int mask)
    {
        if(mask==0)return;
        ulong lo=Side.Lit,hi=Side.LitHigh;
        for(int i=0;i<Cards.Count;i++)if((mask&(1<<i))!=0)
        {
            int id=Cards[i]; if(id<64)lo|=1UL<<id;else hi|=1UL<<(id-64);
        }
        Side=Side with {Lit=lo,LitHigh=hi};
    }
    public bool CanHonor(int id)=>LevelOf(id) is >0 and <MaxCardLevel &&
        ((id<64?Side.Lit:Side.LitHigh)&(1UL<<(id%64)))!=0;

    // This stream is independent of the vendor, the fight and bottle forecasts.
    Random SideDice(int salt)=>new(unchecked(seed*131+Match.Day*0x297a2d39+Round*1103515245+salt));
    public const int RelicFee=40;
    int Tariff=>Math.Min(RelicFee,5<<Round);
    public string FighterName(Fighter f)=>Match.Fighters.Any(g=>g!=f && g.Name==f.Name)?f.Job+" "+f.Name:f.Name;
    Proposal Prisoner(Fighter f)
    {
        if(f==null)return null;
        bool again=f.PersonId==Side.Last && Side.Streak>=2;
        var mode=SideKind.Promise;
        if(PublicFree && again && Side.ReleaseRound!=Round && Cards.Any(CanHonor))mode=SideKind.Release;
        else if(PublicFree && Match.Day>1)
        {
            int offer=SideDice(101).Next(3);
            if(offer==1 && Match.Alive>=2 && Gold>=Tariff)mode=SideKind.Bribe;
            if(offer==2 && f.Personality!="소심함")mode=SideKind.Threat;
        }
        return new(0,mode,f.Kind,Fee:mode==SideKind.Bribe?Tariff:0,Name:FighterName(f));
    }
    Proposal NeighborOffer(Fighter[] live)
    {
        if(live.Length==0 || Side.Closed==Match.Day || MaxSideStake<5)return null;
        var a=live[0];var b=live.Skip(1).FirstOrDefault();
        var dice=SideDice(232);
        var bet=Match.Day==1 ? SideBet.Death : dice.Next(3)==0?(Side.Neighbor%3) switch
        {
            0=>SideBet.Death,1=>SideBet.Cliff,_=>SideBet.DuelKills
        }:(SideBet)dice.Next(5);
        if(bet==SideBet.Dry)
        {
            var king=Match.Fighters.MaxBy(x=>x.Kills);
            if(king.Kills>0 && live.Contains(king) && Match.Fighters.Count(x=>x.Kills==king.Kills)==1)a=king;
            else bet=SideBet.Duel;
        }
        if(bet==SideBet.Duel && b==null)bet=SideBet.Death;
        int factor=bet switch
        {
            SideBet.Death=>Math.Clamp(4+(PendingRoyal==1?1:Match.GoalOn(Match.Day+1))+(Match.PowerRank(a)<=2?2:0)-(a.Hp*3<a.MaxHp?2:0),5,10),
            SideBet.Cliff=>12,_=>8
        };
        return new(1,SideKind.Neighbor,bet==SideBet.Cliff?-1:a.Kind,bet==SideBet.Duel?b.Kind:-1,
            Factor:factor,Event:bet,Name:FighterName(a),Other:b==null?"":FighterName(b));
    }
    Proposal CutOffer()
    {
        int left=Math.Min(MaxFingers-Fingers,2-Side.Cuts);
        if(left<=0 || Side.CutRound==Round)return null;
        if(left>=2 && Remaining==1 && !Extended && Due>0)return new(4,SideKind.Delay);
        if(left>=2 && !Side.Sixth && Cards.Count==5)return new(4,SideKind.Sixth);
        var dice=SideDice(373);
        int[] notes=Enumerable.Range(0,PerkNotes.Length).Where(i=>AvailablePerk(PerkNotes[i].Id,false) &&
            PerkNotes[i].Id is not (Perk.Patron or Perk.EarlyDouble or Perk.Emperor or Perk.Prison or Perk.Fence)).ToArray();
        var cards=Enumerable.Range(0,Traits.Length).Where(id=>Rare(id) && !Cards.Contains(id) && !Banned.Contains(id)).ToArray();
        if(notes.Length>0 && (cards.Length<2 || dice.Next(2)==0))return new(4,SideKind.Note,A:notes[dice.Next(notes.Length)]);
        if(cards.Length<2)return null;
        dice.Shuffle(cards);
        return new(4,SideKind.RareCard,A:cards[0],B:cards[1]);
    }
    void OfferSides()
    {
        AnnounceRoyal();
        if(!SideAvailable)return;
        var live=Match.Fighters.Where(x=>Returned(x.Kind)).OrderByDescending(x=>x==Pick)
            .ThenByDescending(x=>x.Kind==Side.Killer).ThenByDescending(x=>Souvenir(x)>=0).ThenByDescending(x=>x.Kills).ToArray();
        var fallen=Pick is {Alive:false}?Pick:Match.Fighters.FirstOrDefault(f=>!f.Alive);
        Side=Side with {
            Left=Prisoner(live.FirstOrDefault()),
            Right=Unlocked(1)?NeighborOffer(live):null,
            Cart=Unlocked(2) && fallen!=null && Side.Ban==0 && PendingRoyal!=4 && Gold>=RelicFee?
                new(2,SideKind.Relic,fallen.Kind,Fee:RelicFee,Name:fallen.Name):null,
            Cutter=Unlocked(4)?CutOffer():null
        };
    }
    // Older saves used two interchangeable slots and an earlier bell.
    // Rebuild only stale offers. A receipt already paid for stays binding.
    void RestoreSides(bool missing)
    {
        if(Phase!=Phase.Shop)return;
        bool earlyBell=!Unlocked(3) && (PendingRoyal!=0 || Rings!=0 || Side.BellRound>=0);
        if(!missing && !earlyBell &&
           (Side.Left==null || Unlocked(0) && Side.Left.Place==0) &&
           (Side.Right==null || Unlocked(1) && Side.Right.Place==1) &&
           (Side.Cart==null || Unlocked(2) && Side.Cart.Place==2) &&
           (Side.Cutter==null || Unlocked(4) && Side.Cutter.Place==4))return;
        if(earlyBell)Side=Side with {NextRoyal=0,Rings=0,BellRound=-1};
        Side=Side with {Left=null,Right=null,Cart=null,Cutter=null};
        OfferSides();
    }
    public string SideBlock(Proposal p,int arg,int exchange)
    {
        if(p==null || p!=ProposalAt(p.Place))return "이미 끝난 제안";
        if(p.Fee>Gold)return "골드 부족 · 외상 불가";
        if(p.Shared && !PublicFree)return "이미 공용 거래가 있다";
        if(p.Cuts>0 && (Side.Cuts+p.Cuts>2 || Fingers+p.Cuts>MaxFingers || Side.CutRound==Round))return "더 맡길 손가락이 없다";
        switch(p.Kind)
        {
            case SideKind.Promise:
                if(arg is not (-1 or 0 or 1))return "약속 또는 티켓 구매 선택";
                if(arg==1 && Gold<PromisePrice+MinStake+(Insured?2:0))return "구매 후 본 베팅을 위한 잔액 필요";
                break;
            case SideKind.Release:
                if(!Returned(p.Person) || !CanHonor(arg))return "지난 경기 발동한 카드를 선택";
                break;
            case SideKind.Bribe:
                if(!Returned(arg) || arg==p.Person)return "첫 표적을 선택";
                break;
            case SideKind.Neighbor:
                if(arg<5 || arg%5!=0 || arg>MaxSideStake)return "본 베팅을 위한 잔액 필요";
                break;
            case SideKind.Relic:
                if(Side.Ban>0 || PendingRoyal==4)return "투척 금지 경기";
                if(ItemKindsHeld>=ItemCap && ((uint)exchange>=Inventory.Length || Inventory[exchange]<=0))return "버릴 후원품을 선택";
                break;
            case SideKind.RareCard:
                if(arg!=p.A && arg!=p.B || Cards.Contains(arg) || Banned.Contains(arg))return "받을 희귀 카드를 선택";
                if(Cards.Count>=CardCap && ((uint)exchange>=Cards.Count || Cards[exchange]==Plank))return "교체할 카드를 선택";
                break;
            case SideKind.Note: if(Has(PerkNotes[p.A].Id))return "이미 받은 쪽지";break;
            case SideKind.Delay: if(Extended || Remaining!=1 || Due==0)return "유예를 받을 수 없다";break;
            case SideKind.Sixth: if(Side.Sixth || Cards.Count!=5)return "다섯 칸이 모두 찼을 때만 가능";break;
        }
        return null;
    }

    public static (int freed,int bribe,int target,int coerced) Orders(Proposal p,int arg)=>(
        p.Kind==SideKind.Release?p.Person:-1,p.Kind==SideKind.Bribe?p.Person:-1,
        p.Kind==SideKind.Bribe?arg:-1,p.Kind==SideKind.Threat?p.Person:-1);
    public bool AcceptSide(Proposal p,int arg=-1,int exchange=-1)
    {
        if(SideBlock(p,arg,exchange)!=null)return false;
        if(p.Shared)
        {
            var (f,b,t,c)=Orders(p,arg);
            if(!CanShareDay(0,f,b,t,c))return false;
            ShareDay(0,f,b,t,c);
        }
        int price=p.Kind==SideKind.Neighbor?arg:p.Kind==SideKind.Promise && arg==1?PromisePrice:p.Fee;
        Gold-=price;
        if(p.Cuts!=0)
        {
            Fingers+=p.Cuts;
            Side=Side with {Cuts=Side.Cuts+p.Cuts,Ban=Side.Ban+p.Cuts,CutRound=Round};
        }
        string label=p.Title;
        switch(p.Kind)
        {
            case SideKind.Promise:
                if(price>0)
                {
                    GainTickets(1,"감옥 구매");
                    label=$"{p.Name}  ·  −{price}G  /  티켓 +1장 구매 완료";
                }
                else label=$"{p.Name} 베팅  ·  2명 이상 처치 + 생존 시 티켓 +{PromiseTickets}장";
                break;
            case SideKind.Bribe: label+=" → "+SideFighter(arg).Name+" · 6초";break;
            case SideKind.Threat: label+=" · 근접 우선 · 방어력 −20%";break;
            case SideKind.Release:
                Grant(arg,-1);
                label+=" · "+Traits[arg].Name+" Lv."+LevelOf(arg);
                Side=Side with {ReleaseRound=Round};
                break;
            case SideKind.Neighbor: label+=$" · {arg}G → {p.Return(arg)}G";break;
            case SideKind.Relic:
                if(ItemKindsHeld>=ItemCap)Inventory[exchange]=0;
                Inventory[RelicStart+p.Person]=1;
                Side=Side with {RelicName=p.Name};
                label+=" · 다음 경기 한정";
                break;
            case SideKind.RareCard:
                Grant(arg,Cards.Count>=CardCap?exchange:-1);
                Side=Side.Bound<0?Side with {Bound=arg}:Side with {Bound2=arg};
                label=Traits[arg].Name+" · 판매 금지";
                break;
            case SideKind.Note: GrantPerk(PerkNotes[p.A].Id);break;
            case SideKind.Sixth: Side=Side with {Sixth=true};break;
            case SideKind.Delay:
                Extended=true;Deadline++;
                Side=Side with {DelayRound=Round};
                label+=" · 마감 +1경기";break;
        }
        Side=Side with {Accepted=p,Left=null,Right=null,Cart=null,Cutter=null,Amount=price,Receipt=label};
        return true;
    }
    void StartSideDay()
    {
        Side=Side with {NextRoyal=0,Freed=-1,Bribe=-1,Target=-1,Coerced=-1,Left=null,Right=null,Cart=null,Cutter=null,
            GoldHits=0,Paid=0,Result="",Omen=false,Lit=0,LitHigh=0,Killer=-1,Souvenirs=0,
            RelicName=Side.Accepted is {Kind:SideKind.Relic} p?p.Name:""};
    }
    public bool HasOmenBet=>Side.Accepted is {Kind:SideKind.Neighbor,Event:SideBet.Cliff} && !Side.Omen;
    void CancelOmenBet()
    {
        if(!HasOmenBet)return;
        int refund=Math.Min(int.MaxValue-Gold,Side.Amount);
        Gold+=refund;
        Side=Side with {Omen=true,Receipt=$"예언주 · 옆방 내기 취소 · {refund}G 반환",Paid=refund};
    }
    // 1 = won, 0 = refund, -1 = lost. Only the combat log decides the outcome.
    int ResolveBet(Proposal p,Fighter pick)
    {
        var a=SideFighter(p.Person);
        int Death(int k)=>Match.DeathTicks[k]<0?int.MaxValue:Match.DeathTicks[k];
        switch(p.Event)
        {
            case SideBet.Dry:return a.Kills==0?1:-1;
            case SideBet.Duel:return Death(p.Rival).CompareTo(Death(p.Person));
            case SideBet.Cliff:
                if(Match.FirstDeath<0)return 0;
                var first=Match.Fighters.Where(f=>Death(f.Kind)==Death(Match.FirstDeath)).ToArray();
                return first.All(f=>f.Fallen)?1:first.All(f=>!f.Fallen)?-1:0;
            case SideBet.DuelKills:return pick.Kills.CompareTo(a.Kills);
            default:return a.Alive?-1:1;
        }
    }
    void SettleSide(Fighter pick)
    {
        var p=Side.Accepted;
        string note="";
        if(p?.Kind==SideKind.Neighbor)
        {
            int result=Side.Omen?0:ResolveBet(p,pick);
            int stake=Side.Amount;
            int amount=Side.Omen?Side.Paid:Math.Min(int.MaxValue-Gold,result==0?stake:result>0?p.Return(stake):0);
            note=Side.Omen?Side.Receipt:$"옆방 · {p.Condition} · "+(result==0?$"무효 · {stake}G 환불":
                result>0?$"적중 · {amount}G 수령 (순익 +{amount-stake}G)":$"실패 · −{stake}G");
            if(!Side.Omen && amount>0)
            {
                Gold+=amount;
                Actions=(int)Math.Min(int.MaxValue,(long)Actions+amount);
                OnPayment?.Invoke(new(pick,"옆방 내기",amount,1,0,amount){Expression=note});
            }
            int wins=result>0?Side.Wins+1:result==0?Side.Wins:0;
            Side=Side with {Paid=amount,Wins=wins>=2?0:wins,Closed=wins>=2?Match.Day:Side.Closed,
                Neighbor=Side.Neighbor+(wins>=2?1:0)};
        }
        if(Side.PaidPromise)note=$"{p.Name} · 티켓 1장 구매 완료 (−{Side.Amount}G)";
        else if(p?.Kind==SideKind.Promise)
        {
            bool ok=pick.Kind==p.Person && pick.Kills>=2 && pick.Alive;
            if(ok)GainTickets(PromiseTickets,p.Title);
            note=p.Title+" · "+(pick.Kind!=p.Person?"다른 선수에 베팅 · 보상 없음":
                $"{pick.Kills}명 처치 · {(pick.Alive?"생존":"탈락")} · "+(ok?$"티켓 +{PromiseTickets}장":"보상 없음"));
        }
        if(RoyalTickets>0 && pick.Alive)
        {
            GainTickets(RoyalTickets,RoyalTitle(Match.Royal));
            note+=(note.Length>0?"    /    ":"")+$"황제 하사 · 티켓 +{RoyalTickets}";
        }
        if(p?.Kind==SideKind.Relic)Inventory[RelicStart+p.Person]=0;
        Side=Side with {Ban=Math.Max(0,Side.Ban-(Match.Royal==4?0:1)),Losses=pick.Alive?0:Side.Losses+1,
            Streak=pick.Alive?(pick.PersonId==Side.Last?Side.Streak+1:1):0,Last=pick.PersonId,Result=note,
            Accepted=null,Amount=0,Receipt=""};
    }
    static bool ValidSides(State s)
    {
        if(s.Side is not {} x)return true;
        static bool Valid(Proposal p)=>p==null || p.Place is >=0 and <=4 && Enum.IsDefined(p.Kind) && Enum.IsDefined(p.Event)
            && p.Place!=3 && p.Person is >=-1 and <8 && p.Rival is >=-1 and <8 && p.Fee is >=0 and <=40 && p.Factor is >=0 and <=12
            && (p.Kind!=SideKind.Note || (uint)p.A<PerkNotes.Length)
            && (p.Kind!=SideKind.RareCard || (uint)p.A<Traits.Length && (uint)p.B<Traits.Length)
            && (p.Kind is not (SideKind.Relic or SideKind.Promise or SideKind.Bribe or SideKind.Threat or SideKind.Release or SideKind.Neighbor) ||
                p.Person>=0 || p.Kind==SideKind.Neighbor && p.Event==SideBet.Cliff)
            && (p.Event!=SideBet.Duel || p.Rival>=0);
        return x is {NextRoyal:>=0 and <=6,GoldHits:>=0 and <=3,Freed:>=-1 and <8,Bribe:>=-1 and <8,
            Target:>=-1 and <8,Coerced:>=-1 and <8,Amount:>=0 and <=100,Receipt:not null,Result:not null,Cuts:>=0 and <=2,Ban:>=0}
            && x.Ban<=x.Cuts && x.Cuts<=s.Fingers && (!x.Sixth || x.Cuts==2)
            && Valid(x.Accepted) && Valid(x.Left) && Valid(x.Right) && Valid(x.Cart) && Valid(x.Cutter);
    }
}

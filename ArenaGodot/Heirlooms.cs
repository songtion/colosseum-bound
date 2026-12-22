using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public sealed partial class Fighter
{
    // Only permanent rolls belong to the mould. Buffs, injuries and gear expire.
    public sealed record Mould(int Kind,string Name,string Species,int Look,string Temper,int Tier,
        int Hp,int Attack,int Defense,float Speed,float Move,float Crit,float Dodge,float Parry,
        int Element,int Passive,int Art)
    {
        internal bool Valid=>Kind is >=0 and <8 && Name is {Length:>0 and <80} && Species is {Length:>0 and <60}
            && Look>=-1 && Look<FighterLooks.All.Length && Tier is >=0 and <=6 &&
            Hp is >0 and <2000 && Attack is >0 and <1000 && Defense is >-200 and <500 &&
            Speed is >0 and <20 && Move is >0 and <40 && Crit is >=0 and <2 && Dodge is >=0 and <2 &&
            Parry is >=0 and <2 && Element>=0 && Element<Elements.Length && Passive>=0 && Passive<Passives.Length &&
            Art>=0 && Battle.TemperKnown(Temper);
        public string Ability=>(Art&(1<<30))!=0?Finishers[Kind].Name:Passives[Passive].Name;
    }
    internal Mould CastFace()=>new(Kind,Name,Species,Look,Personality,Tier,_maxHp,_baseAttack,
        _baseDefense,_speed,_move,_crit,_dodge,_parry,Element,PassiveId,ArtSeed);
    internal void WearFace(Mould face,string temperDescription)
    {
        Name=face.Name;Species=face.Species;Look=face.Look;
        Personality=face.Temper;PersonalityDesc=temperDescription;
        Tier=face.Tier;Legend=Tier==0;
        _entryHp=Hp=_maxHp=face.Hp;
        _baseAttack=face.Attack;_baseDefense=face.Defense;_speed=face.Speed;_move=face.Move;
        _crit=face.Crit;_parry=face.Parry;_dodge=face.Dodge;
        Element=face.Element;PassiveId=face.Passive;ArtSeed=face.Art;
        ResetArt();PriceStats();
    }
}

public sealed partial class Battle
{
    public Fighter.Mould Recalled {get;private set;}
    internal static bool TemperKnown(string value)=>Tempers.Any(t=>t.Label==value);
    public static string MaskJob(int k)=>Classes[k].Job;
    public static string MaskWeapon(int k)=>Classes[k].Weapon;
    // Retain the original seat, combat timers and random stream on day one.
    internal void Recall(Fighter.Mould face)
    {
        if(face==null)return;
        if(!face.Valid || Day!=1 || _ticks!=0)throw new InvalidDataException("Invalid death mask");
        Recalled=face;
        Fighters.Single(f=>f.Kind==face.Kind).WearFace(face,Tempers.First(t=>t.Label==face.Temper).Desc);
        PriceField(true);
    }
    void PriceField(bool tiers)
    {
        float average=Fighters.Sum(f=>f.Power)/8f;
        foreach(var f in Fighters)
        {
            f.Chip=Math.Clamp(10+(int)MathF.Round((average-f.Power)*.65f),5,18);
            f.OddsQ=tiers?Price(f.Power-average):0;
        }
    }
}

public sealed partial class Run
{
    public enum Forgery { None, Blood, Noble, Coward, Mad, Smuggler, Condemned }
    public static readonly (string Name,string Gain,string Cost)[] ForgedTerms={
        ("기본 계약","추가 효과 없음","기본 규칙"),
        ("피의 계약","처치 수당 ×3","생존 배당 ×0.8"),
        ("귀족의 계약","시작 티켓 +5장","매 계약 원금 +25%"),
        ("겁쟁이의 계약","회피 · 패링 수당 ×2.5","정타 수당 절반"),
        ("광인의 계약","전투력 5위 이하 카드 수당 ×2","전투력 1~3위 베팅 금지"),
        ("밀수업자의 계약","매일 후원품 1개 · 빈칸 필요","후원품 가격 ×1.5"),
        ("사형수의 계약","성장 ×1.5 · 도장 +1, +2 교대","손가락 3개 압류")
    };
    public sealed record DeathMask(Fighter.Mould Face,int Wins,int Kills,long Gold,int Power)
    {
        internal bool Valid=>Face is {Valid:true} && Wins>=0 && Kills>=0 && Gold>=0 && Power>0;
    }
    public sealed record Career(bool Backed,int Kills,long Gold);
    public sealed record Legacy(int Wallet,Forgery Paper,bool Seal,int VetoRound,Career[] Careers,DeathMask[] Dead)
    {
        public bool[] ExtraStampDue {get;init;}
    }
    readonly Career[] careers=new Career[8];
    readonly List<DeathMask> fallen=new();
    public IReadOnlyList<DeathMask> Fallen=>fallen;
    public int Wallet {get;private set;}=-1;
    public Forgery Paper {get;private set;}
    public bool ImperialSeal {get;private set;}
    int vetoRound=-1;
    public bool MadBonus(Fighter f)=>Paper==Forgery.Mad && f!=null && Match.PowerRank(f)>=5;
    public bool CanVeto=>ImperialSeal && Phase==Phase.Shop && PendingRoyal!=0 && vetoRound!=Round;
    internal void UseSharedSeal()=>vetoRound=Round;
    public bool Veto()
    {
        if(!CanVeto)return false;
        var rules=Enumerable.Range(1,6).Where(i=>i!=PendingRoyal &&
            (i!=1 || Match.GoalOn(Match.Day+1)>(Sworn(Oath.Bloodbath)?2:1)) &&
            (i!=3 || !Sworn(Oath.BeastNight)) &&
            (i!=4 || !(Sworn(Oath.Delivery)||Inventory.Skip(RelicStart).Any(n=>n>0)))).ToArray();
        int next=rules[new Random(unchecked(seed*17+Round*157+Match.Day)).Next(rules.Length)];
        vetoRound=Round;
        Side=Side with {NextRoyal=next};
        OfferSides();
        return true;
    }
    internal void TakeHeirlooms(int wallet,Fighter.Mould face,Forgery paper,bool seal)
    {
        if(!Series || Match.Day!=1 || Phase!=Phase.Betting || Pick!=null || !Enum.IsDefined(paper) ||
            wallet< -1 || wallet>=Traits.Length)throw new InvalidOperationException();
        Wallet=wallet;Paper=paper;ImperialSeal=seal;
        Match.Recall(face);
        if(Paper==Forgery.Noble)
        {
            Tickets+=5;
            Due=openingPrincipal=FaceValue(openingPrincipal);
        }
        if(Paper==Forgery.Condemned)Fingers=3;
        DailyParcel();
    }
    static int NoblePrincipal(int debt)=>(int)((debt*5L+3)/4);
    int FaceValue(int debt)=>Paper==Forgery.Noble?NoblePrincipal(debt):debt;
    void DailyParcel()
    {
        if(Paper!=Forgery.Smuggler || ItemKindsHeld>=ItemCap)return;
        var pool=Enumerable.Range(0,RelicStart).Where(i=>Inventory[i]==0 && (CalendarDay!=1 || i is not (8 or 25))).ToArray();
        Inventory[pool[new Random(unchecked(seed*29+CalendarDay)).Next(pool.Length)]]=1;
    }
    void RememberDead()
    {
        if(!Series)return;
        foreach(var f in Match.Fighters)
        {
            var prior=f.Returning?careers[f.Kind]:null;
            var record=new Career(f==Pick || prior?.Backed==true,(prior?.Kills??0)+f.Kills,
                (prior?.Gold??0)+(f==Pick?(long)Survival+Actions:0));
            careers[f.Kind]=f.Alive?record:null;
            if(!f.Alive && record.Backed)
                fallen.Add(new(f.CastFace(),f.Survived,record.Kills,record.Gold,f.Power));
        }
    }
    Legacy SaveLegacy()=>Series?new(Wallet,Paper,ImperialSeal,vetoRound,(Career[])careers.Clone(),fallen.ToArray())
        {ExtraStampDue=Paper==Forgery.Condemned?(bool[])extraStampDue.Clone():null}:null;
    void ReadLegacy(Legacy s)
    {
        if(s==null)return;
        if(!Series || !Enum.IsDefined(s.Paper) || s.Wallet< -1 || s.Wallet>=Traits.Length ||
            s.VetoRound< -1 || s.VetoRound>Round || s.Careers is not {Length:8} ||
            s.Dead==null || s.Dead.Length>Match.Day || s.Dead.Any(m=>m is not {Valid:true}))
            throw new InvalidDataException("Invalid vault record");
        Wallet=s.Wallet;Paper=s.Paper;ImperialSeal=s.Seal;vetoRound=s.VetoRound;
        if(Paper==Forgery.Condemned && s.ExtraStampDue is {} due)
        {
            if(due.Length>Traits.Length)throw new InvalidDataException("Invalid training record");
            foreach(int id in Cards)extraStampDue[id]=id<due.Length && due[id];
        }
        s.Careers.CopyTo(careers,0);fallen.AddRange(s.Dead);
    }
}

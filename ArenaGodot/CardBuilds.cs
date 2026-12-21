using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Run
{
    internal const int Pain=70, Steel=71, Resolve=72, Heart=73,
        Image=74, Accelerate=75, Shadow=76, Rampage=77,
        Addiction=78, Echo=79, Forbidden=80, Archmage=81, Spellblade=82;
    public static readonly int[] ClassicCards=Enumerable.Range(0,70).ToArray();
    public static readonly string[] Paths={"힘","민첩","지능","혼합","처형·낙사","역배·생존","경제·후원"};
    static readonly int[][] families={
        new[]{4,5,12,15,22,27,28,37,Pain,Steel,Resolve,Heart},
        new[]{0,1,2,7,14,23,24,25,Image,Accelerate,Shadow,Rampage},
        new[]{8,11,16,17,41,42,43,44,Addiction,Echo,Forbidden,Archmage},
        Enumerable.Range(Spellblade,9).ToArray(),
        new[]{3,9,10,13,33,36,39,40},
        new[]{6,20,21,46,48,49,65},
        new[]{29,31,57,61,62,63,66,67,68,69}
    };
    public static readonly int[] SeriesCards=families.SelectMany(row=>row).OrderBy(id=>id).ToArray();
    public int[] Catalogue=>Series?SeriesCards:ClassicCards;
    public static int Family(int id)=>Array.FindIndex(families,row=>Array.IndexOf(row,id)>=0);
    public static string PathName(int id)=>Family(id) is >=0 and var i?Paths[i]:"계승";

    // A converted action is an allowance condition only. No attack, victim,
    // cooldown, kill, status, combat statistic or further combat event is created.
    internal static string OutputOf(int id)=>id switch
    {
        Resolve or 88=>"피격",
        Image or Shadow or 86=>"정타",
        Forbidden or Spellblade or 85 or 87 or 89=>"스킬",
        83 or 90=>"회피",
        84=>"패링",
        _=>null
    };
    static string InputOf(int id)=>id switch
    {
        Spellblade=>"정타",87=>"피격",_=>Traits[id].Detail
    };
    public static string Route(int id)=>OutputOf(id) is {} output?$"{Traits[id].Detail} → {output}":null;
    static bool Listens(int id,string key)=>key!=null && (id switch
    {
        0 or 7 or 24 or 25 or Accelerate=>"정타",
        8 or Addiction or Archmage or Echo=>"스킬",
        1 or 14=>"회피",4 or 15=>"패링",Pain or Steel or Heart=>"피격",
        _=>OutputOf(id)!=null?InputOf(id):null
    })==key;

    public string LinkedNames(int id)
    {
        int before=Cards.FindIndex(c=>c!=id && Listens(id,OutputOf(c)));
        int after=Cards.FindIndex(c=>c!=id && Listens(c,OutputOf(id)) && (before<0 || c!=Cards[before]));
        if(before<0 && after<0)return null;
        return (before<0?"":Traits[Cards[before]].Name+" → ")+Traits[id].Name+
            (after<0?"":" → "+Traits[Cards[after]].Name);
    }
    static readonly (int A,int B)[] BuildPairs={
        (0,Image),(0,Shadow),(8,Spellblade),(11,Wake),(10,Gawk),(12,Narrow),(Pain,Heart),(Pain,Steel),(4,Pain),(4,27),(1,27),(0,25),(0,24),(0,7),
        (0,2),(1,14),(2,Shadow),(8,Addiction),(8,Archmage),(8,Echo),(1,Rampage),
        (11,Forbidden),(11,16),(11,41),(11,17),(11,44),(16,43),(16,42),
        (5,22),(12,22),(5,46),(3,33),(3,10),(10,13),(10,40),(6,20),(6,49)
    };
    static bool PairsWith(int a,int b)=>Listens(a,OutputOf(b)) || Listens(b,OutputOf(a)) ||
        InputOf(a)==InputOf(b) && OutputOf(a)!=null && OutputOf(b)!=null ||
        InputOf(a)=="회피" && b==1 || InputOf(a)=="패링" && b==4 ||
        InputOf(a)=="정타" && b==0 || InputOf(a)=="스킬" && b==8 ||
        InputOf(a)=="피격" && b==Pain || InputOf(a)=="치명타" && b==2 ||
        BuildPairs.Contains((a,b)) || StarterPairs.Contains((a,b));
    public int BuildPartner(int id)
    {
        if(id<0 || Cards.Contains(id))return -1;
        foreach(int c in Cards)if(PairsWith(id,c)||PairsWith(c,id))return c;
        return -1;
    }
    int ChoosePartner(Random shop,List<int> pool)
    {
        // Keep the initial grade odds on the other two shelves. Give the
        // player one relevant choice, never a guarantee of a particular ID.
        var choices=pool.Where(id=>BuildPartner(id)>=0).ToArray();
        return choices.Length>0?choices[shop.Next(choices.Length)]:-1;
    }
    int ChooseFromGrade(Random shop,List<int> shelf)
    {
        if(Series && Cards.Count>0 && shelf.Count>1 && shop.Next(4)==0)
        {
            int path=Family(Cards[shop.Next(Cards.Count)]);
            var related=shelf.Where(c=>Family(c)==path).ToArray();
            if(related.Length>0)return related[shop.Next(related.Length)];
        }
        return shelf[shop.Next(shelf.Count)];
    }
}


public sealed partial class Fighter
{
    internal int CardStrength, CardAgility, CardIntellect;
}

public sealed partial class Battle
{
    // Apply temporary gains at tick boundaries. A checkpoint replays the same
    // gains without invoking any payment handlers or consuming combat RNG.
    const int GrowthOrder=200;
    readonly int[] queuedGrowth=new int[8];
    bool hasGrowth;
    internal void QueueGrowth(Fighter f,int type)
    {
        if(!f.AttrRules || !f.Alive || Done)return;
        hasGrowth=true;
        ref int growthBits=ref queuedGrowth[f.Kind];
        int shift=type*4;
        if(((growthBits>>shift)&15)<12)growthBits+=1<<shift;
    }
    void FlushGrowth()
    {
        if(!hasGrowth)return;
        foreach(var f in Fighters)
        {
            int bits=queuedGrowth[f.Kind];
            if(bits!=0 && f.Alive && !Done)ApplyGrowth(f,bits);
            queuedGrowth[f.Kind]=0;
        }
        hasGrowth=false;
    }
    void ApplyGrowth(Fighter f,int bits)
    {
        if(f==null || !f.Alive || !f.AttrRules || Done || _ticks==0 || bits is <1 or >4095)
            throw new System.IO.InvalidDataException("Invalid temporary card bonus");
        int str=f.CardStrength,agi=f.CardAgility,intel=f.CardIntellect;
        f.CardStrength=Math.Min(12,str+2*(bits&15));
        f.CardAgility=Math.Min(12,agi+((bits>>4)&15));
        f.CardIntellect=Math.Min(12,intel+2*(bits>>8));
        if(str==f.CardStrength && agi==f.CardAgility && intel==f.CardIntellect)return;
        f.SyncStrength();
        _pickups.Add(new Pickup(Day,_ticks,f.Kind,GrowthOrder+bits));
    }
}

public sealed partial class Run
{
    public static int CopyChance(int id,int level)=>id==Rampage?
        (int)Math.Min(100,10L+2L*(level-1)):(int)Math.Min(100,30L+5L*(level-1));

    // A single roll per real action for the entire allowance tree. Only
    // money can be copied, never the conversions, rolls or stat gains.
    bool Repeat(Fighter f,int slot,int times)
    {
        if(slot<0 || times<1)return false;
        int chance=CopyChance(Cards[slot],CardLevels[slot])*times;
        int roll=unchecked(seed*11939+Match.Day*7103+f.Kind*977+(++wagers[f.Kind].Rerolls)*3571);
        return new Random(roll).Next(100)<chance;
    }
    public string LastRoute {get;private set;}
    public int RouteTick {get;private set;}
    // Each locked seat supplies only the ordered conversions and growth cards.
    // Replaying these streams on every peer keeps combat identical even after
    // a local elimination. Their wages, RNG and inventory stay private.
    public sealed record GrowthSeat(int Kind,int[] Deck)
    {
        public int VirtualHits {get;set;}
        public int Incoming {get;set;}
    }
    readonly List<GrowthSeat> growthSeats=new();
    const int DeckOrder=1000000;
    static bool GrowthCard(int id)=>id is Steel or Accelerate or Addiction;
    static bool AffectsGrowth(int id)=>GrowthCard(id) || OutputOf(id)!=null;
    internal int GrowthMessage()
    {
        if(!Cards.Any(GrowthCard))return 0;
        int code=0;
        for(int i=Cards.Count-1;i>=0;i--)
            if(AffectsGrowth(Cards[i]))code=code*22+Cards[i]-Pain+1;
        return DeckOrder+code;
    }
    internal static int[] DecodeGrowth(int order)
    {
        if(order<=DeckOrder)return null;
        var ids=new List<int>();
        for(int n=order-DeckOrder;n>0;n/=22)
        {
            int id=n%22+Pain-1;
            if(ids.Count==MaxRack || !AffectsGrowth(id) || ids.Contains(id))return null;
            ids.Add(id);
        }
        return ids.Any(GrowthCard)?ids.ToArray():null;
    }
    public void GateOrder(int kind,int order)
    {
        if(order<DeckOrder){Match.Apply(kind,order);return;}
        if(kind is >=0 and <8 && growthSeats.Count<8 && DecodeGrowth(order) is {} deck)
            growthSeats.Add(new(kind,deck));
    }
    void SharedGrowth(Fighter a,Fighter b,string key,int value)
    {
        foreach(var seat in growthSeats)
        {
            if(a.Kind==seat.Kind && a.Alive && key is ("정타" or "회피" or "패링" or "스킬" or "치명타" or "상태이상"))
                ChainAction(a,key,b,null,seat);
            if(key=="정타" && value>0 && b!=null && b!=a && b.Kind==seat.Kind && b.Alive)
                ChainAction(b,"피격",a,null,seat);
        }
    }
    void ChainAction(Fighter f,string root,Fighter opponent,Func<int,bool> original,GrowthSeat seat=null)
    {
        IReadOnlyList<int> deck=seat==null?Cards:seat.Deck;
        int ramp=seat==null?Slot(Rampage):-1,echo=seat==null?Slot(Echo):-1;
        int copy=Repeat(f,ramp,f.Agility/10)?1<<ramp:0;
        int converted=0;
        string best=null;
        int depth=0;
        void Visit(string key,string source,string path,int steps,int origin=-1)
        {
            ref var w=ref wagers[f.Kind];
            if(key=="정타" && source!=null)
            {
                if(seat==null)w.VirtualHits++;else seat.VirtualHits++;
            }
            if(key=="피격")
            {
                if(seat==null)w.Incoming++;else seat.Incoming++;
            }
            int hits=f.Hits+(seat?.VirtualHits??w.VirtualHits), taken=seat?.Incoming??w.Incoming;
            int next=0;
            for(int i=0;i<deck.Count;i++)
            {
                int id=deck[i],bit=1<<i;
                if((converted&bit)!=0 || OutputOf(id)==null || InputOf(id)!=key)continue;
                if(id==Spellblade && hits%3!=0 || id==87 && taken%3!=0)continue;
                next|=bit;
            }
            // Reserve all outgoing conversions before visiting the first child.
            // A cycle can never consume the same card twice on a root action.
            converted|=next;
            if(seat!=null || growthSeats.Count==0)
            {
                if(key=="피격" && taken%5==0 && deck.Contains(Steel))Match.QueueGrowth(f,0);
                if(key=="정타" && hits%5==0 && deck.Contains(Accelerate))Match.QueueGrowth(f,1);
                if(key=="스킬" && deck.Contains(Addiction))Match.QueueGrowth(f,2);
            }
            int doubles=copy;
            if(key=="스킬" && doubles==0 && Repeat(f,echo,1))doubles=1<<echo;
            bool Pays(int id)
            {
                if(OutputOf(id)!=null)return (next&(1<<Slot(id)))!=0;
                if(key=="정타")
                {
                    if(id==0)return hits%3==0;
                    if(id==Whetstone || id==Accelerate)return hits%5==0;
                    if(id==7)return f.Agility>=25 && hits%20==0;
                    if(id==Encore)return Frenzy;
                }
                if(id==Steel)return key=="피격" && taken%5==0;
                if(id==Addiction)return key=="스킬";
                if(source==null && original!=null)return original(id);
                // Only allowance tests. Do not fake a victim, hit an actual
                // enemy or start a combat timer for an imaginary attack.
                return Traits[id].When(f,key);
            }
            int before=Pot;
            if(seat==null)Fire(f,key,opponent,Pays,source==null?null:source+" → "+key,doubles,origin);
            if(steps>depth && Pot>before)
            {
                depth=steps;
                best=path;
            }
            for(int i=0;i<deck.Count;i++)
                if((next&(1<<i))!=0)
                    Visit(OutputOf(deck[i]),Traits[deck[i]].Name,path+" → "+OutputOf(deck[i]),steps+1,deck[i]);
        }
        Visit(root,null,root,0);
        if(best!=null && (LastRoute==null || Match.CurrentTick-RouteTick>55 || LastRoute.Length<=best.Length))
        {
            LastRoute=best;
            RouteTick=Match.CurrentTick;
        }
    }
}


using System.Text.Json;
using P=Run.Perk;
using O=Run.Oath;

// Deterministic event sequences exercise conditions that are rare in random
// fights. End-of-match rewards and forfeits are checked against real battles.
static class TriggerNoteChecks
{
    static void Check(bool ok,string name)
    {
        if(!ok)throw new InvalidOperationException("Renewal triggers: "+name);
    }
    static Run Open(int[] ids,P perks=0,O oath=0,int seed=45,int seat=0,int stake=20,
        int fingers=0,int signed=-1,int seal=-1)
    {
        var run=new Run(seed);
        var candidate=run.Match.Fighters[seat];
        var r=Run.Restore(run.Capture() with
        {
            Gold=200,Cards=ids,CardLevels=ids.Select(_=>1).ToArray(),Brands=null,
            Stake=stake,Perks=(int)perks,Oaths=(int)oath,Fingers=fingers,SealCard=seal,
            Signed=signed>=0?candidate.Kind:-1,SignedName=signed>=0?candidate.Name:null,
            SignedPicks=Math.Max(signed,0)
        });
        r.Bet(r.Match.Fighters[seat]);
        r.Start();
        Check(r.Phase==Phase.Fight && r.Stake==stake,"fixture opens");
        return r;
    }
    static Run Resume(Run r)
    {
        var saved=r.Capture();
        var copy=Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(saved)));
        Check(copy.Gold==r.Gold && copy.Pot==r.Pot && copy.RawPot==r.RawPot &&
            copy.SettledPot==r.SettledPot && copy.KeepsakeGold==r.KeepsakeGold,"receipt survives save");
        return copy;
    }
    static void Send(Run r,string key,int actor=0,int target=1,int value=0)=>
        r.Match.OnEvent(r.Match.Fighters[actor],r.Match.Fighters[target],key,value);
    static void Combat()
    {
        // The 15th and 20th hits do not themselves pay the skill card.
        // Each threshold must nevertheless reprice all earlier skill wages.
        var hits=Open(new[]{8},P.FrenzyHits,O.Fury);
        Send(hits,"스킬");
        Check(hits.Pot==0 && hits.NoteProgress.Contains("/15"),"fury withholds");
        var held=hits.Capture();
        Send(hits,"스킬");
        hits=Resume(Run.Restore(held));
        hits.Pick.Hits=15;Send(hits,"정타");
        Check(hits.RawPot==12 && hits.Pot==12,"fury release, checkpoint was immutable");
        hits.Pick.Hits=20;Send(hits,"정타");
        Check(hits.Pot==24,"white twenty hits reprices earlier earnings");
        Send(hits,"스킬");
        Check(hits.Pot==48,"no recursive repricing");
        var guard=Open(new[]{1,4},P.GhostHand,O.FirstGuard);
        Send(guard,"회피");
        Check(guard.RawPot==48 && guard.Pot==96 && guard.ChainLength==2,"dodge and parry link once");
        guard=Resume(guard);
        Send(guard,"정타",1,0);Send(guard,"패링");
        Check(guard.Pot==192,"first guard remains won");
        var late=Open(new[]{1,4},P.GhostHand,O.FirstGuard);
        Send(late,"정타",1,0);
        late=Resume(late);
        Send(late,"패링");
        Check(late.Pot==0 && late.NoteProgress.Contains("0"),"late guard loses");
        var counter=Open(new[]{5},P.CounterLaw|P.Whetstone);
        Send(counter,"패링");counter=Resume(counter);
        counter.Pick.Hp=1;
        counter.Pick.Hits=6;Send(counter,"정타");
        Check(counter.RawPot==25,"counter ×5 after fifth hit");
        counter.Pick.Hits=7;Send(counter,"정타");
        Check(counter.RawPot==30,"counter consumed exactly once");

        var trio=Open(new[]{1,4,3},0,O.Trio);
        Send(trio,"회피");Send(trio,"패링");
        Check(trio.RawPot==0 && trio.ChainLength==2,"two cards withheld for trio");
        trio=Resume(trio);Send(trio,"처치");
        Check(trio.RawPot==26 && trio.ChainFactor==5 && trio.Pot==130,"three releases whole subtotal");
        var cliff=Open(new[]{4,39},P.CliffTax|P.Gravity,O.Cliff,stake:80);
        Send(cliff,"패링");
        Check(cliff.Pot==5,"cliff pays half without a fall");
        cliff=Resume(cliff);Send(cliff,"낙사",1,2);
        Check(cliff.RawPot==90 && cliff.FlatPot==16 && cliff.Pot==196,"cliff reprices earlier wages and pays tax");
        Send(cliff,"낙사");
        Check(cliff.PotMult(cliff.Pick,0)==1.5 && cliff.FlatPot==32,"gravity only on own fall");

        var plague=Open(new[]{11},P.Pollution|P.DeathCert,O.Plague);
        Send(plague,"상태이상",value:0);
        Check(plague.Pot==0,"one type withheld");
        plague=Resume(plague);Send(plague,"상태이상",target:2,value:3);
        Check(plague.Pot==(18+24)*4,"two types on two victims");
        Send(plague,"처치",3,1);
        Check(plague.Pot==(18+24+18)*4,"only first victim repeated");
        Send(plague,"처치",3,1);
        Check(plague.Pot==(18+24+18)*4,"certificate cannot pay twice");
        plague=Resume(plague);Send(plague,"처치",3,2);
        Check(plague.Pot==(18+24)*8,"separate certificate across a save");
    }
    static void WhiteNotes()
    {
        var repeat=Open(new[]{3},P.LeftHand|P.BloodBond,fingers:2,signed:1,seal:3);
        for(int i=0;i<4;i++)Send(repeat,"처치");
        Check(repeat.RawPot==10*2*3/2*2*7,"left edge × blood bond × second signature × first three seals");
        var chain=Open(new[]{3},P.KillChain|P.BloodBounty,stake:80);
        Send(chain,"퍼스트킬",1,2);
        Check(chain.Pot==0,"someone else's first kill pays nothing");
        Send(chain,"퍼스트킬");
        for(int i=1;i<=3;i++){chain.Pick.Kills=i;Send(chain,"처치");}
        Check(chain.FlatPot==40 && chain.RawPot==60,"stake-scaled first kill plus escalating kills");
        var fans=Open(new[]{3},P.Fans);
        for(int i=0;i<5;i++)Send(fans,"낙사",1,2);
        int before=fans.FrenzyUntil;
        Send(fans,"처치");
        Check(fans.Pot==20 && Resume(fans).FrenzyUntil==before+120,"fans extend frenzy by two seconds");
        var odds=Open(new[]{3},P.Miracle|P.Tamer,O.BeastNight);
        int quote=odds.OddsQuarters(odds.Pick);
        Send(odds,"패시브");Send(odds,"패시브");
        odds=Resume(odds);
        Check(odds.OddsQuarters(odds.Pick)==quote*3/2,"one miracle per battle");
        odds.Match.OnBeast(new Beast(),odds.Pick,0,"쓰러짐");
        Check(odds.Pot==20 && odds.Pick.Kills==0 && odds.OddsQuarters(odds.Pick)==quote*3/2*3/2,
            "beast pays double kill wages and odds, no invented gladiator death");
        var thief=Open(new[]{3,1},P.Fence|P.LeftHand);
        Send(thief,"처치",1,2);
        Check(thief.Pot==0,"no thief before gift");
        thief.Match.Give(thief.Match.Fighters[1],2);
        thief=Resume(thief);
        Send(thief,"처치",1,2);Send(thief,"회피",1,2);Send(thief,"회피",1,2);
        Check(thief.Pot==6 && thief.RawPot==0 && thief.ChainLength==0,"thief base wages only, fractional coins accumulate");
    }
    static void LiveFights()
    {
        bool zero=false,high=false,carry=false;
        for(int seed=1;seed<=96 && !(zero && high && carry);seed++)
        {
            // Start with a nonempty pot so even a survivor with no titles has
            // something to forfeit. The board is determined by the real match.
            var r=Open(new[]{20,57,4},P.Scribe|P.MedalPay|P.Keepsake|P.Condolence,O.Glory,seed:seed);
            Send(r,"패링");
            r.Step(120);
            Check(r.Phase==Phase.Result,"natural finish");
            if(!r.Pick.Alive)
            {
                if(carry)continue;
                int deferred=r.KeepsakeGold;
                Check(deferred==10 && r.Actions==r.Forfeit/4 && deferred+r.Actions<=r.Forfeit,"carry plus salvage cannot duplicate the pot");
                r.OpenShop();r.Advance();r=Resume(r);r.Bet(r.Match.Fighters[0]);r.Start();
                Check(r.Pot==deferred && r.FlatPot==deferred && r.KeepsakeGold==0 &&
                      Resume(r).KeepsakeGold==0,"one pending carry, applied once");
                carry=true;continue;
            }
            int count=r.BoardTitles;
            if(count==0)
            {
                Check(r.RawPot==0 && r.FlatPot==0 && r.Survival==r.Stake*r.OddsQuarters(r.Pick)/4,
                    "zero titles loses table but keeps stake payout");
                zero=true;
            }
            if(count>=3)
            {
                int raw=10*(1+r.Pick.Parries)+20*(r.Match.Alive-1)+r.CardValue(1)*count*3;
                int expected=raw*r.ChainFactor;
                expected+=(int)Math.Round(expected*((1+.15*count)*3-1));
                Check(r.RawPot==raw && r.SettledPot==expected && r.PotMultiplierNames.Contains("황제의 총애"),
                    $"three titles: raw {r.RawPot}/{raw}, pot {r.SettledPot}/{expected}");
                high=true;
            }
            Resume(r);
        }
        Check(zero && high && carry,"coverage of both title outcomes and next-day carry");
    }
    public static void RunAll()
    {
        Combat();
        WhiteNotes();
        LiveFights();
        Console.WriteLine("Trigger notes OK | six conditional wagers, repricing, theft, deferred wages, titles and reload");
    }
}

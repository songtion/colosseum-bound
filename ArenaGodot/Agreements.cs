using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Run
{
    // Tickets for every day left on an early renewal, and the card for skipping two or more.
    public int BonusTrait { get; private set; }
    public int Round { get; private set; }
    // Restocking the shelf costs gold. It starts from the pact's scale, and is a fifth
    // dearer for every restock already paid today.
    public const int ShuffleBase=4;
    public int ShufflePrice => (int)Math.Ceiling(StagePrice(ShuffleBase)*Math.Pow(1.2,Math.Max(0,Reroll/5-1)));
    public int CreditDebt { get; private set; }
    public bool CanCredit => Phase==Phase.Shop && Due>0 && Remaining>0 && CreditDebt==0;
    public bool CanRenew => Phase==Phase.Shop && Due==0 && !FinalContract;
    public const int Term=3;
    public int RepayTickets => RoundTickets;
    int EarlyFactor=>Has(Perk.EarlyDouble)?2:1;
    public int BonusTickets=>EarlyTickets*RewardDays*EarlyFactor;
    public int BonusCopies=>RewardDays<2?0:Math.Min(EarlyFactor,MaxCardLevel-LevelOf(BonusTrait));
    int lastLoan;
    // Older contracts stored just the standard loan.
    public int LastLoan { get=>lastLoan>0?lastLoan:Loan; private set=>lastLoan=value; }
    // Keep the face value on a first contract signed before the new opening target.
    int openingPrincipal=Debts[0];
    // Preserve a signed principal on reload even when the next contract's price changes.
    int seriesPrincipal;
    public int Principal => Round==0 ? openingPrincipal : Series ? seriesPrincipal : Debts[Round];
    public int Prepaid => Principal+CreditDebt+RushDebt+DealDebt-Due-Waived;

    // A full rack must give up a card for a new bonus card. An owned one levels up.
    public bool BonusNeedsExchange => Cards.Count>=CardCap && !Cards.Contains(BonusTrait);

    // Credit is written down as gold debt at 150%. A ticket counts as TicketGold.
    public static int CreditCost(int price,bool gold=false) => ((gold?price:price*TicketGold)*3+1)/2;

    bool CanSpend(int price,bool credit,bool gold=false) => Phase==Phase.Shop && price>=0 &&
        // Tickets are never bought: credit covers gold prices only.
        (credit ? gold && CanCredit && Gold<price : (gold?Gold:Tickets)>=price);

    bool Spend(int price,bool credit=false,bool gold=false)
    {
        if(!CanSpend(price,credit,gold)) return false;
        if(credit)
        {
            // Finance the entire purchase. This marker persists after partial
            // payments so the same pact cannot borrow a second time.
            CreditDebt=CreditCost(price,gold);
            Due+=CreditDebt;
        }
        else if(gold) Gold-=price;
        else Tickets-=price;
        return true;
    }

    void DrawAgreement()
    {
        // Independent from the shop and match random streams. The displayed
        // card stays fixed through further matches and reloads of this pact.
        var rng=new Random(unchecked(seed ^ (Round*0x32fb44c7) ^ 0x75ac8d));
        BonusTrait=Catalogue[rng.Next(Catalogue.Length)];
    }

    public bool Renew(int replace=-1)
    {
        if(!CanRenew) return false;
        int copies=BonusCopies;
        if(copies>0 && BonusNeedsExchange)
        {
            if(replace!=-2 && (replace<0 || replace>=Cards.Count)) return false;
        }
        else if(replace!=-1) return false;

        // Commit only after the player resolves a full rack. Skipped days do
        // not simulate combat, or replenish fighters.
        // Lock the shown amounts and rare card before changing the rack or round.
        LastLoan=NextLoan;
        DealCard=Clause==BloodCard?BloodTarget().Id:-1;
        GainTickets(RepayTickets,"상환");
        GainTickets(BonusTickets,"조기 상환");
        if(replace!=-2)
            for(int n=0;n<copies;n++)Grant(BonusTrait,replace);
        if(Series)seriesPrincipal=NextPrincipal;
        Round++;
        CreditDebt=0;
        Oaths=0;
        PactMatches=PactDeaths=0;
        OfferTaken=Redials=0;
        deskCache=null;
        // A paid pact closes its deals. Open wagers with the lender are void.
        DealDebt=Waived=0;
        Doubled=Marked=Hoard=Bloody=Extended=false;
        Rush=0;
        Due=Principal;
        Gold=(int)Math.Min(int.MaxValue,(long)Gold+LastLoan);
        Deadline=CalendarDay+Term;
        // The clause chosen with the notes is written into the new pact.
        if(Clause>=0) AcceptDeal(Clause);
        Clause=DealCard=-1;
        DrawAgreement();
        OfferSides();
        // The player stays in the cellar and walks to the gate for the next match.
        return true;
    }
}

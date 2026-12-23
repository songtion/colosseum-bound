using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Run
{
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
    // Tickets for every day left on an early renewal. Renewing never hands out a card.
    public int BonusTickets=>EarlyTickets*RewardDays*(Has(Perk.EarlyDouble)?2:1);
    int lastLoan;
    // Older contracts stored just the standard loan.
    public int LastLoan { get=>lastLoan>0?lastLoan:Loan; private set=>lastLoan=value; }
    // Keep the face value on a first contract signed before the new opening target.
    int openingPrincipal=Debts[0];
    // Preserve a signed principal on reload even when the next contract's price changes.
    int seriesPrincipal;
    public int Principal => Round==0 ? openingPrincipal : Series ? seriesPrincipal : Debts[Round];
    public int Prepaid => Principal+CreditDebt+RushDebt+DealDebt-Due-Waived;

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

    public bool Renew()
    {
        if(!CanRenew) return false;
        // Skipped days do not simulate combat, or replenish fighters.
        // Lock the shown amounts before changing the round.
        LastLoan=NextLoan;
        GainTickets(RepayTickets,"상환");
        GainTickets(BonusTickets,"조기 상환");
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
        Clause=-1;
        OfferSides();
        // The player stays in the cellar and walks to the gate for the next match.
        return true;
    }
}

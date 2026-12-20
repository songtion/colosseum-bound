using System.Numerics;

// Reconstruct the previous 180-tick rule from the very same paid events.
// No events or odds are injected. Tickets and the cost of building the rack are excluded.
static class ChainSample
{
    public static void Compare(int count)
    {
        int[][] racks={new[]{1,3},new[]{4,15},new[]{0,8},new[]{1,4,3},new[]{1,4,3,0,8}};
        var lines=new List<(string name,int target,int oldMax,int newMax,int oldEvents,int newEvents)>();
        for(int seed=1;seed<=count;seed++)
        {
            var first=new Run(seed);
            first.Bet(first.Match.Fighters.MaxBy(f=>f.Power));first.SetStake(20);first.Start();first.Step(120);
            first.OpenShop();first.Advance();
            var state=first.Capture();
            foreach(var ids in racks)
            {
                var r=Run.Restore(state with{Cards=ids,CardLevels=ids.Select(_=>1).ToArray(),Brands=null});
                r.Bet(r.Match.Fighters.MaxBy(f=>f.Power));
                r.SetStake(20);
                int oldMask=0,allMask=0,tick=0,prev=0,max=0,oldEvents=0,newEvents=0;
                r.OnPayment=p=>{
                    if(!p.Pending || p.Mask==0)return;
                    if(r.Match.CurrentTick-tick>180)oldMask=0;
                    tick=r.Match.CurrentTick;
                    oldMask|=p.Mask;
                    allMask|=p.Mask;
                    var prevLen=BitOperations.PopCount((uint)oldMask);
                    var len=BitOperations.PopCount((uint)allMask);
                    if(len<max || p.Factor!=(len<2?1:r.ComboLevels[len-2])) throw new Exception("chain drift");
                    max=len;prev=Math.Max(prev,prevLen);
                    if(prevLen>=2)oldEvents++;
                    if(len>=2)newEvents++;
                };
                r.Start();r.Step(120);
                lines.Add((string.Join("+",ids.Select(id=>Run.Traits[id].Name)),ids.Length,prev,max,oldEvents,newEvents));
            }
        }
        Console.WriteLine("Top-power pick both days, 20G, second day, 1-level cards. Matches reaching all cards, then payments receiving x2 or more.");
        foreach(var g in lines.GroupBy(x=>x.name))
            Console.WriteLine($"{g.Key} [{g.Count()}] 3s {g.Count(x=>x.oldMax==x.target)} -> match {g.Count(x=>x.newMax==x.target)} | paid events {g.Sum(x=>x.oldEvents)} -> {g.Sum(x=>x.newEvents)}");
    }
}

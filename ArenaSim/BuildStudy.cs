using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

static partial class StrategyStudy
{
    record Plan(int Id,int[] Partners,int[] Items);
    [ThreadStatic] static Plan plan;
    [ThreadStatic] static bool flexible;
    static readonly Plan[] Plans={
        new(67,new[]{3,9,33,49,66},new[]{1,7,14}),
        new(0,new[]{74,76,75,77,24,25},new[]{6,7}),
        new(70,new[]{71,73,72,5,87},new[]{0,2,9}),
        new(4,new[]{15,89,72,83,27},new[]{9,17}),
        new(1,new[]{14,74,75,77,27},new[]{8,6}),
        new(8,new[]{82,78,81,79,86},new[]{2,0}),
        new(11,new[]{42,80,78,41,44,16},new[]{1,3,4,5}),
        new(10,new[]{39,36,40,13,3},new[]{12,20}),
        new(46,new[]{12,5,22,27,21},new[]{0,2}),
        new(-1,Array.Empty<int>(),Array.Empty<int>())};
    static bool Core(int id)=>id==Run.HeadPrice || Run.HasMilestone(id);
    static int PlanScore(int id)
    {
        if(plan.Id<0)return Core(id)?25:Legacy(id);
        if(id==plan.Id)return 72;
        if(Core(id))return flexible && id!=Run.HeadPrice?22:-100;
        if(plan.Partners.Contains(id))return 31;
        return Legacy(id);
    }
    static double Specialist(Fighter f,int id)=>id switch{
        0=>f.Kind==4?1.35:Math.Clamp(f.Speed-1,-.5,.7),
        4=>Math.Clamp(f.Parry*8-.75,-.65,1.35),
        1=>Math.Clamp(f.Dodge*8-.75,-.65,1.35),
        8=>Math.Clamp(6.0/Math.Max(1,f.Cooldown)-1,-.6,1.3),
        11=>f.Kind is 6 or 7?.7:f.Imbued?.6:0,
        10=>f.Kind==1?1.35:f.Kind is 6 or 2?.6:0,
        46=>f.Hp<.6*f.MaxHp?.25:0,
        70=>Math.Clamp((f.Hp-170)/90.0,-.5,.9),
        _=>0};
    public static void Builds(int count,string[] args)
    {
        string dir=args.FirstOrDefault(s=>s.StartsWith("--out="))?[6..]??"ArenaPreview/Builds";
        Directory.CreateDirectory(dir);
        var debt=args.FirstOrDefault(s=>s.StartsWith("--late="));
        if(debt!=null){
            var tail=debt[7..].Split(',').Select(int.Parse).ToArray();
            if(tail.Length!=5 || tail.Any(v=>v<=0 || v>10000000))throw new ArgumentException("Expected five late debts");
            tail.CopyTo(Run.SeriesDebts,3);
        }
        Console.WriteLine(string.Join(",",Run.SeriesDebts));
        bool noble=args.Contains("--noble"),noWallet=args.Contains("--no-wallet");
        var opts=new ParallelOptions{MaxDegreeOfParallelism=Math.Min(8,Math.Max(1,Environment.ProcessorCount-2))};
        var filter=args.FirstOrDefault(s=>s.StartsWith("--only="))?[7..]?.Split(',').Select(int.Parse).ToArray();
        foreach(var p in Plans.Where(p=>filter==null || filter.Contains(p.Id)))
        {
            var rows=new Row[count];
            Parallel.For(0,count,opts,i=>{
                plan=p;flexible=args.Contains("--mixed");
                try{
                    var kit=new Kit(noWallet?-1:p.Id,null,-1);
                    rows[i]=Play(i+1,8,Policy.Both,kit,1,noble?Run.Forgery.Noble:Run.Forgery.None);
                }finally{plan=null;flexible=false;}
            });
            File.WriteAllLines(Path.Combine(dir,p.Id+".csv"),
                new[]{"seed,paid,played,won,coreMatches,corePaid,level,coreGross,allGross,headMatches,deck"}.Concat(
                rows.Select((r,i)=>string.Join(",",i+1,r.Paid,r.Bouts,r.Wins,r.MatchesWithCore,r.Used?1:0,r.CoreLevel,r.Direct,r.All,r.HeadMatches,r.Deck))));
            var totals=Enumerable.Range(1,8).Select(k=>rows.Count(r=>r.Paid>=k));
            Console.WriteLine($"{p.Id}: {string.Join(" ",totals)} | acquired {rows.Count(r=>r.Owned)}, won with core {rows.Count(r=>r.Paid==8&&r.Owned)}, paid by core {rows.Count(r=>r.Paid==8&&r.Used)}");
        }
    }
}

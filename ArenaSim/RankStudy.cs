using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// Record unassisted results and +3 underdog results separately. A table change
// across x4 changes combat as well as payout. Use one boosted seat per battle.
static class RankStudy
{
    public static void Measure(int blocks,string[] args)
    {
        var path=args.First(a=>a.StartsWith("--csv=")).Substring(6);
        int offset=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--offset="))?.Substring(9)??"0");
        // For a rare one-survivor finish, sample seeds whose third bout
        // naturally pays the last survivor. Never change the combat cutoff.
        bool last=args.Contains("--last-survivor");
        int rounds=last?3:24;
        var rows=new string[blocks];
        Parallel.For(0,blocks,new ParallelOptions{MaxDegreeOfParallelism=8},i=>{
            int id=offset+i+1;
            bool aid=last || (id%4)!=0;
            int seed=unchecked(id*7919);
            if(last)
            {
                var search=new Random(unchecked(id*11239));
                do seed=search.Next(); while(Battle.StandardGoal(seed,3)!=1);
            }
            var b=new Battle(seed);
            var rng=new Random(unchecked(id*3793+79));
            var lines=new System.Text.StringBuilder();
            for(int j=0;j<rounds;j++)
            {
                if(j!=0)b.NextDay();
                if(last && j<2){b.Step(300);continue;}
                if(last && b.Goal!=1)throw new Exception("expected last survivor");
                var fighters=b.Fighters.OrderByDescending(f=>f.Power).ToArray();
                var ranks=fighters.Select(b.PowerRank).ToArray();
                int chosen=aid?rng.Next(1,8):-1;
                if(aid)b.Bless(fighters[chosen],Run.UnderdogLuck);
                b.Step(300);
                if(!b.Done || fighters.Count(f=>f.Alive)!=b.OpeningGoal)throw new Exception("cutoff mismatch");
                for(int k=0;k<8;k++)
                    if(!aid || k==chosen)
                        lines.AppendLine($"{id},{j+1},{b.OpeningGoal},{ranks[k]},{(aid?1:0)},{(fighters[k].Alive?1:0)}");
            }
            rows[i]=lines.ToString();
        });
        File.WriteAllText(path,"block,bout,goal,rank,boost,alive\n"+string.Concat(rows));
        Console.WriteLine($"{blocks*rounds} battles, {path}");
    }
}

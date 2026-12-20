using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    // One floating receipt per paid fighter. A single attack can earn multiple
    // allowances, including hits on different opponents from the same swing.
    sealed class Reward
    {
        public Fighter Actor, Opponent;
        public string Action, Second;
        public int Gold, Priority;
        public string Terms;
        public Run.Payment Last;
        public float Age;
        public string Label=>Second==null ? Action : Action+" · "+Second;
    }

    readonly Reward[] rewards=new Reward[8];
    Reward spotlight;
    float beatAge=9, beatStrength, focusMix;
    Vector3 focusPoint;
    ShaderMaterial screenFilter;
    bool ThrowView=>aim>=0 || tossedItem>=0 || shots.Count!=0;
    float BeatScale=>speed==1 ? 1 : speed==2 ? .68f : .42f;
    float ImpactRate
    {
        get
        {
            if(ThrowView)return 1;
            // Payments neither slow the fight nor move the lens.
            float dip=0;
            if(speed==1 && ultTime>0 && run.Bets.Contains(ultimatum))
                dip=Math.Max(dip,.42f*Pulse((1.64f-ultTime)/.79f));
            return (1-dip)*(1-closeDip*CloseEnv);
        }
    }
    const float SlowSeconds=1;
    static float Pulse(float t)=>Mathf.SmoothStep(0,.27f,t)*(1-Mathf.SmoothStep(.27f,1,t));

    void ClearRewards()
    {
        Array.Clear(rewards);
        ResetSpotlight();
    }
    void ResetSpotlight()
    {
        spotlight=null;beatAge=9;focusMix=0;
    }

    void MarkReward(Run.Payment p)
    {
        int priority=p.ActionName switch
        {
            "처치" or "낙사" or "패링" or "반격"=>3,
            "회피" or "패시브" or "스킬" or "정타"=>2,
            _=>1
        };
        int index=p.Who.Kind;
        var r=rewards[index];
        if(r==null || r.Age>.14f)
        {
            r=rewards[index]=new Reward{Actor=p.Who,Action=p.ActionName};
        }
        else if(p.ActionName!=r.Action)
        {
            if(r.Second==null || priority>=r.Priority)r.Second=p.ActionName;
        }
        if(r.Last!=null)
            r.Terms=(r.Terms??(r.Gold+"G"))+" + "+p.Gold+"G";
        r.Last=p;
        r.Gold+=p.Gold;
        if(priority>=r.Priority)
        {
            r.Priority=priority;r.Opponent=p.Opponent;
        }
        if(ThrowView)return;
        // Give a fast cluster one time dip, while keeping a separate visible
        // receipt and coin burst for each backed fighter. Never multiply dips.
        if(beatAge>=SlowSeconds)
        {
            beatAge=0;
            beatStrength=priority==3?1:p.Mask!=0?.65f:.18f;
        }
        else if(beatAge==0 && priority==3)beatStrength=1;
        if(spotlight==null || spotlight.Actor==p.Who || spotlight.Age>=.19f || priority>spotlight.Priority ||
            (priority==spotlight.Priority && r.Gold>=spotlight.Gold))
        {
            if(focusMix<=.001f)focusPoint=RewardPoint(r);
            spotlight=r;
        }
    }

    Vector3 RewardPoint(Reward r)
    {
        var actor=r.Actor;
        var other=r.Opponent;
        if(other==null || actor==other)return Pos(actor.Pos,1);
        // Delayed damage and assists can come from across the arena, or
        // even after elimination. Follow the visible impact in that case.
        if(actors[actor.Kind].Death>=.9f)return Pos(other.Pos,1);
        var offset=other.Pos-actor.Pos;
        float weight=Math.Min(.33f,1.65f/Math.Max(.01f,offset.Length()));
        return Pos(actor.Pos+offset*weight,1);
    }

    void TickRewards(float dt)
    {
        beatAge+=dt;
        for(int i=0;i<rewards.Length;i++)
        {
            var r=rewards[i];
            if(r!=null && (r.Age+=dt*MathF.Sqrt(speed))>=.78f)rewards[i]=null;
        }
        if(ThrowView){ResetSpotlight();return;}
        if(spotlight==null)return;
        float age=spotlight.Age;
        float weight=Mathf.SmoothStep(0,.13f,age)*(1-Mathf.SmoothStep(.19f,.50f,age));
        // Real time for the lens, simulated time for the combatants.
        focusMix=Mathf.Lerp(focusMix,weight,1-Mathf.Exp(-dt*(weight>focusMix?23:17)));
        focusPoint=focusPoint.Lerp(RewardPoint(spotlight),1-MathF.Exp(-dt*18));
        if(age>=.50f && focusMix<.01f){spotlight=null;focusMix=0;}
    }

    void DrawSpotlight()
    {
        if(screenFilter==null)return;
        Vector3 beam=Vector3.Zero;
        if(!title && !pauseMenu && !help && !paused && arena.Visible && spotlight!=null && focusMix>0)
        {
            var center=cam.UnprojectPosition(focusPoint);
            beam=new Vector3(center.X/1600,center.Y/900,focusMix);
        }
        screenFilter.SetShaderParameter("reward",beam);
    }

    void DrawRewardTags()
    {
        if(phase==Phase.Betting || phase==Phase.Result && resultTime>.6f)return;
        // Reserve the announcer's space now. Its overlay is painted after the
        // battle and would otherwise cover a payout above the back row.
        if(ShowingCall)occupied.Add(CallPlate().Grow(4));
        if(messageTime>0)occupied.Add(new(478,83,644,52));
        foreach(var r in rewards)
        {
            if(r==null)continue;
            var a=actors[r.Actor.Kind];
            if(a.Death>=.9f && r.Opponent!=null)a=actors[r.Opponent.Kind];
            float opacity=1-Mathf.SmoothStep(.48f,.78f,r.Age);
            float bump=MathF.Sin(Math.Min(1,r.Age/.24f)*Mathf.Pi);
            var caption=r.Label;
            string amount="+"+r.Gold+"G";
            int size=27+(int)(bump*4);
            float left=Math.Min(149,font.GetStringSize(caption,HorizontalAlignment.Left,-1,20).X);
            float right=Math.Min(170,font.GetStringSize(amount,HorizontalAlignment.Left,-1,size).X);
            float w=left+right+44;
            var anchor=a.Top;
            if(a.Death>=.9f)anchor=Screen(r.Actor.Pos,1.45f);
            float x=Math.Clamp(anchor.X,14+w/2,1586-w/2);
            float y=Math.Clamp(anchor.Y-73-23*r.Age,99,488);
            // Resolve nameplate collisions before ordinary damage numbers.
            var tag=new Rect2(x-w/2,y-21,w,42);
            float side=x>=800?1:-1;
            for(int j=0;j<12;j++)
            {
                int column=j%3;
                float dx=column==0?0:(column==1?side:-side)*(w+20);
                float dy=(j/3) switch{0=>0,1=>-43,2=>43,_=>-86};
                var next=new Rect2(x-w/2+dx,y-21+dy,w,42);
                if(next.Position.Y<77 || next.End.Y>=542 || next.Position.X<10 || next.End.X>1590)continue;
                bool clash=false;
                foreach(var taken in occupied)if(taken.Intersects(next)){clash=true;break;}
                if(clash)continue;
                tag=next;break;
            }
            x=tag.GetCenter().X;y=tag.GetCenter().Y;
            var gold=new Color(Yellow,opacity);
            Slab(tag.Grow(2),new Color(Ink,opacity),7);
            Slab(tag,new Color(Brass,opacity),6);
            Slab(tag.Grow(-2),new Color(.105f,.046f,.017f,opacity*.96f),5);
            Text(caption,tag.Position.X+15,y,20,new Color(White,opacity),-1,left);
            Text(amount,tag.End.X-13,y,size,gold,1,right);
            pen.DrawLine(new(tag.Position.X+13,y+19),new(tag.End.X-13,y+19),gold,2);
            if(Math.Abs(x-anchor.X)<w/2-9)
                pen.DrawColoredPolygon(new[]{new V(anchor.X-5,y+21),new V(anchor.X+5,y+21),new V(anchor.X,y+27)},gold);
            occupied.Add(tag.Grow(5));
        }
    }
}

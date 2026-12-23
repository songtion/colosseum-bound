using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;
using NV=System.Numerics.Vector2;

public partial class Game
{
    sealed class Actor
    {
        public Gladiator Body;
        public MeshInstance3D Foot;
        public ShaderMaterial Glow;
        public V Base, Top;
        public float Hit, Swing, Death, Evade;
        public float Facing, DodgeLength, Charge, Block, Counter, Loft, LoftSpan;
        public NV DodgeDir;
        // Weight of a blow, for the eye only: the body hangs for a moment, slides back and rocks.
        public float Hold, Rest; public NV Shove, Seen;
        public void Strike(float hold,NV push)
        {
            if(Rest<=0){ Hold=hold; Rest=hold+.22f; }
            Shove+=push; if(Shove.Length()>.62f) Shove=NV.Normalize(Shove)*.62f;
        }
        public void Show(bool show) { Body.Visible=Foot.Visible=show; }
        public void Reset(Fighter f)
        {
            Hit=Swing=Death=Evade=Charge=Block=Counter=Loft=0;
            Facing=-Math.Sign(f.Pos.X)*.52f;
            Body.Build(f);
            Body.RefreshPortrait();
            Body.Scale=Vector3.One*(TierSize[f.Tier]*Grown); Hold=Rest=0; Shove=default; Seen=default;
            Show(true);
        }
    }
    readonly Actor[] actors=new Actor[8];
    static readonly Color[] tints={new("ceabcd"),new("e8b767"),new("9ec9c1"),new("b0be72"),new("cb5143"),new("88a6b4"),new("d57539"),new("d49ab0")};
    float ultTime;
    Fighter ultimatum;
    void InitActors()
    {
        var shader=GD.Load<Shader>("res://Art/Foot.gdshader");
        for(int i=0;i<8;i++)
        {
            var a=actors[i]=new Actor();
            a.Glow=new ShaderMaterial{Shader=shader};
            a.Glow.SetShaderParameter("extent",new V(Battle.ArenaBounds.X,Battle.ArenaBounds.Y));
            a.Foot=new MeshInstance3D{Mesh=new PlaneMesh{Size=new(3.6f,2.3f)},MaterialOverride=a.Glow};
            a.Body=new Gladiator {Name="Fighter"+i};
            arena.AddChild(a.Foot);arena.AddChild(a.Body);
        }
    }
    static Vector3 Pos(NV p,float y=0)=>new(p.X,y,p.Y);
    V Screen(NV p,float y=0)=>cam.UnprojectPosition(Pos(p,y));
    Color Mark(Fighter f)
    {
        int i=run.Bets.IndexOf(f);
        return i>=0?ChipColor(i):f==lookTarget?White:Colors.Transparent;
    }
    float poseClock,glowScale=1;
    void RefreshActors(float dt)
    {
        poseClock+=dt;
        arena.SetRoyalFloor(match.FloorScale,match.Royal==6?match.CurrentTick:0);
        if(glowScale!=match.FloorScale)
        {
            glowScale=match.FloorScale;
            foreach(var actor in actors)
                actor.Glow.SetShaderParameter("extent",new V(Battle.ArenaBounds.X,Battle.ArenaBounds.Y)*glowScale);
        }
        foreach(var f in match.Fighters)
        {
            var a=actors[f.Kind];
            if(!f.Alive)
            {
                a.Death=Math.Min(1,a.Death+dt/.96f);
                // The dead stay where they fell until the match is over.
                // Only those thrown off the edge are gone.
                if(a.Death>=1 && f.Fallen || !f.Fallen && match.Royal==6 &&
                    (f.Pos/Battle.ArenaBounds).LengthSquared()>glowScale*glowScale){a.Show(false);continue;}
            }
            float beat=dt; bool held=a.Hold>0 && f.Alive && !f.Fallen; a.Rest-=dt;
            if(held){ a.Hold-=dt; beat=dt*.06f; }
            a.Swing-=beat;a.Hit-=beat;a.Evade-=dt;a.Block-=dt;
            if(a.Counter>0 && (a.Counter-=dt)<=0 && f.Alive)a.Body.React("riposte");
            var delta=f.Target==null?NV.Zero:f.Target.Pos-f.Pos;
            if(match.FightsBeast(f))delta=match.OpposingBeastPos(f)-f.Pos;
            float move=phase==Phase.Fight ? Math.Min(1,f.Velocity.Length()/f.MoveSpeed):0;
            if(a.Evade>0 && a.DodgeLength>.4f)delta=a.DodgeDir;
            if(delta.LengthSquared()>.001f && f.Alive)
                a.Facing=Mathf.LerpAngle(a.Facing,Mathf.Atan2(delta.X,delta.Y),dt==0?1:1-MathF.Exp(-(a.Evade>0?45:22)*dt));
            float evade=Math.Max(0,a.Evade)/Math.Max(.01f,a.DodgeLength);
            float charge=f.Windup>0 ? Mathf.Clamp(f.Windup/Math.Max(a.Charge,.1f),0,1):0;
            a.Shove*=held?1:MathF.Exp(-8.5f*dt);
            var home=match.DisplayPos(f);
            // A held body waits where it was struck, then catches up with the fight.
            if(a.Seen==default || dt==0 || NV.DistanceSquared(a.Seen,home)>1.4f)a.Seen=home;
            else a.Seen=NV.Lerp(a.Seen,home,held?0:1-MathF.Exp(-26*dt));
            NV at=(f.Fallen?home:a.Seen)+(held?NV.Zero:a.Shove)+a.DodgeDir*(.58f*Mathf.Sin(Mathf.Pi*evade));
            if(!f.Fallen || match.Royal!=6)
                at/=Math.Max(1,(at/(Battle.ArenaBounds*match.FloorScale)).Length());
            float hop=0;
            if(f.Alive && phase==Phase.Betting)Entering(f,ref at,ref hop,ref move,ref a.Facing);
            // Launched into the air by an uppercut.
            float loft=0;
            if(a.Loft>0)
            {
                a.Loft-=dt;
                loft=f.Alive?MathF.Sin(MathF.PI*Math.Clamp(1-a.Loft/a.LoftSpan,0,1)):0;
                hop+=1.7f*loft;
            }
            float fall=f.Fallen?a.Death:0;
            if(f.Fallen)
            {
                at+=NV.Normalize(f.Pos/Battle.ArenaBounds/Battle.ArenaBounds)*(1.54f*fall);
                a.Foot.Visible=false;
            }
            var world=Pos(at,.026f+hop+fall*(1.6f-7*fall));
            a.Foot.Position=world;
            var payout=rewards[f.Kind];
            Color tint=f.Alive?Mark(f):Colors.Transparent;
            if(f.Alive && payout!=null)tint=tint.Lerp(Yellow,1-Mathf.SmoothStep(.15f,.57f,payout.Age));
            a.Glow.SetShaderParameter("ring",tint);
            a.Body.Position=world;
            a.Body.Pose(poseClock,beat,a.Facing,move,charge,Math.Max(0,a.Swing)/.30f,
                Math.Max(0,a.Hit)/.17f,evade,a.Death,f==lookTarget,f.UltCasting || f.UltTimer>0);
            float rock=f.Alive?a.Shove.Length():0;
            if(rock>.02f)a.Body.Rotate(new Vector3(a.Shove.Y,0,-a.Shove.X).Normalized(),Math.Min(.30f,rock*.62f));
            if(f.Fallen)a.Body.RotateObjectLocal(Vector3.Right,fall*2.2f);
            if(loft>0)a.Body.RotateObjectLocal(Vector3.Right,-1.25f*loft);
            a.Base=cam.UnprojectPosition(world);
            float height=(f.Kind is 2 or 6 or 7?2.14f:1.99f)*a.Body.Scale.Y;
            a.Top=cam.UnprojectPosition(world+Vector3.Up*height);
        }
        UpdateBeast(dt);
    }
    Fighter UnderPointer()
    {
        if(mouse.Y<66 || mouse.Y>=Shelf || OverAudience || viewerPanel)return null;
        if(phase==Phase.Betting)
            foreach(var f in match.Fighters)
            {
                var actor=actors[f.Kind];
                if(Arrived(f) && new Rect2(actor.Base.X-98,OddsY(f)-(streamerMode?67:42),196,streamerMode?62:37).HasPoint(mouse))return f;
            }
        Fighter best=null;float d=float.PositiveInfinity;
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            var a=actors[f.Kind];
            float dx=mouse.X-a.Base.X,dy=mouse.Y-(a.Base.Y+a.Top.Y-32)*.5f;
            if(Math.Abs(dx)>Math.Max(65,(a.Base.Y-a.Top.Y)*.66f) || mouse.Y<a.Top.Y-51 || mouse.Y>a.Base.Y+12)continue;
            float dist=dx*dx+dy*dy;
            if(dist<d){best=f;d=dist;}
        }
        return best;
    }

    sealed class Fx
    {
        public NV Floor;
        public float Offset;
        public float Life, Max;
        public Color Color;
        public string Text;
        public int Size;
        public float Drift;
    }
    readonly List<Fx> effects=new();
    readonly List<Rect2> occupied=new();
    // Keep bursts from hiding heads, HP and each other when several powers
    // resolve on the same tick. Newest payments and big events draw first.
    void DrawNumbers()
    {
        for(int priority=1;priority>=0;priority--)
        for(int i=effects.Count-1;i>=0;i--)
        {
            var e=effects[i];
            if((e.Size>=24?1:0)!=priority)continue;
            float t=1-e.Life/e.Max;
            V p=Screen(e.Floor,.86f)+new V(e.Drift*t,-(e.Size<24?49:77)*t-e.Offset);
            if(p.X<5 || p.X>1595 || p.Y<76 || p.Y>Shelf-15)continue;
            int size=(int)(e.Size*(1+.13f*MathF.Sin(t*5)));
            var extent=new V(UiForge.Face(size).GetStringSize(e.Text,HorizontalAlignment.Left,-1,size).X+7,size+6);
            var spot=new Rect2(p-extent*.5f,extent);
            spot.Position=new V(Math.Clamp(spot.Position.X,6,1594-extent.X),spot.Position.Y);
            for(int k=0;k<9;k++)
            {
                var offset=k switch
                {
                    0=>V.Zero,1=>new V(0,-extent.Y),2=>new V(0,extent.Y),
                    3=>new V(-56,-17),4=>new V(56,-17),5=>new V(0,-2*extent.Y),
                    6=>new V(-82,3),7=>new V(82,3),_=>new V(0,2*extent.Y)
                };
                Rect2 candidate=new(spot.Position+offset,extent);
                if(candidate.Position.Y<72 || candidate.End.Y>=Shelf-14 ||
                   candidate.Position.X<1 || candidate.End.X>1599) continue;
                bool free=true;
                foreach(var taken in occupied)if(taken.Intersects(candidate)){free=false;break;}
                if(!free && (k!=8 || priority==0))continue;
                var q=candidate.GetCenter();
                Text(e.Text,q.X,q.Y,size,new Color(e.Color,Math.Min(1,3*(1-t))));
                occupied.Add(candidate); break;
            }
        }
    }
    void Pop(Fighter f,string text, Color color,int size,float duration,float offset=0)
    {
        effects.Add(new Fx {Floor=f.Pos,Offset=offset,Text=text,Color=color,Size=size,Max=duration,Life=duration,Drift=random.Next(-40,41)});
    }
    void BattleFx(Fighter f,Fighter g,string key,int amount)
    {
        LogCombat(f,g,key,amount);
        var a=actors[f.Kind];
        CombatEvent(f,g,key=="유품 타격"?"정타":key,amount);
        ShowEvent(f,g,key,amount);
        ExpansionFx(f,g,key,amount);
        bool watched=run.Bets.Contains(f) || f==lookTarget;
        bool nearby=watched || run.Bets.Contains(g) || g==lookTarget;
        if(key is "스킬" or "공격" or "역전기")
        {
            a.Charge=f.Windup;
            if(key=="역전기" || (key=="스킬" && amount!=1))
            {
                if(key=="스킬" && amount==2)a.Body.React(f.ArtMotion,f.Side,f.ArtFlowSpan,true);
                else if(f.Kind==5 && a.Block>0)a.Counter=.115f;
                else if(a.Evade<=0)
                    a.Body.React(f.Kind switch {0 or 2=>"thrust",1=>key=="역전기"?"guard":"heavy",
                        3 or 7=>"cast",4 or 6=>"spin",_=>"riposte"});
            }
            else if(key=="공격" && a.Evade<=0 && a.Block<=0)
            {
                if(f.Kind==7)a.Body.React("cast");
                if(f.Kind==2)a.Body.React("thrust");
            }
        }
        switch(key)
        {
            case "역전기":
                Note(f,"패시브 · "+f.Ultimate,PassiveTint,1.4f);
                if(ultTime<.5f || run.Bets.Contains(f) || !run.Bets.Contains(ultimatum))
                {
                    ultTime=1.64f;ultimatum=f;sound.Play("metal",.81f);
                }
                else Pop(f,f.Ultimate,Red,23,.87f,42);
                break;
            case "상태이상":
                if(watched && !run.Bets.Contains(g))Pop(g,Fighter.Elements[amount],AilmentFxColors[amount],19,.57f,32);
                Note(f,g.Name+" · "+Fighter.Elements[amount]+" 유발",AilmentFxColors[amount]);
                sound.Play(AilmentCues[amount]);
                if(amount==4)actors[g.Kind].Body.React("stagger");
                break;
            case "지속 피해":
                if(nearby || amount>12)Pop(g,"−"+amount,AilmentFxColors[f.DamageElement],16,.52f,-26);
                break;
            case "패시브":
                if(f.PassiveTime<=0)Pop(f,f.PassiveName,PassiveTint,21,.8f,32);
                Note(f,"패시브 · "+f.PassiveName,PassiveTint,1.4f);
                sound.Play("awakening",1+amount*.025f);
                break;
            case "스킬":
                if(amount==1)break;
                if(amount==2)
                {
                    sound.Play(ArtCues[f.ArtId],.95f+random.NextSingle()*.14f);
                    if(nearby)Pop(f,f.ArtName,ArtTint,watched?21:17,.65f,-31);
                    Note(f,"무기 · "+f.ArtName,ArtTint);
                    break;
                }
                Note(f,f.Skill,tints[f.Kind]);
                sound.Play("skill",1+f.Kind*.04f);
                if(nearby)Pop(f,f.Skill,tints[f.Kind],watched?21:17,.61f,-26);break;
            case "유품 타격":
            case "정타":
                if(key=="정타")a.Swing=.30f;
                var victim=actors[g.Kind];
                victim.Hit=.17f;
                if(f!=g)
                {
                    float weight=Math.Clamp(amount/(g.MaxHp*.14f),.25f,1.25f);var away=g.Pos-f.Pos;
                    away=away.LengthSquared()>.0001f?NV.Normalize(away):NV.UnitX;
                    bool steady=victim.Block>0 || g.Shield;
                    victim.Strike(.045f+.055f*weight,away*((steady?.10f:.24f)+(steady?.08f:.26f)*weight));
                    if((f.Pos-g.Pos).LengthSquared()<9)a.Strike(.03f+.045f*weight,NV.Zero);
                }
                if(g.Alive && victim.Block<=0 && g.Windup<=0 && victim.Evade<=0 && g.ArtFlow<=0)
                {
                    if(g.Stun>.12f || amount>=g.MaxHp*.13f)victim.Body.React("stagger");
                    else if(g.Shield || g.Kind==5)victim.Body.React("guard");
                }
                sound.Play("hit",.85f+random.NextSingle()*.36f);
                if(nearby || amount>=20)
                {
                    int edge=key=="정타" && f!=g && match.MatchupsOn ? f.Edge(g) : 0;
                    Pop(g,"-"+amount+(edge>0?"▲":edge<0?"▽":""),edge>0?RankGood:edge<0?Soft:White,18,.46f);
                }
                break;
            case "띄움":
                var lofted=actors[g.Kind];
                lofted.Loft=lofted.LoftSpan=amount/1000f;
                lofted.Body.React("stagger");
                break;
            case "낙사":
                sound.Play("metal",.62f);
                Pop(g,g.Name+" 낙사",Yellow,26,1.04f,-11);
                Note(f,g.Name+" 밀어내기 · 낙사",Yellow,1.5f);
                break;
            case "처치": sound.Play("kill");if(!g.Fallen)Pop(g,"탈락",Red,22,.74f,20);break;
            case "패링":case "회피":
                actors[g.Kind].Swing=.30f;
                sound.Play(key=="패링"?"parry":"dodge");
                if(key=="회피")
                {
                    bool roll=f.Kind is 0 or 2 or 3 or 4 || f.Dodges%2==1;
                    a.DodgeDir=f.Push.LengthSquared()>.1f?NV.Normalize(f.Push):NV.UnitX;
                    a.DodgeLength=a.Evade=roll?.50f:.36f;
                    a.Body.React(roll?"roll":"backstep",f.Side);
                }
                else
                {
                    a.Block=.28f;
                    a.Body.React("parry",f.Side);
                    actors[g.Kind].Body.React("stagger");
                }
                if(nearby && !(run.Bets.Contains(f) && run.Cards.Any(c=>Run.Traits[c].When(f,key))))
                    Pop(f,key,Cyan,19,.55f);
                break;
            case "회복":case "화염검":case "방패":
                Pop(f,key=="회복"?"+"+amount+" HP":key,Green,24,.94f); sound.Play("drop");break;
            case "후원품":
                string label=ItemReceipt(amount);
                if(Battle.IsRelic(amount))
                {
                    string receipt=!match.IsRemoteThrow && !run.Bets.Contains(f)?" 가로챔":" 획득";
                    Note(f,label+receipt,Brass,1.5f);
                    Call(f.Name+"  ·  "+label+receipt,Brass,1.75f,2);
                }
                Pop(f,label,Green,22,.94f); sound.Play("drop");break;
            case "함정":
                Pop(f,amount switch{10=>"덫에 걸림",11=>"부식",12=>"미끄러짐",13=>"기절",14=>"저주",15=>"그물에 걸림",16=>"눈멂",_=>Run.Items[amount]},Red,23,.94f);
                sound.Play("metal",.7f);break;
        }
    }
    void TickFx(float dt)
    {
        float pace=phase==Phase.Fight ? MathF.Sqrt(speed):1;
        for(int i=effects.Count-1;i>=0;i--)
            if((effects[i].Life-=dt*pace)<=0)effects.RemoveAt(i);
    }
    float OddsY(Fighter f)
    {
        var a=actors[f.Kind];
        // The closest side plates sit directly below two other plates.
        // Raise the rear pair before adding the broadcast header.
        if(streamerMode && a.Base.Y<345 && Math.Abs(a.Base.X-800)>300)
            return Math.Min(a.Top.Y,190);
        return a.Top.Y;
    }
    void DrawField()
    {
        occupied.Clear();
        DrawHazard();
        DrawBeast();
        if(phase==Phase.Fight && ultTime>0)occupied.Add(new(542,74,516,58));
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            var a=actors[f.Kind];
            var color=Mark(f);
            float x=a.Base.X,y=a.Top.Y;
            int count=run.Bets.Count(g=>g==f);
            if(phase==Phase.Betting && !Arrived(f))continue;
            if(phase==Phase.Betting)
            {
                // Odds and where the fighter stands by combat power, side by side.
                float w=196;
                y=OddsY(f);
                int rank=match.PowerRank(f);
                bool blocked=run.BetBlock(f)!=null;
                bool marked=run.RestrictedPick && !blocked;
                bool doubled=!blocked && run.MadBonus(f);
                Box(new(x-w*.5f,y-42,w,37),new Color("17110d"),doubled?Yellow:marked?Green:color.A>0?color:Bronze,false);
                Text(blocked?"불가":marked?"가능":"배당",x-74,y-24,15,blocked?Red:marked?Green:Soft);
                Text(Run.FormatOdds(run.OddsQuarters(f)),x-28,y-24,21,blocked?Soft:Yellow,0,56);
                pen.DrawLine(new V(x+6,y-36),new V(x+6,y-12),new Color(Bronze,.6f),1);
                if(doubled)
                {
                    Text(rank+"위",x+25,y-24,17,White);
                    Text("수당 ×2",x+66,y-24,15,Yellow,0,51);
                }
                else
                {
                    Text("전투력",x+34,y-24,14,Soft);
                    Text(rank+"위",x+77,y-24,20,rank<=2?Red:White);
                }
                // Tiers are not named on screen; only the odds and the body show them.
                bool badge=f.Returning || f.Legend;
                string title=((f.Legend?"★ 전설 ":"")+(f.Returning?Roman(f.Survived+1):"")).Trim();
                if(streamerMode)
                {
                    Slab(new Rect2(x-95,y-67,190,25),Ink);
                    Text($"{f.Kind+1}",x-79,y-55,17,Yellow);
                    Text(f.Name,x-62,y-55,16,White,-1,65);
                    if(badge)Text(title,x+24,y-55,14,Yellow,0,40);
                    int audience=viewerBets.Count(b=>b.Pick==f);
                    AudienceEye(new V(x+52,y-55),8,AudienceMint);
                    Text(audience.ToString(),x+89,y-55,15,AudienceMint,1,26);
                }
                else if(badge)Text(title,x,y-58,22,f.Legend?LegendGold:Yellow);
                if(f.Kind==run.Tip)Text("첫 탈락 예고",x,y-(badge || streamerMode?78:56),15,Red);
                else if(run.Marked && f==run.Favorite)Text("살생부",x,y-(badge || streamerMode?78:56),15,Red);
                y=a.Top.Y;
            }
            if(phase!=Phase.Betting || f.Returning)
            {
                float w=count>0?100:80;
                V p=new(x-w/2,y-(phase==Phase.Betting?4:15));
                pen.DrawRect(new Rect2(p,new V(w,11)),Ink);
                pen.DrawRect(new Rect2(p+new V(2,2),new V((w-4)*f.Hp/f.MaxHp,7)),color.A>0?color:Red);
                if(phase==Phase.Fight)
                {
                    occupied.Add(new(x-w*.5f-8,y-(count>0?51:20),w+16,68));
                    StatusMarks(f,p,w,count>0);
                    BuildTargets(f,p,w);
                }
            }
            if(streamerMode && phase==Phase.Fight)
            {
                var badgeAt=new V(x-(count>0?84:54),y-10);
                pen.DrawCircle(badgeAt,12,Ink);
                Text((f.Kind+1).ToString(),badgeAt.X,badgeAt.Y,15,White);
            }
            if(count>0)
            {
                float cy=a.Base.Y-4;
                if(phase==Phase.Fight){ float ty=a.Top.Y-10; Chip(new V(x-63,ty),color,11); Text(f.Name+(count>1?" ×"+count:""),x,ty-20,16,color);continue;}
                // The rear middle fighters stand just above the front odds plates.
                if(phase==Phase.Betting && a.Base.Y<315 && Math.Abs(x-800)<250)
                {
                    x+=x<800?88:-88;
                    cy-=28;
                }
                Chip(new V(x,cy),color,17);
                if(phase==Phase.Betting)
                {
                    // The wager piles up under the pick, one coin per step.
                    int pile=Math.Min(9,run.TotalStake/Run.OpeningStake);
                    for(int j=0;j<pile;j++)Coin(new V(x+34,cy+3-5*j),9);
                    Text(run.TotalStake+"G",x+34,cy+22,17,Yellow);
                }
                if(phase!=Phase.Betting) Text((f.Legend?"★":"")+(f.Survived>0?f.Name+" "+Roman(f.Survived+1):f.Name),x+43,cy,17,f.Legend && color==White?LegendGold:color);
            }
        }
        DrawRewardTags();
        DrawBubbles();
        DrawFall();DrawUltimateBurst();
        DrawCloseBars();
        DrawNumbers();
        DrawGaze();
        DrawTrajectory();
    }
    // II for a fighter on their second match, III for the third, and so on.
    static string Roman(int n)
    {
        string[] ones={"","I","II","III","IV","V","VI","VII","VIII","IX"};
        return (n>=10?new string('X',n/10):"")+ones[n%10];
    }
    static readonly Color LegendGold=new("ffb43a");
    // Favourites stand a little taller, the hopeless a little smaller.
    // Everyone is drawn a size larger than the rules measure them.
    const float Grown=1.30f;
    static readonly float[] TierSize={1.16f,1.1f,1.05f,1,.96f,.92f,.86f};
}

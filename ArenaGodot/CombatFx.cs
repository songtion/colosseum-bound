using Godot;
using System;
using System.Collections.Generic;
using W = Godot.Vector3;
using static System.MathF;

public partial class Game
{
    // One transparent surface for all eight actors. These visuals never roll battle RNG.
    readonly List<CastFx> combatFx = new();
    ArrayMesh trails;
    ShaderMaterial trailMaterial;
    ArrayMesh bloodFloor;
    readonly List<W> bloodPoints = new();
    readonly List<Color> bloodColors = new();
    bool bloodChanged;
    int spatterIndex;

    sealed class CastFx
    {
        public Fighter Source, Target;
        public W Start, End, Axis;
        public string Key;
        public float Age, Delay, Duration;
        public int Count;
        public int ContactArt = -1, DamageElement;
        public W ChainFrom;
        public bool Fire, Stained;
        public float Seed;
        public bool Landed;
    }

    void ResetCombatFx()
    {
        combatFx.Clear();
        bloodFloor?.ClearSurfaces();
        bloodPoints.Clear();
        bloodColors.Clear();
        bloodChanged=false;
        spatterIndex=0;
        lensBlood.Clear();
        Array.Clear(lastArc);
        ResetModels();
        trails?.ClearSurfaces();
        if (trails != null) return;
        trails = new ArrayMesh();
        spellBuffer=new FxBuffer(trails,false);
        trailMaterial=new ShaderMaterial{Shader=GD.Load<Shader>("res://HeroArt/Spell.gdshader"),RenderPriority=2,NextPass=new ShaderMaterial{Shader=GD.Load<Shader>("res://HeroArt/SpellLight.gdshader"),RenderPriority=2}};
        var bloodMaterial = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            RenderPriority = -1
        };
        arena.AddChild(new MeshInstance3D
        {
            Name = "WeaponTrails", Mesh = trails,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        bloodFloor = new ArrayMesh();
        arena.AddChild(new MeshInstance3D
        {
            Name="BloodOnStone", Mesh=bloodFloor, MaterialOverride=bloodMaterial,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    void CombatEvent(Fighter f,Fighter g,string key,int amount)
    {
        if (f == null || g == null || key == "스킬" && amount == 1) return;
        float time = key switch
        {
            "공격" => .16f,
            "스킬" when amount==2 => f.ArtShow,
            "스킬" => f.Kind switch { 3 => 1.27f, 4 => .52f, 7 => .52f, _ => .38f },
            "역전기" => f.Kind switch { 1 or 6 => 3, 4 => .82f, 7 => .86f, _ => .65f },
            "상태이상" => .54f, "지속 피해" => f.DamageElement==1 ? .62f : .28f, "패시브" => .61f,
            "정타" => .62f, "패링" => .4f, "회피" => .31f,
            "낙사" => 1.12f, "처치" => g.Fallen ? 0 : 1.6f, "돌발" => .62f,
            "회복" or "화염검" or "방패" or "후원품" or "함정" => .6f, _ => 0
        };
        if(time <= 0) return;
        float delay = key is "공격" or "스킬" or "역전기" ? Math.Max(0, f.Windup) : 0;
        W a = Pos(f.Pos), b = Pos(g.Pos);
        // Follow the actual hit list, including defences and redirected projectiles.
        int contact=key=="정타" && f.ArtResolving ? f.ArtId : -1;
        if(key=="스킬" && amount==2) lastArc[f.Kind]=null;
        combatFx.Add(new CastFx
        {
            Source=f, Target=g, Start=a, End=b, Axis=b==a ? W.Right : (b-a).Normalized(),
            Key=key, Delay=delay, Duration=time, Fire=f.Fire, Count=amount,
            ContactArt=contact, DamageElement=f.DamageElement, ChainFrom=lastArc[f.Kind]??a,
            Seed=key is "정타" or "지속 피해" or "처치" or "돌발" ? ++spatterIndex*2.39996f : 0
        });
        if(contact<0 && key=="정타" && f!=g)Jolt(Math.Clamp(.008f+amount*.0016f,.01f,.05f));
        if(contact>=0)Jolt(Math.Clamp(.02f+amount*.003f,.02f,.1f));
        if(contact==8 || (contact is 29 or 34 && lastArc[f.Kind]==null))lastArc[f.Kind]=b;
        // No blood on the lens: it spreads only over the arena floor.
    }

    void TickCombatFx(float dt)
    {
        if(trails == null) ResetCombatFx();
        if(dt <= 0) return;
        TickLensBlood(dt);
        spellBuffer.Count=0;
        BeginModels(dt);
        trailMaterial.SetShaderParameter("clock",fxClock); ((ShaderMaterial)trailMaterial.NextPass).SetShaderParameter("clock",fxClock);
        if(phase==Phase.Fight){ DrawActiveConditions(); DrawArtZones(); DrawArtFlows(); }
        if(arena.Visible)DrawEnchants(dt);
        if(arena.Visible){if(phase==Phase.Fight)DrawItemConditions();TickItemFx(dt);}
        for(int i=combatFx.Count-1;i>=0;i--)
        {
            var e=combatFx[i];
            // Keep projectiles aimed through the windup, then leave scorch and slash
            // marks at impact. A sidestep should not drag a crater across the floor.
            if(e.Age < e.Delay)
            {
                e.End=Pos(e.Target.Pos);
                if(e.End!=e.Start) e.Axis=(e.End-e.Start).Normalized();
                bool interrupted=e.Key=="스킬" && e.Count==2 && !e.Source.ArtCasting
                    && e.Age+dt<e.Delay-.025f;
                if(!e.Source.Alive || interrupted){ combatFx.RemoveAt(i); continue; }
            }
            e.Age+=dt;
            if(e.Age>=e.Delay+e.Duration){ combatFx.RemoveAt(i); continue; }
            RenderCombatFx(e);
        }
        spellBuffer.Upload(trailMaterial);
        EndModels();
        if(bloodChanged)
        {
            // One persistent floor mesh, uploaded only when blood lands.
            bloodChanged=false;
            bloodFloor.ClearSurfaces();
            using var arrays=new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=bloodPoints.ToArray();
            arrays[(int)Mesh.ArrayType.Color]=bloodColors.ToArray();
            bloodFloor.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        }
    }

    static readonly Color AshFlash=new("fff6da"), SteelFlash=new("bcd9ec"),
        HotFlash=new("ff852e"), BloodFlash=new("e93c1c"), DustFlash=new("81432c"),
        RuneFlash=new("8bf2dd"), GloomFlash=new("372337"), SmokeFlash=new("242127"),
        GoldFlash=new("ffce69"), MoonFlash=new("e09ccd"),
        WetBlood=new("b20d12"), DarkBlood=new("690609"), Clot=new("42060b"),
        StoneDark=new("392820"), StoneLight=new("ae835d"), StoneMid=new("654735");
    static readonly W Sky=W.Up, Towards=new W(0,.4f,1).Normalized();
    static Color AlphaFx(Color c,float opacity) => new(c,Math.Clamp(opacity,0,1));
    static float ClampFx(float v) => Math.Clamp(v,0,1);
    static W RadialFx(float angle) => new(Cos(angle),0,Sin(angle));

    void FxVertex(W p,Color c)
    {
        spellBuffer.Add(p,c,default,default);
    }

    void FxPanel(W a,W b,W c,W d,Color from,Color to)
    {
        if(SpriteFx(a,b,c,d,from,to)) return;
        FxVertex(a,from); FxVertex(b,from); FxVertex(c,to);
        FxVertex(a,from); FxVertex(c,to); FxVertex(d,to);
    }

    // A tapered ribbon in world space. Preserve readable width even on a thrust
    // travelling away from the camera.
    void FxLine(W a,W b,float width,Color c,float alpha=1)
    {
        W across=(b-a).Cross(Towards).Normalized()*(width*1.75f);
        Color core=AlphaFx(c,alpha*c.A);
        FxShape(a-across,b-across,b+across,a+across,new(0,-1),new(1,-1),new(1,1),new(0,1),core,core,core,core,1,FracFx(width*91+a.X*.7f));
    }

    void FxStar(W origin,float r,Color c,float a)
    {
        FxSprite(origin,r*3.1f,r*3.1f,AlphaFx(c,a),6,0);
    }

    void FxRing(W center,float radius,float width,Color c,float a,int steps=24)
    {
        W last=W.Right;
        for(int i=1;i<=steps;i++)
        {
            W n=RadialFx(Tau*i/steps);
            // The front bulges a little past the radius; the wake trails inwards.
            float outer=radius+width*.18f,inner=Max(0,radius-width*1.35f); Color q=AlphaFx(c,a);
            FxShape(center+last*outer,center+n*outer,center+n*inner,center+last*inner,new(i-1,0),new(i,0),new(i,1),new(i-1,1),q,q,q,q,4,.3f);
            last=n;
        }
    }

    void FxBurst(W origin,float t,int n,float reach,Color c,float width=.031f)
    {
        if(t<0 || t>=1)return;
        for(int i=0;i<n;i++)
        {
            float speed=.5f+.5f*Sin(i*4.672f+.4f);
            W v=RadialFx(i*2.4f+origin.X)*(.71f+speed*.66f)+Sky*(.15f+1.1f*Abs(Sin(i*3.45f)));
            W tip=origin+reach*t*(v-Sky*t*.94f);
            if(tip.Y<.025f)continue;
            W tail=tip-reach*(v-Sky*(1.88f*t))*(.19f-.13f*t);
            FxLine(tail,tip,width*(1-.69f*t),i%4==1?AshFlash:c,1-t*t);
        }
    }

    // The sweep consists of a fading inner band and a narrow cutting edge.
    void FxBlade(W center,W dir,float reach,float u,float span,float tilt,Color color,float width)
    {
        if(u<=0 || u>=1)return;
        W lateral=dir.Cross(Sky).Normalized();
        W tangent=lateral*Cos(tilt)+Sky*Sin(tilt);
        float begin=-span*.5f,alpha=ClampFx(2-2*u);
        W prev=W.Zero;
        for(int i=0;i<=22;i++)
        {
            float part=i/22f;
            float phase=begin+span*ClampFx(u*1.67f-.64f+.65f*part);
            W n=dir*Cos(phase)+tangent*Sin(phase);
            if(i>0 && prev!=n)
            {
                W x=center+prev*reach, y=center+n*reach;
                float w=width*(.16f+.84f*part);
                float was=(i-1)/22f,w0=width*(.16f+.84f*was); Color p0=AlphaFx(color,was*alpha),p1=AlphaFx(color,part*alpha);
                FxShape(x,y,y-n*w*1.5f,x-prev*w0*1.5f,new(was*3,0),new(part*3,0),new(part*3,1),new(was*3,1),p0,p1,p1,p0,5,tilt*.31f);
            }
            prev=n;
        }
    }

    void RenderCombatFx(CastFx e)
    {
        int k=e.Source.Kind;
        float t=e.Age-e.Delay, u=ClampFx(t/e.Duration), fade=1-u;
        float prep=e.Delay>0 ? ClampFx(e.Age/e.Delay) : 1;
        W a=e.Start, b=e.End, d=e.Axis, side=d.Cross(Sky);
        W src=a+Sky, dst=b+Sky, live=Pos(e.Source.Pos);
        float reach=Math.Clamp(a.DistanceTo(b),1.36f,3.28f);
        Color hot=e.Fire?HotFlash:SteelFlash;
        switch(e.Key)
        {
            case "정타":
                W hit=dst-d*.28f+Towards*.25f;
                if(e.ContactArt is 8 or 15) SpellContactFx(e,dst,t);
                else if(e.ContactArt>=16) NewContactFx(e,dst,d,t);
                BloodSpurt(e,dst,d,t);
                // One hard flash, a thin shock, then sparks thrown along the blow.
                float blow=Math.Clamp(.11f+e.Count*.004f,.13f,.3f);
                FxBurst(hit,t/.28f,9+(int)(blow*22),.7f+blow*2.2f,HotFlash);
                if(t<.13f) FxStar(hit,blow*(1.15f-t*4),AshFlash,1-t*7.5f);
                if(t<.17f){ float v=t/.17f; FxHalo(hit,.12f+blow*3.6f*Sqrt(v),.1f+.14f*v,HotFlash,(1-v)*.8f); }
                break;
            case "상태이상": ConditionBurstFx(e,dst,u); break;
            case "지속 피해": DamageTickFx(e,dst,d,t,u); break;
            case "패시브": PassiveFx(e,live,u); break;
            case "낙사": RingOutFx(b,t); break;
            case "돌발":
                BloodSpurt(e,live+Sky,e.Axis,t);
                break;
            case "처치":
                BloodFountain(e,dst,d,t);
                FxBurst(dst,u,18,1.31f,DustFlash,.065f);
                FxRing(b+Sky*.04f,.2f+u*1.17f,.28f,SmokeFlash,fade*.74f);
                break;
            case "패링":
                W block=src+d*.54f;
                FxBurst(block,u,17,1.48f,GoldFlash);
                FxStar(block,.34f*fade,GoldFlash,fade);
                FxBlade(src,d,.72f,u,2.3f,1.5f,SteelFlash,.2f);
                break;
            case "회피":
                for(int i=-1;i<=1;i++)
                {
                    W here=src+Sky*i*.24f;
                    FxLine(here-side*.51f,live+Sky*(1+i*.21f)+side*.38f,.04f,SteelFlash,.68f*fade);
                }
                break;
            case "회복": case "방패": case "화염검": case "후원품": case "함정":
                Color gift=e.Key is "회복" or "후원품"?RuneFlash:e.Key=="방패"?SteelFlash:HotFlash;
                if(e.Key is "후원품" or "함정")gift=e.Count switch{3=>AcidFx,4=>new Color("a6e8ff"),5=>new Color("fff06a"),6=>HasteFx,7=>RageFx,8=>SmokeFx,9=>GoldFlash,
                    10 or 15 or 20=>RopeFx,11=>AcidFx,12=>OilSheen,13=>AshFlash,14=>HexFx,16=>SandFx,17=>BloodFlash,18=>CrownFx,19=>TargetFx,21=>GoldFlash,25=>WindFx,26=>PetalFx,_=>gift};
                FxRing(live+Sky*(.05f+u*1.49f),.64f,.11f,gift,fade);
                for(int i=0;i<7;i++)
                {
                    W p=live+RadialFx(i*2.4f)*.55f+Sky*(u*(1.24f+i*.15f));
                    FxLine(p,p+Sky*.29f,.036f,gift,fade);
                }
                break;
            case "공격":
                float swing=ClampFx((t+.088f)/(.16f+Min(e.Delay,.088f)));
                if(k==7)
                {
                    if(t>0)break;
                    W projectile=(src+Sky*.37f).Lerp(dst,prep)+Sky*(.31f*Sin(PI*prep));
                    FxLine(projectile-d*1.02f,projectile,.09f,BloodFlash);
                    FxStar(projectile,.107f,HotFlash,1);
                }
                // The other classes leave their arcs with the weapon itself: WeaponTrail.
                else if(k==2 && swing>0)FxLine(src+d*.45f,src+d*(1+reach*swing),.075f,hot,Sin(PI*swing));
                break;
            case "스킬": case "역전기":
                bool ult=e.Key=="역전기";
                if(!ult && e.Count==2)
                {
                    ExtraArtFx(e,t,u,live,d,src,dst,prep);
                    ArtModelFx(e,t,u,prep,live,d);
                    break;
                }
                if(t<0)
                {
                    FxRing(live+Sky*.06f,1.05f-.43f*prep,.17f,ult?GoldFlash:tints[k],prep);
                    FxStar(live+Sky*1.27f+d*.56f,.07f+.12f*prep,ult?GoldFlash:tints[k],prep);
                }
                if(ult) UltimateFx(e,t,u,live,d,src,dst,prep);
                else SkillFx(e,t,u,live,d,src,dst,prep);
                break;
        }
    }

    void BloodSpurt(CastFx e,W torso,W axis,float t)
    {
        // An adult arena: every clean hit opens a heavy, arterial spray.
        float force=ClampFx(e.Count/30f), power=1.1f+force*1.1f;
        W side=axis.Cross(Sky);
        W origin=torso+Sky*(.18f*Sin(e.Seed))+Towards*.18f;
        // A quick, dark cut followed by slower clumps and fine arterial spray.
        int count=34+(int)(force*30);
        // The first instants: a thick jet straight out of the wound.
        if(t<.3f)
        {
            float jet=1-t/.3f;
            for(int s=0;s<5;s++)
            {
                float a=t-.025f*s;
                if(a<0)continue;
                W v=power*(axis*3.1f+Sky*2.2f+side*.4f*Sin(e.Seed));
                W from=origin+axis*.2f+a*(v-Sky*(9.8f*a));
                float b2=a+.035f;
                W to=origin+axis*.2f+b2*(v-Sky*(9.8f*b2));
                FxLine(from,to,(.09f+.05f*force)*jet,s%2==0?WetBlood:DarkBlood,jet);
            }
        }
        for(int i=0;i<count;i++)
        {
            float k=e.Seed+2.4f*i, scatter=Sin(4.14f*k), size=.5f+.5f*Cos(2.08f*k);
            float age=t-.006f*(i%7);
            if(age<0)continue;
            W velocity=power*(axis*(2+1.85f*Cos(k))+side*scatter*1.96f)+Sky*(.96f+2.56f*Sin(k*1.77f));
            W p=origin+axis*.27f+age*(velocity-Sky*(10.7f*age));
            if(p.Y<.01f)continue;
            W tail=p-(velocity-Sky*(21.4f*age))*(.014f+.073f*ClampFx(1-age*3));
            float r=(.023f+.042f*size)*power*(1-age*.8f);
            Color c=i%3==0?DarkBlood:WetBlood;
            FxLine(tail,p,r,c);
            FxPanel(p-W.Right*r,p+Sky*r,p+W.Right*r,p-Sky*r,c,DarkBlood);
        }
        if(e.Stained || t<.17f)return;
        e.Stained=true;
        W center=e.End+power*(axis*.37f+side*.11f*Sin(e.Seed));
        Pool(center,axis,power*.82f,power*.46f,19,e.Seed);
        for(int i=0;i<16;i++)
        {
            float a=e.Seed+i*2.4f;
            W drift=axis*(.68f+1.1f*Cos(a)+.4f*i/16f)+.9f*side*Sin(a*2.17f);
            W spot=center+drift*power;
            if(OnStone(spot)>=1)continue;
            float r=.054f+.076f*Abs(Sin(1.3f*a));
            Pool(spot,drift.Normalized(),r*1.39f,r*.73f,6,a);
        }
        bloodChanged=true;
    }

    // A death: blood fountains from the body for a second, rains around it and
    // leaves a wide, spreading pool with a ring of splashes.
    void BloodFountain(CastFx e,W body,W axis,float t)
    {
        W side=axis.Cross(Sky);
        W origin=body+Sky*.15f;
        float pump=ClampFx(1-t/1.1f);
        int count=70;
        for(int i=0;i<count;i++)
        {
            float k=e.Seed+2.4f*i;
            // Each droplet leaves on its own beat of the pumping heart.
            float launch=(i%10)*.09f+.02f*Sin(k);
            float age=t-launch;
            if(age<0 || age>1.1f)continue;
            float beat=.75f+.5f*Abs(Sin(launch*9));
            W dir=RadialFx(k*1.7f)*(.6f+1.5f*Abs(Cos(k)))+axis*1.2f;
            W velocity=beat*(dir*1.55f+Sky*(3.4f+2.4f*Abs(Sin(k*1.31f))));
            W p=origin+age*(velocity-Sky*(9.8f*age));
            if(p.Y<.01f)continue;
            W tail=p-(velocity-Sky*(19.6f*age))*.04f;
            float r=(.03f+.05f*Abs(Cos(2.08f*k)))*(1-age*.5f);
            Color c=i%3==0?DarkBlood:WetBlood;
            FxLine(tail,p,r,c);
            FxPanel(p-W.Right*r,p+Sky*r,p+W.Right*r,p-Sky*r,c,DarkBlood);
        }
        // A heavy column out of the wound while the heart still pumps.
        if(pump>0)
        {
            float h=1.6f*pump*(.7f+.3f*Abs(Sin(t*18)));
            FxLine(origin,origin+Sky*h+axis*.3f*h,.16f*pump,WetBlood,pump);
            FxLine(origin+side*.05f,origin+Sky*h*.8f-axis*.2f*h,.09f*pump,DarkBlood,pump);
        }
        if(e.Stained || t<.35f)return;
        e.Stained=true;
        W center=e.End;
        Pool(center,axis,1.25f,.95f,24,e.Seed);
        Pool(center+axis*.6f,axis,.8f,.5f,16,e.Seed+1);
        for(int i=0;i<26;i++)
        {
            float a=e.Seed+i*2.4f;
            W drift=RadialFx(a)*(.9f+1.6f*Abs(Sin(a*1.7f)));
            W spot=center+drift;
            if(OnStone(spot)>=1)continue;
            float r=.06f+.11f*Abs(Sin(1.3f*a));
            Pool(spot,drift.Normalized(),r*1.6f,r*.75f,6,a);
        }
        bloodChanged=true;
    }

    static float OnStone(W p)
    {
        float x=p.X/Battle.ArenaBounds.X, z=p.Z/Battle.ArenaBounds.Y;
        return Sqrt(x*x+z*z);
    }
    void BloodPoint(W p,Color color)
    {
        // Project all boundary vertices inward. The convex floor keeps the
        // triangles between them on the stone, even on a lethal edge hit.
        p/=Max(1,OnStone(p)*1.004f);
        p.Y=.012f;
        bloodPoints.Add(p);
        bloodColors.Add(color);
    }
    void Pool(W center,W axis,float length,float width,int steps,float seed)
    {
        W across=axis.Cross(Sky);
        W Edge(int i)
        {
            float a=Tau*i/steps;
            float rough=1+.25f*Sin(7*a+seed)+.19f*Sin(5*a-seed);
            float along=Cos(a);
            return center+rough*(axis*(along*length*(1+.48f*along))+across*(Sin(a)*width*(1-.38f*along)));
        }
        W previous=Edge(0);
        Color rim=AlphaFx(DarkBlood,.84f), core=AlphaFx(Clot,.94f);
        for(int i=1;i<=steps;i++)
        {
            W next=Edge(i);
            BloodPoint(center,core);
            BloodPoint(previous,rim);
            BloodPoint(next,rim);
            previous=next;
        }
    }

    void RingOutFx(W rim,float t)
    {
        float fade=ClampFx(1-t/1.12f);
        W normal=Pos(rim.X==0 && rim.Z==0 ? System.Numerics.Vector2.UnitX :
            new System.Numerics.Vector2(rim.X,rim.Z)/Battle.ArenaBounds/Battle.ArenaBounds).Normalized();
        W across=normal.Cross(Sky);
        FxBurst(rim+Sky*.15f,t/.54f,13,1.49f,StoneMid);
        for(int i=0;i<14;i++)
        {
            float k=i*2.4f;
            W velocity=normal*(1.63f+.8f*Cos(k))+across*Sin(k)*1.87f+Sky*(2.36f+1.27f*Cos(3.83f*k));
            W p=rim+velocity*t-Sky*7.6f*t*t;
            float r=(.083f+.064f*Sin(k*4.73f))*fade;
            W x=RadialFx(t*9+k)*r, y=Sky*r, z=x.Cross(Sky);
            FxVertex(p+x,StoneMid);FxVertex(p-x,StoneLight);FxVertex(p+y*1.35f,StoneLight);
            FxVertex(p+x,StoneDark);FxVertex(p-x,StoneMid);FxVertex(p-y,StoneDark);
            FxVertex(p+z,StoneLight);FxVertex(p+x,StoneMid);FxVertex(p-y,StoneDark);
            FxVertex(p-z,StoneMid);FxVertex(p-x,StoneLight);FxVertex(p+y,StoneLight);
        }
        for(int i=0;i<10;i++)
        {
            float k=i*2.4f;
            W p=rim+RadialFx(k)*(.36f+.54f*t)+normal*t*.47f+Sky*t*(1+.47f*Sin(k));
            float r=.21f+.53f*t;
            FxPanel(p-W.Right*r,p+Sky*r,p+W.Right*r,p-Sky*r,
                AlphaFx(StoneMid,.46f*fade),AlphaFx(SmokeFlash,.18f*fade));
        }
    }

    void SkillFx(CastFx e,float t,float u,W live,W d,W src,W dst,float prep)
    {
        float fade=1-u;
        W ground=dst-Sky*.93f, side=d.Cross(Sky);
        switch(e.Source.Kind)
        {
            case 0: // Shadow step behind the victim
                W end=dst+1.96f*d;
                FxLine(src,src.Lerp(end,prep*prep),.24f,GloomFlash,fade);
                FxLine(src,src.Lerp(end,prep*prep),.04f,MoonFlash,fade);
                FxBlade(end,-d,1.94f,u,2.05f,-.84f,MoonFlash,.31f);
                break;
            case 1: // Hammer blow
                if(t<0)break;
                FxLine(ground+Sky*2.52f,ground,.17f,GoldFlash,fade);
                FxRing(ground,2.04f*Sqrt(u),.32f,GoldFlash,fade);
                FxBurst(ground,u,15,1.69f,HotFlash,.05f);
                break;
            case 2: // Piercing thrust
                if(t<0)break;
                W tip=src+d*(2.6f+4*ClampFx(u*3));
                FxLine(src,tip,.135f,RuneFlash,fade);
                FxLine(src,tip,.041f,AshFlash,fade);
                for(int i=-1;i<=1;i+=2)FxLine(src+side*(i*.43f),tip-d*.83f,.051f,RuneFlash,fade*.8f);
                break;
            case 3: // Smoke bomb
                if(t<0)break;
                for(int i=0;i<9;i++)
                {
                    W cloud=src-Sky*.74f+RadialFx(i*2.4f)*(.4f+u*1.15f)+Sky*u*(.56f+i*.11f);
                    float r=.29f+.37f*u;
                    FxPanel(cloud-W.Right*r,cloud+Sky*r,cloud+W.Right*r,cloud-Sky*r,
                        AlphaFx(SmokeFlash,.56f*fade),AlphaFx(SmokeFlash,.1f*fade));
                }
                break;
            case 4: // Twin blades, three alternating swings
                for(int i=0;i<3;i++)
                    FxBlade(live+Sky,d,1.94f,(t-i*.16f)/.199f,2.21f,i==1?.79f:-.73f,BloodFlash,.26f);
                break;
            case 5: // Counter cut
                FxBlade(live+Sky,d,2.2f,u,2.92f,1.2f,SteelFlash,.38f);
                if(t>0) FxLine(dst-Sky*.76f,dst+Sky*.99f,.085f,SteelFlash,fade);
                break;
            case 6: // Axe spin
                FxBlade(live+Sky,d,2.65f,u,Tau,.15f,HotFlash,.42f);
                FxBlade(live+Sky*.83f,-d,2.27f,u,Tau,.15f,BloodFlash,.21f);
                break;
            case 7: // Falling star
                W star=ground+Sky*(4.3f*(1-prep*prep))-.74f*d*(1-prep);
                if(t<0)
                {
                    FxLine(star+Sky*2.1f-d*.49f,star,.2f,MoonFlash);
                    FxStar(star,.24f,GoldFlash,1);
                }
                else
                {
                    FxRing(ground,.28f+2.92f*Sqrt(u),.37f,MoonFlash,fade);
                    FxBurst(ground,u,18,2.2f,GoldFlash);
                }
                break;
        }
    }

    void UltimateFx(CastFx e,float t,float u,W live,W d,W src,W dst,float prep)
    {
        float fade=1-u;
        W ground=dst-Sky*.935f, side=d.Cross(Sky);
        switch(e.Source.Kind)
        {
            case 0: // Reaper: hooked sweep through the target
                FxLine(src,dst+1.96f*d,.22f,GloomFlash,fade);
                FxBlade(dst,d,1.37f,u,5.45f,1.18f,MoonFlash,.57f);
                FxBlade(dst,-d,1.18f,u,4.51f,-.51f,BloodFlash,.29f);
                break;
            case 1: // Three seconds of invulnerability
                if(!e.Source.Alive)break;
                FxRing(live+Sky*.055f,1.21f,.18f,GoldFlash,Min(1,fade*4));
                for(int i=0;i<8;i++)
                {
                    W n=RadialFx(i*PI/4+t*.81f), l=n.Cross(Sky)*.21f;
                    W p=live+n*.86f;
                    FxPanel(p-l,p+l,p+l*.7f+Sky*1.87f,p-l*.7f+Sky*1.87f,
                        AlphaFx(GoldFlash,.42f*fade),AlphaFx(GoldFlash,0));
                    FxLine(p,p+Sky*(1.8f+.14f*Sin(i+t*6)),.038f,GoldFlash,.68f*Min(1,fade*5));
                }
                break;
            case 2: // Lance through a line of enemies
                if(t<0)break;
                FxLine(src,src+d*8,.14f,RuneFlash,fade);
                for(int i=0;i<6;i++)
                {
                    float wave=ClampFx((t-i*.042f)/.37f);
                    if(wave<=0||wave>=1)continue;
                    W p=src+d*(1.4f+1.17f*i)-Sky*.93f;
                    W head=p+(.92f*d+Sky*2.23f)*Sin(wave*PI);
                    FxLine(p,head,.115f,RuneFlash,1-wave);
                    FxLine(p,head,.045f,AshFlash,1-wave);
                }
                break;
            case 3: // Siphon spirals from target back to the thief
                if(t<0)break;
                for(int i=0;i<7;i++)
                {
                    float v=ClampFx(u*1.3f-i*.045f);
                    W p=dst.Lerp(live+Sky,v)+RadialFx(i*.9f+v*Tau)*Sin(PI*v)*.64f+Sky*Sin(PI*v)*.58f;
                    FxLine(p-d*.59f,p,.077f,BloodFlash,fade);
                    FxStar(p,.054f,HotFlash,fade);
                }
                break;
            case 4: // Six blade strikes, stop if interrupted
                if(e.Source.Stun>0){e.Age=e.Delay+e.Duration;break;}
                for(int i=0;i<6;i++)
                    FxBlade(live+Sky,d,2.11f,(t-i*.115f)/.212f,2.64f,(i%2==0?1:-1)*(.38f+i*.17f),
                        i==5?GoldFlash:BloodFlash,i==5?.56f:.27f);
                break;
            case 5: // Perfect riposte
                if(t<0)break;
                FxLine(src,dst+d*1.65f,.15f,SteelFlash,fade);
                FxLine(dst-Sky+side*.47f,dst+Sky*1.3f-side*.52f,.081f,AshFlash,fade);
                FxBlade(src,d,2.31f,u,3.1f,.06f,SteelFlash,.59f);
                FxBurst(dst,u,23,1.64f,SteelFlash);
                break;
            case 6: // Blood frenzy
                if(!e.Source.Alive)break;
                FxRing(live+Sky*.048f,.97f+.15f*Sin(t*17),.19f,BloodFlash,Min(1,fade*4));
                for(int i=0;i<10;i++)
                {
                    float v=(t*1.62f+i*.149f)%1;
                    W n=RadialFx(i*2.4f+t*1.3f), p=live+Sky*v*1.65f+n*(.75f-v*.31f);
                    FxLine(p,p+Sky*.39f-n*.16f,.055f,i%3==0?HotFlash:BloodFlash,1-v);
                }
                break;
            case 7: // Meteor with scorched impact ring
                if(t<0)
                {
                    W meteor=ground+(Sky*6.5f-W.Right*2.22f)*(1-prep*prep);
                    FxRing(ground,3.8f,.12f,BloodFlash,prep);
                    FxLine(meteor+Sky*2.81f-W.Right*1.1f,meteor,.53f,BloodFlash);
                    FxStar(meteor,.48f,HotFlash,1);
                    FxBurst(meteor,prep*.43f,13,1.4f,HotFlash);
                }
                else
                {
                    FxRing(ground,3.8f*Sqrt(u),.75f,HotFlash,fade);
                    FxRing(ground+Sky*.02f,3.8f*u,.67f,SmokeFlash,fade);
                    FxBurst(ground,u,31,3.28f,HotFlash,.057f);
                    for(int i=0;i<9;i++)
                    {
                        W p=ground+RadialFx(i*2.4f)*(1+2*u);
                        FxLine(p,p+Sky*fade*(1.12f+.61f*Sin(i)),.19f*fade,BloodFlash,fade);
                    }
                }
                break;
        }
    }
}

// Blood that hits the lens on a kill: thick splats around the victim on screen,
// running down in drips before they fade.
public partial class Game
{
    readonly List<(Vector2 At,float Age,int Seed)> lensBlood=new();
    void LensBlood(Fighter g)
    {
        if(lensBlood.Count>4)lensBlood.RemoveAt(0);
        var a=actors[g.Kind];
        lensBlood.Add((a.Base.Lerp(a.Top,.55f),0,++spatterIndex));
    }
    void TickLensBlood(float dt)
    {
        for(int i=lensBlood.Count-1;i>=0;i--)
        {
            var b=lensBlood[i];b.Age+=dt;
            if(b.Age>2.2f)lensBlood.RemoveAt(i);else lensBlood[i]=b;
        }
    }
    void DrawLensBlood()
    {
        foreach(var b in lensBlood)
        {
            float fade=1-Mathf.SmoothStep(1.3f,2.2f,b.Age);
            float grow=Math.Min(1,b.Age/.08f);
            for(int i=0;i<11;i++)
            {
                float k=b.Seed*3.7f+i*2.4f;
                float dist=(i==0?0:40+150*MathF.Abs(MathF.Sin(k*1.9f)))*grow;
                var c=b.At+new Vector2(MathF.Cos(k),MathF.Sin(k)*.8f)*dist;
                float r=(i==0?46:10+20*MathF.Abs(MathF.Cos(k*1.3f)))*grow;
                var wet=new Color(.42f,.01f,.02f,.82f*fade);
                var dark=new Color(.2f,0,.01f,.86f*fade);
                // A splash: a ragged blot with thin streaks thrown outwards.
                const int n=22;
                var pts=new Vector2[n];
                for(int j=0;j<n;j++)
                {
                    float q=j*MathF.Tau/n;
                    float h=MathF.Sin(k*5.3f+j*2.71f);
                    float spike=h>.72f?1.9f+.8f*MathF.Abs(MathF.Sin(k+j)):.72f+.28f*MathF.Abs(MathF.Sin(k*2.2f+j*1.7f));
                    if(j%2==1 && h>.72f)spike*=.5f;
                    pts[j]=c+new Vector2(MathF.Cos(q),MathF.Sin(q))*r*spike;
                }
                pen.DrawColoredPolygon(pts,wet);
                pen.DrawCircle(c+new Vector2(r*.12f,-r*.12f),r*.5f,dark);
                for(int j=0;j<4;j++)
                {
                    float q=k*1.9f+j*1.57f;
                    var dir=new Vector2(MathF.Cos(q),MathF.Sin(q));
                    pen.DrawCircle(c+dir*r*(2.2f+.8f*MathF.Abs(MathF.Sin(q*3))),2.5f+3*MathF.Abs(MathF.Cos(q*2)),wet);
                }
                // Drips slide down from the bigger splats.
                if(r>20)
                {
                    float run=Math.Min(1,Math.Max(0,b.Age-.15f)/1.2f)*(50+60*MathF.Abs(MathF.Sin(k*4.1f)));
                    pen.DrawLine(c+new Vector2(r*.3f,r*.6f),c+new Vector2(r*.3f,r*.6f+run),wet,5);
                    pen.DrawCircle(c+new Vector2(r*.3f,r*.6f+run),4.5f,wet);
                }
            }
            // A brief red sting over the whole view.
            if(b.Age<.25f)pen.DrawRect(new Rect2(0,0,1600,900),new Color(.6f,0,0,.22f*(1-b.Age/.25f)));
        }
    }
}

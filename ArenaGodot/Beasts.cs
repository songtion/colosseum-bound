using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;
using NV=System.Numerics.Vector2;
using W=Godot.Vector3;

// The animals of the beast incident, built from shaded blocks: a boar, a tiger
// and a club-carrying giant. They leap in over the rim and stay to fight.
public partial class Game
{
    sealed partial class BeastRig
    {
        public Node3D Root, Body;
        public Node3D[] Legs=Array.Empty<Node3D>(), Arms=Array.Empty<Node3D>();
        public StandardMaterial3D Skin;
        public ShaderMaterial Paint;
        public float Height;
        public Beast Current;
        public float Walk, Death, Flash, Yaw;
        public NV Last;
    }
    readonly Dictionary<BeastKind,BeastRig> beastRigs=new();
    readonly List<(Vector3 At,string Text,Color Tint,float Age)> beastPops=new();

    static readonly float[] FaceShade={.62f,1.18f,.78f,1f,.7f,.86f};
    // One box with baked face shading, centred at `at` inside `parent`.
    static void Block(Node3D parent,StandardMaterial3D skin,Vector3 at,Vector3 size,Color c,Vector3 tilt=default)
    {
        var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var h=size/2;
        Vector3 Corner(int i)=>new((i&1)!=0?h.X:-h.X,(i&4)!=0?h.Y:-h.Y,(i&2)!=0?h.Z:-h.Z);
        // Faces: -Y, +Y, -Z... (corner bits: x=1, z=2, y=4)
        int[][] quads={new[]{0,1,3,2},new[]{4,6,7,5},new[]{0,4,5,1},new[]{2,3,7,6},new[]{0,2,6,4},new[]{1,5,7,3}};
        for(int f=0;f<6;f++)
        {
            var q=quads[f];
            var col=new Color(c.R*FaceShade[f],c.G*FaceShade[f],c.B*FaceShade[f]);
            foreach(int k in new[]{0,1,2,0,2,3}){st.SetColor(col);st.AddVertex(Corner(q[k]));}
        }
        var m=new MeshInstance3D{Mesh=st.Commit(),MaterialOverride=skin,Position=at,Rotation=tilt,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(m);
    }
    static Node3D Joint(Node3D parent,Vector3 at){var j=new Node3D{Position=at};parent.AddChild(j);return j;}

    BeastRig BuildBeast(BeastKind kind)
    {
        var skin=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        var rig=new BeastRig{Root=new Node3D{Name="Beast"+kind,Visible=false},Skin=skin};
        arena.AddChild(rig.Root);
        rig.Body=Joint(rig.Root,Vector3.Zero);
        var b=rig.Body;
        if(HeroModels.Enabled)return SculptBeast(kind,rig);
        Color white=new("e8e0cc"), black=new("1a1210"), eye=new("ff3a12");
        switch(kind)
        {
            case BeastKind.Boar:
            {
                Color hide=new("4a2f22"), dark=new("2b1a13"), snout=new("8a5a4a");
                Block(b,skin,new(0,.78f,0),new(.78f,.78f,1.5f),hide);
                Block(b,skin,new(0,1.2f,-.1f),new(.3f,.18f,1.25f),dark);
                Block(b,skin,new(0,.74f,.92f),new(.6f,.56f,.5f),hide);
                Block(b,skin,new(0,.62f,1.25f),new(.34f,.28f,.22f),snout);
                foreach(int s in new[]{-1,1})
                {
                    Block(b,skin,new(s*.2f,.62f,1.22f),new(.07f,.26f,.07f),white,new(-.5f,0,s*.35f));
                    Block(b,skin,new(s*.17f,.86f,1.17f),new(.07f,.06f,.03f),eye);
                    Block(b,skin,new(s*.22f,1.07f,.84f),new(.12f,.18f,.08f),dark);
                }
                Block(b,skin,new(0,.95f,-.82f),new(.07f,.3f,.07f),dark,new(.6f,0,0));
                rig.Legs=new[]{new V(-.25f,.48f),new V(.25f,-.48f),new V(.25f,.48f),new V(-.25f,-.48f)}.Select(p=>
                {
                    var j=Joint(b,new(p.X,.48f,p.Y));
                    Block(j,skin,new(0,-.24f,0),new(.19f,.5f,.2f),dark);
                    return j;
                }).ToArray();
                rig.Height=1.45f;
                break;
            }
            case BeastKind.Tiger:
            {
                Color fur=new("d9832b"), stripe=new("23140c"), belly=new("efe3c8");
                Block(b,skin,new(0,.92f,0),new(.6f,.58f,1.65f),fur);
                Block(b,skin,new(0,.7f,0),new(.5f,.16f,1.4f),belly);
                for(int i=0;i<5;i++)Block(b,skin,new(0,.95f,-.62f+i*.3f),new(.63f,.6f,.09f),stripe);
                Block(b,skin,new(0,1.08f,1.02f),new(.58f,.52f,.52f),fur);
                Block(b,skin,new(0,.96f,1.34f),new(.36f,.26f,.2f),belly);
                Block(b,skin,new(0,1.18f,1.29f),new(.08f,.22f,.03f),stripe);
                foreach(int s in new[]{-1,1})
                {
                    Block(b,skin,new(s*.2f,1.39f,.92f),new(.14f,.16f,.08f),fur);
                    Block(b,skin,new(s*.15f,1.14f,1.29f),new(.09f,.06f,.03f),new Color("b4ff3a"));
                    Block(b,skin,new(s*.08f,.84f,1.42f),new(.04f,.12f,.04f),white);
                }
                var tail=Joint(b,new(0,1.05f,-.82f));
                Block(tail,skin,new(0,.1f,-.42f),new(.11f,.11f,.85f),fur,new(-.4f,0,0));
                Block(tail,skin,new(0,.27f,-.82f),new(.12f,.12f,.12f),stripe);
                rig.Legs=new[]{new V(-.2f,.6f),new V(.2f,-.6f),new V(.2f,.6f),new V(-.2f,-.6f)}.Select(p=>
                {
                    var j=Joint(b,new(p.X,.66f,p.Y));
                    Block(j,skin,new(0,-.32f,0),new(.18f,.66f,.2f),fur);
                    Block(j,skin,new(0,-.62f,.05f),new(.2f,.08f,.28f),belly);
                    return j;
                }).ToArray();
                rig.Height=1.6f;
                break;
            }
            default:
            {
                Color flesh=new("6f7a55"), hideC=new("4c3424"), bone=new("d9cfb4"), wood=new("5a3a22");
                rig.Body.Scale=Vector3.One*1.25f;
                Block(b,skin,new(0,1.95f,0),new(1.45f,1.25f,.85f),flesh);
                Block(b,skin,new(0,1.62f,.1f),new(1.2f,.7f,.75f),new Color("7f8a62"));
                Block(b,skin,new(0,1.3f,0),new(1.35f,.38f,.9f),hideC);
                Block(b,skin,new(0,2.8f,.05f),new(.68f,.62f,.62f),flesh);
                Block(b,skin,new(0,2.64f,.38f),new(.5f,.2f,.12f),new Color("3a2a20"));
                foreach(int s in new[]{-1,1})
                {
                    Block(b,skin,new(s*.17f,2.88f,.37f),new(.12f,.08f,.03f),eye);
                    Block(b,skin,new(s*.36f,3.18f,0),new(.1f,.38f,.1f),bone,new(0,0,-s*.5f));
                    Block(b,skin,new(s*.12f,2.6f,.45f),new(.06f,.14f,.05f),bone);
                }
                rig.Legs=new[]{-1,1}.Select(s=>
                {
                    var j=Joint(b,new(s*.38f,1.3f,0));
                    Block(j,skin,new(0,-.62f,0),new(.48f,1.3f,.5f),flesh);
                    Block(j,skin,new(0,-1.24f,.1f),new(.52f,.14f,.7f),hideC);
                    return j;
                }).ToArray();
                rig.Arms=new[]{-1,1}.Select(s=>
                {
                    var j=Joint(b,new(s*.9f,2.45f,0));
                    Block(j,skin,new(0,-.6f,0),new(.38f,1.25f,.4f),flesh);
                    if(s>0)
                    {
                        Block(j,skin,new(0,-1.2f,.55f),new(.26f,.26f,1.25f),wood);
                        Block(j,skin,new(0,-1.2f,1.05f),new(.42f,.42f,.42f),wood);
                        for(int k=0;k<3;k++)Block(j,skin,new(.22f,-1.2f+(k-1)*.14f,1.05f),new(.08f,.06f,.06f),bone);
                    }
                    return j;
                }).ToArray();
                rig.Height=4.2f;
                break;
            }
        }
        return rig;
    }

    // The sculpted animal on the very same joints.
    BeastRig SculptBeast(BeastKind kind,BeastRig rig)
    {
        var parts=HeroModels.Parts("beast-"+kind);
        rig.Paint=HeroModels.Finish(); rig.Paint.SetShaderParameter("drawn",HeroModels.Drawn);
        // Every piece has a paint of its own, because each bends in its own place.
        void Wear(Node3D joint,string part)=>joint.AddChild(new MeshInstance3D{Name=part,Mesh=parts[part],MaterialOverride=rig.Paints[part]=(ShaderMaterial)rig.Paint.Duplicate(),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Wear(rig.Body,"Body");
        Vector3[] legs=kind switch
        {
            BeastKind.Boar=>new Vector3[]{new(-.25f,.48f,.48f),new(.25f,.48f,-.48f),new(.25f,.48f,.48f),new(-.25f,.48f,-.48f)},
            BeastKind.Tiger=>new Vector3[]{new(-.2f,.66f,.6f),new(.2f,.66f,-.6f),new(.2f,.66f,.6f),new(-.2f,.66f,-.6f)},
            _=>new Vector3[]{new(-.38f,1.3f,0),new(.38f,1.3f,0)}
        };
        rig.Legs=legs.Select(p=>Joint(rig.Body,p)).ToArray();
        // The sculpt lists front legs as 0 and 2, like the joints above.
        for(int i=0;i<legs.Length;i++)Wear(rig.Legs[i],"Leg"+i);
        if(kind==BeastKind.Giant)
        {
            rig.Body.Scale=Vector3.One*1.25f;
            rig.Arms=new[]{-1,1}.Select(s=>Joint(rig.Body,new(s*.9f,2.45f,0))).ToArray();
            for(int i=0;i<2;i++)Wear(rig.Arms[i],"Arm"+i);
            Wear(rig.Club=Joint(rig.Arms[1],new(0,-1.2f,.06f)),"Club");
        }
        JointBeast(kind,rig);
        rig.Height=kind switch{BeastKind.Boar=>1.45f,BeastKind.Tiger=>1.6f,_=>4.2f};
        return rig;
    }

    void BeastFx(Beast m,Fighter f,int amount,string key)
    {
        switch(key)
        {
            case "등장":
                if(match.Royal!=3 || match.Monsters.Count==1)beastPops.Clear();
                sound.Play("gate",.9f);sound.Play("crowd",.9f);
                Call($"{m.Name} 난입!  검투사들이 맞서 싸웁니다!",Red,2.4f,3);
                break;
            case "맞음":
                if(beastRigs.TryGetValue(m.Kind,out var struck))struck.Flash=.12f;
                actors[f.Kind].Swing=.30f;
                {
                    W from=Pos(f.Pos), to=Pos(match.BeastDisplayPos(m));
                    combatFx.Add(new CastFx{Source=f,Target=f,Start=from,End=to,Axis=to==from?W.Right:(to-from).Normalized(),
                        Key="정타",Duration=.62f,Count=amount,Seed=++spatterIndex*2.39996f});
                }
                sound.Play("hit",.75f+random.NextSingle()*.15f);
                beastPops.Add((Pos(match.BeastDisplayPos(m),BeastTop(m)*.8f),"−"+amount,White,0));
                break;
            case "내려치기":
                sound.Play("kill",.55f);
                break;
            case "쓰러짐":
                sound.Play("kill",.7f);sound.Play("crowd",1.1f);
                Call($"{f.Name}, {With(m.Name,"을","를")} 쓰러뜨립니다!",Yellow,2.4f,3);
                beastPops.Add((Pos(match.BeastDisplayPos(m),BeastTop(m)),"쓰러뜨림",Yellow,0));
                break;
        }
    }
    float BeastTop(Beast m)=>m.Kind switch{BeastKind.Boar=>1.45f,BeastKind.Tiger=>1.6f,_=>4.2f};

    void UpdateBeast(float dt)
    {
        foreach(var rig in beastRigs.Values)
            if(phase!=Phase.Fight || !match.Monsters.Contains(rig.Current))
            {
                rig.Current=null;
                rig.Root.Visible=false;
            }
        for(int i=beastPops.Count-1;i>=0;i--)
        {
            var p=beastPops[i];p.Age+=dt;
            if(p.Age>.9f)beastPops.RemoveAt(i);else beastPops[i]=p;
        }
        if(phase==Phase.Fight)foreach(var m in match.Monsters)PoseBeast(m,dt);
    }

    void PoseBeast(Beast m,float dt)
    {
        if(!beastRigs.TryGetValue(m.Kind,out var rig))beastRigs[m.Kind]=rig=BuildBeast(m.Kind);
        if(rig.Current!=m)
        {
            rig.Current=m;
            rig.Death=rig.Walk=rig.Flash=0;
            rig.Phase=rig.Stride=rig.Hurt=rig.HurtSpeed=rig.LastFlash=rig.Spin=0;rig.SinceDash=9;rig.Dashing=false;
            rig.Yaw=MathF.Atan2(m.Dir.X,m.Dir.Y);
            rig.Last=m.Pos;
        }
        if(!m.Alive)rig.Death+=dt;
        rig.Root.Visible=rig.Death<1.6f;
        if(!rig.Root.Visible)return;
        var at=match.BeastDisplayPos(m);
        float moved=(at-rig.Last).Length();rig.Last=at;
        float speed=dt>0?moved/dt:0;
        rig.Walk+=moved*(m.Kind==BeastKind.Giant?2.2f:4.5f);
        float yaw=MathF.Atan2(m.Dir.X,m.Dir.Y);
        rig.Yaw=Mathf.LerpAngle(rig.Yaw,yaw,dt==0?1:1-MathF.Exp(-14*dt));
        // Leaps up over the rim when it arrives.
        float age=(match.CurrentTick-m.Born)/60f;
        float y=0;
        if(age<.6f){float s=age/.6f;y=-2.2f*(1-s)*(1-s)+1.6f*MathF.Sin(MathF.PI*s);}
        if(rig.Paint!=null)
        {
            if(!m.Alive)y-=Math.Max(0,rig.Death-1)*(m.Kind==BeastKind.Giant?2.4f:1.2f);
            MoveBeast(rig,m,dt,moved,y,age,now);
            rig.Root.Position=Pos(at,.02f+y); rig.Root.Rotation=new(0,rig.Yaw,0);
            float hurt=Math.Clamp(rig.Flash/.12f,0,1); foreach(var p in rig.Paints.Values)p.SetShaderParameter("reaction",new Vector3(hurt,0,m.Windup>0?.45f+.45f*MathF.Sin(now*30):0));
            rig.Flash-=dt; return;
        }
        float pitch=0,lean=0,roll=0;
        float stride=Math.Min(1,speed/2f);
        float swing=MathF.Sin(rig.Walk)*.7f*stride;
        for(int i=0;i<rig.Legs.Length;i++)rig.Legs[i].Rotation=new(i%2==0?swing:-swing,0,0);
        float blow=Math.Max(0,1-m.SinceBlow/.3f);
        switch(m.Kind)
        {
            case BeastKind.Boar:
                if(m.Windup>0){pitch=-.12f;y+=.04f*MathF.Sin(now*40);}
                if(m.Dash>0){pitch=.12f;for(int i=0;i<rig.Legs.Length;i++)rig.Legs[i].Rotation=new(MathF.Sin(now*30+i*1.6f)*.9f,0,0);}
                y+=.05f*MathF.Abs(MathF.Sin(rig.Walk));
                break;
            case BeastKind.Tiger:
                if(m.Windup>0){y-=.18f;pitch=-.1f;}
                lean=.5f*blow;pitch+=-.25f*blow;
                y+=.06f*MathF.Abs(MathF.Sin(rig.Walk));
                break;
            default:
                float raise=m.Windup>0?Math.Min(1,(.75f-m.Windup)/.4f):0;
                float arm=-2.6f*raise+1.0f*blow;
                rig.Arms[1].Rotation=new(arm,0,0);
                rig.Arms[0].Rotation=new(-.6f*raise+.5f*blow+.3f*swing,0,0);
                pitch=-.12f*raise+.15f*blow;
                y+=.06f*MathF.Abs(MathF.Sin(rig.Walk));
                break;
        }
        if(!m.Alive)
        {
            float d=Math.Min(1,rig.Death/.7f);
            roll=1.45f*d*d;
            y-=.25f*d+Math.Max(0,rig.Death-1)*1.2f;
        }
        rig.Root.Position=Pos(at,.02f+y)+new Vector3(MathF.Sin(rig.Yaw),0,MathF.Cos(rig.Yaw))*lean;
        rig.Root.Rotation=new(0,rig.Yaw,0);
        rig.Body.Rotation=new(pitch,0,roll);
        rig.Flash-=dt;
        rig.Skin.AlbedoColor=rig.Flash>0?new Color(1,.45f,.4f):m.Windup>0&&MathF.Sin(now*30)>0?new Color(1,.75f,.6f):Colors.White;
    }

    void DrawBeast()
    {
        if(phase!=Phase.Fight){beastPops.Clear();return;}
        foreach(var p in beastPops)
        {
            var s=cam.UnprojectPosition(p.At)-new V(0,50*p.Age);
            Text(p.Text,s.X,s.Y,p.Text.Length>4?24:22,new Color(p.Tint,1-Math.Max(0,p.Age-.5f)*2.5f));
        }
        foreach(var m in match.Monsters)if(m.Alive)DrawBeastBar(m);
    }
    void DrawBeastBar(Beast m)
    {
        var at=match.BeastDisplayPos(m);
        var top=cam.UnprojectPosition(Pos(at,BeastTop(m)+.25f));
        top.Y=Math.Max(top.Y,150);
        float w=m.Kind==BeastKind.Giant?150:110;
        var p0=new V(top.X-w/2,top.Y-14);
        pen.DrawRect(new Rect2(p0,new V(w,12)),Ink);
        pen.DrawRect(new Rect2(p0+new V(2,2),new V((w-4)*m.Hp/m.MaxHp,8)),new Color("d2551e"));
        Text(m.Name,top.X,top.Y-30,18,new Color("ff8a3a"));
        occupied.Add(new(top.X-w/2-8,top.Y-44,w+16,46));
    }
}

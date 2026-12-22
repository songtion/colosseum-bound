using Godot;
using System;
using W=Godot.Vector3;
using static System.MathF;

public partial class Game
{
    // Cutting edges in Arsenal's local grip coordinates. The shaft, guard and
    // gauntlet stay dark. Both swords use the same edge in their own hand space.
    static W EdgeAt(float y,float z)=>new(0,y,z);
    static readonly W[][] WeaponEdges={
        new[]{EdgeAt(.17f,.061f),EdgeAt(.32f,.074f),EdgeAt(.55f,.088f),EdgeAt(.77f,.149f)},
        new[]{EdgeAt(.35f,.38f),EdgeAt(.56f,.38f),EdgeAt(.78f,.38f),EdgeAt(.78f,.08f),EdgeAt(.78f,-.3f)},
        new[]{EdgeAt(.84f,.057f),EdgeAt(.94f,.136f),EdgeAt(1.027f,.112f),EdgeAt(1.478f,0)},
        new[]{EdgeAt(.17f,.058f),EdgeAt(.37f,.041f),EdgeAt(.57f,.07f),EdgeAt(.71f,.095f),EdgeAt(.778f,.189f)},
        new[]{EdgeAt(.178f,.061f),EdgeAt(.337f,.055f),EdgeAt(.732f,.067f),EdgeAt(.86f,.07f),EdgeAt(1.015f,.096f)},
        new[]{EdgeAt(.179f,.093f),EdgeAt(.333f,.109f),EdgeAt(.43f,.082f),EdgeAt(1.064f,.065f),EdgeAt(1.303f,0)},
        new[]{EdgeAt(.155f,.238f),EdgeAt(.215f,.347f),EdgeAt(.345f,.438f),EdgeAt(.441f,.482f),
            EdgeAt(.643f,.505f),EdgeAt(.784f,.457f),EdgeAt(.856f,.402f),EdgeAt(.94f,.209f)},
        new W[]{new(-.17f,.68f,.13f),new(-.13f,.89f,.13f),new(0,1.03f,.13f),new(.13f,.89f,.13f),new(.17f,.68f,.13f)}
    };
    static readonly Color[] EdgeHues={new("acde46"),new("ef2231"),new("86e9ff"),
        new("ff7726"),new("ae94ff"),new("df9348")};
    static readonly Color FireRoot=new("ffdc50"), FireTip=new("f1350b"), WardIron=new("142334");
    readonly Node3D[] weaponHands=new Node3D[16];
    readonly W[] previousTips=new W[16], previousHeels=new W[16];
    readonly Fighter[] trailOwners=new Fighter[16];

    void DrawEnchants(float dt)
    {
        foreach(var f in match.Fighters)
        {
            int index=2*f.Kind;
            var actor=actors[f.Kind];
            if(!f.Alive || !actor.Body.Visible || !f.Fire)
                trailOwners[index]=trailOwners[index+1]=null;
            if(!f.Alive || !actor.Body.Visible){ weaponPaths[index]?.Clear(); weaponPaths[index+1]?.Clear(); continue; }
            if(f.Kind!=7)
            {
                WeaponTrail(f,index,(weaponHands[index]??=actor.Body.GetNode<Node3D>("Rig/RFist")).GlobalTransform.Orthonormalized(),dt);
                if(f.Kind==4)WeaponTrail(f,index+1,(weaponHands[index+1]??=actor.Body.GetNode<Node3D>("Rig/LFist")).GlobalTransform.Orthonormalized(),dt);
            }
            if(!(f.Shield || f.Imbued))continue;
            if(f.Imbued)
                EnchantBlade(f,index,actor.Swing,dt,
                    (weaponHands[index]??=actor.Body.GetNode<Node3D>("Rig/RFist")).GlobalTransform);
            if(f.Shield || f.Kind==4)
            {
                var grip=(weaponHands[index+1]??=actor.Body.GetNode<Node3D>("Rig/LFist")).GlobalTransform;
                if(f.Kind==4 && f.Imbued)EnchantBlade(f,index+1,actor.Swing,dt,grip);
                if(f.Shield)WardGlint(grip,f.Kind,ClampFx(actor.Hit/.17f));
            }
        }
    }

    static W OnEdge(ReadOnlySpan<W> edge,float u)
    {
        float k=ClampFx(u)*(edge.Length-1);
        int i=Math.Min((int)k,edge.Length-2);
        return edge[i].Lerp(edge[i+1],k-i);
    }

    void EnchantBlade(Fighter f,int id,float swing,float dt,Transform3D grip)
    {
        var path=WeaponEdges[f.Kind];
        Span<W> edge=stackalloc W[path.Length];
        W offset=Towards*.034f;
        if(f.Kind==1)offset+=grip.Basis.X*CopySign(.204f,grip.Basis.X.Dot(Towards));
        for(int i=0;i<path.Length;i++)edge[i]=grip*path[i]+offset;
        float t=poseClock+id*1.427f;
        Color hue=f.Fire?FireTip:EdgeHues[f.Element];
        W drag=W.Zero;
        if(f.Fire)
        {
            // Time-filter the leading and trailing endpoints, independently of
            // frame rate. Discard history after a pickup, respawn or teleport.
            if(trailOwners[id]!=f || previousTips[id].DistanceSquaredTo(edge[^1])>6.25f)
            {
                trailOwners[id]=f;
                previousTips[id]=edge[^1];
                previousHeels[id]=edge[0];
            }
            drag=previousTips[id]-edge[^1];
            if(swing>0 && drag.LengthSquared()>.003f)
            {
                float heat=ClampFx(swing*13)*ClampFx(drag.Length()*2.2f);
                FxPanel(edge[0],edge[^1],previousTips[id],previousHeels[id],AlphaFx(HotFlash,.72f*heat),AlphaFx(FireTip,0));
                FxLine(previousTips[id],edge[^1],.065f,FireRoot,heat);
            }
            float follow=1-Exp(-dt*17);
            previousHeels[id]=previousHeels[id].Lerp(edge[0],follow);
            previousTips[id]=previousTips[id].Lerp(edge[^1],follow);
            drag=drag.LimitLength(.62f);
        }
        float pulse=.67f+.12f*Sin(5*t);
        for(int i=1;i<edge.Length;i++)
        {
            W a=edge[i-1],b=edge[i],side=(b-a).Cross(Towards).Normalized();
            W halo=side*(f.Fire?.135f:.058f);
            Color glow=AlphaFx(hue,f.Fire?.88f:.39f),clear=AlphaFx(hue,0);
            FxPanel(a-halo,b-halo,b,a,clear,glow);
            FxPanel(a+halo,b+halo,b,a,clear,glow);
            W core=side*(f.Fire?.025f:.013f);
            Color edgeColor=f.Fire?FireRoot:AlphaFx(hue,pulse);
            FxPanel(a-core,b-core,b+core,a+core,edgeColor,edgeColor);
        }
        if(f.Fire || f.Element==3)BladeFlames(edge,t,drag,f.Fire);
        else NaturalEdge(edge,t,hue,f.Element);
    }

    void BladeFlames(ReadOnlySpan<W> edge,float t,W drag,bool bright)
    {
        int count=bright?10:4;
        float size=bright?1:.48f;
        for(int i=0;i<count;i++)
        {
            float p=t*(11+i%4)+i*4.279f;
            float u=(i+.5f+.38f*Sin(p))/count;
            W root=OnEdge(edge,u);
            W rise=Sky*(.29f+.115f*Sin(p*1.17f)+.061f*Sin(p*2.53f));
            W wind=drag*(.17f+.49f*u)+W.Right*(.078f*Sin(p*1.45f));
            W bend=root+size*(rise*.42f+wind*.32f+W.Right*(.048f*Cos(p)));
            W tip=root+size*(rise+wind);
            W r=W.Right*(size*(.061f+.017f*Cos(p*1.37f)));
            FxPanel(root-r,root+r,bend+r*.58f,bend-r*.58f,AlphaFx(HotFlash,.96f),AlphaFx(FireTip,.82f));
            FxVertex(bend-r*.58f,HotFlash); FxVertex(bend+r*.58f,FireTip); FxVertex(tip,AlphaFx(FireTip,.16f));
            FxVertex(root-r*.58f,AshFlash); FxVertex(root+r*.58f,FireRoot); FxVertex(bend.Lerp(tip,.29f),AlphaFx(HotFlash,.54f));
            if(i%2!=0)continue;
            float age=(t*(1.8f+.135f*i)+i*.365f)%1;
            W spark=root+size*(Sky*(.13f+age*.57f)+(drag+W.Right*(.21f*Sin(i+t*7)))*age);
            FxLine(spark-Sky*.104f*size,spark,.019f*size,i%4==0?FireRoot:HotFlash,1-age*age);
        }
    }

    void NaturalEdge(ReadOnlySpan<W> edge,float t,Color hue,int element)
    {
        if(element==4)
        {
            float flash=Max(0,Sin(17*t));
            W p=edge[0];
            for(int i=1;i<=6 && flash>0;i++)
            {
                W q=OnEdge(edge,i/6f);
                if(i<6)q+=W.Right*((i%2==0?1:-1)*flash*.085f)+Sky*.054f;
                FxLine(p,q,.018f,i%2==0?AshFlash:hue,flash);
                p=q;
            }
            return;
        }
        for(int i=0;i<3;i++)
        {
            float age=(t*1.36f+i*.352f)%1, opacity=Sin(age*PI);
            W p=OnEdge(edge,(i+.53f+.25f*Sin(t*4+i*2))/3f);
            if(element==2)
            {
                FxLine(p,p+new W((i-1)*.057f,.119f,0),.026f,hue,opacity);
                FxStar(p,.039f,SteelFlash,opacity);
            }
            else if(element==0)
            {
                p+=Sky*(age*.23f)+W.Right*(Sin(8*t+i)*.052f);
                W r=W.Right*.026f,h=Sky*.032f;
                FxPanel(p-r,p+h,p+r,p-h,AlphaFx(hue,opacity),AlphaFx(hue,.25f*opacity));
            }
            else if(element==1)
            {
                p-=Sky*(age*age*.275f);
                FxLine(p+Sky*.118f,p,.022f,hue,opacity);
            }
            else
            {
                p+=RadialFx(i*2.3f)*(.13f*age)-Sky*(.14f*age*age);
                FxLine(p,p+new W(.04f,.057f,0),.024f,i==0?DustFlash:hue,opacity);
            }
        }
    }

    void WardGlint(Transform3D grip,int kind,float hit)
    {
        // Small gunmetal facets on the shield boss or offhand bracer.
        W p=kind==5?grip*new W(0,.04f,.33f):grip.Origin;
        p+=Towards*(kind==5?.065f:.14f);
        float t=poseClock*3+kind;
        W dx=W.Right*(.116f+hit*.058f),dy=Sky*(.147f+hit*.076f);
        W top=p+dy,basePoint=p-dy,left=p-dx+dy*.46f,right=p+dx+dy*.46f;
        FxPanel(top,left,basePoint,right,AlphaFx(WardIron,.86f),AlphaFx(SteelFlash,.39f+hit*.44f));
        FxLine(left,top,.017f,SteelFlash,.75f); FxLine(top,right,.017f,SteelFlash,.84f);
        FxLine(basePoint,left,.019f,SteelFlash,.63f); FxLine(right,basePoint,.02f,SteelFlash,.84f);
        FxLine(basePoint,top,.016f,AshFlash,.35f+hit*.51f);
        for(int i=0;i<3;i++)
        {
            float u=t+Tau*i/3;
            W ray=dx*Cos(u)+dy*Sin(u);
            FxLine(p+ray,p+ray*(1.58f+hit),.014f,SteelFlash,.37f+.28f*Cos(u*4)+hit);
        }
        FxStar(top,.029f+.042f*hit,AshFlash,.48f+.28f*Sin(2*t)+hit);
    }
}

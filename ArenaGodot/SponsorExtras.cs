using Godot;
using static System.MathF;
using V=Godot.Vector3;
using Part=Gladiator.MeshPart;

// Stand-in models for the ten newer goods. Plain shapes in the same palette,
// to be replaced by proper models later.
public partial class SponsorHand
{
    const uint Scarlet=0xa52d22, GoldLeaf=0x02e3af63, Paper=0xd6c39d, Petal=0xd4577a, Leaf=0x4f7a3a;

    static ArrayMesh Banner()
    {
        var p=new Part();
        Bar(p,P(-120,-300,0),P(-120,320,0),22,22,Wood,7);
        // The cloth hangs clear of the pole on two rings and ripples in the wind.
        V Cloth(int i,float k)
        {
            float x=-90+66*i, z=26*Sin(i*1.35f)*Min(1,i*.5f), top=300-10*i, low=88-6*i;
            return P(x,top+(low-top)*k,z);
        }
        for(int i=0;i<5;i++)
        {
            p.Quad(Cloth(i,0),Cloth(i+1,0),Cloth(i+1,.5f),Cloth(i,.5f),Scarlet);
            p.Quad(Cloth(i,.5f),Cloth(i+1,.5f),Cloth(i+1,1),Cloth(i,1),i%2==0?Scarlet:0x942820);
        }
        // Swallow tails.
        p.Tri(Cloth(5,0),P(340,232,-14),Cloth(5,.5f),0x942820);
        p.Tri(Cloth(5,.5f),P(330,70,-14),Cloth(5,1),0x942820);
        Bar(p,P(-120,286,0),P(-84,286,0),9,9,GoldLeaf,5);
        Bar(p,P(-120,104,0),P(-84,104,0),9,9,GoldLeaf,5);
        Ball(p,P(-120,335,0),34,34,34,GoldLeaf);
        return p.Bake();
    }
    static ArrayMesh Crown()
    {
        var p=new Part();
        Bar(p,P(0,-120,0),P(0,10,0),200,210,GoldLeaf,12);
        for(int i=0;i<6;i++)
        {
            float a=i*Tau/6;
            Bar(p,P(Cos(a)*200,0,Sin(a)*200),P(Cos(a)*215,190,Sin(a)*215),55,4,GoldLeaf,5);
            Ball(p,P(Cos(a)*205,-55,Sin(a)*205),30,30,30,i%2==0?Blood:Sky);
        }
        return p.Bake();
    }
    static ArrayMesh Poster()
    {
        var p=new Part();
        p.Box(P(0,0,0),P(360,480,18),Paper);
        p.Box(P(0,60,12),P(200,200,8),Ash);
        p.Box(P(0,-130,12),P(260,40,8),Blood);
        Ball(p,P(0,215,14),26,26,14,Steel);
        return p.Bake();
    }
    static ArrayMesh Grapple()
    {
        var p=new Part();
        Bar(p,P(0,-300,0),P(0,120,0),20,20,Rope,6);
        for(int i=0;i<3;i++)
        {
            float a=i*Tau/3;
            V mid=P(Cos(a)*170,200,Sin(a)*170), tip=P(Cos(a)*230,40,Sin(a)*230);
            Bar(p,P(0,120,0),mid,28,24,Steel,6);
            Bar(p,mid,tip,24,3,Steel,6);
        }
        Ball(p,P(0,120,0),50,50,50,Steel);
        return p.Bake();
    }
    static ArrayMesh Die()
    {
        var p=new Part();
        p.Box(P(0,0,0),P(300,300,300),Bone);
        foreach(var d in new[]{P(0,0,152),P(-80,80,152),P(80,-80,152),P(152,60,60),P(152,-60,-60),P(0,152,0)})
            Ball(p,d,30,30,30,Oil);
        return p.Bake();
    }
    static ArrayMesh CageKey()
    {
        var p=new Part();
        Bar(p,P(0,-260,0),P(0,120,0),26,26,Steel,7);
        for(int i=0;i<10;i++)
        {
            float a=i*Tau/10,b=(i+1)*Tau/10;
            Bar(p,P(Cos(a)*110,230+Sin(a)*110,0),P(Cos(b)*110,230+Sin(b)*110,0),26,26,Steel,5);
        }
        p.Box(P(60,-220,0),P(110,36,30),Steel);
        p.Box(P(50,-140,0),P(90,36,30),Steel);
        return p.Bake();
    }
    static ArrayMesh Lever()
    {
        var p=new Part();
        p.Box(P(0,-200,0),P(320,120,220),DarkWood);
        Bar(p,P(0,-160,0),P(120,240,0),26,22,Steel,7);
        Ball(p,P(120,260,0),60,60,60,Blood);
        for(int i=-1;i<=1;i++)Bar(p,P(i*110,-140,90),P(i*110,-40,90),30,2,Steel,5);
        return p.Bake();
    }
    static ArrayMesh Whistle()
    {
        var p=new Part();
        Bar(p,P(-260,0,0),P(240,60,0),40,150,Bone,10);
        Bar(p,P(240,60,0),P(270,62,0),156,150,Brass,10);
        Bar(p,P(-300,-6,0),P(-250,0,0),30,42,Brass,8);
        return p.Bake();
    }
    static ArrayMesh Fan()
    {
        var p=new Part();
        for(int i=0;i<7;i++)
        {
            float a=(i-3)*.3f+PI/2, b=(i-2)*.3f+PI/2;
            p.Tri(P(0,-250,0),P(Cos(a)*420,-250+Sin(a)*520,0),P(Cos(b)*420,-250+Sin(b)*520,0),i%2==0?Paper:Scarlet);
            Bar(p,P(0,-250,0),P(Cos(a)*420,-250+Sin(a)*520,6),10,6,DarkWood,4);
        }
        Ball(p,P(0,-250,0),36,36,36,Brass);
        return p.Bake();
    }
    static ArrayMesh Bouquet()
    {
        var p=new Part();
        Bar(p,P(0,-300,0),P(0,40,0),40,110,Paper,8);
        for(int i=0;i<6;i++)
        {
            float a=i*Tau/6;
            Ball(p,P(Cos(a)*110,130,Sin(a)*110),80,70,80,i%2==0?Petal:Blood);
            Ball(p,P(Cos(a+.5f)*150,60,Sin(a+.5f)*150),50,30,50,Leaf);
        }
        Ball(p,P(0,190,0),90,80,90,Glow);
        return p.Bake();
    }
}

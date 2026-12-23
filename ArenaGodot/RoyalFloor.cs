using Godot;
using System;
using System.Collections.Generic;
using NV=System.Numerics.Vector2;
using V3=Godot.Vector3;

public partial class Stage
{
    MeshInstance3D royalFloor,royalCliffs;
    readonly List<(MeshInstance3D Mesh,V3 Center)> rimSlabs=new();
    float lastScale=1;
    bool falling;
    // Reuse one broken rim for both collapses. Unlike the masonry generator
    // this consumes no randomness, and the pose can be restored at any tick.
    void BuildRim()
    {
        var mat=new StandardMaterial3D {
            VertexColorUseAsAlbedo=true,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled
        };
        ShaderMaterial paint=null;
        const int count=44;
        V3 Point(int n,float radius)
        {
            float t=Mathf.Tau*n/count;
            return new(MathF.Cos(t)*Battle.ArenaBounds.X*radius,0,MathF.Sin(t)*Battle.ArenaBounds.Y*radius);
        }
        for(int i=0;i<count;i++)
        {
            var stone=new Batch();
            var center=(Point(i,.95f)+Point(i+1,.95f))*.5f;
            var a=Point(i,1)-center;var b=Point(i+1,1)-center;
            var c=Point(i+1,.9f)-center;var d=Point(i,.9f)-center;
            var depth=V3.Down*(.24f+.071f*((i*13)%7));
            stone.Quad(a,b,c,d,Shade(Tint(0x927967),.56f+.065f*((i*7)%9)));
            stone.Quad(a,b,b+depth,a+depth,Tint(0x46362e));
            stone.Quad(c,d,d+depth,c+depth,Tint(0x352924));
            stone.Quad(b,c,c+depth,b+depth,Tint(0x615042));
            stone.Quad(d,a,a+depth,d+depth,Tint(0x2c2421));
            MeshInstance3D mesh;
            if(HeroModels.Enabled)
            {
                var s=new Sculpt{Rays=12}; float k=.56f+.065f*((i*7)%9); uint hex=(uint)(0x92*k)<<16|(uint)(0x79*k)<<8|(uint)(0x67*k);
                Vector2 F(V3 p)=>new(p.X,p.Z);
                s.Prism(new[]{F(a),F(b),F(c),F(d)},0,-depth.Y,new Sculpt.Mat(hex,0,.1f,0,0,0x352924),.03f,0,new Basis(V3.Right,V3.Back,V3.Down));
                mesh=Place("RimSlab"+i,s.Finish(),paint??=HeroModels.Finish(),V3.Zero);
            }
            else mesh=stone.Draw(this,"RimSlab"+i,mat);
            rimSlabs.Add((mesh,center));
        }
    }
    public void SetRoyalFloor(float scale,int tick)
    {
        if(lastScale!=scale)
        {
            royalFloor.Scale=royalCliffs.Scale=new(scale,1,scale);
            lastScale=scale;
        }
        int elapsed=tick>=960?tick-960:tick-480;
        if(elapsed<0 || elapsed>56)
        {
            if(falling)foreach(var slab in rimSlabs)slab.Mesh.Visible=false;
            falling=false;
            return;
        }
        if(rimSlabs.Count==0)BuildRim();
        falling=true;
        for(int i=0;i<rimSlabs.Count;i++)
        {
            var (mesh,center)=rimSlabs[i];
            float t=Math.Max(0,elapsed-((i*7)%8))/60f;
            mesh.Visible=t<.8f;
            float radius=scale+.1f;
            mesh.Scale=new(radius,1,radius);
            mesh.Position=center*(radius+.053f*t)+V3.Down*(11*t*t+.007f);
            mesh.Rotation=new((i%2==0?1:-1)*t*1.55f,t*.36f,t*(i%5-2));
        }
    }
}

public partial class Game
{
    void DrawRoyalFloor()
    {
        if(phase!=Phase.Fight || match.Royal!=6)return;
        int tick=match.CurrentTick;
        int left=(tick<480?480:960)-tick;
        if(left<=0 || left>120)return;
        float radius=match.FloorScale-.1f;
        NV Edge(int i,float r)
        {
            float t=Mathf.Tau*i/128f;
            return new NV(MathF.Cos(t),MathF.Sin(t))*Battle.ArenaBounds*r;
        }
        var warning=new Color(new Color("f46943"),.82f+.17f*MathF.Sin(tick*.43f));
        for(int i=0;i<128;i++)
        {
            var a=Screen(Edge(i,radius),.026f);
            var b=Screen(Edge(i+1,radius),.026f);
            if(a.Y<60 || a.Y>Shelf-14 || b.Y<60 || b.Y>Shelf-14)continue;
            pen.DrawLine(a,b,warning,3);
            if(i%3==0)
            {
                var c=Screen(Edge(i+1,match.FloorScale),.025f);
                if(c.Y>60 && c.Y<Shelf-14)pen.DrawLine(a,c,new Color(warning,.5f),2);
            }
        }
        var tag=Screen(Edge(32,radius),.4f);
        float x=Math.Clamp(tag.X,170,1430),y=Math.Clamp(tag.Y,150,590);
        Slab(new(x-97,y-19,194,38),new Color("210e0bef"),7);
        Text($"붕괴까지 {MathF.Ceiling(left/6f)*.1f:F1}초",x,y,20,new Color("ffae77"));
    }
}

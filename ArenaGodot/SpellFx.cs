using Godot;
using System;
using System.Collections.Generic;
using W=Godot.Vector3;
using static System.MathF;

// Buffers behind the combat effects. Shapes are handed to HeroArt/Spell.gdshader,
// which paints strokes, smoke, shockwaves and arcs instead of flat triangles.
public partial class Game
{
    sealed class FxBuffer
    {
        W[] at=new W[4096]; Color[] tint=new Color[4096]; Vector2[] uv=new Vector2[4096],uv2=new Vector2[4096]; W[] normal;
        readonly Godot.Collections.Array arrays=new(); readonly ArrayMesh mesh; readonly bool solid; public int Count;
        public FxBuffer(ArrayMesh mesh,bool solid){ this.mesh=mesh; this.solid=solid; if(solid) normal=new W[4096]; arrays.Resize((int)Mesh.ArrayType.Max); }
        public void Add(W p,Color c,Vector2 a,Vector2 b,W n=default)
        {
            if(Count==at.Length)
            {
                int size=Count*2; Array.Resize(ref at,size); Array.Resize(ref tint,size); Array.Resize(ref uv,size); Array.Resize(ref uv2,size); if(solid) Array.Resize(ref normal,size);
            }
            at[Count]=p; tint[Count]=c; uv[Count]=a; uv2[Count]=b; if(solid) normal[Count]=n; Count++;
        }
        public void Upload(Material paint)
        {
            mesh.ClearSurfaces(); if(Count==0) return;
            arrays[(int)Mesh.ArrayType.Vertex]=at.AsSpan(0,Count); arrays[(int)Mesh.ArrayType.Color]=tint.AsSpan(0,Count);
            arrays[(int)Mesh.ArrayType.TexUV]=uv.AsSpan(0,Count); arrays[(int)Mesh.ArrayType.TexUV2]=uv2.AsSpan(0,Count);
            if(solid) arrays[(int)Mesh.ArrayType.Normal]=normal.AsSpan(0,Count);
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays); mesh.SurfaceSetMaterial(0,paint); Count=0;
        }
    }
    FxBuffer spellBuffer,solidBuffer;
    static float SeedFx(W p)=>FracFx(Sin(p.X*12.99f+p.Y*4.1f+p.Z*78.23f)*43.7f);

    void FxShape(W a,W b,W c,W d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud,Color ca,Color cb,Color cc,Color cd,float kind,float seed)
    {
        var k=new Vector2(kind,seed);
        spellBuffer.Add(a,ca,ua,k); spellBuffer.Add(b,cb,ub,k); spellBuffer.Add(c,cc,uc,k);
        spellBuffer.Add(a,ca,ua,k); spellBuffer.Add(c,cc,uc,k); spellBuffer.Add(d,cd,ud,k);
    }
    /// <summary>A square turned to the lens: 2 bead or orb, 3 smoke, 6 star.</summary>
    void FxSprite(W p,float rx,float ry,Color c,float kind,float seed)
    {
        W x=cam.GlobalBasis.X*rx,y=cam.GlobalBasis.Y*ry;
        FxShape(p-x-y,p+x-y,p+x+y,p-x+y,new(-1,-1),new(1,-1),new(1,1),new(-1,1),c,c,c,c,kind,seed);
    }
    /// <summary>Hand-placed diamonds in the older effects become beads, orbs or billows.</summary>
    bool SpriteFx(W a,W b,W c,W d,Color from,Color to)
    {
        W ac=c-a,bd=b-d;
        if(Abs(ac.Y)>.001f || Abs(ac.Z)>.001f || Abs(bd.X)>.001f || Abs(bd.Z)>.001f || ((a+c)-(b+d)).LengthSquared()>.0001f) return false;
        float rx=Abs(ac.X)*.5f,ry=Abs(bd.Y)*.5f; if(rx<.0005f) return true;
        W p=(a+c)*.5f; bool smoke=rx>.135f; float grow=smoke?1.3f:Max(from.R,Max(from.G,from.B))>.75f?1.25f:.72f;
        // The offset keeps a billow's texture steady while it drifts.
        FxSprite(p,rx*grow,ry*grow,AlphaFx(from.Lerp(to,.25f),Max(from.A,to.A)),smoke?3:2,smoke?FracFx(spellBuffer.Count/6*.618f):0);
        return true;
    }

    /// <summary>A shock ring that faces the lens.</summary>
    void FxHalo(W p,float radius,float width,Color c,float alpha)
    {
        W x=cam.GlobalBasis.X,y=cam.GlobalBasis.Y,last=x; Color q=AlphaFx(c,alpha); float inner=Max(0,radius-width);
        for(int i=1;i<=20;i++)
        {
            W n=x*Cos(Tau*i/20)+y*Sin(Tau*i/20);
            FxShape(p+last*radius,p+n*radius,p+n*inner,p+last*inner,new(i-1,0),new(i,0),new(i,1),new(i-1,1),q,q,q,q,4,.7f); last=n;
        }
    }

    // ---- real weapon trails -------------------------------------------------
    struct TrailPoint { public W Tip,Heel; public float Time; }
    readonly List<TrailPoint>[] weaponPaths=new List<TrailPoint>[16];
    /// <summary>The steel itself leaves the arc: a ribbon between tip and heel over the last moments.</summary>
    void WeaponTrail(Fighter f,int id,Transform3D grip,float dt)
    {
        var path=weaponPaths[id]??=new(); var edge=WeaponEdges[f.Kind]; const float life=.24f;
        grip=grip.ScaledLocal(W.One*1.42f); W tip=grip*edge[^1],heel=grip*edge[0]; if(f.Kind is 1 or 6){ tip=grip*edge[edge.Length/2]; heel=grip*new W(0,edge[edge.Length/2].Y,0); }
        if(path.Count>0 && (path[^1].Tip.DistanceSquaredTo(tip)>9f || fxClock<path[^1].Time)) path.Clear();
        path.Add(new TrailPoint{Tip=tip,Heel=heel,Time=fxClock}); while(path.Count>0 && fxClock-path[0].Time>life) path.RemoveAt(0);
        if(path.Count<3 || dt<=0) return;
        float span=path[^1].Time-path[0].Time,speed=0; for(int i=1;i<path.Count;i++) speed+=path[i].Tip.DistanceTo(path[i-1].Tip); speed/=Max(.02f,span);
        float power=ClampFx((speed-3.2f)/3.4f); if(power<=0) return;
        Color c=f.Fire?HotFlash:f.Kind switch{0=>new Color("e6c6ff"),1=>GoldFlash,2=>new Color("a8f0e4"),3=>new Color("dcea9a"),4=>new Color("ff8a70"),5=>new Color("bcdcff"),6=>new Color("ff9a5a"),_=>MoonFlash};
        TrailPoint At(int i)=>path[Math.Clamp(i,0,path.Count-1)]; const int sub=4; W lt=default,lh=default; float lu=0;
        static W Spline(W a,W b,W c,W d,float t)=>.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-3*c+d-a)*t*t*t);
        for(int i=0;i<path.Count-1;i++) for(int s=i==0?0:1;s<=sub;s++)
        {
            float t=s/(float)sub; W q=Spline(At(i-1).Tip,At(i).Tip,At(i+1).Tip,At(i+2).Tip,t),h=Spline(At(i-1).Heel,At(i).Heel,At(i+1).Heel,At(i+2).Heel,t);
            float age=fxClock-Mathf.Lerp(At(i).Time,At(i+1).Time,t),u=MathF.Pow(ClampFx(1-age/life),1.15f);
            if(i+s>0) FxShape(lt,q,h,lh,new(lu*2,0),new(u*2,0),new(u*2,1),new(lu*2,1),AlphaFx(c,lu*power),AlphaFx(c,u*power),AlphaFx(c,u*power*.8f),AlphaFx(c,lu*power*.8f),5,id*.37f);
            lt=q; lh=h; lu=u;
        }
    }
}

using Godot;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector3;

/// <summary>Animated flames for candles, torches and lanterns: one mesh of upright cards.</summary>
public static class HeroFlames
{
    static ShaderMaterial paint;
    public static MeshInstance3D Make(IReadOnlyList<(V foot,float tall)> fires)
    {
        var p=new List<V>(); var n=new List<Vector2>(); var uv=new List<Vector2>(); var ix=new List<int>();
        foreach(var(foot,tall) in fires)
        {
            int k=p.Count; float seed=Mathf.PosMod(foot.X*3.7f+foot.Z*1.9f+foot.Y,1);
            foreach(var c in new Vector2[]{new(-1,0),new(1,0),new(1,1),new(-1,1)}){ p.Add(foot); n.Add(new(tall,seed)); uv.Add(c); }
            ix.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        var a=new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex]=p.ToArray(); a[(int)Mesh.ArrayType.TexUV2]=n.ToArray(); a[(int)Mesh.ArrayType.TexUV]=uv.ToArray(); a[(int)Mesh.ArrayType.Index]=ix.ToArray();
        var mesh=new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a);
        var box=new Aabb(p[0],V.Zero); foreach(var(foot,tall) in fires) box=box.Expand(foot-new V(tall,tall*.2f,tall)).Expand(foot+new V(tall,tall*1.2f,tall));
        mesh.CustomAabb=box; paint??=new ShaderMaterial{Shader=GD.Load<Shader>("res://HeroArt/Flame.gdshader")};
        return new MeshInstance3D{Name="Flames",Mesh=mesh,MaterialOverride=paint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
    }
}

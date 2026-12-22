using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// Every fighter is a body (outfit and shape), a head, the class weapon, a cloak and
// whatever grows on the back. The pieces are sculpted in code (Hero*.cs), thinned, given
// levels of detail and saved under HeroArt/Baked by --hero-bake. The game only loads them.
public static class HeroModels
{
    public static bool Enabled=!OS.GetCmdlineUserArgs().Contains("--old-models");
    const string Folder="res://HeroArt/Baked/";
    static readonly Dictionary<string,Dictionary<string,Mesh>> cache=new();

    // Dyes and hides of the eight classes.
    static readonly uint[] Dye={0x7a2f62,0xa01a2c,0x1f7480,0x6f7030,0xb82c20,0x2c4c88,0xa8231f,0x5f2f74};
    static readonly uint[] Kin={0x4a4356,0xc98762,0xd8b896,0x8b9141,0xc4622c,0xc3b698,0x71893f,0x89808d};

    /// <summary>The pieces one fighter is assembled from, and how they are tinted.</summary>
    public sealed record Kit(string Body,string Head,string Arms,string Cloak,string Back,uint Skin,uint Cloth,float Hide,float Bulk);

    public static Kit For(int kind,bool human,int lookId)
    {
        var look=lookId>=0?FighterLooks.All[lookId]:null; var top=look?.Top ?? LookTop.Class;
        string outfit=top==LookTop.Class?kind.ToString():top.ToString();
        char shape=look?.Fem==true?HeroBody.Woman:look?.Face==LookFace.Skull || (look==null && kind==5 && !human)?HeroBody.Bones:HeroBody.Man;
        bool one=outfit=="1" && shape!=HeroBody.Bones,six=outfit=="6" && shape!=HeroBody.Woman;
        if(outfit=="1" && shape==HeroBody.Bones) outfit="5"; if(outfit=="6" && shape==HeroBody.Woman) outfit="Leather";
        if(one) shape=HeroBody.Man; if(six) shape=HeroBody.Man;
        float hide=look!=null?look.Face switch{LookFace.Lizard=>2,LookFace.Wolf or LookFace.Bull=>1,LookFace.Skull=>3,_=>0}
            :human?0:kind switch{0 or 4=>1,5=>3,_=>0};
        bool grown=look!=null && (look.Tail!=LookTail.None || look.Wings!=LookWings.None);
        return new($"body-{outfit}-{shape}",look!=null?$"head-look-{lookId}":$"head-class-{kind}{(human?"h":"k")}",$"arms-{kind}",
            look==null || look.Cape?$"cloak-{kind}":null,grown?$"back-{lookId}":null,
            look!=null?look.Skin:human?0xc98a66:Kin[kind],look!=null && look.Cloth!=0?look.Cloth:Dye[kind],hide,one?1.12f:six?1.19f:1);
    }

    static Dictionary<string,Sculpt> Sculpted(string key)
    {
        var s=key.Split('-'); Sculpt Of(int seed,Action<Sculpt> make){ Sculpt.Seed(seed); var m=new Sculpt(); make(m); return m; }
        switch(s[0])
        {
            case "body": return HeroBody.Build(s[1],s[2][0]);
            case "head":
            {
                int id=int.Parse(s[2].TrimEnd('h','k')); bool human=s[2].EndsWith('h');
                var m=s[1]=="look"?HeroHeads.Build(HeadSpec.Of(FighterLooks.All[id]),id):id==1 && human?Of(31,HeroPaladin.Head):id==6 && !human?Of(32,HeroBerserker.Head)
                    :HeroHeads.Build(HeadSpec.Of(id,human),80+id);
                return new(){["Head"]=m};
            }
            case "arms": { var(r,l)=HeroGear.Arms(int.Parse(s[1])); var d=new Dictionary<string,Sculpt>{["RFist"]=r}; if(l!=null) d["LFist"]=l; return d; }
            case "mate": return HeroMate.Build();
            case "beast": return HeroBeasts.Build(s[1]);
            case "cloak": return new(){["Cape"]=s[1]=="1"?Of(33,HeroPaladin.Cape):HeroGear.Cloak(int.Parse(s[1]))};
            case "back": return new(){["Cape"]=HeroGear.Back(FighterLooks.All[int.Parse(s[1])],int.Parse(s[1]))};
        }
        throw new ArgumentException(key);
    }

    /// <summary>Meshes of one piece by bone name: the baked file, or sculpted on the spot while developing.</summary>
    public static Dictionary<string,Mesh> Parts(string key)
    {
        if(key==null) return new();
        if(cache.TryGetValue(key,out var parts)) return parts;
        string file=Folder+key+".res";
        if(ResourceLoader.Exists(file))
        {
            var r=ResourceLoader.Load(file); parts=new();
            foreach(string n in r.GetMetaList()) parts[n]=(Mesh)r.GetMeta(n);
            return cache[key]=parts;
        }
        return Bake(key,()=>Sculpted(key));
    }
    public static Dictionary<string,Mesh> Bake(string key,Func<Dictionary<string,Sculpt>> build)
    {
        if(cache.TryGetValue(key,out var parts)) return parts;
        var clock=System.Diagnostics.Stopwatch.StartNew(); var clay=build();
        cache[key]=parts=clay.Where(p=>p.Value.Triangles>0).ToDictionary(p=>p.Key,p=>(Mesh)p.Value.Finish());
        GD.Print($"{key}: {clay.Values.Sum(p=>p.Triangles)} triangles in {clock.ElapsedMilliseconds} ms");
        return parts;
    }
    /// <summary>A model that depends on the scene's own joints: loaded from disk, or sculpted and,
    /// with --hero-keep, thinned and saved for next time.</summary>
    public static Dictionary<string,Mesh> Stored(string key,int budget,Func<Dictionary<string,Sculpt>> build)
    {
        if(cache.TryGetValue(key,out var parts)) return parts;
        string file=Folder+key+".res"; bool keep=OS.GetCmdlineUserArgs().Contains("--hero-keep");
        if(!keep && ResourceLoader.Exists(file)) return Parts(key);
        parts=Bake(key,build); if(!keep) return parts;
        int full=parts.Values.Sum(m=>((ArrayMesh)m).SurfaceGetArrayIndexLen(0)/3); var store=new Resource();
        foreach(string n in parts.Keys.ToList()){ var m=(ArrayMesh)parts[n]; parts[n]=Thin(m,Math.Max(700,(int)((long)budget*(m.SurfaceGetArrayIndexLen(0)/3)/full))); store.SetMeta(n,parts[n]); }
        GD.Print($"{key} kept: {full} -> {parts.Values.Sum(m=>((ArrayMesh)m).SurfaceGetArrayIndexLen(0)/3)} {ResourceSaver.Save(store,file,ResourceSaver.SaverFlags.Compress)}");
        return parts;
    }
    /// <summary>--clean-look tries the brighter, plainer Warcraft paint without changing the game's own look.</summary>
    public static readonly bool CleanLook=OS.GetCmdlineUserArgs().Contains("--clean-look");
    public static ShaderMaterial Finish(string hero=null)
    {
        var m=new ShaderMaterial{Shader=GD.Load<Shader>("res://HeroArt/Painted.gdshader")}; if(CleanLook) m.SetShaderParameter("clean",1f); return m;
    }
    public static ShaderMaterial Finish(Kit k)
    {
        static Vector3 C(uint c)=>new((c>>16&255)/255f,(c>>8&255)/255f,(c&255)/255f);
        var m=Finish(); m.SetShaderParameter("tone_skin",C(k.Skin)); m.SetShaderParameter("tone_cloth",C(k.Cloth)); m.SetShaderParameter("hide",k.Hide);
        return m;
    }

    // ---- baking -----------------------------------------------------------
    public static List<string> Keys()
    {
        var kits=new List<Kit>();
        for(int k=0;k<8;k++) foreach(bool h in new[]{true,false}) kits.Add(For(k,h,-1));
        for(int i=0;i<FighterLooks.All.Length;i++) foreach(char c in FighterLooks.All[i].Kinds) kits.Add(For(c-'0',false,i));
        return kits.SelectMany(k=>new[]{k.Body,k.Head,k.Arms,k.Cloak,k.Back}).Where(k=>k!=null).Concat(new[]{"beast-Boar","beast-Tiger","beast-Giant","mate-0"}).Distinct().OrderBy(k=>k,StringComparer.Ordinal).ToList();
    }
    public const int HeadBudget=20000;
    public static Sculpt HeadClay(string id)=>Sculpted(char.IsLetter(id[^1])?"head-class-"+id:"head-look-"+id)["Head"];
    static int Budget(string key)=>key.Split('-')[0] switch{"body"=>26000,"head"=>HeadBudget,"arms"=>8000,"cloak"=>4500,"beast"=>30000,"mate"=>14000,_=>9000};

    /// <summary>Thins a sculpt to its share of the budget and adds coarser levels for distance.</summary>
    public static ArrayMesh Thin(ArrayMesh full,int target)
    {
        var a=full.SurfaceGetArrays(0); int count=((int[])a[(int)Mesh.ArrayType.Index]).Length/3;
        var im=new ImporterMesh(); im.AddSurface(Mesh.PrimitiveType.Triangles,a); im.GenerateLods(60,25,new Godot.Collections.Array());
        var levels=new List<(float error,int[] index)>(); for(int i=0;i<im.GetSurfaceLodCount(0);i++) levels.Add((im.GetSurfaceLodSize(0,i),im.GetSurfaceLodIndices(0,i)));
        int first=count<=target?-1:levels.FindIndex(l=>l.index.Length/3<=target*1.6f); if(count>target && first<0) first=levels.Count-1;
        int[] index=first<0?(int[])a[(int)Mesh.ArrayType.Index]:levels[first].index;
        // Keep only the vertices the base level uses; coarser levels are subsets of it.
        var used=new Dictionary<int,int>(); var keep=new List<int>();
        void Use(int[] ix){ foreach(int v in ix) if(used.TryAdd(v,keep.Count)) keep.Add(v); }
        Use(index); var rest=levels.Skip(first+1).ToList(); foreach(var l in rest) Use(l.index);
        T[] Pick<T>(Mesh.ArrayType t,Func<Variant,T[]> cast){ var s=cast(a[(int)t]); return keep.Select(v=>s[v]).ToArray(); }
        var o=new Godot.Collections.Array(); o.Resize((int)Mesh.ArrayType.Max);
        o[(int)Mesh.ArrayType.Vertex]=Pick(Mesh.ArrayType.Vertex,v=>v.AsVector3Array()); o[(int)Mesh.ArrayType.Normal]=Pick(Mesh.ArrayType.Normal,v=>v.AsVector3Array());
        o[(int)Mesh.ArrayType.Color]=Pick(Mesh.ArrayType.Color,v=>v.AsColorArray()); o[(int)Mesh.ArrayType.TexUV]=Pick(Mesh.ArrayType.TexUV,v=>v.AsVector2Array());
        o[(int)Mesh.ArrayType.TexUV2]=Pick(Mesh.ArrayType.TexUV2,v=>v.AsVector2Array()); o[(int)Mesh.ArrayType.Index]=index.Select(v=>used[v]).ToArray();
        var lods=new Godot.Collections.Dictionary(); float gone=first<0?0:levels[first].error;
        foreach(var l in rest) if(l.index.Length>=60*3) lods[Math.Max(.0005f,l.error-gone*.5f)]=l.index.Select(v=>used[v]).ToArray();
        var mesh=new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,o,null,lods); return mesh;
    }
    /// <summary>--hero-bake[=text] sculpts and saves every piece whose name contains the text.</summary>
    public static bool BakeAll()
    {
        var flag=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--hero-bake")); if(flag==null) return false;
        string only=flag.Contains('=')?flag[(flag.IndexOf('=')+1)..]:""; var keys=Keys().Where(k=>only.Split(',').Any(k.Contains)).ToList();
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Folder)); var clock=System.Diagnostics.Stopwatch.StartNew(); long before=0,after=0;
        foreach(var group in keys.Chunk(12))
        {
            var clay=new Dictionary<string,Sculpt>[group.Length];
            Parallel.For(0,group.Length,i=>{ try{ clay[i]=Sculpted(group[i]); } catch(Exception e){ GD.PrintErr(group[i]+": "+e); } });
            for(int i=0;i<group.Length;i++)
            {
                if(clay[i]==null) continue; var file=new Resource(); int full=clay[i].Values.Sum(p=>p.Triangles),thin=0;
                foreach(var(name,m) in clay[i])
                {
                    if(m.Triangles==0) continue; int share=Math.Max(500,(int)((long)Budget(group[i])*m.Triangles/full));
                    var whole=m.Finish(); var box=whole.GetAabb(); if(!(box.Size.Length()<(group[i].StartsWith("beast")?7:4))) GD.PrintErr($"{group[i]} {name}: stray vertex, {box}"); var mesh=Thin(whole,share); thin+=mesh.SurfaceGetArrayIndexLen(0)/3; file.SetMeta(name,mesh);
                }
                var err=ResourceSaver.Save(file,Folder+group[i]+".res",ResourceSaver.SaverFlags.Compress); before+=full; after+=thin;
                GD.Print($"{group[i]}: {full} -> {thin} {(err==Error.Ok?"":err.ToString())}");
            }
        }
        GD.Print($"baked {keys.Count} pieces, {before} -> {after} triangles, {clock.Elapsed.TotalSeconds:0} s"); return true;
    }
}

using Godot;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector3;

// Puts the sculpted pieces of HeroModels on the seventeen-bone rig.
public partial class Gladiator
{
    readonly V[] fit=Enumerable.Repeat(V.One,Count).ToArray();
    // Weapons and whatever grows on the back hang from the fist and cape bones.
    MeshInstance3D[] extras;
    MeshInstance3D portraitBack;

    void Sculpted(Fighter f)
    {
        extras??=new[]{Fist,Fist+SideStride,Cape}.Select(i=>
        {
            var m=new MeshInstance3D{Name=i==Cape?"Back":"Weapon",CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            bones[i].AddChild(m); return m;
        }).ToArray();
        foreach(var e in extras) e.Visible=false;
        if(!HeroModels.Enabled) return;
        var kit=HeroModels.For(kind,human,f.Look);
        painted=HeroModels.Finish(kit);
        var parts=new[]{kit.Body,kit.Head,kit.Cloak}.SelectMany(HeroModels.Parts).ToDictionary(p=>p.Key,p=>p.Value);
        float wide=bulk/kit.Bulk;
        for(int i=0;i<Count;i++)
        {
            bones[i].Mesh=parts.GetValueOrDefault(bones[i].Name);
            bones[i].MaterialOverride=painted;
            fit[i]=i is Head or Fist or Fist+SideStride?V.One:i==Cape?new(Mathf.Lerp(1,wide,.7f),1,1):new(wide,1,Mathf.Lerp(1,wide,i is Chest or Hips or Apron?.75f:1));
        }
        var arms=HeroModels.Parts(kit.Arms); var back=HeroModels.Parts(kit.Back);
        for(int i=0;i<3;i++)
        {
            extras[i].Mesh=i==2?back.GetValueOrDefault("Cape"):arms.GetValueOrDefault(i==0?"RFist":"LFist");
            extras[i].MaterialOverride=painted; extras[i].Visible=extras[i].Mesh!=null;
        }
    }

    // Prisoners keep their own hands but lose the weapons and gain shackles.
    void UnarmSculpted(bool dead)
    {
        extras[0].Visible=extras[1].Visible=false;
        if(dead) return;
        for(int k=0;k<2;k++)
        {
            int side=k*2-1; var m=new MeshPart();
            RoyalCraft.Bar(m,V.Forward*.157f,V.Forward*.068f,.083f,RoyalCraft.Iron,16);
            RoyalCraft.Bar(m,V.Forward*.083f,V.Forward*.068f,.087f,RoyalCraft.Brass,16);
            RoyalCraft.Loop(m,new V(.052f*side,-.072f,-.117f),V.Up*.061f,V.Right*.032f,.011f,RoyalCraft.Steel,8);
            extras[k].Mesh=m.Bake(); extras[k].MaterialOverride=finish; extras[k].Visible=true;
        }
    }

    // Where the sculpted eyes sit, in millimetres about the head pivot.
    static (float,float,float,float) SculptedEyes(LookDef l)=>l.Face switch
    {
        LookFace.Human or LookFace.Orc when l.Fem=>(49,6,144,19),
        LookFace.Human=>(53,8,154,19),
        LookFace.Orc or LookFace.Troll=>(56,6,156,19),
        LookFace.Goblin=>(60,16,150,22),
        LookFace.Wolf=>(60,26,143,18),
        _=>(0,0,0,0)
    };

    ShaderMaterial PortraitPaint()
    {
        var m=(ShaderMaterial)painted.Duplicate(); m.SetShaderParameter("reaction",new V(0,.54f,0)); return m;
    }
    void PortraitExtras()
    {
        if(portraitBack==null) portraitView.AddChild(portraitBack=new MeshInstance3D());
        portraitBack.Visible=painted!=null && extras[2].Visible;
        if(!portraitBack.Visible) return;
        portraitBack.Mesh=extras[2].Mesh; portraitBack.MaterialOverride=PortraitPaint(); portraitBack.Transform=bones[Cape].Transform;
    }
}

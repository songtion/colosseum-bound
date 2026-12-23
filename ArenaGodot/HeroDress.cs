using Godot;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector3;

// Puts the sculpted pieces of HeroModels on the seventeen-bone rig.
public partial class Gladiator
{
    // Read from the far seat: broad shoulders, thick arms, big hands and bigger weapons.
    const float Broad=1.17f,Hefty=1.24f,Palm=1.03f,Arms=1.20f;
    readonly V[] fit=Enumerable.Repeat(V.One,Count).ToArray();
    // Weapons and whatever grows on the back hang from the fist and cape bones.
    MeshInstance3D[] extras;
    MeshInstance3D portraitBack;
    // Hair, beard and headgear of a head put together from parts (HeroMix.cs).
    MeshInstance3D[] headPieces,portraitPieces;
    HeroMix.Head mix;

    void Sculpted(Fighter f)
    {
        extras??=new[]{Fist,Fist+SideStride,Cape}.Select(i=>
        {
            var m=new MeshInstance3D{Name=i==Cape?"Back":"Weapon",CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            bones[i].AddChild(m); return m;
        }).ToArray();
        hands??=new[]{Fist,Fist+SideStride}.Select(i=>
        {
            var m=new MeshInstance3D{Name="Hand",CastShadow=GeometryInstance3D.ShadowCastingSetting.Off}; bones[i].AddChild(m); return m;
        }).ToArray();
        headPieces??=new[]{"Hair","Beard","Headgear"}.Select(n=>
        {
            var m=new MeshInstance3D{Name=n,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off}; bones[Head].AddChild(m); return m;
        }).ToArray();
        foreach(var e in extras.Concat(headPieces).Concat(hands)) e.Visible=false;
        if(!HeroModels.Enabled) return;
        var kit=HeroModels.For(kind,human,f.Look);
        mix=HeroMix.Of(f); painted=HeroModels.Finish(kit,mix);
        var parts=new[]{kit.Body,mix?.Face ?? kit.Head,kit.Cloak}.SelectMany(HeroModels.Parts).ToDictionary(p=>p.Key,p=>p.Value);
        float wide=bulk/kit.Bulk;
        for(int i=0;i<Count;i++)
        {
            bones[i].Mesh=i is Fist or Fist+SideStride?null:parts.GetValueOrDefault(bones[i].Name);
            bones[i].MaterialOverride=painted;
            var own=i is Head or Fist or Fist+SideStride?V.One:i==Cape?new(Mathf.Lerp(1,wide,.7f),1,1):new(wide,1,Mathf.Lerp(1,wide,i is Chest or Hips or Apron?.75f:1));
            fit[i]=own*(i switch{ Chest=>new V(Broad,1.03f,1.12f),Head=>V.One*1.09f,Cape=>new V(1.10f,1,1),Hips or Apron=>new V(1.06f,1,1.05f),
                Arm or Forearm or Arm+SideStride or Forearm+SideStride=>new V(Hefty,1,Hefty),Fist or Fist+SideStride=>V.One*Palm,Boot or Boot+SideStride=>V.One*1.12f,_=>new V(1.12f,1,1.12f) });
        }
        for(int k=0;k<2;k++)
        {
            fists[k]=parts.GetValueOrDefault(k==0?"RFist":"LFist"); openHands[k]=parts.GetValueOrDefault(k==0?"ROpen":"LOpen");
            hands[k].MaterialOverride=painted; hands[k].Visible=true;
        }
        HandShapes(false,kind is 0 or 3 or 7); cuffed=false; foreach(var e in extras.Take(2)) e.Basis=Basis.Identity;
        if(mix!=null) for(int i=0;i<3;i++)
        {
            headPieces[i].Mesh=HeroModels.Parts(i==0?mix.Hair:i==1?mix.Beard:mix.Wear).GetValueOrDefault("Head");
            headPieces[i].MaterialOverride=painted; headPieces[i].Visible=headPieces[i].Mesh!=null;
        }
        var arms=HeroModels.Parts(kit.Arms); var back=HeroModels.Parts(kit.Back);
        for(int i=0;i<3;i++)
        {
            extras[i].Mesh=i==2?back.GetValueOrDefault("Cape"):arms.GetValueOrDefault(i==0?"RFist":"LFist");
            extras[i].MaterialOverride=painted; extras[i].Visible=extras[i].Mesh!=null; extras[i].Scale=V.One*(i==2?1:Arms/Palm);
        }
    }

    // Prisoners keep their own hands but lose the weapons and gain shackles.
    void UnarmSculpted(bool dead)
    {
        extras[0].Visible=extras[1].Visible=false; HandShapes(dead,dead); cuffed=!dead;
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
    (float,float,float,float) SculptedEyes(LookDef l)
    {
        if(mix!=null && HeroMix.Eye(mix.Face)*1000 is {X:>0} e) return (e.X-2,e.Y,e.Z,18);
        return l.Face switch{LookFace.Goblin=>(53,-1.5f,131,18),LookFace.Orc or LookFace.Troll=>(49,-10,136,17),LookFace.Wolf=>(53,7,125,16),_=>(0,0,0,0)};
    }

    ShaderMaterial PortraitPaint()
    {
        var m=(ShaderMaterial)painted.Duplicate(); m.SetShaderParameter("reaction",new V(0,.54f,0)); return m;
    }
    void PortraitExtras()
    {
        if(portraitBack==null)
        {
            portraitView.AddChild(portraitBack=new MeshInstance3D()); portraitPieces=new MeshInstance3D[3];
            for(int i=0;i<3;i++) portraitView.AddChild(portraitPieces[i]=new MeshInstance3D());
        }
        for(int i=0;i<3;i++)
        {
            var p=portraitPieces[i]; p.Visible=painted!=null && headPieces[i].Visible; if(!p.Visible) continue;
            p.Mesh=headPieces[i].Mesh; p.MaterialOverride=PortraitPaint(); p.Transform=bones[Head].Transform;
        }
        portraitBack.Visible=painted!=null && extras[2].Visible;
        if(!portraitBack.Visible) return;
        portraitBack.Mesh=extras[2].Mesh; portraitBack.MaterialOverride=PortraitPaint(); portraitBack.Transform=bones[Cape].Transform;
    }
}

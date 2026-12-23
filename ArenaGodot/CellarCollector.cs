using Godot;
using V=Godot.Vector3;

// Swaps the collector's meshes for the sculpted ones. They are saved in his resting pose:
// after moving his joints in Cellar.cs run the cellar once with --hero-keep. The nodes stay the
// same, so the execution, the finger cut and the salute move him as before.
public partial class Cellar
{
    void DressKeeper()
    {
        if(!HeroModels.Enabled) return;
        var origin=new V(0,0,-4.76f);
        var parts=HeroModels.Stored("Collector",280000,()=>HeroCollector.Build(shoulders,elbows,wrists,origin));
        var paint=HeroModels.Finish("Collector");
        // Lit by the desk candles, the lamp overhead and the red seal behind him.
        paint.SetShaderParameter("cellar",1f);
        void Wear(MeshInstance3D node,string part){ node.Mesh=parts[part]; node.MaterialOverride=paint; }
        Wear(keeper,"Body");
        for(int n=0;n<2;n++){ Wear(uppers[n],"Upper"+n); Wear(lowers[n],"Lower"+n); Wear(hands[n],"Hand"+n); }
    }
    void DressCleaver()
    {
        if(!HeroModels.Enabled) return;
        var parts=HeroModels.Stored("Cleaver",60000,()=>HeroCollector.Cleaver(wrists[0])); cleaver.Mesh=parts["Cleaver"];
        var paint=HeroModels.Finish("Collector"); paint.SetShaderParameter("cellar",1f); cleaver.MaterialOverride=paint;
        for(int n=0;n<2;n++) cleaver.AddChild(clutch[n]=new MeshInstance3D{Name="Clutch"+n,Mesh=parts["Clutch"+n],MaterialOverride=paint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    // The hand on the cleaver (0 right, 1 left) keeps its own size and turns round the haft until its
    // wrist looks back along the arm. Returns the wrist, where the forearm has to end.
    readonly MeshInstance3D[] clutch=new MeshInstance3D[2];
    V Grasp(int n,Basis blade,V grip,V from)
    {
        if(clutch[n]==null) return grip;
        for(int k=0;k<2;k++) clutch[k].Visible=k==n;
        float size=1.62f/blade.X.Length(); V heel=blade.Inverse()*(from-grip); heel.Y=0; heel=(heel.Normalized()+V.Left*.9f).Normalized(); V mid=V.Up*-.045f;
        clutch[n].Transform=new(new Basis(V.Up.Cross(-heel),V.Up,-heel).Scaled(V.One*size),wrists[0]+mid);
        return grip+blade*(mid+heel*(.175f*size));
    }
}

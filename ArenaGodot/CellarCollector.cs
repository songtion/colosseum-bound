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
        var parts=HeroModels.Stored("Collector",150000,()=>HeroCollector.Build(shoulders,elbows,wrists,origin));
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
        cleaver.Mesh=HeroModels.Stored("Cleaver",40000,()=>HeroCollector.Cleaver(wrists[0]))["Cleaver"];
        var paint=HeroModels.Finish("Collector"); paint.SetShaderParameter("cellar",1f); cleaver.MaterialOverride=paint;
    }
}

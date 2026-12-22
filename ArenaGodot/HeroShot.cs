using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Opt-in model review: --hero-shot=<folder> photographs the sculpted fighter
// beside the current one, saves PNGs and quits. Normal sessions never touch this.
public partial class Game
{
    string heroShot;
    int heroFrame, heroStep=-1;
    readonly List<(string name,Action<int> pose)> heroShots=new();
    Gladiator heroNew, heroOld;
    readonly List<Node3D> heroMates=new();
    readonly List<Gladiator> heroCrowd=new();

    // --frames prints the pace of every second: average, and the slowest frame.
    readonly bool frameLog=OS.GetCmdlineUserArgs().Contains("--frames");
    double frameSum, frameWorst; int frameCount;
    void LogFrames(double delta)
    {
        frameSum+=delta; frameCount++; frameWorst=Math.Max(frameWorst,delta); if(frameSum<1) return;
        GD.Print($"FRAMES {phase} {frameCount/frameSum:0} fps, worst {frameWorst*1000:0} ms, cpu {Performance.GetMonitor(Performance.Monitor.TimeProcess)*1000:0.0} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)/1000}k tris, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws");
        frameSum=frameWorst=0; frameCount=0;
    }

    bool InitHeroShot()
    {
        var flag=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--hero-shot="));
        if(flag==null) return false;
        heroShot=flag[12..];
        System.IO.Directory.CreateDirectory(heroShot);
        Visible=false;
        foreach(var a in actors) a.Show(false);
        if(OS.GetCmdlineUserArgs().Contains("--hero=collector")){ CollectorShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=class")){ RosterShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=heads")){ HeadShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=beasts")){ BeastShots(); return true; }
        var battle=new Battle(7);
        // --hero=6 picks the orc berserker, --hero=collector the lender, otherwise the paladin.
        int who=OS.GetCmdlineUserArgs().Contains("--hero=6")?6:1;
        float tall=who==6?1.12f:1;
        var f=battle.Fighters.Find(x=>x.Kind==who);
        f.Look=-1; f.Species=who==6?"오크":"인간";
        arena.AddChild(heroOld=new Gladiator{Name="Before"});
        HeroModels.Enabled=false; heroOld.Build(f);
        arena.AddChild(heroNew=new Gladiator{Name="After"});
        HeroModels.Enabled=true; heroNew.Build(f);
        HeroModels.Enabled=false;
        foreach(var other in battle.Fighters.Where(x=>x.Kind!=who))
        {
            var g=new Gladiator{Name="Rival"+other.Kind};
            arena.AddChild(g); g.Build(other); heroCrowd.Add(g);
        }

        void Eye(Vector3 from,Vector3 at,float fov){ cam.Position=from*tall; cam.Fov=fov; cam.LookAt(at*tall); }
        void Alone(){ heroOld.Visible=false; heroNew.Visible=true; heroNew.Position=Vector3.Zero; foreach(var g in heroCrowd) g.Visible=false; }
        void Stand(Gladiator g,float heading)=>g.Pose(1.1f,0,heading,0,0,0,0,0,0,false,false);
        void Turn(string name,float heading)=>heroShots.Add((name,_=>{ Alone(); Eye(new(0,1.75f,7.6f),new(0,1.06f,0),22); Stand(heroNew,heading); }));
        Turn("front",.42f); Turn("side",-1.1f); Turn("back",2.75f);
        heroShots.Add(("face",_=>{ Alone(); Eye(new(.12f,1.86f,3.3f),new(0,1.66f,0),20); Stand(heroNew,.3f); }));
        heroShots.Add(("compare",_=>
        {
            Alone(); heroOld.Visible=true;
            heroOld.Position=new(-1.05f,0,0); heroNew.Position=new(1.05f,0,0);
            Eye(new(0,1.75f,8.4f),new(0,1.0f,0),24); Stand(heroOld,.42f); Stand(heroNew,.42f);
        }));
        heroShots.Add(("arena",_=>
        {
            Alone(); Eye(new(0,5.6f,12.5f),new(0,.4f,0),29);
            Stand(heroNew,.5f);
            for(int i=0;i<heroCrowd.Count;i++)
            {
                float a=Mathf.Tau*(i+.5f)/heroCrowd.Count;
                var p=new Vector3(MathF.Sin(a)*4f,0,MathF.Cos(a)*2.5f);
                heroCrowd[i].Visible=true; heroCrowd[i].Position=p;
                Stand(heroCrowd[i],MathF.Atan2(-p.X,-p.Z)*.55f);
            }
        }));
        heroShots.Add(("strike",i=>
        {
            Alone(); Eye(new(2.6f,1.5f,6.9f),new(0,1.2f,.2f),27);
            if(i==0) heroNew.React("heavy");
            heroNew.Pose(1.1f,i==0?0:.052f,.55f,0,0,0,0,0,0,false,false);
        }));
        // The rig holds long blades flat, so weapons are shown from above.
        heroShots.Add(("weapon",_=>{ Alone(); heroNew.React("none"); Eye(new(-.5f,5.4f,4.6f),new(-.3f,1.15f,.3f),22); Stand(heroNew,.1f); }));
        if(who==6 && OS.GetCmdlineUserArgs().Contains("--film")) InitFilm();
        return true;
    }

    // Every class on its own, human and kin; --hero=looks=3,17,40 shows chosen looks instead.
    void RosterShots()
    {
        HeroModels.Enabled=true; var battle=new Battle(7); var pick=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--looks="));
        var cast=pick!=null?pick[8..].Split(',').Select(int.Parse).Select(i=>(kind:FighterLooks.All[i].Kinds[^1]-'0',human:false,look:i)).ToList()
            :Enumerable.Range(0,16).Select(i=>(kind:i/2,human:i%2==0,look:-1)).ToList();
        if(OS.GetCmdlineUserArgs().Contains("--moves")){ MoveShots(battle); return; }
        var four=Enumerable.Range(0,4).Select(_=>{ var g=new Gladiator(); arena.AddChild(g); return g; }).ToArray();
        for(int page=0;page*4<cast.Count;page++) foreach(string view in new[]{"front","back","face"})
        {
            int p=page; string v=view;
            heroShots.Add(($"{v}{p}",i=>
            {
                cam.Position=v=="face"?new(0,1.72f,4.4f):new(0,1.75f,9.2f); cam.Fov=v=="face"?22:21; cam.LookAt(new(0,v=="face"?1.55f:1.02f,0));
                for(int k=0;k<4;k++)
                {
                    four[k].Visible=p*4+k<cast.Count; if(!four[k].Visible) continue; var c=cast[p*4+k];
                    if(i==0){ var f=battle.Fighters.Find(x=>x.Kind==c.kind); f.Look=c.look; f.Species=c.look>=0?FighterLooks.All[c.look].Species:c.human?"인간":"오크"; four[k].Build(f); }
                    four[k].Position=new((k-1.5f)*(v=="face"?.72f:1.5f),0,0); if(v=="face") four[k].Position-=Vector3.Up*(four[k].Scale.Y-1)*1.6f;
                    four[k].Pose(1.1f,0,v=="back"?2.7f:v=="face"?.3f:k%2==0?.45f:-.2f,0,0,0,0,0,0,false,false);
                }
            }));
        }
    }
    /// <summary>--hero=heads --looks=3,1h,7k : freshly sculpted heads close up (a number is a look, h/k a class).</summary>
    void HeadShots()
    {
        var ids=OS.GetCmdlineUserArgs().First(a=>a.StartsWith("--looks="))[8..].Split(','); var row=new Node3D(); arena.AddChild(row); var heads=new List<Node3D>();
        var clay=new Sculpt[ids.Length]; System.Threading.Tasks.Parallel.For(0,ids.Length,i=>clay[i]=HeroModels.HeadClay(ids[i]));
        for(int i=0;i<ids.Length;i++)
        {
            bool look=int.TryParse(ids[i],out int n); int id=look?n:ids[i][0]-'0'; bool human=ids[i].EndsWith('h');
            var g=new MeshInstance3D{Mesh=HeroModels.Thin(clay[i].Finish(),HeroModels.HeadBudget),MaterialOverride=HeroModels.Finish(HeroModels.For(look?FighterLooks.All[id].Kinds[^1]-'0':id,human,look?id:-1))};
            row.AddChild(g); heads.Add(g);
        }
        foreach(var(view,turn) in new[]{("front",0f),("turn",.62f),("side",1.5f)}) heroShots.Add(("head-"+view,_=>
        {
            cam.Fov=6.6f; cam.Position=new(0,1.76f,6); cam.LookAt(new(0,1.70f,0));
            for(int i=0;i<heads.Count;i++){ heads[i].Position=new((i-(heads.Count-1)*.5f)*.42f,1.72f,0); heads[i].Rotation=new(0,turn,0); }
        }));
    }
    void BeastShots()
    {
        HeroModels.Enabled=true;
        foreach(string view in new[]{"front","back"}) heroShots.Add(("mate-"+view,_=>
        {
            if(heroMates.Count==0) for(int i=0;i<4;i++){ var g=HeroMate.Figure(i+1,Hue(i+1)); arena.AddChild(g); g.Position=new((i-1.5f)*1.1f,0,0); heroMates.Add(g); }
            foreach(var g in heroMates) g.Rotation=new(0,view=="front"?Mathf.Pi+.35f:.35f,0);
            cam.Fov=22; cam.Position=new(0,1.7f,7); cam.LookAt(new(0,1,0));
        }));
        foreach(BeastKind kind in new[]{BeastKind.Boar,BeastKind.Tiger,BeastKind.Giant}) foreach(string view in new[]{"front","side","face"})
        {
            var k=kind; string v=view;
            heroShots.Add(($"{k}-{v}",_=>
            {
                if(!beastRigs.TryGetValue(k,out var rig)) beastRigs[k]=rig=BuildBeast(k);
                foreach(var g in heroMates) g.Visible=false;
                foreach(var r in beastRigs.Values) r.Root.Visible=r==rig;
                float t=k==BeastKind.Giant?2.4f:1; rig.Root.Rotation=new(0,v=="side"?-1.35f:.5f,0);
                for(int i=0;i<rig.Legs.Length;i++) rig.Legs[i].Rotation=new((i%2==0?1:-1)*.3f,0,0);
                if(rig.Arms.Length>0) rig.Arms[1].Rotation=new(-.7f,0,0);
                var at=new Vector3(0,k==BeastKind.Giant?v=="face"?3.3f:1.95f:v=="face"?1f:.8f,v=="face"?.5f:0);
                cam.Fov=24; cam.Position=at+new Vector3(0,.5f,v=="face"?k==BeastKind.Giant?5.2f:3.4f:6.4f*(t>1?1.8f:1)); cam.LookAt(at);
            }));
        }
    }
    // One contact sheet row per class: a plain attack, frame by frame.
    void MoveShots(Battle battle)
    {
        string clipName=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--clip="))?[7..] ?? "";
        for(int kind=0;kind<8;kind++) for(int cell=0;cell<8;cell++)
        {
            int k=kind,c=cell; heroShots.Add(($"move{k}{c}",i=>
            {
                if(i==0 && c==0 && k==0) arena.AddChild(heroNew=new Gladiator());
                if(i==0 && c==0){ var f=battle.Fighters.Find(x=>x.Kind==k); f.Look=-1; f.Species=k%2==0?"인간":"오크"; heroNew.Build(f); if(clipName!="") heroNew.React(clipName); }
                cam.Position=new(4.6f,1.5f,4.2f); cam.Fov=30; cam.LookAt(new(0,1.05f,.25f));
                // Eight cells of eight drawn frames: .55 s of windup, then .3 s of swing.
                float now=(c*8+i)*(.95f/64f),dt=.95f/64f; bool art=clipName!="";
                heroNew.Pose(now,dt,.3f,art && clipName=="walk"?1:0,art?0:now<.55f?1-now/.55f:0,art?0:now<.55f?0:Math.Max(0,1-(now-.55f)/.3f),0,0,clipName=="die"?now/.95f:0,false,false);
            }));
        }
    }
    void CollectorShots()
    {
        arena.Visible=false;
        Cellar Hall(bool sculpted){ HeroModels.Enabled=sculpted; var c=new Cellar(); AddChild(c); HeroModels.Enabled=false; return c; }
        Cellar was=Hall(false),now=Hall(true);
        void Shot(string name,Cellar c,Vector3 from,Vector3 at,float fov,Action<Cellar> act=null)=>heroShots.Add((name,_=>
        {
            was.Visible=c==was; now.Visible=c==now; HeroModels.Enabled=c==now;
            cam.Position=from; cam.Fov=fov; cam.LookAt(at); act?.Invoke(c);
        }));
        // The loan scene's own camera, before and after.
        Vector3 desk=new(0,1.51f,-2.12f),him=new(0,1.64f,-4.6f);
        Shot("before",was,desk,him,58); Shot("after",now,desk,him,58);
        Shot("face",now,new(.32f,1.95f,-2.7f),new(0,2.13f,-4.1f),32);
        Shot("hands",now,new(.1f,2.0f,-2.35f),new(0,1.25f,-3.75f),44);
        Shot("side",now,new(-1.9f,1.95f,-2.9f),new(.05f,1.75f,-4.4f),42);
        Shot("hall",now,new(.7f,1.66f,.6f),new(0,1.7f,-4.6f),62);
        Shot("salute",now,desk,him,58,c=>c.SaluteFirstSeat(1.8f));
        Shot("execute",now,desk,him,58,c=>c.Execution(cam,2.02f));
    }

    void StepHeroShot()
    {
        if(film.Count>0){ StepFilm(); return; }
        const int hold=8;
        int i=heroFrame++%hold;
        if(i==0)
        {
            if(heroStep>=0)
            {
                RenderingServer.ForceDraw(false);
                using var image=GetViewport().GetTexture().GetImage();
                image.SavePng(System.IO.Path.Combine(heroShot,heroShots[heroStep].name+".png"));
            }
            if(++heroStep>=heroShots.Count){ GetTree().Quit(); return; }
        }
        heroShots[heroStep].pose(i);
    }
}

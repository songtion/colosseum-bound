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
        if(OS.GetCmdlineUserArgs().Contains("--hero=skills")){ SkillShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=hands")){ HandShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=held")){ HeldShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=heads")){ HeadShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=beasts")){ BeastShots(); return true; }
        if(OS.GetCmdlineUserArgs().Contains("--hero=royal")){ RoyalShots(); return true; }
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
        HeroHeads.Bare=OS.GetCmdlineUserArgs().Contains("--bare"); var clay=new Sculpt[ids.Length]; System.Threading.Tasks.Parallel.For(0,ids.Length,i=>{ if(ids[i].Contains(':') || ids[i].StartsWith("face")) return; clay[i]=HeroModels.HeadClay(ids[i]); if(OS.GetCmdlineUserArgs().Contains("--quick")) clay[i].Rays=18; });
        for(int i=0;i<ids.Length;i++)
        {
            if(ids[i].StartsWith("face"))
            {
                // Named parts on the first one's skull, e.g. face-m-03+hair-m-Quiff.
                var w=ids[i].Split('+'); var f=HeroFaces.Roll(w[0].Split('-')[1],int.Parse(w[0].Split('-')[2])); var node=new Node3D(); GD.Print($"{ids[i]} {f.Head}");
                var skin=HeroModels.Finish(HeroModels.For(0,true,-1),new("","","","",i%2==0?0x6a3a1cu:0xc89a5au,i%3==0?0x3f7fc0u:0x7a4a26u,false,f.Head.Broad,f.Head.Fore));
                foreach(string part in w) foreach(var piece in HeroModels.Parts(part).Values) node.AddChild(new MeshInstance3D{Mesh=piece,MaterialOverride=skin});
                row.AddChild(node); heads.Add(node); continue;
            }
            if(ids[i].Contains(':'))
            {
                // look:lot, a head drawn by HeroMix from the baked parts.
                var w=ids[i].Split(':'); var h=HeroMix.Draw(w[0],int.Parse(w[1])); bool one=int.TryParse(w[0],out int l); var node=new Node3D(); if(h==null){ GD.Print(ids[i]+": not mixed"); row.AddChild(node); heads.Add(node); continue; }
                var skin=HeroModels.Finish(HeroModels.For(one?FighterLooks.All[l].Kinds[^1]-'0':w[0][0]-'0',w[0].EndsWith('h'),one?l:-1),h); GD.Print($"{ids[i]} {h}");
                foreach(string part in new[]{h.Face,h.Hair,h.Beard,h.Wear}) foreach(var piece in HeroModels.Parts(part).Values) node.AddChild(new MeshInstance3D{Mesh=piece,MaterialOverride=skin});
                row.AddChild(node); heads.Add(node); continue;
            }
            bool look=int.TryParse(ids[i],out int n); int id=look?n:ids[i][0]-'0'; bool human=ids[i].EndsWith('h');
            var g=new MeshInstance3D{Mesh=HeroModels.Thin(clay[i].Finish(),HeroModels.HeadBudget),MaterialOverride=HeroModels.Finish(HeroModels.For(look?FighterLooks.All[id].Kinds[^1]-'0':id,human,look?id:-1))};
            row.AddChild(g); heads.Add(g);
        }
        foreach(var(view,turn) in new[]{("front",0f),("turn",.62f),("side",1.5f),("back",2.6f)}) heroShots.Add(("head-"+view,_=>
        {
            // Up to three heads fill the frame; more shrink to one row of five, then two.
            int rows=heads.Count>5?2:1,cols=(heads.Count+rows-1)/rows; float tall=Math.Max(rows*.62f,cols*.43f*9/16f); cam.Fov=heads.Count<=3?6.6f:2*Mathf.RadToDeg(MathF.Atan(tall*.5f/6)); cam.Position=new(0,1.74f,6); cam.LookAt(new(0,1.68f,0));
            for(int i=0;i<heads.Count;i++){ heads[i].Position=new((i%cols-(cols-1)*.5f)*.43f,1.72f+(rows==1?0:i<cols?.30f:-.31f),0); heads[i].Rotation=new(0,turn,0); }
        }));
    }
    /// <summary>--hero=hands : freshly sculpted hands close up, right and left, closed on a haft and open.
    /// --hero=hands --poses [--clip=...] : both hands of every class on the rig, with the wrists measured.</summary>
    void HandShots()
    {
        HeroModels.Enabled=true;
        if(OS.GetCmdlineUserArgs().Contains("--poses")){ HandPoses(); return; }
        var clay=new[]{new Sculpt(),new Sculpt(),new Sculpt(),new Sculpt()}; var skin=new Sculpt.Mat(0x808080,0,.3f,0,0,0,0,1); var nail=new Sculpt.Mat(0x5e564e,0,.5f,0,0,0,0,1);
        bool bony=OS.GetCmdlineUserArgs().Contains("--bony"),mail=OS.GetCmdlineUserArgs().Contains("--mail"),mage=OS.GetCmdlineUserArgs().Contains("--mage"); float curl=mage?.62f:1,spread=mage?1.5f:1;
        var steel=new Sculpt.Mat(0x7f8896,1,.6f,0,3,0x636a7c); var dark=new Sculpt.Mat(0x4d4d5e,1,.4f,0,3); var gold=new Sculpt.Mat(0xdb9c36,1,.8f,0,0,0,0xf0bd58); var hide=new Sculpt.Mat(0x3b2a28,0,.28f,0,2);
        for(int i=0;i<4;i++)
        {
            int s=i%2*2-1; var m=clay[i];
            if(bony){ if(i<2) HeroHands.BoneFist(m,s,skin); else HeroHands.BoneOpen(m,s,skin,1,curl,spread); }
            else if(i<2){ HeroHands.Fist(m,s,mail?hide:skin,mail?null:nail); if(mail) HeroHands.Gauntlet(m,s,steel,dark,gold); }
            else HeroHands.Open(m,s,mail?hide:skin,mail?null:nail,1,1,null,curl,spread);
            if(i<2) m.Sweep(new[]{new Vector3(0,-.16f,0),new Vector3(0,.24f,0)},new[]{.033f,.033f},hide,12);
        }
        var paint=HeroModels.Finish(HeroModels.For(0,true,-1)); var row=clay.Select(m=>{ var g=new MeshInstance3D{Mesh=HeroModels.Thin(m.Finish(),2600),MaterialOverride=paint}; arena.AddChild(g); return g; }).ToArray();
        foreach(var(view,turn,tip) in new[]{("ahead",0f,.25f),("inside",-1.2f,.2f),("outside",1.2f,.2f),("above",.2f,1.2f)}) heroShots.Add(("hand-"+view,_=>
        {
            cam.Fov=9; cam.Position=new(0,1.6f,6); cam.LookAt(new(0,1.6f,0));
            for(int i=0;i<4;i++){ row[i].Position=new((i-1.5f)*.42f,1.6f,0); float t=turn*(i%2==0?-1:1); row[i].Basis=new Basis(Vector3.Right,tip)*new Basis(Vector3.Up,t); }
        }));
    }
    /// <summary>--hero=held [--items=0,1] : the player's own hand with every gift, winding up, letting go and laid on a desk.</summary>
    void HeldShots()
    {
        HeroModels.Enabled=true; var pick=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--items="))?[8..].Split(',').Select(int.Parse).ToArray() ?? Enumerable.Range(0,Run.ItemMode.Length).ToArray(); float fov=cam.Fov;
        void Stage(){ cam.Fov=fov; cam.Position=new(0,3.4f,11); cam.LookAt(new(0,.6f,0)); }
        foreach(int item in pick) heroShots.Add(($"item{item:00}",_=>{ Stage(); hand.SetMissing(0); hand.ShowItem(item,0,0,.02f,fov); }));
        foreach(var(name,charge,toss) in new[]{("wind",1f,0f),("let1",1f,.12f),("let2",1f,.35f),("let3",1f,.7f)}) heroShots.Add((name,_=>{ Stage(); hand.ShowItem(1,charge,toss,.02f,fov); }));
        foreach(int gone in new[]{1,2,4}) heroShots.Add(("lost"+gone,_=>{ Stage(); cam.Fov=fov; hand.SetMissing(gone); hand.ShowItem(1,0,0,.02f,fov); }));
        SponsorHand laid=null;
        void Lay(int gone,float cut,Vector3 from)
        {
            hand.Visible=false; if(laid==null){ laid=new SponsorHand(); arena.AddChild(laid); laid.LayOnDesk(); var top=new MeshInstance3D{Name="Desk",Mesh=new BoxMesh{Size=new(3,.1f,3)},MaterialOverride=new StandardMaterial3D{AlbedoColor=new(.32f,.22f,.15f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded},Position=new(0,2.95f,0)}; arena.AddChild(top); }
            Vector3 Map(Vector3 v)=>Vector3.Forward*SponsorHand.Fwd.Dot(v)+Vector3.Down*SponsorHand.Palm.Dot(v)+Vector3.Left*SponsorHand.Thumbward.Dot(v);
            laid.Transform=new(new Basis(Map(Vector3.Right),Map(Vector3.Up),Map(Vector3.Back)).Scaled(Vector3.One*2.3f),new(0,3+2.3f*SponsorHand.DeskPlane,0));
            laid.SetMissing(gone+(cut>=0?1:0)); laid.Sever(gone,cut); cam.Fov=24; cam.Position=new Vector3(0,3,-.1f)+from; cam.LookAt(new Vector3(0,3,-.1f));
        }
        heroShots.Add(("desk0",_=>Lay(0,-1,new(0,1.5f,1.1f)))); heroShots.Add(("desk1",_=>Lay(0,-1,new(-1.8f,.35f,-.1f)))); heroShots.Add(("desk2",_=>Lay(0,-1,new(.1f,.3f,-1.8f))));
        heroShots.Add(("desk3",_=>Lay(0,.12f,new(0,1.1f,-1.3f)))); heroShots.Add(("desk4",_=>Lay(0,.9f,new(0,1.5f,1.1f)))); heroShots.Add(("desk5",_=>Lay(2,.9f,new(0,1.5f,1.1f))));
    }
    /// <summary>--hero=skills --clips=leap,kick : all eight classes side by side through each move, eight moments from wind-up to rest.</summary>
    void SkillShots()
    {
        HeroModels.Enabled=true; var battle=new Battle(7); var clips=OS.GetCmdlineUserArgs().First(a=>a.StartsWith("--clips="))[8..].Split(',');
        var eight=Enumerable.Range(0,8).Select(k=>{ var g=new Gladiator(); arena.AddChild(g); var f=battle.Fighters.Find(x=>x.Kind==k); f.Look=-1; f.Species=k%2==0?"인간":"오크"; g.Build(f); return g; }).ToArray();
        foreach(string clip in clips) for(int cell=0;cell<8;cell++)
        {
            int c=cell; string name=clip; heroShots.Add(($"skill-{clip}-{c}",i=>
            {
                cam.Fov=15; cam.Position=new(0,4.6f,33); cam.LookAt(new(0,1.55f,0));
                for(int k=0;k<8;k++)
                {
                    var g=eight[k]; g.Position=new((k-3.5f)*1.92f,0,0); if(i==0 && c==0) g.React(name=="walk"?"none":name,1,.8f);
                    float strike=g.ClipStrike,length=Math.Max(.3f,g.ClipLength),before=strike>0?.42f:0,span=before+(strike>0?length*(1-strike)*1.3f+.07f:length)*.93f,dt=span/64,now=(c*8+i)*dt; g.Pose(now,dt,.85f,name=="walk"?1:0,before>0?Math.Max(0,1-now/before):0,0,0,0,0,false,false);
                }
            }));
        }
    }
    void HandPoses()
    {
        var battle=new Battle(7); string clip=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--clip="))?[7..] ?? "idle"; bool walk=clip=="walk",still=clip=="idle";
        var eight=Enumerable.Range(0,8).Select(k=>{ var g=new Gladiator(); arena.AddChild(g); var f=battle.Fighters.Find(x=>x.Kind==k); f.Look=-1; f.Species=k%2==0?"인간":"오크"; g.Build(f); return g; }).ToArray();
        if(OS.GetCmdlineUserArgs().Contains("--audit"))
        {
            // Every class through every move: how often and how far a wrist bends past sixty degrees.
            foreach(string act in "idle walk swing leap flip dash bash blink roar launch kick throw stomp skycall backflip whirl flurry jabs kneel heavy thrust cast riposte spin parry guard roll backstep stagger".Split(' '))
            {
                string line="";
                for(int k=0;k<8;k++)
                {
                    var g=eight[k]; g.React(act is "idle" or "walk" or "swing"?"none":act,1,.8f); float worst=0,at=0; int hand=0,bad=0; const int steps=60;
                    for(int i=0;i<steps;i++)
                    {
                        float dt=1.1f/steps,now=i*dt; bool sw=act=="swing"; g.Pose(now,dt,0,act=="walk"?1:0,sw&&now<.55f?1-now/.55f:0,sw&&now>=.55f?Math.Max(0,1-(now-.55f)/.3f):0,0,0,0,false,false);
                        var w=g.WristStrain(); for(int h=0;h<2;h++){ if(w[h].bend>60) bad++; if(w[h].bend>worst){ worst=w[h].bend; at=now; hand=h; } }
                    }
                    line+=$" | {k}{(hand==0?"R":"L")} {worst:0}@{at:0.00} {bad*100/(steps*2)}%";
                }
                GD.Print($"{act}{line}");
            }
        }
        for(int cell=0;cell<(still?1:4);cell++) foreach(string view in new[]{"front","side"})
        {
            int c=cell; string v=view; heroShots.Add(($"hands-{clip}-{c}{v}",i=>
            {
                cam.Fov=15; cam.Position=new(0,1.9f,14); cam.LookAt(new(0,1.55f,0));
                for(int k=0;k<8;k++)
                {
                    var g=eight[k]; g.Position=new((k%4-1.5f)*1.55f,k<4?1.42f:-.28f,0); if(i==0) g.React(still || walk?"none":clip,1,.8f);
                    float goal=still?0:(c+.5f)/4*1.05f; int steps=8; float dt=still?0:goal/steps; float turn=v=="front"?.25f:k%2==0?-1.0f:1.0f;
                    g.Pose(still?1.1f:(i+1)*dt,dt,turn,walk?1:0,0,0,0,0,0,false,false);
                    if(i==7 && v=="front"){ var w=g.WristStrain(); GD.Print($"{clip} {c} class {k}: right bend {w[0].bend:0} roll {w[0].roll:0}, left bend {w[1].bend:0} roll {w[1].roll:0}"); }
                }
            }));
        }
    }
    /// <summary>--hero=beasts --moves : each animal through walking, striking, being hit and dying.</summary>
    void BeastMoveShots()
    {
        foreach(BeastKind kind in new[]{BeastKind.Boar,BeastKind.Tiger,BeastKind.Giant}) foreach(string act in new[]{"idle","walk","strike","hit","die"}) for(int cell=0;cell<8;cell++)
        {
            var k=kind; int c=cell; string a=act;
            heroShots.Add(($"{k}-{a}{c}",i=>
            {
                if(!beastRigs.TryGetValue(k,out var rig)) beastRigs[k]=rig=BuildBeast(k); foreach(var r in beastRigs.Values) r.Root.Visible=r==rig;
                float full=k==BeastKind.Boar?.5f:k==BeastKind.Tiger?.24f:.75f,span=a switch{"strike"=>k==BeastKind.Boar?1.8f:full+.7f,"walk"=>k==BeastKind.Giant?1.45f:.7f,"die"=>1.1f,"hit"=>.5f,_=>2.4f},dt=span/64,t=(c*8+i)*dt;
                if(c==0 && i==0){ rig.Phase=rig.Stride=rig.Hurt=rig.HurtSpeed=rig.LastFlash=rig.Spin=rig.Death=0; rig.SinceDash=9; rig.Dashing=false; if(a=="hit") rig.Flash=.12f; }
                var m=new Beast{Kind=k,Hp=a=="die"?0:9}; float speed=a=="walk"?k switch{BeastKind.Boar=>2.3f,BeastKind.Tiger=>3.7f,_=>1.45f}:0;
                if(a=="strike"){ float left=full-t; if(left>0) m.Windup=left; else { m.SinceBlow=-left; if(k==BeastKind.Boar && -left<.55f){ m.Dash=.55f+left; speed=9; } } }
                if(a=="die") rig.Death=t; if(a=="walk") rig.Stride=1;
                MoveBeast(rig,m,dt,speed*dt,0,9,t+1); rig.Flash-=dt; rig.Root.Position=Vector3.Zero; rig.Root.Rotation=new(0,.95f,0);
                float tall=k==BeastKind.Giant?2.4f:.95f; cam.Fov=24; cam.Position=new(0,tall+.6f,k==BeastKind.Giant?15:7.4f); cam.LookAt(new(0,tall*.85f,0));
            }));
        }
    }
    // The emperor announcing each of his six rules, and his fists at rest.
    void RoyalShots()
    {
        HeroModels.Enabled=true;
        foreach(var(rule,p) in new[]{(1,.12f),(1,.6f),(2,.47f),(2,.6f),(3,.6f),(4,.6f),(5,.6f),(6,.6f)}) heroShots.Add(($"rule{rule}-{p*100:0}",_=>
        {
            royalBox.Visible=true; royalBox.Pose(1.3f,rule,p,false,-1,false); cam.Fov=24; cam.Position=new(-.2f,1.95f,-5.6f); cam.LookAt(new(-.15f,1.72f,-10.9f));
        }));
    }
    void BeastShots()
    {
        HeroModels.Enabled=true;
        if(OS.GetCmdlineUserArgs().Contains("--moves")){ BeastMoveShots(); return; }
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
        int cells=OS.GetCmdlineUserArgs().Contains("--fine")?24:8;
        for(int kind=0;kind<8;kind++) for(int cell=0;cell<cells;cell++)
        {
            int k=kind,c=cell; heroShots.Add((cells>8?$"move{k}{c:00}":$"move{k}{c}",i=>
            {
                if(i==0 && c==0 && k==0) arena.AddChild(heroNew=new Gladiator());
                if(i==0 && c==0){ var f=battle.Fighters.Find(x=>x.Kind==k); f.Look=-1; f.Species=k%2==0?"인간":"오크"; heroNew.Build(f); if(clipName!="") heroNew.React(clipName); }
                cam.Position=new(4.6f,1.5f,4.2f); cam.Fov=30; cam.LookAt(new(0,1.05f,.25f));
                // Eight cells of eight drawn frames: .55 s of windup, then .3 s of swing.
                float dt=.95f/(cells*8),now=(c*8+i)*dt; bool art=clipName!="";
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

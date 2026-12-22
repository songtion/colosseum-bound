using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=Godot.Vector3;

// Films the trial cleave frame by frame: --hero-shot=<folder> --hero=6 --film.
public partial class Game
{
    const float FilmStep=.03f;
    readonly List<(string name,Action<int> pose)> film=new();
    int filmFrame=-1;

    /// <summary>Slash trail, stone chips, dust and a cracked floor for one blow.</summary>
    sealed class CleaveFx
    {
        readonly Node3D root=new(); readonly ImmediateMesh trail=new(); readonly List<(V a,V b,float t)> path=new();
        readonly List<(MeshInstance3D node,V from,V speed,V spin,float size)> chips=new();
        readonly List<(MeshInstance3D node,ShaderMaterial paint,V from,V drift,float size)> dust=new();
        readonly ShaderMaterial crack; readonly MeshInstance3D floor; readonly Random dice=new(5); V at; bool hit;
        float R(float a,float b)=>a+(b-a)*dice.NextSingle();
        static ShaderMaterial Paint(string code)=>new(){Shader=new Shader{Code="shader_type spatial;\n"+code}};
        public CleaveFx(Node parent)
        {
            parent.AddChild(root);
            root.AddChild(new MeshInstance3D{Mesh=trail,MaterialOverride=Paint("render_mode unshaded,cull_disabled,blend_add,depth_draw_never,fog_disabled;void fragment(){float e=UV.y;ALBEDO=mix(vec3(.75,.16,.03),vec3(1.,.86,.6),pow(e,2.))*COLOR.a*(.95*pow(e,1.1));}")});
            for(int i=0;i<26;i++)
            {
                float s=R(.02f,.065f); uint c=i%3==0?0x9a8c7bu:0x6f655au;
                var node=new MeshInstance3D{Mesh=new BoxMesh{Size=new V(s,s*R(.5f,.9f),s*R(.7f,1.3f))},Visible=false,MaterialOverride=new StandardMaterial3D{AlbedoColor=Sculpt.Hex(c),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}};
                root.AddChild(node); float a=R(0,Tau),fast=R(.7f,2.6f);
                chips.Add((node,V.Zero,new V(Sin(a)*fast,R(2f,5.2f),Cos(a)*fast),new V(R(-9,9),R(-9,9),R(-9,9)),s));
            }
            for(int i=0;i<18;i++)
            {
                var paint=Paint("render_mode unshaded,cull_disabled,depth_draw_never,blend_mix,fog_disabled;uniform float a;uniform float seed;void vertex(){MODELVIEW_MATRIX=VIEW_MATRIX*mat4(INV_VIEW_MATRIX[0]*length(MODEL_MATRIX[0]),INV_VIEW_MATRIX[1]*length(MODEL_MATRIX[1]),INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);}void fragment(){vec2 p=UV*2.-1.;float g=atan(p.y,p.x);float r=length(p)*(1.+.13*sin(g*3.+seed)+.08*sin(g*7.+seed*2.));ALBEDO=mix(vec3(.26,.20,.17),vec3(.60,.50,.40),clamp(.5-p.y*.6,0.,1.));ALPHA=a*smoothstep(1.,.35,r);}");
                paint.SetShaderParameter("seed",i*1.7f);
                var node=new MeshInstance3D{Mesh=new QuadMesh{Size=Vector2.One},Visible=false,MaterialOverride=paint}; root.AddChild(node);
                float a=i*2.4f; dust.Add((node,paint,V.Zero,new V(Sin(a)*R(.8f,1.9f),R(.15f,.6f),Cos(a)*R(.7f,1.5f)),R(.35f,.7f)));
            }
            crack=Paint("render_mode unshaded,cull_disabled,depth_draw_never,blend_mix,fog_disabled;uniform float heat;uniform float grow;void fragment(){ALBEDO=mix(vec3(.03,.02,.02),vec3(1.,.36,.06),heat*(1.-UV.x*.6));ALPHA=step(UV.x,grow)*.92;}");
            var v=new List<V>(); var uv=new List<Vector2>(); var ids=new List<int>();
            void Fork(V p,float a,float len,float w,float from,int depth)
            {
                int n=depth==0?6:3;
                for(int i=0;i<n;i++)
                {
                    float w1=w*(1-(i+1f)/n); V d=new(Sin(a),0,Cos(a)),q=p+d*(len/n),s=new(d.Z,0,-d.X); int k=v.Count;
                    float u0=from+(1-from)*i/n,u1=from+(1-from)*(i+1)/n,w0=w*(1-(float)i/n);
                    v.AddRange(new[]{p-s*w0,p+s*w0,q+s*w1,q-s*w1}); uv.AddRange(new[]{new Vector2(u0,0),new Vector2(u0,1),new Vector2(u1,1),new Vector2(u1,0)});
                    ids.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                    if(depth==0 && i is 1 or 3) Fork(q,a+(dice.Next(2)*2-1)*R(.5f,1f),len*.38f,w1*.7f,u1,1);
                    p=q; a+=R(-.55f,.55f);
                }
            }
            for(int i=0;i<9;i++) Fork(V.Zero,i*Tau/9+R(-.2f,.2f),R(.55f,1.15f),R(.022f,.04f),0,0);
            var arrays=new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=v.ToArray(); arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray(); arrays[(int)Mesh.ArrayType.Index]=ids.ToArray();
            var mesh=new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            root.AddChild(floor=new MeshInstance3D{Mesh=mesh,MaterialOverride=crack,Visible=false});
        }
        public void Clear(){ path.Clear(); trail.ClearSurfaces(); hit=false; floor.Visible=false; foreach(var c in chips) c.node.Visible=false; foreach(var d in dust) d.node.Visible=false; }
        public void Track(Gladiator g,float t){ if(t is >.70f and <=Gladiator.CleaveHit+.001f) path.Add((g.AxePoint(.6f,.0f),g.AxePoint(.6f,.50f),t)); }
        public void Show(Gladiator g,float t)
        {
            trail.ClearSurfaces();
            var live=path.Where(p=>t-p.t<.2f).ToList();
            if(live.Count>1)
            {
                trail.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
                foreach(var p in live)
                {
                    float a=Pow(1-(t-p.t)/.2f,1.2f); trail.SurfaceSetColor(new Color(1,1,1,a));
                    trail.SurfaceSetUV(new Vector2(0,0)); trail.SurfaceAddVertex(p.a); trail.SurfaceSetUV(new Vector2(0,1)); trail.SurfaceAddVertex(p.b);
                }
                trail.SurfaceEnd();
            }
            float s=t-Gladiator.CleaveHit; if(s<0) return;
            if(!hit){ hit=true; at=g.AxePoint(.6f,.47f); at.Y=0; }
            floor.Visible=true; floor.Position=at+V.Up*.012f;
            crack.SetShaderParameter("grow",.25f+Min(1,s/.09f)*.8f); crack.SetShaderParameter("heat",Exp(-s*3.2f));
            foreach(var(node,_,speed,spin,_) in chips)
            {
                V p=at+speed*s+V.Down*(6.5f*s*s); node.Visible=true;
                float land=(speed.Y)/6.5f; if(p.Y<.02f){ p=at+speed*land; p.Y=.02f; }
                node.Position=p; node.Rotation=spin*Min(s,land); 
            }
            foreach(var(node,paint,_,drift,size) in dust)
            {
                float k=1-Exp(-s*3.4f); node.Visible=s<1.15f; node.Position=at+drift*k+V.Up*(.1f+.1f*s);
                node.Scale=V.One*size*(.5f+1.9f*k); paint.SetShaderParameter("a",.62f*Pow(Max(0,1-s/1.15f),1.6f)*Min(1,s/.03f+.4f));
            }
        }
    }

    void InitFilm()
    {
        heroShots.Clear(); foreach(var g in heroCrowd) g.Visible=false;
        heroOld.Visible=false;
        // The old blow is filmed with the new body, so only the motion differs.
        var fighter=new Battle(7).Fighters.Find(x=>x.Kind==6); fighter.Look=-1; fighter.Species="오크";
        HeroModels.Enabled=true; heroOld.Build(fighter); HeroModels.Enabled=false;
        var fx=new CleaveFx(arena);
        const int lead=10,frames=88; const float stop=.075f;
        // Two frames of hit-stop at contact.
        static float Hold(float x)=>x<Gladiator.CleaveHit?x:Max(Gladiator.CleaveHit,x-stop);
        void Blow(int i,float heading,float rate=1)
        {
            float before=(i-1-lead)*FilmStep*rate,time=(i-lead)*FilmStep*rate;
            if(i==0){ fx.Clear(); heroNew.Cleave(0,0,heading); }
            float jar=time>=Gladiator.CleaveHit?Exp(-(time-Gladiator.CleaveHit)*11)*Sin((time-Gladiator.CleaveHit)*95):0;
            const int sub=8;
            for(int k=1;k<=sub;k++)
            {
                float x=Mathf.Lerp(before,time,k/(float)sub);
                heroNew.Cleave(Hold(x),FilmStep*rate/sub,heading,jar);
                if(x<=Gladiator.CleaveHit) fx.Track(heroNew,x);
                else if(before<Gladiator.CleaveHit && k==sub) { heroNew.Cleave(Gladiator.CleaveHit,0.0001f,heading); fx.Track(heroNew,Gladiator.CleaveHit); heroNew.Cleave(Hold(x),0.0001f,heading,jar); }
            }
            fx.Show(heroNew,time);
        }
        V Quake(int i,float rate=1)
        {
            float s=(i-lead)*FilmStep*rate-Gladiator.CleaveHit; if(s<0) return V.Zero;
            float a=.085f*Exp(-s*7); return new V(Sin(s*83)*a*.6f,Cos(s*71)*a,0);
        }
        void Take(string name,int count,Action<int> act){ for(int i=0;i<count;i++){ int k=i; film.Add(($"{name}_{k:000}",_=>act(k))); } }
        Take("new",frames,i=>
        {
            heroNew.Visible=true; heroOld.Visible=false; heroNew.Position=new V(-.35f,0,-.2f);
            Blow(i,.72f); cam.Fov=30; cam.Position=new V(.35f,1.75f,7.9f)+Quake(i); cam.LookAt(new V(.2f,1.36f,0)+Quake(i)*.5f);
        });
        Take("slow",96,i=>
        {
            heroNew.Position=V.Zero; const float rate=.35f; int j=i+10;
            // Enter part-way: the draw, the blow and the settle at a third of the speed.
            float shift=.36f/(FilmStep*rate); int f=(int)(j+shift);
            if(i==0) for(int q=0;q<f;q++) Blow(q,1.25f,rate);
            Blow(f,1.25f,rate); cam.Fov=33; cam.Position=new V(.9f,1.35f,6.9f)+Quake(f,rate); cam.LookAt(new V(.45f,1.36f,0)+Quake(f,rate)*.5f);
        });
        Take("both",frames,i=>
        {
            heroOld.Visible=true; heroOld.Position=new V(-1.75f,0,0); heroNew.Position=new V(1.0f,0,0);
            Blow(i,.72f);
            if(i==0) heroOld.React("none");
            // Both blows land on the same frame.
            if(i==lead+(int)(Gladiator.CleaveHit/FilmStep)-12) heroOld.React("heavy");
            heroOld.Pose(i*FilmStep,i==0?0:FilmStep,.72f,0,0,0,0,0,0,false,false);
            cam.Fov=30; cam.Position=new V(0,1.9f,9.2f)+Quake(i); cam.LookAt(new V(0,1.28f,0)+Quake(i)*.5f);
        });
    }
    void StepFilm()
    {
        if(filmFrame>=0)
        {
            RenderingServer.ForceDraw(false);
            using var image=GetViewport().GetTexture().GetImage();
            image.SaveJpg(System.IO.Path.Combine(heroShot,film[filmFrame].name+".jpg"),.96f);
        }
        if(++filmFrame>=film.Count){ GetTree().Quit(); return; }
        film[filmFrame].pose(filmFrame);
    }
}

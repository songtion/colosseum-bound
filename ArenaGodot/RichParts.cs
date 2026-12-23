using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using V2=Godot.Vector2;

// Gives every prop written with MeshPart (sponsor goods, the hand, the royal box and its
// stations) the fighters' finish: bevelled edges, round tubes, baked shade and paint.
public partial class Gladiator
{
    public sealed partial class MeshPart
    {
        readonly List<Action<Sculpt>> clay=new();
        static readonly Dictionary<uint,Sculpt.Mat> paints=new();
        static Sculpt.Mat Paint(uint c)
        {
            lock(paints)
            {
                if(paints.TryGetValue(c,out var m)) return m;
                bool iron=(c&Iron)!=0,smooth=(c&Smooth)!=0,lit=(c>>24&1)!=0; uint rgb=c&0xffffff;
                float r=(rgb>>16&255)/255f,g=(rgb>>8&255)/255f,b=(rgb&255)/255f,top=Max(r,Max(g,b));
                // Brown stuffs are wood or hide, saturated ones cloth.
                int grain=iron||smooth||lit?0:r>g && g>b && top<.55f?2:top-Min(r,Min(g,b))>.2f?1:0;
                return paints[c]=new(rgb,iron?.88f:0,iron?.55f:smooth?.4f:.14f,lit?1:0,grain);
            }
        }
        void Shape(Action<Sculpt> a){ if(HeroModels.Enabled) clay.Add(a); }
        static void Bevelled(Sculpt s,V center,V size,uint color)
        {
            size=size.Abs(); V h=size*.5f; float small=Min(h.X,Min(h.Y,h.Z)); if(small<.0004f) small=.0004f;
            float b=Min(small*.42f,.022f); var v=new List<V>(); var f=new List<int[]>();
            // Three inset faces meet at each corner.
            int At(int sx,int sy,int sz,int axis)=>((sx>0?1:0)|(sy>0?2:0)|(sz>0?4:0))*3+axis;
            for(int k=0;k<8;k++) for(int axis=0;axis<3;axis++)
            {
                V p=new((k&1)!=0?h.X:-h.X,(k&2)!=0?h.Y:-h.Y,(k&4)!=0?h.Z:-h.Z);
                for(int a=0;a<3;a++) if(a!=axis) p[a]-=Sign(p[a])*b;
                v.Add(center+p);
            }
            foreach(int q in new[]{-1,1})
            {
                f.Add(new[]{At(q,-1,-1,0),At(q,1,-1,0),At(q,1,1,0),At(q,-1,1,0)}); f.Add(new[]{At(-1,q,-1,1),At(1,q,-1,1),At(1,q,1,1),At(-1,q,1,1)}); f.Add(new[]{At(-1,-1,q,2),At(1,-1,q,2),At(1,1,q,2),At(-1,1,q,2)});
                foreach(int w in new[]{-1,1})
                {
                    f.Add(new[]{At(q,w,-1,0),At(q,w,1,0),At(q,w,1,1),At(q,w,-1,1)}); f.Add(new[]{At(q,-1,w,0),At(q,1,w,0),At(q,1,w,2),At(q,-1,w,2)}); f.Add(new[]{At(-1,q,w,1),At(1,q,w,1),At(1,q,w,2),At(-1,q,w,2)});
                    foreach(int z in new[]{-1,1}) f.Add(new[]{At(q,w,z,0),At(q,w,z,1),At(q,w,z,2)});
                }
            }
            s.Emit(v,f,Paint(color),30);
        }
        static void Pipe(Sculpt s,V a,V b,V ax,V az,V bx,V bz,uint color,int sides)
        {
            float ra=Max(ax.Length(),az.Length()),rb=Max(bx.Length(),bz.Length()),len=a.DistanceTo(b); if(len<1e-6f || Max(ra,rb)<1e-6f) return;
            // Coarse counts were a budget; deliberate facets (3 or 4) stay.
            int n=sides<=4 || sides>=24?sides:Max(ra,rb)<.012f?6:Max(ra,rb)<.05f?10:Math.Max(16,sides);
            var v=new List<V>(); var f=new List<int[]>(); V d=(b-a)/len; int rows=0;
            void Row(V c,V x,V z){ for(int i=0;i<n;i++){ float t=Tau*i/n; v.Add(c+x*Cos(t)+z*Sin(t)); } rows++; }
            float ca=Min(ra*.16f,Min(len*.2f,.014f)),cb=Min(rb*.16f,Min(len*.2f,.014f));
            if(ra>.004f){ Row(a,ax*(1-ca/ra),az*(1-ca/ra)); Row(a+d*ca,ax.Lerp(bx,ca/len),az.Lerp(bz,ca/len)); } else Row(a,ax,az);
            if(rb>.004f){ Row(b-d*cb,bx.Lerp(ax,cb/len),bz.Lerp(az,cb/len)); Row(b,bx*(1-cb/rb),bz*(1-cb/rb)); } else Row(b,bx,bz);
            Sculpt.Grid(f,rows,n,false,true); Sculpt.Cap(v,f,0,n); Sculpt.Cap(v,f,(rows-1)*n,n); s.Emit(v,f,Paint(color),sides<=4?20:42);
        }
        static void Ball(Sculpt s,V center,V radii,uint color,int sides,int rings)
        {
            float r=Max(radii.X,Max(radii.Y,radii.Z)); int n=sides<=4?sides:r<.02f?8:r<.06f?12:18,m=rings<=2?rings:r<.02f?5:r<.06f?7:11;
            var rows=new (float,float,float)[m+1]; for(int i=0;i<=m;i++){ float t=PI*i/m; rows[i]=(-Cos(t)*radii.Y,Max(1e-5f,Sin(t)*radii.X),Max(1e-5f,Sin(t)*radii.Z)); }
            s.Lathe(rows,Paint(color),n,2,center,null,sides<=4?20:60);
        }
        /// <summary>A true ring through p+a and p+b, instead of a chain of short bars.</summary>
        public void Hoop(V p,V a,V b,float radius,uint color,int sides,float power=2)
        {
            int n=Math.Max(sides,Max(a.Length(),b.Length()) switch{>.2f=>48,>.09f=>32,>.05f=>22,_=>16}),k=radius<.012f?6:radius<.03f?8:12; var face=a.Cross(b).Normalized();
            V At(float t){ float c=Cos(t),s=Sin(t); return a*(Sign(c)*Pow(Abs(c),2/power))+b*(Sign(s)*Pow(Abs(s),2/power)); }
            Shape(s=>
            {
                var v=new List<V>(); var f=new List<int[]>();
                for(int i=0;i<n;i++)
                {
                    float t=Tau*(i+.5f)/n; var along=(At(t+.02f)-At(t-.02f)).Normalized(); var o=along.Cross(face);
                    for(int j=0;j<k;j++){ float w=Tau*j/k; v.Add(p+At(t)+(o*Cos(w)+face*Sin(w))*radius); }
                }
                Sculpt.Grid(f,n,k,true,true); s.Emit(v,f,Paint(color),60);
            });
            for(int i=0;i<sides;i++)
            {
                V s=p+At(Tau*i/sides),e=p+At(Tau*(i+1)/sides),d=(e-s).Normalized(),x=d.Cross(face).Normalized();
                Sweep(s,e,x*radius,face*radius,x*radius,face*radius,color,5,false);
            }
        }
        /// <summary>A turned solid on a vertical axis, its outline drawn as one curve through the rows.</summary>
        public void Turned(V at,(float y,float r)[] rows,uint color,int sides=18,int steps=0)
        {
            Shape(s=>
            {
                var fine=rows;
                if(steps>0)
                {
                    float G(float t,Func<int,float> g){ var keys=new (float,float)[rows.Length]; for(int i=0;i<rows.Length;i++) keys[i]=(i,g(i)); return Sculpt.Curve(t,keys); }
                    fine=new (float,float)[steps]; for(int i=0;i<steps;i++){ float t=i*(rows.Length-1f)/(steps-1); fine[i]=(G(t,j=>rows[j].y),Max(1e-4f,G(t,j=>rows[j].r))); }
                }
                s.Lathe(fine,Paint(color),Math.Max(sides,56),at,null,34);
            });
            for(int i=1;i<rows.Length;i++) Sweep(at+V.Up*rows[i-1].y,at+V.Up*rows[i].y,V.Right*rows[i-1].r,V.Back*rows[i-1].r,V.Right*rows[i].r,V.Back*rows[i].r,color,sides,false);
        }
        internal static double Spent; internal static int Built, Missed;
        static readonly Dictionary<string,ArrayMesh> made=new();
        const string Folder="res://HeroArt/Baked/Props/";
        // Sculpting a prop takes far longer than drawing it, so finished ones are kept on disk under
        // the print of their plain geometry. A changed or unknown prop is simply sculpted on the spot;
        // running the game with --hero-keep stores every prop it meets.
        string Print()
        {
            var ints=new int[points.Count*4]; int n=0; static int Q(float x)=>(int)MathF.Round(x*1000+.37f);
            for(int i=0;i<points.Count;i++){ var p=points[i]; var c=colors[i]; ints[n++]=Q(p.X); ints[n++]=Q(p.Y); ints[n++]=Q(p.Z); ints[n++]=(int)(c.R*255+.5f)<<16^(int)(c.G*255+.5f)<<8^(int)(c.B*255+.5f)^(int)(c.A*16)<<24; }
            return Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(ints.AsSpan())))[..16];
        }
        ArrayMesh Rich()
        {
            var clock=System.Diagnostics.Stopwatch.StartNew(); string key=Print();
            if(!made.TryGetValue(key,out var mesh))
            {
                string file=Folder+key+".res"; Built++;
                if(ResourceLoader.Exists(file)) mesh=ResourceLoader.Load<ArrayMesh>(file);
                else
                {
                    Missed++; bool keep=Array.IndexOf(OS.GetCmdlineUserArgs(),"--hero-keep")>=0;
                    var s=new Sculpt{TwoSided=true,Rays=keep?40:8}; Sculpt.Seed(7); foreach(var a in clay) a(s);
                    if(s.Triangles>0) mesh=s.Finish();
                    if(keep && mesh!=null){ DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Folder)); ResourceSaver.Save(mesh,file,ResourceSaver.SaverFlags.Compress); }
                }
                made[key]=mesh;
            }
            Spent+=clock.Elapsed.TotalMilliseconds; return mesh;
        }
    }
    /// <summary>The material for anything baked from MeshPart.</summary>
    public static ShaderMaterial PartFinish()=>HeroModels.Enabled?HeroModels.Finish():new ShaderMaterial{Shader=GD.Load<Shader>("res://ActorArt/BlackIron.gdshader")};
}

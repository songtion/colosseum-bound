using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// Code sculpting kit for painted fighters: lofts, bevelled plates, edging,
// tapered locks and blended distance fields, all in metres and in the local
// space of one rig bone (+Y up, +Z the fighter's front). Finish() welds the
// normals, bakes occlusion and edge wear into the vertices and returns a mesh.
public sealed class Sculpt
{
    // Grain: 0 none, 1 cloth, 2 leather, 3 hammered metal, 4 face lost in shadow (cellar only), 5 fur, 6 scales, 7 cape cloth with a woven crest.
    // Slot: 1 skin, 2 cloth, 3 hair and 4 iris are painted round mid grey and tinted by the shader.
    public sealed record Mat(uint Hex,float Metal=0,float Gloss=.1f,float Glow=0,int Grain=0,uint Low=0,uint High=0,int Slot=0,uint Key=0);
    struct Corner { public int P; public V N; }
    readonly List<V> points=new();
    readonly List<Color> tint=new();
    readonly List<Mat> mats=new();
    readonly List<(int a,int b,int c)> tris=new();
    readonly List<V> normals=new();      // three per triangle
    [ThreadStatic] static Random dice;
    public static void Seed(int n)=>dice=new(n);
    public static float Rand(float a,float b)=>a+(b-a)*(dice??=new(8)).NextSingle();
    /// <summary>Loose sheets have no inside: shade them by their clearer face.</summary>
    public bool TwoSided;
    /// <summary>Hair and headgear made for an even skull: the shader widens them to the one that wears them.</summary>
    public bool Fitted;
    /// <summary>Occlusion rays per vertex; small props sculpted at load time use fewer.</summary>
    public int Rays=56;
    public int Triangles=>tris.Count;
    public void Scale(float k,V about){ for(int i=0;i<points.Count;i++) points[i]=about+(points[i]-about)*k; }
    public void Shift(V by){ for(int i=0;i<points.Count;i++) points[i]+=by; }
    /// <summary>Adds another sculpt, turned and moved into place.</summary>
    public void Take(Sculpt o,Basis turn,V at)
    {
        int n=points.Count; points.AddRange(o.points.Select(p=>turn*p+at)); tint.AddRange(o.tint); mats.AddRange(o.mats);
        tris.AddRange(o.tris.Select(t=>(t.a+n,t.b+n,t.c+n))); normals.AddRange(o.normals.Select(v=>turn*v));
    }

    public static V P(float x,float y,float z)=>new(x,y,z);
    public static readonly V X=V.Right,Y=V.Up,Z=V.Back;
    public static float Mix(float a,float b,float t)=>a+(b-a)*t;
    public static float Smooth(float a,float b,float x)
    {
        float t=Math.Clamp((x-a)/(b-a),0,1);
        return t*t*(3-2*t);
    }
    public static float Bell(float x,float w)=>Exp(-(x/w)*(x/w));
    /// <summary>Smooth interpolation through (position,value) keys.</summary>
    public static float Curve(float x,params (float at,float v)[] k)
    {
        x=Math.Clamp(x,k[0].at,k[^1].at);
        int i=0; while(i<k.Length-2 && x>=k[i+1].at) i++;
        float D(int j)=>(k[j+1].v-k[j].v)/(k[j+1].at-k[j].at);
        float M(int j)=>j==0?D(0):j==k.Length-1?D(j-1):(D(j)+D(j-1))*.5f;
        float h=k[i+1].at-k[i].at,t=(x-k[i].at)/h,t2=t*t,t3=t2*t;
        return (2*t3-3*t2+1)*k[i].v+(t3-2*t2+t)*h*M(i)+(-2*t3+3*t2)*k[i+1].v+(t3-t2)*h*M(i+1);
    }
    /// <summary>Superellipse direction: 2 is a circle, higher is boxier.</summary>
    public static V2 Super(float a,float p)
    {
        float s=Sin(a),c=Cos(a);
        return new(Sign(s)*Pow(Abs(s),2/p),Sign(c)*Pow(Abs(c),2/p));
    }
    static float Sign(float x)=>x<0?-1:1;
    public static Basis Turn(V axis,float a)=>new(axis.Normalized(),a);
    public static Color Hex(uint c)=>new((c>>16&255)/255f,(c>>8&255)/255f,(c&255)/255f);
    static float[] Range(int n,bool open=false)=>Enumerable.Range(0,n).Select(i=>i/(float)(open?n:n-1)).ToArray();

    // ---- raw input --------------------------------------------------------
    /// <summary>Add one closed solid. Winding is repaired, normals split at `angle` degrees; `dye` colours the raw points.</summary>
    public void Emit(IReadOnlyList<V> raw,List<int[]> faces,Mat m,float angle=38,Func<V,V,Color,Color> paint=null,float vary=.05f,IReadOnlyList<Color> dye=null)
    {
        // Weld.
        var map=new Dictionary<(int,int,int),int>(); var at=new int[raw.Count]; var p=new List<V>(); var dyed=new List<Color>();
        for(int i=0;i<raw.Count;i++)
        {
            var k=((int)Round(raw[i].X*50000),(int)Round(raw[i].Y*50000),(int)Round(raw[i].Z*50000));
            if(!map.TryGetValue(k,out at[i])){ map[k]=at[i]=p.Count; p.Add(raw[i]); if(dye!=null) dyed.Add(dye[Math.Min(i,dye.Count-1)]); }
        }
        var t=new List<int[]>();
        foreach(var f in faces)
            for(int i=2;i<f.Length;i++)
            {
                int a=at[f[0]],b=at[f[i-1]],c=at[f[i]];
                if(a!=b && b!=c && a!=c) t.Add(new[]{a,b,c});
            }
        // Make neighbouring triangles agree, then turn every island outward.
        var edges=new Dictionary<(int,int),List<int>>();
        for(int i=0;i<t.Count;i++) for(int e=0;e<3;e++)
        {
            int a=t[i][e],b=t[i][(e+1)%3]; var k=(Math.Min(a,b),Math.Max(a,b));
            if(!edges.TryGetValue(k,out var l)) edges[k]=l=new(2);
            l.Add(i);
        }
        var seen=new bool[t.Count]; var queue=new Queue<int>(); var island=new List<int>();
        for(int s=0;s<t.Count;s++)
        {
            if(seen[s]) continue;
            seen[s]=true; queue.Enqueue(s); island.Clear();
            while(queue.TryDequeue(out int i))
            {
                island.Add(i);
                for(int e=0;e<3;e++)
                {
                    int a=t[i][e],b=t[i][(e+1)%3];
                    var l=edges[(Math.Min(a,b),Math.Max(a,b))];
                    if(l.Count!=2) continue;
                    int j=l[0]==i?l[1]:l[0];
                    if(seen[j]) continue;
                    var q=t[j];
                    bool same=(q[0]==a&&q[1]==b)||(q[1]==a&&q[2]==b)||(q[2]==a&&q[0]==b);
                    if(same)(q[1],q[2])=(q[2],q[1]);
                    seen[j]=true; queue.Enqueue(j);
                }
            }
            V mid=V.Zero; foreach(int i in island) mid+=p[t[i][0]]; mid/=island.Count;
            double volume=0;
            foreach(int i in island) volume+=(p[t[i][0]]-mid).Dot((p[t[i][1]]-mid).Cross(p[t[i][2]]-mid));
            if(volume<0) foreach(int i in island)(t[i][1],t[i][2])=(t[i][2],t[i][1]);
        }
        // Normals, split where the surface folds.
        var fn=new V[t.Count]; var round=new List<int>[p.Count];
        for(int i=0;i<p.Count;i++) round[i]=new(6);
        for(int i=0;i<t.Count;i++)
        {
            fn[i]=(p[t[i][1]]-p[t[i][0]]).Cross(p[t[i][2]]-p[t[i][0]]);
            foreach(int v in t[i]) round[v].Add(i);
        }
        float limit=Cos(angle*PI/180);
        int start=points.Count;
        var soft=new V[p.Count];
        for(int i=0;i<p.Count;i++){ foreach(int f in round[i]) soft[i]+=fn[f]; soft[i]=soft[i].Normalized(); }
        var baseColor=Hex(m.Hex); float k0=1+Rand(-vary,vary);
        float lo=p.Min(v=>v.Y),hi=p.Max(v=>v.Y);
        for(int i=0;i<p.Count;i++)
        {
            var c=dye!=null?dyed[i]:baseColor; float h=(p[i].Y-lo)/Max(hi-lo,1e-5f);
            if(m.Low!=0) c=Hex(m.Low).Lerp(c,Smooth(0,.7f,h));
            if(m.High!=0) c=c.Lerp(Hex(m.High),Smooth(.55f,1,h));
            c=new Color(c.R*k0,c.G*k0,c.B*k0);
            if(paint!=null) c=paint(p[i],soft[i],c);
            if(m.Key!=0){ var key=Hex(m.Key); c=new Color(c.R/(2*key.R),c.G/(2*key.G),c.B/(2*key.B)); }
            points.Add(p[i]); tint.Add(c); mats.Add(m);
        }
        for(int i=0;i<t.Count;i++)
        {
            V own=fn[i].Normalized();
            if(fn[i].LengthSquared()<1e-20f) continue;
            tris.Add((start+t[i][0],start+t[i][1],start+t[i][2]));
            foreach(int v in t[i])
            {
                V n=V.Zero;
                foreach(int f in round[v]) if(fn[f].Normalized().Dot(own)>=limit) n+=fn[f];
                normals.Add(n==V.Zero?own:n.Normalized());
            }
        }
    }
    public static void Grid(List<int[]> f,int nu,int nv,bool wrapU,bool wrapV,int origin=0)
    {
        for(int i=0;i<(wrapU?nu:nu-1);i++)
        for(int j=0;j<(wrapV?nv:nv-1);j++)
        {
            int k=(i+1)%nu,l=(j+1)%nv;
            f.Add(new[]{origin+i*nv+j,origin+k*nv+j,origin+k*nv+l,origin+i*nv+l});
        }
    }
    public static void Cap(List<V> v,List<int[]> f,int start,int n)
    {
        V c=V.Zero; for(int i=0;i<n;i++) c+=v[start+i];
        v.Add(c/n);
        for(int i=0;i<n;i++) f.Add(new[]{v.Count-1,start+i,start+(i+1)%n});
    }

    // ---- shapes -----------------------------------------------------------
    /// <summary>Raised strip along a path: the edging on every plate.</summary>
    public void Ribbon(IReadOnlyList<V> path,IReadOnlyList<V> up,float w,float h,Mat m,bool closed=false,Func<float,float> taper=null)
    {
        int n=path.Count; var v=new List<V>(); var f=new List<int[]>();
        (float a,float b)[] prof={(-1,-.35f),(-1,.5f),(-.62f,1),(.62f,1),(1,.5f),(1,-.35f)};
        for(int i=0;i<n;i++)
        {
            V t=(closed?path[(i+1)%n]-path[(i+n-1)%n]:path[Math.Min(i+1,n-1)]-path[Math.Max(i-1,0)]).Normalized();
            V s=t.Cross(up[i]).Normalized(),o=s.Cross(t).Normalized();
            float k=taper?.Invoke(i/(n-1f))??1;
            foreach(var(a,b) in prof) v.Add(path[i]+s*(a*w*.5f*k)+o*(b*h*k));
        }
        Grid(f,n,6,closed,true);
        if(!closed){ Cap(v,f,0,6); Cap(v,f,(n-1)*6,6); }
        Emit(v,f,m,34);
    }
    public delegate V Surface(float u,float v);
    static V Slope(Surface fn,float u,float v)
    {
        const float e=.002f;
        return (fn(u+e,v)-fn(u-e,v)).Cross(fn(u,v+e)-fn(u,v-e)).Normalized();
    }
    /// <summary>A solid plate given by fn(u,v), with edging on the borders named in trims.</summary>
    public void Shell(Surface fn,int nu,int nv,float thick,Mat m,V centre,bool closed=false,string trims="",
        float tw=.03f,float th=.012f,Mat edge=null,float[] us=null,float v0=0,bool inside=false,float[] rows=null,float angle=38)
    {
        us??=Range(nu,closed); nu=us.Length; rows??=Range(nv); nv=rows.Length;
        var vs=rows.Select(t=>Mix(v0,1,t)).ToArray();
        var p=new V[nu,nv]; var n=new V[nu,nv]; float sign=0;
        for(int i=0;i<nu;i++) for(int j=0;j<nv;j++)
        {
            p[i,j]=fn(us[i],vs[j]); n[i,j]=Slope(fn,us[i],vs[j]);
            sign+=(p[i,j]-centre).Dot(n[i,j]);
        }
        if(sign<0) for(int i=0;i<nu;i++) for(int j=0;j<nv;j++) n[i,j]=-n[i,j];
        var v=new List<V>(); var f=new List<int[]>();
        foreach(int side in new[]{0,1})
            for(int i=0;i<nu;i++) for(int j=0;j<nv;j++) v.Add(p[i,j]-n[i,j]*(thick*side));
        int c=nu*nv;
        Grid(f,nu,nv,closed,false); Grid(f,nu,nv,closed,false,c);
        for(int i=0;i<(closed?nu:nu-1);i++) foreach(int j in new[]{0,nv-1})
        { int k=(i+1)%nu; f.Add(new[]{i*nv+j,k*nv+j,c+k*nv+j,c+i*nv+j}); }
        if(!closed) foreach(int i in new[]{0,nu-1}) for(int j=0;j<nv-1;j++)
            f.Add(new[]{i*nv+j,i*nv+j+1,c+i*nv+j+1,c+i*nv+j});
        Emit(v,f,m,angle);
        foreach(var name in trims.Split(' ',StringSplitOptions.RemoveEmptyEntries))
        {
            bool alongU=name[0]=='v'; int last=name[1]=='1'?1:0;
            int count=alongU?nu:nv;
            var path=new V[count]; var up=new V[count];
            for(int i=0;i<count;i++)
            {
                int a=alongU?i:last*(nu-1),b=alongU?last*(nv-1):i;
                path[i]=p[a,b]; up[i]=n[a,b];
            }
            Ribbon(path,up,tw,th,edge??m,alongU && closed);
        }
    }
    /// <summary>Armour plate: a smooth curved sheet with raised edging, sampled finely enough to stay round (cu, cv: how much it bends).</summary>
    public Surface Plate(Surface fn,int cu,int cv,float thick,Mat m,V centre,bool closed=false,string trims="",float tw=.03f,float th=.012f,Mat edge=null,float v0=0)
    { Shell(fn,Math.Max(closed?40:14,cu*5),Math.Max(8,cv*5),thick,m,centre,closed,trims,tw,th,edge,null,v0); return fn; }
    public void Dome(V at,V normal,float r,Mat m,float squash=.6f,int n=10)
    {
        normal=normal.Normalized();
        V x=normal.Cross(P(.31f,.9f,.2f)).Normalized(),y=normal.Cross(x);
        var v=new List<V>(); var f=new List<int[]>();
        (float r,float h)[] rows={(1,-.25f),(1,.1f),(.82f,.55f),(.45f,.9f)};
        foreach(var q in rows) for(int i=0;i<n;i++)
        { float a=i*Tau/n; v.Add(at+r*(q.r*(Cos(a)*x+Sin(a)*y)+q.h*squash*normal)); }
        Grid(f,4,n,false,true);
        v.Add(at+r*squash*normal);
        for(int i=0;i<n;i++) f.Add(new[]{3*n+i,3*n+(i+1)%n,4*n});
        Cap(v,f,0,n);
        Emit(v,f,m,60);
    }
    /// <summary>Tapered tube through a few control points: locks, fingers, straps, horns.</summary>
    public void Sweep(V[] path,float[] radii,Mat m,int n=10,float flat=1,V? up=null,int steps=0,float power=2,float vary=.05f,float angle=50)
    {
        if(radii.Length!=path.Length) radii=Enumerable.Range(0,path.Length).Select(i=>Mix(radii[0],radii[^1],i/(path.Length-1f))).ToArray();
        if(steps>0)
        {
            var keys=path; var rk=radii;
            float Key(int s,Func<int,float> g)=>Curve(s*(keys.Length-1f)/(steps-1),Enumerable.Range(0,keys.Length).Select(i=>((float)i,g(i))).ToArray());
            path=Enumerable.Range(0,steps).Select(s=>P(Key(s,i=>keys[i].X),Key(s,i=>keys[i].Y),Key(s,i=>keys[i].Z))).ToArray();
            radii=Enumerable.Range(0,steps).Select(s=>Max(.0004f,Key(s,i=>rk[i]))).ToArray();
        }
        V u=up??Z; int c=path.Length; var v=new List<V>(); var f=new List<int[]>();
        for(int i=0;i<c;i++)
        {
            V t=(path[Math.Min(i+1,c-1)]-path[Math.Max(i-1,0)]).Normalized(),s=t.Cross(u);
            if(s.Length()<.05f) s=t.Cross(P(1,.1f,.03f));
            s=s.Normalized(); V o=s.Cross(t);
            for(int j=0;j<n;j++){ var q=Super(Tau*(j+.5f)/n,power); v.Add(path[i]+radii[i]*(q.X*s+q.Y*flat*o)); }
        }
        Grid(f,c,n,false,true); Cap(v,f,0,n); Cap(v,f,(c-1)*n,n);
        Emit(v,f,m,angle,null,vary);
    }
    /// <summary>Rings (y, radius x, radius z) round an axis.</summary>
    public void Lathe((float y,float x,float z)[] rows,Mat m,int n=28,float power=2,V offset=default,Basis? frame=null,float angle=38)
    {
        var b=frame??Basis.Identity; var v=new List<V>(); var f=new List<int[]>();
        foreach(var r in rows) for(int i=0;i<n;i++)
        { var q=Super(Tau*(i+.5f)/n,power); v.Add(b*P(q.X*r.x,r.y,q.Y*r.z)+offset); }
        Grid(f,rows.Length,n,false,true); Cap(v,f,0,n); Cap(v,f,(rows.Length-1)*n,n);
        Emit(v,f,m,angle);
    }
    public void Lathe((float y,float r)[] rows,Mat m,int n=28,V offset=default,Basis? frame=null,float angle=38)
        =>Lathe(rows.Select(r=>(r.y,r.r,r.r)).ToArray(),m,n,2,offset,frame,angle);
    /// <summary>Extruded outline between two scaled ends, with real bevels and support loops.</summary>
    public void Prism(V2[] o,float z0,float z1,Mat m,float bevel=.006f,float crown=0,Basis? frame=null,V offset=default,float s0=1,float s1=1)
    {
        var b=frame??Basis.Identity; int n=o.Length; var v=new List<V>(); var f=new List<int[]>();
        V2 mid=V2.Zero; foreach(var q in o) mid+=q; mid/=n;
        float area=0; for(int i=0;i<n;i++) area+=o[i].Cross(o[(i+1)%n]);
        // Each corner is doubled, so bevels run round the outline as well.
        var ring=new List<(V2 p,V2 inward)>();
        for(int i=0;i<n;i++)
        {
            V2 d0=(o[i]-o[(i+n-1)%n]).Normalized(),d1=(o[(i+1)%n]-o[i]).Normalized();
            V2 In(V2 d)=>(area>0?new V2(-d.Y,d.X):new V2(d.Y,-d.X));
            float cut=Min(bevel,.3f*Min(o[i].DistanceTo(o[(i+n-1)%n]),o[i].DistanceTo(o[(i+1)%n])));
            V2 mit=(In(d0)+In(d1)); mit/=Max(.35f,1+In(d0).Dot(In(d1)));
            ring.Add((o[i]-d0*cut,mit)); ring.Add((o[i]+d1*cut,mit));
        }
        int c=ring.Count; float dir=Sign(z1-z0),len=Abs(z1-z0),e=Min(bevel,len*.3f),g=Min(bevel*2.6f,len*.42f);
        (float t,float inset)[] rows={(0,bevel*2.6f),(0,bevel),(e,0),(g,0),(len-g,0),(len-e,0),(len,bevel),(len,bevel*2.6f)};
        foreach(var r in rows)
        {
            float s=Mix(s0,s1,r.t/len);
            foreach(var q in ring){ V2 a=mid+(q.p+q.inward*r.inset-mid)*s; v.Add(b*P(a.X,a.Y,z0+dir*r.t)+offset); }
        }
        Grid(f,rows.Length,c,false,true);
        Cap(v,f,0,c); Cap(v,f,(rows.Length-1)*c,c);
        v[^1]+=b*P(0,0,dir*crown);
        Emit(v,f,m,28);
    }
    public static V2[] Rect(float w,float h,float ch=0)
    {
        w*=.5f;h*=.5f;
        return ch<=0?new V2[]{new(-w,-h),new(w,-h),new(w,h),new(-w,h)}:
            new V2[]{new(-w+ch,-h),new(w-ch,-h),new(w,-h+ch),new(w,h-ch),new(w-ch,h),new(-w+ch,h),new(-w,h-ch),new(-w,-h+ch)};
    }
    public void Block(V size,Mat m,V offset=default,Basis? frame=null,float bevel=.01f)
        =>Prism(Rect(size.X,size.Y),-size.Z*.5f,size.Z*.5f,m,bevel,0,frame,offset);

    // ---- soft sculpting ---------------------------------------------------
    public static float Ball(V p,V c,V r)
    {
        V q=p-c; float k=(q/r).Length();
        return k*(k-1)/Max((q/(r*r)).Length(),1e-5f);
    }
    public static float Rod(V p,V a,V b,float ra,float rb)
    {
        V d=b-a; float t=Math.Clamp((p-a).Dot(d)/d.LengthSquared(),0,1);
        return p.DistanceTo(a+d*t)-Mix(ra,rb,t);
    }
    public static float Slab(V p,V c,V h,float r)
    {
        V q=(p-c).Abs()-(h-V.One*r);
        return P(Max(q.X,0),Max(q.Y,0),Max(q.Z,0)).Length()+Min(Max(q.X,Max(q.Y,q.Z)),0)-r;
    }
    public static float Join(float a,float b,float k)
    { float h=Math.Clamp(.5f+.5f*(a-b)/k,0,1); return Mix(a,b,h)-k*h*(1-h); }
    public static float Carve(float a,float b,float k)
    { float h=Math.Clamp(.5f-.5f*(a+b)/k,0,1); return Mix(a,-b,h)+k*h*(1-h); }
    /// <summary>Mesh a distance field with surface nets. `keep` drops what armour hides.</summary>
    public void Clay(Func<V,float> field,V lo,V hi,float step,Mat m,Func<V,V,Color,Color> paint=null,Func<V,bool> keep=null)
    {
        int nx=(int)Ceiling((hi.X-lo.X)/step)+1,ny=(int)Ceiling((hi.Y-lo.Y)/step)+1,nz=(int)Ceiling((hi.Z-lo.Z)/step)+1;
        var d=new float[nx*ny*nz]; int At(int x,int y,int z)=>(x*ny+y)*nz+z;
        Parallel.For(0,nx,x=>{ for(int y=0;y<ny;y++) for(int z=0;z<nz;z++) d[At(x,y,z)]=field(lo+P(x,y,z)*step); });
        var id=new int[d.Length]; Array.Fill(id,-1); var v=new List<V>(); var f=new List<int[]>();
        for(int x=0;x<nx-1;x++) for(int y=0;y<ny-1;y++) for(int z=0;z<nz-1;z++)
        {
            V sum=V.Zero; int hits=0;
            for(int c=0;c<8;c++) for(int axis=0;axis<3;axis++)
            {
                if((c>>axis&1)!=0) continue;
                int e=c|1<<axis;
                V a=P(c&1,c>>1&1,c>>2&1),b=P(e&1,e>>1&1,e>>2&1);
                float da=d[At(x+(c&1),y+(c>>1&1),z+(c>>2&1))],db=d[At(x+(e&1),y+(e>>1&1),z+(e>>2&1))];
                if(da<0==db<0) continue;
                sum+=a.Lerp(b,da/(da-db)); hits++;
            }
            if(hits==0) continue;
            id[At(x,y,z)]=v.Count; v.Add(lo+(P(x,y,z)+sum/hits)*step);
        }
        for(int x=1;x<nx-1;x++) for(int y=1;y<ny-1;y++) for(int z=1;z<nz-1;z++)
        {
            bool s=d[At(x,y,z)]<0;
            if(s!=d[At(x+1,y,z)]<0) f.Add(new[]{id[At(x,y,z)],id[At(x,y-1,z)],id[At(x,y-1,z-1)],id[At(x,y,z-1)]});
            if(s!=d[At(x,y+1,z)]<0) f.Add(new[]{id[At(x,y,z)],id[At(x-1,y,z)],id[At(x-1,y,z-1)],id[At(x,y,z-1)]});
            if(s!=d[At(x,y,z+1)]<0) f.Add(new[]{id[At(x,y,z)],id[At(x-1,y,z)],id[At(x-1,y-1,z)],id[At(x,y-1,z)]});
        }
        if(keep!=null) f.RemoveAll(q=>!keep(v[q[0]]));
        Emit(v,f,m,80,paint,0);
    }

    // ---- finishing --------------------------------------------------------
    /// <summary>Bakes occlusion and convex-edge wear per vertex, then builds the mesh.
    /// COLOR rgb paint, a occlusion. UV metal, gloss. UV2 glow, wear + grain*2.</summary>
    public ArrayMesh Finish()
    {
        int n=points.Count;
        var soft=new V[n];
        for(int i=0;i<tris.Count;i++)
        {
            var(a,b,c)=tris[i]; V g=(points[b]-points[a]).Cross(points[c]-points[a]);
            soft[a]+=g; soft[b]+=g; soft[c]+=g;
        }
        for(int i=0;i<n;i++) soft[i]=soft[i].Normalized();
        // Wear: how far the neighbours fall away from the tangent plane.
        var bend=new float[n]; var links=new int[n];
        foreach(var(a,b,c) in tris) foreach(var(p,q) in new[]{(a,b),(b,c),(c,a),(b,a),(c,b),(a,c)})
        { V d=points[q]-points[p]; bend[p]-=d.Normalized().Dot(soft[p]); links[p]++; }
        var tree=new Bvh(points,tris); var shade=new float[n];
        var rays=new V[Rays];
        for(int i=0;i<rays.Length;i++)
        { float h=(i+.5f)/rays.Length,a=i*2.39996f,r=Sqrt(h); rays[i]=P(Cos(a)*r,Sin(a)*r,Sqrt(1-h)); }
        Parallel.For(0,n,i=>
        {
            V o=soft[i],x=o.Cross(Abs(o.Y)<.9f?Y:X).Normalized(),y=o.Cross(x),from=points[i]+o*.0035f;
            float open=0;
            foreach(var r in rays) open+=tree.Reach(from,x*r.X+y*r.Y+o*r.Z,.2f);
            if(TwoSided && open<rays.Length*.75f)
            {
                float back=0; from=points[i]-o*.0035f; foreach(var r in rays) back+=tree.Reach(from,x*r.X+y*r.Y-o*r.Z,.2f);
                open=Max(open,back);
            }
            shade[i]=open/rays.Length;
        });
        // A point under a trim or a strap sees nothing at all. Nobody sees it either, but thinning may keep it
        // and drag its black across the open plate, so it takes the light of its neighbours instead.
        var hidden=new bool[n]; for(int i=0;i<n;i++) hidden[i]=shade[i]<.17f;
        for(int pass=0;pass<16 && hidden.Contains(true);pass++)
        {
            var sum=new float[n]; var met=new int[n];
            foreach(var(a,b,c) in tris) foreach(var(p,q) in new[]{(a,b),(b,c),(c,a),(b,a),(c,b),(a,c)}) if(hidden[p] && !hidden[q]){ sum[p]+=shade[q]; met[p]++; }
            for(int i=0;i<n;i++) if(met[i]>0){ shade[i]=sum[i]/met[i]; hidden[i]=false; }
        }
        int count=tris.Count*3;
        var pos=new List<V>(); var nor=new List<V>(); var col=new List<Color>(); var uv=new List<V2>(); var uv2=new List<V2>();
        var index=new int[count]; var share=new Dictionary<(int,int,int,int),int>(count);
        for(int i=0;i<tris.Count;i++)
        {
            var t=tris[i]; int[] c={t.a,t.c,t.b};                    // Godot faces wind clockwise
            int[] w={0,2,1};
            for(int k=0;k<3;k++)
            {
                int p=c[k]; V m=normals[i*3+w[k]];
                var key=(p,(int)(m.X*200),(int)(m.Y*200),(int)(m.Z*200));
                if(!share.TryGetValue(key,out int at))
                {
                    share[key]=at=pos.Count;
                    pos.Add(points[p]); nor.Add(m); var q=tint[p]; var a=mats[p];
                    col.Add(new Color(Math.Clamp(q.R,0,1),Math.Clamp(q.G,0,1),Math.Clamp(q.B,0,1),shade[p]));
                    uv.Add(new V2(a.Metal,a.Gloss));
                    float wear=Smooth(.09f,.42f,bend[p]/Math.Max(1,links[p]));
                    if(TwoSided) wear*=.3f; uv2.Add(new V2(a.Glow,wear*.98f+(a.Grain+a.Slot*8+(Fitted?64:0))*2));
                }
                index[i*3+k]=at;
            }
        }
        var arrays=new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=pos.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=nor.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=col.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2]=uv2.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=index;
        var mesh=new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return mesh;
    }

    sealed class Bvh
    {
        readonly List<V> p; readonly List<(int a,int b,int c)> t; readonly int[] order;
        readonly List<(V lo,V hi,int left,int start,int count)> nodes=new();
        public Bvh(List<V> points,List<(int a,int b,int c)> tris)
        {
            p=points; t=tris; order=Enumerable.Range(0,tris.Count).ToArray();
            var mid=tris.Select(q=>(p[q.a]+p[q.b]+p[q.c])/3).ToArray();
            nodes.Add(default); Split(0,0,order.Length,mid);
        }
        void Split(int node,int start,int count,V[] mid)
        {
            V lo=V.One*1e9f,hi=-lo;
            for(int i=start;i<start+count;i++)
            { var q=t[order[i]]; foreach(int k in new[]{q.a,q.b,q.c}){ lo=lo.Min(p[k]); hi=hi.Max(p[k]); } }
            if(count<=6){ nodes[node]=(lo,hi,-1,start,count); return; }
            V size=hi-lo; int axis=size.X>size.Y&&size.X>size.Z?0:size.Y>size.Z?1:2;
            Array.Sort(order,start,count,Comparer<int>.Create((a,b)=>mid[a][axis].CompareTo(mid[b][axis])));
            int left=nodes.Count; nodes.Add(default); nodes.Add(default);
            nodes[node]=(lo,hi,left,0,0);
            Split(left,start,count/2,mid); Split(left+1,start+count/2,count-count/2,mid);
        }
        /// <summary>1 when clear, falling to 0 as the blocker gets closer.</summary>
        public float Reach(V o,V d,float far)
        {
            Span<int> stack=stackalloc int[64]; int top=0; stack[top++]=0; float best=far;
            while(top>0)
            {
                var n=nodes[stack[--top]]; float a=0,b=best;
                for(int k=0;k<3;k++)
                {
                    float inv=1/(Abs(d[k])<1e-9f?1e-9f:d[k]),t0=(n.lo[k]-o[k])*inv,t1=(n.hi[k]-o[k])*inv;
                    if(t0>t1)(t0,t1)=(t1,t0);
                    a=Max(a,t0); b=Min(b,t1);
                }
                if(a>b) continue;
                if(n.left>=0){ stack[top++]=n.left; stack[top++]=n.left+1; continue; }
                for(int i=n.start;i<n.start+n.count;i++)
                {
                    var q=t[order[i]]; V e1=p[q.b]-p[q.a],e2=p[q.c]-p[q.a],h=d.Cross(e2); float det=e1.Dot(h);
                    if(Abs(det)<1e-12f) continue;
                    V s=o-p[q.a]; float u=s.Dot(h)/det; if(u<0||u>1) continue;
                    V r=s.Cross(e1); float w=d.Dot(r)/det; if(w<0||u+w>1) continue;
                    float x=e2.Dot(r)/det; if(x>1e-4f && x<best) best=x;
                }
            }
            float open=best/far; return open*(2-open);
        }
    }
}

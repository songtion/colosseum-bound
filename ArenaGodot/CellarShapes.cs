using Godot;
using System;
using static System.MathF;
using V=Godot.Vector3;

// The round things of the undercroft: bars, pipes, rings, chain links, candles and the
// hanging lamps. Each is one smooth skin instead of a handful of flat faces. Random
// draws stay in the callers' order, so the hall keeps its layout.
public partial class Cellar
{
    /// <summary>A closed strip of `cols` points per row; `at` gives place, normal and shade.</summary>
    void Skin(int rows,int cols,Func<int,int,(V p,V n,float k)> at,uint rgb,int mat,Func<int,uint> dye=null)
    {
        int o=pts.Count;
        for(int r=0;r<rows;r++)
        {
            var paint=new Color((dye!=null?dye(r):rgb)<<8|255);
            for(int c=0;c<cols;c++)
            {
                var q=at(r,c); var tone=paint*q.k; tone.A=1;
                pts.Add(World(q.p)); normals.Add((basis*q.n).Normalized()); colors.Add(tone); uv.Add(new(mat,0));
            }
        }
        for(int r=0;r<rows-1;r++) for(int c=0;c<cols;c++)
        {
            int a=o+r*cols+c,b=o+r*cols+(c+1)%cols,d=a+cols,e=b+cols;
            ids.Add(a);ids.Add(b);ids.Add(e); ids.Add(a);ids.Add(e);ids.Add(d);
        }
    }
    static (V u,V v) Across(V dir){ var u=dir.Cross(Abs(dir.Y)<.97f?Y:Z).Normalized(); return (u,dir.Cross(u)); }
    void Disc(V centre,V face,V u,V v,float r,int n,uint rgb,int mat,float k)
        =>Skin(2,n,(row,c)=>{ float a=c*Tau/n; return (row==0?centre:centre+r*(u*Cos(a)+v*Sin(a)),face,k); },rgb,mat);

    void SmoothRod(V a,V b,float radius,float top,uint rgb,int mat)
    {
        float big=Max(radius,top),len=a.DistanceTo(b); if(len<1e-5f) return;
        int n=big>.35f?56:big>.12f?32:big>.05f?20:big>.02f?12:8; var dir=(b-a)/len; var(u,v)=Across(dir);
        // The ends are eased over, so an edge catches the light instead of cutting it.
        float c0=radius>.016f?Min(radius*.2f,Min(.012f,len*.2f)):0,c1=top>.016f?Min(top*.2f,Min(.012f,len*.2f)):0,slope=(radius-top)/len;
        (float t,float r,float lean,float k)[] row={(0,radius-c0,c0>0?-1:slope,1.1f),(c0,Mathf.Lerp(radius,top,c0/len),slope-(c0>0?.12f:0),1),(len-c1,Mathf.Lerp(top,radius,c1/len),slope+(c1>0?.12f:0),1),(len,top-c1,c1>0?1:slope,1.16f)};
        Skin(4,n,(i,j)=>{ float w=j*Tau/n; var o=u*Cos(w)+v*Sin(w); var q=row[i]; return (a+dir*q.t+o*Max(q.r,0),o+dir*q.lean,q.k); },rgb,mat);
        if(radius>.012f) Disc(a,-dir,u,v,radius-c0,n,rgb,mat,.9f);
        if(top>.012f) Disc(b,dir,u,v,top-c1,n,rgb,mat,1.05f);
    }
    /// <summary>A pipe or cable through any number of points, without joints.</summary>
    void Tube(V[] path,Func<float,float> radius,uint rgb,int mat=Iron,int n=8,Func<float,float> shade=null)
    {
        int m=path.Length; var(u,_)=Across((path[1]-path[0]).Normalized());
        var side=new V[m]; var cross=new V[m];
        for(int i=0;i<m;i++)
        {
            var t=(path[Math.Min(i+1,m-1)]-path[Math.Max(i-1,0)]).Normalized();
            u=(u-t*u.Dot(t)).Normalized(); side[i]=u; cross[i]=t.Cross(u);
        }
        Skin(m,n,(i,j)=>{ float w=j*Tau/n,f=i/(m-1f); var o=side[i]*Cos(w)+cross[i]*Sin(w); return (path[i]+o*radius(f),o,shade?.Invoke(f)??1); },rgb,mat);
    }
    /// <summary>A forged ring: `across` and `up` span it, `power` over 2 squares it toward a chain link.</summary>
    void Hoop(V centre,V across,V up,float rx,float ry,float thick,uint rgb,int mat,int major=32,int minor=8,float power=2)
    {
        var face=across.Cross(up).Normalized();
        V At(float a){ float c=Cos(a),s=Sin(a); return across*(rx*Sign(c)*Pow(Abs(c),2/power))+up*(ry*Sign(s)*Pow(Abs(s),2/power)); }
        Skin(minor,major,(i,j)=>
        {
            // The last row lies on the first: the skin only closes along the ring.
            float a=j*Tau/major,w=i*Tau/(minor-1); var t=(At(a+.02f)-At(a-.02f)).Normalized(); var o=t.Cross(face)*Cos(w)+face*Sin(w);
            return (centre+At(a)+o*thick,o,Cos(w)>0?1+.18f*Cos(w):1+.4f*Cos(w));
        },rgb,mat);
    }
    /// <summary>A raised band lying on a plate that faces +Z.</summary>
    void Bead(V p,float r,float width,uint rgb,int mat,int n)
    {
        n=n<8?n:Math.Max(n,r>.2f?64:r>.06f?40:24); float h=Min(width*.42f,.012f),mid=r-width*.5f; const int rows=7;
        Skin(rows,n,(i,j)=>{ float w=PI*i/(rows-1),a=j*Tau/n; var o=Polar(a); return (p+o*(mid+Cos(w)*width*.5f)+Z*(Sin(w)*h),o*Cos(w)+Z*Max(Sin(w),.15f),.8f+.25f*Sin(w)); },rgb,mat);
    }
    void Wax(V foot,V tip,float w)
    {
        // Spilled wax at the foot, a leaning rim, a hollow round the wick.
        float h=foot.DistanceTo(tip),turn=foot.X*7+foot.Z*13; const int n=22;
        (float y,float r,float ny,float k)[] row={(0,1.95f,.5f,.72f),(.10f,1.62f,.9f,.80f),(.24f,1.16f,.5f,.78f),(.5f,1.02f,.05f,.82f)};
        float Lip(float a)=>.10f*Sin(a*2+turn)+.06f*Sin(a*3-turn*2);
        Skin(10,n,(i,j)=>
        {
            float a=j*Tau/n; var o=P(Cos(a),0,Sin(a));
            if(i<4){ var q=row[i]; return (foot+Y*(q.y*w)+o*(w*q.r*(1+(i<3?.10f*Sin(a*3+turn)+.06f*Sin(a*5+turn*3):0))),o+Y*q.ny,q.k); }
            float t=(i-4)/5f; float lip=Lip(a)*w*3;
            return i switch
            {
                4=>(foot+Y*(h*.55f)+o*w*(.985f+.02f*Sin(a*3+turn)),o,.95f),
                5=>(tip+Y*(lip-w*.45f)+o*w*.99f,o,1.12f),
                6=>(tip+Y*lip+o*w*.93f,o+Y,1.3f),
                7=>(tip+Y*(lip-w*.02f)+o*w*.76f,Y-o*.4f,1.36f),
                8=>(tip+Y*(-w*.28f)+o*w*.5f,Y-o*.5f,1.42f),
                _=>(tip-Y*(w*.34f),Y,1.45f)
            };
        },0xe0c298,Stone);
    }
    void Drip(V tip,float w,int i,float fall)
    {
        var o=P(Cos(i*1.5f),0,Sin(i*1.5f)); var side=P(-o.Z,0,o.X)*(w*.12f*Sin(i*2.3f+tip.X*9)); fall=Max(fall,w*.7f);
        Tube(new[]{tip+o*w*.80f+Y*w*.06f,tip+o*w*1.0f-Y*w*.10f,tip+o*w*1.03f-Y*(fall*.5f)+side*.5f,tip+o*w*1.05f-Y*(fall*.86f)+side,tip+o*w*1.05f-Y*(fall*.97f)+side,tip+o*w*1.02f-Y*(fall*1.03f)+side},
            t=>w*(t<.3f?.20f:t<.5f?.15f:t<.7f?.22f:t<.9f?.21f:.02f),0xe5cfaf,Stone,8,t=>1.28f-.3f*t);
    }
    void Wick(V tip,float w)=>Tube(new[]{tip-Y*w*.4f,tip+Y*.026f,tip+P(.004f,.044f,.002f),tip+P(.013f,.056f,.004f)},t=>.006f-.002f*t,Black,Iron,6);

    /// <summary>One wedge of an arch: outline p0..p3 on its front face, worn edges, sides running back.</summary>
    void Wedge(V p0,V p1,V p2,V p3,float deep,uint rgb,float k)
    {
        var mid=(p0+p1+p2+p3)*.25f; V[] rim={p0,p1,p2,p3},face=new V[4]; const float b=.026f;
        for(int i=0;i<4;i++){ var d=mid-rim[i]; face[i]=rim[i]+d.Normalized()*b*1.3f; rim[i]-=Z*b; }
        Face(face[0],face[1],face[2],face[3],rgb,Stone,k);
        for(int i=0;i<4;i++)
        {
            int j=(i+1)%4; float up=((rim[i]+rim[j])*.5f-mid).Normalized().Y;
            Face(rim[i],rim[j],face[j],face[i],rgb,Stone,k*(up>.3f?1.28f:up<-.3f?.72f:1.05f)); Face(rim[i],rim[j],rim[j]-Z*deep,rim[i]-Z*deep,rgb,Stone,k*.85f);
        }
    }
    /// <summary>Iron shade with a rolled rim, a cap and a caged lamp; its inside is lit by the bulb.</summary>
    void HangingLamp(V root,float ceiling)
    {
        SmoothRod(root+Y*.33f,P(root.X,ceiling,root.Z),.016f,.016f,Steel,Iron);
        const int n=56;
        (float y,float r)[] shell={(.0f,.437f),(.035f,.430f),(.080f,.398f),(.125f,.338f),(.165f,.262f),(.200f,.188f),(.235f,.132f),(.275f,.100f)};
        V Slope(int i,float s){ var a=shell[Math.Max(i-1,0)]; var b=shell[Math.Min(i+1,shell.Length-1)]; return new V((b.y-a.y)*s,(a.r-b.r)*s,0); }
        Skin(shell.Length,n,(i,j)=>{ float a=j*Tau/n; var o=P(Cos(a),0,Sin(a)); var d=Slope(i,1); return (root+Y*shell[i].y+o*shell[i].r,o*d.X+Y*d.Y,1.05f+.03f*i); },0x4a382e,Iron);
        // Lit inside: hottest beside the bulb, brown by the rim.
        uint[] warm={0x6b3517,0x7d3f1a,0x9a5220,0xb9692a,0xd38538,0xe6a34f,0xefb765,0xf2c171};
        Skin(shell.Length,n,(i,j)=>{ float a=j*Tau/n; var o=P(Cos(a),0,Sin(a)); return (root+Y*(shell[i].y-.008f)+o*(shell[i].r-.010f),-Y,1); },0,Shine,i=>warm[i]);
        Disc(root+Y*.262f,-Y,X,Z,.10f,24,warm[7],Shine,1);
        Hoop(root,X,Z,.436f,.436f,.0135f,Brass,Iron,n,8);
        SmoothRod(root+Y*.268f,root+Y*.300f,.112f,.112f,Brass,Iron); SmoothRod(root+Y*.300f,root+Y*.345f,.070f,.030f,Steel,Iron);
        for(int i=0;i<10;i++){ float a=i*Tau/10; var o=P(Cos(a),0,Sin(a)); SmoothRod(root+Y*.030f+o*.424f,root+Y*.034f+o*.446f,.013f,.009f,Brass,Iron); }
        // Bulb and cage.
        Skin(9,20,(i,j)=>{ float t=PI*i/8,a=j*Tau/20; var o=P(Cos(a)*Sin(t),-Cos(t),Sin(a)*Sin(t)); return (root-Y*.030f+o*P(.078f,.092f,.078f),o,1); },0xffd98a,Shine);
        SmoothRod(root+Y*.040f,root+Y*.265f,.040f,.052f,Brass,Iron);
        for(int i=0;i<6;i++)
        {
            float a=i*Tau/6; var o=P(Cos(a),0,Sin(a)); var path=new V[9];
            for(int k=0;k<9;k++){ float t=PI*.5f*k/8f; path[k]=root+Y*(.060f-.215f*Sin(t))+o*(.018f+.112f*Sin(PI*(.18f+.82f*(1-k/8f)))); }
            Tube(path,_=>.0058f,Steel,Iron,6);
        }
        Hoop(root-Y*.048f,X,Z,.128f,.128f,.0062f,Steel,Iron,28,6);
    }
}

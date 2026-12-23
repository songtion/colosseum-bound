using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;

// The human face. The features sit in the head rather than on it: a smooth mask, almond
// eyes cut into lids that lie flush with the cheek, a low nose bridge and small lips.
// Lashes, brows and lip colour are laid on the finished surface, as on a hand-painted model.
public sealed partial class HeroHeads
{
    /// <summary>Depth of the surface at (x,y), looking from the front.</summary>
    static float FrontOf(Func<V,float> f,float x,float y)
    {
        float z=.24f; for(int i=0;i<90 && z>0;i++){ float d=f(P(x,y,z)); if(d<.0004f) break; z-=Max(.0005f,d*.8f); } return z;
    }
    /// <summary>One human face to the measures of a FaceCut (HeroFaces.cs).</summary>
    void Visage(FaceCut c)
    {
        bool man=!s.Fem,ghoul=s.Eye==0x0169ff6a && man,tusk=s.Marks.HasFlag(LookMark.Tusks); float male=man?1:0; float M(float f,float m)=>man?m:f; var g=c.Eyes; var hd=c.Head; float jaw=hd.Jaw*(tusk?1.04f:1);
        const float R=.036f; V eye=P(.0475f+g.X,0,.0805f); float wide=M(.0292f,.0264f)*g.W,up=M(.0164f,.0126f)*g.H*(1-.20f*g.Hood),low=M(.0100f,.0078f)*Mix(1,g.H,.7f)*g.Low,tilt=M(.0034f,.0022f)+g.Tilt;
        // The features are laid out in a space of their own and spread over the front of the skull: large
        // eyes, nose and mouth on a small head. The outer pair of maps stretches the whole head.
        const float F=1.30f,W=.124f,D=.150f,Belt=-.02f;
        float Fall(float x){ x=Min(Abs(x),.106f); return D*(Sqrt(1-x*x/(F*F*W*W))-Sqrt(1-x*x/(W*W))); }
        float Width(float y)=>hd.Broad*Mix(1,hd.Fore,Smooth(.015f,.095f,y));   // the forehead may be wider or narrower than the cheeks
        V In(V p)=>P(p.X/Width(p.Y),p.Y<Belt?Belt+(p.Y-Belt)/hd.Len:p.Y,p.Z);
        V Local(V p)=>P(p.X/F,p.Y/F,p.Z+Fall(p.X)); V To(V p)=>Local(In(p)); V Out(V t){ float y=t.Y*F; return P(t.X*F*Width(y),y<Belt?Belt+(y-Belt)*hd.Len:y,t.Z-Fall(t.X*F)); }
        void Lay(V[] path,float[] radii,Mat mat,int n=10,float flat=1,V? up=null,int steps=0)
        { var a=new V[path.Length]; for(int i=0;i<a.Length;i++) a[i]=Out(path[i]); var b=new float[radii.Length]; for(int i=0;i<b.Length;i++) b[i]=radii[i]*F; m.Sweep(a,b,mat,n,flat,up,steps); }
        float U(float x)=>(x-eye.X)/wide;
        // Each lid is an arc between the corners with its peak pulled inwards or outwards; the corners may dip.
        static float Arc(float u,float peak,float pow)=>1-Pow(Abs(u<peak?(u-peak)/(1+peak):(u-peak)/(1-peak)),pow);
        float Line(float u)=>tilt*u-g.InnerDip*Pow(Max(0,-u-.45f)/.55f,2)-g.OuterDip*Pow(Max(0,u-.35f)/.65f,2);
        float Hi(float x){ float u=U(x); return up*Arc(u,g.Peak,g.Point)+Line(u)+g.Frown*u*Max(0,1-u*u); } float Lo(float x){ float u=U(x); return -low*Arc(u,g.LowPeak,2.1f)+Line(u); }
        // Nose and mouth.
        V n0=P(0,M(.012f,.026f),M(.117f,.124f)+c.Bridge),n1=P(0,M(-.0300f,-.0345f)+c.NoseL,M(.1355f,.1460f)+c.NoseOut); float tipy=M(-.0335f,-.0385f)+c.NoseL+.0024f*c.Snub,tipz=M(.1385f,.1490f)+c.NoseOut,wing=M(.0086f,.0146f)*Mix(1,c.NoseW,.72f),wingy=M(-.0370f,-.0428f)+c.NoseL*.8f+.0008f*c.Snub;
        float my=M(-.0640f,-.0722f)+c.MouthY+Min(0,c.NoseL)*.45f,mz=.0085f*c.Muzzle;
        float Skull(V p)
        {
            p=In(p); float x=Abs(p.X); V q=P(x,p.Y,p.Z),at=p;
            float d=Ball(p,P(0,.044f,-.017f),P(M(.122f,.130f),M(.156f,.162f),M(.149f,.154f)));
            d=Join(d,Ball(p,P(0,-.030f,.026f),P(M(.082f,.092f),M(.107f,.119f),.098f)),.026f);
            // Jaw: an angle under the ear, a straight edge, and a chin with a front of its own.
            float cx=Mix(1,hd.ChinW,.6f); V ch=P(0,M(-.128f,-.146f)+hd.ChinL,M(.092f,.096f)+hd.ChinOut);
            float wj=Mix(1,jaw,.62f),heavy=Smooth(1.04f,1.30f,jaw); V corner=P(M(.074f,.092f)*wj,M(-.066f,-.076f)-hd.Angle,.006f);
            d=Join(d,Rod(q,corner,P(M(.022f,.032f)*cx,ch.Y+.002f,ch.Z-.008f),M(.018f,.026f)*wj,M(.017f,.023f)),M(.032f,.024f)+.010f*heavy);
            if(heavy>0) d=Join(d,Rod(q,corner,P(M(.090f,.102f),-.008f,.006f),M(.018f,.026f)*wj,M(.020f,.026f)*(.6f+.4f*heavy)),.030f);   // a wide jaw is carried by the side of the face
            d=Join(d,Slab(p,ch,P(Max(.0150f,M(.022f,.036f)*hd.ChinW),M(.015f,.019f),.017f),.013f),.018f);
            // Cheekbones, with the cheek drawn in beneath them.
            float ck=hd.Cheek; d=Join(d,Rod(q,P(.104f+.002f*ck+.007f*Max(0,ck-1.2f),-.012f,.034f),P(.066f,-.034f,M(.080f,.086f)),M(.010f,.013f)*ck,M(.018f,.017f)*Mix(1,ck,.6f)),M(.034f,.024f));
            if((man && hd.Full<.9f) || hd.Hollow>0) d=Carve(d,Ball(q,P(M(.104f,.112f),-.092f,.084f),P(.030f,.040f,.034f)*Max(.05f,M(.30f,.80f)*(1-hd.Full)*(1-.55f*heavy)+.42f*hd.Hollow)),M(.046f,.036f));
            if(hd.Hollow<=0 && (!man || hd.Full>0)) d=Join(d,Ball(q,P(.053f+M(.008f,.012f)*hd.Full,-.060f-.008f*hd.Full,.058f-.010f*hd.Full),P(.029f,.039f,.034f)*Mix(Min(1,jaw),1.28f,hd.Full)*M(1,.92f)),.034f);
            d=Carve(d,Ball(q,P(.150f,.058f,.075f),P(.034f,.05f,.05f)),.03f);                        // temple
            // From here on in the features' own space.
            V t=Local(p); p=t; q=P(Abs(t.X),t.Y,t.Z);
            d=Join(d,Rod(q,P(.076f,.031f+.5f*c.BrowY,.088f),P(.018f,.027f+.5f*c.BrowY,M(.121f,.126f)+.4f*c.Ridge),M(.004f,.007f)+.6f*c.Ridge,M(.006f,.013f)+c.Ridge),M(.022f,.022f)); // brow
            d=Carve(d,Ball(q,P(eye.X-.002f,.003f,.148f),P(.037f*Mix(1,g.W,.6f),.024f*Mix(1,g.H,.4f),.032f)),.020f);                                                   // the socket
            d=Join(d,Rod(p,n0,n1,M(.0060f,.0095f)*c.BridgeW,M(.0078f,.0118f)*Mix(1,c.NoseW,.5f)),M(.013f,.010f));
            if(c.Hump>0) d=Join(d,Ball(p,n0.Lerp(n1,.46f)+P(0,0,.0028f*c.Hump),P(M(.0062f,.0085f)*c.BridgeW,.0120f,.0085f)),.008f);
            d=Join(d,Ball(p,P(0,tipy,tipz),P(M(.0088f,.0142f)*Mix(1,c.NoseW,.6f),M(.0088f,.0105f)*Mix(1,c.NoseW,.3f),.0110f)),.006f);
            d=Join(d,Ball(q,P(wing*M(1,.93f),wingy+M(0,.0008f),M(.1275f,.1325f)+.6f*c.NoseOut),P(.0072f*c.NoseW,M(.0064f,.0074f)*Mix(1,c.NoseW,.5f),M(.0100f,.0125f)*Mix(1,c.NoseW,.35f))),M(.0065f,.0115f));
            d=Join(d,Ball(p,P(0,my-.002f,.086f+.6f*mz),P(.040f+.010f*c.Muzzle,.030f,.0335f+.4f*mz)),.028f);
            d=Join(d,Rod(q,P(0,my+.0052f,.1186f+mz),P(M(.0220f,.0242f)*c.MouthW,my+.0018f+c.Smile,.107f+mz*.8f),M(.0050f,.0036f)*Sqrt(c.Upper),.0016f),.006f);
            d=Join(d,Rod(q,P(0,my-.0062f,.1180f+mz),P(M(.0145f,.019f)*c.MouthW,my-.0030f+.5f*c.Smile,.108f+mz*.8f),M(.0066f,.0052f)*Sqrt(c.Lower),.0028f),.006f);
            d=Carve(d,Rod(q,P(0,my-.0002f,.1265f+mz),P(M(.0240f,.0272f)*c.MouthW,my+.0016f+c.Smile,.1115f+mz),.0016f,.0010f),.0028f);
            d=Carve(d,Ball(p,P(0,my-.0170f,.1225f+mz),P(.018f,.0050f,.0075f)),.008f);                  // the dent above the chin
            if(c.Age>.45f) d=Carve(d,Rod(q,P(wing+.0080f,-.040f+c.NoseL,.136f),P(.026f*c.MouthW+.013f,my-.002f,.114f),.0018f*c.Age,.001f),.010f);
            if(PlainEars) d=HumanEar(d,P(Abs(at.X),at.Y,at.Z)*P(M(1.10f,1.04f),M(1.02f,.94f),1));
            return d;
        }
        float Face(V t)=>Skull(Out(t));
        float half0=M(.0250f,.0296f)*c.MouthW,smile=M(.0022f,.0006f)+c.Smile;
        flesh=Skull; nose=Out(P(0,tipy-.0120f,tipz)); mouth=Out(P(0,my,.119f+mz)); mouthW=half0*F*hd.Broad; chin=P(0,Belt+(M(-.143f,-.165f)+hd.ChinL-Belt)*hd.Len,.108f+hd.ChinOut);
        if(mould) return;
        float Cut(V p)
        {
            float d=Skull(p); if(p.Z<.03f) return d; p=To(p); float x=Abs(p.X); if(p.Z<.05f) return d;
            // Lids wrap the eyeball and fade into the socket; the almond is then cut through them.
            float hi=Hi(x),lo=Lo(x),lid=p.DistanceTo(P(Sign(p.X)*eye.X,0,eye.Z))-R-.0030f-.0010f*g.Hood-.0022f*g.Hood*Smooth(0,.0045f,p.Y-hi)-.0020f*g.Bag*Smooth(-.0005f,-.0035f,p.Y-lo)*Smooth(-.011f,-.0065f,p.Y-lo); d=Join(d,Max(lid,Max(Abs(x-eye.X)-Max(wide*1.12f,.0290f),Max(p.Y-Max(.019f,up+.0055f),-.019f-p.Y))),.007f);
            return Carve(d,Max(Max(p.Y-hi,lo-p.Y),.06f-p.Z),.0022f);
        }
        // Paint is mixed for the skin underneath, so a red stays red on green hide.
        Color tone=Hex(s.Skin); Color On(uint h){ var k=Hex(h); return new Color(Min(1,k.R/(2*tone.R)),Min(1,k.G/(2*tone.G)),Min(1,k.B/(2*tone.B))); }
        uint lipc=c.Lips!=0?c.Lips:0; Color lip0=c.Lips!=0?On(c.Lips):Hex(man?0x86605au:0xa65058u),shade=On(c.Shadow),mark=On(c.MarkHex); bool bearded=beard is not (BeardCut.None or BeardCut.Tuft or BeardCut.VanDyke or BeardCut.Goatee); Color root=On(Shade(s.HairColor==0?0x3a2a22u:s.HairColor,.55f));
        m.Clay(Cut,P(-.175f,-.215f,-.19f),P(.175f,.225f,.18f),.0033f,Skin,(p,n,k)=>
        {
            // Painted planes: the hollow of the cheek, the temple, the sides and foot of the nose, the lip's shadow.
            V at=In(p); float ax=Abs(at.X); V world=p; p=To(p); float x=Abs(p.X),y=p.Y; k=new Color(k.R*1.12f,k.G*1.14f,k.B*1.16f); k=k.Lerp(Hex(0xb8aa96),.46f*Smooth(.1f,1,n.Y*.6f+n.Z*.5f)).Lerp(Hex(0x64545a),.16f*Smooth(.1f,.9f,-n.Y));
            if(bearded && world.Z>-.03f)
            {
                float a=Atan2(world.X,world.Z+.004f),e=Edge(a)+(beard is BeardCut.Chops && Abs(a)<.55f?-.04f:.046f); k=k.Lerp(root,.80f*Smooth(e+.008f,e-.010f,world.Y)*(1-Smooth(1.55f,1.7f,Abs(a)))*(1-Smooth(.024f,.014f,Abs(y-my))*Smooth(half0+.010f,half0-.004f,x)));
            }
            if(PlainEars){ V e=P(Abs(at.X),at.Y,at.Z); k=k.Lerp(Hex(0xb0604e),.45f*Smooth(.128f,.142f,e.X)).Lerp(Hex(0x5a3230),.75f*Exp(-(Pow((e.Y-.004f)/.017f,2)+Pow((e.Z+.006f)/.010f,2)))*Smooth(.130f,.138f,e.X)); }
            if(p.Z<.04f) return k;
            float B(float a,float b,float w,float h)=>Exp(-((x-a)*(x-a)/(w*w)+(y-b)*(y-b)/(h*h)));
            k=k.Lerp(Hex(0xb8604e),M(.46f,.30f)*B(.058f,-.030f,.021f,.013f)+M(.30f,.36f)*B(0,tipy+.001f,.013f,.009f)+M(.10f,.16f)*B(0,my-.030f,.020f,.010f));
            k=k.Lerp(Hex(0x7a463e),M(.26f,.40f)*Exp(-(Pow((x-eye.X+.004f)/(wide*1.25f),2)+Pow((y-.004f)/.024f,2)))*(1-Smooth(.030f,.040f,y)));
            float hollow=Exp(-(Pow((ax-.082f)/.022f,2)+Pow((at.Y+.080f+.35f*(ax-.082f))/.026f,2))); k=k.Lerp(Hex(0x70504c),(M(.05f+.10f*Max(0,hd.Cheek-1)*4,.30f)+.34f*hd.Hollow)*hollow);
            k=k.Lerp(Hex(0x6c4a46),M(.22f,.34f)*Smooth(.092f,.122f,ax)*Smooth(-.02f,.05f,at.Y));
            k=k.Lerp(Hex(0x7a5650),M(.26f,.40f)*Bell(x-M(.0125f,.0165f)*Mix(1,c.NoseW,.5f),.0050f)*Smooth(.022f,.004f,y)*Smooth(-.046f,-.030f,y));
            k=k.Lerp(Hex(0x64423f),M(.38f,.48f)*B(0,tipy-.0125f,.013f*c.NoseW,.0038f)+M(.30f,.38f)*B(0,my-.0165f,.015f,.0036f));
            k=k.Lerp(Hex(0xb09a88),M(.42f,.44f)*(Bell(x,.0040f*c.BridgeW)*Smooth(-.044f,-.030f,y)*Smooth(.03f,.01f,y)+B(.056f,-.026f,.018f,.007f)*Min(1.5f,hd.Cheek)));
            // War paint that covers an area is painted; thin marks are laid on below.
            if(c.Mark==FaceMark.Mask) k=k.Lerp(mark,.88f*Smooth(.0205f,.0165f,Abs(y-.004f-.10f*x+.0030f*Sin(p.X*190)+.0018f*Sin(p.X*430)))*Smooth(.104f,.094f,ax));
            if(c.Mark==FaceMark.Smear) k=k.Lerp(mark,.92f*Min(1,1.35f*Exp(-(Pow((x-eye.X)/.026f,2)+Pow((y+.004f)/.0165f,2)))+Smooth(.0115f,.0060f,Abs(x-.050f-.004f*Sin(y*180)))*Smooth(-.060f,-.030f,y)*Smooth(0,-.01f,y)));
            float u=U(x); if(Abs(u)<1.6f)
            {
                float edge=Min(1,Max(0,1.25f-Abs(u))*4),dy=y-Hi(x);
                if(c.ShadowK>0) k=k.Lerp(shade,Min(1,c.ShadowK*Smooth(1.55f,1.05f,u)*Smooth(-1.35f,-.8f,u)*(Smooth(.019f,.002f,dy)*Smooth(-.004f,.001f,dy)+.45f*Smooth(-.008f,-.001f,y-Lo(x))*Smooth(.003f,0,y-Lo(x)))));
                k=k.Lerp(Hex(ghoul?0x2e262cu:0x6a4a4cu),edge*(M(.45f,.40f)+.3f*(ghoul?1:0)+.2f*g.Hood)*(1-.6f*c.ShadowK)*Smooth(.013f,.001f,dy)*Smooth(-.004f,.001f,dy));      // lid
                if(g.Crease>0) k=k.Lerp(Hex(0x5a3c3e),edge*Min(1,.62f*Sqrt(g.Crease)+.25f*g.Hood)*Bell(dy-.0060f*Mix(1,g.Crease,.8f),.0016f));                      // crease
                k=k.Lerp(Hex(ghoul?0x3a3036u:0x7a5656u),edge*(ghoul?.9f:.28f+.4f*c.Age)*Bell(y-Lo(x)+.003f,.0035f)*(1-.8f*g.Bag));
                if(g.Bag>0){ float dl=y-Lo(x); k=k.Lerp(Hex(0xb89c8c),edge*.42f*g.Bag*Bell(dl+.0034f,.0024f)).Lerp(Hex(0x6e4c4a),edge*.50f*g.Bag*Bell(dl+.0080f,.0018f)); }   // the pad under the eye
                k=k.Lerp(Hex(0x3a2628),Min(1,edge*M(.42f,.24f)*g.Lash*Smooth(-.9f,.6f,u)*Bell(y-Lo(x)+.0008f,.0011f)));                              // lower lashes
            }
            k=k.Lerp(Hex(0x4a3032),.75f*Exp(-(Pow((x-M(.0068f,.009f)*Mix(1,c.NoseW,.8f))/(.0032f*Mix(1,c.NoseW,.6f)),2)+Pow((y-(tipy-M(.0085f,.0098f)))/.0020f,2))));              // nostrils
            float half=half0*M(.94f,.905f); if(x<half)
            {
                float t=x/half,mid=my+c.Smile*t*t,top=mid+M(.0098f,.0078f)*Mix(1,c.Upper,.6f)*(1-t*t)-.0020f*Bell(x,.0035f),bot=mid-M(.0112f,.0088f)*Mix(1,c.Lower,.6f)*(1-t*t);
                float lip=Smooth(top+.0012f,top-.0006f,y)*Smooth(bot-.0014f,bot+.0008f,y); k=k.Lerp(ghoul?Hex(0x4a3a40u):lip0,Min(1,lip*M(.55f,.35f)*c.LipK));
                k=k.Lerp(Hex(0x4a2428),Bell(y-mid,.0013f)*.85f*Smooth(1,.8f,t));
            }
            if(c.Stubble>0 && !bearded) k=k.Lerp(root,.42f*c.Stubble*Smooth(-.052f,-.074f,y-.35f*Max(0,ax-.05f))*(1-.8f*Smooth(.012f,.006f,Abs(y-my))*Smooth(half0,half0-.006f,x)));
            return k;
        });
        // ---- strokes laid on the finished surface --------------------------
        float Lx(float x,float y)=>FrontOf(Face,Abs(x),y);
        void Stroke(float[] xy,float w0,float w1,Mat mat,int side=1,float lift=.0008f,float end=.15f)
        {
            // A flat brush mark along x,y pairs: full width in the middle, `end` of it at the tips.
            var keys=new V[xy.Length/2]; for(int i=0;i<keys.Length;i++) keys[i]=P(xy[i*2]*side,xy[i*2+1],0); int L=Math.Max(6,keys.Length*4); const int N=5; var line=Even(keys,L); var v=new List<V>(); var f=new List<int[]>();
            for(int pass=0;pass<2;pass++) for(int i=0;i<L;i++)
            {
                float t=i/(L-1f); V al=(line[Math.Min(i+1,L-1)]-line[Math.Max(i-1,0)]).Normalized(),sd=P(-al.Y,al.X,0); float w=Mix(w0,w1,t)*Mix(end,1,Pow(Sin(PI*Mix(.04f,.96f,t)),.6f));
                for(int j=0;j<N;j++){ float e=(j-2)/2f; V a=line[i]+sd*(w*e); v.Add(Out(P(a.X,a.Y,Lx(a.X,a.Y)+(pass==0?lift*(1-.6f*e*e):-.0022f)))); }
            }
            Grid(f,L,N,false,false); Grid(f,L,N,false,false,L*N); for(int i=0;i<L-1;i++) foreach(int j in new[]{0,N-1}) f.Add(new[]{i*N+j,(i+1)*N+j,L*N+(i+1)*N+j,L*N+i*N+j}); foreach(int i in new[]{0,L-1}) for(int j=0;j<N-1;j++) f.Add(new[]{i*N+j,i*N+j+1,L*N+i*N+j+1,L*N+i*N+j});
            m.Emit(v,f,mat,70,null,0);
        }
        bool parted=part==HeadPart.Face; Mat Paint(uint h)=>parted?new(h,0,.12f):new(h,0,.12f,0,0,0,0,1,s.Skin); var crease=new Mat(0x5e4644,0,.1f,0,0,0,0,1);
        if(c.MarkHex!=0)
        {
            var ink=Paint(c.MarkHex); foreach(int q in Sides) switch(c.Mark)
            {
                case FaceMark.Tears: Stroke(new[]{.036f,.046f,.041f,.062f,.051f,.082f},.0040f,.0022f,ink,q); Stroke(new[]{.041f,-.0175f,.040f,-.036f,.046f,-.062f},.0050f,.0020f,ink,q); Stroke(new[]{.057f,-.0155f,.058f,-.030f,.063f,-.046f},.0032f,.0014f,ink,q); break;
                case FaceMark.Crescents: Stroke(new[]{.082f,.020f,.0865f,-.004f,.078f,-.028f,.060f,-.042f},.0042f,.0018f,ink,q); Stroke(new[]{.022f,.056f,.030f,.068f,.044f,.075f},.0026f,.0014f,ink,q); break;
                case FaceMark.Stripes: Stroke(new[]{.090f,-.016f,.076f,-.022f,.060f,-.020f},.0046f,.0018f,ink,q); Stroke(new[]{.086f,-.034f,.072f,-.040f,.056f,-.036f},.0042f,.0016f,ink,q); Stroke(new[]{.014f,.062f,.030f,.068f,.050f,.064f},.0038f,.0018f,ink,q); Stroke(new[]{.010f,.078f,.024f,.084f,.040f,.081f},.0034f,.0016f,ink,q); break;
                case FaceMark.Dots: for(int i=0;i<3;i++) Stroke(new[]{.042f+.012f*i,-.021f+.0015f*i,.0445f+.012f*i,-.0235f+.0015f*i},.0027f-.0005f*i,.0027f-.0005f*i,ink,q,.0008f,.7f); break;
                case FaceMark.Brow: Stroke(new[]{.0015f,.050f,.010f,.062f,.012f,.084f},.0036f,.0020f,ink,q); Stroke(new[]{.050f,-.022f,.062f,-.034f,.074f,-.052f},.0044f,.0018f,ink,q); break;
                case FaceMark.Claws: if(q>0) for(int i=0;i<3;i++){ float o=.0125f*i; Stroke(new[]{.028f+o,-.026f-.003f*i,.040f+o,-.042f-.002f*i,.045f+o*.8f,-.066f+.004f*i},.0036f,.0014f,ink,-1); } Stroke(new[]{.004f,.060f,.016f,.066f,.034f,.062f},.0036f,.0016f,ink,q); break;
            }
        }
        if(c.Age>.2f) foreach(int q in Sides)
        {
            float a=Min(1,c.Age+.2f); Stroke(new[]{0f,.053f,.022f,.0560f,.046f,.0515f},.0011f*a,.0008f*a,crease,q,.0004f); if(c.Age>.45f) Stroke(new[]{0f,.066f,.020f,.0690f,.040f,.0650f},.0011f*a,.0008f*a,crease,q,.0004f);
            Stroke(new[]{wing+.007f,wingy+.004f,wing+.0145f,wingy-.010f,half0+.0075f,my-.003f},.0013f*a,.0009f*a,crease,q,.0004f); Stroke(new[]{.0045f,.0300f,.0060f,.0400f},.0010f*a,.0007f*a,crease,q,.0004f);
            Stroke(new[]{eye.X-wide*.7f,-low-.0050f,eye.X,-low-.0088f,eye.X+wide*.75f,-low-.0045f},.0010f*a,.0008f*a,crease,q,.0003f);
            if(c.Age>.45f) for(int i=0;i<2;i++) Stroke(new[]{eye.X+wide*1.12f,.002f-.005f*i,eye.X+wide*1.12f+.0085f,.0045f-.010f*i},.0009f,.0006f,crease,q,.0003f);
        }
        if(c.Freckles>0){ var dot=new Mat(0x7c5a48,0,.1f,0,0,0,0,1); int n=(int)(18*c.Freckles); for(int i=0;i<n;i++){ float t=(i+.5f)/n*2-1,x=t*.074f+Rand(-.003f,.003f),y=-.021f-.010f*Abs(t)+Rand(-.011f,.008f),r=Rand(.0009f,.0017f); Stroke(new[]{x,y,x+r,y-r*.6f},r,r,dot,1,.0004f,.8f); } }
        var weal=new Mat(0xa8867e,0,.35f,0,0,0,0,1); var cutc=new Mat(0x70504e,0,.1f,0,0,0,0,1);
        void Weal(params float[] xy){ var b=new float[xy.Length]; for(int i=0;i<b.Length;i++) b[i]=xy[i]+(i%2==0?.0016f:-.0006f); Stroke(b,.0030f,.0020f,cutc,1,.0005f); Stroke(xy,.0021f,.0013f,weal,1,.0014f); }
        if(c.Scar==1){ Weal(.036f,.066f,.044f,.044f,.049f,.020f); Weal(.052f,-.0165f,.058f,-.032f,.060f,-.052f); }
        if(c.Scar==2){ Weal(-.036f,-.024f,-.056f,-.034f,-.080f,-.040f); for(int i=0;i<3;i++){ float x=-.046f-.012f*i; Weal(x+.002f,-.0225f-.003f*i,x-.002f,-.0365f-.003f*i); } }
        if(c.Scar==3){ Weal(.0135f,my+.022f,.0150f,my+.010f,.0190f,my-.004f,.0180f,my-.020f); }
        // Lips are laid on as their own thin strokes, so thinning never smears them.
        if(!ghoul)
        {
            Mat LipMat(uint own,uint plain,float gloss,float lift)=>c.Lips!=0?new Mat(lift>1?Lift(Shade(c.Lips,lift)):c.Lips,0,gloss,0,0,0,0,1,s.Skin):new Mat(plain,0,gloss,0,0,0,0,man?1:0); var upper=LipMat(c.Lips,man?0x8a6258u:0xa84c54u,.18f,1); var lower=LipMat(c.Lips,man?0x93695fu:0xc0646au,man?.2f:.45f,1.08f);
            Lay(Trace(17,t=>{ float x=Mix(-half0,half0,t),k=Abs(x)/half0,y=my+.0030f*Sqrt(c.Upper)*(1-k*k)-.0012f*Bell(x,.0032f)+smile*k*k; return P(x,y,Lx(x,y)+.0002f); }),TaperRow(17,t=>{ float k=Abs(t*2-1); return M(.0043f,.0032f)*c.Upper*(1-Pow(k,2.4f))*(1-.16f*Bell(k,.12f)); }),upper,7,.55f,Z);
            Lay(Trace(15,t=>{ float x=Mix(-half0*.86f,half0*.86f,t),k=Abs(x)/(half0*.86f),y=my-.0044f*Sqrt(c.Lower)*(1-k*k)+smile*.8f*k*k; return P(x,y,Lx(x,y)+.0004f); }),TaperRow(15,t=>M(.0058f,.0042f)*c.Lower*(1-Pow(Abs(t*2-1),2.2f))),lower,7,.6f,Z);
            Lay(Trace(17,t=>{ float x=Mix(-half0,half0,t),k=Abs(x)/half0,y=my+.0002f-.0008f*Bell(x,.004f)+smile*k*k*1.05f; return P(x,y,Lx(x,y)+.0020f*(1-k*k)+.0008f); }),TaperRow(17,t=>.0011f*(1-.6f*Pow(Abs(t*2-1),3))),new Mat(0x4a1f24,0,.1f),5,.8f,Z);
        }
        // Eyes: painted, with a shadow from the upper lid, a bright lower iris and two lights.
        uint ic=s.Eye&0xffffff; bool glow=(s.Eye>>24&1)!=0;
        if(!glow && ic==0x2b1f1a){ uint h=s.HairColor; ic=(h>>16&255)+(h>>8&255)>300?0x3f7fc0u:(h&255)>40?0x4a7a4au:0x7a4a26u; }
        if(parted) ic=0x808080;
        Color dark=Hex(Shade(ic,.36f)),mid=Hex(ic),lit=Hex(Lift(Lift(Shade(ic,1.35f)))); float iris=M(.0126f,.0099f)*Mix(1,Sqrt(g.W*g.H),.35f)*g.Iris;
        foreach(int side in Sides)
        {
            V e=P(side*eye.X,0,eye.Z); var v=new List<V>(); var f=new List<int[]>(); const int A=30,N=40;
            for(int i=0;i<A;i++) for(int j=0;j<N;j++){ float a=Mix(.012f,1.05f,Pow(i/(A-1f),1.25f)),b=j*Tau/N; v.Add(e+P(Sin(a)*Cos(b),Sin(a)*Sin(b),Cos(a))*R); }
            for(int i=0;i<v.Count;i++) v[i]=Out(v[i]); Grid(f,A,N,false,true); var cap=new int[N]; for(int j=0;j<N;j++) cap[j]=j; f.Add(cap); var tail=new int[N]; for(int j=0;j<N;j++) tail[j]=(A-1)*N+j; f.Add(tail);
            float ix=side*eye.X-side*.0012f,iy=M(.0022f,.0010f)*(1-.8f*g.Hood)+g.Look;
            m.Emit(v,f,new Mat(0xe6dcd2,0,.55f,glow?.35f:.12f),180,(p,_,k0)=>
            {
                p=To(p); var k=k0; float dx=p.X-ix,dy=p.Y-iy,r=Sqrt(dx*dx+dy*dy)/iris; k=k.Lerp(Hex(0x8a6e74),.75f*Smooth(up-.0075f,up-.001f,p.Y));
                if(parted) return k;
                if(r<1.12f)
                {
                    var h=dark.Lerp(mid,Smooth(.55f,-.35f,dy/iris)).Lerp(lit,.85f*Smooth(-.1f,-.75f,dy/iris)*Smooth(1,.7f,r)); if(g.Slit?Pow(dx/(iris*.17f),2)+Pow(dy/(iris*.80f),2)<1:r<.42f) h=glow && !g.Slit?mid.Lerp(Colors.White,.5f):Hex(0x120c10); else if(r>.84f) h=h.Lerp(Hex(0x1a1014),.8f*Smooth(.84f,.95f,r));
                    k=h.Lerp(k,Smooth(1,1.12f,r));
                }
                if(Pow((p.X-ix+.0042f)/.0030f,2)+Pow((dy-.0040f)/.0034f,2)<1) return Colors.White;
                return Pow((p.X-ix-.0040f)/.0017f,2)+Pow((dy+.0046f)/.0017f,2)<1?new Color(.95f,.95f,1):k;
            },0);
            if(parted)
            {
                // The iris is a lens of its own, so that the game can colour it; its lights stay white.
                void Lens(float cx,float cy,float rx,float ry,float lift,Mat mat,Func<V,V,Color,Color> paint)
                {
                    const int K=9,Q=30; var lv=new List<V>(); var lf=new List<int[]>();
                    for(int pass=0;pass<2;pass++) for(int i=0;i<K;i++) for(int j=0;j<Q;j++)
                    { float a=j*Tau/Q,k=Max(.02f,i/(K-1f)),x=cx+Cos(a)*rx*k,y=cy+Sin(a)*ry*k,dx=x-e.X; lv.Add(Out(P(x,y,e.Z+Sqrt(Max(0,(R+lift)*(R+lift)-dx*dx-y*y))-(pass==0?0:.0014f)))); }
                    Grid(lf,K,Q,false,true); Grid(lf,K,Q,false,true,K*Q); Cap(lv,lf,0,Q); Cap(lv,lf,K*Q,Q); for(int j=0;j<Q;j++) lf.Add(new[]{(K-1)*Q+j,(K-1)*Q+(j+1)%Q,(2*K-1)*Q+(j+1)%Q,(2*K-1)*Q+j});
                    m.Emit(lv,lf,mat,180,paint,0);
                }
                Lens(ix,iy,iris*1.02f,iris*1.02f,.0005f,new Mat(0x808080,0,.55f,.12f,0,0,0,4),(p,_,k0)=>
                {
                    p=To(p); float dx=p.X-ix,dy=p.Y-iy,r=Sqrt(dx*dx+dy*dy)/iris; var h=dark.Lerp(mid,Smooth(.55f,-.35f,dy/iris)).Lerp(lit,.85f*Smooth(-.1f,-.75f,dy/iris)*Smooth(1,.7f,r));
                    if(g.Slit?Pow(dx/(iris*.17f),2)+Pow(dy/(iris*.80f),2)<1:r<.42f) h=Hex(0x120c10); else if(r>.84f) h=h.Lerp(Hex(0x1a1014),.8f*Smooth(.84f,.95f,r));
                    float sh=1-.45f*Smooth(up-.0075f,up-.001f,p.Y); return new Color(h.R*sh,h.G*sh,h.B*sh);
                });
                var spark=new Mat(0xffffff,0,.55f,.35f); Lens(ix-.0042f,iy+.0040f,.0028f,.0032f,.0010f,spark,null); Lens(ix+.0040f,iy-.0046f,.0016f,.0016f,.0010f,spark,null);
            }
            // Lash line, its flick, and a faint lower lash.
            float Zl(float x,float y)=>eye.Z+Sqrt(Max(0,(R+.0030f)*(R+.0030f)-(x-eye.X)*(x-eye.X)-y*y)); var ink=new Mat(man?0x2a1c1cu:0x140e12u,0,.2f);
            float a0=eye.X-wide*.93f,a1=eye.X+wide*1.0f;
            Lay(Trace(13,t=>{ float x=Mix(a0,a1,t),y=Hi(x)+.0002f; return P(side*x,y,Zl(x,y)+.0004f+.0014f*g.Hood); }),TaperRow(13,t=>M(.0021f,.0013f)*g.Lash*(1+.3f*c.ShadowK)*(.35f+.65f*Sin(PI*Min(1,t*.72f+.12f)))),ink,6,.8f);
            float ue=U(a1),end=Line(Min(1,ue)),fl=(M(1,.42f)+.35f*c.ShadowK)*g.Flick;
            if(fl>.3f) Lay(new[]{P(side*(a1-.006f),Hi(a1-.006f),Zl(a1-.006f,0)+.0008f),P(side*(a1+.001f),end+.0022f*g.Wing,Zl(a1,0)+.0010f),P(side*(a1+.0062f*fl),end+.0060f*g.Wing*Mix(1,fl,.6f),Zl(a1+.004f*fl,0)-.0008f)},new[]{M(.0019f,.0013f)*g.Lash,M(.0017f,.0011f)*g.Lash,.0003f},ink,6,.7f,null,8);
            if(g.Lashes && !man) for(int i=0;i<4;i++){ float x=eye.X+wide*(.30f+.20f*i),y=Hi(x); Lay(new[]{P(side*x,y,Zl(x,y)+.0004f),P(side*(x+.0016f+.0006f*i),y+.0030f,Zl(x,y)+.0028f),P(side*(x+.0040f+.0014f*i),y+.0062f-.0006f*i,Zl(x,y)+.0036f)},new[]{.0013f,.0010f,.0002f},ink,5,.7f,null,5); }
            // Brow: a flat, tapering stroke that follows the forehead; elven ones sweep on past the temple.
            var bm=new Mat(s.HairColor==0?0x2a1c18u:Shade(s.HairColor,c.Reach>0?.92f:(s.HairColor>>16&255)>144?.62f:.85f),0,.12f,0,5);
            if(parted) bm=new Mat(Shade(0x808080,.80f),0,.12f,0,5,0,0,3);
            float b0=M(.0165f,.0150f),b1=M(.080f,.082f),by=M(.0345f,.0265f)+c.BrowY,arch=M(.0085f,.0055f)*c.Arch,slope=M(.02f,.12f)+c.Slope;
            var brow=Trace(9,t=>{ float x=Mix(b0,b1,t),y=by+arch*Sin(PI*Pow(t,.8f)*.95f)+slope*(x-b0)*.35f-.004f*t*t; return Out(P(side*x,y,FrontOf(Face,x,y)+.0012f)); }).ToList();
            if(c.Reach>0){ V last=brow[^1],run=(brow[^1]-brow[^3]).Normalized(); brow.RemoveAt(brow.Count-1); brow.Add(last+P(side*.004f,.002f,.004f)); brow.Add(last+(P(side*.036f,.016f,-.016f)+run*.010f)*c.Reach); brow.Add(last+(P(side*.078f,.044f,-.050f)+run*.010f)*c.Reach); brow.Add(last+(P(side*.112f,.078f,-.094f)+run*.010f)*c.Reach); }
            Clump(brow.ToArray(),M(.0052f,.0090f)*c.BrowT*(c.Reach>0?1.12f:1),.42f,.62f,0,.30f,bm,P(0,.02f,.0f),2,0,c.Reach>0?17:12);
            if(tusk) Lay(new[]{P(side*.021f,my-.010f,.113f+mz),P(side*.025f,my+.002f,.127f+mz),P(side*.027f,my+.019f,.127f+mz)},new[]{.0062f,.0056f,.0008f},Bone,8,1,null,8);
        }
        if(c.Ring) Lay(Trace(17,t=>{ float a=t*Tau; return P(Sin(a)*.0062f,wingy-.0062f+Cos(a)*.0066f,tipz-.0010f-.0015f*Cos(a)); }),new[]{.0013f,.0013f},Gold,6);
        if(ghoul) Fangs(t=>Out(P(Mix(-.02f,.02f,t),my+.002f,.122f-.05f*Pow(t-.5f,2))),5,.012f,.0042f);
    }
    static float[] TaperRow(int n,Func<float,float> f){ var r=new float[n]; for(int i=0;i<n;i++) r[i]=Max(.0003f,f(i/(n-1f))); return r; }
    static float Sign(float x)=>x<0?-1:1;
}

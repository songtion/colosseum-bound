using Godot;
using System;
using V=Godot.Vector2;

/// <summary>Painted frames, carved stone and enamel buttons for the whole interface.
/// The textures are computed once at the first draw and tinted per panel.</summary>
static class UiSkin
{
    public const int Big=26, Thin=11;
    static ImageTexture big, thin, stone, enamel, shade;
    static float Hash(int x,int y,int n){ x=((x%n)+n)%n; y=((y%n)+n)%n; uint h=(uint)(x*374761393+y*668265263+n*69069); h=(h^h>>13)*1274126177; return ((h^h>>16)&0xffff)/65535f; }
    /// <summary>Value noise that repeats every n cells, so the stone tiles without a seam.</summary>
    static float Noise(float x,float y,int n)
    {
        int i=(int)MathF.Floor(x),j=(int)MathF.Floor(y); float u=x-i,v=y-j; u=u*u*(3-2*u); v=v*v*(3-2*v);
        return Mathf.Lerp(Mathf.Lerp(Hash(i,j,n),Hash(i+1,j,n),u),Mathf.Lerp(Hash(i,j+1,n),Hash(i+1,j+1,n),u),v);
    }
    static float Step(float a,float b,float x){ float t=Math.Clamp((x-a)/(b-a),0,1); return t*t*(3-2*t); }
    static ImageTexture Bake(int w,int h,Func<float,float,Color> f)
    {
        var im=Image.CreateEmpty(w,h,false,Image.Format.Rgba8);
        for(int y=0;y<h;y++) for(int x=0;x<w;x++) im.SetPixel(x,y,f(x+.5f,y+.5f));
        return ImageTexture.CreateFromImage(im);
    }
    /// <summary>Distance to the border of a square with cut corners.</summary>
    static float Edge(float x,float y,float n,float cut)
    {
        float a=Math.Min(x,n-x),b=Math.Min(y,n-y); return Math.Min(Math.Min(a,b),(a+b-cut)*.7071f);
    }
    static ImageTexture Frame(int n,float cut,float band,bool rivets)=>Bake(n,n,(x,y)=>
    {
        float d=Edge(x,y,n,cut); if(d<=0) return new Color(0,0,0,0);
        float e=.6f; V g=new V(Edge(x+e,y,n,cut)-Edge(x-e,y,n,cut),Edge(x,y+e,n,cut)-Edge(x,y-e,n,cut)).Normalized();
        float alpha=Math.Min(1,d*1.2f),sun=g.X*.45f+g.Y*.9f;      // positive on the side that faces the light
        // Height of the moulding across its width: a round roll, a groove, a fine inner bead.
        float slope=d<1.2f?0:d<band?MathF.Cos((d-1.2f)/(band-1.2f)*MathF.PI):d<band+1.4f?-1:d<band+3.6f?MathF.Cos((d-band-1.4f)/2.2f*MathF.PI):0;
        float k=d<1.2f?.10f:d<band?.74f+.52f*slope*sun:d<band+1.4f?.12f:d<band+3.6f?.62f+.45f*slope*sun:0;
        if(rivets)
        {
            float a=Math.Min(x,n-x)-13.5f,b=Math.Min(y,n-y)-13.5f,r=MathF.Sqrt(a*a+b*b);
            if(r<7.6f)
            {
                float sx=x<n/2f?a:-a,sy=y<n/2f?b:-b; float lift=1-r/7.6f; k=r>6.3f?.10f:r>4.6f?.62f-.05f*(sx+sy):.80f-.10f*(sx+sy)*(1-lift*.3f); if((sx+1.6f)*(sx+1.6f)+(sy+1.8f)*(sy+1.8f)<1.7f) k=1.5f;
                return new Color(k,k,k,1);
            }
        }
        if(d>=band+3.6f){ float s=.62f*(1-Step(band+3.6f,band+11,d)); return new Color(0,0,0,s); }
        k*=.88f+.24f*Noise(x*.35f,y*.35f,64); return new Color(k,k,k,alpha);
    });
    static void Make()
    {
        big=Frame(96,16,7.5f,true); thin=Frame(48,9,4.2f,false);
        stone=Bake(256,256,(x,y)=>
        {
            float u=x/256,v=y/256,c=Noise(u*5,v*5,5)*.45f+Noise(u*13,v*13,13)*.25f+Noise(u*34,v*34,34)*.18f+Noise(u*20,v*70,280)*.12f;
            float k=.70f+.62f*c; float vein=Math.Abs(Noise(u*7+c,v*7,7)-.5f); k*=.80f+.20f*Step(0,.035f,vein); return new Color(k,k*.985f,k*.97f,1);
        });
        enamel=Bake(64,64,(x,y)=>
        {
            float d=Edge(x,y,64,8); if(d<=0) return new Color(0,0,0,0);
            float t=y/64,k=Mathf.Lerp(1.12f,.60f,Step(.05f,1,t)); if(t<.46f) k+=.20f*(1-Step(.12f,.46f,t)); k*=.35f+.65f*Step(0,5,d); if(y>54) k+=.12f*Step(54,62,y);
            k*=.92f+.16f*Noise(x*.16f,y*.16f,32); return new Color(k,k,k,Math.Min(1,d*1.4f));
        });
        shade=Bake(8,64,(x,y)=>{ float t=Math.Abs(y/64-.5f)*2; return new Color(1,1,1,1-Step(.35f,1,t)); });
    }
    static void Patch(CanvasItem pen,ImageTexture t,Rect2 r,float m,Color c)
    {
        var size=t.GetSize(); m=Math.Min(m,Math.Min(r.Size.X,r.Size.Y)*.5f);
        RenderingServer.CanvasItemAddNinePatch(pen.GetCanvasItem(),r,new Rect2(V.Zero,size),t.GetRid(),new V(m,m),new V(m,m),RenderingServer.NinePatchAxisMode.Stretch,RenderingServer.NinePatchAxisMode.Stretch,true,c);
    }
    static Color Lift(Color c,float k)=>new(c.R*k,c.G*k,c.B*k,c.A);
    /// <summary>Stone in the given colour, laid in place so neighbouring panels share one slab.</summary>
    public static void Stone(CanvasItem pen,Rect2 r,Color c){ if(big==null) Make(); pen.DrawTextureRectRegion(stone,r,new Rect2(r.Position,r.Size),Lift(c,1.12f)); }
    public static void Panel(CanvasItem pen,Rect2 r,Color fill,Color trim,bool ornate)
    {
        if(big==null) Make();
        ornate&=r.Size.X>=84 && r.Size.Y>=56; var inner=r.Grow(ornate?-6:-3);
        pen.DrawRect(new Rect2(r.Position+new V(3,4),r.Size),new Color(0,0,0,.34f*fill.A));
        Stone(pen,inner,fill); if(ornate) Patch(pen,big,r,Big,Lift(trim,1.22f)); else Patch(pen,thin,r,Thin+4,Lift(trim,1.18f));
    }
    public static void Key(CanvasItem pen,Rect2 r,Color face,Color trim){ if(big==null) Make(); Patch(pen,enamel,r.Grow(-3),13,face); Patch(pen,thin,r,Thin+4,Lift(trim,1.2f)); }
    /// <summary>A gilded beam across the screen.</summary>
    public static void Beam(CanvasItem pen,Rect2 r,Color trim){ if(big==null) Make(); Patch(pen,enamel,r,r.Size.Y*.45f,Lift(trim,1.1f)); }
    /// <summary>A soft-edged dark band for announcements.</summary>
    public static void Band(CanvasItem pen,Rect2 r,Color c){ if(big==null) Make(); pen.DrawTextureRect(shade,r,false,c); }
}

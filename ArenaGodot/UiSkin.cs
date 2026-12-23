using Godot;
using System;
using V=Godot.Vector2;

/// <summary>Lays the pieces of UiForge out into windows, wells, tabs and buttons.
/// The look follows the first Warcraft III: worn iron, planks, bone, black panes and gold letters.</summary>
static class UiSkin
{
    const int Fine=UiForge.Fine;
    /// <summary>Menus outside the arena wear blue plates; everything in play wears dark red ones.</summary>
    public static bool Menu;
    static Color Lift(Color c,float k)=>new(c.R*k,c.G*k,c.B*k,c.A);
    static void Part(CanvasItem pen,Texture2D t,Rect2 to,float x,float y,float w,float h,Color c)=>pen.DrawTextureRectRegion(t,to,new Rect2(x*Fine,y*Fine,w*Fine,h*Fine),c);
    /// <summary>Corners stay as they are; the middle of each side repeats every unit, or stretches when unit is 0.</summary>
    static void Nine(CanvasItem pen,string name,Rect2 r,float m,float unit,Color c,bool middle=false,float scale=1)
    {
        var t=UiForge.Get(name); float w=t.GetWidth()/Fine,h=t.GetHeight()/Fine,k=Math.Min(scale,Math.Min(r.Size.X,r.Size.Y)/(2*m)),e=m*k,span=w-2*m;
        float x0=r.Position.X,y0=r.Position.Y,x1=r.End.X,y1=r.End.Y,lx=x1-x0-2*e,ly=y1-y0-2*e;
        Part(pen,t,new(x0,y0,e,e),0,0,m,m,c); Part(pen,t,new(x1-e,y0,e,e),w-m,0,m,m,c); Part(pen,t,new(x0,y1-e,e,e),0,h-m,m,m,c); Part(pen,t,new(x1-e,y1-e,e,e),w-m,h-m,m,m,c);
        float u=unit>0?unit:span; int nx=unit>0?Math.Max(1,(int)MathF.Round(lx/(u*k))):1,ny=unit>0?Math.Max(1,(int)MathF.Round(ly/(u*k))):1,turns=(int)(span/u);
        if(lx>.5f) for(int i=0;i<nx;i++){ float at=m+i%turns*u; Part(pen,t,new(x0+e+lx*i/nx,y0,lx/nx,e),at,0,u,m,c); Part(pen,t,new(x0+e+lx*i/nx,y1-e,lx/nx,e),at,h-m,u,m,c); }
        if(ly>.5f) for(int i=0;i<ny;i++){ float at=m+i%turns*u; Part(pen,t,new(x0,y0+e+ly*i/ny,e,ly/ny),0,at,m,u,c); Part(pen,t,new(x1-e,y0+e+ly*i/ny,e,ly/ny),w-m,at,m,u,c); }
        if(middle && lx>.5f && ly>.5f) Part(pen,t,new(x0+e,y0+e,lx,ly),m,m,span,h-2*m,c);
    }
    static void Shadow(CanvasItem pen,Rect2 r,float a){ if(a>0) pen.DrawRect(new Rect2(r.Position+new V(3,4),r.Size),new Color(0,0,0,.36f*a)); }
    /// <summary>Bronze and brass mean an ordinary border. Any livelier colour is a message and keeps its hue.</summary>
    static bool Quiet(Color c)=>c.S<.60f && c.H is >.03f and <.16f;

    /// <summary>A pane: riveted iron around a window, a shallow iron well around a line of text,
    /// or a bright rim when the colour of the border has something to say.</summary>
    public static void Panel(CanvasItem pen,Rect2 r,Color fill,Color trim,bool ornate)
    {
        bool window=ornate && r.Size.X>=200 && r.Size.Y>=112,quiet=Quiet(trim); Shadow(pen,r,fill.A);
        if(window)
        {
            Pane(pen,r.Grow(-9),fill); Nine(pen,"iron",r.Grow(2),32,32,Colors.White); if(!quiet) Nine(pen,"tip",r.Grow(-9),12,0,Lift(trim,.85f)); return;
        }
        Pane(pen,r.Grow(-2),fill); if(quiet) Nine(pen,"well",r,12,0,Colors.White); else Nine(pen,"tip",r,12,0,trim);
    }
    static void Pane(CanvasItem pen,Rect2 r,Color fill)
    {
        // Reds are enamel, like the tabs along the top; the rest is plain dark glass.
        if(fill.S>.55f && fill.V>.13f && r.Size.Y<130){ pen.DrawRect(r,new Color(0,0,0,fill.A)); Nine(pen,"face",r,12,0,Lift(fill,1.35f),true); }
        else pen.DrawRect(r,Lift(fill,.62f));
    }
    /// <summary>The bevelled steel square around a command icon.</summary>
    public static void Steel(CanvasItem pen,Rect2 r,Color c)=>Nine(pen,"steel",r,12,0,c);
    public static void Rim(CanvasItem pen,Rect2 r,Color c)=>Nine(pen,"tip",r,12,0,c);
    /// <summary>An empty slot: worn leather with a skull pressed into it.</summary>
    public static void Slot(CanvasItem pen,Rect2 r)
    {
        Nine(pen,"slot",r,12,0,Colors.White,true); float s=Math.Min(r.Size.X,r.Size.Y)*.62f; pen.DrawTextureRect(UiForge.Get("mark"),new Rect2(r.GetCenter()-new V(s,s)*.5f,new V(s,s)),false);
    }
    public static Color Plate(Color tint)
    {
        if(Quiet(tint) || tint.S<.35f) return Menu?new Color(.055f,.06f,.40f):new Color(.36f,.055f,.085f);
        if(tint.H<.16f || tint.H>.93f) return Menu?new Color(.62f,.045f,.05f):new Color(.80f,.075f,.045f); var c=tint.Darkened(.35f); return c;
    }
    /// <summary>A button: an iron bezel around a coloured plate.</summary>
    public static void Key(CanvasItem pen,Rect2 r,Color face,bool enabled,bool hot,bool held)
    {
        float k=Math.Min(1,Math.Min(r.Size.X,r.Size.Y)/40f); var plate=!enabled?new Color(.20f,.20f,.205f):Lift(Plate(face),held?.75f:hot?1.45f:1);
        Shadow(pen,r,1); var inner=r.Grow(-6.6f*k); pen.DrawRect(inner,Colors.Black); Nine(pen,"face",inner,10,0,plate,true,k); Nine(pen,"key",r,20,0,hot?new Color(1.35f,1.22f,.95f):enabled?Colors.White:new Color(.72f,.72f,.74f),false,k);
    }
    /// <summary>An iron band across the screen, with a pair of studs every so often.</summary>
    public static void Beam(CanvasItem pen,Rect2 r,float start=0)
    {
        var t=UiForge.Get("beam"); float w=160*r.Size.Y/20; for(float x=r.Position.X-start;x<r.End.X;x+=w) pen.DrawTextureRect(t,new Rect2(x,r.Position.Y,w,r.Size.Y),false);
        for(int i=0;i<6;i++) pen.DrawRect(new Rect2(r.Position.X,r.End.Y+i,r.Size.X,1),new Color(0,0,0,.5f-.085f*i));
    }
    /// <summary>Planks laid in place, so neighbouring parts share one wall.</summary>
    public static void Planks(CanvasItem pen,Rect2 r,Color c)
    {
        var t=UiForge.Get("planks"); for(float y=r.Position.Y;y<r.End.Y;y+=256) for(float x=r.Position.X;x<r.End.X;x+=256){ float w=Math.Min(256,r.End.X-x),h=Math.Min(256,r.End.Y-y); Part(pen,t,new(x,y,w,h),0,0,w,h,c); }
    }
    /// <summary>A window in the wall of the console: beams around a black pane.</summary>
    public static void Console(CanvasItem pen,Rect2 r){ pen.DrawRect(r.Grow(-8),new Color(.012f,.010f,.009f)); Nine(pen,"wood",r,32,32,Colors.White); }
    public static void Tusk(CanvasItem pen,float x,float top,float bottom,bool flip=false)
    {
        float h=290,w=36; pen.DrawTextureRectRegion(UiForge.Get("tusk"),new Rect2(x-w/2,top,flip?-w:w,bottom-top),new Rect2(0,0,w*Fine,Math.Min(h,bottom-top)*Fine));
    }
    /// <summary>A row of sharpened logs standing on a line.</summary>
    public static void Stakes(CanvasItem pen,float x0,float x1,float foot)
    {
        var t=UiForge.Get("stakes"); int n=Math.Max(1,(int)MathF.Round((x1-x0)/32)); float w=(x1-x0)/n; for(int i=0;i<n;i++) Part(pen,t,new(x0+i*w,foot-34,w,34),(i*3+1)%4*32,0,32,34,Colors.White);
    }
    /// <summary>Heavy chains that hold a window from above.</summary>
    public static void Chain(CanvasItem pen,float x,float top,float bottom)
    {
        var t=UiForge.Get("chain"); for(float y=bottom;y>top;y-=56){ float h=Math.Min(56,y-top); Part(pen,t,new(x-15,y-h,30,h),0,56-h,30,h,Colors.White); }
    }
    public static void Hang(CanvasItem pen,Rect2 r,float top=0){ float x=Math.Min(64,r.Size.X*.13f); Chain(pen,r.Position.X+x,top,r.Position.Y+7); Chain(pen,r.End.X-x,top,r.Position.Y+7); }
    public static void Skull(CanvasItem pen,V at,float size)=>pen.DrawTextureRect(UiForge.Get("skull"),new Rect2(at-new V(size,size)*.5f,new V(size,size)),false);
    /// <summary>The spearhead at the left of the chosen menu button.</summary>
    public static void Arrow(CanvasItem pen,V at,float size=44)=>pen.DrawTextureRect(UiForge.Get("arrow"),new Rect2(at.X-size*48/44,at.Y-size/2,size*48/44,size),false);
    static Texture2D shade;
    /// <summary>A soft-edged dark band for announcements.</summary>
    public static void Band(CanvasItem pen,Rect2 r,Color c)
    {
        if(shade==null){ var im=Image.CreateEmpty(4,64,false,Image.Format.Rgba8); for(int y=0;y<64;y++){ float t=Math.Clamp((Math.Abs((y+.5f)/64-.5f)*2-.35f)/.65f,0,1); for(int x=0;x<4;x++) im.SetPixel(x,y,new Color(1,1,1,1-t*t*(3-2*t))); } shade=ImageTexture.CreateFromImage(im); }
        pen.DrawTextureRect(shade,r,false,c);
    }
}

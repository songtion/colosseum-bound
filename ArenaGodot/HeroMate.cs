using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using V=Godot.Vector3;

/// <summary>A fellow gambler in the cellar: hooded travelling coat, sash, purse and a fan of cards.
/// The cloth takes the player's colour; the head is one of the roster's human faces. Faces +Z.</summary>
public static class HeroMate
{
    static readonly Mat Coat=new(0x808080,0,.1f,0,1,0x4a4a4a,0x9a9a9a,2),Lining=new(0x2c2028,0,.08f,0,1),Sash=new(0x6b4626,0,.2f,0,2),Gold=new(0xd4a048,.92f,.65f),Skin=new(0xb98363,0,.3f),Nail=new(0xc9a08c,0,.5f),Boot=new(0x2d201b,0,.3f,0,2),Paper=new(0xe6dcc0,0,.2f),Red=new(0xa8241e,0,.2f);

    public static Dictionary<string,Sculpt> Build()
    {
        Seed(77); var b=new Sculpt();
        // Coat in one draped piece, open at the front, with deep folds towards the hem.
        V Drape(float u,float v)
        {
            float a=(u-.5f)*Tau*.94f,y=Mix(1.44f,.07f,v),fold=1+.13f*Smooth(.25f,1,v)*Sin(a*9+.6f*Sin(a*3))+.045f*Smooth(.3f,1,v)*Sin(a*17);
            float r=Curve(v,(0,.085f),(.05f,.125f),(.14f,.225f),(.20f,.235f),(.36f,.19f),(.42f,.195f),(.7f,.285f),(1,.36f))*fold;
            return P(Sin(a)*r*1.06f,y,-Cos(a)*r*.86f*-1+.0f)*P(1,1,-1)*P(1,1,-1);
        }
        b.Shell((u,v)=>{ var p=Drape(u,v); return P(p.X,p.Y,-p.Z); },72,40,.018f,Coat,P(0,.8f,0),false,"u0 u1 v1",.035f,.010f,Gold);
        b.Lathe(new[]{(.10f,.20f,.17f),(.5f,.185f,.155f),(.92f,.175f,.15f),(1.30f,.18f,.14f),(1.42f,.09f,.08f)},Lining,24);
        b.Lathe(new[]{(-.05f,.205f,.18f),(-.04f,.225f,.20f),(.04f,.225f,.20f),(.05f,.205f,.18f)},Sash,30,2.1f,P(0,.93f,0)); b.Dome(P(0,.93f,.205f),Z,.045f,Gold,.45f,16);
        // Cowl thrown back over the shoulders, with a clasp.
        b.Sweep(Enumerable.Range(0,15).Select(i=>{ float a=(i/14f-.5f)*Tau*.86f; return P(Sin(a)*.155f,1.385f+.05f*Cos(a)+.012f*Sin(a*5),-Cos(a)*.125f-.015f); }).ToArray(),Enumerable.Range(0,15).Select(i=>.026f+.032f*Sin(PI*i/14f)).ToArray(),Coat,12,.8f,Y);
        b.Sweep(new[]{P(0,1.46f,-.13f),P(0,1.36f,-.25f),P(0,1.18f,-.28f),P(0,1.05f,-.255f)},new[]{.10f,.13f,.085f,.004f},Coat,16,.55f,P(0,.3f,1),12);
        b.Dome(P(0,1.345f,.150f),P(0,.3f,1),.026f,Gold,.6f,14); b.Dome(P(0,1.35f,.164f),P(0,.3f,1),.013f,new(0xff3a22,0,.8f,.6f),.7f,10);
        foreach(int s in new[]{-1,1})
        {
            V sh=P(s*.165f,1.315f,0),el=P(s*.30f,1.07f,.0f),wr=P(s*.19f,1.02f,.27f);
            b.Sweep(new[]{sh,sh.Lerp(el,.5f)+P(s*.035f,.02f,-.01f),el,el.Lerp(wr,.5f),wr},new[]{.075f,.078f,.066f,.068f,.082f},Coat,16,1,null,16,2,.03f); b.Lathe(new[]{(-.010f,.080f),(-.006f,.090f),(.006f,.090f),(.010f,.080f)},Gold,24,wr-(wr-el).Normalized()*.008f,new Basis(Y.Cross((wr-el).Normalized()).Normalized(),Y.AngleTo(wr-el)));
            // The right hand holds the cards, the left hangs loose; both carried on the line of the forearm.
            V f=(wr-el).Normalized(),inner=(P(-s,0,-.4f)-f*f.Dot(P(-s,0,-.4f))).Normalized(),x=inner*-s; var hand=new Sculpt();
            if(s<0) HeroHands.Open(hand,s,Skin,Nail,.58f,.95f,null,1.55f,.3f); else HeroHands.Open(hand,s,Skin,Nail,.58f,.95f);
            b.Take(hand,new Basis(x,f.Cross(x),f),wr+f*.080f);
        }
        // Cards in the right hand, purse on the hip.
        for(int i=0;i<4;i++){ var t=Turn(Z,.5f-.3f*i)*Turn(X,-.25f); V c=P(-.13f,1.10f,.375f+.004f*i); b.Block(P(.062f,.092f,.0025f),Paper,c+t*P(0,.05f,0),t,.004f); b.Block(P(.02f,.02f,.0035f),i%2==0?Red:Boot,c+t*P(0,.05f,0),t*Turn(Z,PI/4),.002f); }
        b.Lathe(new[]{(-.09f,.02f),(-.08f,.055f),(-.03f,.068f),(.03f,.045f),(.05f,.022f),(.07f,.036f)},Sash,16,P(.21f,.80f,.12f)); b.Lathe(new[]{(-.008f,.026f),(0,.032f),(.008f,.026f)},Gold,14,P(.21f,.85f,.12f));
        foreach(int s in new[]{-1,1}) b.Sweep(new[]{P(s*.10f,.16f,0),P(s*.10f,.055f,.03f),P(s*.11f,.04f,.19f)},new[]{.07f,.065f,.045f},Boot,14,.85f,Y,9);
        return new(){["Robe"]=b};
    }
    /// <summary>The figure for the cellar, looking along -Z like the player's camera.</summary>
    public static Node3D Figure(int id,Color hue)
    {
        var root=new Node3D(); var turned=new Node3D{Rotation=new(0,PI,0)}; root.AddChild(turned);
        var men=Enumerable.Range(0,FighterLooks.All.Length).Where(i=>FighterLooks.All[i].Face==LookFace.Human).ToArray(); int who=men[Math.Abs(id*7+3)%men.Length]; var look=FighterLooks.All[who];
        var paint=HeroModels.Finish(); paint.SetShaderParameter("drawn",HeroModels.Drawn); paint.SetShaderParameter("tone_cloth",new V(hue.R,hue.G,hue.B)*.62f); paint.SetShaderParameter("tone_skin",new V((look.Skin>>16&255)/255f,(look.Skin>>8&255)/255f,(look.Skin&255)/255f));
        void Wear(Mesh m,V at)=>turned.AddChild(new MeshInstance3D{Mesh=m,Position=at,MaterialOverride=paint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        var mix=HeroMix.Ready?HeroMix.Draw(who.ToString(),id):null; if(mix!=null) HeroModels.Tint(paint,mix);
        Wear(HeroModels.Parts("mate-0")["Robe"],V.Zero); foreach(string part in mix==null?new[]{"head-look-"+who}:new[]{mix.Face,mix.Hair,mix.Beard,mix.Wear}) foreach(var m in HeroModels.Parts(part).Values) Wear(m,P(0,1.525f,.02f)); return root;
    }
}

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// What each class and each plain garment of Looks.cs is made of.
public sealed partial class HeroBody
{
    /// <summary>Outfits: 0-7 are the classes, then Leather, Sack, Rags, Bare and Robe.</summary>
    public static Dictionary<string,Sculpt> Build(string outfit,char shape)
    {
        Seed(outfit[0]*7+shape);
        Dictionary<string,Sculpt> Headless(Dictionary<string,Sculpt> p){ foreach(var n in new[]{"Head","Cape"}) p.Remove(n); return p; }
        if(outfit=="1" && shape!=Bones) return Headless(HeroPaladin.Build(false));
        if(outfit=="6" && shape!=Woman) return Headless(HeroBerserker.Build(false));
        var b=new HeroBody(shape);
        foreach(var n in new[]{"Chest","Belt","Tabard"}) b.parts[n]=new();
        foreach(int s in Sides) foreach(var n in new[]{"Thigh","Shin","Boot","Arm","Bracer","Fist","Open"}) b.parts[Side(s)+n]=new();
        switch(outfit)
        {
            case "0": b.Rogue(); break; case "2": b.Hoplite(); break; case "3": b.Thief(); break;
            case "4": b.Dancer(); break; case "1": case "5": b.Knight(); break; case "7": b.Mage(); break;
            case "Sack": b.Sack(); break; case "Rags": b.Rags(); break;
            case "Bare": b.Pit(); break; case "Robe": b.Robe(); break; default: b.Hunter(); break;
        }
        return b.parts;
    }

    void Rogue()
    {
        Neck(); Vest(Hide,-.1f,.55f,.016f,.003f,"v0 v1",Strap);
        var m=At("Chest");
        // Overlapping scales of boiled leather down the front.
        for(int row=0;row<5;row++) for(int i=0;i<7;i++)
        {
            float a=(i-3+.5f*(row%2))*.3f,y=.42f-row*.085f; V c=Hug(a,y,.03f),n=P(Sin(a),.12f,Cos(a)).Normalized(),x=Y.Cross(n).Normalized();
            m.Prism(new V2[]{new(-.034f,.035f),new(.034f,.035f),new(.034f,-.02f),new(0,-.052f),new(-.034f,-.02f)},-.006f,.008f,row%2==0?Leather:Hide,.004f,.005f,new Basis(x,n.Cross(x),n),c);
            m.Dome(c+n*.009f+Y*.018f,n,.007f,Iron,.6f,6);
        }
        Mantle(Cloth,Deep,.16f); foreach(int s in Sides) Pauldron(s,Hide,Iron,2,s>0?.98f:.90f,Brass); Scarf(Deep,.05f,2,.9f); Baldric(1,Strap,Brass);
        for(int i=0;i<4;i++)
        {
            // Throwing knives across the chest.
            float t=.3f+i*.14f; V c=Hug(Mix(-.6f,.65f,t),Mix(.52f,.06f,t),.045f);
            m.Block(P(.018f,.05f,.012f),Leather,c+Y*.04f,Turn(Z,.5f),.004f); m.Sweep(new[]{c+P(.0f,.015f,0),c+P(.028f,-.06f,0)},new[]{.015f,.001f},Steel,4,.4f,Z,0,2,.05f,20);
        }
        foreach(int s in Sides){ ArmSkin(s,-.44f); ForearmSkin(s); }
        Sleeves(Deep,.24f,1,Strap); Strips(Hide,"Arm",.25f,.084f,3); Bracers(Leather,Iron,Strap,0,Iron); Hands(Hide);
        Belt(Leather,Brass); Pouch(-1.1f); Pouch(1.25f,.85f); Skirt(Hide,Cloth,Strap,.25f,8,.9f); Apron(Cloth,Deep,.34f,.1f);
        Trousers(Trouser,.95f); Boots(Hide,Leather,Strap,false,Iron);
    }
    void Thief()
    {
        Neck(); Vest(Cloth,-.1f,.54f,.01f,.006f,"v0",Deep);
        var m=At("Chest");
        m.Shell((u,v)=>Coat(.09f+u*.82f,v,-.07f,.53f,.026f,.003f),36,18,.012f,Strap,P(0,.3f,0),false,"v0 v1 u0 u1",.018f,.009f,Leather);
        for(int i=0;i<4;i++) m.Sweep(new[]{Hug(-.5f,.12f+.1f*i,.034f),Hug(0,.09f+.1f*i,.03f),Hug(.5f,.12f+.1f*i,.034f)},new[]{.008f,.008f},Rope,6,1,null,9);
        m.Shell((u,v)=>Coat(.13f+u*.07f,v,.1f,.22f,.044f,0),6,6,.008f,Patch,P(0,.2f,0),false,"v0 v1 u0 u1",.006f,.005f,Rope);
        Scarf(Deep,.0f,3); Baldric(-1,Leather,Iron,.056f,.032f);
        for(int i=0;i<4;i++)
        {
            float t=.25f+i*.17f; V c=Hug(Mix(.6f,-.7f,t),Mix(.5f,.04f,t),.055f); var r=Turn(Y,Atan2(c.X,c.Z))*Turn(Z,-.5f);
            m.Block(P(.05f,.06f,.035f),Hide,c,r,.01f); m.Block(P(.054f,.028f,.04f),Leather,c+r*P(0,.022f,0),r,.007f); m.Dome(c+r*P(0,.01f,.021f),r*Z,.007f,Brass,.6f,6);
        }
        Pauldron(-1,Leather,Rust,2,.9f);
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); }
        Sleeves(Cloth,.1f,1,null,true); Strips(Linen,"Arm",.25f,.078f,3); Bracers(Strap,Rust,Leather); Hands(Skin);
        Belt(Leather,Rust); Pouch(-.9f,1.15f); Pouch(-1.7f); Pouch(1.0f); Skirt(Deep,Leather,Rust,.2f,8,1f); Apron(Cloth,Deep,.3f,.1f,true);
        Trousers(Trouser,1.02f); Boots(Leather,Strap,Rope);
    }
    void Dancer()
    {
        if(fem) Vest(Deep,-.1f,.5f,.008f,.003f,"v1",Gold); TrunkSkin();
        var m=At("Chest");
        // Crossed sash, one hardened shoulder, coin chain.
        m.Shell((u,v)=>Coat(u,v,-.09f,.2f,.018f,.007f),40,12,.012f,Cloth,P(0,.1f,0),true,"v1",.018f,.008f,Deep);
        for(int i=0;i<4;i++) m.Ribbon(Loop(34,a=>Hug(a,-.02f+.06f*i+.022f*Sin(a+i*1.7f),.034f)),Out(34),.04f,.01f,i%2==0?Deep:Cloth,true);
        foreach(int k in Sides) Baldric(k,k>0?Cloth:Leather,Brass,k>0?.085f:.045f,k>0?.018f:.03f);
        var chain=Trace(22,t=>Hug(Mix(-1.1f,1.1f,t),.49f-.09f*Sin(PI*t),.024f));
        for(int i=0;i<22;i++) m.Dome(chain[i],Flat(chain[i]),i%5==2?.02f:.011f,Gold,.45f,8);
        Pauldron(1,Leather,Brass,3,1.02f); Scarf(Cloth,.012f,2);
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); }
        Strips(Linen,"Bracer",.07f,.076f,8); Bracers(Leather,Brass,Strap); Hands(Skin);
        foreach(int s in Sides) At(Side(s)+"Arm").Ribbon(Loop(24,a=>P(Sin(a)*.088f*g,-.27f,Cos(a)*.088f*g)),Out(24),.034f,.011f,Brass,true);
        Belt(Cloth,Gold,.1f); Pouch(-1.3f,.9f); Apron(Cloth,Brass,.5f,.1f,false,.42f);
        // Loose sash tails on the hip.
        var b=At("Belt"); foreach(int k in new[]{0,1}) b.Shell((u,v)=>P(.2f*g+.05f*v+.02f*k+(u-.5f)*.03f,.03f-v*(.42f-.08f*k),.1f+(u-.5f)*.09f+.03f*Sin(v*5+k)),7,12,.008f,k==0?Cloth:Deep,P(0,-.2f,0),false,"v1",.014f,.006f,Brass);
        Trousers(Trouser,1.16f); Boots(Hide,Cloth,Linen);
    }
    void Hoplite()
    {
        Neck();
        var m=At("Chest");
        // Muscle cuirass in cast bronze: the trunk itself, thickened.
        if(bone) Vest(Bronze,-.06f,.55f,.02f,0,"v0 v1",Gold,.03f);
        else m.Clay(p=>Max(Max(Trunk(p)-.02f,p.Y-.55f-.05f*Abs(p.X)*2),-.055f-p.Y),P(-.34f,-.08f,-.24f),P(.34f,.6f,.24f),.0105f,Bronze);
        m.Ribbon(Loop(44,a=>Hug(a,-.045f,.03f)),Out(44),.036f,.014f,Gold,true);
        m.Ribbon(Loop(40,a=>Coat(a/Tau,1,-.05f,.565f,.024f,0)),Out(40),.026f,.013f,Gold,true);
        V boss=Hug(0,.45f,.034f); m.Dome(boss,Z,.045f,Gold,.55f,16); m.Dome(boss+Z*.018f,Z,.02f,Gem,.8f,10);
        foreach(int s in Sides)
        {
            m.Sweep(new[]{boss+P(s*.03f,0,0),boss+P(s*.1f,.03f,-.012f),boss+P(s*.17f,.012f,-.04f)},new[]{.012f,.011f,.002f},Gold,7,.6f,Z,9);
            for(int i=0;i<3;i++) m.Shell((u,v)=>{ float a=(u-.5f)*2.6f+s*PI/2; return P(s*.29f*g+Sin(a)*(.075f+.03f*v)*g,.5f-.05f*i-.075f*v+.012f*Cos(3*a),Cos(a)*(.115f+.015f*v)); },12,5,.009f,i%2==0?Leather:Cloth,P(s*.2f,.45f,0),false,"v1",.014f,.007f,Gold);
        }
        Pauldron(1,Bronze,Gold,2,1.05f); Scarf(Cloth,.012f,2,.96f); Baldric(1,Cloth,Gold,.07f,.034f);
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); }
        Bracers(Bronze,Gold,Leather); Hands(Skin);
        Belt(Leather,Gold,.08f,.055f); Skirt(Strap,Cloth,Gold,.27f,13,.3f,2,.24f); Apron(Cloth,Gold,.46f,.085f);
        foreach(int s in Sides){ ThighSkin(s); At(Side(s)+"Thigh").Shell((u,v)=>{ float a=u*Tau,r=(.13f-.012f*v)*g; return P(Sin(a)*r,-.14f*v-.012f*Sin(a*8)*v,Cos(a)*r); },30,6,.01f,Cloth,P(0,-.1f,0),true,"v1",.014f,.006f,Gold); }
        Boots(Strap,Leather,Leather,false,Bronze);
    }
    void Knight()
    {
        Neck();
        var m=At("Chest"); V mid=P(0,.33f,0); float w=fem?.88f:1;
        V Cuirass(float u,float v)
        {
            float a=u*Tau,c=Cos(a),y=Mix(.1f,.56f,v); var d=Super(a,2.35f);
            float rx=Curve(v,(0,.2f),(.2f,.222f),(.55f,.272f),(.8f,.25f),(1,.172f))*w;
            float rz=c>0?Curve(v,(0,.158f),(.25f,.186f),(.5f,.224f),(.8f,.185f),(1,.134f)):Curve(v,(0,.15f),(.5f,.18f),(1,.134f));
            // A keel down the front, like the prow of a ship.
            float flute=.030f*Bell(Sin(a/2),.10f)*Smooth(0,.3f,v)*Smooth(1.05f,.75f,v);
            return P(d.X*(rx+flute),y+.014f*c*(1-v),d.Y*(rz+flute)+.022f*Bell(d.X,.09f)*Smooth(.2f,.8f,c)*Smooth(0,.4f,v));
        }
        m.Lathe(new[]{(-.08f,.18f*w,.13f),(.1f,.19f*w,.136f),(.3f,.22f*w,.15f),(.5f,.21f*w,.135f),(.58f,.12f*w,.1f)},Mail,24,2.3f);
        var shell=m.Plate(Cuirass,12,4,.013f,Steel,mid,true,"v0 v1",.034f,.014f,Brass);
        m.Ribbon(Loop(48,a=>shell(a/Tau,.27f)),Out(48),.02f,.01f,Brass,true);
        foreach(int s in Sides)
        {
            // Collar bones of brass, ribs under them, and a star over the heart.
            var top=Trace(18,t=>shell((s*Mix(.004f,.15f,t)+1)%1,.62f+.2f*t)); m.Ribbon(top,Away(top,mid),.03f,.013f,Brass,false,q=>1-.4f*q);
            foreach(float v in new[]{.38f,.49f}){ float at=v; var rib=Trace(12,t=>shell((s*Mix(.022f,.12f,t)+1)%1,at+.05f*t)); m.Ribbon(rib,Away(rib,mid),.013f,.009f,Dark,false,q=>1-.6f*q); }
        }
        V star=shell(0,.62f)+Z*.012f; for(int i=0;i<8;i++){ float a=i*Tau/8; V d=P(Sin(a),Cos(a),0); m.Sweep(new[]{star+d*.012f,star+d*(i%2==0?.074f:.044f)-Z*.008f},new[]{.0155f,.001f},Gold,4,.6f,Z,0,2,.05f,20); } m.Dome(star+Z*.006f,Z,.02f,new Mat(0x56c8ff,0,.9f,.6f),.8f,10);
        for(int i=0;i<4;i++){ int k=i; float y=.095f-i*.046f; m.Shell((u,v)=>{ var d=Super(u*Tau,2.3f); return P(d.X*(.202f+.007f*k+.015f*(1-v))*w,y-.06f*(1-v)+.018f,d.Y*(.16f+.007f*k+.013f*(1-v))); },44,4,.01f,k%2==0?Steel:Dark,P(0,y,0),true,"v0",.013f,.007f,Brass); }
        m.Plate((u,v)=>{ float a=u*Tau,c=Cos(a),f=1+.2f*v*v; return P(Sin(a)*(.138f-.012f*v)*f*w,.53f+(.1f-.03f*Smooth(.2f,1,c))*v,.006f+c*(.13f-.012f*v)*f); },10,1,.013f,Steel,P(0,.6f,0),true,"v1",.026f,.012f,Brass);
        foreach(int s in Sides) Pauldron(s,Steel,Brass,3,s>0?1.2f:1.1f,Gold);
        // Raised plate guarding the neck on the shield side.
        m.Plate((u,v)=>{ float a=Mix(.5f,2.6f,u); return P(.2f*w+Sin(a)*(.1f+.03f*v),.6f+(.13f+.04f*Sin(PI*u))*v,Cos(a)*.15f); },4,2,.013f,Steel,P(.15f,.6f,0),false,"v1 u0 u1",.016f,.009f,Brass);
        Baldric(1,Cloth,Brass,.06f,.088f);
        foreach(int s in Sides)
        {
            var arm=At(Side(s)+"Arm"); arm.Lathe(new[]{(.05f,.05f),(.02f,.088f),(-.05f,.1f),(-.3f,.078f),(-.42f,.07f)},Mail,18);
            arm.Plate((u,v)=>{ float r=Curve(v,(0,.12f),(.4f,.116f),(1,.096f))*g; return P(Sin(u*Tau)*r,-.13f-.18f*v,Cos(u*Tau)*r); },8,2,.012f,Steel,P(0,-.2f,0),true,"v0 v1",.022f,.01f,Brass);
            var fore=At(Side(s)+"Bracer"); fore.Lathe(new[]{(.04f,.05f),(0,.076f),(-.1f,.08f),(-.4f,.058f)},Mail,18);
            fore.Plate((u,v)=>{ float t=u*Tau,e=v*1.45f; return P(Sin(t)*Sin(e)*.104f,.01f+Cos(t)*Sin(e)*.104f,-.016f-(.106f+.05f*Smooth(.5f,0,v))*Cos(e)); },6,3,.012f,Steel,V.Zero,true,"v1",.022f,.01f,Brass,.03f);
            var gaunt=fore.Plate((u,v)=>{ float t=u*Tau,r=Curve(v,(0,.158f),(.25f,.116f),(.5f,.1f),(.75f,.088f),(1,.092f)); return P(Sin(t)*r,-.085f-.265f*v+.034f*(1-v)*(1-v)*Cos(2*t),Cos(t)*r); },8,4,.013f,Steel,P(0,-.22f,0),true,"v0 v1",.028f,.013f,Brass);
            fore.Ribbon(Loop(32,a=>gaunt(a/Tau,.45f)),Out(32),.02f,.01f,Brass,true);
            Hand(s,Hide); HeroHands.Gauntlet(At(Side(s)+"Fist"),s,Steel,Dark,Brass,fem?.92f:1);
            var th=At(Side(s)+"Thigh"); th.Lathe(new[]{(.03f,.1f),(-.04f,.13f),(-.18f,.13f),(-.3f,.11f),(-.41f,.09f)},Mail,20);
            th.Plate((u,v)=>{ float a=(u-.5f)*4.4f+s*.35f,r=Curve(v,(0,.152f),(.4f,.156f),(1,.124f))+.006f*Bell(u-.5f,.08f); return P(Sin(a)*r,-.06f-.28f*v+.02f*Cos(a)*(1-v),Cos(a)*r); },6,2,.013f,Steel,P(0,-.2f,0),false,"v0 v1 u0 u1",.022f,.011f,Brass);
        }
        Belt(Leather,Brass,.07f,.05f,12,false); At("Belt").Lathe(new[]{(-.17f,.17f,.13f),(-.08f,.2f,.15f),(.05f,.2f,.148f)},Mail,24,2.3f);
        Skirt(Steel,Dark,Brass,.24f,7,.62f,2,.34f); Apron(Cloth,Brass,.56f,.105f,false,.5f);
        Boots(Dark,Steel,Leather,true,Steel);
        var fan=Enumerable.Range(0,12).Select(i=>{ float a=i*Tau/12,r=i%2==0?.066f:.05f; return new V2(Sin(a)*r,Cos(a)*r*1.15f); }).ToArray();
        foreach(int s in Sides) At(Side(s)+"Shin").Prism(fan,-.008f,.008f,Steel,.004f,.012f,Turn(Y,s*PI/2),P(s*.116f,-.005f,.005f));
    }
    void Mage()
    {
        Neck(); Vest(Cloth,-.1f,.56f,.014f,.006f,"",Gold);
        var m=At("Chest");
        // Stole with runes, standing collar, amulet.
        foreach(int s in Sides)
        {
            m.Shell((u,v)=>{ float y=Mix(.6f,-.1f,v); V p=Hug(s*(.24f+.3f*(u-.5f))*(1+.35f*Smooth(.4f,1,1-v)),Min(y,.55f),.036f); p.Y=y; if(y>.53f) p.Z-=(y-.53f)*1.4f; return p; },8,22,.011f,Deep,P(0,.2f,0),false,"u0 u1",.016f,.008f,Gold);
            for(int i=0;i<4;i++){ V c=Hug(s*.27f,.44f-.12f*i,.052f); m.Sweep(new[]{c-Y*.028f,c+Y*.028f},new[]{.009f,.004f},Rune,4,.6f,Z); m.Sweep(new[]{c-X*.02f+Y*.006f*(i%2*2-1),c+X*.02f},new[]{.006f,.004f},Rune,4,.6f,Z); }
        }
        m.Shell((u,v)=>{ float a=Mix(.75f,Tau-.75f,u),r=.14f+.07f*v; return P(Sin(a)*r*g*1.1f,.56f+.2f*v+.03f*Sin(a*5)*v*v,Cos(a)*r*.95f-.01f); },40,9,.011f,Cloth,P(0,.65f,0),false,"v1 u0 u1",.02f,.009f,Gold);
        V am=Hug(0,.37f,.05f); m.Lathe(new[]{(-.01f,.05f),(.01f,.056f),(.02f,.046f),(.02f,.034f)},Gold,20,am,Turn(X,PI/2)); m.Dome(am+Z*.012f,Z,.034f,Rune,.7f,14);
        m.Sweep(Trace(20,t=>Hug(Mix(-1.2f,1.2f,t),.55f-.17f*Sin(PI*t),.05f)),new[]{.007f,.007f},Gold,6);
        foreach(int s in Sides) m.Shell((u,v)=>{ float a=u*Tau,e=v*1.7f; return Turn(Z,-s*.4f)*P(Sin(a)*Sin(Min(e,1.5f))*.14f,.1f*Cos(e),Cos(a)*Sin(Min(e,1.5f))*.158f)+P(s*.285f*g,.5f,0); },30,10,.012f,Deep,P(s*.28f,.48f,0),true,"v1",.022f,.01f,Gold,null,.03f);
        foreach(int s in Sides)
        {
            ArmSkin(s); ForearmSkin(s);
            At(Side(s)+"Bracer").Shell((u,v)=>{ float a=u*Tau,q=Max(v,0),r=Mix(.098f,.19f,Pow(q,1.3f))*g+.01f*v*Sin(a*6); return P(Sin(a)*r,.05f-.36f*v-.1f*v*Smooth(-.2f,1,-Cos(a)),Cos(a)*r-.05f*v); },34,13,.01f,Cloth,P(0,-.15f,0),true,"v1",.028f,.009f,Gold);
            Hand(s,Skin,.62f,1.5f); foreach(bool open in new[]{false,true}) HeroHands.Ring(At(Side(s)+(open?"Open":"Fist")),s,open,1,Gold,Rune,fem?.92f:1,.62f,1.5f);
        }
        Sleeves(Cloth,.36f,1.05f);
        Belt(Leather,Gold,.09f,.055f,12,false); Pouch(-1.1f);
        var b=At("Belt"); V book=P(.24f*g,-.09f,.08f); b.Block(P(.05f,.17f,.13f),Hide,book,Turn(Y,.3f),.008f); b.Block(P(.036f,.158f,.124f),Linen,book+Z*.008f,Turn(Y,.3f),.004f); b.Block(P(.058f,.02f,.138f),Gold,book,Turn(Y,.3f),.004f);
        Gown(Cloth,Gold,.8f,.62f,true,.24f); Apron(Deep,Gold,.74f,.115f);
        Trousers(Trouser); Boots(Leather,Hide,Strap);
    }
    void Hunter()
    {
        Neck(); Vest(Cloth,-.12f,.54f,.008f,.006f,"v0",Deep);
        var m=At("Chest");
        m.Shell((u,v)=>Coat(u,v,-.03f,.5f,.026f,.002f),44,18,.013f,Leather,P(0,.3f,0),true,"v0 v1",.022f,.01f,Strap);
        foreach(int s in Sides) m.Ribbon(Trace(18,t=>Hug(s*Mix(.16f,.62f,t),Mix(-.02f,.49f,t),.034f)),Trace(18,t=>P(Sin(s*Mix(.16f,.62f,t)),0,Cos(Mix(.16f,.62f,t)))),.018f,.008f,Strap);
        for(int i=0;i<5;i++) foreach(int s in Sides) m.Sweep(new[]{Hug(-s*.12f,.04f+.075f*i,.036f),Hug(s*.12f,.09f+.075f*i,.036f)},new[]{.0065f,.0065f},Rope,5);
        Pauldron(1,Leather,Brass,3,1.05f,Iron); Pauldron(-1,Strap,Leather,1,.86f,Brass);
        Tufts("Chest",Fur,.585f,.185f*g,.15f,20,.13f); Tufts("Chest",Fur,.61f,.15f*g,.125f,15,.1f); Baldric(1,Strap,Brass,.05f,.036f);
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); }
        Sleeves(Cloth,.13f,1,Deep); Bracers(Leather,Brass,Strap,0,Strap); Hands(Skin);
        Belt(Strap,Brass); Pouch(-1.05f); Pouch(1.2f,.9f); Skirt(Leather,Strap,Brass,.25f,9,.7f); Apron(Cloth,Strap,.4f,.105f,true);
        Trousers(Trouser); Boots(Leather,Strap,Strap);
        foreach(string q in new[]{"RShin","LShin"}) Tufts(q,Fur,-.075f,.1f*g,.098f,12,.085f);
    }
    void Sack()
    {
        Neck(); Tunic(Jute,Patch,false); Collar();
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); ThighSkin(s); ShinSkin(s); }
        Sleeves(Jute,.06f,1.04f,null,true); Hands(Skin); BareFeet(); Wraps(Rag); Strips(Rag,"Bracer",.12f,.07f,3);
    }
    void Rags()
    {
        Neck(); Tunic(Rag,Patch,true); Collar();
        var m=At("Chest"); Baldric(1,Leather,Rust,.045f,.034f);
        m.Shell((u,v)=>{ float a=u*Tau,e=v*1.6f; return Turn(Z,.4f)*P(Sin(a)*Sin(e)*.142f,.105f*Cos(e)-.03f*v*Abs(Sin(a*4)),Cos(a)*Sin(e)*.155f)+P(-.285f*g,.49f,0); },26,9,.011f,Leather,P(-.28f,.47f,0),true,"v1",.016f,.008f,Rust,null,.03f);
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); ShinSkin(s); ThighSkin(s); Shoe(s,Leather,null,Rope); }
        Hands(Skin); Strips(Rag,"Bracer",.08f,.074f,5); Wraps(Rag);
    }
    void Pit()
    {
        TrunkSkin(); var m=At("Chest");
        foreach(int k in Sides) Baldric(k,Strap,Iron,.056f,.012f);
        V c=Hug(0,.31f,.03f); m.Lathe(new[]{(-.012f,.05f),(.01f,.06f),(.022f,.05f),(.022f,.036f)},Iron,8,c,Turn(X,PI/2),20); m.Dome(c+Z*.008f,Z,.034f,Bone,.7f,12);
        Pauldron(1,Iron,Rust,3,1.15f,Brass);
        foreach(float u in new[]{.14f,.25f,.36f}){ V d=P(Sin(u*Tau),.75f,Cos(u*Tau)).Normalized(),p=P(.318f,.49f,0)+d*.15f; m.Sweep(new[]{p,p+d*.07f,p+d*.11f+Y*.05f},new[]{.028f,.02f,.001f},Bone,9,1,null,8); }
        foreach(int s in Sides){ ArmSkin(s); ForearmSkin(s); }
        Bracers(Leather,Rust,Iron,7); Hands(Skin); Belt(Leather,Iron,.1f,.05f); Skirt(Strap,Leather,Rust,.26f,9,.72f); Apron(Cloth,Rust,.46f,.12f,true,.36f);
        Tufts("Belt",Fur,.0f,.238f,.182f,20,.13f); Trousers(Trouser,1.05f); Boots(Leather,Strap,Strap,true,Iron);
        foreach(string q in new[]{"RShin","LShin"}) Tufts(q,Fur,-.08f,.104f,.1f,12,.09f);
    }
    void Robe()
    {
        // Wrapped robe with a broad sash: crossed collar, wide sleeves, long split hem.
        Neck(); Vest(Cloth,-.1f,.555f,.016f,.007f,"",Deep); var m=At("Chest");
        foreach(int s in Sides) m.Ribbon(Trace(26,t=>{ V p=Hug(s*Mix(.42f,-.36f,t),Min(.55f,Mix(.62f,.12f,t)),.03f+(s>0?.008f:0)); p.Y=Mix(.6f,.12f,t); if(t<.15f) p.Z-=.05f*(1-t/.15f); return p; }),Trace(26,t=>P(s*Mix(.3f,-.2f,t),.1f,1).Normalized()),.05f,.012f,s>0?Linen:Deep);
        m.Shell((u,v)=>Coat(u,v,-.08f,.13f,.034f,.004f),44,9,.013f,Deep,V.Zero,true,"v0 v1",.014f,.008f,Linen);
        m.Ribbon(Loop(40,a=>Hug(a,.025f,.052f)),Out(40),.022f,.012f,Rope,true);
        var pad=Turn(Z,.3f); for(int i=0;i<3;i++){ int k=i; m.Shell((u,v)=>pad*P((u-.5f)*.03f-.02f*k-.05f*v,-.055f*k-.06f*v,(u-.5f)*.24f)+P(-.33f*g,.55f,0),10,5,.012f,k%2==0?Dark:Leather,P(-.2f,.45f,0),false,"v1",.012f,.007f,Brass); }
        foreach(int s in Sides)
        {
            ArmSkin(s); ForearmSkin(s);
            At(Side(s)+"Bracer").Shell((u,v)=>{ float a=u*Tau,r=Mix(.095f,.15f,v)*g+.006f*v*Sin(a*6); return P(Sin(a)*r,.05f-.2f*v-.05f*v*Smooth(-.2f,1,-Cos(a)),Cos(a)*r-.02f*v); },30,9,.01f,Cloth,P(0,-.1f,0),true,"v1",.022f,.008f,Deep);
        }
        Sleeves(Cloth,.36f,1.08f); Strips(Linen,"Bracer",.16f,.062f,6); Hands(Skin);
        Belt(Deep,Brass,.07f,.05f,0,false); Gown(Cloth,Deep,.72f,.5f,false,.3f); Apron(Deep,Linen,.5f,.09f);
        Trousers(Trouser,1.1f); Boots(Linen,Deep,Leather);
        At("Belt").Lathe(new[]{(0,.03f),(.03f,.05f),(.07f,.056f),(.11f,.045f),(.13f,.02f),(.17f,.024f)},Strap,14,P(-.24f*g,-.12f,.04f));
    }
}

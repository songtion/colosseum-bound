using Godot;
using System.Collections.Generic;
using static System.MathF;
using W=Godot.Vector3;
using NV=System.Numerics.Vector2;

// What the thrown goods look like when they work: a burst where a trap or
// bomb goes off, and a lasting sign on whoever carries the effect. Drawn into
// the same world-space effect mesh as the combat strokes.
public partial class Game
{
    struct ItemBlast { public NV Pos; public int Item; public float Radius, Age; }
    readonly List<ItemBlast> itemBlasts=new();
    float flashScreen;
    // Puddles and clouds linger; snaps and flashes are over quickly.
    static float BlastLife(int item)=>item switch{11 or 12=>2.8f,15=>2.4f,16 or 8=>2f,14 or 26=>1.8f,_=>1.4f};
    // A filled patch lying on the stone, solid in the middle and soft at the rim.
    void FxDisc(W center,float radius,Color c,float core,float rim,int steps=28)
    {
        W last=W.Right;
        for(int i=1;i<=steps;i++)
        {
            // An uneven edge reads as a spill rather than a stamp.
            float wob=1+.09f*Sin(i*2.7f+center.X*3)+.06f*Sin(i*5.1f+center.Z*2);
            W n=RadialFx(Tau*i/steps)*wob;
            FxVertex(center,AlphaFx(c,core));FxVertex(center+last*radius,AlphaFx(c,rim));FxVertex(center+n*radius,AlphaFx(c,rim));
            last=n;
        }
    }
    void PuffFx(W p,float radius,Color c,float alpha)
    {
        MoteFx(p,radius,c,alpha*.55f);
        MoteFx(p+W.Right*radius*.45f+Sky*radius*.2f,radius*.7f,c,alpha*.45f);
        MoteFx(p-W.Right*radius*.4f+Sky*radius*.3f,radius*.62f,c,alpha*.4f);
    }

    static readonly Color AcidFx=new("9cf04a"), OilFx=new("2a2018"), OilSheen=new("8a6a3a"),
        HexFx=new("b050ff"), SandFx=new("d8b878"), SmokeFx=new("8a8590"), RopeFx=new("a88a5a"),
        PetalFx=new("f08cb4"), LeafFx=new("4a9a3a"), WindFx=new("cfeaff"), HasteFx=new("7ae0ff"),
        RageFx=new("ff4a2a"), CrownFx=new("ffd35a"), TargetFx=new("e0302a");

    void AddItemBlast(NV pos,int item,float radius)
    {
        itemBlasts.Add(new ItemBlast{Pos=pos,Item=item,Radius=radius,Age=0});
        if(item==13)flashScreen=1;
    }

    void TickItemFx(float dt)
    {
        flashScreen=Max(0,flashScreen-dt*1.6f);
        for(int i=itemBlasts.Count-1;i>=0;i--)
        {
            var b=itemBlasts[i];
            b.Age+=dt;
            if(b.Age>=BlastLife(b.Item)){itemBlasts.RemoveAt(i);continue;}
            itemBlasts[i]=b;
            DrawItemBlast(b);
        }
    }

    // A white-out over the whole screen after a flashbang.
    void DrawItemFlash()
    {
        if(flashScreen>0 && arena.Visible)pen.DrawRect(new Rect2(0,0,1600,900),new Color(1,1,.95f,flashScreen*flashScreen*.85f));
    }

    void DrawItemBlast(ItemBlast b)
    {
        W at=Pos(b.Pos,.04f);
        float life=BlastLife(b.Item), u=b.Age/life, fade=ClampFx((1-u)*2.2f), r=System.Math.Min(b.Radius,4f);
        switch(b.Item)
        {
            case 10: // Steel jaws snap shut, then dust.
            {
                float shut=ClampFx(b.Age/.12f);
                for(int s=-1;s<=1;s+=2)
                    for(int j=0;j<7;j++)
                    {
                        float a=(j-3)*.32f;
                        W n=new W(Sin(a)*.5f,0,s*Cos(a)*.5f);
                        W root=at+n*(1-.2f*shut);
                        W tip=root+Sky*(.38f*(1-shut)+.12f)-n*.35f*shut;
                        ShardFx(root,tip,.09f,SteelFlash,fade);
                    }
                FxBurst(at+Sky*.1f,ClampFx(b.Age/.5f),10,.9f,DustFlash,.04f);
                break;
            }
            case 11: // Acid: a splash, a hissing puddle and rising fumes.
            {
                float spread=Sqrt(ClampFx(b.Age/.3f));
                FxBurst(at+Sky*.2f,ClampFx(b.Age/.6f),22,r*.9f,AcidFx,.09f);
                FxDisc(at+Sky*.012f,r*.92f*spread,new Color("3f7a1c"),.8f*fade,.35f*fade);
                FxDisc(at+Sky*.016f,r*.6f*spread,AcidFx,.55f*fade,.1f*fade);
                FxRing(at+Sky*.02f,r*.92f*spread,.1f,AcidFx,.8f*fade);
                // Bubbles pop across the pool while fumes climb off it.
                for(int j=0;j<12;j++)
                {
                    float v=(b.Age*1.9f+j*.083f)%1;
                    W q=at+RadialFx(j*2.39996f)*r*.8f*Sqrt((j+1)/12f)*spread;
                    MoteFx(q+Sky*(.04f+.06f*v),.05f+.07f*v,new Color("d8ff9a"),fade*(1-v));
                    float w=(b.Age*.7f+j*.13f)%1;
                    PuffFx(q+Sky*(.2f+1.6f*w),.16f+.22f*w,AcidFx,.5f*fade*Sin(w*PI));
                }
                break;
            }
            case 12: // Oil: a black slick spreading with a dull sheen.
            {
                float spread=Sqrt(ClampFx(b.Age/.4f));
                FxBurst(at+Sky*.15f,ClampFx(b.Age/.5f),18,r*.7f,new Color("5a4024"),.1f);
                FxDisc(at+Sky*.012f,r*.95f*spread,new Color("0c0806"),.95f*fade,.8f*fade);
                // A slow amber sheen crawls over the black.
                for(int k=0;k<3;k++)
                {
                    float a=b.Age*.6f+k*2.1f;
                    W c=at+Sky*.018f+RadialFx(a)*r*.3f*spread;
                    FxDisc(c,r*.28f*spread,OilSheen,.0f,.35f*fade,14);
                }
                FxRing(at+Sky*.02f,r*.95f*spread,.07f,OilSheen,.6f*fade);
                break;
            }
            case 13: // Flashbang: a white star that swallows the ring.
                FxStar(at+Sky*.6f,(.4f+2.6f*Sqrt(u))*.6f,AshFlash,fade);
                FxBurst(at+Sky*.4f,ClampFx(b.Age/.5f),22,r,AshFlash,.05f);
                FxRing(at+Sky*.05f,r*Sqrt(u),.25f,AshFlash,fade);
                break;
            case 14: // Curse: a violet vortex climbing out of the doll.
                for(int j=0;j<10;j++)
                {
                    float v=(u*1.3f+j*.1f)%1, a=j*Tau/10+u*9;
                    W p=at+RadialFx(a)*r*.5f*(1-v)+Sky*(v*2f);
                    MoteFx(p,.09f+.1f*(1-v),HexFx,fade*(1-v));
                    FxLine(p,p+RadialFx(a+1.2f)*.3f+Sky*.15f,.03f,HexFx,.7f*fade);
                }
                FxRing(at,r*.55f,.12f,HexFx,fade);
                break;
            case 15: // Net: a rope grid drops over the ring and settles.
            {
                float h=1.8f*(1-ClampFx(b.Age/.35f))+.08f, s=r*.75f;
                W c=at+Sky*h;
                for(int k=-3;k<=3;k++)
                {
                    float o=k/3f*s, sag=.12f*(1-Abs(k/3f));
                    WireFx(c+new W(o,-sag,-s),c+new W(o,-sag,s),.04f,RopeFx,fade);
                    WireFx(c+new W(-s,-sag,o),c+new W(s,-sag,o),.04f,RopeFx,fade);
                    // Lead weights at the rim drag it down.
                    if(Abs(k)==3)for(int e=-1;e<=1;e+=2)
                    {
                        MoteFx(c+new W(o,-sag,e*s),.07f,SteelFlash,fade);
                        MoteFx(c+new W(e*s,-sag,o),.07f,SteelFlash,fade);
                    }
                }
                break;
            }
            case 16: // Sand: a choking tan cloud.
            case 25: // Fan gust: a whirl of air and grit.
            {
                Color col=b.Item==16?SandFx:WindFx;
                for(int j=0;j<14;j++)
                {
                    float a=j*2.4f+(b.Item==25?u*12:u*2);
                    float d=r*(.2f+.8f*Sqrt(u))*(.5f+.5f*((j*7)%5)/4f);
                    W p=at+RadialFx(a)*d+Sky*(.2f+.9f*((j*3)%4)/3f*Sqrt(u));
                    if(b.Item==16)PuffFx(p,.3f+.5f*Sqrt(u),col,.55f*fade);
                    else FxLine(p,p+RadialFx(a+1.4f)*.7f,.035f,col,.8f*fade);
                }
                FxRing(at+Sky*.03f,r*Sqrt(u),.2f,col,.6f*fade);
                break;
            }
            case 23: // Spike lever: iron spikes punch up through the sand.
                for(int j=0;j<16;j++)
                {
                    W n=RadialFx(j*2.39996f)*r*.6f*Sqrt((j+1)/16f);
                    float up=ClampFx(b.Age/.12f)*(1-ClampFx((b.Age-.8f)/.5f));
                    ShardFx(at+n,at+n+Sky*(.3f+.75f*up),.11f,SteelFlash,fade);
                }
                FxBurst(at,ClampFx(b.Age/.5f),12,r*.6f,BloodFlash,.04f);
                break;
            case 26: // Bouquet: petals and leaves fountain up and drift down.
                for(int j=0;j<22;j++)
                {
                    float sp=.6f+.4f*Sin(j*3.1f);
                    W v=RadialFx(j*2.4f)*sp*1.3f+Sky*(2.2f+Sin(j*1.7f));
                    float t=b.Age;
                    W p=at+v*t-Sky*(1.6f*t*t)+W.Right*Sin(t*6+j)*.15f;
                    if(p.Y<.02f)p.Y=.02f;
                    MoteFx(p,.11f,j%4==0?LeafFx:PetalFx,fade);
                }
                break;
            case 21: // Dice: a gambler's glint.
                FxStar(at+Sky*(.5f+u),.3f*fade,GoldFlash,fade);
                FxBurst(at+Sky*.3f,ClampFx(b.Age/.6f),12,1.1f,GoldFlash,.035f);
                break;
            case 24: // Whistle: rings of sound.
                for(int k=0;k<3;k++)
                {
                    float w=ClampFx(u*2-k*.25f);
                    if(w>0)FxRing(at+Sky*(.6f+k*.2f),.3f+2.5f*w,.08f,AshFlash,(1-w)*.8f);
                }
                break;
            case 22: // Cage key: a rusty glint and a clank of chain.
                FxBurst(at+Sky*.3f,ClampFx(b.Age/.5f),10,1f,ChainRust,.045f);
                FxRing(at+Sky*.05f,1.2f*Sqrt(u),.1f,ChainRust,fade);
                break;
            case 19: // Bounty poster: a red target slams down.
                FxRing(at+Sky*.03f,1.4f-.6f*ClampFx(u*4),.12f,TargetFx,fade);
                FxRing(at+Sky*.03f,.6f,.08f,TargetFx,fade);
                break;
            case 20: // Grapple: the rope whips out.
                FxBurst(at+Sky*.3f,ClampFx(b.Age/.5f),8,1.5f,RopeFx,.04f);
                break;
        }
    }

    // Lasting signs of the goods on whoever carries them.
    void DrawItemConditions()
    {
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            W foot=Pos(f.Pos,.05f);
            float clock=match.Time+f.Kind*.71f;
            if(f.Smoke>0)
                for(int j=0;j<7;j++)
                {
                    float v=(clock*.6f+j/7f)%1;
                    W p=foot+RadialFx(j*2.4f+clock)*(.45f+.2f*v)+Sky*(.2f+1.3f*v);
                    PuffFx(p,.3f+.22f*v,SmokeFx,.6f*Sin(v*PI)*ClampFx(f.Smoke*2));
                }
            if(f.Haste>0)
                for(int j=0;j<4;j++)
                {
                    float a=clock*7+j*Tau/4;
                    W p=foot+RadialFx(a)*.55f+Sky*(.25f+.25f*j);
                    FxLine(p,p+RadialFx(a+1.1f)*.5f,.03f,HasteFx,.75f*ClampFx(f.Haste*2));
                }
            if(f.Frenzy)
                for(int j=0;j<5;j++)
                {
                    float v=(clock*1.6f+j*.2f)%1;
                    W p=foot+RadialFx(j*2.4f)*.4f+Sky*(.3f+1.2f*v);
                    ShardFx(p,p+Sky*.25f,.05f,RageFx,.8f*(1-v));
                }
            if(f.Guard)
            {
                W c=foot+Sky*.9f;
                float a=clock*2.2f;
                for(int j=0;j<3;j++)
                {
                    W n1=RadialFx(a+j*Tau/3), n2=RadialFx(a+j*Tau/3+.9f);
                    WireFx(c+n1*.6f,c+n2*.6f,.04f,GoldFlash,.6f);
                }
            }
            if(f.Root>0)
            {
                float alpha=ClampFx(f.Root*2);
                for(int j=0;j<6;j++)
                {
                    W n=RadialFx(j*Tau/6+.3f);
                    WireFx(foot+n*.55f,foot+n*.18f+Sky*.75f,.025f,RopeFx,alpha);
                    WireFx(foot+n*.18f+Sky*.75f,foot+RadialFx((j+1)*Tau/6+.3f)*.18f+Sky*.75f,.025f,RopeFx,alpha);
                }
            }
            if(f.Slick>0)
            {
                float alpha=ClampFx(f.Slick*2);
                for(int k=0;k<4;k++)FxRing(foot+Sky*.005f,.25f+.13f*k,.16f,OilFx,.8f*alpha);
                FxRing(foot+Sky*.01f,.45f+.05f*Sin(clock*3),.03f,OilSheen,.7f*alpha);
            }
            if(f.Hex>0)
            {
                float alpha=ClampFx(f.Hex*2);
                for(int j=0;j<5;j++)
                {
                    float a=clock*2.5f+j*Tau/5;
                    W p=foot+Sky*(1.75f+.12f*Sin(clock*3+j))+RadialFx(a)*.42f;
                    MoteFx(p,.08f,HexFx,.8f*alpha);
                    FxLine(p,p-RadialFx(a+.6f)*.3f,.025f,HexFx,.5f*alpha);
                }
            }
            if(f.Blind>0)
            {
                float alpha=ClampFx(f.Blind*2);
                for(int j=0;j<8;j++)
                {
                    float a=clock*4+j*Tau/8;
                    MoteFx(foot+Sky*(1.6f+.1f*Sin(a*2))+RadialFx(a)*.38f,.07f,SandFx,.7f*alpha);
                }
            }
            if(f.Crown)
            {
                W c=foot+Sky*(2.05f+.05f*Sin(clock*2));
                for(int j=0;j<6;j++)
                {
                    W n=RadialFx(j*Tau/6+clock*.6f)*.22f;
                    ShardFx(c+n,c+n+Sky*.18f,.05f,CrownFx,.95f);
                }
                FxRing(c,.24f,.05f,CrownFx,.9f);
            }
            if(f.Bounty)
            {
                float a=clock*1.5f;
                FxRing(foot+Sky*.02f,.7f,.06f,TargetFx,.75f);
                for(int j=0;j<4;j++)
                {
                    W n=RadialFx(a+j*Tau/4);
                    WireFx(foot+Sky*.02f+n*.45f,foot+Sky*.02f+n*.85f,.03f,TargetFx,.8f);
                }
            }
            if(f.Flag>0)
            {
                W pole=foot+RadialFx(-.8f)*.35f;
                WireFx(pole,pole+Sky*2.3f,.025f,DarkWoodFx,.9f);
                for(int j=0;j<4;j++)
                {
                    float x0=j*.13f, x1=(j+1)*.13f;
                    W a0=pole+Sky*2.25f+W.Right*x0+Sky*.04f*Sin(clock*6+j), a1=pole+Sky*2.25f+W.Right*x1+Sky*.04f*Sin(clock*6+j+1);
                    FxPanel(a0,a1,a1-Sky*.32f,a0-Sky*.32f,AlphaFx(BloodFlash,.95f),AlphaFx(BloodFlash,.8f));
                }
            }
            if(f.AttackUp>0)
                for(int j=0;j<3;j++)
                {
                    float v=(clock*2+j*.33f)%1;
                    MoteFx(foot+RadialFx(j*2.1f+clock)*.35f+Sky*(.6f+v),.05f,HotFlash,.8f*(1-v));
                }
        }
    }
    static readonly Color DarkWoodFx=new("4a2e1a");
}

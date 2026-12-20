using Godot;
using W = Godot.Vector3;
using static System.MathF;

// Effects for arts 16 and up. Cast effects are drawn from the cast event,
// zones and channels straight from the simulation state every frame.
public partial class Game
{
    static readonly Color Lava=new("ff5a1f"), Ember=new("ffd35a"), Bone=new("efe6cf"),
        MoonBlue=new("9fd0ff"), Holy=new("fff1a8"), Gale=new("cfe9e4"), Venom=new("adcf53");
    static readonly Color[] ArtGlint=
    {
        GloomFlash,GoldFlash,ColdIron,GoldFlash,SteelFlash,SteelFlash,SteelFlash,Witch,
        BloodFlash,GoldFlash,HotFlash,SteelFlash,SteelFlash,StarIce,SteelFlash,ChainRust,
        MoonBlue,Holy,Holy,Lava,StarIce,StarIce,Lava,StarIce,
        Lava,StarIce,Bone,Bone,Venom,Gale,StarIce,Lava
    };

    static W TurnFx(W d,float angle)=>d*Cos(angle)+d.Cross(Sky)*Sin(angle);
    static float FracFx(float v)=>v-Floor(v);
    static W FlatFx(System.Numerics.Vector2 v)=>new(v.X,0,v.Y);

    // A strip of constant brightness, unlike the tapered FxLine.
    void BeamFx(W a,W b,float width,Color c,float alpha)
    {
        W x=(b-a).Cross(Towards).Normalized()*width;
        Color edge=AlphaFx(c,0), core=AlphaFx(c,alpha);
        FxPanel(a,b,b+x,a+x,core,edge);
        FxPanel(a,b,b-x,a-x,core,edge);
    }

    void DiscFx(W center,float radius,Color c,float alpha,int steps=18)
    {
        W last=W.Right;
        Color core=AlphaFx(c,alpha), rim=AlphaFx(c,0);
        for(int i=1;i<=steps;i++)
        {
            W n=RadialFx(Tau*i/steps);
            FxVertex(center,core);FxVertex(center+last*radius,rim);FxVertex(center+n*radius,rim);
            last=n;
        }
    }

    // A soft round glow facing the seats.
    void GlowFx(W p,float radius,Color c,float alpha,float rim=0)
    {
        W last=W.Right*radius;
        Color core=AlphaFx(c,alpha), outer=AlphaFx(c,alpha*rim);
        for(int i=1;i<=14;i++)
        {
            float a=Tau*i/14;
            W n=(W.Right*Cos(a)+Sky*Sin(a))*radius;
            FxVertex(p,core);FxVertex(p+last,outer);FxVertex(p+n,outer);
            last=n;
        }
    }

    void SmokePuffFx(W at,float u,Color c,float size=1)
    {
        if(u<=0 || u>=1)return;
        float fade=1-u;
        FxRing(at+Sky*.05f,size*(.3f+1.1f*Sqrt(u)),.3f*size,c,fade*.8f,14);
        for(int i=0;i<7;i++)
        {
            W p=at+RadialFx(i*2.4f)*(size*(.2f+.6f*u))+Sky*(.2f+u*(1+.25f*i));
            MoteFx(p,size*(.16f+.12f*Sin(i*1.7f)),c,fade*.75f);
        }
    }

    void CrescentFx(W edge,W d,W side,float half,Color c,float alpha)
    {
        W last=edge-side*half-d*.45f;
        for(int i=1;i<=12;i++)
        {
            float k=i/6f-1;
            W next=edge+side*(k*half)-d*(k*k*.45f);
            FxPanel(last,next,next-d*.5f,last-d*.5f,AlphaFx(c,.8f*alpha),AlphaFx(c,0));
            WireFx(last,next,.028f,AshFlash,alpha);
            last=next;
        }
    }

    void CrackFx(W from,W d,float length,float seed,Color glow,float alpha)
    {
        W side=d.Cross(Sky), prev=from;
        int n=(int)System.Math.Clamp(length*3,2,16);
        for(int i=1;i<=n;i++)
        {
            W next=from+d*(length*i/n)+side*(.2f*Sin(i*2.7f+seed));
            WireFx(prev,next,.1f,StoneDark,alpha);
            WireFx(prev,next,.03f,glow,alpha);
            prev=next;
        }
    }

    // A translucent double of a fighter: head, trunk, legs and a blade.
    void GhostFx(W foot,W d,Color c,float alpha)
    {
        W side=d.Cross(Sky);
        MoteFx(foot+Sky*1.62f,.15f,c,alpha);
        WireFx(foot+Sky*1.45f,foot+Sky*.8f,.14f,c,alpha*.8f);
        WireFx(foot+Sky*.8f,foot+side*.18f,.07f,c,alpha*.7f);
        WireFx(foot+Sky*.8f,foot-side*.18f+d*.2f,.07f,c,alpha*.7f);
        WireFx(foot+Sky*1.35f,foot+Sky*1.1f+d*.55f,.05f,c,alpha*.8f);
        FxLine(foot+Sky*1.1f+d*.55f,foot+Sky*1.45f+d*1.5f,.05f,AshFlash,alpha);
    }

    void NewArtFx(CastFx e,int id,float t,float u,float prep,W live,W d,W side,W hand,W dst,W floor)
    {
        float fade=1-u;
        W start=e.Start, ground=live+Sky*.055f;
        Color glint=ArtGlint[id-16];
        switch(id)
        {
            case 16: // 그림자 걸음
                if(t<0)
                {
                    for(int i=0;i<6;i++)
                    {
                        W n=RadialFx(i*Tau/6+prep*5);
                        MoteFx(start+n*(.9f-.5f*prep)+Sky*(.3f+1.2f*FracFx(prep+i*.17f)),.14f,SmokeFlash,prep*.8f);
                    }
                    break;
                }
                SmokePuffFx(start,t/.5f,SmokeFlash,1.2f);
                if(t<.22f)
                {
                    FxLine(start+Sky,live+Sky,.1f,GloomFlash,1-t/.22f);
                    SmokePuffFx(live,t/.22f,SmokeFlash,.7f);
                }
                FxBlade(live+Sky,-d,1.5f,(t+.02f)/.24f,2.4f,.3f,AshFlash,.24f);
                break;
            case 17: // 도약 강타
                if(t<0)
                {
                    if(prep<.4f)FxRing(start+Sky*.05f,.4f+1.2f*prep,.2f,DustFlash,1-prep*2.5f,12);
                    break;
                }
                FxBlade(live+Sky*1.3f,d,2.2f,(t+.1f)/.3f,2.6f,-1.45f,SteelFlash,.42f);
                for(int i=0;i<2;i++)
                {
                    float w=ClampFx((t-i*.08f)/.4f);
                    if(w>0 && w<1)FxRing(floor,.4f+2.5f*Sqrt(w),.34f,i==0?GoldFlash:DustFlash,1-w);
                }
                for(int i=0;i<8;i++)
                    CrackFx(floor,RadialFx(i*Tau/8+.3f),2.3f*Sqrt(ClampFx(t/.15f)),i*1.9f,GoldFlash,fade);
                FxBurst(floor,ClampFx(t/.5f),16,2.1f,StoneLight,.07f);
                break;
            case 19: // 사자 발톱
                if(t<0)
                {
                    if(prep>.35f)FxBlade(live+Sky*1.5f,d,1.6f,(prep-.35f)/.7f,Tau,PI/2,GoldFlash,.3f);
                    break;
                }
                FxBlade(live+Sky*1.3f,d,2f,(t+.1f)/.26f,2.6f,-PI/2,GoldFlash,.4f);
                for(int i=-1;i<=1;i++)
                {
                    W from=ground+d*.6f+side*(.34f*i);
                    float reach=2.4f*Sqrt(ClampFx(t/.14f));
                    WireFx(from,from+d*reach,.09f,StoneDark,fade);
                    FxLine(from,from+d*reach,.05f,GoldFlash,fade);
                }
                FxBurst(floor,ClampFx(t/.45f),12,1.6f,StoneLight,.06f);
                break;
            case 20: // 돌진
                if(t<0)
                {
                    if(prep<.5f)break;
                    for(int i=0;i<4;i++)
                    {
                        W p=live+Sky*(.5f+.35f*i)+side*(.3f*Sin(i*2.1f));
                        FxLine(p-d*(1.2f+.5f*i),p,.05f,SteelFlash,(prep-.5f)*2);
                    }
                    break;
                }
                FxStar(dst-d*.5f,.6f*fade,SteelFlash,fade);
                for(int i=1;i<=3;i++)GhostFx(live-d*(.7f*i),d,SteelFlash,.3f*fade/i);
                FxBurst(dst-d*.4f,ClampFx(t/.35f),12,1.5f,SteelFlash);
                FxRing(ground,.4f+1.5f*u,.25f,DustFlash,fade*.8f,14);
                break;
            case 22: // 띄워 베기
                if(t<0)break;
                FxBlade(live+Sky*.9f,d,2.1f,(t+.08f)/.3f,2.7f,PI/2,SteelFlash,.34f);
                W under=Pos(e.Target.Pos,.05f);
                FxRing(under,.3f+1.2f*Sqrt(u),.22f,Gale,fade,14);
                for(int i=0;i<6;i++)
                {
                    W p=under+RadialFx(i*Tau/6+1)*.5f+Sky*(2.2f*FracFx(u*1.6f+i*.19f));
                    FxLine(p-Sky*.5f,p,.035f,Gale,fade*.8f);
                }
                break;
            case 23: // 환영 베기
                W wing=side*1.1f;
                if(t<0)
                {
                    GhostFx(live+wing*prep,d,Witch,prep*.6f);
                    break;
                }
                float run=ClampFx(t/.18f);
                W ghost=(start+wing).Lerp(Pos(e.Target.Pos)+d*1.3f-wing*.4f,run);
                if(t<.45f)
                {
                    GhostFx(ghost,d,Witch,.7f*(1-t/.45f));
                    FxLine(start+wing+Sky,ghost+Sky,.09f,Witch,.6f*(1-t/.45f));
                }
                FxBlade(dst-d*.3f,d,1.5f,(t+.05f)/.26f,2.5f,.85f,AshFlash,.28f);
                FxBlade(dst-d*.3f,d,1.5f,(t+.01f)/.26f,2.5f,-.85f+PI,Witch,.28f);
                break;
            case 24: // 전투의 함성
                if(t<0)break;
                for(int i=0;i<3;i++)
                {
                    float w=ClampFx((t-i*.11f)/.45f);
                    if(w>0 && w<1)FxRing(ground+Sky*(.1f+.5f*i),3.5f*w,.3f,i==1?HotFlash:BloodFlash,(1-w)*.9f,20);
                }
                W mouth=live+Sky*1.55f;
                for(int i=0;i<10;i++)
                {
                    W n=(RadialFx(i*Tau/10)+Sky*.25f*Sin(i*3)).Normalized();
                    float w=ClampFx(t/.3f);
                    FxLine(mouth+n*(.3f+2*w),mouth+n*(.8f+2.4f*w),.045f,AshFlash,1-w);
                }
                break;
            case 25: // 방패 강타
                if(t<0)break;
                FxStar(dst-d*.5f,.7f*fade,GoldFlash,fade);
                GlowFx(dst-d*.5f,.9f*fade,GoldFlash,.5f*fade);
                FxBurst(dst-d*.4f,ClampFx(t/.4f),14,1.7f,GoldFlash,.045f);
                FxBlade(dst-d*.9f,d,.9f,ClampFx(t/.3f),2.6f,PI/2,AshFlash,.3f);
                FxRing(ground,.4f+1.3f*u,.22f,DustFlash,fade*.7f,12);
                break;
            case 26: // 용의 발차기
                if(t<0)
                {
                    if(prep>.45f)FxLine(live+Sky*1.3f-d*1.6f,live+Sky*1.1f,.09f,HotFlash,(prep-.45f)*1.8f);
                    break;
                }
                FxStar(dst-d*.3f,.6f*fade,HotFlash,fade);
                GlowFx(dst-d*.3f,.8f*fade,HotFlash,.5f*fade);
                FxBurst(dst,ClampFx(t/.3f),9,1.2f,HotFlash);
                for(int i=-2;i<=2;i++)
                {
                    W p=dst+side*(.22f*i)+Sky*(.12f*i);
                    float w=ClampFx(t/.3f);
                    FxLine(p+d*(1.6f*w),p+d*(.6f+2.4f*w),.04f,AshFlash,1-w);
                }
                break;
            case 27: // 칼날비
                if(t<0 || t>.3f)break;
                float fly=t/.22f;
                for(int i=-2;i<=2;i++)
                {
                    W way=TurnFx(d,i*.2f);
                    W tip=start+Sky*(1.5f-.4f*ClampFx(fly))+way*(.5f+5.6f*ClampFx(fly));
                    ShardFx(tip-way*.5f,tip,.05f,SteelFlash,1-ClampFx(fly-.9f)*3);
                    FxLine(tip-way*1.6f,tip-way*.4f,.03f,AshFlash,.7f*(1-ClampFx(fly-.9f)*3));
                }
                break;
            case 28: // 쌍날 투척
                if(t>=0)
                {
                    FxBurst(dst,ClampFx(t/.3f),10,1.1f,SteelFlash);
                    break;
                }
                if(prep<.5f)break;
                for(int i=-1;i<=1;i+=2)
                {
                    float go=(prep-.5f)*2;
                    W disc=hand.Lerp(dst,go)+side*(i*1.1f*Sin(PI*go));
                    float turn=prep*40*i;
                    for(int k=0;k<4;k++)
                    {
                        W n=side*Cos(turn+k*PI/2)+d*Sin(turn+k*PI/2);
                        ShardFx(disc,disc+n*.62f,.1f,SteelFlash,1);
                    }
                    FxRing(disc,.62f,.1f,AshFlash,.7f,10);
                }
                break;
            case 29: // 번개 창
                if(t<0)
                {
                    if(prep<.55f)break;
                    float go=(prep-.55f)/.45f;
                    W tip=(hand+Sky*.5f).Lerp(dst,go)+Sky*(.6f*Sin(PI*go));
                    W tail=tip-(d-Sky*(.5f*Cos(PI*go))).Normalized()*1.5f;
                    WireFx(tail,tip,.035f,ChainRust,1);
                    ShardFx(tip-d*.35f,tip,.07f,StarIce,1);
                    ArcFx(tail,tip,.8f,Floor(prep*20),StarIce);
                    break;
                }
                FxBurst(dst,ClampFx(t/.35f),12,1.5f,StarIce,.05f);
                FxRing(floor,.3f+2.9f*Sqrt(u),.2f,StarIce,fade,18);
                for(int i=0;i<4;i++)
                    if(t<.3f)ArcFx(dst,dst+RadialFx(i*1.7f+e.Seed)*1.4f+Sky*Sin(i*2f)*.6f,1-t/.3f,Floor(t*22)+i,StarIce);
                break;
            case 31: // 지진 밟기
                if(t<0)break;
                float run2=4.9f*ClampFx(t/.2f);
                for(int i=-1;i<=1;i++)
                    CrackFx(ground+d*.5f,TurnFx(d,i*.16f),run2*(i==0?1:.8f),i*3.1f,Lava,fade);
                for(int i=1;i<=7;i++)
                {
                    float at=i*.65f;
                    if(at>run2)break;
                    float pop=ClampFx((t-at/24.5f)/.4f);
                    if(pop>=1)continue;
                    W root=ground+d*(.5f+at)+side*(.35f*Sin(i*2.3f));
                    ShardFx(root,root+(Sky+side*.3f*Cos(i*1.7f))*(1.15f*Sin(PI*Sqrt(pop))),.2f,StoneLight,1-pop);
                }
                FxRing(ground,.3f+1.6f*Sqrt(ClampFx(t/.3f)),.28f,DustFlash,1-ClampFx(t/.3f),14);
                FxBurst(ground+d*.6f,ClampFx(t/.45f),12,1.4f,StoneLight,.06f);
                break;
            case 32: // 달빛 참격
                if(t<0)
                {
                    FxStar(hand+Sky*.3f,.1f+.22f*prep,MoonBlue,prep);
                    FxLine(hand-Sky*.3f,hand+Sky*(.5f+.9f*prep),.07f,MoonBlue,prep);
                    break;
                }
                float sail=ClampFx(t/.3f);
                if(sail<1)
                {
                    W edge=start+Sky+d*(.6f+6.2f*sail);
                    CrescentFx(edge,d,side,1.35f,MoonBlue,1);
                    CrescentFx(edge-d*.3f,d,side,1.05f,StarIce,.6f);
                }
                for(int i=0;i<8;i++)
                {
                    float at=.8f+i*.75f;
                    float glow=ClampFx(t*22-at)*fade;
                    if(glow>0)FxStar(start+Sky*(.5f+.5f*Sin(i*2.2f))+d*at+side*(.7f*Cos(i*1.9f)),.07f,MoonBlue,glow);
                }
                break;
            case 34: // 천벌
                if(t<0)
                {
                    FxRing(floor,2.2f-1.5f*prep,.14f,Holy,prep*.9f,18);
                    FxStar(dst+Sky*(6-1.5f*prep),.15f+.3f*prep,Holy,prep);
                    break;
                }
                W top=floor+Sky*8.5f;
                if(t<.3f)
                {
                    float flash=1-t/.3f;
                    BeamFx(top,floor,.55f,Holy,flash*.7f);
                    BeamFx(top,floor,.14f,AshFlash,flash);
                    ArcFx(top,floor,flash,Floor(t*30),Holy);
                }
                FxRing(floor,.4f+2.8f*Sqrt(u),.3f,Holy,fade,20);
                FxBurst(floor,ClampFx(t/.4f),14,1.7f,Holy,.05f);
                break;
            case 39: // 전격 고리
                if(t<0)
                {
                    for(int i=0;i<3;i++)
                        ArcFx(hand,hand+RadialFx(i*2.1f+prep*9)*.7f+Sky*.3f,prep,Floor(prep*14)+i,StarIce);
                    break;
                }
                float grow=ClampFx(t/.32f);
                if(grow>=1)break;
                float radius=.5f+3.1f*grow;
                W mid=live+Sky*.9f, lastRim=mid+RadialFx(0)*radius;
                for(int i=1;i<=28;i++)
                {
                    W n=RadialFx(Tau*i/28);
                    W rim=mid+n*(radius+.2f*Sin(i*5.1f+Floor(t*40)))+Sky*(.25f*Sin(i*3.3f+Floor(t*30)));
                    WireFx(lastRim,rim,.07f,StarIce,.5f*(1-grow));
                    WireFx(lastRim,rim,.022f,AshFlash,1-grow);
                    lastRim=rim;
                }
                FxRing(ground,radius,.4f,StarIce,.5f*(1-grow),24);
                break;
            case 42: // 뼈 창
                if(t<0)
                {
                    for(int i=0;i<4;i++)
                    {
                        W n=TurnFx(side,i*PI/2+prep*6);
                        WireFx(hand+n*(.5f-.35f*prep)+Sky*n.X*.2f,hand,.02f,Bone,prep);
                    }
                    break;
                }
                float shot=t/.22f;
                if(shot>=1.15f)break;
                W head=start+Sky*1.1f+d*(.6f+6.2f*ClampFx(shot));
                float seen=1-ClampFx((shot-1)*6);
                ShardFx(head-d*1.7f,head,.085f,Bone,seen);
                for(int i=1;i<=3;i++)
                {
                    W knot=head-d*(.35f*i+.2f);
                    ShardFx(knot,knot-d*.3f+side*.22f,.04f,Bone,seen);
                    ShardFx(knot,knot-d*.3f-side*.22f,.04f,Bone,seen);
                }
                FxLine(head-d*3.2f,head-d*1.5f,.06f,Witch,.5f*seen);
                break;
            case 43: // 뼈 감옥
                if(t<0)
                {
                    FxRing(floor,1.3f-.5f*prep,.1f,Bone,prep*.8f,14);
                    break;
                }
                FxBurst(Pos(e.Target.Pos,.1f),ClampFx(t/.4f),10,1.1f,Bone,.045f);
                break;
            case 44: // 독 고리
                if(t<0)break;
                for(int i=0;i<2;i++)
                {
                    float w=ClampFx((t-i*.09f)/.42f);
                    if(w>0 && w<1)FxRing(ground+Sky*(.25f+.3f*i),.4f+3.2f*w,.42f,Venom,(1-w)*.9f,22);
                }
                break;
            case 46: // 순간이동
                if(t<0)
                {
                    for(int i=0;i<7;i++)
                    {
                        W n=(RadialFx(i*2.4f)+Sky*Sin(i*1.9f)).Normalized();
                        FxLine(start+Sky+n*(1.5f-1.2f*prep),start+Sky+n*(1.1f-prep),.03f,StarIce,prep);
                    }
                    break;
                }
                if(t<.3f)
                {
                    float flash=1-t/.3f;
                    BeamFx(start,start+Sky*(2.2f+3*t),.3f*flash,StarIce,flash*.8f);
                    BeamFx(live,live+Sky*(2.2f+3*t),.3f*flash,AshFlash,flash);
                    FxRing(start+Sky*.05f,.3f+1.5f*t/.3f,.2f,StarIce,flash,14);
                    FxRing(ground,1.6f-1.2f*t/.3f,.2f,StarIce,flash,14);
                    ArcFx(live+Sky*1.3f,dst,flash,Floor(t*30),StarIce);
                    ArcFx(dst+Sky*7,dst-Sky*.9f,flash,Floor(t*24)+3,AshFlash);
                }
                FxBurst(dst,ClampFx(t/.35f),10,1.3f,StarIce,.045f);
                break;
        }
    }

    void NewContactFx(CastFx e,W dst,W d,float t)
    {
        float brief=1-ClampFx(t/.3f);
        if(brief<=0)return;
        bool forked=e.ChainFrom!=e.Start;
        switch(e.ContactArt)
        {
            case 18:
                FxBurst(dst,t/.3f,6,.9f,SteelFlash);
                break;
            case 21:
                FxBlade(dst-d*.6f,d,.95f,(t+.04f)/.18f,2.2f,Sin(e.Seed)>0?.9f:-.9f+PI,AshFlash,.16f);
                break;
            case 30:
                if(t<.15f)
                {
                    W from=Pos(e.Source.Pos,1.15f);
                    FxLine(from,dst+d*.5f,.085f,SteelFlash,1-t/.15f);
                    FxLine(from,dst+d*.5f,.028f,AshFlash,1-t/.15f);
                }
                break;
            case 29: case 34:
                Color bolt=e.ContactArt==29?StarIce:Holy;
                if(forked)ArcFx(e.ChainFrom+Sky*1.1f,dst,brief,Floor(t*20)+e.Seed,bolt);
                FxStar(dst,.2f*brief,bolt,brief);
                break;
            case 33:
                FxStar(dst,.3f*brief,Holy,brief);
                FxBurst(dst,t/.3f,8,1,GoldFlash);
                break;
            case 35: case 38: case 40: case 47:
                FxBurst(dst-Sky*.4f,t/.3f,6,.9f,Lava,.05f);
                break;
            case 36: case 37:
                FxBurst(dst,t/.3f,5,.8f,StarIce);
                break;
            case 41:
                FxStar(dst,.22f*brief,StarIce,brief);
                break;
            case 44:
                for(int i=0;i<3;i++)
                    MoteFx(dst+RadialFx(i*2.1f+e.Seed)*.3f+Sky*(t*1.5f),.1f,Venom,brief*.8f);
                break;
        }
    }

    void DrawArtZones()
    {
        if(match.Done)return;
        float clock=match.Time;
        foreach(var z in match.Zones)
        {
            float age=z.Age, life=z.Life;
            float fade=age<life?1:1-ClampFx((age-life)/Battle.ArtZone.Linger);
            float born=ClampFx(age/.2f);
            W at=Pos(z.Pos,.06f), d=FlatFx(z.Dir), side=d.Cross(Sky);
            ZoneModelFx(z,age,life,fade,born,at,d,side,clock);
            switch(z.Id)
            {
                case 33: // 축복 망치
                {
                    if(age>=life)
                    {
                        FxBurst(at+Sky*1.1f,(age-life)/Battle.ArtZone.Linger,8,.9f,Holy);
                        break;
                    }
                    W origin=Pos(z.Origin,1.15f), prev=W.Zero;
                    float turn0=Atan2(z.Dir.Y,z.Dir.X);
                    for(int i=0;i<=10;i++)
                    {
                        float past=age-i*.035f;
                        if(past<0)break;
                        float a=turn0+past*7.5f;
                        W p=origin+new W(Cos(a),0,Sin(a))*(.7f+past*1.75f);
                        if(i>0)
                        {
                            WireFx(prev,p,.11f*(1-i/11f),GoldFlash,.55f*(1-i/11f));
                            WireFx(prev,p,.03f,AshFlash,.9f*(1-i/11f));
                        }
                        prev=p;
                    }
                    W head=Pos(z.Pos,1.15f);
                    W spin=RadialFx(age*16);
                    WireFx(head-spin*.45f,head+spin*.2f,.035f,ChainRust,1);
                    WireFx(head+spin*.2f-spin.Cross(Sky)*.24f,head+spin*.2f+spin.Cross(Sky)*.24f,.12f,Holy,1);
                    FxStar(head,.26f,Holy,.8f);
                    FxRing(Pos(z.Pos,.05f),.5f,.2f,Holy,.35f,10);
                    break;
                }
                case 35: // 운석
                {
                    const float Fall=.75f;
                    if(age<Fall)
                    {
                        float q=age/Fall;
                        DiscFx(at,2.2f,Lava,.18f+.22f*q);
                        DiscFx(at,.5f+1.6f*q,SmokeFlash,.6f*q);
                        FxRing(at,2.2f,.2f,Lava,.5f+.5f*q,22);
                        FxRing(at,2.2f*(1-q)+.15f,.12f,Ember,.9f*q,18);
                        W path=Sky*6.5f+side*2.6f-d*2;
                        W rock=at+Sky*.5f+path*(1-q*(.4f+.6f*q));
                        W back=path.Normalized();
                        FxLine(rock+back*5,rock,.85f,Lava,.9f);
                        FxLine(rock+back*3.4f,rock,.4f,Ember,1);
                        for(int i=1;i<=6;i++)
                            GlowFx(rock+back*(i*.8f)+RadialFx(i*2.4f+clock*3)*.12f*i,.35f+.1f*i,SmokeFlash,.6f-.08f*i,.3f);
                        GlowFx(rock,1.05f,Lava,.95f,.25f);
                        GlowFx(rock,.62f,Ember,1,.6f);
                        GlowFx(rock,.3f,AshFlash,1,.8f);
                        break;
                    }
                    float boom=age-Fall;
                    if(boom<.55f)
                    {
                        float w=boom/.55f;
                        if(boom<.2f)
                        {
                            float flash=1-boom/.2f;
                            DiscFx(at,2.6f,AshFlash,flash);
                            GlowFx(at+Sky*.9f,1.4f+2.2f*(1-flash),Ember,flash,.1f);
                        }
                        GlowFx(at+Sky*(.6f+1.2f*w),1.2f+1.4f*w,Lava,.8f*(1-w),.15f);
                        FxBurst(at,w,24,3.2f,Lava,.13f);
                        FxBurst(at+Sky*.2f,w,14,2.2f,Ember,.07f);
                        FxRing(at,.4f+2.6f*Sqrt(w),.7f,Lava,1-w,24);
                        FxRing(at,.2f+2*Sqrt(w),.4f,AshFlash,(1-w)*.9f,20);
                        for(int i=0;i<5;i++)
                            GlowFx(at+RadialFx(i*1.3f)*(.5f+w)+Sky*(.5f+2.6f*w+.3f*i),.5f+.5f*w,SmokeFlash,.6f*(1-w),.3f);
                    }
                    DiscFx(at,1.9f,StoneDark,.6f*fade);
                    DiscFx(at,1.2f,Lava,.3f*fade*(.7f+.3f*Sin(clock*9)));
                    for(int i=0;i<11;i++)
                    {
                        W root=at+RadialFx(i*2.4f)*(.25f+.13f*i);
                        float h=(.45f+.5f*Abs(Sin(clock*7+i*1.9f)))*fade;
                        ShardFx(root,root+Sky*h+side*(.12f*Sin(clock*5+i)),.16f,i%3==0?Ember:Lava,fade*.9f);
                    }
                    break;
                }
                case 36: // 눈보라
                {
                    FxRing(at,2.5f,.12f,StarIce,.4f*born*fade,24);
                    DiscFx(at,2.5f,StarIce,.1f*born*fade);
                    for(int i=0;i<18;i++)
                    {
                        float drop=FracFx(age*1.5f+i*.618f);
                        W land=at+RadialFx(i*2.4f)*(2.4f*Sqrt(FracFx(i*.377f+.1f)));
                        W wind=(side*.35f+d*.15f)*(1-drop)*5;
                        W tip=land+Sky*(5.5f*(1-drop))-wind;
                        float seen=born*fade*ClampFx(drop*6);
                        ShardFx(tip+(Sky*5.5f-wind*-.2f).Normalized()*.7f,tip,.07f,StarIce,seen);
                        if(drop>.9f)FxRing(land,(drop-.9f)*5,.1f,AshFlash,(1-drop)*8*fade,8);
                    }
                    for(int i=0;i<6;i++)
                        MoteFx(at+RadialFx(i*1.1f+clock*.7f)*(1.6f+.5f*Sin(i))+Sky*(.4f+.3f*Sin(clock*2+i)),.3f,StarIce,.16f*born*fade);
                    break;
                }
                case 37: // 얼음 구슬
                {
                    W orb=Pos(z.Pos,1.1f);
                    if(age>=life)
                    {
                        float w=(age-life)/Battle.ArtZone.Linger;
                        FxBurst(orb,w,16,2.2f,StarIce,.06f);
                        FxRing(Pos(z.Pos,.06f),.3f+1.9f*Sqrt(w),.3f,StarIce,1-w,20);
                        for(int i=0;i<10;i++)
                        {
                            W n=RadialFx(i*Tau/10);
                            ShardFx(orb+n*(1.9f*w),orb+n*(.5f+1.9f*w),.09f,AshFlash,1-w);
                        }
                        break;
                    }
                    GlowFx(orb,.95f*born,MoonBlue,.5f,0);
                    GlowFx(orb,.6f*born,StarIce,.9f,.5f);
                    GlowFx(orb,.3f*born,AshFlash,1,.8f);
                    FxRing(orb-Sky*.02f,.85f,.1f,MoonBlue,.8f*born,14);
                    FxRing(Pos(z.Pos,.05f),.7f,.3f,StarIce,.25f,12);
                    for(int i=0;i<8;i++)
                    {
                        float far=FracFx(age*2.6f+i*.125f);
                        W n=RadialFx(i*Tau/8+age*2.2f);
                        ShardFx(orb+n*(.5f+1.5f*far),orb+n*(1+1.5f*far),.09f,StarIce,(1-far)*born);
                    }
                    break;
                }
                case 38: // 불의 벽
                {
                    for(int i=-8;i<=8;i++)
                    {
                        W root=at+side*(i*.325f);
                        float open=ClampFx(age/.25f-Abs(i)*.08f)*fade;
                        if(open<=0)continue;
                        float h=(1.25f+.6f*Abs(Sin(clock*8+i*1.7f)))*open;
                        W lick=side*(.14f*Sin(clock*6+i*2.3f))+d*(.1f*Cos(clock*5+i));
                        ShardFx(root,root+Sky*h+lick,.24f,Lava,.85f*open);
                        ShardFx(root,root+Sky*(h*.6f)+lick*.5f,.12f,Ember,open);
                        if((i&1)==0)
                        {
                            float up=FracFx(clock*1.3f+i*.21f);
                            MoteFx(root+Sky*(h+up*1.2f)+lick*3,.05f,Ember,(1-up)*open);
                        }
                    }
                    WireFx(at-side*2.7f,at+side*2.7f,.2f,Lava,.35f*fade*born);
                    break;
                }
                case 40: // 불뱀
                {
                    float up=born*fade;
                    W aim=Pos(z.Aim,1);
                    for(int i=0;i<3;i++)
                    {
                        W root=at+RadialFx(i*Tau/3+.5f)*.5f;
                        W lookAt=(aim-root-Sky*1.5f);
                        lookAt=lookAt.LengthSquared()<.01f?d:lookAt.Normalized();
                        W prev=root;
                        for(int k=1;k<=5;k++)
                        {
                            float s=k/5f;
                            W sway=RadialFx(clock*3.2f+i*2.1f+s*2.5f)*(.2f*s);
                            W p=root+Sky*(1.6f*s*up)+sway+lookAt*(.25f*s*s);
                            WireFx(prev,p,.1f-.05f*s,Lava,up);
                            WireFx(prev,p,.03f,Ember,up);
                            prev=p;
                        }
                        ShardFx(prev,prev+lookAt*.42f,.12f,Lava,up);
                        FxStar(prev+lookAt*.15f,.06f,Ember,up);
                        float since=age-z.Shot;
                        if(since>=0 && since<.16f && z.Step%3==i)
                        {
                            W ball=prev.Lerp(aim,since/.16f);
                            FxLine(prev,ball,.16f,Lava,1);
                            GlowFx(ball,.3f,Lava,1,.3f);
                            GlowFx(ball,.15f,Ember,1,.8f);
                        }
                    }
                    FxRing(at,.85f,.2f,Lava,.4f*up,12);
                    break;
                }
                case 44: // 독 고리
                {
                    float seen=born*fade;
                    FxRing(at,3.2f,.2f,Venom,.55f*seen,24);
                    DiscFx(at,3.2f,Venom,.14f*seen);
                    for(int i=0;i<16;i++)
                    {
                        W p=at+RadialFx(i*2.4f+clock*.5f)*(3*Sqrt(FracFx(i*.618f)))+Sky*(.4f+.35f*Sin(clock*1.7f+i));
                        GlowFx(p,.6f+.15f*Sin(i),Venom,.34f*seen);
                    }
                    for(int i=0;i<8;i++)
                    {
                        float up=FracFx(clock*.9f+i*.37f);
                        W p=at+RadialFx(i*1.9f)*(2.6f*FracFx(i*.41f))+Sky*(up*1.6f);
                        MoteFx(p,.06f,AshFlash,(1-up)*.6f*seen);
                    }
                    break;
                }
                case 45: // 회오리바람
                {
                    float seen=born*fade;
                    for(int k=0;k<8;k++)
                    {
                        float s=k/7f;
                        W c=at+Sky*(.1f+2.6f*s)+RadialFx(clock*9+k*.9f)*(.1f+.22f*s);
                        FxRing(c,.28f+.75f*s,.16f,Gale,(.7f-.3f*s)*seen,12);
                    }
                    for(int i=0;i<6;i++)
                    {
                        float s=FracFx(clock*1.4f+i*.17f);
                        W n=RadialFx(clock*11+i*1.05f);
                        W p=at+Sky*(2.6f*s)+n*(.3f+.75f*s);
                        FxLine(p-n.Cross(Sky)*.5f,p,.035f,i%2==0?StoneLight:AshFlash,seen*(1-s));
                    }
                    FxRing(at,.9f,.3f,DustFlash,.5f*seen,12);
                    break;
                }
                case 47: // 화산
                {
                    float seen=born*fade;
                    DiscFx(at,1.5f,StoneDark,.6f*seen);
                    DiscFx(at,.9f,Lava,(.5f+.3f*Sin(clock*11))*seen);
                    FxRing(at,2.3f,.1f,Lava,.35f*seen,22);
                    for(int i=0;i<5;i++)
                        CrackFx(at,RadialFx(i*Tau/5+.4f),1.9f*born,i*2.3f,Lava,fade);
                    for(int i=0;i<14;i++)
                    {
                        float fly=FracFx(age*1.7f+i*.618f);
                        W n=RadialFx(i*2.4f);
                        float reach=.5f+1.7f*FracFx(i*.377f), high=2.2f+1.6f*FracFx(i*.53f);
                        W p=at+n*(reach*fly)+Sky*(high*4*fly*(1-fly));
                        W before=at+n*(reach*(fly-.06f))+Sky*(high*4*(fly-.06f)*(1.06f-fly));
                        FxLine(before,p,.07f,Lava,seen);
                        GlowFx(p,.2f,i%3==0?Ember:Lava,seen,.4f);
                    }
                    BeamFx(at,at+Sky*(1.4f+.5f*Sin(clock*13)),.3f,Lava,.6f*seen);
                    BeamFx(at,at+Sky*(.9f+.3f*Sin(clock*17)),.14f,Ember,.9f*seen);
                    for(int i=0;i<5;i++)
                    {
                        float up=FracFx(clock*.8f+i*.2f);
                        MoteFx(at+Sky*(1+3*up)+RadialFx(i*2.2f)*(.3f+.5f*up),.3f+.3f*up,SmokeFlash,.45f*(1-up)*seen);
                    }
                    break;
                }
            }
        }
    }

    void DrawArtFlows()
    {
        if(match.Done)return;
        float clock=match.Time;
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            W foot=Pos(match.DisplayPos(f),.06f);
            FlowModelFx(f,foot,clock);
            if(f.Fury>0)
            {
                float a=ClampFx(f.Fury*2);
                for(int i=0;i<6;i++)
                {
                    float up=FracFx(clock*1.6f+i*.17f);
                    W p=foot+RadialFx(i*Tau/6+clock)*.5f+Sky*(.2f+1.7f*up);
                    FxLine(p-Sky*.3f,p,.045f,i%2==0?BloodFlash:HotFlash,a*(1-up));
                }
                FxRing(foot,.75f,.16f,BloodFlash,.5f*a,12);
            }
            if(f.Cage>0)
            {
                float a=ClampFx(f.Cage*3), rise=ClampFx((1.8f-f.Cage)/.14f);
                for(int i=0;i<9;i++)
                {
                    W n=RadialFx(i*Tau/9);
                    W root=foot+n*.85f, tip=foot+n*.5f+Sky*(2.1f*rise);
                    ShardFx(root,tip,.085f,Bone,a);
                    ShardFx(root.Lerp(tip,.55f),root.Lerp(tip,.7f)+n*.22f,.04f,Bone,a);
                }
                FxRing(foot,.95f,.12f,Bone,.5f*a,12);
            }
            if(f.ArtFlow<=0)continue;
            float span=f.ArtFlowSpan, age=span-f.ArtFlow;
            float edge=ClampFx(age/.1f)*ClampFx(f.ArtFlow/.12f);
            W d=FlatFx(f.ArtDir), side=d.Cross(Sky);
            switch(f.ArtId)
            {
                case 18: // 칼날 폭풍
                    for(int i=0;i<3;i++)
                    {
                        float sweep=FracFx(age*3.2f+i/3f);
                        W dir=RadialFx(i*Tau/3-age*20*f.Side);
                        FxBlade(foot+Sky*(.75f+.3f*i),dir,2.5f-.2f*i,.05f+.9f*sweep,Tau,.14f*(i-1),i==1?SteelFlash:ColdIron,.5f);
                    }
                    FxRing(foot,2.6f,.3f,DustFlash,.4f*edge,22);
                    for(int i=0;i<6;i++)
                    {
                        W n=RadialFx(i*Tau/6+age*14);
                        FxLine(foot+n*2.2f+Sky*.1f,foot+n*2.6f+n.Cross(Sky)*.7f+Sky*.5f,.04f,StoneLight,.7f*edge);
                    }
                    break;
                case 21: // 열의
                    for(int i=0;i<2;i++)
                    {
                        float beat=age/.15f-i*.5f;
                        if(beat<0)continue;
                        int n=(int)beat;
                        float tilt=(n+i)%2==0?.95f:-.95f+PI;
                        FxBlade(foot+Sky*1.05f,d,2.1f,FracFx(beat),2.3f,tilt,i==0?AshFlash:SteelFlash,.22f);
                    }
                    for(int i=1;i<=2;i++)
                        GhostFx(foot-side*(.35f*i*Sin(age*21))-d*(.2f*i),d,SteelFlash,.16f*edge/i);
                    break;
                case 30: // 연속 찌르기
                    FxRing(foot,.9f,.14f,SteelFlash,.4f*edge,12);
                    break;
                case 41: // 혜성 광선
                {
                    W muzzle=foot+Sky*1.05f+d*.8f, end=muzzle+d*7.4f;
                    float pulse=.85f+.15f*Sin(clock*40);
                    BeamFx(muzzle,end,.62f*edge*pulse,MoonBlue,.45f*edge);
                    BeamFx(muzzle,end,.3f*edge,StarIce,.85f*edge);
                    BeamFx(muzzle,end,.1f*edge,AshFlash,edge);
                    FxStar(muzzle,.4f*edge*pulse,StarIce,edge);
                    FxStar(end,.3f*edge,AshFlash,edge);
                    for(int i=0;i<5;i++)
                    {
                        float along=FracFx(age*2.4f+i*.2f);
                        W c=muzzle+d*(7.4f*along);
                        W x=side*(.5f*edge), y=Sky*(.5f*edge);
                        W last=c+x;
                        for(int k=1;k<=10;k++)
                        {
                            W next=c+x*Cos(Tau*k/10)+y*Sin(Tau*k/10);
                            WireFx(last,next,.03f,MoonBlue,(1-along)*edge);
                            last=next;
                        }
                    }
                    for(int i=0;i<8;i++)
                    {
                        float along=FracFx(age*3.1f+i*.137f);
                        W p=muzzle+d*(7.4f*along)+TurnFx(side,i*2.4f)*.1f+Sky*(.45f*Sin(i*2.4f+clock*9));
                        MoteFx(p,.05f,AshFlash,edge);
                    }
                    FxRing(foot,1,.2f,MoonBlue,.5f*edge,14);
                    break;
                }
            }
        }
    }
}

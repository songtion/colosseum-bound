using Godot;
using W = Godot.Vector3;
using static System.MathF;

public partial class Game
{
    // Shared with the interface, indexed by the simulation's element IDs.
    static readonly Color[] AilmentFxColors =
    {
        new("adcf53"), new("eb2636"), new("8edfff"),
        new("ff8128"), new("ffe383"), new("ac8ed2")
    };
    static readonly Color[] PassiveFxColors =
    {
        new("adf0dc"),new("ff835d"),new("e1be7b"),new("ffe7a0"),
        new("90e1fd"),new("f94e57"),new("cc9e61"),new("91e397")
    };
    static readonly Color Briar=new("74af61"), Witch=new("d48eff"),
        ColdIron=new("8399af"), StarIce=new("bdeaff"), ChainRust=new("cb8d58");
    readonly W?[] lastArc=new W?[8];

    // Short connected strokes for chains, sigils and lightning. They share the
    // transient vertex buffer with the blades, so extra casts create no nodes.
    void WireFx(W a,W b,float r,Color c,float alpha)
    {
        W x=(b-a).Cross(Towards).Normalized()*r;
        Color tint=AlphaFx(c,alpha);
        x*=1.9f; FxShape(a-x,a+x,b+x,b-x,new(0,-1),new(0,1),new(1,1),new(1,-1),tint,tint,tint,tint,7,0);
    }

    void ArcFx(W a,W b,float power,float phase,Color c)
    {
        W prev=a;
        int n=(int)System.Math.Clamp(a.DistanceTo(b)*2.6f,4,12);
        for(int i=1;i<=n;i++)
        {
            float u=i/(float)n;
            W next=a.Lerp(b,u);
            if(i<n) next+=(W.Right*Sin(i*8.92f+phase)+Sky*Cos(i*4.21f-phase))*.154f;
            WireFx(prev,next,.048f,c,.33f*power);
            WireFx(prev,next,.016f,AshFlash,power);
            prev=next;
        }
    }

    void ShardFx(W foot,W tip,float width,Color c,float alpha)
    {
        W side=(tip-foot).Cross(Towards).Normalized()*width;
        W ridge=foot.Lerp(tip,.31f)+Towards*width;
        Color light=AlphaFx(c,alpha), shade=AlphaFx(c,.41f*alpha);
        FxVertex(foot-side,shade);FxVertex(ridge,light);FxVertex(tip,light);
        FxVertex(foot+side,shade);FxVertex(ridge,shade);FxVertex(tip,light);
        FxVertex(foot-side,shade);FxVertex(ridge,light);FxVertex(foot+side,shade);
    }

    void MoteFx(W p,float radius,Color c,float alpha)
    {
        W x=W.Right*radius, y=Sky*radius;
        FxPanel(p-x,p+y,p+x,p-y,AlphaFx(c,alpha),AlphaFx(c,alpha*.53f));
    }

    // Keep sustained effects near the lower silhouette. During a pause the
    // simulation clock and the cached mesh both freeze.
    void DrawActiveConditions()
    {
        foreach(var f in match.Fighters)
        {
            if(!f.Alive) continue;
            W foot=Pos(f.Pos,.06f);
            float clock=match.Time+f.Kind*.43f;
            for(int k=0;k<AilmentFxColors.Length;k++)
            {
                float remain=f.Ailments[k];
                if(remain<=0) continue;
                float alpha=ClampFx(remain*4);
                Color c=AilmentFxColors[k];
                switch(k)
                {
                    case 0: // Bubbles dissolving in poisoned air
                        for(int j=0;j<4;j++)
                        {
                            float v=(clock*1.14f+.25f*j)%1;
                            W p=foot+Sky*(.19f+v*1.32f)+RadialFx(j*2.4f+v)*.57f;
                            MoteFx(p,.14f+v*.17f,c,alpha*.21f*(1-v));
                            MoteFx(p,.064f,c,alpha*Sin(v*PI));
                        }
                        break;
                    case 1:
                        for(int j=0;j<3;j++)
                        {
                            float v=(clock*2.4f+.33f*j)%1;
                            W p=foot+Sky*(1-v*v)+RadialFx(j*2.4f)*.42f;
                            FxLine(p+Sky*.21f,p,.049f,c,alpha);
                        }
                        break;
                    case 2:
                        for(int j=0;j<5;j++)
                        {
                            W n=RadialFx(j*Tau/5+.65f);
                            ShardFx(foot+n*.34f,foot+n*.54f+Sky*(.39f+.16f*Cos(j*2)),.1f,c,alpha);
                        }
                        break;
                    case 3:
                        for(int j=0;j<6;j++)
                        {
                            float v=(clock*2.11f+.17f*j)%1;
                            W p=foot+RadialFx(j*2.4f+v*.56f)*.39f+Sky*(.06f+v*.97f);
                            ShardFx(p,p+Sky*(.56f-.24f*v)+W.Right*Sin(12*v+j)*.11f,
                                .147f*(1-v),j%2==0?c:BloodFlash,alpha*(1-v));
                        }
                        break;
                    case 4:
                        W q=foot+W.Right*.54f;
                        ArcFx(q+Sky*1.56f,q+Sky*.29f,.87f*alpha,Floor(clock*14),c);
                        ArcFx(foot-W.Right*.51f+Sky*.66f,foot+Sky*1.57f,.74f*alpha,Floor(clock*13),c);
                        break;
                    case 5: // Oxidised scales flake off the cuirass
                        for(int j=0;j<5;j++)
                        {
                            float v=(clock*1.62f+.2f*j)%1;
                            W p=foot+RadialFx(j*2.4f)*(.38f+.35f*v)+Sky*(1.35f-v*v*1.34f);
                            MoteFx(p,.075f,c,alpha*(1-v));
                        }
                        break;
                }
            }
            if(f.PassiveTime>0 && (uint)f.PassiveId<PassiveFxColors.Length)
            {
                Color p=PassiveFxColors[f.PassiveId];
                float alpha=Min(1,f.PassiveTime*4)*.72f;
                for(int j=0;j<3;j++)
                {
                    W n=RadialFx(j*Tau/3+clock*3.2f);
                    FxLine(foot+n*.58f,foot+n*.58f+n.Cross(Sky)*.4f,.045f,p,alpha);
                }
            }
        }
    }

    void ConditionBurstFx(CastFx e,W dst,float u)
    {
        int k=e.Count;
        if((uint)k>=AilmentFxColors.Length)return;
        Color c=AilmentFxColors[k];
        float alpha=1-u;
        switch(k)
        {
            case 0:
                for(int j=0;j<7;j++)
                {
                    W p=dst+RadialFx(j*2.4f)*(.18f+.63f*u)+Sky*(u*(1+Cos(j)*.42f)-.53f);
                    MoteFx(p,.16f+.25f*u,c,alpha*.44f);
                    MoteFx(p,.076f,c,alpha);
                }
                break;
            case 1:
                FxBlade(dst,e.Axis,1.04f,u,3.42f,-1.08f,WetBlood,.34f);
                break;
            case 2:
                FxRing(e.End+Sky*.08f,.3f+u,.16f,c,alpha,12);
                FxBurst(dst-Sky*.4f,u,9,1.2f,c,.076f);
                break;
            case 3:
                for(int j=0;j<6;j++)
                {
                    W p=e.End+RadialFx(j*2.4f)*.49f+Sky*u;
                    ShardFx(p,p+Sky*alpha*(1+Sin(j)*.36f),.16f,c,alpha);
                }
                break;
            case 4:
                ArcFx(dst+Sky*1.54f,dst-Sky*.81f,alpha,Floor(u*9),c);
                FxBurst(dst,u,9,.99f,c);
                break;
            case 5:
                for(int j=0;j<8;j++)
                {
                    W n=RadialFx(j*.785f), p=dst+n*(.35f+.74f*u)-Sky*u*u;
                    ShardFx(p,p+n*.17f+Sky*(.27f-u*.54f),.11f,c,alpha);
                }
                break;
        }
    }

    void DamageTickFx(CastFx e,W dst,W axis,float t,float u)
    {
        int k=e.DamageElement;
        if(k==1) BloodSpurt(e,dst,axis,t);
        else if((uint)k<AilmentFxColors.Length)
        {
            Color c=AilmentFxColors[k];
            for(int j=0;j<5;j++)
            {
                W p=dst+RadialFx(j*2.4f+e.Seed)*(.26f+u*.33f)+Sky*(.52f*u-.24f);
                FxLine(p,p+Sky*.24f,.049f,c,1-u);
            }
        }
    }

    void PassiveFx(CastFx e,W foot,float u)
    {
        if(!e.Source.Alive || (uint)e.Count>=PassiveFxColors.Length)return;
        float fade=1-u;
        W center=foot+Sky;
        Color c=PassiveFxColors[e.Count];
        FxRing(foot+Sky*.07f,.38f+Sqrt(u)*.87f,.17f,c,fade,16);
        switch(e.Count)
        {
            case 0: case 3: // Cleanse and victory
                for(int i=0;i<7;i++)
                {
                    W n=RadialFx(i*2.4f+(e.Count==0?u*2:0));
                    W p=foot+n*(.67f-.27f*u)+Sky*(u*1.67f);
                    FxLine(p,p+Sky*.57f,.049f,c,fade);
                }
                break;
            case 1: // Predator's claw marks
                for(int i=-1;i<=1;i++)
                {
                    W p=center+Towards*.43f+W.Right*i*.19f;
                    FxLine(p+W.Right*.3f+Sky*.54f,p-W.Right*.3f-Sky*.52f,.072f,c,fade);
                }
                break;
            case 2: case 6:
                for(int i=0;i<6;i++)
                {
                    W n=RadialFx(i*Tau/6);
                    float height=e.Count==2?1.29f:.52f;
                    ShardFx(foot+n*.81f,foot+n*.59f+Sky*height,.235f,c,fade);
                }
                break;
            case 4:
                FxBlade(center,W.Right,.86f,u,Tau,.55f,c,.28f);
                FxBlade(center,-W.Right,.86f,u,Tau,-.55f,c,.28f);
                break;
            case 5:
                for(int i=0;i<7;i++)
                {
                    W n=RadialFx(i*2.4f+u*2)+Sky*Sin(i)*.57f;
                    FxLine(center+n*(fade+.49f),center+n*fade,.081f,c,fade);
                }
                break;
            case 7:
                W cross=center+Towards*.61f+Sky*(u*.51f-.21f);
                WireFx(cross-W.Right*.28f,cross+W.Right*.28f,.073f,c,fade);
                WireFx(cross-Sky*.28f,cross+Sky*.28f,.073f,c,fade);
                break;
        }
    }

    // Multi-target magic uses resolved hits, not a second search for likely victims.
    void SpellContactFx(CastFx e,W dst,float t)
    {
        float fade=1-ClampFx(t/.31f);
        if(fade<=0)return;
        if(e.ContactArt==8)
        {
            W from=e.ChainFrom+Sky*1.23f;
            ArcFx(from,dst,fade,Floor(t*18)+e.Seed,StarIce);
            FxStar(dst,.23f*fade,StarIce,fade);
        }
        else
        {
            W head=dst+Sky*(Max(0,.075f-t)*17-.58f);
            W tail=head+(Sky*3.3f+W.Right*.72f)*fade;
            ShardFx(tail,head,.14f,StarIce,fade);
            WireFx(tail,head,.022f,AshFlash,fade);
            FxBurst(dst-Sky*.61f,1-fade,7,1.21f,StarIce);
        }
    }

    void ExtraArtFx(CastFx e,float t,float u,W live,W d,W src,W dst,float prep)
    {
        int id=e.Source.ArtId;
        float fade=1-u;
        W side=d.Cross(Sky), floor=e.End+Sky*.055f;
        W hand=live+d*.61f+Sky*1.27f;
        if(t<0)
        {
            Color glint=id switch
            {
                0 or 8 or 9 or 15 => StarIce,
                2 or 3 or 11 => GoldFlash,
                6 or 7 or 14 => BloodFlash,
                10 or 13 => Witch,
                12 => Briar,
                >= 16 => ArtGlint[id-16],
                _ => SteelFlash
            };
            FxStar(hand,.045f+.093f*prep,glint,prep);
            if(id>=8)
                FxRing(live+Sky*.07f,1.11f-.52f*prep,.16f,glint,prep*.81f,12);
        }
        switch(id)
        {
            case 0: // 검기
                float v=ClampFx((t+.115f)/.29f);
                if(v<=0 || v>=1)break;
                W edge=src+d*(.48f+5.92f*v);
                W last=edge-side*.8f-d*.45f;
                for(int i=1;i<=12;i++)
                {
                    float k=i/6f-1;
                    W next=edge+side*(k*.8f)-d*(k*k*.45f);
                    FxPanel(last,next,next-d*.42f,last-d*.42f,AlphaFx(RuneFlash,.79f),AlphaFx(RuneFlash,0));
                    WireFx(last,next,.025f,AshFlash,1);
                    last=next;
                }
                break;
            case 1: // 발도
                if(t<-.047f)break;
                FxLine(src,dst+.98f*d,.098f,SteelFlash,fade*fade);
                FxBlade(live+Sky,d,1.52f,(t+.067f)/.27f,2.62f,.22f,AshFlash,.28f);
                break;
            case 2: // 파쇄격
                FxBlade(src,d,Min(3.03f,src.DistanceTo(dst)),(t+.168f)/.29f,1.67f,-1.46f,GoldFlash,.37f);
                if(t<0)break;
                FxBurst(floor,u,13,1.92f,ChainRust,.06f);
                for(int i=0;i<7;i++)
                {
                    W n=RadialFx(i*2.4f);
                    FxLine(floor,floor+n*(1.46f*Sqrt(u)),.068f,GoldFlash,fade);
                }
                break;
            case 3: // 사슬 갈고리
                if(t>.39f)break;
                W hook=hand.Lerp(t<0 ? dst : Pos(e.Target.Pos,1),prep*prep);
                if(t>.16f)hook=hook.Lerp(hand,ClampFx((t-.16f)/.23f));
                int links=System.Math.Clamp((int)(hand.DistanceTo(hook)*4.2f),1,24);
                W prev=hand;
                for(int i=1;i<=links;i++)
                {
                    float s=i/(float)links;
                    W next=hand.Lerp(hook,s)-Sky*Sin(PI*s)*.19f;
                    WireFx(prev,next,i%2==0?.029f:.051f,i%2==0?ChainRust:ColdIron,fade);
                    prev=next;
                }
                WireFx(hook,hook+Sky*.245f,.054f,ChainRust,fade);
                ShardFx(hook+Sky*.245f,hook+Sky*.17f-d*.21f,.079f,SteelFlash,fade);
                break;
            case 4: // 폭풍 찌르기
                for(int i=-1;i<=1;i+=2)
                {
                    float strength=1-ClampFx(Abs(t-.065f*i)/.145f);
                    if(strength<=0)continue;
                    W tip=dst+d*.59f+side*.16f*i;
                    FxLine(src+side*.36f*i,tip,.12f,SteelFlash,strength);
                    FxLine(src,tip,.035f,AshFlash,strength);
                }
                break;
            case 5: // 흑철 회오리
                FxBlade(live+Sky*.93f,d,3.23f,u,Tau,.11f,ColdIron,.49f);
                FxBlade(live+Sky*1.16f,-d,2.91f,u,Tau,-.12f,SteelFlash,.25f);
                break;
            case 6: // 심장 꿰기
                W heart=dst+Sky*.17f;
                if(t<0)
                {
                    FxRing(heart,.49f-.31f*prep,.078f,WetBlood,.91f,12);
                    break;
                }
                FxLine(src,heart+d*.86f,.14f,WetBlood,fade);
                FxLine(src,heart+d*.86f,.038f,AshFlash,fade);
                FxBurst(heart,u,10,1.34f,BloodFlash,.046f);
                break;
            case 7: // 피의 원반
                W disk=t<0 ? hand.Lerp(dst,prep) : dst.Lerp(hand,ClampFx(u*1.36f));
                disk+=side*Sin(PI*(t<0 ? prep : u))*(t<0?.53f:-.53f);
                FxRing(disk,.51f,.19f,WetBlood,fade,14);
                for(int i=0;i<5;i++)
                {
                    W n=RadialFx(i*Tau/5+22*t);
                    ShardFx(disk+n*.39f,disk+n*.56f+n.Cross(Sky)*.38f,.093f,BloodFlash,fade);
                }
                break;
            case 8: // 연쇄 번개
                if(t<0) ArcFx(hand,hand+d*.63f+Sky*.54f,prep,Floor(prep*8),StarIce);
                else if(u<.43f) FxBurst(hand,u/.43f,6,.62f,StarIce);
                break;
            case 9: // 서리 송곳
                if(t<0)break;
                for(int i=0;i<9;i++)
                {
                    W n=RadialFx(i*2.4f);
                    float length=Sin(PI*Pow(u,.58f))*(1.12f+.41f*Cos(i*1.31f));
                    W root=floor+n*(.44f+.181f*i);
                    ShardFx(root,root+(Sky+n*.27f)*length,.17f,StarIce,fade);
                }
                FxRing(floor,2*Sqrt(u),.18f,AilmentFxColors[2],fade,18);
                break;
            case 10: // 마녀불
                if(t>=0)
                {
                    FxBurst(dst,u,13,1.33f,Witch,.064f);
                    break;
                }
                for(int i=0;i<3;i++)
                {
                    float angle=i*Tau/3+prep*4;
                    W n=side*Cos(angle)+Sky*Sin(angle);
                    W ember=hand.Lerp(dst,prep)+n*(.71f*Sin(PI*prep));
                    FxLine(ember-d*.61f,ember,.14f,Witch);
                    FxStar(ember,.11f,MoonFlash,1);
                }
                break;
            case 11: // 침묵의 종
                if(t<0)break;
                for(int i=0;i<3;i++)
                {
                    float wave=ClampFx((t-i*.097f)/.386f);
                    if(wave>0 && wave<1)
                        FxRing(floor+Sky*(1-wave)*.82f,2.4f*wave,.18f,GoldFlash,1-wave,18);
                }
                break;
            case 12: // 가시 장막
                if(t<0)break;
                for(int i=0;i<12;i++)
                {
                    W n=RadialFx(i*Tau/12), root=live+n*(1.4f+u*1.47f);
                    W tip=root+(Sky+n*.79f)*Sin(Sqrt(u)*PI)*1.39f;
                    ShardFx(root,tip,.16f,Briar,fade);
                    ShardFx(root.Lerp(tip,.47f),tip-n*.68f,.083f,Briar,fade);
                }
                break;
            case 13: // 영혼 수확
                if(t<0)break;
                for(int i=0;i<6;i++)
                {
                    float k=ClampFx(1.48f*u-i*.083f);
                    W p=dst.Lerp(hand,k)+Sin(PI*k)*(Sky*(.83f+.38f*Sin(i))+side*.48f*Cos(k*Tau+i));
                    FxLine(p+d*.69f,p,.076f,Witch,fade);
                    MoteFx(p,.083f,MoonFlash,fade);
                }
                break;
            case 14: // 낙인
                W brand=dst+Towards*.62f;
                float scale=.36f+.37f*(1-prep)+.27f*u;
                W x=W.Right*scale, y=Sky*scale;
                float alpha=prep*fade;
                WireFx(brand-y,brand+x,.032f,BloodFlash,alpha);
                WireFx(brand+x,brand+y,.032f,BloodFlash,alpha);
                WireFx(brand+y,brand-x,.032f,BloodFlash,alpha);
                WireFx(brand-x,brand-y,.032f,BloodFlash,alpha);
                WireFx(brand+y*1.51f,brand-y*1.6f,.042f,BloodFlash,alpha);
                if(t>0)FxBurst(brand,u,9,.83f,BloodFlash);
                break;
            case 15: // 별의 파편
                if(t<0)
                {
                    for(int i=-1;i<=1;i++)
                    {
                        W p=hand+W.Right*i*.39f+Sky*(prep+1-i*i*.18f);
                        FxStar(p,.11f,StarIce,prep);
                    }
                }
                else if(u<.52f) FxBurst(hand+Sky,u/.52f,8,.89f,StarIce);
                break;
            default:
                NewArtFx(e,id,t,u,prep,live,d,side,hand,dst,floor);
                break;
        }
    }
}

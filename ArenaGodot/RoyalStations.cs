using Godot;
using static System.MathF;
using static RoyalCraft;
using Part=Gladiator.MeshPart;
using V3=Godot.Vector3;

public partial class Game
{
    RoyalStation[] royalStations;
    Cellar stationCellar;
    float vaultVisitTime,bellAge;
    int bellCount;
    RoyalCraft stationCraft;
    Run stationRun;
    void BuildSideRooms()
    {
        if(cellar==null || run==null)return;
        if(stationCellar==cellar)
        {
            if(stationRun==run){TickSideRooms(0);return;}
            foreach(var old in royalStations)old?.Retire();
            cellBlock?.Retire();
        }
        stationCellar=cellar;
        stationRun=run;
        vaultVisitTime=0;
        stationCraft=new RoyalCraft();
        bellAge=5;bellCount=run.Rings-(run.PendingRoyal!=0?1:0);
        cellBlock=null;roster=null;
        if(!run.Unlocked(0))cellar.SetPrisonOpen(false);
        System.Array.Clear(prisoners);
        royalStations=new RoyalStation[RoyalStation.Names.Length];
        TickSideRooms(0);
    }
    void TickSideRooms(float dt)
    {
        if(royalStations==null || cellar==null || cellar!=stationCellar || run==null)return;
        // Access belongs to this player's contract, even for a shared fight.
        // Renewal may happen without rebuilding the hall or changing the day.
        bool jail=run.Unlocked(0);
        if(jail!=(cellBlock!=null))
        {
            cellar.SetPrisonOpen(jail);
            cellBlock?.Retire();
            cellBlock=jail?new PrisonCells(cellar,font):null;
            roster=null;
            System.Array.Clear(prisoners);
        }
        if(jail)RefreshPrisoners(dt);
        float last=vaultVisitTime;
        vaultVisitTime+=dt;
        if(!run.Unlocked(3)){bellAge=5;bellCount=run.Rings;}
        else if(bellCount!=run.Rings)
        {
            bellCount=run.Rings;bellAge=0;
            sound.Play("metal",.56f);
        }
        if(bellAge<3.9f)
        {
            float previous=bellAge;bellAge+=dt;
            if(previous<.45f && bellAge>=.45f)sound.Play("metal",.62f);
            if(previous<1.06f && bellAge>=1.06f)sound.Play("metal",.75f);
            cellar.SaluteFirstSeat(bellAge);
        }
        for(int i=0;i<royalStations.Length;i++)
        {
            bool open=run.Unlocked(i);
            bool lit=open && SideLit(i);
            var prop=royalStations[i];
            bool replace=prop==null || prop.Unlocked!=open;
            Fighter f=null;
            // Refresh the occupant after a release, and on the exact frame
            // the chained door is exchanged for a working station.
            if(open && (i==0 && (replace || lit || run.FreedKind<0) || i==2 && (replace || lit)))
            {
                f=SideSubject(i);
                replace=replace || !prop.HasFighter(f);
            }
            if(replace)
            {
                if(prop!=null && !prop.Unlocked && open)sound.Play(i==0?"gate":"keys",.79f);
                prop?.Retire();
                prop=royalStations[i]=new RoyalStation(stationCraft,cellar,font,i,f,hand,open);
            }
            if(!open)continue;
            prop.Tick(now,dt,lit,run.FreedKind,bellAge);
            if(i==4)prop.Pledge(dt,lit && station==Station.Cutter && armedDeal,pressedFor,run.Fingers);
            if(!lit)continue;
            float beat=.13f+i*.237f;
            if(last<beat && vaultVisitTime>=beat)
                sound.Play(i switch{0=>"keys",1=>"desk",2=>"footsteps",3=>"metal",_=>"keys"},i==3?.67f:.91f);
            if(i==1 && last<beat+.211f && vaultVisitTime>=beat+.211f)sound.Play("desk",1.1f);
        }
    }
}

internal sealed class RoyalStation
{
    internal static readonly V3[] Positions={new(14.65f,0,3.25f),new(-4,0,-5),new(-4.75f,0,3.1f),new(4.75f,0,-3.9f),new(1.6f,0,5.15f)};
    static readonly float[] Angles={-PI/2,0,PI/2,-PI/4,PI};
    internal static readonly string[] Names={"검투사 감옥","옆방의 도박꾼","시체 운반대","황제의 종","손가락 절단기"};
    static readonly int[] Sides={-1,1};
    readonly int id;
    readonly Fighter subject;
    readonly RoyalCraft craft;
    readonly Font font;
    readonly Node3D root,light,flame,focus;
    readonly Label3D plaque;
    Node3D motion,work,item;
    Gladiator actor;
    float active,arrival,released;
    const uint Rust=0x02845336, Ash=0x024d4744, Blood=0x55151b;

    public bool Unlocked {get;}
    public RoyalStation(RoyalCraft maker,Cellar hall,Font face,int which,Fighter f,SponsorHand goods,bool open)
    {
        craft=maker;font=face;id=which;subject=f;Unlocked=open;
        var location=!open && id==0?P(5.97f,0,3.25f):Positions[id];
        root=Group(hall,(open?"Bargain":"Locked")+which,location);
        root.Rotation=Y*Angles[id];
        if(!open){LockedStation();return;}
        light=Group(root,"OfferLight");
        var still=new Part();
        switch(id)
        {
            case 0:Prison(still);break;
            case 1:Neighbour(still);break;
            case 2:Cart(still,goods);break;
            case 3:Bell(still);break;
            case 4:Blade(still);break;
        }
        // A fixed hanging cloth remains legible with the flame out.
        float top=id switch{0=>2.34f,1=>2.19f,2=>1.84f,3=>2.71f,_=>2.13f};
        float z=id switch{0=>.748f,1=>.117f,2=>-.392f,3=>.389f,_=>.249f};
        var at=P(0,top,z);
        float w=id==4?.69f:.638f;
        Bar(still,at+P(-w-.08f,.166f,0),at+P(w+.08f,.166f,0),.033f,Brass);
        still.Box(at,P(2*w,.28f,.027f),Cloth);
        foreach(int s in Sides)
        {
            var b=at+X*s*(w-.073f);
            Bar(still,b-Y*.14f,b+Y*.16f,.017f,Brass);
            Stud(still,b+Y*.17f,.046f,Gold);
            Chain(still,b+Y*.19f,b+Y*.685f,.006f,.057f);
            Bar(still,b+Y*.667f,P(b.X,4.76f,b.Z),.016f,Iron);
        }
        plaque=Inscription(root,font,Names[id],at+Z*.021f,.146f);
        // Suspended lantern at each offer. Its housing stays visible at night.
        float x=id switch{0=>-.879f,1=>.792f,2=>-.917f,3=>.712f,_=>-.717f};
        var wick=P(x,top-.45f,id==2?-.281f:z+.063f);
        Chain(still,wick+Y*.214f,wick+Y*1.18f,.022f,.056f);
        Beam(still,x,top+.735f,wick.Z,.12f,.16f,.12f,Brass);
        Bar(still,wick+Y*1.18f,wick+Y*(4.7f-top),.029f,Iron);
        still.Tube(wick+Y*.191f,wick+Y*.299f,.151f,.035f,Brass);
        Bar(still,wick-Y*.115f,wick-Y*.076f,.132f,Iron,8);
        for(int i=0;i<5;i++)
        {
            var bar=wick+P(Cos(i*Tau/5),0,Sin(i*Tau/5))*.109f;
            Bar(still,bar-Y*.11f,bar+Y*.193f,.009f,Brass);
        }
        var fire=new Part();
        Fire(fire,V3.Zero,.25f);
        flame=craft.Put(light,"Wick",fire,wick-Y*.073f);
        craft.Glow(flame,Y*.115f,1.46f);
        craft.Glow(light,P(0,.031f,1.11f),3.08f,true);
        // A pair of arrows in the player's first view point to the lit bays.
        var v=(id==0?P(5.8f,0,3.25f):Positions[id])-P(0,0,-1.44f);
        var start=P(0,.036f,-1.44f)+v.Normalized()*1.11f;
        focus=Group(light,"Trail",root.ToLocal(start));
        focus.GlobalRotation=Y*Atan2(v.X,v.Z);
        var trail=new Part();
        for(int j=0;j<3;j++)
        {
            var c=Z*(j*.216f);
            foreach(int s in Sides)
                trail.Quad(c+X*s*.187f,c+Z*.128f,c+Z*.186f,c+X*s*.187f+Z*.071f,j==2?Ember:Hot);
        }
        craft.Put(focus,"Direction",trail);
        craft.Glow(focus,Z*.22f,1.16f,true);
        craft.Put(root,"StoneAndIron",still);
    }

    // Locked bays are separate, inert props. No fighter, hand, lantern,
    // directional arrow or wager is constructed behind a boarded-up stall.
    void LockedStation()
    {
        var m=new Part();
        float width=id switch{0=>2.30f,1=>1.95f,2=>2.36f,3=>1.65f,_=>1.73f};
        float front=id switch{0=>.09f,1=>.14f,2=>.465f,3=>.541f,_=>.348f};
        float latch=id switch{0=>1.48f,1=>1.405f,2=>1.016f,3=>1.412f,_=>1.301f};
        float top=id switch{0=>2.18f,1=>2.53f,2=>1.39f,3=>2.49f,_=>2.169f};
        float side=width*.5f-.076f;

        if(id==0)
        {
            // Back the arch with a solid plate. The riveted uprights follow
            // its curve and meet the teeth of the raised inner portcullis.
            Beam(m,0,1.516f,-.12f,2.33f,3.04f,.12f,Night);
            for(int j=-6;j<=6;j++)
            {
                float x=j*.176f;
                float height=2.185f+.8f*Sqrt(1-x*x/(1.15f*1.15f));
                Beam(m,x,height*.5f,-.016f,.17f,height,.079f,j%2==0?Iron:0x02464042);
                Bar(m,P(x,.02f,.017f),P(x,height-.04f,.017f),.036f,Steel);
            }
            foreach(float y in new[]{.165f,.674f,2.119f})
            {
                Beam(m,0,y,.054f,2.322f,.134f,.081f,Iron);
                for(int j=-5;j<=5;j++)Stud(m,P(.176f*j,y,.098f),.025f,j%3==0?Brass:Steel);
            }
        }
        else if(id==1)
        {
            // Two shutter leaves close the bookie's window and serving shelf.
            Beam(m,0,top/2,-.245f,width,top,.557f,Night);
            for(int j=0;j<12;j++)
                Beam(m,(j-5.5f)*.154f,top/2,.063f,.146f,top,.094f,j%3==0?Leather:0x4b3126);
            foreach(float y in new[]{.19f,.834f,1.922f,2.431f})
            {
                Beam(m,0,y,front-.023f,width,.101f,.086f,Iron);
                for(int j=-4;j<=4;j++)Stud(m,P(j*.213f,y,front+.016f),.023f,Steel);
            }
            Beam(m,0,top/2,front,.044f,top,.081f,Iron);
        }
        else if(id==2)
        {
            // A lidded mortuary wagon. Its wheels stay on the same tracks
            // as the cart that later rolls out carrying a fallen fighter.
            foreach(int s in Sides)
            {
                foreach(int d in Sides)
                {
                    var hub=P(.784f*s,.324f,d*.467f);
                    if(HeroModels.Enabled){ Wheel(m,hub,d); continue; }
                    Loop(m,hub,X*.293f,Y*.293f,.043f,Leather,14);
                    Loop(m,hub,X*.324f,Y*.324f,.019f,Steel,14);
                    for(int j=0;j<8;j++)Bar(m,hub,hub+Circle(Tau*j/8)*.285f,.022f,Wood);
                    Stud(m,hub,.078f,Iron);
                }
                Beam(m,.784f*s,.328f,0,.083f,.089f,1.01f,Iron);
            }
            Beam(m,0,.593f,0,width+.059f,.133f,.852f,Iron);
            for(int j=0;j<5;j++)
                Beam(m,0,.655f+.128f*j,0,width,.123f,.829f,j%2==0?Leather:0x52372b);
            for(int j=0;j<4;j++)Beam(m,0,1.236f+j*.058f,0,width+.058f-.027f*j,.06f,.828f-.166f*j,Wood);
            foreach(int s in Sides)
            {
                Beam(m,s*.803f,.95f,0,.102f,.731f,.882f,Iron);
                Beam(m,s*.803f,1.315f,0,.111f,.232f,.668f,Iron);
                Beam(m,s*.57f,1.427f,-.282f,.039f,.671f,.051f,Rust);
            }
        }
        else if(id==3)
        {
            // A weighted pall hides the bell's gold. Pleated panels flare at
            // the rim so the outline can still be recognised from the desk.
            Beam(m,0,.116f,0,width+.07f,.231f,1.073f,Stone);
            Beam(m,0,.264f,0,width,.091f,.985f,Iron);
            Beam(m,0,2.416f,0,width+.084f,.216f,.459f,Wood);
            Bar(m,P(0,2.121f,0),P(0,2.416f,0),.065f,Steel);
            V3 Fold(int i,float y,float radius)=>P(Sin(i*Tau/24),0,Cos(i*Tau/24))*(radius*(i%2==0?1:.886f))+Y*y;
            for(int j=0;j<24;j++)
            {
                uint dye=j%2==0?0x41212au:0x2a1722u;
                V3 Hem(int k)=>Fold(k,.722f+.074f*Cos(k*2.21f),.581f);
                var a=Fold(j,1.108f,.56f);var b=Fold(j+1,1.108f,.56f);
                m.Quad(Hem(j),Hem(j+1),b,a,dye);
                m.Quad(a,b,Fold(j+1,2.19f,.204f),Fold(j,2.19f,.204f),dye);
                Bar(m,Hem(j),Hem(j+1),.015f,Brass,4);
            }
            m.Tube(Y*2.19f,Y*2.241f,.21f,.073f,Cloth,12);
            foreach(int s in Sides)
            {
                Beam(m,s*side,1.303f,0,.165f,2.277f,.301f,Leather);
                Beam(m,s*side,1.351f,.243f,.098f,.986f,.528f,Iron);
                Bar(m,P(s*side,1.431f,0),P(s*side,1.782f,front),.042f,Brass);
                Bar(m,P(s*side,1.062f,.19f),P(s*.57f,.983f,front),.038f,Iron);
            }
        }
        else
        {
            // A padlocked blade guard and a bolted oak table, no hand or blade.
            Beam(m,0,.441f,0,width-.124f,.889f,.648f,Leather);
            Beam(m,0,.887f,0,width,.11f,.727f,Wood);
            for(int j=-3;j<=3;j++)Beam(m,j*.181f,1.504f,.118f,.175f,1.261f,.254f,j%2==0?Wood:Leather);
            for(int j=0;j<3;j++)Beam(m,0,.148f+j*.273f,.33f,width-.158f,.053f,.038f,Iron);
            Beam(m,0,1.777f,.267f,1.395f,.068f,.109f,Brass);
            Beam(m,0,2.091f,.145f,1.398f,.138f,.341f,Iron);
        }
        if(id==1 || id==4)
            foreach(int s in Sides)
            {
                float x=(id==1?side:.639f)*s;
                Beam(m,x,top*.501f,front-.051f,.118f,top,.196f,Iron);
                for(int j=0;j<6;j++)Stud(m,P(x,.159f+j*(top-.316f)/5,front+.048f),.027f,Rust);
            }
        if(id!=0)
        {
            var nameAt=id switch
            {
                2=>P(0,1.666f,-.248f),
                3=>P(0,2.403f,.269f),
                _=>P(0,top-.251f,front+.097f)
            };
            LockedPlate(m,Names[id],nameAt,.14f,false);
        }
        var centre=P(0,latch,front+.132f);
        foreach(int s in Sides)
        {
            float x=(id==4?.639f:side)*s;
            float dy=id==2?.229f:.36f;
            var upper=P(x,latch+dy,front+.073f);
            var lower=P(-x,latch-dy,front+.074f);
            foreach(var end in new[]{upper,lower})
            {
                Bar(m,end-Z*.147f,end,.041f,Iron);
                Stud(m,end,.051f,Brass);
            }
            Chain(m,upper,lower,.079f,.084f);
        }
        // The brass bow passes behind a thick lock case with a cut keyway.
        Loop(m,centre+Y*.125f,X*.127f,Y*.158f,.036f,Steel,14);
        m.Box(centre,P(.451f,.295f,.093f),Iron);
        m.Box(centre+Z*.045f,P(.396f,.265f,.055f),Gold);
        foreach(int s in Sides)
        {
            Stud(m,centre+P(.148f*s,.08f,.071f),.015f,Iron);
            Stud(m,centre+P(.148f*s,-.08f,.071f),.015f,Iron);
        }
        var key=centre+P(0,.038f,.076f);
        Bar(m,key,key+Z*.008f,.047f,Night,10);
        m.Tri(key-X*.013f,key+P(.04f,-.132f,0),key+P(-.04f,-.132f,0),Night);
        m.Tri(key-X*.013f,key+X*.013f,key+P(.04f,-.132f,0),Night);
        LockedPlate(m,$"재계약 {id+1}회 후 개방",centre-Y*(id==2?.343f:.428f),.117f,true);
        craft.Put(root,id==0?"SealedPortcullis":"SealedBay",m);
    }

    void LockedPlate(Part m,string words,V3 centre,float size,bool notice)
    {
        m.Box(centre,P(1.452f,.248f,.059f),notice?0x542027u:Leather);
        foreach(int s in Sides)
        {
            m.Box(centre+Y*(.122f*s),P(1.483f,.023f,.071f),notice?Brass:Iron);
            Stud(m,centre+X*(.674f*s)+Z*.029f,.022f,Brass);
            Bar(m,centre+X*(.57f*s),centre+X*(.57f*s)-Z*.216f,.022f,Iron);
        }
        var label=Inscription(root,font,words,centre+Z*.037f,size);
        label.Modulate=new Color(notice?"e3b78c":"b5997b");
    }

    void Prison(Part m)
    {
        Beam(m,0,.054f,0,2.27f,.108f,1.53f,Stone);
        Beam(m,0,2.206f,0,2.29f,.168f,1.56f,Iron);
        Beam(m,0,1.17f,-.735f,2.21f,2.16f,.107f,Night);
        var bars=new Part();
        foreach(int s in Sides)
        {
            for(int i=0;i<6;i++)
            {
                float z=.661f-i*.27f;
                Bar(m,P(s*1.072f,.06f,z),P(s*1.072f,2.2f,z),i==0?.074f:.038f,i%2==0?Steel:Iron);
            }
            foreach(float y in new[]{.24f,.88f,2.08f})Beam(m,s*1.072f,y,0,.114f,.132f,1.423f,Brass);
            for(int i=1;i<=4;i++)
            {
                float x=s*i*.241f;
                Bar(bars,P(x,.114f,0),P(x,2.119f,0),.029f,i%2==0?Steel:Iron);
                foreach(float y in new[]{.238f,.88f,2.06f})
                {
                    Bar(bars,P(x,y-.076f,0),P(x,y+.076f,0),.042f,Rust);
                    Stud(bars,P(x,y,.052f),.021f,Gold);
                }
            }
            Chain(m,P(s*.94f,2.19f,-.514f),P(s*.74f,1.24f,-.392f),.05f,.059f);
            Loop(m,P(s*.74f,1.16f,-.392f),X*.093f,Y*.126f,.026f,Rust);
        }
        foreach(float y in new[]{.238f,.88f,2.06f})Beam(bars,0,y,0,2.124f,.069f,.073f,Iron);
        Beam(bars,.795f,1.14f,.081f,.225f,.212f,.068f,Brass);
        Bar(bars,P(.795f,1.132f,.114f),P(.795f,1.132f,.125f),.044f,Night);
        Beam(bars,.795f,1.079f,.128f,.035f,.077f,.022f,Night);
        motion=craft.Put(root,"Portcullis",bars,Z*.63f);
        if(subject==null)return;
        actor=new Gladiator{Name="Prisoner"};
        root.AddChild(actor);
        actor.Build(subject);
        actor.Scale=V3.One*System.Math.Clamp(actor.Scale.X,.88f,1.025f);
        actor.DisarmInCellar(false);
        Beam(m,0,.777f,.722f,1.23f,.213f,.043f,Leather);
        Beam(m,0,.889f,.726f,1.25f,.019f,.054f,Gold);
        Inscription(root,font,subject.Name+"  ·  "+subject.Job,P(0,.772f,.748f),.096f);
    }

    void Neighbour(Part m)
    {
        // Face set back in the niche with only the eyes and two hands in the light.
        Beam(m,0,1.36f,-.526f,2.03f,2.72f,.126f,Night);
        for(int i=-5;i<=5;i++)
        {
            Beam(m,i*.18f,.526f,-.134f,.169f,1.051f,.18f,i%2==0?Wood:Leather);
            Beam(m,i*.18f,2.347f,-.134f,.17f,.78f,.18f,i%3==0?Wood:Leather);
        }
        foreach(int s in Sides)
        {
            Beam(m,s*.947f,1.373f,-.121f,.141f,2.742f,.499f,Iron);
            Beam(m,s*.739f,1.518f,-.115f,.287f,.892f,.176f,Wood);
        }
        foreach(float y in new[]{.278f,.88f,1.979f,2.554f})
        {
            Beam(m,0,y,-.029f,2.04f,.078f,.103f,Steel);
            for(int i=-4;i<=4;i++)Stud(m,P(i*.219f,y,.027f),.027f,Brass);
        }
        for(int i=-3;i<=3;i++)
        {
            float x=i*.181f;
            Bar(m,P(x,1.449f,-.054f),P(x,1.98f,-.054f),.022f,Steel);
            m.Tube(P(x,1.449f,-.054f),P(x,1.347f,-.054f),.043f,0,Rust);
        }
        Beam(m,0,1.106f,.047f,1.88f,.099f,1,Wood);
        Beam(m,0,1.092f,.563f,1.92f,.057f,.064f,Brass);
        if(HeroModels.Enabled) Bookie();
        else
        {
        m.Orb(P(-.084f,1.698f,-.309f),P(.23f,.264f,.191f),Cloth,10);
        m.Orb(P(-.086f,1.661f,-.188f),P(.166f,.157f,.084f),Night);
        foreach(int s in Sides)m.Orb(P(-.086f+s*.057f,1.69f,-.108f),P(.023f,.007f,.007f),Hot);
        m.Tube(P(-.083f,1.148f,-.397f),P(-.08f,1.555f,-.349f),.372f,.202f,Cloth);
        }
        // Tokens and a pair of dice.
        for(int j=0;j<13;j++)
        {
            V3 foot=P(.43f+.21f*Cos(j*1.5f),1.16f,.192f+.12f*Sin(j*1.5f));
            for(int k=0;k<=j%5;k++)Bar(m,foot+Y*k*.014f,foot+Y*(k+1)*.014f,.044f,Gold,10);
        }
        for(int j=0;j<2;j++)
        {
            V3 centre=P(-.474f-j*.126f,1.213f,.369f-j*.081f);
            m.Box(centre,V3.One*.109f,Bone);
            for(int i=-1;i<=1;i++)
            {
                m.Orb(centre+P(.027f*i,.027f*i,.0545f),P(.0105f,.0105f,.0026f),Night,12,5);
                m.Orb(centre+P(.027f*i,.0545f,.027f*i),P(.0105f,.0026f,.0105f),Blood,12,5);
            }
        }
        var offer=new Part();
        // Both forearms come out of the dark; the hands themselves are sculpted (HeroGrip.cs).
        foreach(int s in Sides)
        {
            V3 elbow=P(s*.25f,.15f,-.44f),cuff=P(s<0?-.092f:.226f,.088f,s<0?-.062f:-.142f),d=(cuff-elbow).Normalized();
            offer.Tube(elbow,cuff,.112f,.062f,Cloth); offer.Tube(cuff-d*.022f,cuff+d*.004f,.067f,.066f,Leather); offer.Tube(cuff-d*.004f,cuff+d*.006f,.052f,.052f,Night);
        }
        Beam(offer,0,.046f,.168f,.416f,.013f,.274f,Bone);
        for(int i=0;i<4;i++)Beam(offer,-.027f,.054f,.095f+i*.042f,.24f-(i%2)*.046f,.006f,.008f,Leather);
        Bar(offer,P(.135f,.05f,.168f),P(.135f,.067f,.168f),.045f,Wine,9);
        motion=craft.Put(root,"FoldedWager",offer);
        // One hand holds the contract down, the other stays by his winnings.
        var skin=HeroModels.Finish(); skin.SetShaderParameter("drawn",HeroModels.Drawn); var hands=HeroModels.Parts("hand-rest");
        foreach(int s in Sides)
        {
            var mesh=hands[s<0?"R":"L"]; var lie=HeroHands.Settle(mesh,s,.78f); var at=s<0?P(-.066f,.054f,.066f):P(.206f,-.006f,-.012f);
            motion.AddChild(new MeshInstance3D{Name=s<0?"RightHand":"LeftHand",Mesh=mesh,MaterialOverride=skin,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Transform=new Transform3D(new Basis(Y,s<0?.10f:-.16f),at)*lie});
        }
        var shutter=new Part();
        for(int i=0;i<5;i++)Beam(shutter,0,.081f+i*.161f,0,1.336f,.15f,.055f,Ash);
        foreach(int s in Sides)Beam(shutter,s*.52f,.398f,.029f,.056f,.82f,.037f,Rust);
        work=craft.Put(root,"Shutter",shutter);
    }

    // His face keeps to the shade of the hood; the eyes catch the lantern.
    Node3D bookie;
    void Bookie()
    {
        bookie=Group(root,"Bookie",P(-.084f,1.715f,-.335f));
        void Put(Mesh mesh,ShaderMaterial paint,float size,V3 at)=>bookie.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=paint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Scale=V3.One*size,Position=at});
        var cloth=HeroModels.Finish(); cloth.SetShaderParameter("drawn",HeroModels.Drawn);
        Put(HeroModels.Parts("bookie-0")["Body"],cloth,1,V3.Zero);
        static V3 Tone(uint c)=>new((c>>16&255)/255f,(c>>8&255)/255f,(c&255)/255f);
        var skin=HeroModels.Finish(); skin.SetShaderParameter("drawn",HeroModels.Drawn); skin.SetShaderParameter("tone_skin",Tone(0x4a3128)); skin.SetShaderParameter("tone_hair",Tone(0x2a1d18)); skin.SetShaderParameter("tone_eye",Tone(0xffa82e)); skin.SetShaderParameter("eye_glow",1f);
        Put(HeroModels.Parts("face-c-07")["Head"],skin,1.06f,P(0,-.018f,.010f));
        Put(HeroModels.Parts("hair-m-Hood-Waves")["Head"],skin,1.06f,P(0,-.018f,.010f));
    }

    void Cart(Part still,SponsorHand goods)
    {
        motion=Group(root,"Bier");
        var m=new Part();
        for(int i=-3;i<=3;i++)Beam(m,0,.663f,i*.143f,2.42f,.109f,.139f,i%2==0?Wood:Leather);
        foreach(int s in Sides)
        {
            Beam(m,0,.584f,.438f*s,2.61f,.139f,.093f,Iron);
            Bar(m,P(.778f*s,.327f,-.683f),P(.778f*s,.327f,.683f),.064f,Steel);
            Beam(m,s*1.179f,.785f,0,.089f,.276f,1.08f,Wood);
            for(int i=-1;i<=1;i+=2)
            {
                V3 hub=P(s*.778f,.327f,i*.556f);
                if(HeroModels.Enabled){ Wheel(m,hub,i); continue; }
                Loop(m,hub,X*.287f,Y*.287f,.052f,Leather,14);
                Loop(m,hub,X*.326f,Y*.326f,.026f,Steel,14);
                for(int j=0;j<8;j++)Bar(m,hub,hub+Circle(Tau*j/8)*.286f,.022f,Wood);
                Bar(m,hub-Z*.068f,hub+Z*.068f,.087f,Brass,10);
                Stud(m,hub+Z*.068f*i,.058f,Iron);
            }
            Beam(m,s*.416f,.678f,0,.113f,.105f,1.082f,Brass);
        }
        Beam(m,0,.738f,0,2.189f,.055f,.912f,Cloth);
        if(subject!=null)
        {
            Beam(m,0,.599f,.574f,.95f,.212f,.076f,Leather);
            Inscription(motion,font,subject.Name+(subject.Fallen?"  ·  유품":"  ·  전사"),P(0,.599f,.618f),.103f);
            if(subject.Fallen)
            {
                // No body is recoverable from the pit.
                Bar(m,P(-.633f,.804f,-.113f),P(-.229f,.804f,-.113f),.052f,Leather);
                Beam(m,-.229f,.801f,-.113f,.044f,.078f,.39f,Gold);
                Beam(m,.016f,.796f,-.113f,.445f,.053f,.132f,Silver);
                m.Tri(P(.197f,.823f,-.178f),P(.197f,.823f,-.058f),P(.294f,.823f,-.037f),Steel);
                Chain(m,P(-.88f,.821f,.25f),P(.876f,.81f,.239f),.009f,.046f);
            }
            else
            {
                actor=new Gladiator{Name="FallenFighter",Position=P(.05f,.768f,-.041f)};
                motion.AddChild(actor);
                actor.Build(subject);
                actor.Scale=V3.One*System.Math.Clamp(actor.Scale.X,.86f,1.01f);
                actor.DisarmInCellar(true);
                m.Orb(P(-.756f,.762f,0),P(.265f,.075f,.288f),Leather,10,6);
                for(int i=0;i<13;i++)
                {
                    float x=.68f*Cos(i*1.5f),z=.35f*Sin(i*.73f);
                    m.Orb(P(x,.767f,z),P(.065f+i*.009f,.006f,.089f),Blood);
                    float drip=.131f+.018f*i;
                    if(i%3==0)Beam(m,x,.767f-drip/2,.507f,.021f,drip,.016f,Blood);
                }
            }
        }
        else
        {
            for(int i=-4;i<=4;i++)m.Orb(P(i*.184f,.801f,0),P(.213f,.184f+.034f*Cos(i),.37f),Cloth);
        }
        craft.Put(motion,"OakWagon",m);
        // Show the same keepsake the player's hand will actually throw.
        item=Group(motion,"Keepsake",P(-.329f,.881f,.446f));
        if(subject!=null)
        {
            var model=goods.MakeProjectile(Run.RelicStart+subject.Kind);
            item.AddChild(model);
            model.Scale=V3.One*.443f;
            model.Rotation=P(.26f,-.23f,-.126f);
            craft.Glow(item,Z*.013f,.479f);
        }
        foreach(int s in Sides)
            for(int j=0;j<13;j++)
                Beam(still,.783f*s,.011f,.158f+j*.15f,.053f,.012f,.103f,Leather);
    }

    // A cart wheel: bent rim between two iron tyres, tapered spokes and a turned hub.
    static void Wheel(Part m,V3 hub,int side)
    {
        Loop(m,hub,X*.284f,Y*.284f,.036f,Wood,14);
        foreach(int z in Sides){ Loop(m,hub+Z*(z*.022f),X*.312f,Y*.312f,.017f,Steel,14); Loop(m,hub+Z*(z*.026f),X*.258f,Y*.258f,.008f,Brass,14); }
        for(int j=0;j<10;j++)
        {
            var ray=Circle(Tau*(j+.5f)/10); var end=hub+ray*.262f;
            m.Tube(hub+ray*.052f,hub+ray*.150f,.027f,.017f,Wood); m.Tube(hub+ray*.150f,end,.017f,.024f,Wood);
            Stud(m,hub+ray*.284f+Z*(side*.038f),.010f,Steel);
        }
        m.Tube(hub-Z*.070f,hub+Z*.070f,.076f,.076f,Leather,20);
        foreach(int z in Sides){ Loop(m,hub+Z*(z*.062f),X*.078f,Y*.078f,.012f,Brass,14); m.Tube(hub+Z*(z*.070f),hub+Z*(z*.098f),.052f,.034f,Iron,16); }
        Stud(m,hub+Z*(side*.100f),.026f,Gold);
    }

    void Bell(Part m)
    {
        Beam(m,0,.113f,0,1.765f,.226f,1.143f,Stone);
        Beam(m,0,.241f,0,1.64f,.04f,1.069f,Brass);
        foreach(int s in Sides)
        {
            Beam(m,s*.724f,1.34f,-.129f,.214f,2.219f,.334f,Leather);
            Beam(m,s*.724f,1.34f,.056f,.103f,2.211f,.055f,Wood);
            for(int j=0;j<4;j++)
            {
                Beam(m,s*.724f,.384f+j*.641f,-.116f,.252f,.117f,.377f,Iron);
                Stud(m,P(s*.724f,.384f+j*.641f,.087f),.051f,Brass);
            }
            Bar(m,P(s*.713f,1.835f,-.208f),P(s*.336f,2.421f,-.208f),.076f,Brass);
            Chain(m,P(s*.662f,2.416f,.072f),P(s*.36f,4.93f,-.118f),.067f,.092f);
        }
        Beam(m,0,2.411f,-.083f,1.756f,.223f,.448f,Wood);
        Beam(m,0,2.353f,.142f,1.768f,.075f,.06f,Gold);
        Bar(m,P(-.812f,2.185f,0),P(.812f,2.185f,0),.072f,Steel);
        var casting=new Part();
        Loop(casting,-Y*.07f,X*.136f,Y*.148f,.046f,Gold);
        float[] radii={.155f,.306f,.365f,.382f,.409f,.491f,.582f,.594f,.544f};
        float[] heights={-.18f,-.242f,-.358f,-.6f,-.838f,-.982f,-1.069f,-1.117f,-1.154f};
        if(HeroModels.Enabled)
        {
            // One casting: shoulder, waist and a flared sound bow, with the mouth cut dark.
            casting.Turned(V3.Zero,new[]{(-.150f,.020f),(-.166f,.120f),(-.205f,.235f),(-.262f,.318f),(-.358f,.362f),(-.600f,.384f),(-.838f,.418f),(-.965f,.486f),(-1.050f,.566f),(-1.100f,.600f),(-1.135f,.592f),(-1.156f,.556f),(-1.150f,.500f)},Brass,18,52);
            foreach(var(y,r,w) in new[]{(-.300f,.342f,.020f),(-.392f,.370f,.013f),(-.838f,.422f,.017f),(-.880f,.440f,.012f),(-1.108f,.602f,.024f)})Loop(casting,Y*y,X*r,Z*r,w,Gold,18);
        }
        else for(int i=1;i<radii.Length;i++)
            casting.Tube(Y*heights[i-1],Y*heights[i],radii[i-1],radii[i],i==7 || i==3?Gold:Brass,18);
        if(!HeroModels.Enabled)foreach(int i in new[]{1,2,4,5,6})
            Loop(casting,Y*heights[i],X*radii[i],Z*radii[i],.017f,Gold,18);
        Bar(casting,-Y*1.151f,-Y*1.165f,.483f,Night,18);
        for(int i=0;i<16;i++)
        {
            V3 at=P(Sin(Tau*i/16),0,Cos(Tau*i/16))*.408f;
            Stud(casting,at-Y*.799f,.024f,Gold);
        }
        Seal(casting,P(0,-.615f,.412f),.175f);
        motion=craft.Put(root,"EmperorsBell",casting,Y*2.16f);
        var clapper=new Part();
        Bar(clapper,V3.Zero,-Y*.209f,.036f,Iron);
        clapper.Orb(-Y*.223f,P(.106f,.132f,.106f),Steel);
        Chain(clapper,-Y*.314f,-Y*.632f,.011f,.048f);
        Loop(clapper,-Y*.692f,X*.097f,Y*.086f,.019f,Gold);
        work=craft.Put(motion,"Knell",clapper,-Y*1.144f);
        var board=new Part();
        Beam(board,0,0,0,1.28f,.165f,.034f,Iron);
        var note=craft.Put(root,"Decree",board,P(0,.33f,.606f));
        Inscription(note,font,"다음 경기의 법은 황제가 정한다",Z*.029f,.071f);
    }
    void Blade(Part m)
    {
        Beam(m,0,.401f,0,1.508f,.789f,.845f,Leather);
        Beam(m,0,.846f,0,1.768f,.137f,1.083f,Wood);
        for(int j=0;j<3;j++)
        {
            Beam(m,0,.217f+j*.223f,.437f,1.341f,.207f,.079f,Wood);
            Beam(m,0,.217f+j*.223f,.481f,.234f,.077f,.024f,Brass);
            Loop(m,P(0,.189f+j*.223f,.499f),X*.072f,Y*.047f,.012f,Gold);
        }
        foreach(int s in Sides)
        {
            Beam(m,s*.681f,.447f,.47f,.098f,.813f,.091f,Iron);
            Beam(m,s*.456f,1.472f,0,.129f,1.23f,.175f,Steel);
            Beam(m,s*.456f,1.472f,.089f,.044f,1.23f,.032f,Gold);
            for(int j=0;j<8;j++)Stud(m,P(s*.456f,1.019f+j*.128f,.111f),.019f,Night);
            m.Tube(P(.454f*s,1.942f,0),P(.452f*s,2.223f,0),.097f,0,Brass,6);
        }
        Beam(m,0,1.952f,0,1.146f,.149f,.283f,Iron);
        Seal(m,P(0,1.951f,.152f),.123f);
        Beam(m,0,.987f,.048f,.887f,.145f,.668f,Iron);
        // Grooves in the cutting board and the five polished finger stops.
        for(int j=-2;j<=2;j++)
        {
            float x=j*.119f;
            Bar(m,P(x,1.057f,.32f),P(x,1.057f,-.194f),.044f,Leather);
            Bar(m,P(x,1.057f,.024f),P(x,1.057f,-.063f),.046f,Blood);
            Bar(m,P(x,1.072f,-.212f),P(x,1.178f,-.212f),.041f,Brass);
            Loop(m,P(x,1.092f,.162f),X*.047f,Y*.052f,.012f,Steel,10);
        }
        for(int i=0;i<9;i++)
        {
            float x=.037f*Sin(i*2.91f)+i*.093f-.376f,z=.42f+.091f*Cos(i*.72f);
            m.Orb(P(x,.916f,z),P(.021f*(i%4+1),.008f,.056f),Blood);
            if(i%3==0)Beam(m,x,.857f,.544f,.016f,.128f,.012f,Blood);
        }
        Bar(m,P(.61f,.91f,.078f),P(.785f,1.399f,.185f),.028f,Brass);
        Bar(m,P(.779f,1.373f,.184f),P(.779f,1.373f,.498f),.047f,Leather);
        Stud(m,P(.779f,1.373f,.498f),.064f,Gold);
        var slab=new Part();
        V3 a=P(-.418f,.344f,0),b=P(.418f,.344f,0),c=P(.418f,.143f,0),d=P(-.418f,0,0);
        slab.Quad(a,b,c,d,Silver);
        slab.Quad(c+Z*.008f,d+Z*.008f,d+Y*.068f+Z*.008f,c+Y*.068f+Z*.008f,Pale);
        Beam(slab,0,.323f,0,.949f,.101f,.117f,Ash);
        foreach(int s in Sides)Stud(slab,P(s*.32f,.314f,.071f),.027f,Gold);
        for(int j=0;j<6;j++)
        {
            V3 tip=d.Lerp(c,.17f+j*.099f)+Z*.012f;
            slab.Tri(tip,tip+X*.029f,tip+Y*(.018f+.061f*Abs(Cos(7*j))),Blood);
        }
        motion=craft.Put(root,"Cleaver",slab);
    }

    public bool HasFighter(Fighter f)=>subject==f;
    public void Retire(){root.Visible=false;root.QueueFree();}

    // Same wrist, missing fingers and cuffs as the throwing hand. Cancelling
    // the offer simply withdraws it. Only a committed cut drops the blade.
    SponsorHand pledge;
    int beforeCut,shorn;
    float approach,cutClock;

    public void Pledge(float dt,bool ready,float hold,int fingers)
    {
        if(pledge==null)
        {
            if(!ready)return;
            pledge=new SponsorHand{Name="PledgedHand"};
            root.AddChild(pledge);
            pledge.LayOnDesk();
            beforeCut=fingers;
        }
        if(shorn==0 && fingers>beforeCut)
        {
            shorn=System.Math.Min(fingers-beforeCut,2);cutClock=0;
        }
        if(shorn>0)cutClock+=dt;
        float end=.37f*shorn+.33f;
        bool under=ready || shorn>0 && cutClock<end;
        approach=Mathf.MoveToward(approach,under?1:0,dt*3.2f);
        pledge.Visible=approach>0;
        if(!pledge.Visible)return;
        int step=shorn>1 && cutClock>=.37f?1:0;
        float t=cutClock-step*.37f;
        float hit=shorn==0?0:Mathf.SmoothStep(.017f,.103f,t)*(1-Mathf.SmoothStep(.22f,.36f,t));
        float reach=Mathf.SmoothStep(0,1,approach);
        int used=beforeCut+step;
        int which=used%5;
        float flip=used<5?1:-1;
        float size=2.34f;
        V3 fwd=P(-.26f*flip,0,-.966f), side=P(-.966f*flip,0,.26f);
        V3 Map(V3 v)=>fwd*SponsorHand.Fwd.Dot(v)-Y*SponsorHand.Palm.Dot(v)+side*SponsorHand.Thumbward.Dot(v);
        Basis pose=new Basis(Map(X),Map(Y),Map(Z)).Scaled(V3.One*size);
        var at=pose*pledge.CutPoint(which);
        var rest=P(-at.X,1.068f+size*SponsorHand.DeskPlane,-at.Z);
        float since=t-.102f;
        bool cut=shorn!=0 && since>=0;
        float twitch=cut?.065f*Exp(-since*7)*Sin(35*since):0;
        pledge.Transform=new Transform3D(pose,rest-fwd*(.694f*(1-reach)+twitch)+Y*.035f*(1-reach));
        pledge.SetMissing(which+(cut?1:0));
        pledge.Sever(which,cut?since:-1);
        motion.Position=Y*Mathf.Lerp(1.482f+Min(hold,1)*.052f,1.003f,hit);
    }

    public void Tick(float time,float dt,bool lit,int freedKind,float chime)
    {
        arrival+=dt;
        active=Mathf.MoveToward(active,lit?1:0,dt*2.24f);
        light.Visible=lit;
        plaque.Modulate=lit?new Color("ffe2a1"):new Color("997b66");
        float warm=Mathf.SmoothStep(0,1,active);
        float breath=Sin(2.46f*time+id);
        flame.Scale=P(1+.081f*Sin(29*time),1+.135f*Sin(14*time+id),1);
        focus.Scale=V3.One*(1+.061f*breath);
        if(id==3)focus.Visible=false;
        switch(id)
        {
            case 0:
                if(actor==null)break;
                bool freed=subject.Kind==freedKind;
                released=freed?(arrival==0?1:Min(1,released+dt*.8f)):0;
                float walk=Mathf.SmoothStep(.46f,1,released);
                motion.Position=P(0,2.14f*Mathf.SmoothStep(.02f,.48f,released),.63f);
                actor.Visible=walk<1;
                actor.Position=P(.76f*walk,.106f,-.085f-.104f*(1-warm)+.89f*walk);
                if(freed)actor.Pose(time,dt,1.44f*walk,1,0,0,0,0,0,false,false);
                else actor.GripBars(time,dt,.628f-actor.Position.Z);
                break;
            case 1:
                motion.Position=P(0,1.17f+warm*.008f*breath,-.31f+.491f*warm);
                work.Position=P(0,1.162f+.823f*warm,.06f);
                // He leans toward whoever stops at the window, and breathes.
                if(bookie!=null){ bookie.Position=P(-.084f,1.715f+.004f*breath,-.355f+.03f*warm); bookie.Rotation=P(.05f*warm+.008f*breath,.05f*Sin(.7f*time),.02f*Sin(.9f*time)); }
                break;
            case 2:
                motion.Position=Z*(-.272f*(1-warm)-.111f*(1-Mathf.SmoothStep(0,.596f,arrival)));
                item.Visible=lit && subject!=null;
                item.Scale=V3.One*(1+.117f*Pow(Max(0,Sin(5.876f*time)),7));
                break;
            case 3:
                float sway=warm*(.055f+.147f*Exp(-1.47f*arrival))*Sin(3.1f*time);
                if(chime<3.9f)sway+=.44f*Exp(-.92f*chime)*Sin(chime*7.4f);
                motion.Rotation=Z*sway;
                work.Rotation=Z*(-2.42f*sway);
                break;
            case 4:
                motion.Position=Y*(1.094f+.401f*warm+.012f*warm*breath);
                break;
        }
    }
}

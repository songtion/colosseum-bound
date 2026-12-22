using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NV=System.Numerics.Vector2;
using V=Godot.Vector2;
using W=Godot.Vector3;

public partial class Game
{
    SponsorHand hand;
    bool charging,openingPicked,quickGift;
    int queuedSupply=-1;
    void PrimeOpeningGift()
    {
        int prepared=queuedSupply;
        queuedSupply=-1;
        if(!run.CanThrow)return;
        if(prepared>=0 && run.Inventory[prepared]>0 && !(prepared==22 && match.Royal==3))
        {
            ReadyThrow(prepared);return;
        }
        if(!run.GiftOnLoan)return;
        // An explicit choice goes straight into the hand. With the default
        // gift the arena stays unobstructed until the player first aims.
        if(openingPicked)ReadyThrow(run.FirstGift);
        quickGift=true;
    }
    float charge,toss,releasePower;
    int tossedItem=-1;
    V sightLine;
    const float ChargeSeconds=.9f, Gravity=31;
    const float MinReach=3, FullReach=29, PickupReach=1.36f;
    readonly List<Shot> shots=new();

    // After first contact each good behaves its own way: blades stick, jars
    // shatter, bottles hop and roll, bombs bounce on. Hops, roll length in
    // metres and settling time.
    static readonly (int Hops,float Roll,float Settle)[] Landing =
    {
        (1,.7f,.55f),(0,0,0),(0,0,0),(0,0,0),(0,0,0),(0,0,0),(1,1.1f,.6f),(1,2f,1.1f),(3,2.4f,1.3f),(1,.5f,.4f),
        (0,.3f,.25f),(0,0,0),(0,0,0),(2,2f,1f),(1,.9f,.6f),(0,0,0),(0,.2f,.2f),
        // 17 flag sticks upright, 18 crown bounces and rolls, 19 poster flutters down flat,
        // 20 hook bites in, 21 die tumbles, 22 keys and 24 whistle clink and skid,
        // 23 lever lands heavy, 25 fan slides flat, 26 bouquet flops
        (0,0,0),(2,1.5f,.95f),(0,.25f,.45f),(0,0,0),(3,1.9f,1.2f),(2,.9f,.55f),(0,.08f,.12f),(2,.9f,.55f),(0,.7f,.55f),(0,.18f,.25f)
    };
    static (int Hops,float Roll,float Settle) LandingOf(int item)=>item>=0 && item<Landing.Length?Landing[item]:(0,.3f,.3f);
    // The ring drawn while aiming and where a good breaks. Goods that find the
    // nearest fighter wherever they land carry a huge reach; draw a small mark.
    static float RingOf(int item)=>Run.ItemMode[item]==0?PickupReach:
        Run.ItemRadius[item]>=10?.9f:Math.Max(.61f,Run.ItemRadius[item]);

    sealed class Shot
    {
        public int Item;
        // Where it first touches down. The roll that follows is derived from
        // the throw itself, so a restored save rolls the same way.
        public NV Pos;
        public W From;
        public float Time, Duration, Scale;
        public Node3D Model;
        public bool Fell;
        NV dir;
        float roll, settle=-1, edge;
        int hops;
        void Plan()
        {
            if(settle>=0)return;
            var shape=LandingOf(Item);
            var flat=Pos-new NV(From.X,From.Z);
            float speed=flat.Length()/Math.Max(.1f,Duration);
            dir=flat.LengthSquared()>.0001f?NV.Normalize(flat):new NV(0,-1);
            var rng=new Random(unchecked((int)(Pos.X*1000)*73856093 ^ (int)(Pos.Y*1000)*19349663 ^ Item*83492791));
            float spin=(rng.NextSingle()-.5f)*.7f;
            dir=new NV(dir.X*MathF.Cos(spin)-dir.Y*MathF.Sin(spin),dir.X*MathF.Sin(spin)+dir.Y*MathF.Cos(spin));
            roll=shape.Roll*(.6f+.8f*rng.NextSingle())*Math.Clamp(speed/9,.6f,1.2f);
            hops=shape.Hops;
            settle=shape.Roll<=0?0:shape.Settle*(.8f+.4f*rng.NextSingle());
            // The first moment the good leaves the stone, if it does.
            edge=float.PositiveInfinity;
            if(!Inside(Pos))edge=Duration;
            else for(int i=1;i<=48 && settle>0;i++)
            {
                float t=Duration+settle*i/48;
                if(!Inside(Slide(t))){edge=t;break;}
            }
        }
        public float GroundScale=1;
        bool Inside(NV p)=>(p/Battle.ArenaBounds).LengthSquared()<=GroundScale*GroundScale;
        NV Slide(float t)
        {
            float u=settle<=0?1:Math.Clamp((t-Duration)/settle,0,1);
            return Pos+dir*(roll*(1-(1-u)*(1-u)));
        }
        public float Rest{get{Plan();return Duration+settle;}}
        public bool Off{get{Plan();return Time>=edge;}}
        // Ground position now. Past the lip it keeps sliding outward.
        public NV Ground(float t)
        {
            Plan();
            if(t<=Duration)return Pos;
            if(t<=edge)return Slide(t);
            float push=settle>0?roll*2/settle:2.5f;
            return Slide(edge)+dir*(Math.Max(push,2.5f)*(t-edge));
        }
        public NV Here=>Ground(Time);
        public bool OnStone=>Inside(Here) && !Off;
        public bool RollsOff{get{Plan();return edge<=Rest;}}
        public NV RollEnd{get{Plan();return Slide(Math.Min(Rest,edge));}}
        public W Place(float t)
        {
            Plan();
            if(t<Duration)return At(t);
            var g=Ground(t);
            float lift=0;
            if(hops>0 && settle>0)
            {
                // Hops shrink by half each time across the first 60% of the roll.
                float u=(t-Duration)/(settle*.6f);
                if(u<1)
                {
                    int k=Math.Min(hops-1,(int)(u*hops));
                    float f=u*hops-k;
                    lift=.55f*MathF.Pow(.45f,k)*4*f*(1-f);
                }
            }
            if(t>edge)lift-=.5f*Gravity*(t-edge)*(t-edge);
            return Game.Pos(g,.31f+lift);
        }
        public int LastHop;
        // Which bounce the good is on: 0 in the air, 1.. each touch of the stone.
        public int HopIndex(float t)
        {
            Plan();
            if(t<Duration)return 0;
            if(hops<=0 || settle<=0)return 1;
            float u=(t-Duration)/(settle*.6f);
            return u>=1?hops+1:1+Math.Min(hops-1,(int)(u*hops));
        }
        public float Turn(float t)=>t<=Duration?0:(Ground(t)-Pos).Length()*2.2f;
        // A single trajectory is shared by the guide, the thrown item and the
        // timing of ground contact. Each shot keeps its own launch parameters.
        public W At(float t)
        {
            float u=t/Duration;
            return From.Lerp(Game.Pos(Pos,.31f),u)+W.Up*(Gravity*.5f*t*(Duration-t));
        }
    }

    void ClearThrows()
    {
        foreach(var s in shots)s.Model.QueueFree();
        shots.Clear();
        bursts.Clear();
        openingPicked=false;queuedSupply=-1;
        CancelAim();
    }
    static bool OnPitch(V p)=>p.X is >=0 and <=1600 && p.Y is >68 and <548;
    W GroundPoint(V point)
    {
        // Screen shake shifts the lens, not the camera node, so start from the ray itself.
        var eye=cam.ProjectRayOrigin(point);
        var ray=cam.ProjectRayNormal(point);
        return eye+ray*(eye.Y/Math.Max(.01f,-ray.Y));
    }
    V lastAimPoint;
    bool aimSet;
    void TrackAim(V point)
    {
        if(!OnPitch(point))return;
        var pointer=point+DrunkSway;
        // Releasing a stationary mouse must use the displayed guide, even if a
        // fighter crosses the ray while the player is holding the button.
        if(aimSet && lastAimPoint==pointer)return;
        aimSet=true;
        lastAimPoint=sightLine=pointer;
        // Every point of the floor can be targeted, including the far side
        // visible behind a nearer fighter. Only assist aiming above the rim.
        var ground=GroundPoint(pointer);
        if((new NV(ground.X,ground.Z)/Battle.ArenaBounds).LengthSquared()<=match.FloorScale*match.FloorScale)return;
        float best=1;
        foreach(var f in match.Fighters)
        {
            if(!f.Alive)continue;
            var foot=Screen(f.Pos);
            var head=Screen(f.Pos,(f.Kind is 2 or 6 or 7?2.14f:1.99f)*actors[f.Kind].Body.Scale.Y);
            var size=foot.Y-head.Y;
            if(size<1)continue;
            var offset=pointer-foot.Lerp(head,.5f);
            float score=(offset/new V(size*.26f,size*.53f)).LengthSquared();
            bool mine=run.Bets.Contains(f);
            var label=pointer-head;
            if(label.Y>= (mine?-41:-19) && label.Y<=0 && Math.Abs(label.X)<=(mine?50:40))
                score=Math.Min(score,Math.Abs(label.X)/100);
            if(score<best){best=score;sightLine=foot;}
        }
    }
    // Losing focus is not a throw. Drop the charge, leaving the item in hand.
    void StopCharge()
    {
        charging=false;
        charge=0;
    }
    void CancelAim()
    {
        quickGift=slotDrag=slotPutBack=false;
        aim=tossedItem=-1;
        StopCharge();toss=0;
        if(hand!=null)hand.Visible=false;
    }
    void ReadyThrow(int item)
    {
        CancelAim();
        aim=item;sightLine=new(800,330);aimSet=false;
        ResetGaze();
        hand.SetMissing(run.Fingers);
        hand.ShowItem(aim,0,0,0,cam.Fov);
        sound.Play("select");
    }

    // Pressing a slot takes the item in hand. Keep the button down and drag it
    // onto the arena to wind up at once; let go over the slot and it stays in
    // hand for a separate press. Clicking the held item again puts it back.
    bool slotDrag,slotPutBack;
    void GrabSlot(int slot)
    {
        bool held=aim>=0 && !quickGift && run.CanThrow && run.ItemSlot(slot)==aim;
        if(held)paused=false;
        else Supply(slot);
        slotDrag=aim>=0 && run.ItemSlot(slot)==aim;
        slotPutBack=held;
    }
    void DragOntoPitch(V at)
    {
        slotDrag=slotPutBack=false;
        mouse=at;
        StartCharge();
    }
    void EndSlotDrag()
    {
        bool back=slotDrag && slotPutBack;
        slotDrag=slotPutBack=false;
        if(back)CancelAim();
    }

    void StartCharge()
    {
        if(phase!=Phase.Fight || !run.CanThrow || (CoopLive && !fightGo) || !OnPitch(mouse))return;
        if(aim<0 && quickGift && !paused && run.Inventory[run.FirstGift]>0)ReadyThrow(run.FirstGift);
        if(aim<0)return;
        quickGift=false;
        if(run.Inventory[aim]<=0){CancelAim();return;}
        // A new press is also a safe retry if the last mouse-up was lost.
        paused=false;
        charging=true;charge=0;TrackAim(mouse);
    }

    void UpdateHand(float dt)
    {
        if(aim>=0)
        {
            if(run.Inventory[aim]<=0){CancelAim();return;}
            TrackAim(mouse);
            if(charging)charge=Math.Min(1,charge+dt/ChargeSeconds);
            hand.ShowItem(aim,charge,0,dt,cam.Fov);
        }
        else if(tossedItem>=0)
        {
            toss+=dt/.34f;
            if(toss>=1)CancelAim();
            else hand.ShowItem(tossedItem,releasePower,toss,dt,cam.Fov);
        }
    }

    Shot PlanThrow()=>PlanThrow(out _);
    Shot PlanThrow(out float needed)
    {
        // Continue the ray through the visible hand to the front row. The first
        // world-space frame projects back onto the exact centre of the held item.
        W eye=viewModel.GlobalPosition;
        W arm=hand.GripPoint-eye;
        float expand=(eye.Z-Battle.ArenaBounds.Y-1.02f)/Math.Max(.01f,-arm.Z);
        W start=eye+arm*expand;
        // The aiming ring is drawn on the stone (Y=0). The projectile's centre
        // sits .31 m above it; intersecting that higher plane cuts long shots short.
        W ground=GroundPoint(sightLine);
        var dir=new NV(ground.X-start.X,Math.Min(-.16f,ground.Z-start.Z));
        // The cursor marks the spot. Holding the button builds the reach needed
        // to get there: a weak throw falls short along the same line, a full
        // one reaches any point of the stone.
        float distance=dir.Length();
        needed=Math.Max(0,(distance-MinReach)/(FullReach-MinReach));
        float reach=Mathf.Lerp(MinReach,FullReach,charge);
        NV stop=new NV(start.X,start.Z)+dir*Math.Min(1,reach/distance);
        // Direct gifts travel on a lower arc so a running recipient can still
        // catch one. Bombs and traps keep their high lob and bounce.
        float up=Run.ItemMode[aim]==0?1.6f+charge:2.2f+charge*6;
        float duration=(up+MathF.Sqrt(up*up+2*Gravity*Math.Max(.1f,start.Y-.31f)))/Gravity;
        return new Shot{GroundScale=match.FloorScale,Item=aim,Pos=stop,From=start,Duration=duration,
            Scale=hand.GripTransform.Basis.Scale.X*expand};
    }
    // After a drink the aim drifts in slow, lazy loops.
    float Tipsy=>run.Drinks<=0?0:Math.Min(1,run.Drinks*.6f+.2f);
    V DrunkSway=>Tipsy<=0?V.Zero:new V(MathF.Sin(now*1.6f)+.45f*MathF.Sin(now*3.7f+1),.6f*MathF.Sin(now*2.2f+.5f)+.3f*MathF.Cos(now*4.1f))*26*Tipsy;
    // With a finger gone the hand cannot judge the far half of the arc.
    bool HalfSight=>run.Fingers>0 && !run.Numb;
    void DrawDrunk()
    {
        float k=Tipsy;
        if(k<=0)return;
        float breathe=.5f+.5f*MathF.Sin(now*1.3f);
        var tint=new Color(.32f,.08f,.18f);
        for(int i=0;i<14;i++)
        {
            float a=k*(.11f+.05f*breathe)*(1-i/14f)*(1-i/14f);
            float wob=6*MathF.Sin(now*1.1f+i*.4f)*k;
            float d=i*9+wob;
            var c=new Color(tint,a);
            pen.DrawRect(new Rect2(0,d,1600,9),c);
            pen.DrawRect(new Rect2(0,900-d-9,1600,9),c);
            pen.DrawRect(new Rect2(d,0,9,900),c);
            pen.DrawRect(new Rect2(1600-d-9,0,9,900),c);
        }
        pen.DrawRect(new Rect2(0,0,1600,900),new Color(.4f,.2f,.1f,.025f*k*breathe));
    }
    void ReleaseThrow()
    {
        if(!charging)return;
        if(aim<0 || phase!=Phase.Fight || !run.CanThrow || (CoopLive && !fightGo) || run.Inventory[aim]<=0){CancelAim();return;}
        // Only a press inside the arena can charge. Keep its last valid aim
        // through a release over the HUD, exactly where the guide remained.
        TrackAim(mouse);
        var shot=PlanThrow();
        run.BeginDelivery(shot.Item);
        LogThrow(shot.Item);
        SpawnShot(shot);
        run.Inventory[aim]--;
        releasePower=charge;
        tossedItem=aim;aim=-1;
        charge=toss=0;charging=false;
        idleTime=0;
        hand.ShowItem(tossedItem,releasePower,.001f,0,cam.Fov);
        sound.Play("throw",.86f+releasePower*.4f);
    }

    void SpawnShot(Shot s)
    {
        s.Model=hand.MakeProjectile(s.Item);
        arena.AddChild(s.Model);
        shots.Add(s);
        PlaceShot(s);
    }

    void PlaceShot(Shot s)
    {
        float t=s.Time;
        float fly=Math.Min(t/s.Duration,1);
        s.Model.Position=s.Place(t);
        float turn=s.Turn(t)*(s.Item==21?2.6f:1);
        s.Model.Rotation=new W(-fly*Mathf.Tau-turn,fly*3.2f+(s.Off?Math.Max(0,t-s.Duration)*3:0)+(s.Item==21?turn*.7f:0),Mathf.Sin(fly*Mathf.Pi)*.69f);
        // The poster and the fan come to rest lying flat; the flag stands in the sand.
        if(t>s.Duration && s.Item is 19 or 25)
        {
            float k=Math.Min(1,(t-s.Duration)/.3f);
            s.Model.Rotation=s.Model.Rotation.Lerp(new W(-Mathf.Pi/2,s.Model.Rotation.Y,0),k);
        }
        else if(t>s.Duration && s.Item==17)s.Model.Rotation=new W(-.18f,3.2f,.12f);
        int hop=s.HopIndex(t);
        if(hop!=s.LastHop)
        {
            if(hop>0 && s.Item is 18 or 21 or 22 or 24)sound.Play("metal",1.5f+.15f*hop);
            s.LastHop=hop;
        }
        s.Model.Scale=W.One*Mathf.Lerp(s.Scale,1,Mathf.SmoothStep(0,.34f,fly));
    }

    void UpdateShots(float dt)
    {
        for(int i=shots.Count-1;i>=0;i--)
        {
            var s=shots[i];
            s.GroundScale=match.FloorScale;
            s.Time+=dt;
            PlaceShot(s);
            if(s.Time<s.Duration)continue;
            if(s.OnStone)
            {
                int mode=Run.ItemMode[s.Item];
                // Gifts can be snatched while still rolling; the rest act once at rest.
                bool settled=s.Time>=s.Rest, arrival=settled && s.Time-dt<s.Rest;
                if(mode!=0 && !settled)continue;
                var at=s.Here;
                float reach=mode==0?PickupReach:Run.ItemRadius[s.Item];
                var near=match.Fighters.Where(g=>match.CanReceive(g,s.Item) && NV.DistanceSquared(g.Pos,at)<reach*reach)
                    .OrderBy(g=>NV.DistanceSquared(g.Pos,at)).ThenBy(g=>g.Kind).ToList();
                if(mode==2)
                {
                    // Bursts where it comes to rest, over everyone inside the ring.
                    if(arrival)
                    {
                        foreach(var g in near)match.Give(g,s.Item);
                        if(near.Count==0)LogMiss(s.Item,"범위 안에 선수가 없었어");
                        Burst(s);
                    }
                    if(s.Time<s.Rest+.25f)continue;
                }
                else if(near.Count>0 && !(mode==3 && !arrival))
                {
                    match.Give(near[0],s.Item);
                    if(mode!=0)Burst(s);
                }
                else if(mode==3)
                {
                    if(arrival){LogMiss(s.Item,"사거리 밖");Burst(s);}
                    if(s.Time<s.Rest+.25f)continue;
                }
                // A trap lies armed on the stone for twelve seconds.
                else if(s.Time<s.Rest+(mode==1?12:6))continue;
                else LogMiss(s.Item,mode==1?"밟은 선수가 없어 해제":"아무도 줍지 않아 소멸");
            }
            else
            {
                // Thrown wide or rolled over the lip: it drops into the pit.
                if(!s.Fell){s.Fell=true;LogMiss(s.Item,s.Time<s.Duration+.05f?"장외":"굴러서 장외");}
                if(s.Off && s.Place(s.Time).Y>-6)continue;
            }
            s.Model.QueueFree();shots.RemoveAt(i);
        }
    }
    // Expanding rings where traps spring and bursts break.
    readonly List<(NV Pos,float Radius,float Age,Color Hue)> bursts=new();
    static readonly Color Petal=new("f08cb4");
    void Burst(Shot s)
    {
        float r=Math.Max(.8f,RingOf(s.Item));
        AddItemBlast(s.Here,s.Item,r);
        bursts.Add((s.Here,r,0,s.Item switch{11=>new Color("9cf04a"),12=>new Color("f0a040"),13=>White,14=>new Color("d060ff"),15=>new Color("e8c890"),16=>new Color("f0d080"),26=>Petal,_=>Red}));
        sound.Play(s.Item==13?"crowd":"metal",s.Item==13?1.4f:.8f);
    }
    void DrawBursts(float dt)
    {
        for(int i=bursts.Count-1;i>=0;i--)
        {
            var b=bursts[i];
            b.Age+=dt;
            if(b.Age>=.7f){bursts.RemoveAt(i);continue;}
            bursts[i]=b;
            float u=b.Age/.7f, r=b.Radius*(.35f+.65f*MathF.Sqrt(u));
            var hue=new Color(b.Hue,(1-u)*.9f);
            if(b.Hue==Petal)
            {
                // Petals thrown up and drifting down around the bouquet.
                for(int k=0;k<14;k++)
                {
                    float a=k*2.39996f, d=(.3f+.5f*((k*37)%10)/10f)*(.4f+1.4f*u);
                    var p=Screen(b.Pos+new NV(MathF.Cos(a),MathF.Sin(a))*d,.31f+1.2f*u*(1-u)*4*(.5f+((k*13)%7)/14f));
                    pen.DrawCircle(p,4*(1-u*.5f),new Color(k%3==0?White:Petal,(1-u)));
                }
                continue;
            }
            for(int k=0;k<32;k++)
            {
                NV Rim(int n)=>b.Pos+new NV(MathF.Cos(n*Mathf.Tau/32),MathF.Sin(n*Mathf.Tau/32))*r;
                pen.DrawLine(Screen(Rim(k)),Screen(Rim(k+1)),hue,5*(1-u)+1);
            }
        }
    }
    void DrawTrajectory()
    {
        DrawBursts((float)GetProcessDeltaTime());
        foreach(var s in shots)
            if(s.Time>=s.Duration && s.OnStone)
            {
                if(Run.ItemMode[s.Item]==1)
                    for(int k=0;k<24;k++)
                    {
                        NV Rim(int n)=>s.Here+new NV(MathF.Cos(n*Mathf.Tau/24),MathF.Sin(n*Mathf.Tau/24))*Run.ItemRadius[s.Item];
                        pen.DrawLine(Screen(Rim(k)),Screen(Rim(k+1)),new Color(Red,.55f+.3f*MathF.Sin(now*8)),2);
                    }
                else pen.DrawArc(Screen(s.Here),23,0,Mathf.Tau,36,Yellow,2);
            }
        if(aim<0 || !hand.Visible)return;
        var b=PlanThrow();
        Color hue=!b.OnStone?Red:Run.Hostile(b.Item)?new Color("ff7a3a"):Yellow;
        if(HalfSight)hue=Run.Hostile(b.Item)?new Color("ff7a3a"):Yellow;
        int shown=HalfSight?16:32;
        for(int i=2;i<shown;i++)
        {
            V point=cam.UnprojectPosition(b.At(b.Duration*i/32));
            if(point.Y>74 && point.Y<544)
            {
                float r=i%4==0?4:2.4f;
                pen.DrawCircle(point,r+1,Ink); pen.DrawCircle(point,r,i%4==0?White:hue);
            }
        }
        if(HalfSight)return;
        V end=Screen(b.Pos);
        if(end.DistanceSquaredTo(sightLine)>12*12)
        {
            // The small dot marks the requested spot. The large ring is
            // where the item would actually land at the current power.
            pen.DrawArc(sightLine,8,0,Mathf.Tau,24,Ink,4);
            pen.DrawArc(sightLine,8,0,Mathf.Tau,24,White,2);
            pen.DrawCircle(sightLine,2,White);
        }
        if(end.X>30 && end.X<1570 && end.Y is >89 and <532)
        {
            // Loose gifts can be caught en route. Bursts and traps take
            // effect only where the object finishes rolling.
            var stop=b.RollEnd;
            bool area=Run.ItemMode[b.Item]!=0;
            var center=area?stop:b.Pos;
            if(b.OnStone && stop!=b.Pos)
            {
                var rest=Screen(stop);
                Color rollHue=b.RollsOff?Red:hue;
                pen.DrawLine(end,rest,Ink,5);
                pen.DrawLine(end,rest,rollHue,2);
                pen.DrawCircle(rest,4,rollHue);
                pen.DrawCircle(end,4,White);
                if(b.RollsOff)Text("장외로 굴러감",end.X,end.Y-36,16,Red);
            }
            for(int i=0;i<24;i++)
            {
                NV Rim(int n)=>center+new NV(MathF.Cos(n*Mathf.Tau/24),MathF.Sin(n*Mathf.Tau/24))*RingOf(b.Item);
                pen.DrawLine(Screen(Rim(i)),Screen(Rim(i+1)),area && b.RollsOff?Red:hue,3);
            }
            if(!b.OnStone)Text("장외",end.X,end.Y-36,17,Red);
        }
    }
    void DrawPower()
    {
        var b=PlanThrow(out float needed);
        bool off=(!b.OnStone || b.RollsOff) && !HalfSight;
        var hue=off?Red:Yellow;
        Text(charging?"놓아서 투척":"좌클릭 유지",517,585,15,White,0,93);
        pen.DrawRect(new(571,573,188,24),Ink);
        pen.DrawRect(new(574,576,182*charge,18),hue);
        for(int i=1;i<10;i++)pen.DrawLine(new(574+i*18.2f,576),new(574+i*18.2f,594),Ink,2);
        Text($"{(int)(charge*100)}%",794,585,18,hue);
        if(!HalfSight && needed is >0 and <=1)
        {
            float x=574+182*needed;
            pen.DrawLine(new(x,571),new(x,599),Ink,5);
            pen.DrawLine(new(x,571),new(x,599),White,2);
        }
        string hint=HalfSight?"손가락이 없어 끝이 안 보인다":!charging?"바닥 조준 · 우클릭 취소":
            off?b.OnStone?"굴러서 장외 위험":"장외":charge>=needed?"조준점 도달":"더 멀리 던지려면 유지";
        Text(hint,913,585,15,!charging || HalfSight?Soft:off?Red:charge>=needed?Cyan:White,0,169);
    }
}

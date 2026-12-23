using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// How the three animals move. Feet are planted on the sand and the legs are solved
// from them, so nothing skates; necks, tails, knees and elbows bend in the paint
// shader (fold_* uniforms), because each limb is one sculpted piece.
public partial class Game
{
    sealed partial class BeastRig
    {
        public readonly Dictionary<string,ShaderMaterial> Paints=new();
        public Node3D Club;
        public Vector3[] Hips;
        public float Phase,Stride,Hurt,HurtSpeed,LastFlash,Spin,LastYaw,SinceDash=9;
        public bool Dashing;
        public int Side=1;
        public void Fold(string part,int n,Vector3 dir,float soft,Vector3 at)
        {
            var p=Paints[part]; dir=dir.Normalized(); p.SetShaderParameter("fold_dir"+n,new Vector4(dir.X,dir.Y,dir.Z,soft)); p.SetShaderParameter("fold_at"+n,at);
        }
        public void Bend(string part,int n,float pitch,float yaw=0)=>Paints[part].SetShaderParameter("fold_turn"+n,new Vector2(pitch,yaw));
    }
    // Knee and foot of each leg about its hip.
    static (Vector3 Knee,Vector3 Foot) LegBones(BeastKind k,int i)
    {
        bool front=i is 0 or 2; int s=i*2-1;
        return k switch{BeastKind.Boar=>(new(0,-.17f,front?.02f:-.03f),new(0,-.47f,.03f)),BeastKind.Tiger=>(new(0,-.24f,front?-.02f:.05f),new(0,-.64f,.05f)),_=>(new(s*.03f,-.56f,.05f),new(s*.04f,-1.3f,.05f))};
    }
    void JointBeast(BeastKind kind,BeastRig rig)
    {
        rig.Hips=rig.Legs.Select(l=>l.Position).ToArray();
        for(int i=0;i<rig.Legs.Length;i++)
        {
            var (knee,foot)=LegBones(kind,i); float soft=kind==BeastKind.Giant?.16f:.07f; string leg="Leg"+i;
            rig.Fold(leg,0,Vector3.Down,soft,knee+Vector3.Up*soft*.5f); rig.Fold(leg,1,Vector3.Down,soft*.7f,kind switch{BeastKind.Boar=>new(0,-.36f,.01f),BeastKind.Tiger=>new(0,-.53f,i is 0 or 2?.02f:-.07f),_=>new(knee.X,-1.08f,0)});
        }
        if(kind==BeastKind.Giant)
        {
            rig.Fold("Body",0,Vector3.Up,.16f,new(0,2.70f,.04f)); foreach(int i in new[]{0,1}) rig.Fold("Arm"+i,0,Vector3.Down,.16f,new(0,-.50f,-.03f));
        }
        else
        {
            bool boar=kind==BeastKind.Boar; rig.Fold("Body",0,Vector3.Back,boar?.34f:.30f,boar?new(0,.84f,.50f):new(0,1.02f,.52f)); rig.Fold("Body",1,Vector3.Forward,boar?.10f:.55f,boar?new(0,.99f,-.80f):new(0,1.04f,-.80f));
        }
    }

    static float Rise(float a,float b,float x){ float t=Math.Clamp((x-a)/(b-a),0,1); return t*t*(3-2*t); }
    static float Wave(float x)=>MathF.Sin(x*Mathf.Tau);

    /// <summary>One frame of a sculpted animal. `up` is its height while it leaps in, `age` the seconds since it did.</summary>
    void MoveBeast(BeastRig rig,Beast m,float dt,float moved,float up,float age,float clock)
    {
        var kind=m.Kind; bool boar=kind==BeastKind.Boar,tiger=kind==BeastKind.Tiger,giant=kind==BeastKind.Giant; float size=giant?1.25f:1,speed=dt>0?moved/dt:0;
        // ---- what it is doing
        float ease=1-MathF.Exp(-9*dt); rig.Stride+=(Math.Min(1,speed/(giant?.7f:1.2f))-rig.Stride)*ease;
        bool dash=m.Dash>0 && m.Alive; if(rig.Dashing && !dash) rig.SinceDash=0; rig.Dashing=dash; rig.SinceDash+=dt;
        float cycle=dash?2.7f:boar?1.05f:tiger?1.75f:2.1f; rig.Phase+=moved/cycle; float go=rig.Stride*(m.Alive?1:0),ph=rig.Phase;
        if(rig.Flash>rig.LastFlash+.02f){ rig.HurtSpeed+=giant?8:9; rig.Side=-rig.Side; } rig.LastFlash=rig.Flash;
        for(int i=0;i<4;i++){ rig.HurtSpeed+=(-rig.Hurt*190-rig.HurtSpeed*13)*dt/4; rig.Hurt+=rig.HurtSpeed*dt/4; }
        float turn=dt>0?Math.Clamp(Mathf.AngleDifference(rig.LastYaw,rig.Yaw)/dt,-4,4):0; rig.LastYaw=rig.Yaw; rig.Spin+=(turn-rig.Spin)*ease;
        float full=boar?.5f:tiger?.24f:.75f,w=m.Windup>0?1-m.Windup/full:0,e=m.SinceBlow; bool wind=m.Windup>0;
        float breath=MathF.Sin(clock*(2.4f+3*go+(wind?3:0))),down=m.Alive?0:rig.Death;

        // ---- body, neck and tail
        Vector3 off=new(0,.008f*breath,0); float pitch=0,roll=0,twist=0,nod=.035f*MathF.Sin(clock*1.35f)*(1-go),look=.10f*MathF.Sin(clock*.71f)*(1-go),tail=.05f*breath,swish=0;
        var feet=new Vector3[4]; float lift=boar?.11f:tiger?.17f:.20f,reach=boar?.30f:tiger?.52f:.50f,duty=giant?.62f:.55f; float[] beat=giant?new[]{0,.5f}:boar?new[]{.25f,0,.75f,.5f}:new[]{0,.06f,.5f,.56f};
        if(dash){ beat=new[]{.52f,.0f,.62f,.10f}; reach=.62f; lift=.20f; duty=.38f; }
        for(int i=0;i<rig.Legs.Length;i++)
        {
            float p=Mathf.PosMod(ph+beat[i],1); bool planted=p<duty; float q=planted?p/duty:(p-duty)/(1-duty);
            feet[i]=new Vector3(0,planted?0:lift*MathF.Sin(MathF.PI*q)*(1-.25f*q),(planted?.5f-q:-.5f+Rise(0,1,q))*reach)*go;
        }
        roll-=.05f*rig.Spin*go; look+=.12f*rig.Spin;
        if(boar)
        {
            off.Y+=.030f*Wave(2*ph)*go; roll+=.045f*Wave(ph+.1f)*go; nod+=.09f*Wave(2*ph+.2f)*go; swish=.35f*MathF.Sin(clock*5.5f);
            nod+=.30f*MathF.Pow(Math.Max(0,MathF.Sin(clock*.83f)),6)*(1-go);   // nose to the sand
            if(wind)
            {
                // Head down, weight back, and two hard scrapes with one hoof.
                float set=Rise(0,.4f,w); off+=new Vector3(.012f*MathF.Sin(clock*55)*w,-.07f*set,-.17f*set); pitch+=.07f*set; nod+=.42f*set; tail-=.8f*set;
                float s=w*2.2f; feet[0]=new(0,.13f*Math.Max(0,MathF.Cos(s*Mathf.Tau))*set,.24f*MathF.Sin(s*Mathf.Tau)*set);
            }
            if(dash){ off+=new Vector3(0,.10f*Math.Max(0,Wave(ph+.30f)),.10f); pitch+=.06f+.15f*Wave(ph+.12f); nod+=.40f-.10f*Wave(ph+.12f); tail-=1f; }
            else if(m.Alive && rig.SinceDash<.8f)
            {
                // Digs in to stop, then rips the tusks upward.
                float skid=1-Rise(.05f,.35f,rig.SinceDash),toss=Rise(.04f,.16f,rig.SinceDash)*(1-Rise(.28f,.75f,rig.SinceDash));
                off+=new Vector3(0,-.07f*skid,-.12f*skid); pitch+=.12f*skid-.16f*toss; nod+=.40f*skid-.85f*toss; look+=.35f*toss; feet[0].Z+=.22f*skid; feet[2].Z+=.17f*skid;
            }
        }
        else if(tiger)
        {
            off.Y+=-.05f*(1-go)+.045f*Wave(2*ph+.1f)*go; pitch+=.055f*Wave(2*ph+.3f)*go; roll+=.03f*Wave(ph)*go; nod+=-.10f*Wave(2*ph+.35f)*go+.10f*(1-go); swish=(.32f-.12f*go)*MathF.Sin(clock*2.3f)+.10f*MathF.Sin(clock*5.1f); tail+=.18f*go;
            float spring=wind?Rise(.5f,1,w):1-Rise(0,.10f,e),coil=wind?Rise(0,.45f,w)*(1-spring):0,slam=wind?0:Rise(.02f,.10f,e)*(1-Rise(.16f,.46f,e));
            if(!m.Alive){ spring=coil=slam=0; }
            // Sinks onto the haunches, goes up on the hind legs, then comes down behind the paw.
            off+=new Vector3(0,-.20f*coil+.16f*spring-.10f*slam,-.20f*coil+.34f*spring+.34f*slam); pitch+=.05f*coil-.62f*spring+.17f*slam; twist+=rig.Side*(-.22f*spring+.30f*slam); nod+=.22f*coil+.42f*spring+.18f*slam; tail+=.5f*coil-.4f*spring; swish*=1-coil;
            int paw=rig.Side>0?2:0,other=2-paw;
            feet[paw]+=new Vector3(rig.Side*.10f,.92f,.42f)*spring+new Vector3(-rig.Side*.34f,.12f,.40f)*slam; feet[other]+=new Vector3(0,.60f,.20f)*spring;
            feet[1].Z-=.10f*spring; feet[3].Z-=.10f*spring;
        }
        else
        {
            float raise=wind?Rise(0,.55f,w):0,blow=wind?Rise(.80f,1,w):1-Rise(.22f,.95f,e); if(!m.Alive) raise=blow=0; raise*=1-blow;
            // Each step drops his weight onto the leg; the shoulders roll against the hips.
            off+=new Vector3(.10f*Wave(ph+.02f)*go+.03f*MathF.Sin(clock*.9f)*(1-go),(-.05f+.055f*MathF.Cos(2*Mathf.Tau*(ph+.18f)))*go,0); roll+=-.075f*Wave(ph+.02f)*go; twist+=.13f*Wave(ph+.25f)*go; pitch+=.07f*go; nod-=.05f*go;
            float shake=wind?0:Math.Max(0,1-e/.3f); off+=new Vector3(0,.10f*raise-.24f*blow+.025f*shake*MathF.Sin(clock*70),-.16f*raise+.26f*blow); pitch+=-.24f*raise+.40f*blow; twist+=.38f*raise-.30f*blow; nod+=-.12f*raise-.20f*blow; feet[0]+=new Vector3(0,.12f*Wave(Math.Clamp(w*.62f,0,.5f)),.34f*Rise(.3f,.7f,w))*(wind?1:0)+(wind?Vector3.Zero:new Vector3(0,0,.34f*blow));
            float swing=.42f*Wave(ph+.25f)*go,idle=1-Math.Max(raise,blow);
            float arm=-(.32f+.05f*breath)*idle-2.75f*raise-1.02f*blow-.4f*swing*idle,elbow=-.55f*idle-1.0f*raise-.12f*blow,wrist=.20f*idle-.35f*raise+1.02f*blow;
            rig.Arms[1].Rotation=new(arm,0,.10f*idle+.12f*raise-.10f*blow);
            HoldClub(rig,elbow,wrist);
            rig.Arms[0].Rotation=new((-.12f+swing)*idle-1.0f*raise+.55f*blow,0,-.10f-.35f*raise-.25f*blow); rig.Bend("Arm0",0,-.35f*idle-.7f*raise-.5f*blow-.3f*Math.Max(0,-swing));
        }
        // ---- hurt, leaping in, dying
        off+=new Vector3(rig.Side*.5f,-.15f,-.5f)*rig.Hurt*(giant?.6f:1); roll+=rig.Side*.75f*rig.Hurt; pitch-=.45f*rig.Hurt; nod-=1.6f*rig.Hurt; look+=rig.Side*.9f*rig.Hurt;
        float air=age<.6f?MathF.Sin(MathF.PI*Math.Clamp(age/.6f,0,1)):0,land=age>=.6f?Rise(.6f,.70f,age)*(1-Rise(.74f,1.1f,age)):0;
        off.Y-=(giant?.30f:.16f)*land; pitch+=giant?.18f*land:-.22f*air*MathF.Cos(MathF.PI*Math.Clamp(age/.6f,0,1))+.06f*land; nod+=.3f*land;
        for(int i=0;i<rig.Legs.Length;i++) feet[i]+=new Vector3(0,.22f*air,(i is 0 or 2 && !giant?.16f:-.14f)*air)*size;
        float buckle=Rise(0,.20f,down)*(1-Rise(.25f,.55f,down)),fall=down<=0?0:MathF.Min(1,MathF.Pow(Math.Clamp((down-.12f)/.46f,0,1),2)),thud=down>.58f?.05f*MathF.Exp(-9*(down-.58f))*MathF.Sin((down-.58f)*26):0; fall-=thud;
        if(down>0)
        {
            if(giant){ off+=new Vector3(0,-.42f*buckle+.45f*fall,-.1f*buckle+1.5f*fall); pitch+=.16f*buckle-1.50f*fall; nod+=.3f*buckle+.35f*fall; rig.Arms[0].Rotation=rig.Arms[0].Rotation.Lerp(new(-.35f,0,-1.05f),fall); rig.Arms[1].Rotation=rig.Arms[1].Rotation.Lerp(new(-.05f,0,.95f),fall); rig.Bend("Arm0",0,-.35f*(1-fall)); HoldClub(rig,-.55f*(1-fall),Mathf.Lerp(.2f,1.45f,fall)); }
            else { off+=new Vector3((boar?.55f:.62f)*fall,-.22f*buckle+(boar?.33f:.19f)*fall,.12f*buckle); pitch+=.24f*buckle; roll+=1.46f*fall; nod+=.4f*buckle-.12f*fall; look+=.25f*fall; swish*=1-fall; tail-=.5f*fall; }
        }
        rig.Body.Position=off; var turned=Basis.FromEuler(new(pitch,twist,roll)); float swell=1+.012f*breath*(m.Alive?1:0);
        rig.Body.Basis=turned*Basis.FromScale(new Vector3(swell,1+(swell-1)*.6f,1)*size);
        rig.Bend("Body",0,nod,look); if(!giant) rig.Bend("Body",1,-tail,swish);
        var inside=rig.Body.Transform.AffineInverse();
        for(int i=0;i<rig.Legs.Length;i++) Step(rig,kind,i,inside*((rig.Hips[i]+LegBones(kind,i).Foot)*size+feet[i])-rig.Hips[i],pitch,fall);
    }
    /// <summary>Bends the elbow of the club arm and keeps the club in the fist, tipped by the wrist.</summary>
    static void HoldClub(BeastRig rig,float elbow,float wrist)
    {
        rig.Bend("Arm1",0,elbow); var bend=new Basis(Vector3.Right,elbow); var joint=new Vector3(0,-.50f,-.03f);
        rig.Club.Transform=new Transform3D(bend*new Basis(Vector3.Right,wrist),joint+bend*(new Vector3(0,-1.2f,.06f)-joint));
    }
    /// <summary>Solves one leg to a foot place given from its hip; a dead leg hangs stiff instead.</summary>
    void Step(BeastRig rig,BeastKind kind,int i,Vector3 to,float body,float limp)
    {
        var (knee,foot)=LegBones(kind,i); var a=new Vector2(knee.Y,knee.Z); var b=new Vector2(foot.Y-knee.Y,foot.Z-knee.Z); float la=a.Length(),lb=b.Length(),rest=new Vector2(foot.Y,foot.Z).Length();
        float Inner(float d)=>MathF.Acos(Math.Clamp((la*la+lb*lb-d*d)/(2*la*lb),-1,1));
        float d=Math.Clamp(new Vector2(to.Y,to.Z).Length(),MathF.Abs(la-lb)+.03f,la+lb-.001f),fold=Math.Max(-.1f,Inner(rest)-Inner(d));
        var end=a+b.Rotated(fold); float hip=Mathf.AngleDifference(end.Angle(),new Vector2(to.Y,to.Z).Angle()),out_=MathF.Atan2(to.X-foot.X,-Math.Min(to.Y,-.05f));
        bool front=i is 0 or 2; hip=Mathf.Lerp(hip,kind==BeastKind.Giant?(i==0?-.12f:-.42f):front?-.38f:.30f,limp); fold=Mathf.Lerp(fold,kind==BeastKind.Giant?i==0?.25f:.75f:.42f,limp); out_=Mathf.Lerp(out_,i<2?-.06f:.10f,limp);
        rig.Legs[i].Rotation=new(hip,0,Math.Clamp(out_,-.7f,.7f)); rig.Bend("Leg"+i,0,fold); rig.Bend("Leg"+i,1,-(hip+fold+body)*Mathf.Lerp(.85f,.2f,limp));
    }
}

using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

public partial class Game
{
    // The four barred fronts share the same world as the lender's table.
    // A player stays at their own coordinates throughout every conversation.
    static readonly V[] CellDoors={new(13.94f,3.25f),new(10,1.08f),new(12.9f,1.08f),new(11.4f,5.47f)};
    static readonly Vector3[] BarsFace={Vector3.Left,Vector3.Back,Vector3.Back,Vector3.Forward};
    PrisonCells cellBlock;
    readonly Fighter[] prisoners=new Fighter[4];
    Run.SideState roster;
    int visitingCell=-1;
    static readonly Rect2 VisitBack=new(1067,759,185,55);
    static bool ValidHallPosition(float x,float z)=>
        (x is >=-5.21f and <=5.21f && z is >=-5.21f and <=5.21f) ||
        (x is >=5.19f and <=8.36f && z is >=2.34f and <=4.16f) ||
        (x is >=8.34f and <=15.55f && z is >=-.6f and <=7.1f);
    void ConstrainHall(ref Vector3 n)
    {
        // Crossing a jamb diagonally must stop at the wall, never teleport
        // a player from the exit steps into the corridor.
        const float west=5.2f,east=8.35f;
        if(!run.Unlocked(0))n.X=Math.Min(n.X,west);
        if(feet.X<=west && (n.Z<2.35f || n.Z>4.15f))n.X=Math.Min(n.X,west);
        if(feet.X>=east && (n.Z<2.35f || n.Z>4.15f))n.X=Math.Max(n.X,east);
        n.X=Math.Clamp(n.X,-5.2f,15.52f);
        if(n.X<=west)n.Z=Math.Clamp(n.Z,-5.18f,5.15f);
        else if(n.X>=east)n.Z=Math.Clamp(n.Z,-.54f,7.03f);
        else n.Z=Math.Clamp(n.Z,2.35f,4.15f);
    }
    void RefreshPrisoners(float dt)
    {
        if(!run.Unlocked(0))return;
        if(roster!=run.Side)
        {
            roster=run.Side;
            var main=SideSubject(0);
            prisoners[0]=main?.Kind==run.FreedKind?null:main;
            int i=1;
            foreach(var f in match.Fighters.OrderBy(x=>x.Kind))
                if(f.Alive && f!=main && f.Kind!=run.FreedKind && i<4)prisoners[i++]=f;
            while(i<4)prisoners[i++]=null;
            for(i=1;i<4;i++)cellBlock.Set(i,prisoners[i]);
        }
        int focus=visitingCell>=0?visitingCell:CellInReach();
        cellBlock.Tick(now,dt,focus);
    }
    int CellInReach()
    {
        if(!run.Unlocked(0) || feet.X<8.01f)return -1;
        V dir=new(-Mathf.Sin(yaw),-Mathf.Cos(yaw));
        float best=.68f;
        int found=-1;
        for(int i=0;i<4;i++)
        {
            if(prisoners[i]==null)continue;
            V d=CellDoors[i]-new V(feet.X,feet.Z);
            var face=BarsFace[i];
            if(d.LengthSquared()>6.76f || d.Dot(new V(face.X,face.Z))>=0)continue;
            // Include the actor behind the latch when standing right at the bars.
            float aim=(d-new V(face.X,face.Z)*.46f).Normalized().Dot(dir);
            if(aim>best){best=aim;found=i;}
        }
        return found;
    }
    string PrisonPrompt()
    {
        int idx=CellInReach();
        if(idx<0)return "철창 가까이 다가가기";
        return prisoners[idx].Job+" "+prisoners[idx].Name+(idx==0 && SideLit(0)?"의 제안 듣기":"에게 말 걸기");
    }
    void MeetPrisoner()
    {
        int idx=CellInReach();
        if(idx<0)return;
        if(idx==0 && SideLit(0)){LookSide(0);return;}
        ResetSidePanel();visitingCell=idx;station=Station.Jail;
        CaptureMouse(false);messageTime=0;
        var door=CellDoors[idx];var front=BarsFace[idx];
        var p=new Vector3(door.X,1.35f,door.Y);
        cam.Position=p+front*1.92f+Vector3.Up*.21f;
        cam.Fov=54;cam.LookAt(p);
        sound.Play("keys",.77f);
    }
    bool VisitInput(InputEvent ev)
    {
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.E or Key.Space or Key.Escape or Key.Enter or Key.Tab}
            or InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left or MouseButton.Right})
            ReturnToWalk();
        return true;
    }
    string PrisonTalk(Fighter f)
    {
        if(run.Side.Accepted is {Kind:Run.SideKind.Promise} offer && offer.Person==f.Kind)
            return run.Side.PaidPromise?"티켓은 이미 건넸어. 다음 경기는 누구에게 베팅하든 상관없어.":
                "다음 경기에서 두 명을 쓰러뜨리고 살아 돌아오겠어.";
        if(f.Kind==run.Side.Killer)return "네가 찍었던 녀석을 쓰러뜨린 게 나야. 얼굴은 기억해 둬.";
        int gift=run.Souvenir(f);
        if(gift>=0 && gift<Run.Items.Length)return f==run.Pick?$"그 {Run.Items[gift]}, 이번에도 내 쪽으로 던져 줘.":
            $"그 {Run.Items[gift]}, 다른 녀석한테 주려던 거였어?";
        if(f==run.Pick)return "저 문이 다시 열리면 또 내 이름을 불러 줘.";
        if(f.Hp*4<f.MaxHp)return "의무관이 안 와. 이 상처 그대로 다시 나가라는 거겠지.";
        if(f.Kills>1)return $"오늘 {f.Kills}명을 묻었어. 내일도 이 방에 돌아오고 싶군.";
        return f.Personality switch
        {
            "소심함"=>"난 벼랑이 싫어. 한 발만 헛디뎌도 끝이잖아.",
            "호전적"=>"쇠창살이 열리면 제일 먼저 뛰쳐나갈 거야.",
            "앙심"=>"나한테 칼을 꽂은 놈들은 다 기억해.",
            _=>"여기서 잠들면 다음에 들리는 건 늘 철문 소리야."
        };
    }
    void DrawVisit()
    {
        if(prisoners[visitingCell] is not {} f)return;
        Box(new(310,644,980,202),new Color("100d0bf5"),Bronze);
        Text(f.Name,351,690,30,Yellow,-1,204);
        Text($"{f.Job}    ·    {f.Personality}    ·    {1+f.Survived}회 생존",563,690,19,White,-1,440);
        Text($"체력 {f.Hp}/{f.MaxHp}",1246,690,19,Cyan,1,230);
        pen.DrawLine(new(350,717),new(1250,717),Bronze,1);
        Text("“"+PrisonTalk(f)+"”",351,758,22,White,-1,696);
        Text($"{f.Weapon}    ·    {f.Skill}    ·    {f.EquippedPassive}    /    오늘 {f.Kills}처치",351,807,17,Soft,-1,680);
        Button(VisitBack,"물러나기   E",Bronze,18);
    }
    void DrawPrisonWay()
    {
        if(feet.X>5.2f)
        {
            Box(new(543,18,514,57),Dark,Bronze,false);
            Text($"검투사 감옥    /    {prisoners.Count(f=>f!=null)}명 수감",800,47,22,Brass);
            if(CellInReach()<0)Text(feet.X<8.35f?"통로 끝으로 이동   ·   철창 앞에서 E":"검투사를 바라보고 E로 대화",800,771,20,Cyan);
            Text("돌아가는 길   ·   통로 위의 지하실 표지 확인",800,810,16,Soft);
            return;
        }
        if(run.PendingRoyal!=0)
        {
            Box(new(499,17,602,64),new Color("201210"),Bronze,false);
            Text("황제의 명령    ·    다음 경기   "+Run.RoyalTitle(run.PendingRoyal),800,37,19,Yellow,0,574);
            Text(Run.RoyalRule(run.PendingRoyal)+"   /   개인 거래 유지",800,61,15,White,0,576);
        }
    }
}

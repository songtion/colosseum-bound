using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
using Mask=Run.DeathMask;

public partial class Game
{
    bool vaultOpen,vaultStart;
    int vaultPage,wallIndex,castIndex,swapIndex=-1;
    float escapeAge=-1;
    static readonly string[] HeirloomNames={"카드 지갑","데스마스크","위조 계약서","황제의 인장"};
    static readonly string[] HeirloomHints={
        "완주한 덱에서 한 장을 고르면 첫 상점에 등장한다.",
        "베팅했던 망자의 얼굴을 걸고 다음 판에 한 명을 불러낸다.",
        "대가를 치르고 한 판의 규칙을 바꾼다.",
        "계약마다 황제의 명령을 한 번 거부하고 봉인된 문을 연다."};
    static readonly Rect2 TitleVault=new(988,714,459,77),WinVault=new(942,466,430,58),
        VaultBack=new(903,768,206,65),VaultGo=new(1123,768,405,65),
        CastPrev=new(915,511,58,54),CastNext=new(1462,511,58,54),CastHang=new(916,650,598,59),
        RecallBtn=new(916,384,598,58),ReleaseCard=new(918,656,595,54),
        SealGate=new(521,501,581,68),FinalDoor=new(922,604,585,90);
    static Rect2 VaultTab(int i)=>new(898+159*i,145,151,62);
    static Rect2 WalletRow(int i)=>new(916,268+i*62,600,57);
    static Rect2 WallBtn(int i)=>new(916+202*i,264,194,55);
    static Rect2 PaperRow(int i)=>new(916,250+i*67,600,62);
    bool VaultNear=>run.Series && feet.Z>2.35f && Mathf.Abs(feet.X-Cellar.VaultX)<1.91f &&
        new Vector3(-Mathf.Sin(yaw),0,-Mathf.Cos(yaw)).Dot((new Vector3(Cellar.VaultX,0,5.25f)-feet).Normalized())>.47f;
    void RefreshVault()=>cellar.MountVault(bestSeries,vault.Wall,vault.Selected);
    void OpenVault(int page=0,bool starting=false)
    {
        if(!seriesTrial || lobby || !title && run?.Series!=true)return;
        if(!title && phase==Phase.Won)
        {
            if(!FinishRecord())return;
            ShowTitle();
        }
        vaultPage=page;vaultOpen=true;vaultStart=starting;
        help=false;messageTime=0;swapIndex=-1;castIndex=0;escapeAge=-1;
        wallIndex=Math.Max(0,vault.Selected);
        CaptureMouse(false);
        if(!title && bestSeries>=6 && run.Fallen.Count>0 && vault.Wall.Contains(null))
            WriteVault(vault with {Best=bestSeries,Wall=FillWall(vault.Wall,CastsNow())});
        RefreshVault();
        VaultCamera(0);
        sound.Play("keys");
    }
    void LeaveVault()
    {
        vaultOpen=vaultStart=false;escapeAge=-1;cellar.Unseal(0);
        if(title){cam.Fov=61;TitleCamera();}
        else {ReturnToWalk();PlaceCamera();}
        sound.Play("metal");
    }
    void VaultCamera(float dt)
    {
        if(escapeAge>=0)escapeAge+=dt;
        float t=Mathf.SmoothStep(0,1,Mathf.Clamp(escapeAge/2f,0,1));
        cellar.Unseal(t);
        cam.Fov=59-5*t;
        cam.Position=new Vector3(Cellar.VaultX-1.38f*(1-t),1.72f-.238f*t,1.48f+1.56f*t);
        cam.Rotation=new Vector3(0,Mathf.Pi,0);
    }
    void ChooseVault(VaultData data)
    {
        if(!WriteVault(data with {Best=bestSeries}))return;
        RefreshVault();sound.Play("keys");
    }
    bool VaultInput(InputEvent ev)
    {
        if(!vaultOpen)return false;
        if(ev is InputEventMouseMotion mm)mouse=mm.Position;
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(k.Keycode is Key.Escape or Key.E or Key.Tab)LeaveVault();
            else if(k.Keycode is Key.Left or Key.Right && escapeAge<0)
                {vaultPage=(vaultPage+(k.Keycode==Key.Left?3:1))%4;swapIndex=-1;}
            else if(k.Keycode is Key.Enter or Key.Space)VaultClick(VaultGo.GetCenter());
        }
        if(ev is InputEventMouseButton {Pressed:true} b)
        {
            mouse=b.Position;
            if(b.ButtonIndex==MouseButton.Right)LeaveVault();
            else if(b.ButtonIndex==MouseButton.Left)VaultClick(mouse);
        }
        return true;
    }
    V MaskCenter(int slot)=>cam.UnprojectPosition(new Vector3(Cellar.VaultX-(slot-1)*1.02f,2.92f,4.8f));
    void VaultClick(V pos)
    {
        if(escapeAge>=0)
        {
            if(escapeAge>4)LeaveVault();
            return;
        }
        if(VaultBack.HasPoint(pos)){LeaveVault();return;}
        if(VaultGo.HasPoint(pos))
        {
            bool start=vaultStart;LeaveVault();
            if(start)BeginNew();
            return;
        }
        for(int i=0;i<4;i++)if(VaultTab(i).HasPoint(pos))
        {vaultPage=i;swapIndex=-1;sound.Play("select");return;}
        for(int i=0;i<3;i++)if(pos.DistanceTo(MaskCenter(i))<82)
        {vaultPage=1;wallIndex=i;swapIndex=-1;sound.Play("select");return;}
        if(bestSeries<vaultPage+5 || vaultError)return;
        if(vaultPage==0)
        {
            if(ReleaseCard.HasPoint(pos))ChooseVault(vault with {Wallet=-1});
            for(int i=0;i<vault.Deck.Length;i++)
                if(WalletRow(i).HasPoint(pos))ChooseVault(vault with {Wallet=vault.Deck[i]});
        }
        if(vaultPage==1)
        {
            for(int i=0;i<3;i++)if(WallBtn(i).HasPoint(pos)){wallIndex=i;swapIndex=-1;return;}
            if(RecallBtn.HasPoint(pos) && vault.Wall[wallIndex]!=null)
                ChooseVault(vault with {Selected=vault.Selected==wallIndex?-1:wallIndex});
            var list=CastsNow();
            if(list.Length==0)return;
            if(CastPrev.HasPoint(pos) || CastNext.HasPoint(pos))
            {
                castIndex=(castIndex+(CastNext.HasPoint(pos)?1:list.Length-1))%list.Length;
                swapIndex=-1;
            }
            if(CastHang.HasPoint(pos))
            {
                var candidate=list[castIndex];
                if(vault.Wall[wallIndex]==candidate)return;
                int same=Array.FindIndex(vault.Wall,m=>m?.Face==candidate.Face);
                if(same>=0 && same!=wallIndex){wallIndex=same;swapIndex=-1;return;}
                if(vault.Wall[wallIndex]!=null && swapIndex!=wallIndex){swapIndex=wallIndex;return;}
                var wall=(Mask[])vault.Wall.Clone();wall[wallIndex]=candidate;
                ChooseVault(vault with {Wall=wall,Selected=vault.Selected==wallIndex?-1:vault.Selected});
                swapIndex=-1;
            }
        }
        if(vaultPage==2)
            for(int i=0;i<Run.ForgedTerms.Length;i++)
                if(PaperRow(i).HasPoint(pos))ChooseVault(vault with {Paper=(Run.Forgery)i});
        if(vaultPage==3 && title && FinalDoor.HasPoint(pos))
        {
            if(WriteVault(vault with {Free=true,Best=8}))
            {escapeAge=0;sound.Play("gate");sound.Play("win");}
        }
    }
    void DrawVault()
    {
        if(escapeAge>=0){DrawVaultEnding();return;}
        Box(new(870,45,690,821),Dark,Brass);
        Text("압류품 금고",909,95,36,White,-1);
        Text($"봉인 해제   {Math.Max(0,bestSeries-4)} / 4",1516,96,21,Yellow,1);
        for(int i=0;i<4;i++)
            Button(VaultTab(i),HeirloomNames[i],vaultPage==i?Red:bestSeries>=i+5?Bronze:new Color("44383a"),19);
        for(int i=0;i<3;i++)if(vault.Wall[i]!=null)
        {
            var center=MaskCenter(i);
            Text(vault.Wall[i].Face.Name,center.X,254,18,vault.Selected==i?Yellow:White,0,178);
        }
        if(vaultError || bestSeries<5+vaultPage)
        {
            Text(vaultError?"금고 기록 오류":$"{5+vaultPage}차 상환 시 해금",1215,383,34,Yellow);
            Text(vaultError?"기존 금고 파일은 그대로 보존했어.":HeirloomHints[vaultPage],1215,452,22,White,0,580);
        }
        else switch(vaultPage)
        {
            case 0:DrawWalletPage();break;
            case 1:DrawMaskPage();break;
            case 2:DrawForgeryPage();break;
            case 3:DrawImperialPage();break;
        }
        pen.DrawLine(new(909,743),new(1522,743),Bronze,2);
        Button(VaultBack,"돌아가기",Bronze,21);
        Button(VaultGo,vaultStart?"이대로 새 계약 시작":title?"저장 후 시작 메뉴":"저장 후 지하실",Red,22);
        Box(new(54,725,760,126),new Color(.04f,.018f,.016f,.95f),Bronze);
        Text("다음 판",87,764,21,Yellow,-1);
        string card=vault.Wallet<0?"없음":Run.Traits[vault.Wallet].Name;
        string name=vault.Selected<0?"없음":vault.Wall[vault.Selected].Face.Name;
        Text($"지갑  {card}    /    출전  {name}",207,764,21,White,-1,578);
        Text(Run.ForgedTerms[(int)vault.Paper].Name+(bestSeries>=8?"   ·   황제의 인장":""),87,810,19,Cyan,-1,370);
        Text("선택은 자동 저장",779,810,17,Soft,1);
        if(messageTime>0)Text(message,421,679,19,Red,0,721);
    }
    void DrawWalletPage()
    {
        Text("다음 첫 상점에 1레벨로 등장  ·  티켓으로 구매",1215,237,19,Soft);
        if(vault.Deck.Length==0)Text("완주할 때 보유한 카드가 이곳에 남는다.",1215,430,21,White);
        for(int i=0;i<vault.Deck.Length;i++)
        {
            int id=vault.Deck[i];var card=Run.SeriesTrait(id);var r=WalletRow(i);
            bool held=vault.Wallet==id;
            Box(r,held?new Color("43281a"):Ink,r.HasPoint(mouse)?White:held?Yellow:Bronze,false);
            DrawEtching(id,new Rect2(926,r.Position.Y+4,49,49),Bronze);
            Text(card.Name,988,r.Position.Y+18,19,held?Yellow:White,-1,330);
            Text(Run.Route(id) is {} route?route+" 판정 추가 · 발동 시 1G":card.Explain,988,r.Position.Y+40,15,Soft,-1,408);
            Text(held?"보관 중":$"{2+card.Rarity}장",1494,r.GetCenter().Y,18,held?Cyan:Brass,1);
        }
        Button(ReleaseCard,"지갑 비우기",Bronze,20,vault.Wallet>=0);
    }
    void MaskDetails(Mask mask,float y)
    {
        if(mask==null){Text("빈 가면 걸이",1215,y+16,19,Soft);return;}
        var f=mask.Face;
        Text($"{f.Name}   ·   {f.Species} {Battle.MaskJob(f.Kind)}   ·   {Battle.MaskWeapon(f.Kind)}   ·   {f.Ability}",1215,y,19,White,0,590);
        Text($"전투력 {mask.Power}    생존 {mask.Wins}회    처치 {mask.Kills}명    수령 {mask.Gold:N0}G",1215,y+27,17,Brass,0,590);
    }
    void DrawMaskPage()
    {
        Text("다음 첫 경기에 최대 체력으로 복귀  ·  배당 재산정",1215,236,18,Soft);
        for(int i=0;i<3;i++)
            Button(WallBtn(i),(i==vault.Selected?"출전  ":"")+(vault.Wall[i]?.Face.Name??"빈 자리"),wallIndex==i?Red:Bronze,19);
        MaskDetails(vault.Wall[wallIndex],340);
        Button(RecallBtn,vault.Selected==wallIndex?"출전 취소":"이 검투사 출전 예약",Bronze,20,vault.Wall[wallIndex]!=null);
        pen.DrawLine(new(910,461),new(1520,461),Bronze);
        var list=CastsNow();
        Text(!title && run.Fallen.Count>0?"이번 판의 망자":"지난 판의 망자",1215,485,21,Yellow);
        if(list.Length==0){Text("베팅했던 검투사가 죽으면 가면을 뜰 수 있다.",1215,564,19,Soft);return;}
        var m=list[castIndex];
        Button(CastPrev,"◀",Bronze,18);Button(CastNext,"▶",Bronze,18);
        Text($"{m.Face.Name}      {castIndex+1} / {list.Length}",1215,536,24,White);
        MaskDetails(m,582);
        if(vault.Wall[wallIndex]==m)
        {
            Text("이 가면은 이미 걸려 있다.",1215,682,19,Soft);return;
        }
        string action=swapIndex>=0?"한 번 더 눌러 교체 확정":$"{wallIndex+1}번 자리에 가면 걸기";
        int same=Array.FindIndex(vault.Wall,x=>x?.Face==m.Face);
        if(same>=0 && same!=wallIndex)action=$"이미 걸린 {same+1}번 자리 보기";
        Button(CastHang,action,swapIndex>=0?Red:Bronze,21);
    }
    void DrawForgeryPage()
    {
        Text("한 가지만 적용  ·  다음 판이 끝날 때까지 유지",1215,228,17,Soft);
        for(int i=0;i<Run.ForgedTerms.Length;i++)
        {
            var r=PaperRow(i);var term=Run.ForgedTerms[i];bool chosen=(int)vault.Paper==i;
            Box(r,chosen?new Color("4d211a"):Ink,r.HasPoint(mouse)?White:chosen?Yellow:Bronze,false);
            Text(term.Name,938,r.GetCenter().Y,20,chosen?Yellow:White,-1,199);
            Text(term.Gain,1158,r.Position.Y+18,18,Cyan,-1,340);
            Text(term.Cost,1158,r.Position.Y+43,17,i==0?Soft:Red,-1,340);
        }
    }
    void DrawImperialPage()
    {
        Text("황제의 인장",1215,313,34,Yellow);
        Text("황제가 규칙을 선포하면 검투장 입구에서",1215,397,21,White);
        Text("계약당 한 번 다른 명령으로 바꿀 수 있다.",1215,433,21,White);
        Text("거부하면 무작위 규칙이 즉시 확정된다.",1215,492,18,Soft);
        if(title)Button(FinalDoor,vault.Free?"다시 보기  ·  마지막 채무자":"진엔딩  ·  봉인된 문 열기",Red,25);
        else Text("시작 메뉴의 금고에서 봉인된 문을 열 수 있다.",1215,623,20,Brass);
    }
    void DrawVaultEnding()
    {
        float t=escapeAge;
        pen.DrawRect(new(0,0,1600,900),new Color(.035f,.012f,.01f,.68f*Mathf.SmoothStep(1.6f,3,t)));
        if(t<1.3f)return;
        Text("마지막 채무자",800,280,52,Yellow);
        if(t>2.1f)Text("금고 안쪽에서 네 이름이 적힌 장부를 찾았다.",800,400,26,White);
        if(t>3)Text("황제의 인장을 찍자 사채업자의 이름이 그 자리에 떠올랐다.",800,452,24,Soft);
        if(t>4)
        {
            Text("“이제 자네가 갚을 차례군.”",800,555,32,White);
            Text("클릭해서 돌아가기",800,776,19,Brass);
        }
    }
}

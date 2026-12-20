using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using V=Godot.Vector2;

public partial class Game
{
    static readonly Rect2 ViewerButton=new(1293,12,173,53), ViewerToggle=new(532,457,260,62),
        ViewerBack=new(803,457,265,62), ViewerCopy=new(532,374,536,60);
    static readonly Rect2 ViewerPrev=new(1374,492,48,38), ViewerNext=new(1532,492,48,38),
        ViewerList=new(1426,492,102,38), ViewerSheet=new(1362,74,230,468);
    int viewerPage;
    bool showEveryone;
    const int PageRows=9;
    int ViewerCount=>showEveryone?viewerBets.Count:viewerBets.Count(b=>b.Pick.Alive);
    int ViewerPages=>Math.Max(1,(ViewerCount+PageRows-1)/PageRows);
    void DrawViewerButton()
    {
        if(phase!=Phase.Betting || RoyalIntro || GatePending)return;
        Button(StreamButton,"스트리머 모드  "+(streamerMode?"ON":"OFF"),streamerMode?Cyan:Bronze,18);
        if(!GuestAudience)
            Button(ViewerButton,room!=null?"참여 주소":audienceLocked?"참여 마감":"시청자 초대",Bronze,18,!audienceLocked);
    }
    bool HandleViewerInput(InputEvent ev)
    {
        if(title || pauseMenu || help || run==null || phase!=Phase.Betting || RoyalIntro || GatePending)return false;
        if(!viewerPanel && ev is InputEventMouseButton {Pressed:true} b)
        {
            if(b.ButtonIndex==MouseButton.Left && StreamButton.HasPoint(b.Position))
            {
                streamerMode=!streamerMode;
                sound.Play("select");return true;
            }
            if(streamerMode && AudienceBoard.HasPoint(b.Position))
            {
                if(b.ButtonIndex==MouseButton.WheelDown)fanPage++;
                if(b.ButtonIndex==MouseButton.WheelUp)fanPage=Math.Max(0,fanPage-1);
                return true;
            }
        }
        if(GuestAudience)return false;
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape} && viewerPanel)
        {viewerPanel=false;return true;}
        if(ev is not InputEventMouseButton {Pressed:true} m)return viewerPanel;
        if(!viewerPanel)
        {
            if(audienceLocked)return false;
            if(m.ButtonIndex!=MouseButton.Left || !ViewerButton.HasPoint(m.Position))return false;
            streamerMode=viewerPanel=true;
        }
        else if(m.ButtonIndex==MouseButton.Right || ViewerBack.HasPoint(m.Position))viewerPanel=false;
        else if(m.ButtonIndex==MouseButton.Left)
        {
            if(ViewerToggle.HasPoint(m.Position) && !audienceLocked)
            {
                if(room==null)StartViewerRoom();
                else
                {
                    PollRoom(true);
                    audienceLocked=viewerBets.Count>0;
                    CloseViewerRoom();
                }
            }
            else if(ViewerCopy.HasPoint(m.Position) && room!=null)
            {
                DisplayServer.ClipboardSet(room.Url);
                viewerPanel=false;Say("시청자 참여 주소를 복사했어.");
            }
        }
        return true;
    }
    void DrawViewerPanel()
    {
        pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.72f));
        Box(new(480,165,640,397),Dark,Brass);
        Text("시청자 참여",800,217,31,Yellow);
        Text("같은 네트워크에서 주소를 열고 생존할 검투사 한 명을 지목해.",800,265,18,White);
        Text(CoopLive?"방장이 개전하면 마감돼. 시청자는 지목을 바꿀 수 있어."
            :"개전 전까지 지목을 바꿀 수 있어. 판돈과 상환금에는 영향이 없어.",800,297,17,Soft);
        if(room!=null)
        {
            Text(room.Url,800,343,20,Cyan,0,570);
            Button(ViewerCopy,$"초대 주소 복사   ·   현재 {viewerBets.Count}명",Bronze,20);
        }
        else
        {
            Text(audienceLocked?"이번 경기는 참여 마감":"참여방을 열면 모의 관객을 실제 시청자로 교체해.",800,364,20,Yellow);
            Text(audienceLocked?"이미 받은 지목은 정산돼. 다음 경기부터 다시 열 수 있어."
                :"주소를 받은 사람만 참여할 수 있어. 메인 메뉴로 나가면 방이 닫혀.",800,408,16,Soft);
        }
        Button(ViewerToggle,room==null?"참여방 열기":"참여방 닫기",room==null?Bronze:Red,20,!audienceLocked);
        Button(ViewerBack,"돌아가기",Bronze,20);
    }
    bool ViewerResultClick()
    {
        if(resultTime<=.6f || !ViewerSheet.HasPoint(mouse))return false;
        if(ViewerList.HasPoint(mouse)){showEveryone=!showEveryone;viewerPage=0;}
        if(ViewerPrev.HasPoint(mouse))viewerPage=Math.Max(0,viewerPage-1);
        if(ViewerNext.HasPoint(mouse))viewerPage=Math.Min(ViewerPages-1,viewerPage+1);
        return true;
    }
    void DrawViewerWinners()
    {
        if(lockedBets.Length>0)DrawCoopResults();
        if(!liveViewers && (viewerBets.Count==0 || !streamerMode))return;
        Box(ViewerSheet,Dark,Brass,false);
        int hits=viewerBets.Count(b=>b.Pick.Alive);
        string who=liveViewers?"시청자":"모의 관객";
        Text(who+(showEveryone?" 전체":" 적중자"),1477,101,21,Yellow);
        Text($"이번 판  {hits}/{viewerBets.Count}명  ·  {new Tally(hits,viewerBets.Count).Percent}",1477,130,16,White);
        var list=viewerBets.Where(b=>showEveryone || b.Pick.Alive).OrderByDescending(b=>b.Pick.Alive)
            .ThenBy(b=>b.Pick.Kind).ThenBy(b=>b.Id,StringComparer.Ordinal).Skip(viewerPage*PageRows).Take(PageRows);
        int row=0;
        foreach(var b in list)
        {
            float y=166+35*row++;
            var r=RecordOf(b.Id);
            pen.DrawLine(new(1375,y-18),new(1579,y-18),Bronze,1);
            Text(b.Id,1378,y-6,15,White,-1,131);
            Text(r.Percent,1576,y-6,16,b.Pick.Alive?Yellow:Soft,1,60);
            Text($"{b.Pick.Kind+1} {b.Pick.Name}  {(b.Pick.Alive?"적중":"실패")}",1378,y+10,13,b.Pick.Alive?Cyan:Red,-1,111);
            Text($"누적 {r.Hit}/{r.Total}",1576,y+10,13,Soft,1,85);
        }
        if(row==0)Text(viewerBets.Count==0?"참여자가 없어":"이번엔 적중자가 없어",1477,293,17,Soft);
        Text($"{viewerPage+1} / {ViewerPages}",1477,476,14,Soft);
        Button(ViewerPrev,"◀",Bronze,15,viewerPage>0);
        Button(ViewerList,showEveryone?"적중자":"전체",Bronze,16);
        Button(ViewerNext,"▶",Bronze,15,viewerPage+1<ViewerPages);
    }
    void DrawCoopResults()
    {
        Box(new(8,74,230,468),Dark,Brass,false);
        Text("협동 베팅",123,101,21,Yellow);
        int n=lockedBets.Count(b=>AlivePick(b.Kind));
        Text($"적중  {n}/{lockedBets.Length}명",123,130,17,White);
        int row=0;
        foreach(var b in lockedBets)
        {
            float y=165+46*row++;
            var pick=match.Fighters.Find(f=>f.Kind==b.Kind);
            var r=peerRecord.GetValueOrDefault(b.Id) ?? new Tally();
            bool hit=pick is {Alive:true};
            pen.DrawLine(new(22,y-19),new(224,y-19),Bronze,1);
            if(b.Id==localPeer)pen.DrawRect(new(17,y-17,212,43),new Color(Yellow,.09f));
            Text((b.Id==localPeer?"나 · ":"")+b.Name,23,y-4,16,White,-1,147);
            Text(hit?"적중":"실패",221,y-4,17,hit?Yellow:Red,1);
            Text(pick!=null?$"{b.Kind+1} {pick.Name}":"—",23,y+15,15,Cyan,-1,80);
            Text($"누적 {r.Hit}/{r.Total}  {r.Percent}",221,y+15,14,Soft,1,119);
        }
    }
}

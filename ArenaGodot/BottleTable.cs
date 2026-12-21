using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;

// At the entrance, before a player or viewer can pick a fighter. No extra
// decision screen on a day without a usable public drink.
public partial class Game
{
    sealed record BottleProposal(int Owner,string Name,int Id,int Price,int Count,ulong Start);
    BottleProposal proposal;
    int[] bottleSlots=Array.Empty<int>();
    int offeredSlot=-1;
    bool gateSent,gateReceived,offerSent;
    bool? voted;
    bool GatePending=>run!=null && phase==Phase.Betting && !run.BottleClosed;
    bool BottleModal=>GatePending && !RoyalIntro && !loanNote && arena.Visible && !title && !pauseMenu && !help;
    void ResetBottleTable()
    {
        proposal=null;voted=null;
        gateSent=gateReceived=offerSent=false;
        offeredSlot=-1;bottleSlots=Array.Empty<int>();
    }
    void SoloGate()
    {
        if(GatePending)ReceiveGate(match.Day,run.ContractGate);
    }
    void ReceiveGate(int day,Run.Gate rules)
    {
        if(!GatePending || day!=match.Day || gateReceived)return;
        gateReceived=true;
        run.PrepareGate(rules);
        if(!GatePending)return;
        bottleSlots=Enumerable.Range(0,run.Pocket.Count)
            .Where(i=>Run.SharedBottle(run.Pocket[i]) && run.GoodBlock(i)==null).ToArray();
        if(bottleSlots.Length==0)OfferBottle(-1);
    }
    void OfferBottle(int slot)
    {
        if(!GatePending || !gateReceived || offerSent || proposal!=null)return;
        if(slot>=0 && (!bottleSlots.Contains(slot) || run.GoodBlock(slot)!=null))return;
        int id=slot<0?-1:run.Pocket[slot];
        offerSent=true;offeredSlot=slot;
        if(CoopLive)Coop.I.Volunteer(match.Day,id,run.PocketPrice(slot));
        else if(slot>=0)
        {
            proposal=new(0,"나",id,run.PocketPrice(slot),1,0);
            ReceiveDecision(match.Day,0,id);
        }
        else ReceiveDecision(match.Day,0,-1);
    }
    void ReceiveProposal(int day,int owner,string name,int id,int price,int count)
    {
        if(!CoopLive || !GatePending || day!=match.Day || !Run.SharedBottle(id))return;
        proposal=new(owner,name,id,price,count,Time.GetTicksMsec());
        if(owner==Coop.I.Me)voted=true;
        room?.WaitForGate(day,RoyalNotice+$"{name}의 {Run.Goods[id].Name} 제안 · {BottleGoal(id)} · 공용주 투표 중",ViewerFixture);
        sound.Play("metal");
    }
    void ReceiveDecision(int day,int owner,int id)
    {
        if(!GatePending || day!=match.Day)return;
        bool mine=id>=0 && (!CoopLive || owner==Coop.I.Me);
        // Check the local explicit consent, including the exact receipt, before
        // touching a slot. Never substitute another bottle of the same type.
        if(mine && (proposal?.Id!=id || proposal.Owner!=owner || offeredSlot<0 ||
            offeredSlot>=run.Pocket.Count || run.Pocket[offeredSlot]!=id ||
            run.PocketPrice(offeredSlot)!=proposal.Price))mine=false;
        if(!run.ResolveBottle(id,mine?offeredSlot:-1))return;
        // On a solo day without a choice ResetViewers opens the room once, after
        // clearing yesterday's tickets. User decisions happen after that reset.
        if(room!=null && (CoopLive || bottleSlots.Length>0))OpenViewerDay();
        if(id>=0)
        {
            if(CoopLive && proposal!=null)Say($"{proposal.Name}의 {Run.Goods[id].Name} 확정  ·  생존 {match.Goal}명");
            sound.Play(mine?"buy":"select");
        }
        else if(owner!=0)Say($"과반 미달  ·  공용주 보존  ·  최종 {match.Goal}명 생존");
        else if(offeredSlot<0 && bottleSlots.Length>0)Say($"공용주 보존  ·  최종 {match.Goal}명 생존");
    }
    void Vote(bool yes)
    {
        if(!CoopLive || proposal==null || voted.HasValue)return;
        voted=yes;
        Coop.I.VoteBottle(match.Day,yes);
        sound.Play("select");
    }
    string RoyalNotice=>match.Royal==0?"":$"{Run.RoyalTitle(match.Royal)} · {Run.RoyalRule(match.Royal)}  ";
    string AudienceConditions()
    {
        string drink=run.GoalShift<0?"폭탄주":run.GoalShift>0?"화해주":run.Stirred?"소동주":"";
        if(drink!="" && proposal!=null && CoopLive)drink=proposal.Name+"의 "+drink;
        string incident=match.Royal==3?"":match.Incident?.Name??"";
        return (RoyalNotice+string.Join(" · ",new[]{drink,incident}.Where(s=>s.Length>0))).Trim();
    }
    string BottleSummary=>run.GoalShift<0
        ? (run.BottleOwner?$"폭탄주  ·  적중 시 병값 포함 {run.BottleReward}G  ·  빗나가면 0G  ·  조준 흔들림":
            $"폭탄주  ·  적중 시 추가 {run.BottleReward}G")
        : (run.GoalShift>0?$"화해주  ·  생존 {match.Goal}명  ·  배당 유지  ·  추가금 없음":
            $"소동주  ·  {match.Incident?.Name}")+(run.BottleOwner?"  ·  조준 흔들림":"");
    void DrawBottleStatus()
    {
        bool bomb=run.GoalShift<0;
        string main=bomb?(run.BottleOwner?$"폭탄주 · 적중 시 병값 포함 {run.BottleReward}G":$"폭탄주 · 적중 시 추가 {run.BottleReward}G"):
            run.Stirred?$"소동주 · {match.Incident?.Name}":$"화해주 · 생존 {match.Goal}명";
        string note=(bomb?"틀리면 0G":"추가금 없음")+(run.BottleOwner?" · 조준 흔들림":" · 배당 유지");
        var box=new Rect2(293,12,281,51);
        Box(box,Ink,Bronze,false);
        Text(main,434,28,16,Yellow,0,263);
        Text(note,434,48,14,Soft,0,263);
        if(bomb && phase==Phase.Betting && box.HasPoint(mouse))
        {
            Box(new(294,70,604,44),Ink,Brass,false);
            Text(run.BottleDetail,596,92,17,White,0,570);
        }
    }
    string BottleGoal(int id)=>id switch
    {
        Run.Bomb=>$"생존 {match.Goal}→{match.Goal-1}명  ·  배당 유지",
        Run.Truce=>$"생존 {match.Goal}→{match.Goal+1}명  ·  배당 유지  ·  추가금 없음",
        _=>$"생존 {match.Goal}명  ·  돌발 이변 발생  ·  추가금 없음"
    };
    string BottleOutcome(int id,int price,bool own)=>id==Run.Bomb
        ? own?$"내가 맞히면 병값 포함 {Run.BombReward(match.Goal-1,price)}G  ·  틀리면 0G  ·  조준 흔들림":
            $"내가 맞히면 추가 {Run.BombBonus(match.Goal-1)}G  ·  틀리면 0G"
        : own?"내 조준만 흔들림  ·  오늘 음주 1회":"내 술과 음주 횟수는 그대로";

    float TableTop=>proposal==null?330-bottleSlots.Length*40:245;
    Rect2 OfferButton(int i)=>new(437,TableTop+124+i*80,726,72);
    Rect2 PassButton=>new(593,TableTop+135+bottleSlots.Length*80,414,48);
    static readonly Rect2 AcceptDrink=new(489,504,299,59),DeclineDrink=new(812,504,299,59);
    bool BottleInput(InputEvent ev)
    {
        if(!BottleModal)return false;
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(k.Keycode==Key.Escape){EnterPause();return true;}
            if(proposal!=null)
            {
                if(k.Keycode==Key.Y)Vote(true);
                if(k.Keycode==Key.N)Vote(false);
            }
            else if(k.Keycode==Key.Space)OfferBottle(-1);
        }
        if(ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} b)
        {
            if(MenuButton.HasPoint(b.Position)){EnterPause();return true;}
            if(proposal!=null)
            {
                if(AcceptDrink.HasPoint(b.Position))Vote(true);
                if(DeclineDrink.HasPoint(b.Position))Vote(false);
            }
            else if(gateReceived && !offerSent)
            {
                for(int i=0;i<bottleSlots.Length;i++)
                    if(OfferButton(i).HasPoint(b.Position)){OfferBottle(bottleSlots[i]);break;}
                if(PassButton.HasPoint(b.Position))OfferBottle(-1);
            }
        }
        return true;
    }
    void DrawBottleTable()
    {
        if(proposal==null && (!gateReceived || offerSent))
        {
            Box(new(482,391,636,87),Ink,Brass);
            Text(!gateReceived?"모두 입장하면 오늘의 생존선이 정해져":"공용주 제안을 기다리는 중",800,434,22,White);
            return;
        }
        pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.7f));
        Button(MenuButton,"메뉴",Bronze,18);
        if(proposal is {} p)
        {
            float left=Math.Clamp(1f-(Time.GetTicksMsec()-p.Start)/(float)BottleBallot.Duration,0,1);
            bool own=p.Owner==Coop.I.Me;
            Box(new(399,245,802,391),Dark,Brass);
            pen.DrawRect(new(415,259,770*left,4),left<.4f?Red:Yellow);
            Text($"공용주 투표   ·   {left*5:0.0}초   ·   {p.Count}명 중 {p.Count/2+1}명 찬성 필요",800,297,24,Yellow);
            GoodBottle(p.Id,new V(493,441),109);
            Text($"{p.Name}의 {Run.Goods[p.Id].Name}  ·  병값 {p.Price}G",850,351,24,White,0,612);
            Text(BottleGoal(p.Id),850,392,21,Cyan,0,612);
            Text($"{p.Name}만 조준이 흔들리고 한 병을 마셔",850,426,18,Soft,0,612);
            Text(BottleOutcome(p.Id,p.Price,own),800,467,21,Yellow,0,720);
            Button(AcceptDrink,voted==true?"찬성했어":"찬성  [Y]",Green,22,voted==null);
            Button(DeclineDrink,voted==false?"반대했어":"반대  [N]",Red,22,voted==null);
            Text("제안자는 찬성 1표  ·  5초 안에 과반 미달 시 기본 조건 유지, 병은 보존",800,601,17,Soft);
            return;
        }
        float top=TableTop;
        Box(new(408,top,784,209+80*bottleSlots.Length),Dark,Brass);
        Text($"오늘의 공용주   ·   계약 적용 후 생존 {match.Goal}명",800,top+40,26,Yellow);
        Text(CoopLive?"먼저 접수된 한 병만 투표해. 제안하면 찬성 1표, 과반일 때만 마셔.":
            "지목 전에 한 병만 고를 수 있어. 마시지 않은 술은 다음 경기에 쓸 수 있어.",800,top+85,18,Soft,0,718);
        for(int i=0;i<bottleSlots.Length;i++)
        {
            int slot=bottleSlots[i],id=run.Pocket[slot],price=run.PocketPrice(slot);
            var r=OfferButton(i);
            Button(r,"",Bronze);
            float y=r.GetCenter().Y;
            GoodBottle(id,new V(476,y+29),56);
            Text($"{Run.Goods[id].Name} {price}G  ·  {BottleGoal(id)}",516,y-14,18,White,-1,516);
            Text(BottleOutcome(id,price,true),516,y+14,16,Yellow,-1,516);
            Text(CoopLive?"제안하기":"마시기",1097,y,20,Cyan);
        }
        Button(PassButton,"마시지 않고 보관   [Space]",Bronze,19);
    }
}

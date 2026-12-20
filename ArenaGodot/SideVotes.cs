using Godot;
using System;
using System.Linq;

// The shop stays on screen behind the vote. Keep personal costs and rewards
// exclusively in the original deal's confirmation path on the proposer.
public partial class Game
{
    sealed class DealVote
    {
        public SideOffer Offer;
        public int Token,Owner,Seats,Day;
        public bool Mine,Sent,Opened,Captured;
        public bool? Vote;
        public ulong Start;
    }
    DealVote dealVote;
    bool SideVotePending=>dealVote!=null;

    bool ProposeSide(int freed,int bribe,int target,int coerced)
    {
        if(!CoopLive)return false;
        if(SideVotePending)return true;
        dealVote=new DealVote{Offer=new(freed,bribe,target,coerced),Day=match.Day,Mine=true,Owner=Coop.I.Me};
        return true;
    }
    internal void RefuseSide(int day,string reason)
    {
        if(dealVote is not {Mine:true,Token:0} v || v.Day!=day)return;
        dealVote=null;
        ResolveSide(false);
        Say(reason);
    }
    internal bool CheckSide(int day,int token,int owner,SideOffer offer,int count)
    {
        if(!CoopLive || match.Day!=day || phase!=Phase.Shop || leaving || pauseMenu)return false;
        bool own=owner==Coop.I.Me;
        if(own && (dealVote==null || dealVote.Offer!=offer || dealVote.Day!=day))return false;
        if(!own && dealVote!=null)RefuseSide(day,"먼저 들어온 공동 제안이 있어.");
        bool valid=(own || offer.Freed<0 || offer.Freed!=run.Signed) && offer.Allowed(run);
        if(!valid && !own)return false;
        holdingDeal=false;
        pressedFor=0;
        dealVote=new DealVote{Token=token,Day=day,Owner=owner,Offer=offer,Seats=count,
            Mine=own,Sent=true,Vote=own?true:null,Captured=Input.MouseMode==Input.MouseModeEnum.Captured};
        return valid;
    }
    internal void ShowSideVote(int token)
    {
        if(dealVote is not {} v || v.Token!=token)return;
        v.Start=Time.GetTicksMsec();
        v.Opened=true;
        CaptureMouse(false);
        sound.Play("metal");
    }
    internal void SideDecision(int token,bool approved,bool opened)
    {
        if(dealVote is not {} v || v.Token!=token)return;
        dealVote=null;
        if(v.Captured)CaptureMouse(!IsCheck);
        if(title || run==null || phase!=Phase.Shop || match.Day!=v.Day)return;
        var a=v.Offer;
        if(v.Mine)ResolveSide(approved);
        else if(approved)
        {
            int place=(int)station-(int)Station.Jail;
            var previous=place>=0?run.ProposalAt(place):null;
            run.ShareDay(0,a.Freed,a.Bribe,a.Target,a.Coerced);
            if(place>=0 && (previous!=run.ProposalAt(place) || visitingCell>=0 && a.Freed>=0))ReturnToWalk();
            sound.Play("select");
        }
        if(approved && !v.Mine)SaveNow();
        if(!approved)
            Say(opened?"과반 미달 · 공동 거래 취소 · 비용과 기회는 그대로":
                "전원이 지하실에 있고 기존 약속과 충돌하지 않아야 해.");
        else if(!v.Mine)Say(SideSummary(a).Title+" 확정 · 개인 거래 기회는 그대로");
    }
    void TickSideVotes(float dt)
    {
        if(dealVote is not {} v)return;
        if(title || run==null || phase!=Phase.Shop || match.Day!=v.Day){dealVote=null;return;}
        if(!CoopLive)SideDecision(v.Token,false,false);
        else if(!v.Sent)
        {
            v.Sent=true;
            Coop.I.RequestSide(v.Day,v.Offer);
        }
    }
    bool HandleSideVotes(InputEvent ev)
    {
        if(dealVote is not {} v)return false;
        if(!v.Opened || v.Vote.HasValue || !CoopLive)return true;
        bool? yes=ev switch
        {
            InputEventKey {Pressed:true,Echo:false,Keycode:Key.Y}=>true,
            InputEventKey {Pressed:true,Echo:false,Keycode:Key.N}=>false,
            InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} m when AcceptDrink.HasPoint(m.Position)=>true,
            InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} m when DeclineDrink.HasPoint(m.Position)=>false,
            _=>null
        };
        if(yes.HasValue)
        {
            v.Vote=yes;
            Coop.I.ChooseSide(v.Token,yes.Value);
            sound.Play("select");
        }
        return true;
    }
    (string Title,string Rule) SideSummary(SideOffer a)
    {
        string Who(int n)=>match.Fighters.FirstOrDefault(f=>f.Kind==n)?.Name??$"{n+1}번";
        if(a.Freed>=0)return ($"{Who(a.Freed)} 석방","이번 도전에서 영구 퇴장하고 신인이 빈자리를 채워.");
        if(a.Bribe>=0)return ($"{Who(a.Bribe)} 매수",$"첫 6초 동안 {Who(a.Target)}을 우선 노려.");
        return ($"{Who(a.Coerced)} 협박","첫 6초 동안 근접전을 우선해. 방어력은 20% 감소해.");
    }
    void DrawSideVotes()
    {
        if(dealVote is not {} v || title || pauseMenu)return;
        if(!v.Opened)
        {
            Box(new(517,395,566,82),Ink,Brass);
            Text("동료들의 거래 조건 확인 중",800,436,22,White);
            return;
        }
        var a=v.Offer;
        string who=v.Mine?"내":Coop.I.NameOf(v.Owner)+"의";
        float duration=BottleBallot.Duration/1000f;
        float left=Math.Max(0,duration-(Time.GetTicksMsec()-v.Start)*.001f);
        string prompt=$"{who} 공동 제안   ·   {v.Seats}명 중 {v.Seats/2+1}명 찬성 필요";
        pen.DrawRect(new(0,0,1600,900),new Color(0,0,0,.65f));
        Box(new(380,238,840,392),Dark,Brass);
        pen.DrawRect(new(396,253,808*left/duration,4),left<2?Red:Yellow);
        Text($"{prompt}   ·   {left:0.0}초",800,289,23,Yellow,0,770);
        var (titleLine,rule)=SideSummary(a);
        Text(titleLine,800,377,32,White,0,728);
        Text(rule,800,440,21,Cyan,0,728);
        Button(AcceptDrink,v.Vote==true?"찬성했어":"찬성   [Y]",Green,22,v.Vote==null);
        Button(DeclineDrink,v.Vote==false?"반대했어":"반대   [N]",Red,22,v.Vote==null);
        Text("공동 거래는 한 경기 한 번 · 제안자만 비용과 거래 기회를 써.",800,596,18,Soft);
    }
}

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// All shared deals are decided before opening the gate. Use reliable RPCs for
// preparedness and the decision itself, not the lossy player position packets.
public partial class Coop
{
    SideBallot sideBallot;
    int sideToken,sideDay=-1;
    bool dayShared;
    readonly HashSet<SideOffer> heard=new();

    void ResetSideHost()
    {
        sideBallot=null;sideDay=-1;dayShared=false;heard.Clear();
    }
    public void RequestSide(int day,SideOffer offer)
    {
        if(Host)ConsiderSide(Me,day,offer.Pack());
        else RpcId(1,MethodName.CellarRequest,day,offer.Pack());
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarRequest(int day,int[] packed)=>ConsiderSide(Multiplayer.GetRemoteSenderId(),day,packed);
    void ConsiderSide(int owner,int day,int[] packed)
    {
        if(!Host || !Started || owner!=Me && !Mates.ContainsKey(owner))return;
        void Reject(string reason)
        {
            if(owner==Me)game.RefuseSide(day,reason);
            else RpcId(owner,MethodName.CellarRefused,day,reason);
        }
        if(sideBallot!=null || goSent || day!=fightDay || !SideOffer.Read(packed,out var offer))
        {Reject("지금은 공동 제안을 받을 수 없어.");return;}
        if(sideDay!=day){sideDay=day;heard.Clear();dayShared=false;}
        if(dayShared){Reject("이번 경기의 공동 거래는 이미 정해졌어.");return;}
        if(heard.Contains(offer)){Reject("같은 안건은 다시 투표할 수 없어.");return;}
        int[] seats=Mates.Where(p=>!p.Value.Out).Select(p=>p.Key)
            .Concat(Snapshot().Out?Array.Empty<int>():new[]{Me}).ToArray();
        if(!seats.Contains(owner)){Reject("이번 경기에 참여해야 제안할 수 있어.");return;}
        sideBallot=new(day,++sideToken,owner,offer,seats,NowMs);
        Rpc(MethodName.CellarCheck,day,sideToken,owner,packed,seats);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarRefused(int day,string reason)=>game.RefuseSide(day,reason);

    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarCheck(int day,int token,int owner,int[] packed,int[] seats)
    {
        if(!seats.Contains(Me))return;
        bool valid=SideOffer.Read(packed,out var offer) && game.CheckSide(day,token,owner,offer,seats.Length);
        if(Host)sideBallot?.Confirm(Me,valid);
        else RpcId(1,MethodName.CellarConfirmed,token,valid);
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarConfirmed(int token,bool valid)
    {
        if(Host && sideBallot?.Token==token)sideBallot.Confirm(Multiplayer.GetRemoteSenderId(),valid);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarOpen(int token)=>game.ShowSideVote(token);
    public void ChooseSide(int token,bool yes)
    {
        if(!Host)RpcId(1,MethodName.CellarVote,token,yes);
        else if(sideBallot?.Token==token)sideBallot.Vote(Me,yes,NowMs);
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarVote(int token,bool yes)
    {
        if(Host && sideBallot?.Token==token)sideBallot.Vote(Multiplayer.GetRemoteSenderId(),yes,NowMs);
    }
    void UpdateSideHost(Self me)
    {
        var vote=sideBallot;
        if(me.Out)vote.Leave(Me);
        foreach(var (peer,m) in Mates)if(m.Out)vote.Leave(peer);
        if(vote.TryOpen(NowMs))
        {
            heard.Add(vote.Offer);
            Rpc(MethodName.CellarOpen,vote.Token);
        }
        var result=vote.Result(NowMs);
        if(result==BottleBallot.Decision.Waiting)return;
        bool approved=result==BottleBallot.Decision.Accepted;
        dayShared=approved;
        sideBallot=null;
        Rpc(MethodName.CellarResult,vote.Token,approved,vote.Opened);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,CallLocal=true,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CellarResult(int token,bool approved,bool opened)=>game.SideDecision(token,approved,opened);
}

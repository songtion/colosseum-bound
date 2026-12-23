using System;
using Godot;
using V=Godot.Vector2;

public partial class Game
{
    static Rect2 OpeningBtn(int slot) => new(1220+slot*169,765,162,48);
    bool OpeningClick()
    {
        if(!run.OpeningChoice) return false;
        for(int i=0;i<2;i++)
        {
            if(!OpeningBtn(i).HasPoint(mouse)) continue;
            queuedSupply=-1;
            openingPicked=run.ChooseOpeningGift(i==0?8:25);
            sound.Play("select");
            return true;
        }
        return false;
    }
    void DrawOpeningGift()
    {
        Text("첫 경기 한정  ·  무료 후원 1개",1386,727,20,Yellow,0,315);
        Text("원하는 물건을 클릭해서 선택해",1386,750,15,Soft,0,308);
        for(int i=0;i<2;i++)
        {
            int id=i==0?8:25;
            var r=OpeningBtn(i);
            bool active=run.FirstGift==id;
            Box(r,active?new Color("493315"):Ink,active?Yellow:r.HasPoint(mouse)?White:Bronze,false);
            ItemIcon(id,r.GetCenter()+new V(-50,0),33);
            Text(Run.Items[id],r.GetCenter().X+21,r.GetCenter().Y,18,active?Yellow:Soft,0,98);
        }
        int which=OpeningBtn(0).HasPoint(mouse)?8:OpeningBtn(1).HasPoint(mouse)?25:run.FirstGift;
        Text(which==8?"주운 선수는 5초 내 첫 공격을 회피":"범위 안의 모두를 절벽 쪽으로 밀어낸다",1386,834,16,White,0,321);
        Text("개전 후 경기장을 꾹 눌렀다 놓아 투척",1386,858,14,Soft,0,316);
    }

    string RemainingText(long balance, long debt) => run.VariableDebt ? "상환액 미확정" :
        debt>balance ? (debt-balance)+"G 부족" : "상환 가능";
    void DrawBetOutcomes()
    {
        if(!run.CanStartStake)
        {
            Text("보험료 "+run.InsuranceFee+"G 부족",897,660,18,Red,0,209);
            Text("판돈을 낮춰 줘",897,683,16,White);
            return;
        }
        if(run.Pick==null)
        {
            Text($"걸고 남는 돈 {run.Gold-run.Stake-run.InsuranceFee}G",897,671,17,Soft,0,194);
            return;
        }
        if(run.Series)
        {
            Text($"생존  {run.WinBalance-run.Gold:+#,0;-#,0;0}G",897,660,20,Yellow,0,194);
            Text($"탈락  {run.LossBalance-run.Gold:+#,0;-#,0;0}G",897,683,18,Red,0,194);
            return;
        }
        Text($"생존 잔액  {run.WinBalance}G",897,660,18,Yellow,0,206);
        Text($"탈락 잔액  {run.LossBalance}G",897,683,17,Soft,0,206);
    }
    void DrawNotch()
    {
        // One notch on the wager dial, never an automatic wager increase.
        int amount=run.RepaymentNotch();
        if(amount==0)
        {
            Text(run.Pick==null?$"한도 {run.StakeFloor}~{run.StakeLimit}G":
                run.VariableDebt?"상환액 미확정":run.Due==0?"완납":"배당만으론 부족",StakeBox.GetCenter().X+13,679,13,Soft,0,178);
            return;
        }
        float start=StakeBox.Position.X+8, end=StakeBox.End.X-8;
        float t=(amount-run.StakeFloor)/(float)Math.Max(1,run.StakeLimit-run.StakeFloor);
        float x=Mathf.Lerp(start,end,t);
        pen.DrawLine(new V(x,686),new V(x,693),Green,3);
        Text($"상환선 {amount}G",StakeBox.GetCenter().X+13,679,13,run.Stake>=amount?Green:Soft,0,172);
    }
}

using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    bool QuickBar=>run!=null && phase is Phase.Betting or Phase.Fight;

    Rect2 QuickSlot(int i)
    {
        int n=HotSlots;
        float step=Math.Min(164,412f/n);
        return new Rect2(1420-(n-i)*step,558,step-7,56);
    }

    // The loan enters the sorted inventory only when the match begins.
    // Show it at its future hotkey even when a smuggler already has a gift.
    int QuickItem(int slot)
    {
        if(slot<0 || slot>=HotSlots)return -1;
        if(!run.OpeningChoice)return run.ItemSlot(slot);
        for(int j=0;j<run.Inventory.Length;j++)
            if((run.Inventory[j]>0 || run.FirstGift==j) && slot--==0)return j;
        return -1;
    }

    void QueueSupply(int slot)
    {
        int item=QuickItem(slot);
        if(item<0)return;
        if(!run.CanThrow){Say(run.ThrowBlock);return;}
        if(item==22 && match.Royal==3){Say("황제 전용 우리 · 열쇠 사용 불가");return;}
        queuedSupply=queuedSupply==item?-1:item;
        openingPicked=false;
        sound.Play(queuedSupply<0?"remove":"select");
    }

    void DrawQuickBar()
    {
        int hot=-1;
        float left=QuickSlot(0).Position.X;
        pen.DrawLine(new(1000,560),new(1000,611),Bronze,2);
        if(left>1074)
            Text(run.CanThrow?"후원":"봉인",(1000+left)/2,586,18,run.CanThrow?Brass:Red,0,left-1014);
        for(int i=0;i<HotSlots;i++)
        {
            var r=QuickSlot(i);
            int item=QuickItem(i);
            bool live=item>=0;
            bool held=live && (phase==Phase.Betting?queuedSupply==item:aim==item || quickGift && run.FirstGift==item);
            bool blocked=!run.CanThrow || item==22 && match.Royal==3;
            bool over=live && r.HasPoint(mouse) && !charging;
            if(over)hot=item;
            Color tint=!live?new Color("584633"):blocked?Red:held?Cyan:over?White:Brass;
            Box(r,held?new Color("193532"):over?new Color("39261b"):Ink,tint,false);
            float x=r.Position.X,y=r.Position.Y,w=r.Size.X;
            bool narrow=w<110;
            if(live)
            {
                if(narrow)ItemIcon(item,new(x+w/2+6,y+20),30);
                else ItemIcon(item,new(x+52,y+28),39);
            }
            var key=new Rect2(x+6,y+(narrow?6:13),narrow?19:23,narrow?22:30);
            Slab(key,held?Cyan:live?Yellow:new Color("493b2b"),3);
            pen.DrawString(font,(key.GetCenter()+new V(-font.GetStringSize((i+1).ToString(),HorizontalAlignment.Left,-1,20).X/2,
                (font.GetAscent(20)-font.GetDescent(20))/2)).Round(),(i+1).ToString(),HorizontalAlignment.Left,-1,20,live?Ink:Soft);
            string name=live?run.ItemLabel(item):"비어 있음";
            if(narrow)
            {
                Text(name,x+w/2,y+44,14,live?White:Soft,0,w-9);
                if(live && run.Inventory[item]>1)Text("×"+run.Inventory[item],r.End.X-5,y+12,14,Yellow,1,22);
            }
            else if(live)
            {
                float mid=x+(w+72)/2;
                Text(name,mid,y+18,17,White,0,w-79);
                string action=blocked?"봉인":held?phase==Phase.Betting?"개전 시 들기":"준비됨":phase==Phase.Betting?"개전 준비":"들기";
                if(run.Inventory[item]>1)action+=" ×"+run.Inventory[item];
                Text(action,mid,y+39,14,blocked?Red:held?Cyan:Soft,0,w-79);
            }
            else Text(name,x+(w+24)/2,y+28,15,Soft,0,w-45);
        }
        if(hot<0)return;
        Box(new(928,465,652,74),Ink,Bronze,false);
        string hint=!run.CanThrow?run.ThrowBlock:hot==22 && match.Royal==3?"황제 전용 우리 · 열쇠 사용 불가":
            phase==Phase.Betting?"클릭 또는 숫자키로 개전 시 들기":"숫자키로 선택 · 경기장에서 길게 눌렀다 놓기";
        Text(run.ItemLabel(hot),946,487,19,Run.Hostile(hot)?Red:Yellow,-1,180);
        Text(hint,1562,487,15,Soft,1,427);
        Text(Run.ItemInfo[hot],946,515,17,White,-1,614);
    }
}

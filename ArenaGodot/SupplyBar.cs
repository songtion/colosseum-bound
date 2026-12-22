using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    bool QuickBar=>run!=null && phase is Phase.Betting or Phase.Fight;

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
}

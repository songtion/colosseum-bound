using Godot;
using System.Linq;
using NV=System.Numerics.Vector2;

// --proof=<folder> --checkpoint-probe=throw-input. All pickups and releases
// enter through the same input router as mouse clicks and hotkeys in play.
public partial class Game
{
    // Aim at ground coordinates, not the raised centre of a projectile.
    void CheckThrowReach()
    {
        var oldSight=sightLine;
        float oldPower=charge,maxError=0;
        var far=new NV(0,-7);
        float lastMiss=float.PositiveInfinity;
        foreach(float power in new[]{0f,.25f,.5f,.75f,1f})
        {
            charge=power;
            hand.ShowItem(aim,charge,0,0,cam.Fov);
            TrackAim(Screen(far));
            var shot=PlanThrow(out float needed);
            float miss=NV.Distance(shot.Pos,far);
            Verify(miss<=lastMiss+.001f && (power>=needed)==(miss<.001f),"charge follows the range marker");
            if(power<.5f)Verify(miss>1,"short hold still falls short");
            lastMiss=miss;
            GD.Print($"RANGE {power:P0} target={far} landing={shot.Pos} error={miss:0.000}m");
        }
        // Sweep the near and far edges, including both wide ends and the centre.
        for(int i=0;i<=72;i++)
        {
            float angle=i*Mathf.Tau/72;
            var target=i==72?NV.Zero:Battle.ArenaBounds*new NV(Mathf.Cos(angle),Mathf.Sin(angle))*.995f;
            TrackAim(Screen(target));
            var shot=PlanThrow(out float needed);
            maxError=Mathf.Max(maxError,NV.Distance(shot.Pos,target));
            Verify(OnPitch(sightLine) && shot.OnStone && needed<=1 && maxError<.001f,"full charge reaches all of the stone");
            Verify(shot.Place(shot.Duration).DistanceTo(Pos(target,.31f))<.001f,"first contact over the aimed spot");
        }
        GD.Print($"ARENA RANGE OK | 73 targets | max error {maxError:0.00000}m");
        sightLine=oldSight;charge=oldPower;aimSet=false;
        hand.ShowItem(aim,charge,0,0,cam.Fov);
    }

    void CheckThrowInput()
    {
        const int crown=18,fan=25,bouquet=26;
        void Left(Vector2 at,bool down)
        {
            using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=at,Pressed=down};
            HandlePlayInput(e);
        }
        void Move(Vector2 at)
        {
            using var e=new InputEventMouseMotion{Position=at,ButtonMask=MouseButtonMask.Left};
            HandlePlayInput(e);
        }
        void SlotClick(int slot)
        {
            var point=SupplyBtn(slot).GetCenter();
            Left(point,true);Left(point,false);
        }
        void Press(Key code)
        {
            using var e=new InputEventKey{Keycode=code,Pressed=true};
            HandlePlayInput(e);
            e.Pressed=false;
            HandlePlayInput(e);
        }
        void ResumeFlights()
        {
            var expected=shots.Select(s=>(s.Item,s.Pos,s.Time)).ToArray();
            Verify(SaveNow(),"throw input save");
            ReadProgress();
            Verify(restored!=null && saved!=null,"throw input reload");
            LoadContract();
            Verify(phase==Phase.Fight && paused && aim<0 && !charging &&
                shots.Select(s=>(s.Item,s.Pos,s.Time)).SequenceEqual(expected),"resume each flight exactly once");
            Press(Key.Space);
            Verify(!paused,"resume battle by keyboard");
        }

        // Test the real first-match loan before testing the stocked pouch.
        // The release happens while the opening announcement is still live.
        void Opening(bool chooseFan)
        {
            title=false;mouse=Vector2.Zero;
            run=new Run(347);
            BindRun();FinishEntry();speed=1;
            run.Bet(match.Fighters.MaxBy(f=>f.Power));
            if(chooseFan)
            {
                var slot=OpeningBtn(1).GetCenter();
                Left(slot,true);Left(slot,false);
            }
            var start=MainBtn.GetCenter();
            Left(start,true);Left(start,false);
            int gift=chooseFan?fan:8;
            Verify(phase==Phase.Fight && run.GiftOnLoan && run.FirstGift==gift && run.ItemSlot(0)==gift,
                "opening item assigned to slot 1");
            if(chooseFan)
            {
                Verify(aim==fan && hand.Visible && !charging,"chosen gift in hand on the first frame");
                Press(Key.Key1);
                Verify(aim==fan,"first hotkey confirms a pre-equipped item");
            }
            var f=run.Pick;
            Left(Screen(f.Pos),true);
            Verify(charging && aim==gift && hand.Visible && sightLine.DistanceTo(Screen(f.Pos))<.1f,
                "opening press over the floor reaches the fighter's feet");
            mouse=Screen(NV.Zero);
            Move(mouse);clock=0;
        }
        // Freeze a pair of fighters at the far rim for the duration of a single
        // input sequence. The nearer one's chest hides the rear one's feet.
        void Shield(bool intercepted)
        {
            const int shield=2;
            var stock=new int[Run.Items.Length];
            stock[shield]=1;
            title=false;mouse=Vector2.Zero;
            run=Run.Restore(new Run(347).Capture() with {Inventory=stock});
            BindRun();FinishEntry();speed=1;
            var receiver=match.Fighters[0];
            var front=match.Fighters[1];
            run.Bet(receiver);Press(Key.Space);
            Verify(phase==Phase.Fight && run.Fingers==0 && run.ItemSlot(0)==shield,"intact hand with shield");
            var back=new NV(0,-7.1f);
            foreach(var f in match.Fighters)f.Pos=new NV(2*f.Kind-7,1);
            receiver.Pos=back;
            front.Pos=new NV(0,-4);
            RefreshActors(0);
            SlotClick(0);
            CheckThrowReach();
            mouse=actors[receiver.Kind].Top-new Vector2(0,30);
            UpdateHand(0);
            Verify(sightLine.DistanceTo(Screen(back))<.1f,"name above back edge aims at feet");
            TrackAim(actors[receiver.Kind].Top-new Vector2(0,10));
            Verify(sightLine.DistanceTo(Screen(back))<.1f,"health bar above back edge aims at feet");
            Left(Screen(back),true);
            UpdateHand(.12f);
            Verify(charging && NV.Distance(PlanThrow().Pos,back)>2,"short hold on shield");
            front.Pos=new NV(.2f,-4);
            UpdateHand(.8f);
            var plan=PlanThrow();
            Verify(charge==1 && plan.OnStone && !plan.RollsOff && NV.Distance(plan.RollEnd,back)<.001f &&
                RingOf(shield)==PickupReach,"shield reaches far rim through foreground body and stays there");
            Left(Screen(back),false);
            Verify(shots.Count==1 && shots[0].Pos==plan.Pos,"shield lands where previewed");
            if(intercepted){receiver.Pos=new NV(3,-4);front.Pos=back;}
            UpdateShots(plan.Duration+.01f);
            Verify(shots.Count==0 && receiver.Shield!=intercepted && front.Shield==intercepted &&
                journal.Any(e=>e.Kind==Moment.Delivery && e.Item==shield && e.Title.Contains("가로챔")==intercepted),
                "actual closest fighter receives shield, receipt distinguishes interception");
            GD.Print($"SHIELD OK | landing={plan.Pos} duration={plan.Duration:0.00}s intercepted={intercepted}");
        }
        var target=new Vector2(704,320);
        var outside=new Vector2(473,724);
        var corner=new NV(-10,-4);
        switch(step)
        {
            case -1:
                Verify(IsCheck && checkName=="throw-input" &&
                    savePath==ProjectSettings.GlobalizePath("user://smoke-test-throw-input.json"),"isolated throw input save");
                Shield(false);Shield(true);
                Opening(true);step=10;break;
            case 10 when clock>.32f:
            case 12 when clock>.32f:
                int openingItem=step==10?fan:8;
                Verify(startTime>.25f && match.CurrentTick>0 && charge>.3f && run.Inventory[openingItem]==1,"charge immediately during opening");
                SnapshotView(step==10?"opening-fan":"opening-smoke");
                var prediction=PlanThrow();
                Left(mouse,false);Left(mouse,false);
                Verify(shots.Count==1 && shots[0].Item==openingItem && run.Inventory[openingItem]==0 &&
                    shots[0].Pos==prediction.Pos,"one release once during opening");
                step++;break;
            case 11 when clock>.41f:
            case 13 when clock>.41f:
                Verify(startTime>.25f && shots.Count==1 && shots[0].Time>.05f &&
                    shots[0].Place(shots[0].Time).DistanceTo(shots[0].From)>.25f,"no frozen projectile during opening");
                if(step==11){Opening(false);step=12;break;}
                GD.Print("OPENING THROWS OK · fan and smoke in flight before title fades");
                title=false;mouse=Vector2.Zero;
                var inv=new int[Run.Items.Length];
                inv[crown]=inv[fan]=inv[bouquet]=1;
                run=Run.Restore(new Run(347).Capture() with {Inventory=inv,ItemBonus=1});
                BindRun();FinishEntry();speed=1;
                run.Bet(match.Fighters.MaxBy(f=>f.Power));
                step=0;clock=0;break;
            case 0 when clock>.35f:
                Press(Key.Space);
                Verify(phase==Phase.Fight && run.ItemSlot(0)==crown && run.ItemSlot(1)==fan &&
                    run.ItemSlot(2)==bouquet,"three stocked hotkeys");
                step++;break;
            case 1 when match.Time>.4f:
                SlotClick(0);
                Verify(aim==crown && hand.Visible && !charging && shots.Count==0,"click picks up the crown");
                CheckThrowReach();
                var slotPoint=SupplyBtn(0).GetCenter();
                SlotClick(0);
                Verify(aim<0 && run.Inventory[crown]==1,"clicking the held item puts it back");
                Left(slotPoint,true);Move(outside);
                Verify(aim==crown && !charging,"dragging below the arena only holds the item");
                Move(target);
                Verify(charging && charge==0 && sightLine==target,"dragging from the slot onto the arena winds up");
                step++;break;
            case 2 when charge>.16f:
                StopCharge(); // Same callback as losing window focus while held.
                Left(target,false);
                Verify(!charging && charge==0 && aim==crown && hand.Visible && run.Inventory[crown]==1 &&
                    shots.Count==0,"focus loss cancels power only, late release is harmless");
                Left(SupplyBtn(0).GetCenter(),true);
                Verify(aim==crown && hand.Visible,"pressing the held item's slot keeps it in hand");
                Move(target);
                Verify(charging,"dragging an item already in hand winds up too");
                step++;break;
            case 3 when charge>.55f:
                var adjusted=new Vector2(908,295);
                Move(adjusted);
                Verify(sightLine==adjusted,"motion updates aim after charging starts");
                var plan=PlanThrow();
                Move(outside);
                Verify(sightLine==adjusted,"moving over the panel preserves the last arena point");
                SnapshotView("01-retry");
                Left(outside,false);
                Left(outside,false);
                Verify(!charging && aim<0 && shots.Count==1 && shots[0].Item==crown && shots[0].Pos==plan.Pos &&
                    run.Inventory[crown]==0,"release below arena launches once at the last valid aim");
                Verify(run.ItemSlot(0)<0 && run.ItemSlot(1)==fan && run.ItemSlot(2)==bouquet,
                    "remaining hotkeys do not shift");
                ResumeFlights();
                Verify(run.ItemSlot(0)<0 && run.ItemSlot(1)==fan && run.ItemSlot(2)==bouquet,
                    "empty slot survives reload");
                Press(Key.Key1);SlotClick(0);
                Verify(aim<0 && run.Inventory[fan]==1 && shots.Count==1,"empty first slot cannot consume the fan");
                messageTime=0;
                Press(Key.Key2);
                Verify(aim==fan && hand.Visible && !charging,"second hotkey still equips fan");
                Left(Screen(corner),true);
                step++;clock=0;break;
            case 4 when charge>=1f:
                // The proof clock counts frames, the charge real time: a hitch after a save makes them drift.
                Verify(clock>=.6f && clock<.95f,"full power after about 0.9 seconds");
                step=40;break;
            case 40 when clock>.97f:
                SnapshotView("02-second-hotkey");
                Left(Screen(corner),false);
                var longShot=shots.Single(s=>s.Item==fan);
                Verify(longShot.OnStone && NV.Distance(longShot.Pos,corner)<.001f,"long throw follows cursor after resume");
                Verify(shots.Count(s=>s.Item==fan)==1 && run.Inventory[fan]==0 && run.ItemSlot(2)==bouquet,
                    "fan released and third slot stable");
                // Equip immediately, before the previous hand animation finishes.
                Press(Key.Key3);
                Verify(aim==bouquet && hand.Visible,"third hotkey interrupts follow-through");
                Left(target,true);
                step=5;break;
            case 5 when charge>.20f:
                Left(target,false);
                Verify(shots.Count(s=>s.Item==fan)==1 && shots.Count(s=>s.Item==bouquet)==1 &&
                    run.Inventory.Sum()==0,"two simultaneous projectiles, each item spent once");
                ResumeFlights();
                int count=shots.Count;
                Press(Key.Key2);SlotClick(2);Left(target,true);Left(target,false);
                Verify(aim<0 && !charging && shots.Count==count && run.Inventory.Sum()==0,
                    "empty hotkeys and clicks cannot manufacture throws");
                step++;clock=0;break;
            case 6 when clock>.15f:
                Verify(shots.Any(s=>s.Item==bouquet && s.Time>0),"restored projectile advances");
                SnapshotView("03-resumed");
                step++;break;
            case 7 when shots.Any(s=>s.Item==fan && s.Time>=s.Duration):
                var landed=shots.Single(s=>s.Item==fan);
                Verify(landed.OnStone && NV.Distance(landed.Here,corner)<.15f,"fan touches down at the far side after save and resume");
                SnapshotView("04-landing");
                Verify(Forget(),"remove isolated throw input save");
                GD.Print("THROW INPUT OK");
                step++;GetTree().Quit();break;
        }
        Verify(clock<15,"throw input timeout at step "+step);
    }
}

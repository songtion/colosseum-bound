using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector2;
using NV = System.Numerics.Vector2;

public partial class Game : Node2D
{
	// Every drawing helper paints through this; desk papers point it at their own page.
	CanvasItem pen;
	Run run;
	bool seriesTrial;
	Battle match=>run.Match;
	Phase phase=>run.Phase;
	Camera3D cam;
	Stage arena;
	ArenaAudio sound;
	Font font;
	readonly Random random = new();
	readonly float[] cardPulse=new float[Run.MaxRack];
	float stakePulse;
	float now, messageTime, comboTime, resultTime, startTime, curtain;
	string message="";
	int speed=1, aim=-1;
	bool paused, help;
	V mouse;
	Fighter hover, pinnedFighter;
	Run.Payment recent;
	public override void _Ready()
	{
		pen=this;
		DisplayServer.WindowSetMinSize(new Vector2I(960,540));
		TextureFilter=TextureFilterEnum.LinearWithMipmaps;
		seals=GD.Load<Texture2D>("res://Art/Seals.png");
		oaths=GD.Load<Texture2D>("res://Art/Oaths.png");
		font=GD.Load<Font>("res://Art/Galmuri.ttf");
		InitScreen();
		AddChild(arena=new Stage());
		AddChild(cam=new Camera3D {Position=new(0,9.3f,23), Fov=29, Current=true});
		cam.LookAt(new Vector3(0,-1.42f,0));
		AddChild(sound=new ArenaAudio());
		InitActors();
		BuildRoyalBox();
		cam.AddChild(viewModel=new Node3D());viewModel.AddChild(hand=new SponsorHand());viewModel.AddChild(rack=new GiftRack(hand));
		GetWindow().FocusExited+=StopCharge;
		InitItemArt();InitTreasure();
		InitCheck();
		seriesTrial=!IsCheck || checkMode=="series";
		if(HeroModels.BakeAll()){ Visible=false; SetProcess(false); GetTree().Quit(); return; }
		if(InitLookBook() || InitHeroShot()) return;
		savePath=ProjectSettings.GlobalizePath(IsCheck
			? "user://smoke-test-"+checkName+".json"
			: seriesTrial?"user://series-trial-v1.json":"user://contract-v8.json");
		if(IsCheck && checkMode!="load")Forget();
		ShowTitle();
	}
	void Reset()
	{
		run=IsCheck ? (checkMode is "loan" or "cut" ? new Run(347) : ProofRun(17)) : new Run(random.Next());
		if(seriesTrial && (!IsCheck || checkMode=="series"))PrepareLegacy();
		BindRun();
	}
	void BindRun()
	{
		ResetAudienceSession();
		run.OnEvent=BattleFx;
		run.OnPayment=Receive;
		run.OnHazard=HazardFx;
		run.OnBeast=BeastFx;
		run.OnFrenzy=FrenzyFx;
		run.OnDebt=LogDebt;
		run.OnForfeit=ForfeitFx;
		run.OnBank=BankFx;
		run.OnTickets=TicketFx;
		run.OnDoom=DoomFx;
		StartDay();
	}
	void StartDay()
	{
		if(seriesTrial && !coopRun)run.UpgradeSolo(SeriesGoal);
		ClearPactPanels();
		ClearRewards();
		LeaveHall();
		paused=help=false;
		hover=lookTarget=pinnedFighter=dismissedPreview=null;
		ResetGaze();
		ResetCash();
		ResetCombatFx();
		ClearThrows();
		ResetShow();
		goodAim=goodCard=swapFrom=-1;
		arena.Visible=true;
		recent=null;
		effects.Clear(); coins.Clear();
		ResetCards(); stakePulse=0; ClearSettle(); PrepareCoopDay(); ResetViewers();
		comboTime=resultTime=startTime=messageTime=feedTime=0;
		foreach(var f in match.Fighters) actors[f.Kind].Reset(f);
		BeginEntry();
		// A restored fight can be paused before its first animation tick.
		TickRoyalBox(0);
		RefreshActors(0);
		curtain=.28f;
		OfferLoan();
	}
	void Say(string s) {message=s; messageTime=2;}
	void Receive(Run.Payment p)
	{
		LogPayment(p);
		// The closing count is staged on the result sheet instead.
		if(phase==Phase.Result){settle.Add(p);return;}
		// Keep a major payout readable even when a regular hit follows immediately.
		if(comboTime<=.7f || recent==null || p.Key is Run.StarterAward or "생존" ||
			(recent.Key!=Run.StarterAward && (recent.Mask==0 || p.Mask!=0)))
		{
			recent=p;
			comboTime=1.2f;
		}
		stakePulse=.46f;
		if(p.Mask!=0) TriggerCards(p);
		if(p.Combo!=null && p.Who!=null) ComboFx(p);
		if(p.Pending) potFlash=Math.Max(potFlash,.5f);
		sound.Play("gold",1+random.NextSingle()*.1f);
		if(p.Who!=null)
		{
			if(p.ActionName!=null)MarkReward(p);
			else Pop(p.Who,"+"+p.Gold+"G",Yellow,p.Mask==0?29:38,.9f,66);
			CashTrail(p.Who,p.Gold,p.ActionName!=null);
		}
		else Say(p.Key+"   +"+p.Gold+"G");
		Pour(p.Gold);
	}
	void Primary()
	{
		if(help) {help=false; return;}
		switch(phase)
		{
			case Phase.Betting:
				if(run.Bets.Count<1){ Say("검투사를 클릭해서 지목해 줘"); return; }
				if(!run.CanStartStake){Say("보험료가 모자라. 판돈을 낮춰 줘.");return;}
				hover=pinnedFighter=null; goodAim=goodCard=swapFrom=-1; FinishEntry(); LockAudience(); run.Start(); PrimeOpeningGift(); startTime=.85f; sound.Play("start"); OpeningCall(); break;
			case Phase.Fight:
				hover=pinnedFighter=null;
				if(aim>=0) {CancelAim();return;}
				paused=!paused; break;
			case Phase.Result:
				if(run.MoreBouts)
				{
					run.OpenShop();
					StartDay();sound.Play("select");return;
				}
				run.OpenShop(); sound.Play(phase==Phase.Won?"win":"shop"); arena.Visible=false; ClearThrows(); ResetCombatFx();
				foreach(var a in actors) a.Show(false);
				if(phase!=Phase.Won)EnterHall(); curtain=.28f; messageTime=0; break;
			case Phase.Shop:
				if(run.DeadlinePassed && run.Gold>=run.Due)
				{ Say("오늘이 기한이다. 책상에서 상환해야 한다."); return; }
				if(run.CanRenew && run.Remaining==0){OpenRenewal();return;}
				run.Advance();
				if(phase==Phase.Lost)BeginExecution();
				else if(phase==Phase.Betting){StartDay(); sound.Play("select");}
				break;
			case Phase.Lost: case Phase.Won: if(Executing || !FinishRecord())return; ShowTitle(); sound.Play("select"); break;
		}
	}
	void Cancel()
	{
		pinnedFighter=null;
		if(help){help=false;return;}
		if(aim>=0 || quickGift) {CancelAim();return;}
		if(CancelGood() || PocketDrop())return;
		if(phase==Phase.Betting && run.Bets.Count>0) {run.Undo();sound.Play("remove");}
		else if(phase==Phase.Fight) paused=!paused;
		else run.Cancel();
	}
	// Slots list the kinds of goods held, in catalogue order.
	void Supply(int slot)
	{
		if(phase==Phase.Betting){QueueSupply(slot);return;}
		if(phase!=Phase.Fight)return;
		if(!run.CanThrow){Say(run.ThrowBlock);return;}
		int i=run.ItemSlot(slot);
		if(i<0){Say($"{slot+1}번 칸이 비어 있어.");return;}
		if(i==22 && match.Royal==3){Say("황제 전용 우리 · 열쇠는 다음 경기에 쓸 수 있어.");return;}
		paused=false;
		if(aim==i){if(quickGift)quickGift=false;else CancelAim();return;}
		ReadyThrow(i);
	}
	public override void _Input(InputEvent ev)
	{
		HandlePlayInput(ev);
		if(ev is InputEventKey {Pressed:true,Echo:false} or InputEventMouseButton)
		{
			if(Active)SaveNow();
			else if(!title)AutoSave(0);
		}
	}
	void HandlePlayInput(InputEvent ev)
	{
		if(VaultInput(ev))return;
		if(HandleSideVotes(ev))return;
		if(!title && !pauseMenu && RoyalIntro && !loanNote && !BottleModal && !help && !viewerPanel)return;
		if(Executing)
		{
			if(ev is InputEventKey {Pressed:true,Echo:false} exit &&
				exit.Keycode is Key.Space or Key.Enter or Key.Escape && deathClock>.5f)SkipExecution();
			return;
		}
		if(PactModal && PactInput(ev))return;
		if(BottleInput(ev))return;
		if(HandleViewerInput(ev))
		{
			if(ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left})pinnedFighter=null;
			return;
		}
		if(HandleNavigation(ev) || run==null)return;
		if(phase==Phase.Result && RecapInput(ev))return;
		if(phase==Phase.Shop && HallInput(ev))return;
		if(ev is InputEventKey {Pressed:true,Echo:false} k)
		{
			switch(k.Keycode)
			{
				case Key.Space: case Key.Enter: if(Settling && resultTime>.6f)SkipSettle(); else if(phase is Phase.Betting or Phase.Fight or Phase.Result)Primary();break;
				case Key.Up: case Key.Down: if(phase==Phase.Betting && !help) StakeWheel(k.Keycode==Key.Up?1:-1);break;
				case Key.Key1: case Key.Key2: case Key.Key3: case Key.Key4: case Key.Key5: case Key.Key6:
					if(!help) Supply((int)k.Keycode-(int)Key.Key1);break;
			}
		}
		if(ev is InputEventMouseMotion motion)
		{
			if(slotDrag && (motion.ButtonMask & MouseButtonMask.Left)!=0 && OnPitch(motion.Position) && !OverGift(motion.Position))DragOntoPitch(motion.Position);
			else if(charging)TrackAim(motion.Position);
		}
		if(ev is not InputEventMouseButton mb)return;
		mouse=mb.Position;
		if(mb.Pressed && phase==Phase.Betting && !help && !title && !pauseMenu && !PactModal &&
			mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
		{ StakeWheel(mb.ButtonIndex==MouseButton.WheelUp?1:-1);return; }
		if(mb.ButtonIndex==MouseButton.Right && mb.Pressed) {Cancel();return;}
		if(mb.ButtonIndex!=MouseButton.Left)return;
		if(mb.Pressed) Click();
		else
		{
			// A quick flick can release over the arena before any motion event arrives there.
			if(slotDrag && OnPitch(mouse) && !OverGift(mouse))DragOntoPitch(mouse);
			EndSlotDrag();
			if(!help && aim>=0 && charging)ReleaseThrow();
		}
	}
	void Click()
	{
		if(title||pauseMenu){ MenuClick();return; }
		if(help) {help=false;return;}
		if(PactModal){PactClick();return;}
		if(pinnedFighter!=null)
		{
			// The panel covers part of the arena. Never bet on a hidden fighter.
			if(InspectRect(pinnedFighter).HasPoint(mouse))
			{
				if(InspectClose(pinnedFighter).HasPoint(mouse))CloseInspection();
				return;
			}
			pinnedFighter=null;
		}
		if(arena.Visible && MenuButton.HasPoint(mouse)){EnterPause();return;}
		if(phase is Phase.Lost or Phase.Won)
		{
			if(phase==Phase.Lost && RetryClick())return;
			if(phase==Phase.Won && run.Series && WinVault.HasPoint(mouse)){OpenVault(run.ContractCount-5);return;}
			if((phase==Phase.Lost?DeathMenu:EndBtn).HasPoint(mouse)) Primary();
			return;
		}
		if(phase==Phase.Shop){HallClick();return;}
		if(phase==Phase.Result) {if(ViewerResultClick() || RecapClick())return; if(MainBtn.HasPoint(mouse))Primary(); else if(Settling)SkipSettle(); return;}
		if(MainBtn.HasPoint(mouse)){Primary();return;}
		if(phase==Phase.Betting)
		{
			if(OpeningClick() || TabClick() || PocketClick())return;
			for(int i=0;i<HotSlots;i++)if(SupplyBtn(i).HasPoint(mouse)){QueueSupply(i);return;}
			if(goodAim>=0 && CardPick())return;
			if(goodAim<0 && CardSwapClick())return;
			if(StakeClick())return;
			var f=UnderPointer();
			if(f==null)return;
			if(run.Bets.Contains(f)) {run.Undo();CloseInspection();sound.Play("remove");}
			else
			{
				pinnedFighter=f;
				if(run.BetBlock(f) is {} why){Say(why);sound.Play("remove");}
				else{run.Bet(f);sound.Play("select");}
			}
		}
		else if(phase==Phase.Fight)
		{
			if(TabClick())return;
			for(int i=0;i<HotSlots;i++) if(SupplyBtn(i).HasPoint(mouse))
			{
				GrabSlot(i);
				return;
			}
			if(paused && aim<0)pinnedFighter=UnderPointer();
			else if((aim>=0 || quickGift) && OnPitch(mouse))StartCharge();
		}
	}
	public override void _Process(double delta)
	{
		if(frameLog) LogFrames(delta);
		if(lookBook!=null){ StepLookBook(); return; }
		if(heroShot!=null){ StepHeroShot(); return; }
		float dt=Math.Min(.0667f,(float)delta);
		now+=dt;
		if(!IsCheck) mouse=GetGlobalMousePosition();
		curtain-=dt;
		messageTime-=dt;
		ticketAge+=dt;
		if(vaultOpen){VaultCamera(dt);AutoSave(dt);UpdateCheck();QueueRedraw();return;}
		TickSideVotes(dt);
		if(title || pauseMenu)
		{
			if(title)TitleCamera();
			UpdateCheck();
			QueueRedraw();return;
		}
		if(phase==Phase.Lost)TickExecution(dt);
		if(arena.Visible && !help && !paused)
		{
			TickRewards(dt);
			TickShow(dt);
			TickEntry(dt);
			TickViewers(dt);
			MoveGaze(dt);
			TickRoyalBox(dt);
			// Charging follows the hold duration even when the simulation caps a slow frame.
			UpdateHand((float)delta);
		}
		TickRack(dt);TickStock(dt);
		float motion=dt;
		if(!help && !paused)
		{
			TickCards(dt);
			stakePulse-=dt;
			comboTime-=dt;feedTime-=dt;
			startTime-=dt;
			if(phase==Phase.Shop && !loanNote && !SideVotePending) WalkHall(dt);
			ultTime-=dt;
			// The opening title is cosmetic. Flight, arm motion and the host clock all start together.
			if(phase==Phase.Fight && (!CoopLive || fightGo))
			{
				float remain=dt*speed*ImpactRate;
				if(CoopLive && match.CurrentTick<match.TickLimit-90)remain+=1/60f;
				motion=remain;
				while(remain>.00001f && phase==Phase.Fight)
				{
					float step=Math.Min(.016667f,remain);
					UpdateShots(step);
					run.Step(step);
					remain-=step;
				}
				if(phase==Phase.Result){FinishThrows();ScoreAudience();ClearThrows();sound.Play("crowd");}
			}
			if(phase==Phase.Result){resultTime+=dt;TickSettle(dt);}
			if(arena.Visible)
			{
				if(phase==Phase.Result)motion=dt*ImpactRate;
				RefreshActors(motion);
				TickCombatFx(motion);
				TickFx(dt);
			}
			TickCoins(dt);
		}
		UpdateInspection();
		if(loanNote && !title && !pauseMenu && !help)TickLoan(dt);
		TickCash(dt);
		AutoSave(dt);
		UpdateCheck();
		QueueRedraw();
	}
	public override void _Draw()
	{
		if(vaultOpen){DrawVault();return;}
		DrawSpotlight();
		if(title || pauseMenu)DrawMenu();
		else if(arena.Visible)
		{
			if(RoyalShot){DrawRoyalOrder();return;}
			DrawRoyalFloor();
			DrawField();
			DrawDrops();
			DrawCabinet();
			DrawTop();
			DrawStrip();
			if(phase==Phase.Fight)DrawDelivery();
			DrawHype();
			DrawDayEffects();
			DrawSideStatus();
			DrawStreamBoard();
			DrawCall();
			if(phase==Phase.Fight && ultTime>0) DrawUltimate();
			DrawSeals();
			if(hover!=null)Inspect(hover);
			DrawSealTip();
			if(phase==Phase.Result && resultTime>.6f) DrawResult();
			if(phase==Phase.Fight && paused && hover==null) Banner("일시 정지",White);
			if(startTime>.25f && !ThrowView && (!CoopLive || fightGo)) DrawOpening();
			if(phase is Phase.Betting or Phase.Fight)DrawDrunk();
			DrawItemFlash();
		}
		else
		{
			if(loanNote)DrawLoan();
			else if(phase==Phase.Shop)DrawHall();
			else DrawEnding();
		}
		if(!title && !pauseMenu && phase!=Phase.Lost)DrawCash();
		// The pouch's own things sit in front of every coin, falling or flying.
		if(PouchFront)
		{
			if(run.OpeningChoice)DrawOpeningGift();
			else {if(!QuickBar)DrawPouchItems();DrawPocket();}
			if(QuickBar)DrawGifts();
		}
		if(messageTime>0 && !DeskLive && !(arena.Visible && phase==Phase.Result && resultTime>.6f)){Box(new(480,85,640,48),Ink,Bronze);Text(message,800,109,21,Yellow);}
		if(ShowCardTips) DrawCardTip();
		if(viewerPanel && !pauseMenu && !title)DrawViewerPanel();
		if(PactModal)
		{
			// At the desk the papers are already lying in the room.
			if(creditOffer!=null)DrawCredit();
			else if(DeskLive){}
			else if(desk!=Desk.None)DrawDesk();
			else if(loanNote){}
			else DrawRenewal();
		}
		if(BottleModal)DrawBottleTable();
		if(help) DrawHelp();
		DrawSideVotes();
		if(curtain>0)pen.DrawRect(new(0,0,1600,900),new Color(0.025f,.01f,.025f,curtain/.28f));
	}
}

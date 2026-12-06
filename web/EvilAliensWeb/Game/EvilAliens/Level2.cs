using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;

namespace EvilAliens;

internal class Level2 : GameScene
{
	private const int InitialLives = 7;

	private SoundEffectInstance bees;

	private Floor floor;

	private SpiderBoss preloadBoss;

	// The SHIPPED flatten driver for the background fog spiders (card 9c92962e): one render-target
	// round trip for the whole swarm per frame instead of one per spider (~1 GL call total vs
	// +1.97 per spider, measured on the pinned bench). Null only under the ?flyspiderflatten=per|0
	// A/B overrides. Owned exactly like `floor`: built with the level, added in Initialize,
	// removed on finish.
	private FlyingSpiderSwarm flyingSpiderSwarm;

	// ?flyspidercount= bench parameters, latched by PopulateFlyingSpidersOnly for the deferred
	// spawnFlyingSpiderBench beat to read. Debug-only; both are inert on a normal boot.
	private bool benchBackground;

	private int benchCount;

	public Level2(Game game)
		: base(game, Levels.Level2)
	{
		base.OnFinished += Level2_OnFinished;
		base.OnReset += Level2_OnReset;
		spawnType = PlayerSpawnType.West;
		floor = new Floor(base.Game);
		if (EvilAliensWeb.Compat.DebugFlags.FlySpiderFlatten
			== EvilAliensWeb.Compat.DebugFlags.FlySpiderFlattenMode.Swarm)
		{
			flyingSpiderSwarm = new FlyingSpiderSwarm(base.Game);
		}
	}

	private void Level2_OnFinished(object sender, FinishedArgs args)
	{
		Collection.Remove((GameComponent)(object)floor);
		if (flyingSpiderSwarm != null)
		{
			Collection.Remove((GameComponent)(object)flyingSpiderSwarm);
		}
	}

	public override void Initialize()
	{
		setPresence((GamerPresenceMode)13);
		base.SoundManager.PlayMusic(Songs.Level2);
		Collection.Add((GameComponent)(object)floor);
		if (flyingSpiderSwarm != null)
		{
			Collection.Add((GameComponent)(object)flyingSpiderSwarm);
		}
		Background.SetMars();
		base.Initialize();
		ApplyDifficultyPolicy();
		Settings.GetInstance().UnlockDifficulty();
		if (EvilAliensWeb.Compat.DebugFlags.Win)
		{
			Settings.GetInstance().CurrentDifficulty = Settings.DifficultyLevel.Hard;
			System.Console.WriteLine("[trace] Level2 DEBUG ?win: forced difficulty=Hard");
		}
		base.spawnPlayerNormally = true;
	}

	protected override void PreloadGraphicalContent()
	{
		base.PreloadGraphicalContent();
		ContentManager contentManager = ServiceHelper.Get<IContentManagerService>().ContentManager;
		contentManager.Load<Texture2D>("GFX/Sprites/braingoo");
		contentManager.Load<Texture2D>("GFX/Sprites/lazermiddle");
		contentManager.Load<Texture2D>("GFX/Sprites/ufosheet");
		contentManager.Load<Texture2D>("GFX/Sprites/blooddrop_green");
		contentManager.Load<Texture2D>("GFX/Sprites/spider_sheet2");
		contentManager.Load<Texture2D>("GFX/Sprites/spiderdebris1");
		contentManager.Load<Texture2D>("GFX/Sprites/spiderdebris2");
		contentManager.Load<Texture2D>("GFX/Sprites/spiderdebris3");
		contentManager.Load<Texture2D>("GFX/Sprites/spiderjump");
		contentManager.Load<Texture2D>("GFX/Sprites/ufometpootjes");
		contentManager.Load<Texture2D>("GFX/Sprites/wing1");
		contentManager.Load<Texture2D>("GFX/Sprites/shadow");
		contentManager.Load<Texture2D>("GFX/Sprites/mediumship");
		contentManager.Load<Texture2D>("GFX/Sprites/mothershipA");
		contentManager.Load<Texture2D>("GFX/Sprites/mothershipB");
		contentManager.Load<Texture2D>("GFX/Sprites/smallship");
		contentManager.Load<Texture2D>("GFX/Sprites/Smallship_landed");
		contentManager.Load<Texture2D>("GFX/Sprites/Mediumship_landed");
		contentManager.Load<Texture2D>("GFX/Sprites/Mothership_landed");
		contentManager.Load<Texture2D>("GFX/Spider/spiderfly");
		contentManager.Load<Texture2D>("GFX/Spider/spiderjump");
		contentManager.Load<Texture2D>("GFX/Spider/spiderland");
		contentManager.Load<Texture2D>("GFX/Spider/spiderstand");
		preloadBoss = SpiderBoss.NewSpiderBoss(Collection, base.Game);
		preloadBoss.Setup(intro: false);
		preloadBoss.SetupPreload();
		Collection.Add((GameComponent)(object)preloadBoss);
	}

	public override void Update(GameTime gameTime)
	{
		if (preloadBoss != null)
		{
			Collection.Remove((GameComponent)(object)preloadBoss);
			preloadBoss = null;
		}
		base.Update(gameTime);
	}

	public override void OnComponentRemoved(GameComponentCollectionEventArgs e)
	{
		base.OnComponentRemoved(e);
		if (e.GameComponent == this)
		{
			base.SoundManager.Stop(bees);
		}
	}

	private void Level2_OnReset()
	{
		base.SoundManager.Stop(bees);
	}

	protected override void PopulateEventList()
	{
		if (EvilAliensWeb.Compat.DebugFlags.Win)
		{
			// DEBUG repro (?win): skip the whole level and run ONLY the ending unlock
			// sequence -> Victory, mirroring the real tail below, so the Hard ending
			// handoff can be reproduced in seconds instead of a full playthrough.
			UnlockEvent ue = new UnlockEvent(base.Game, "Base Pressure", Unlockables.Items.OwnLevel, AnimatedMessage.UnlockType.challenge, level);
			eventList.AddEvent(ue, halting: true);
			eventList.AddHalt();
			ue = new UnlockEvent(base.Game, "Turbo", Unlockables.Items.Turbo, AnimatedMessage.UnlockType.cheat, level);
			eventList.AddEvent(ue, halting: true);
			eventList.AddHalt();
			ue = new UnlockEvent(base.Game, "Next Mission!", Unlockables.Items.Level3, AnimatedMessage.UnlockType.level, level);
			eventList.AddEvent(ue, halting: true);
			eventList.AddHalt();
			ue = new UnlockEvent(base.Game, "Insane Difficulty", Unlockables.Items.InsaneDifficulty, AnimatedMessage.UnlockType.difficulty, level);
			eventList.AddEvent(ue, halting: true);
			eventList.AddHalt();
			ue.OnFinished += Victory;
			return;
		}
		if (EvilAliensWeb.Compat.DebugFlags.SpiderBoss)
		{
			// DEBUG (?spiderboss): skip the whole level and drop straight into the spider-boss
			// fight, so the helper-mothership assist can be watched in seconds. Mirrors the real
			// boss block below (spawn + linked UFO/bonus spawners + halt), then Victory.
			PopulateSpiderBossOnly();
			return;
		}
		if (EvilAliensWeb.Compat.DebugFlags.MarsBoss)
		{
			// DEBUG (?marsboss): skip the whole level and drop straight into the twin-mothership
			// (MarsBoss) fight -- mirrors the real MarsBoss block below, then Victory.
			PopulateMarsBossOnly();
			return;
		}
		if (EvilAliensWeb.Compat.DebugFlags.Spiders)
		{
			// DEBUG (?spiders): skip the level and run a continuous pure-spider GROUND wave so the
			// animation-driven jump can be watched + dialed in REAL play. Pair the ?spiderjumpframe=/
			// ?spiderjumpx=/?spiderlandframe=/?spidershadow* knobs to tune, then bake the values.
			PopulateSpidersOnly();
			return;
		}
		if (EvilAliensWeb.Compat.DebugFlags.FlySpiders)
		{
			// DEBUG (?flyspiders): skip the level and run a dense continuous FLYING-spider swarm.
			// Built for the frame profiler (card 22e655b5): the background variant is the only
			// user of SpriteBatchWrapper.BeginGroupFlatten/EndGroupFlatten -- a group render
			// target round trip -- so "is the group flatten expensive?" needs the swarm on screen
			// and steady, which the real level only reaches minutes in. ?flyspiders=fg runs the
			// FOREGROUND variant instead (identical sprites, NO flatten).
			// ?flyspiders=fg is NOT the flatten A/B, whatever it looks like (card 9c92962e): the
			// two variants differ in SIX things (flatten, Collides, Speed, scale, alpha,
			// DrawOrder) and the streamed populations were never equalised, so most of the gap it
			// showed was population. The honest rig is ?flyspidercount=<N> (a pinned bench, below)
			// with ?flyspiderflatten=per|0|swarm, which varies ONLY the flatten.
			PopulateFlyingSpidersOnly();
			return;
		}
		WaitEvent waitEvent = Wait(0.1f);
		waitEvent.OnFinished += resetlives;
		StationaryWave(8f, 3f, 100f, 0f, 0f, 0f);
		Wait(2f);
		UfoWave(3f, 0f);
		Wait(2f);
		StationaryWave(4f, 2f, 100f, 0f, 0f, 0f);
		Wait(2f);
		UfoWave(4.2f, 0f);
		Wait(2f);
		StationaryWave(4f, 2f, 100f, 0f, 0f, 0f);
		Wait(2f);
		UfoWave(4.2f, 0.8f);
		Wait(2f);
		StationaryWave(4f, 2f, 100f, 0f, 0f, 0f);
		Wait(2f);
		UfoWave(4.2f, 1.8f);
		Wait(2f);
		StationaryWave(4f, 2f, 100f, 0f, 0f, 0f);
		Wait(2f);
		UfoWave(4.2f, 3.5f);
		Wait(6f);
		MessageEvent messageEvent = new MessageEvent(base.Game);
		eventList.AddEvent(messageEvent, halting: false);
		UfoSpawner ufoSpawner = new UfoSpawner(base.Game, 0f, 0.5f, big: false);
		ufoSpawner.SetupMars();
		eventList.AddEvent(ufoSpawner, halting: false);
		eventList.SetLastEventAsCheckPoint();
		WaitEvent marsWaveGate = new WaitEvent(base.Game, 0.1f);
		marsWaveGate.LinkWith(ufoSpawner);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 0.5f, big: false);
		ufoSpawner.SetupMars();
		ufoSpawner.SetupFastEntry();
		marsWaveGate.LinkWith(ufoSpawner);
		eventList.AddEvent(ufoSpawner, halting: false);
		BonusSpawner bonusSpawner = new BonusSpawner(base.Game, 0f, 0.1f, randomly: true);
		bonusSpawner.SetMars();
		eventList.AddEvent(bonusSpawner, halting: false);
		marsWaveGate.LinkWith(bonusSpawner);
		StationaryWave(4f, 3f, 96f, 4f, 0f, 0f);
		Wait(4f);
		StationaryWave(1f, 3f, 0f, 1f, 0f, 0f);
		Wait(3f);
		StationaryWave(1f, 3f, 0f, 1f, 0f, 0f);
		messageEvent = new MessageEvent(base.Game, "Warning!", SoundManager.Texts.Warning);
		messageEvent.SetupAsWarning((float)Math.PI / 8f);
		eventList.AddEvent(messageEvent, halting: true);
		eventList.AddHalt();
		waitEvent = new WaitEvent(base.Game, 3f);
		eventList.AddEvent(waitEvent, halting: false);
		waitEvent.OnFinished += spawnStationaryBoss;
		Wait(5f);
		StationaryWave(1f, 6f, 1f, 1f, 0f, 0f);
		Wait(4f);
		StationaryWave(1f, 3f, 0f, 1f, 0f, 0f);
		Wait(3f);
		StationaryWave(1f, 3f, 0f, 1f, 0f, 0f);
		messageEvent = new MessageEvent(base.Game, "Warning!", SoundManager.Texts.Warning);
		messageEvent.SetupAsWarning((float)Math.PI / 8f);
		eventList.AddEvent(messageEvent, halting: true);
		eventList.AddHalt();
		waitEvent = new WaitEvent(base.Game, 3f);
		eventList.AddEvent(waitEvent, halting: false);
		waitEvent.OnFinished += spawnStationaryBoss;
		StationaryWave(1f, 3f, 0f, 1f, 0f, 0f);
		Wait(3f);
		StationaryWave(1f, 6f, 1f, 1f, 0f, 0f);
		eventList.AddEvent(marsWaveGate, halting: false);
		waitEvent = new WaitEvent(base.Game, 10f);
		eventList.AddEvent(waitEvent, halting: true);
		waitEvent.OnFinished += slowdown;
		eventList.AddHalt();
		messageEvent = new MessageEvent(base.Game);
		eventList.AddEvent(messageEvent, halting: false);
		ufoSpawner = new UfoSpawner(base.Game, 25f, 2.1f, big: false);
		ufoSpawner.SetupMarsWest();
		eventList.AddEvent(ufoSpawner, halting: false);
		eventList.SetLastEventAsCheckPoint();
		ufoSpawner = new UfoSpawner(base.Game, 25f, 0.15f, big: true);
		ufoSpawner.SetupMarsWest();
		eventList.AddEvent(ufoSpawner, halting: false);
		bonusSpawner = new BonusSpawner(base.Game, 25f, 0.2f, randomly: true);
		eventList.AddEvent(bonusSpawner, halting: false);
		Wait(5f);
		StationaryWave(20f, 0.5f, 0f, 0f, 0f, 1f);
		waitEvent = new WaitEvent(base.Game, 6f);
		eventList.AddEvent(waitEvent, halting: true);
		waitEvent.OnFinished += speedup;
		eventList.AddHalt();
		messageEvent = new MessageEvent(base.Game);
		eventList.AddEvent(messageEvent, halting: false);
		waitEvent = new WaitEvent(base.Game, 2f);
		eventList.AddEvent(waitEvent, halting: true);
		eventList.AddHalt();
		eventList.SetLastEventAsCheckPoint();
		messageEvent = new MessageEvent(base.Game, "Warning!", SoundManager.Texts.Warning);
		messageEvent.SetupAsWarning((float)Math.PI / 8f);
		eventList.AddEvent(messageEvent, halting: true);
		eventList.AddHalt();
		MarsBossSpawner marsBossSpawner = new MarsBossSpawner(base.Game);
		Wait(3f);
		StationarySpawner stationarySpawner = new StationarySpawner(base.Game, 560f, 0f, 0.8f);
		stationarySpawner.SetChances(0f, 0f, 0f, 1f);
		marsBossSpawner.LinkWith(stationarySpawner);
		eventList.AddEvent(stationarySpawner, halting: false);
		Wait(5f);
		messageEvent = new MessageEvent(base.Game, "Warning!", SoundManager.Texts.Warning);
		messageEvent.SetupAsWarning(3.7699115f);
		eventList.AddEvent(messageEvent, halting: false);
		waitEvent = new WaitEvent(base.Game, 3f);
		eventList.AddEvent(waitEvent, halting: true);
		eventList.AddHalt();
		bonusSpawner = new BonusSpawner(base.Game, 0f, 0.2f, randomly: true);
		bonusSpawner.SetMars();
		marsBossSpawner.LinkWith(bonusSpawner);
		eventList.AddEvent(bonusSpawner, halting: false);
		eventList.AddEvent(marsBossSpawner, halting: true);
		eventList.AddHalt();
		Wait(6.5f);
		messageEvent = new MessageEvent(base.Game);
		eventList.AddEvent(messageEvent);
		Wait(5f);
		UnlockEvent unlockEvent = new UnlockEvent(base.Game, "Paratroopers", Unlockables.Items.Paratrooper, AnimatedMessage.UnlockType.challenge, level);
		eventList.AddEvent(unlockEvent);
		eventList.AddHalt();
		waitEvent = new WaitEvent(base.Game, 0.1f);
		eventList.AddEvent(waitEvent, halting: true);
		waitEvent.OnFinished += slowDownBasedOnDifficulty;
		eventList.AddHalt();
		Wait(2f);
		WaitEvent beesWait = Wait(0.1f);
		beesWait.OnFinished += beesSoundOn;
		eventList.SetLastEventAsCheckPoint();
		FlyingSpiderEvent backgroundSpiderEvent = new FlyingSpiderEvent(base.Game, 0f, 5.5f, isbackground: true);
		eventList.AddEvent(backgroundSpiderEvent, halting: false);
		Wait(4f);
		FlyingSpiderEvent foregroundSpiderEvent = new FlyingSpiderEvent(base.Game, 0f, 2f, isbackground: false);
		eventList.AddEvent(foregroundSpiderEvent, halting: false);
		Wait(2.5f);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 1.6f, big: false);
		ufoSpawner.SetupMarsWest();
		eventList.AddEvent(ufoSpawner, halting: false);
		bonusSpawner = new BonusSpawner(base.Game, 0f, 0.2f, randomly: false);
		eventList.AddEvent(bonusSpawner, halting: false);
		Wait(25f);
		SweepUFOSpawner sweepUFOSpawner = new SweepUFOSpawner(base.Game, 35f, 0.13f);
		eventList.AddEvent(sweepUFOSpawner, halting: true);
		sweepUFOSpawner.LinkWith(bonusSpawner);
		sweepUFOSpawner.LinkWith(ufoSpawner);
		sweepUFOSpawner.LinkWith(foregroundSpiderEvent);
		eventList.AddHalt();
		Wait(1f);
		messageEvent = new MessageEvent(base.Game);
		eventList.AddEvent(messageEvent);
		beesWait = Wait(5f);
		beesWait.LinkWith(backgroundSpiderEvent);
		eventList.SetLastEventAsCheckPoint();
		messageEvent = new MessageEvent(base.Game, "Danger!", SoundManager.Texts.Danger);
		eventList.AddEvent(messageEvent);
		messageEvent.SetupAsWarning(0f);
		waitEvent = Wait(4f);
		waitEvent.OnFinished += beesSoundOff;
		waitEvent.OnFinished += halt;
		SpiderBossEvent spiderBossEvent = new SpiderBossEvent(base.Game);
		eventList.AddEvent(spiderBossEvent, halting: false);
		Wait(8f);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 2f, big: false);
		eventList.AddEvent(ufoSpawner, halting: false);
		spiderBossEvent.LinkWith(ufoSpawner);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 0.2f, big: true);
		eventList.AddEvent(ufoSpawner, halting: false);
		spiderBossEvent.LinkWith(ufoSpawner);
		bonusSpawner = new BonusSpawner(base.Game, 0f, 0.08f, randomly: false);
		eventList.AddEvent(bonusSpawner, halting: false);
		spiderBossEvent.LinkWith(bonusSpawner);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 0.15f, big: true);
		eventList.AddEvent(ufoSpawner, halting: true);
		ufoSpawner.DoNotScale();
		spiderBossEvent.LinkWith(ufoSpawner);
		eventList.AddHalt();
		waitEvent = Wait(5f);
		waitEvent.OnFinished += speedup;
		waitEvent.OnFinished += invuln;
		Wait(2f);
		unlockEvent = new UnlockEvent(base.Game, "Base Pressure", Unlockables.Items.OwnLevel, AnimatedMessage.UnlockType.challenge, level);
		eventList.AddEvent(unlockEvent, halting: true);
		eventList.AddHalt();
		unlockEvent = new UnlockEvent(base.Game, "Turbo", Unlockables.Items.Turbo, AnimatedMessage.UnlockType.cheat, level);
		eventList.AddEvent(unlockEvent, halting: true);
		eventList.AddHalt();
		unlockEvent = new UnlockEvent(base.Game, "Next Mission!", Unlockables.Items.Level3, AnimatedMessage.UnlockType.level, level);
		eventList.AddEvent(unlockEvent, halting: true);
		eventList.AddHalt();
		unlockEvent = new UnlockEvent(base.Game, "Insane Difficulty", Unlockables.Items.InsaneDifficulty, AnimatedMessage.UnlockType.difficulty, level);
		eventList.AddEvent(unlockEvent, halting: true);
		eventList.AddHalt();
		unlockEvent.OnFinished += Victory;
	}

	private void PopulateMarsBossOnly()
	{
		WaitEvent waitEvent = Wait(0.1f);
		waitEvent.OnFinished += resetlives;
		waitEvent = Wait(0.1f);
		waitEvent.OnFinished += halt;
		// The twin motherships + their linked support spawners (mirrors the real MarsBoss block).
		MarsBossSpawner marsBossSpawner = new MarsBossSpawner(base.Game);
		StationarySpawner stationarySpawner = new StationarySpawner(base.Game, 560f, 0f, 0.8f);
		stationarySpawner.SetChances(0f, 0f, 0f, 1f);
		marsBossSpawner.LinkWith(stationarySpawner);
		eventList.AddEvent(stationarySpawner, halting: false);
		BonusSpawner bonusSpawner = new BonusSpawner(base.Game, 0f, 0.2f, randomly: true);
		bonusSpawner.SetMars();
		marsBossSpawner.LinkWith(bonusSpawner);
		eventList.AddEvent(bonusSpawner, halting: false);
		eventList.AddEvent(marsBossSpawner, halting: true);
		eventList.AddHalt();
		Wait(2f);
		UnlockEvent victoryEvent = new UnlockEvent(base.Game, "Next Mission!", Unlockables.Items.Level3, AnimatedMessage.UnlockType.level, level);
		eventList.AddEvent(victoryEvent, halting: true);
		eventList.AddHalt();
		victoryEvent.OnFinished += Victory;
	}

	private void PopulateSpiderBossOnly()
	{
		WaitEvent waitEvent = Wait(0.1f);
		waitEvent.OnFinished += resetlives;
		waitEvent = Wait(0.1f);
		waitEvent.OnFinished += halt;
		SpiderBossEvent spiderBossEvent = new SpiderBossEvent(base.Game);
		eventList.AddEvent(spiderBossEvent, halting: false);
		Wait(2f);
		UfoSpawner ufoSpawner = new UfoSpawner(base.Game, 0f, 2f, big: false);
		eventList.AddEvent(ufoSpawner, halting: false);
		spiderBossEvent.LinkWith(ufoSpawner);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 0.2f, big: true);
		eventList.AddEvent(ufoSpawner, halting: false);
		spiderBossEvent.LinkWith(ufoSpawner);
		BonusSpawner bonusSpawner = new BonusSpawner(base.Game, 0f, 0.08f, randomly: false);
		eventList.AddEvent(bonusSpawner, halting: false);
		spiderBossEvent.LinkWith(bonusSpawner);
		ufoSpawner = new UfoSpawner(base.Game, 0f, 0.15f, big: true);
		eventList.AddEvent(ufoSpawner, halting: true);
		ufoSpawner.DoNotScale();
		spiderBossEvent.LinkWith(ufoSpawner);
		eventList.AddHalt();
		Wait(2f);
		UnlockEvent victoryEvent = new UnlockEvent(base.Game, "Next Mission!", Unlockables.Items.Level3, AnimatedMessage.UnlockType.level, level);
		eventList.AddEvent(victoryEvent, halting: true);
		eventList.AddHalt();
		victoryEvent.OnFinished += Victory;
	}

	private void PopulateSpidersOnly()
	{
		WaitEvent waitEvent = Wait(0.1f);
		waitEvent.OnFinished += resetlives;
		waitEvent = Wait(0.1f);
		// Set the mars ground scroll to the level's spider-wave pace (~-0.18 px/ms) so spiders cross
		// at a watchable speed and the count-back entry-frame preset uses a realistic scroll.
		waitEvent.OnFinished += slowdown;
		// A long, frequent, non-halting pure-spider wave -- effectively endless for testing.
		StationarySpawner stationarySpawner = new StationarySpawner(base.Game, 560f, 600f, 1.5f);
		stationarySpawner.SetChances(0f, 0f, 0f, 1f);
		eventList.AddEvent(stationarySpawner, halting: false);
	}

	// ?flyspiders — a dense, endless flying-spider swarm for profiling (see the call site).
	// Rate 5.5/s is the level's own background wave rate; the swarm builds to a steady on-screen
	// population in a few seconds and stays there, which is what a rolling frame-time window needs.
	//
	// ?flyspidercount=<N> swaps the stream for a PINNED bench of exactly N spiders (card
	// 9c92962e). The streamed population is only steady on average — background spiders never
	// die to the player and cross ~22% slower than foreground ones, so the two variants settle at
	// different counts, which is what made the first background-vs-foreground numbers a population
	// comparison rather than a flatten one. The bench removes the variable entirely.
	private void PopulateFlyingSpidersOnly()
	{
		WaitEvent waitEvent = Wait(0.1f);
		waitEvent.OnFinished += resetlives;
		waitEvent = Wait(0.1f);
		waitEvent.OnFinished += slowdown;
		bool background = !EvilAliensWeb.Compat.DebugFlags.FlySpidersForeground;
		int? pinned = EvilAliensWeb.Compat.DebugFlags.FlySpiderCount;
		if (pinned.HasValue)
		{
			waitEvent = Wait(0.1f);
			benchBackground = background;
			benchCount = pinned.Value;
			waitEvent.OnFinished += spawnFlyingSpiderBench;
			return;
		}
		FlyingSpiderEvent swarm = new FlyingSpiderEvent(base.Game, 0f, 5.5f, isbackground: background);
		eventList.AddEvent(swarm, halting: false);
	}

	// One-shot bench spawn for ?flyspidercount=. Deliberately fired from a WaitEvent rather than
	// straight out of PopulateEventList: the spiders read oracle.BackgroundSpeed in Initialize, and
	// the `slowdown` beat above has to have run first for that to be the level's real pace.
	private void spawnFlyingSpiderBench(GameEvent sender)
	{
		bool posePinned = true;
		for (int i = 0; i < benchCount; i++)
		{
			FlyingSpider spider = FlyingSpider.NewFlyingSpider(Collection, base.Game);
			spider.Setup(benchBackground);
			spider.SetupBench(i, benchCount);
			Collection.Add((GameComponent)(object)spider);
			// ComponentBin.Add runs Initialize synchronously, so the pose is already resolved.
			posePinned &= spider.PoseIsPinned;
		}
		// `pose=` is asserted by tools/headless/probes/flyspider_bench.txt. Every measurement in
		// web/EvilAliensWeb/docs/enemies.md's flying-spider bullet is a diff between two bench captures, which
		// is only meaningful while the pose really is pinned -- and a spider that started rolling
		// its flap phase again would change no console output and no behaviour, only quietly make
		// every future capture pair incomparable. So the rig states its own precondition.
		System.Console.WriteLine("[flyspiders] bench: " + benchCount + " "
			+ (benchBackground ? "background" : "foreground") + " spiders pinned, flatten="
			+ EvilAliensWeb.Compat.DebugFlags.FlySpiderFlatten + ", box half="
			+ FlyingSpider.FlattenBoxHalfDesign.ToString(System.Globalization.CultureInfo.InvariantCulture)
			+ ", pose=" + (posePinned ? "pinned" : "ROLLED"));
	}

	private void invuln(GameEvent sender)
	{
		foreach (PlayerShip ship in oracle.GetShips())
		{
			ship.TemporaryInvulnerability(600);
		}
	}

	private void halt(GameEvent sender)
	{
		Background.SetSpeed(new Vector2(-0.2f, 0f) / 16.666666f);
	}

	// The swarm's ambience. Online co-op (card 8d063d33): these two are SCRIPT events, and a
	// join peer never runs the script -- so the spiderwasp wave played out in silence there
	// while the fog swarm itself (already replicated as one on/off beat) filled its screen.
	// It rides that same lane as NetCosmeticKind.BeesLoop: it IS the sound of that swarm, it
	// is turned on and off by the same stretch of script, and the lane already carries the
	// join-in-progress catch-up and the checkpoint-revert clear a looping cue needs. `rate` is
	// meaningless here -- 1 is a positive value so the lane's shared "rate <= 0 means off"
	// guard behaves. A no-op offline and on a client (NetNoteCosmeticSwarm refuses there).
	private void beesSoundOn(GameEvent sender)
	{
		bees = base.SoundManager.Play("bees");
		GameScene.NetNoteCosmeticSwarm(EvilAliensWeb.Compat.Net.NetCosmeticKind.BeesLoop, on: true, 1f);
	}

	private void beesSoundOff(GameEvent sender)
	{
		base.SoundManager.Stop(bees);
		GameScene.NetNoteCosmeticSwarm(EvilAliensWeb.Compat.Net.NetCosmeticKind.BeesLoop, on: false, 0f);
	}

	private void resetlives(GameEvent sender)
	{
		if (score.Lives >= 0)
		{
			while (score.Lives < 7)
			{
				score.AddLife();
			}
		}
	}

	private void Victory(GameEvent sender)
	{
		ServiceHelper.Get<IAwardmentBladeService>().get().AwardAchievement(Awardment.SecondAct);
		Victory();
	}

	private void spawnBosses(GameEvent sender)
	{
		MarsBoss marsBoss = MarsBoss.NewMarsBoss(Collection, base.Game);
		marsBoss.Setup(MarsBoss.BossPosition.left);
		Collection.Add((GameComponent)(object)marsBoss);
		marsBoss = MarsBoss.NewMarsBoss(Collection, base.Game);
		marsBoss.Setup(MarsBoss.BossPosition.right);
		Collection.Add((GameComponent)(object)marsBoss);
	}

	private void StationaryWave(float time, float chance, float ufochance, float bigufochance, float brainchance, float spiderchance)
	{
		StationarySpawner stationarySpawner = new StationarySpawner(base.Game, 560f, time, chance);
		stationarySpawner.SetChances(ufochance, bigufochance, brainchance, spiderchance);
		eventList.AddEvent(stationarySpawner, halting: true);
		eventList.AddHalt();
	}

	private WaitEvent Wait(float time)
	{
		WaitEvent waitEvent = new WaitEvent(base.Game, time);
		eventList.AddEvent(waitEvent, halting: true);
		eventList.AddHalt();
		return waitEvent;
	}

	private void UfoWave(float fastufochance, float normalufochance)
	{
		BonusSpawner bonusSpawner = new BonusSpawner(base.Game, 1f, 0.5f, randomly: false);
		bonusSpawner.SetMars();
		eventList.AddEvent(bonusSpawner, halting: false);
		UfoSpawner ufoSpawner = new UfoSpawner(base.Game, 3f, fastufochance, big: false);
		ufoSpawner.SetupMars();
		ufoSpawner.SetupFastEntry();
		eventList.AddEvent(ufoSpawner, halting: true);
		ufoSpawner = new UfoSpawner(base.Game, 3f, normalufochance, big: false);
		ufoSpawner.SetupMars();
		eventList.AddEvent(ufoSpawner, halting: true);
		eventList.AddHalt();
	}

	private void slowdown(GameEvent sender)
	{
		Background.SetSpeed(new Vector2(-3f, 0f) / 16.666666f);
	}

	private void slowDownBasedOnDifficulty(GameEvent sender)
	{
		float num = -1f + Settings.GetInstance().GetDifficultyValue(Settings.GetInstance().CurrentDifficulty) * -4f;
		Background.SetSpeed(new Vector2(num, 0f) / 16.666666f);
	}

	private void speedup(GameEvent sender)
	{
		Background.SetSpeed(new Vector2(-10f, 0f) / 16.666666f);
	}

	private void spawnStationaryBoss(GameEvent sender)
	{
		StationaryBoss component = StationaryBoss.NewAlien(Collection, base.Game);
		Collection.Add((GameComponent)(object)component);
	}

	private void jbspawner_OnFinished(GameEvent sender)
	{
		Victory();
	}
}

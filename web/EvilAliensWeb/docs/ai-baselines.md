# AI reference measurements

The re-baselined reference set, the audit of the port additions, and the challenge-level completion matrix. Compare any AI change against these.

## THE RE-BASELINE, and what the port-era audit actually found

The user ruled the July-24-era tuning generation contaminated (every value chosen then was validated against a bot whose deliberate motion the 0.95 park was vetoing), and PR #298 then invalidated the rest by removing the recycle phantoms. So every port-changed constant was re-audited with the 2008 original as the **null hypothesis**: a port value survives only by BEATING the original in a paired A/B, and ties revert.

**THE REFERENCE SET.** eahl, Very_Hard, `?aiplayer`, `?invuln` OFF, seeds 1-30 x2 (N=60), on the SHIPPED configuration at merge `01009f9`. Quote these, not anything older:

| rig | flags | cap | deaths | victories | win@ |
|---|---|---|---|---|---|
| SpaceDodge | `?level=SpaceDodge` | 600s | 4.03 | 60/60 | 188s |
| CrazyGame | `?level=CrazyGame` | 300s | 3.93 | 50/60 | 106s |
| spider | `?level=Level2&spiderboss` | 300s | 8.87 | 3/60 | 83s |
| Level 1 | `?level=Level1` | 600s | 7.02 | 12/60 | 441s |
| BrainBoss | `?level=Level3&brainboss` | 300s | 5.00 | 2/60 | 299s |

**Level 1 is the weak rig** -- 3 of 8 seeds were unstable at N=16 and it needs the full 600s to reach a verdict at all (at 300s it reads 0 victories on every arm, so the victory column carries no signal). Require a large effect there.

**FOUR PORT VALUES WERE VALIDATED against their 2008 counterparts** -- paired diffs vs shipped, N=60, positive = worse:

| suspect | 2008 arm | verdict |
|---|---|---|
| **steering low-pass** (90ms / 15ms urgent; 2008 had none) | `?aismooth=0&aismoothurgent=0` | **KEPT.** BrainBoss **+10.57 +- 0.30** -- 15.00 deaths on all 30 seeds, SEM 0.00, 900 PlasmaBall kills, coast 74%: a deterministic level-halting wedge. It helps the bullet rigs (-2.62 SpaceDodge, -3.67 CrazyGame) at `turn` 1488-2636 deg/s, i.e. **card f4d1721f's ~1050 deg/s jitter reproduces cleanly** post-park and post-phantom. |
| **field curve FAMILY** `(1-t)^p` | `?aifieldcurve=classic` | **KEPT.** +11.37 +- 1.79 SpaceDodge, +10.20 +- 0.81 CrazyGame (0/60 victories). Re-confirms card e88e21ca / PR #289 under clean conditions. |
| **falloff exponent p=3** | `?aifieldfall=2` | **KEPT.** +2.37 +- 0.94 CrazyGame, n.s. on the other four. |
| **spider lane/sweep escapes** (port-added) | `?ailaneescape=0` | **KEPT.** +1.83 +- 0.64 and victories 5/60 -> 0/60. The wedge too (+1.72 spider, +3.95 SpaceDodge). e425781b's phantom-era supersession A/B holds up. |

**TWO PORT VALUES WERE REFUTED AND CHANGED.**

- **`ThreatFieldRange` base 190 -> 150**, size scale 1.8 KEPT. The formula's two parameters separate cleanly and pull in opposite directions, so neither era's version is best:

  Paired diffs (N=60) **against the PRE-CARD arm, `190 + 1.8*he`** -- not against the shipped build, which is the `px150` row itself. Positive = that arm is worse than the pre-card one:

  | arm | spacedodge | crazygame | spider | level1 | brainboss |
  |---|---|---|---|---|---|
  | `og150` = 2008 exactly (`150 + 0`) | -0.65 +-1.12 | **-3.57 +-1.10** | **+1.28 +-0.59** (vic 4->1) | +0.02 +-0.66 | **-1.60 +-0.38** (vic 6->14) |
  | `px150` = what SHIPPED (`150 + 1.8*he`) | -0.68 +-1.32 | **-2.67 +-0.94** | -0.25 +-0.73 (vic 4->6) | +0.68 +-0.62 | +0.67 +-0.42 |

  **The spider victory counts move between sweeps and that is the point, not a typo**: the pre-card arm reads 4/60 here, 6/60 in the combined confirmation run, and the shipped build 6/60 here against 3/60 there. Victories on that rig are a 3-6-of-60 event, so their run-to-run spread swamps any difference between these arms -- which is why the deaths column with its SEM is what the verdict rests on, and why no single victory count in this table should be quoted alone.

  The BASE is refuted (150 wins CrazyGame on both arms). The SIZE SCALE is validated (dropping it costs the spider rig +1.28 deaths and 3 of 4 victories -- big-UFO kills 117 -> 187 -- because a flat field is nothing next to a 90px-half UFO) and is simultaneously what makes BrainBoss expensive (a ~250px hull draws a ~600px field). **What ships is neither era's formula and it survives on measurement, not doctrine: zero significant losses on any rig.**
- **`DefaultSeekArriveDeadzonePx` 30 -> 15.** Monotone on CrazyGame, flat on the other four -- paired against 30: **10px -3.60 +-0.86, 15px -2.87 +-0.85, 20px -1.97 +-0.96** (victories 36 -> 50 / 48 / 44 of 60). **10 -- the 2008 value -- measured BEST and was rejected anyway**, on the bound rather than the number: it sits below the ship's 11.3px stopping distance, so the ship cannot come to rest inside it and it stops being a deadzone at all. 15 is the smallest value keeping `ProbeAiFieldComposition`'s invariant intact and takes ~80% of the win.

**COMBINED, vs the old baked values** (`?aifieldpx=190&aiseekdeadzone=30`, N=60): CrazyGame **-3.70 +- 1.01** deaths (7.63 -> 3.93), victories 36 -> 50 of 60, win@172s -> 106s; SpaceDodge 4.70 -> 4.03 and 58 -> 60 victories; Level 1 flat. **Shipped with two stated non-significant regressions**, in the e425781b tradition of stating rather than hiding them: spider deaths 8.37 -> 8.87 (**+0.50** +- 0.66, victories 6 -> 3 of 60) and BrainBoss 4.30 -> 5.00 (**+0.70** +- 0.40, victories 6 -> 2), both driven by the size scale the audit kept. (Positive = the NEW build is worse, as everywhere in this section.)

**The difficulty ladder's field column was RESCALED, not re-measured** -- see `AiSkillByDifficulty`. Moving the anchor to 150 would otherwise have collapsed it (the old Easy row WAS 150), so every row is multiplied by 150/190. The lower rows are the old proportions and carry no evidence of their own; the doc's own argument that tier-vs-tier cannot be measured end-to-end is why.

**Not suspects, struck on source inspection rather than measurement** (2008 == port, so there was nothing to audit -- verified in `src_decompiled/EvilAliens/PlayerShip.cs` `DoAIMove`/`DoAIFire`): the per-seat `dodgeAngle` (+-pi/16, +-pi/6), the four screen-edge repulsions (`steerRange` 150, strengths 0..4, `PowerCurve` exp 2, the 560px Floor bottom), the powerup's direct pull, the aim spread `Math.PI/12`, `SeekWeight` 0.8 and both 0.2 floors.

## The last two port additions, audited

The audit above left two port ADDITIONS unmeasured because neither was reachable by a `?ai*` flag. Both now are (`?aitopedgepx=` `?aitopedgestrength=` `?ailazerpx=` `?ailazerstrength=` `?ailazerdodge=`), and both were run against the 2008 null hypothesis under 05a2b818's protocol -- N=60 (seeds 1-30 x2), paired by seed, `python tools/sim/ai_sweep.py`. **One survived, one was refuted and reverted.** Positive = that arm is worse than the shipped build of the day.

| suspect | 2008 arm | level1 (600s) | spider (300s) | verdict |
|---|---|---|---|---|
| **top-edge push** (`170px` / strength `20`) | `?aitopedgestrength=0` | **+0.88 +- 0.52** | **+0.67 +- 0.64** | **KEPT** |
| **beam field + sidestep** (`260px` / `14` / `7`) | `?ailazerpx=150&ailazerstrength=4&ailazerdodge=0` | +0.98 +- 0.65 | **-4.55 +- 0.69** | **REVERTED to 150 / 4 / 0** |

- **The top-edge term is confirmed by its own stated mechanism, not just by the deaths column.** Removing it multiplies exactly the death it was added to prevent: deaths by `UFO` 132 -> 356 on the spider rig and 150 -> 212 on Level 1, because a ship pinned on the ceiling is exploded by whatever spawns on top of it. **The spider margin is thin** (+0.67 +- 0.64 barely excludes zero) and rests on Level 1 agreeing independently plus that histogram; do not quote it alone.
- **The beam field lost on the rig built around a beam, and the killer histogram says why**: `SpiderBoss(standing)` 290 -> 6 deaths. A 260px field around a beam that the AI is *deliberately standing near* -- it spares one big UFO so the boss walks into the shot -- was shoving the ship off the beam and into the stationary boss, i.e. re-creating card b56633fb's original complaint from the other direction. Victories 3/60 -> 24/60.
- **Level 1 genuinely prefers the port values (+0.98 +- 0.65) and that regression ships**, stated rather than hidden, in the e425781b tradition: -4.55 on one rig against +0.98 on the other.
- **What reverted is the MAGNITUDES, not the shape.** 2008 ran `MyMath.PowerCurve`, the classic `max*(1-t^2)` plateau; this term keeps the port's `(1-t)^p` spike, which card 05a2b818 ruled on globally and decisively. So the beam field at 150px now pushes *less* than the original did at the same range. The configuration that was measured is exactly the one that ships, so the number stands -- but it is not "the 2008 treatment restored".
- **The sidestep is OFF, not deleted**: `DefaultLazerDodgeStrength` is 0 and `?ailazerdodge=7` brings it back. `DoAIMove`'s `> 0` branch is an early-out, not a behaviour difference (the zero vector would steer identically) -- it is there so the term reads as switched off at the point of use. `ProbeAiFieldComposition` now folds that constant into its weakest-repellent min only WHEN IT IS ON: that bound is about a pushing repellent being eaten by a floor, a term that is switched off pushes nothing, and making it a condition means the bound re-arms itself if the sidestep is ever baked back on.
- **PICK THE RIG WITH `killers=`, NOT WITH INTUITION.** The card specified "Level 3 sections" for the laser arm; the pre-flight refuted it -- `?level=Level3&brainboss` lands **zero** `Lazer` deaths over seeds 1-3 despite spawning big UFOs, as does plain `?level=Level3`. **Level 1 is the laser rig** (`Lazer` is its single largest killer). Worse, **the lazer knobs are inert on Level 1 at a 300s cap** -- no beam exists yet, and all three flags reproduce the shipped row digit for digit. A 300s laser sweep reads "no effect" and would have shipped a wrong verdict.

## The challenge-level completion matrix

**Measured: Very Hard, 3 runs each, 1800 sim-second cap, no `?invuln`, via `eaAiBench.matrix()`. Six of nine PASS. All three failures are SURVIVAL failures -- there is no world-model, targeting or level-progression defect anywhere in the nine.**

Measured just before card c10e3e7f's per-tier skill table landed, and **still current because the Very_Hard row of `AiSkillByDifficulty[]` IS the old `Default*` consts** -- these numbers describe the same bot. They do NOT carry to any other tier: below Very Hard the bot is deliberately worse AND the enemies are weaker, so a lower tier has to be re-measured, not inferred.

| level | r1 | r2 | r3 | |
|---|---|---|---|---|
| Tutorial | VICTORY 206s / 0 deaths | VICTORY 265s / 0 | VICTORY 361s / 1 | **pass** |
| Braineroids | VICTORY 239s / 0 | VICTORY 247s / 0 | VICTORY 305s / 0 | **pass** |
| SpaceDodge | VICTORY 365s / 15 | VICTORY 183s / 4 | VICTORY 865s / 43 | **pass** |
| OwnLevel | VICTORY 533s / 20 | VICTORY 73s / 1 | VICTORY 202s / 6 | **pass** |
| CrazyGame | VICTORY 482s / 20 | VICTORY 162s / 3 | VICTORY 94s / 2 | **pass** |
| Paratrooper | VICTORY 540s / 13 | VICTORY 557s / 13 | VICTORY 1210s / 31 | **pass** |
| ClassicAliens | TIMEOUT 38/47 / 10 | TIMEOUT 32/47 / 20 | TIMEOUT 42/47 / 19 | **fail** |
| InsaneBossI | GAME OVER 22/50 / 6 | GAME OVER 32/50 / 8 | GAME OVER 6/50 / 6 | **fail** |
| TeamChallenge | TIMEOUT 14/52 / 91 | TIMEOUT 14/52 / 89 | TIMEOUT 14/52 / 87 | **fail** |

**TeamChallenge's row still stands after card e6927ef8, and the reason is worth knowing.** It was run with `?aiteam`, which seated the partner as `ControlDevice.Generic` -- a device `PlayerShip.Update` has no case for -- but the switch is on `EffectiveController()`, and the sweep always passes `?aiplayer`, which returns `AI` for every non-puppet. So BOTH ships were bot-driven then, and both are bot-driven now that the seat resolves to `ControlDevice.AI` directly: the two seatings are bench-equivalent and the numbers carry over. (Its 91/89/87 deaths and `prog` pinned at 14/52 across all three runs are the AI failing to survive a tethered pair, not an inert partner.)

**The `?invuln` control is what makes that diagnosis, and it is the cheapest one available here: re-run a failing level with `?invuln` and the AI wins ALL THREE** -- ClassicAliens 341s, TeamChallenge 402s, InsaneBossI 660s (which kills the BrainBoss), every one at 0 deaths. So the bot can already target, dodge-enough-to-shoot and drive every level's script to its end; what it cannot do is take less damage. That is the parent card's still-open "dies to sustained bullet fire", now shown to be the ONLY thing between this AI and every challenge. Use this control before hunting a blind spot in any future stalled-level report.

- **A VICTORY on most of these levels is worth less than it looks, because deaths are FREE.** `GameScene.Initialize` sets `score.Lives = -1` and `LoseLife`'s decrement/game-over block is gated on `score.Lives >= 0`, so EIGHT of the nine can never reach GAME OVER -- a death just reverts to the last checkpoint, forever. `InsaneBossI` is the only challenge that overrides it, and only above Medium (5 lives on Hard/Very Hard, 1 on Inzane -- at Easy/Medium even it is unlimited); the story levels get 7 via `ApplyDifficultyPolicy`, which no challenge calls. (`TutorialLevel.InitialLives = 7` is DEAD -- declared, never read; the Tutorial runs unlimited like the rest.) **So read the deaths column, not just the verdict**: SpaceDodge "passes" at 43 deaths in one run, and its 4-death run and its 43-death run are the same word.
- **Hence the sweep's third verdict, `TIMEOUT`.** `AiBench.BenchVerdict` only knows VICTORY/GAME OVER; on a `Lives = -1` level "never finished" is the ONLY way to fail, so the runner supplies TIMEOUT when the cap expires with the level still running. A row with a blank or missing verdict would read as a pass.
- **Per-level metric caveats -- some columns are vacuous by construction, do not read them:**
  - **Paratrooper is a TURRET.** `Paratrooper.Update` pins every ship to `(400,500)` each tick and `OnComponentAdded` clamps bullet angles upward. Only `DoAIFire` is under test there; `coast=0% turn=2deg/s revs=0.09` is the metric describing a ship that cannot move, not a perfectly smooth flier.
  - **Braineroids reports `prog=1/1`.** Its event list is one `WaitEvent` and the level loops by `RevertToCheckpoint` per wave, so progress carries no information -- the verdict does.
  - **CrazyGame fires ZERO shots in every run and still wins.** Nothing in it is shootable (`EvilBullet` is a threat, not a target), so `idle%` is 0 over an empty target set. It also posts the worst steering churn in the whole matrix by a wide margin -- `turn` 389-450 deg/s, `revs` 7.0-7.8/s, against 60-90 deg/s on a typical level. Dodging 30 homing bullets with the sum-of-repulsions model is the shape that churns; it is the natural rig for the next bullet-hell attempt.
  - **OwnLevel is the only challenge with WALLS** and the only one scoring `contacts` (13/1/4). Its churn (`turn` 254-477 deg/s) runs far above Level 3's wall sections. **That gap IS the walls -- an earlier revision of this file concluded the opposite, and card b174b00f measured it directly: the hypothesis lost.** The old comparison really was confounded, so the critique stands even though the conclusion drawn from it does not: the Level-3 baseline is a **`?wallsonly`** run (`PopulateWallsOnly`, whose own comment says "with nothing else spawning") while OwnLevel's 254-477 was the WHOLE level -- `Walls(game, 2)` alongside a continuous `SkullSpawner(0f, 2f, maze: true)` and a Very_Hard+ `StarMineSpawner`. Scroll speed was never the confounder (`?wallsonly` calls the same 4.3x `speedup`). But suppressing either half resolves it the other way. `?wallsonly` and `?nowalls` both work on OwnLevel now. Measured with `eahl`, Very_Hard, N=6, each run soaked by `eval AiBenchRun 60` x3:

    | OwnLevel, one rig | `turn` deg/s |
    |---|---|
    | walls only (`?wallsonly`) | **229** (deterministic -- all 6 runs identical) |
    | spawners only (`?nowalls`) | **~55** (41-67 over 14 runs) |
    | full level | **404** (304-525) |
    | *Level 3 walls only, same rig* | **29** (deterministic) |

    **`?invuln` must be OFF, and that cuts against the habit** -- every other doc line pairs `?wallsonly` with it. With `?invuln` on the bot cannot die, the checkpoint rewind never fires, and the same boot reads 426 deg/s / 3 contacts / VICTORY instead. The rigs verbatim: `?level=OwnLevel&aiplayer&aibench&difficulty=Very_Hard[&wallsonly|&nowalls]` and `?level=Level3&aiplayer&aibench&difficulty=Very_Hard&wallsonly`. **The two walls-only rigs are not the same SHAPE, which bounds the ratio**: Level 3 loops six sections (variations 1/0/3, twice) and is still running at 180 sim-seconds, while OwnLevel has a single `Walls(2)` and reaches victory at ~60, freezing its rate there. Both are rates over the ticks they ran, so they compare as rates -- but this is grid-against-grid, not run-against-run, and a soak length describes the command, not OwnLevel's window.

    So OwnLevel's grid ALONE churns **7.9x Level 3's grid alone**; the enemy stream alone accounts for 61 deg/s; and the two together are superadditive (404 against a 290 sum), which is the sum-of-repulsions model gaining another set of competing terms. **`?nowalls` is the control that makes the walls-only number readable at all** -- without it, "the walls are innocent" and "suppressing events broke the rig" are the same quiet number. (**The Level-3 walls-only baseline is 29 deg/s, and the ~70 long quoted beside it here is NOT a figure this rig produces** -- card 21bb6849 chased it headlessly and could not reach 70 on the walls-only rig under any condition. 29 is the t=180s value and it is deterministic; four hypotheses died: run LENGTH (`turn` is a cumulative average, so it drifts with soak time -- but over t=10..180s it only ranges 19-44 and never approaches 70), `?invuln` (identical, and this rig scores no deaths either way), coarse dt (`--fps 60/30/15` -> 29 / 25 / 31) and DIFFICULTY, which drives the wall scroll speed (Easy..Inzane reads 5 / 13 / 19 / **29** / 16, Inzane falling back because it starts dying). Meanwhile the FULL level with spawners live reads **161 deg/s [104-243] over N=30** -- also not 70, but the nearer of the two by far. So: 70 is somewhere between the two rigs and belongs to neither as measured today. **Quote 29 for the GRID and 161 for the LEVEL; do not quote ~70 as a walls-only number.** The 7.9x above is a within-rig ratio and is unaffected either way.)
  - **`tools/sim/aiwallnav`'s columns do NOT predict heading churn, and leaning on them to exonerate the walls was the actual error.** Its gap-switch (0.52 vs 0.43/s), lateral sign-flip (0.17 vs 0.16/s) and clamp (`clampX/s` 1.12 vs 0.61, `clampUp/s` 1.16 vs 0.77) ratios are all real measurements, and all read 1.2-1.8x where the live churn is 7.9x. The one column that DOES track it is **`urgency%` -- 25.0% vs 4.5%, 5.6x** -- the share of ticks with a blocked row inside reach. The bench states its own limit ("the WALL TERM ONLY -- `turn deg/s` is the whole steering sum"); honour it. **Read `urgency%` as the churn proxy** and treat every other column as a claim about routing mechanics rather than about the heading. **Before attributing churn on a walled level to the walls (or away from them), match the rigs** -- suppress the spawners with `?wallsonly`, keep `?nowalls` as the control, and never compare a whole-level figure against a walls-only one.
- **`eaAiBench.world()` has three standing FALSE POSITIVES -- do not "fix" them into `Oracle.GetBaddies`.** Its `LooksLikeEnemy` is a deliberately name-shaped heuristic, so it flags the SCENE class itself (`ClassicAliens`, `InsaneBossI` -- they contain "Alien"/"Boss"), the player's own `Bullet`, and `BrainAura` (the BrainBoss's cosmetic aura). All three are correctly outside the AI's world model.
- **TeamChallenge needed `?aiteam` to be BENCHED at all; card e6927ef8 fixed the underlying GAMEPLAY bug instead, so the flag is gone.** `TeamChallenge.Initialize` used to seat the second slot as `ControlDevice.PadOne` unconditionally, and `GameScene.Update` raises `pauseRequested` every tick a seated pad device reads `!InputHandler.PadConnected(i)`. With no gamepad attached the world was frozen in the pause menu permanently: measured `ticks=0 noship=1 prog=2/52` over 37 sim-seconds, versus `ticks=1682 shots=1029 prog=6/52` with the old flag (which swapped in `ControlDevice.Generic` -- no connected-check, so the force-pause never armed). See the partner-seat bullet in `input.md` for the fix; for benching, `?level=TeamChallenge&aiplayer` is now enough. **The matrix numbers carry over unchanged**: `PlayerShip.Update` switches on `EffectiveController()`, so under `?aiplayer` the `Generic`-seated ship was already flying the AI branch -- the old and new seatings are bench-equivalent. `?teampartner=pad` restores the pre-card seating verbatim if the force-pause itself is what you want to reach.
- **Sweep it with `eaAiBench.matrix(levels, simSeconds, runs, difficulty)`** (`index.html`; `.results()` `.status()` `.stop()`). ONE FRESH PAGE LOAD PER RUN, plan carried in `sessionStorage` and resumed at boot -- not an in-process relaunch, because a level `LockDifficulty()`s, seeds `score.Lives` and consumes the shared RNG, so runs sharing a page would measure each other's leftovers, and one wedged run would take the sweep down instead of one row. It rearms the counters once the level is actually up: `AiBench.Update` runs on every tick including the ~20s of real rAF frames spent booting WASM and warming textures, which otherwise overshoots the cap and dilutes `coast%`/`idle%` with level-less ticks. **Never `await` it** -- one run outlives any single devtools/CDP eval, and the sweep survives navigations a pending promise could not. `AiBench.Row()` is the machine-readable `key=value` line it consumes, kept separate from `Report()` so reformatting the human report cannot silently break a sweep; the verdict travels space-free (`GAME_OVER`) because it is the one value containing a space and it truncated to "GAME" in the first sweep.
- Wall-clock: a soak runs ~60x realtime on a light level and ~3x on a dense one, so the full 9x3 sweep is ~40 minutes, dominated by the levels that run the cap out.

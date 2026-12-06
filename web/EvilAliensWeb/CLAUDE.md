# CLAUDE.md: web/EvilAliensWeb (the game and compat code)

The KNI / Blazor WebAssembly project that runs the ported 2008 game in the browser. `Game/` is the ported game code (edit it directly), `Compat/` holds the Xbox and XNA 3.x shims plus every debug flag, harness, console helper and test suite, `wwwroot/` is the host page and JS glue. Build, run, verification and hosting rules are in the root `CLAUDE.md`; the online co-op net layer has its own `Compat/Net/CLAUDE.md`; the asset pipelines that produce `wwwroot/Content/` are in `tools/CLAUDE.md`.

## Checks for changes in this directory

- After adding or moving a spawn site (`ComponentBin.Add`): `python tools/audit_add_order.py` (from the repo root, exit 1 on suspects).
- After adding a raw `spriteBatch.Draw` inside `SpriteBatchWrapper`: `python tools/audit_unclamped_draw.py` (`--selftest` pins the rule).
- After anything touches a shipped `.dds`: `python tools/textures/check_pad_bleed.py`.
- Committed regression probes: `python tools/headless/probes/run_probes.py`. Pure C# decisions: `dotnet run --project tools/sim/logic_probe -- web/EvilAliensWeb/bin/Debug/net8.0` after a Debug build.
- Most subsystems have a console suite (`eaBinTest()`, `eaBgCull()`, `eaSfxBurst()`, ...; `eval <Name>` under `eahl`). The list, and which ones are destructive or menu-only, is in `docs/debug-flags.md`.

## Rules for every change here

- Spawning: KNI runs `Initialize()` synchronously inside `ComponentBin.Add`, so configure an object fully (Setup, Make*, property writes) before `Add`. Births are instant, deaths are queued. `Purge<T>` arms a standing filter that silently diverts any `Add` of a T until the next top-of-tick flush; pass `standing: false` only for a clear-and-respawn-now purge. A caller that keeps the reference it adds uses `ComponentBin.TryAdd`, because `Add` may divert. Contract and reasons: `docs/component-lifecycle.md`.
- A pass that walks a live component collection freezes its count at entry, because instant births let any callback grow the collection mid-pass.
- Pooled components: `Initialize` must reset every per-life field. Instances are recycled, and per-life state that `Initialize` missed has leaked into the next instance more than once (EvilSkull's volley counter, StarMine's target, the observed-velocity history).
- Never set `Collides = true` inside a collision callback: the broad phase reads `Collides` once per pass (`docs/performance.md`).
- A Draw-time animation in a world component reads `Compat/WorldTime` (`WorldTime.Seconds`, or its delta since the last Draw), never `gameTime.TotalGameTime` or `ElapsedGameTime`. `Draw` receives raw time, so anything else keeps animating through pause, hit-stop and slow motion. Menus and pause UI keep real time on purpose; `BombRipple` is the one world-side exception (`docs/feel-and-post-fx.md`).
- Cosmetic randomness uses its own `Random`, never `RandomHelper.Random`: that is the gameplay stream `?seed=` pins, and a cosmetic draw must not advance it.
- Padded textures: every `.dds` is padded to a multiple of 4 and the shipped ones carry a deliberate `--padtest 100` over-pad canary, so the actual size is not the art size. Pixel-space math (frame rects, origins, scales, hitboxes) uses `LogicalWidth()` / `LogicalHeight()` / `LogicalBounds()`; GPU UV math uses the padded size. Draw whole textures through the `SpriteBatchWrapper` overloads, which clamp the source to `LogicalBounds()`. Never "fix" the canary back to 0. Details: `docs/content-and-textures.md`.
- Load content through `WebContentManager` / `TitleContainer.OpenStream`, never `new StreamReader(path)` or other file IO: the WASM filesystem has no `wwwroot` content. Paths are capital-`Content/` root, lowercase below (the case rule in root `CLAUDE.md`).
- A content-load error that names only a path is not a 404: KNI wraps every failure that way. Read the flattened inner chain in the message, or run `eaTexProbe('<asset>')`.
- Never route `menufont` through stock `SpriteBatch.DrawString`: its atlas is supersampled 3x and glyphs would draw 3x too big. Use the wrapper's `DrawString` overloads.
- Full-screen overlays draw in `(0,0,800,600)` design coordinates, never the viewport; a render-sized offscreen target is composited back with `SpriteBatchWrapper.DrawPresent`. KNI forces the back buffer to the window size, so never reintroduce a pinned back buffer.
- A new full-frame post-process goes beside `ApplySlowmoTrail` in `Game1.Draw`, operates on `sceneTarget` and uses the raw `spriteBatch`, not the wrapper.
- A new `DrawMenu` override calls `MenuSub1.RecordEntryHit` for every entry it draws, or the menu cannot be clicked.
- New DOM buttons, overlays and panels live in `index.html` outside `#app`, so they survive Blazor's mount. KNI's mouse listeners are on the window, so clicks on them would reach the game; `MouseLatch` filters off-canvas presses (`docs/input.md`).
- Keep save routing in JS: `eaSave` sends `.dat` blobs to IndexedDB and everything else to localStorage. C# never talks to IndexedDB directly.
- `Levels` enum members are only ever appended: saves key on the names and code walks and sends levels by their integer value.
- Adding an enemy type means adding it to `Oracle.GetBaddies()`, and keeping `PlayerShip.IsAiShootable` in step with `Bullet.CollidesWith` and `PlayerShip.IsAiThreat` with the damage branch of `PlayerShip.CollidesWith`. The AI (attract demos, Mechanical Friends, `?aiplayer`) cannot see a type missing there.
- Inside an online session no peer may scale its own time: `Juice.AddHitStop` refuses while `NetSession.Active`, and the world-dt clamp is skipped in a session. Anything that freezes or slows one peer's world makes the other peer's copy correct backwards.

## Debug flags and console seams

- Every URL flag parses once in `Compat/DebugFlags.cs` (the FPS HUD flags are the one group parsed in JS). No query means a normal boot: tuning overrides are null and fall through to the baked `Default*` consts, so the shipped build is unchanged. When a value is settled, bake it into the const and keep the flag as an A/B override.
- A value-carrying flag reports a value it cannot use through `DebugFlags.RejectFlagValue`: pass `key` (not a literal) and `InForce(<property>)`, and add the `else` branch with every new case.
- `DebugFlags.Active` is not just a log line: any flag in it makes the peer refuse online play. Put a flag in it if it could change the shared run, and leave pure render and feel toggles out.
- Console helpers are `[JSInvokable]` statics in `Compat/DebugInput.cs`, exposed as `window.ea*` in `index.html` and as `eval <Name>` under `eahl`. Live slider panels follow the `window.eaXxx` -> `DebugInput.SetXxx` -> `DebugFlags.SetXxxOverride` pattern; their range inputs need `autocomplete='off'`. Synthetic JS `KeyboardEvent`s do not reach the game (KNI's interop throws and can leave a key stuck): drive input with `eaPress`, `eaHold` and `eaMouseAt`.
- A bracketed console line (`[loadprofile]`, `COLD decode in`, `[music]`, `[maxdt]`, `[respawn]`, `[mine]`, `[confirm]`, `[backtip]`, ...) is often grepped by a committed probe. Before rewording one, `git grep` it under `tools/headless/probes/`.
- A diagnostic line reports values read back off what reached the draw call or the state, never a restated constant or the expression that was meant to be applied; otherwise its probe passes on the very bug it exists to catch.

## Deliberate, though it looks wrong

- The 100 px over-pad on every shipped `.dds` (the canary above); `build_textures.py` refuses a run that would shrink it.
- `BackgroundImage.TileOnScreen`'s strict `> 0` edge test, and its single predicate: keep both (`docs/backgrounds.md`).
- `TrailerScene` is dead: trailers play as an embedded YouTube overlay. Never re-wire it or load `VFX/*`.
- The splash cue can be dropped on a cold first load (no user gesture yet). Do not add a click-to-start gate; the game boots straight through by design.
- EvilSkull volleys get longer with level time (up to 8 or 9 shots on the top tiers): 2008 balance, kept by the owner (`docs/enemies.md`).
- A still-hitching level is a manifest data gap, not a code bug: capture with `?loadlog` + `eaPreloadExport()` and merge into `wwwroot/Content/preload/manifest.txt`, never replace it (`docs/preload.md`).

## Docs

Read the one that matches the area you are changing:

| Doc | Read when |
|---|---|
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | you need the folder map, the loop, the world-dt clamp, the presenter, the shims or saves |
| [`docs/component-lifecycle.md`](docs/component-lifecycle.md) | adding a spawn site, a purge, or a pass over live components |
| [`docs/content-and-textures.md`](docs/content-and-textures.md) | touching content loading, `.dds` padding, the canary or the edge gutter |
| [`docs/backgrounds.md`](docs/backgrounds.md) | touching background layers, the tile cull or the fly-bys |
| [`docs/preload.md`](docs/preload.md) | changing what is decoded when, the warm queues or `manifest.txt` |
| [`docs/debug-flags.md`](docs/debug-flags.md) | adding a flag, panel or console helper, or looking for one |
| [`docs/performance.md`](docs/performance.md) | measuring or optimising frame cost |
| [`docs/input.md`](docs/input.md) | keyboard, mouse, menus, fullscreen, reticle, local co-op seating |
| [`docs/rendering.md`](docs/rendering.md) | alpha sealing, fonts, flattened text, menu chrome, the credits crawl |
| [`docs/feel-and-post-fx.md`](docs/feel-and-post-fx.md) | the world clock, shake, hit-stop, slow-mo trail, holo-sim, bomb ripple |
| [`docs/sprite-harness.md`](docs/sprite-harness.md) | using or extending `?harness=` |
| [`docs/enemies.md`](docs/enemies.md) | working on a specific enemy or boss |
| [`docs/respawn-ring.md`](docs/respawn-ring.md) | the respawn indicator and its reward blast |
| [`docs/walls.md`](docs/walls.md) | the Level-3 3D wall towers |
| [`docs/features.md`](docs/features.md) | bomb blast, ship connector, trailers, awardment banner, splash sound |
| [`docs/ai.md`](docs/ai.md) | the AI player and the AI bench |
| [`docs/ai-fields.md`](docs/ai-fields.md) | the AI's force-field design |
| [`docs/ai-baselines.md`](docs/ai-baselines.md) | comparing an AI change against the reference numbers |
| [`docs/webcam.md`](docs/webcam.md) | the webcam challenge level |
| [`docs/audio.md`](docs/audio.md) | sound and music playback |
| [`Compat/Net/CLAUDE.md`](Compat/Net/CLAUDE.md) | online co-op (loads by itself under `Compat/Net/`); design: `plans/stage11-online-coop.md` |

# CLAUDE.md — Revenge of the Evil Aliens (web port)

Porting a recovered 2008 **XBLIG** (XNA 3.x, C#) to run in the browser via **KNI** (a MonoGame fork with a Blazor WebAssembly / WebGL backend). Output = a static site, live at https://haraldmaassen.com/RotEA26/ — a sibling of Meridian under the shared Hetzner host's web root `/public_html/`, which is what lets the game link to Meridian as the relative `../meridian/`.

This file is how to *work* in the repo. Read the doc that matches the work before designing:

| Doc | Read when |
|---|---|
| [`web/EvilAliensWeb/CLAUDE.md`](web/EvilAliensWeb/CLAUDE.md) | working on game/engine code (render path, input, saves, debug-flag conventions, webcam, walls, bosses, ...); loads automatically under that folder |
| [`web/EvilAliensWeb/Compat/Net/CLAUDE.md`](web/EvilAliensWeb/Compat/Net/CLAUDE.md) | working on the online co-op net layer; loads automatically under `Compat/Net/` |
| [`tools/CLAUDE.md`](tools/CLAUDE.md) | working on the offline asset pipelines or the verification tools under `tools/` |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | picking up a card: this repo's substitutions for the global runbook, worktree slots, dev ports, the Phase-5 gate, per-card-type routing |
| [`docs/verification.md`](docs/verification.md) | choosing, building or running a verification tool (harness, scrub scenes, isolation sims, `eahl`, probes, refactor oracles) |
| [`docs/debug-flags.md`](docs/debug-flags.md) | looking for a URL flag or console rig (fast-boots, net seams, deliberate bug reproductions, FPS HUD, effect rigs) |
| [`docs/ai-bench.md`](docs/ai-bench.md) | touching the AI ship, its tuning, the AI bench or the completion sweep |
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | the repo layout and the Meridian launcher contract |
| [`docs/DEPLOY.md`](docs/DEPLOY.md) | publishing the game or the signaling server, and the shared VPS |
| [`docs/net-webrtc-smoke.md`](docs/net-webrtc-smoke.md) | running the real-WebRTC two-window co-op smoke |
| [`tools/headless/README.md`](tools/headless/README.md) | driving `eahl`; `tools/headless/probes/README.md` for writing a committed probe |
| `plans/plan.md` | the archived staged plan: background, not current status |

## Project tracking (Trello — local backend)

A **local** (offline, file-backed) Trello board is the live tracker. It is NOT on trello.com — it lives in the `trello` CLI's local store at `C:\Users\coami\Dropbox\Programming\TrelloBoards` (`trello local root` prints the authoritative path if it moves again).

- **Board:** `RotEA26 — Evil Aliens Web Port` · id `10989a3d`. **Always pass `--backend local --board 10989a3d`** (the CLI's default backend is `trello`, and the active board is a *different* one). Browse visually with `... serve`.
- **Columns (list ids):** `Backlog` `79158996` · `In Progress` `3b43cba3` · `Done` `9c204b80`. Check the board for live status.
- Default branch `main`. **When picking up a card/task, follow [`CONTRIBUTING.md`](CONTRIBUTING.md)**: per-card worktree in a fixed slot `.claude/worktrees/wt1`..`wt8` (no per-worktree bootstrap; the first `dotnet build` restores, slowly), dev server on port `5280 + k`, the verification gate below, PR self-merge, card paperwork.
- **The gate:** no unit tests — a clean Debug build, tool-driven verification (below) and zero console exceptions in real foreground Chrome.
- **Merging deploys nothing**, neither the game nor the signaling server. Publishing is a separate, user-owned act: [`docs/DEPLOY.md`](docs/DEPLOY.md).

## Build / run

```sh
dotnet build web/EvilAliensWeb -c Debug
dotnet run --project web/DevServer -c Debug --urls http://localhost:5280   # then open the URL
```

- **Serve via `web/DevServer`, NOT `dotnet run` on the WASM client.** The DevServer stamps `Cache-Control: no-store` on every response, so nothing (index.html, wwwroot JS, `Content/**` textures/shaders/`.dat`/json) is ever served stale — the stock `blazor-devserver` leaves those with no cache header and the browser heuristically caches them (the "I keep hitting long-fixed bugs / a regenerated asset doesn't take effect" trap). It also serves the custom `.mgfxo`/`.dds`/`.rtex`/`.dat` extensions. The `eaweb` (5280), `eaweb-fresh` (5290) and worktree (`eaweb-wtN`) launch configs in `.claude/launch.json` all run the DevServer. If you serve any other way the cache trap is back — bust with DevTools → Network → "Disable cache", or `fetch('Content/...',{cache:'reload'})` (a plain reload, even Ctrl+Shift+R, does NOT reliably refetch late-loading content).

## Verification — the rules

The full text, with the reasoning behind each rule: [`docs/verification.md`](docs/verification.md).

- **Booting the actual game to test a change is almost never the right call** — slow to reach the code under test, everything moves, the moment of interest can't be timed. Use the purpose-built tool behind a URL flag (shipped builds unchanged):
  - how something DRAWS → the **sprite harness** (`?harness=<Obj>&frame=<n>`; picker `wwwroot/harness.html`; `&harnessrun` lifts the freeze when the object's own `Update` is under test);
  - a time-varying VISUAL (fade, transition, death FX, pulse) → a **scrub/showcase scene or freeze flag** that parks the effect at a chosen phase;
  - BEHAVIOUR / timing / feel over time → an **isolation sim** (`tools/sim/`): tick the object's `Update`/pure core in a plain loop and read the DATA, not a frame;
  - a PURE DECISION in C# → the **headless logic oracle**, `dotnet run --project tools/sim/logic_probe -- web/EvilAliensWeb/bin/Debug/net8.0`;
  - tuning values → the matching **live slider panel**;
  - a change that should alter NOTHING (rename, reformat, decompiler-artifact cleanup) → the **IL-identity oracle**, `python tools/verify_il_identical.py` (bare while editing, `--ref main` once committed); a refactor that DELETES a local → `--optimize`, or `python tools/verify_decompiled_diff.py --ref main`.

  If no tool covers the change, BUILD one — that is part of the fix, not extra scope. Boot the real game only for the final smoke check, or for boot/menu/scene-flow changes themselves (with fast-boot flags).
- **Run that tool headlessly first — `tools/headless/` (`eahl`) is the default, Chrome is the exception.** It takes the URL query verbatim and writes the PNG to disk, with no Chrome, no dev server and no rAF:
  ```sh
  dotnet build web/EvilAliensWeb -c Debug && dotnet build tools/headless -c Debug
  tools/headless/bin/Debug/net8.0/eahl.exe --flags "?harness=spider&frame=3" --frames 150 --out shot.png
  ```
  - **Rebuild `tools/headless` after any `Game/`/`Compat/` edit** — it source-links those trees into its own exe, so building `web/EvilAliensWeb` alone leaves `eahl.exe` silently running the old code.
  - **A screenshot in the first ~2 s is a white rectangle and nothing is broken** (the hyperspace fade every scene starts with): settle ~150 frames first.
  - **It does not replace the Chrome pass.** It runs desktop GL, not WASM/WebGL: trimming, IndexedDB saves, WebGL-specific shader behaviour, the `index.html` JS layer, real WebRTC and a wrong-case `Content/` path only fail in the browser.
  - **A check worth re-running later becomes a committed probe** in `tools/headless/probes/`, run with `python tools/headless/probes/run_probes.py` (exit 1 = a probe failed; exit 2 = stale `eahl`, rebuild or pass `--build`).
- **Never verify motion with timed live screenshots.** A raw screenshot is only valid for STATIC appearance; anything time-varying needs a parked/scrubbed frame or a data sim.
- **A clean `dotnet build` does NOT mean it runs.** WASM runtime errors only appear in the **browser console** — always verify visually AND read the console.
- **When you do need a browser, use real Chrome (`claude-in-chrome`), not `preview_screenshot`** — the built-in preview stops painting when its tab is backgrounded. Start the DevServer, navigate to `http://localhost:5280` (or your slot's port), wait ~10 s for WASM, then screenshot + read the console. Script input with `eaPress(...)` from the console, not synthetic key events; focus the game tab with `window.focus()`, never a synthetic click (every canvas click is also a menu-select / fire input).

## Debug boot shortcuts (URL flags)

Parsed once at boot in `Compat/DebugFlags.cs`; no query = normal boot. Combine with `&`, e.g. `…:5280/?level=Level3&brainboss&invuln`. The everyday ones: `?menu` · `?noattract` · `?level=<Name>` (a `Levels` value) · `?invuln` · `?unlockall` · `?skipsplash` · `?seed=<n>` (seeds the gameplay RNG for an A/B) · level fast-boots `?spiderboss` `?marsboss` `?spiders` `?wallsonly` `?brainboss`. The FPS-HUD flags (`?nofps`, `?fpshud`, ...) are the one group parsed in JS (`index.html`), not `DebugFlags.cs`. Every other flag and console rig: [`docs/debug-flags.md`](docs/debug-flags.md); the conventions for adding one: web `CLAUDE.md`.

## Toolchain (already installed)

- .NET 8 SDK + `wasm-tools` workload (Emscripten / mono browser-wasm).
- KNI `4.1.9001.*` (`nkast.Xna.Framework.*`) — **this is the engine**; namespace is `Microsoft.Xna.Framework` and the API is XNA **4.0** (the game was 3.x → mind the gap).
- `ilspycmd` decompiler: run as `DOTNET_ROLL_FORWARD=LatestMajor ilspycmd ...`.

## Critical cross-cutting gotchas

- **The recovered code is the Xbox BUILD.** Anything under `#if WINDOWS` / `[Conditional]` was stripped at compile time and is unrecoverable. Re-create PC-only behaviour; don't hunt for it.
- **`web/EvilAliensWeb/Game/` is GENERATED** from `src_decompiled/` (read-only reference) by the codegen scripts `tools/fix_apis*.py`, `fix_ctors.py`, `fixup_transforms.py` and `fix_quad.py`. They're already applied — **do NOT re-run them** (they'd clobber every hand edit). Edit `Game/` directly. The other `tools/*.py` (deploy, oracles, lints, asset pipelines) are not codegen and are fine to run.
- **Alpha is STRAIGHT (non-premultiplied) project-wide.** `AlphaBlend` maps to `BlendState.NonPremultiplied`; **never use `BlendState.AlphaBlend`** — that's KNI's *premultiplied* variant (same-name trap: fades go additive-bright instead of dissolving). Don't premultiply exports or tints; `new Color(1,1,1,a)` is correct. The two deliberate premultiplied-INTERMEDIATE exceptions (text/group flatten RTs) are in web CLAUDE.md. **Consequence for ART: a fully-transparent texel's RGB is still sampled**, so it must carry the nearest ink's colour, not black, or every scaled sprite draws with a dark halo — handled offline by `tools/imagebleed.py` (tools/CLAUDE.md, "Textures").
- **Content paths are CASE-SENSITIVE on the live host (not on Windows).** Asset root is `wwwroot/Content` (capital C), everything lowercase under it; every request must match — a casing mismatch passes locally and 404s on the live host (black screen). Verify new assets ON THE LIVE URL, not just locally; `python tools/check_deploy.py` probes it, wrong-case control included.
- **Hosting:** the dev build keeps `<base href="/" />`; `tools/deploy_web.py` rewrites it to `/RotEA26/` and stamps `window.eaBuildHash` — don't hard-code `/RotEA26/` in `index.html`. **The build hash is the co-op compatibility key** (dev builds keep `'dev'`, which also shows the FPS HUD), and `python tools/deploy_web.py --selftest` is the SOLE specification of its recipe, so a FAIL there means "I am about to split the player base", never "the test is stale".
- **Publish trimming:** `PublishTrimmed=true` + `TrimMode=partial` (NOT full — full strips the XmlSerializer save types + KNI's reflection factories → white screen); `InvariantGlobalization=true` (so even Debug is culture-invariant — no culture-dependent parse/format); `System.Private.Xml` pinned via `<TrimmerRootAssembly>`. **Verify any trim change, or any change to the csproj or to anything reflection-loaded, with a LOCAL Release publish in real Chrome (saves round-trip) before pushing** — trimming breakage only shows at runtime in the browser.

## Environment and cost gates

- **Signaling server** for online co-op: `wss://notzelda.haraldmaassen.com/rotea/ws`, systemd unit `rotea` on port 8091 of a shared Hetzner VPS (`ssh root@46.225.218.207`); its `/opt/rotea` is an scp'd copy of `server/signal/`, not a git checkout. Host details and the update procedure: [`docs/DEPLOY.md`](docs/DEPLOY.md).
- **The VPS is shared** (NotZelda, its LLM server, other projects; 2 vCPU / 4 GB): never stop or restart the `notzelda*` (or other projects') services from this project, and check `ss -tlnp` before claiming a port.
- **Secrets** live in the repo-root `.env` (gitignored, never printed): `SFTP_*` for `deploy_web.py`, `ELEVENLABSTOKEN` for `tools/tts/` and `tools/audio/eleven_channelswap.py`. A `.claude/worktrees/wt<k>` worktree has no `.env`; `deploy_web.py` falls back to the root checkout's.
- **Cost gates** (run only when asked for that run): `python tools/deploy_web.py` without `--build-only` / `--dry-run` / `--list` / `--selftest` (writes to the live public site), anything over `ssh` to the VPS, the ElevenLabs scripts (paid API), and `tools/orchbench/` (paid agent runs).

## Related repos

**Meridian Workspace** (`github.com/Coamithra/meridian`, private; deployed at `https://haraldmaassen.com/meridian/`) is the "boss key" decoy + multi-game launcher the main menu's Exit hands off to. **To edit the decoy/launcher, work in the meridian repo** (deploy with its `tools/deploy.py`; prefix `MSYS_NO_PATHCONV=1` in Git Bash), not this tree. The URL contract between the two: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).

## Don'ts

- Don't commit `bin/`/`obj/` or the raw 52 MB Xbox package (all `.gitignore`d).
- Don't re-run the codegen scripts against `Game/` (they regenerate it from scratch; see above).
- Don't hand-edit generated assets (`.mgfxo`, `.dds`/`.rtex`, `music.json`, packed sheets, ...) — re-run the owning tool (tools/CLAUDE.md).
- Don't trust a screenshot of a backgrounded tab (black canvas / paused rAF) — foreground Chrome only, and measure perf with the tab focused.

# CLAUDE.md — tools/ (offline asset + codegen pipelines)

Everything here runs OFFLINE on the dev box; nothing runs these automatically — a deploy ships the committed outputs. Two standing rules:

- **Never hand-edit a generated output** (`.mgfxo`, `.dds`/`.rtex`, packed sheets, `music.json`, loop points, `menufont.fnt`, favicons, ...). Re-run the owning tool.
- **Never re-run the codegen scripts** (`fix_apis*.py`, `fix_ctors.py`, `fixup_transforms.py`, `fix_quad.py`, ...) — they DERIVED `web/EvilAliensWeb/Game/` from `src_decompiled/` once and would clobber every hand edit since. Edit `Game/` directly. The one exception is `strip_il_comments.py` (it deleted the 4020 ILSpy `//IL_<hex>: ...` warning comments the decompile sprayed across `Game/`) — it self-guards on `'//IL_' in src`, which nothing matches any more, so re-running it is a verified no-op rather than a landmine.

Heavy dev-box-only deps (all fine to be absent in fresh clones): `texconv.exe` (gitignored), a `blender` exe, the `../animgen` ComfyUI venv, `pymusiclooper`, PyAV. Raw sources live in gitignored dirs (`new_assets_raw/`, `tools/*/source/`); the committed wwwroot artifacts are the products of record.

Detail lives in docs; read the one for the tool you are touching:

| Doc | Read when |
|---|---|
| [`tools/docs/logic-probe.md`](docs/logic-probe.md) | adding or changing a `logic_probe` case set: what each set pins, how it was mutation-tested, and the lessons (controls, ordering) |
| [`tools/docs/refactor-oracles.md`](docs/refactor-oracles.md) | running or editing `verify_il_identical.py` / `verify_decompiled_diff.py`, or continuing the decompiler-artifact cleanup |
| [`tools/docs/audio.md`](docs/audio.md) | `tools/audio/` |
| [`tools/docs/textures.md`](docs/textures.md) | `tools/textures/`, `tools/imagebleed.py`, `tools/font/`, `tools/cursor/` |
| [`tools/docs/art-pipelines.md`](docs/art-pipelines.md) | backgrounds/doodads (earth, nebula, mars), level-3 walls, 3D models, BrainBoss overlays, webcam assets, favicon, `xnb/` |
| [`tools/docs/sims-and-lints.md`](docs/sims-and-lints.md) | `tools/sim/` (isolation sims, `aiwallnav`, `ai_sweep.py`, `net_jip_sync.py`) and the two `audit_*.py` lints |
| [`tools/headless/README.md`](headless/README.md), [`tools/headless/probes/README.md`](headless/probes/README.md) | driving `eahl`, writing a committed probe |
| [`docs/DEPLOY.md`](../docs/DEPLOY.md) | `deploy_web.py` / `check_deploy.py` |

## Publishing -- `deploy_web.py` / `check_deploy.py`

The only tools here that touch the OUTSIDE WORLD, and the only ones that are not idempotent. **Full runbook: [`docs/DEPLOY.md`](../docs/DEPLOY.md); read it before running either.**

- **`deploy_web.py` publishes the game and SFTPs it to https://haraldmaassen.com/RotEA26/.** Never run the bare command speculatively -- it writes to a live public site. `--build-only` (no network, no credentials) and `--dry-run` are the safe rehearsals; `--list` is read-only.
- **`--selftest` pins the `eaBuildHash` recipe**, the online-co-op compatibility key, and is the recipe's ONLY surviving specification. A FAIL means the player base is about to split.
- **The hash identifies a PUBLISH, not a commit**, so never recompute a hash to check a deploy -- use the one the deploy printed -- and note a rollback gets a NEW hash rather than restoring the old.

## Headless logic oracle -- `tools/sim/logic_probe/`

**A PURE static method in the game can be verified with no browser at all.** `EvilAliensWeb.dll` is ordinary IL and its whole dependency closure (`nkast.*` + the BCL) sits next to it in `web/EvilAliensWeb/bin/Debug/net8.0`, so a desktop `net8.0` exe can `AssemblyLoadContext`-load it and invoke the method FOR REAL:

```sh
dotnet build web/EvilAliensWeb -c Debug
dotnet run --project tools/sim/logic_probe -- web/EvilAliensWeb/bin/Debug/net8.0
```

Exit 0 = all cases pass, 1 = a mismatch, 2 = the target could not be reflected (renamed/moved).

- **The point is that there is NO MIRROR.** The `tools/sim/*.py` sims re-implement a choreography in python and can drift from the C#; this calls the shipped method itself, so a green run is evidence about the real code. Prefer it for anything shaped like a DECISION (a seating rule, a predicate, a resolver) rather than a picture or a motion.
- **Limits, and they matter:** anything touching `ServiceHelper` / `Game` / `GraphicsDevice` / content throws or NREs here, and loading a type resolves its base types (a method on a scene class drags the XNA assemblies in -- fine, they are managed, but a static ctor doing engine work would not be). It proves the FUNCTION, never the wiring: that a boot reads the flag, calls it and acts on the result still needs a live pass.
- **Hold it to the same standard as the IL oracle: sound AND sensitive.** Add a case set as a `Probe*` method, keep the expectation independent of the implementation where you can, and where a restatement is unavoidable add a negative control that runs the OLD behaviour over the same inputs and must FAIL. Mutation-test it.
- **A control earns its place only if the pair it compares is NOT pinned elsewhere in the set**, and a "does not set X" assertion is only worth anything if something earlier in the set actually set X: turn it on first, then assert the clear. A set that changes a `DebugFlags` static restores it on the way out (and asserts the restore took).
- `NetWireTest` / `NetHostTest` are invoked here because they are deliberately Game-free — keep them so. The `?seed=` set runs LAST in `Main` because it seeds `RandomHelper` and cannot unseed afterwards.
- The probe deliberately does NOT reference `web/EvilAliensWeb` (that project targets browser-wasm and cannot be a `ProjectReference` of a desktop exe), so nothing in `web/` knows it exists and the shipped build is untouched.

## Headless desktop test host -- `tools/headless/` (`eahl`)

**Runs the WHOLE game with no browser, no dev server and no visible window, and writes PNG frames.** It links the same `Game/**` + `Compat/**` sources into a desktop exe on the KNI **SDL2** backend, reads content live from `wwwroot`, and steps `Update`/`Draw` at a fixed 60 Hz dt.

```sh
dotnet build tools/headless -c Debug
tools/headless/bin/Debug/net8.0/eahl.exe --flags "?level=Level1&invuln" --frames 400 --out shot.png
tools/headless/bin/Debug/net8.0/eahl.exe --repl        # step / shot / eval / info / quit
```

Full docs + the option list: `tools/headless/README.md`; probes: `tools/headless/probes/README.md`. The rules:

- **REBUILD `tools/headless` after ANY `Game/`/`Compat/` edit -- `dotnet build web/EvilAliensWeb` does NOT cover it.** It source-links those trees into its own exe, so a build of the WASM project alone leaves `eahl.exe` running the OLD code while every other check sees the new one. The failure is silent and plausible: a mutation test reads as "the assertion is insensitive" and a fix reads as "still broken". `tools/sim/aiwallnav` and `ai_sweep.py` have the same trap from the other direction (they bench the built DLL / `eahl`). Rule of thumb: `dotnet build web/EvilAliensWeb -c Debug && dotnet build tools/headless -c Debug` before any probe run that follows a source edit.
- **A gameplay-level A/B needs `?seed=<n>`, and even then capture each side TWICE** and require the same-side pair to match before comparing sides (README, "Reproducibility").
- **Settle ~150 frames before a screenshot** (`--frames 150`, or `step 150 nodraw`): the first ~2 s are a white hyperspace fade.
- **Audio is silent by default (`--audio` opts in). Do not "restore" `ALSOFT_DRIVERS=null`** -- it crashes the process under sustained SFX play (`HeadlessAudio.cs`'s header has why).
- **Committed probes** run with `python tools/headless/probes/run_probes.py` (exit 1 = failure; exit 2 = stale `eahl`, never a probe failure -- rebuild or pass `--build`; `--allow-stale` is the deliberate override). **A preload/`COLD` probe must drive the MENU, never `?level=<Name>`.**
- Keep its `nkast.*` versions in lockstep with `web/EvilAliensWeb/EvilAliensWeb.csproj`, and keep `web/` unaware of it (no `ProjectReference` either way).

## Refactor oracles — `verify_il_identical.py` / `verify_decompiled_diff.py`

Neither is codegen; both only build + inspect, so they are safe to run any number of times. When to use which: root `CLAUDE.md` and `docs/verification.md`; how they work and every trap: [`tools/docs/refactor-oracles.md`](docs/refactor-oracles.md).

- **`verify_il_identical.py`** proves a cosmetic change byte-identical. Use the default for a pure rename; **`--optimize`** (for a refactor that DELETES a local) is strictly WEAKER, and it does NOT fold a dead struct `initobj`, so most dead-initializer removals must be bounded by `verify_decompiled_diff.py` instead.
- **`verify_decompiled_diff.py`** answers "is the difference CONFINED to what I edited", not "is it identical": ILSpy normalises, so an absent method does not mean identical IL. **Its mutation control must live in a member the branch does NOT touch**; require the new row, then revert and re-run. Never read a raw IL diff of a local-deleting change (slot renumbering mispairs it). Run `--selftest` after touching its regexes, and never reflow the verbatim `ILSPY_NESTED_TYPE_SOURCE` fixture.
- **A drifted `.razor` line ending fakes a DIFFERENT** (the root `.gitattributes` pins `.razor`/`.cshtml` to `eol=crlf`). The guard aborts with exit 2 and prints the fix, `rm <path> && git checkout -- <path>`. **`git add --renormalize` is the wrong reflex**: it hides the `M` and keeps the wrong endings on disk.
- **Decompiler-artifact cleanup is per site, never a batch**: check every candidate for a mutating call and a second read, and some spill-shaped locals are deliberate CSEs. What is done and what is left: the refactor-oracles doc.

## Shaders — `tools/shaders/`

The lost `.fx` were rewritten in `src/` and compile offline to MGFX v10 GLSL `.mgfxo` via `build_shaders.py` (KNI's MGCB, BlazorGL target — needs `nkast.Xna.Framework.Content.Pipeline.Builder.Windows 4.1.9001` in the nuget cache). **Re-run the script after editing any `.fx`.** Pixel-shader-only effects (e.g. `holosim.fx`) build the same way.

## Audio — `tools/audio/`

- **`build_audio.py` SKIPS three HAND-OWNED SFX** (`HAND_OWNED_SFX`: `head_asplode.wav`, `small_head_asplode.wav`, `spiderbossdeath.wav`, the user's re-recordings). A rebuild that touched them would silently restore the noisy originals, and a broken sfx never announces itself (`SoundManager.GetEffect` caches null). To genuinely re-derive one, drop it from the set for that run.
- **`pick_channelswap.py` owns `channelswap.wav`; don't re-run the old `build_channelswap.py` synth** (it clobbers the render).
- `eleven_channelswap.py` calls the paid ElevenLabs API (token in the repo-root `.env`): run it only when asked.

## Textures, font, cursor

- **Exactly one tool owns each asset's straight-alpha edge bleed** (`tools/imagebleed.py`): `build_textures.py` for anything listed in `textures.config`, `bleed_pngs.py` for everything else. **Re-run `python tools/textures/bleed_pngs.py` after any tool regenerates an unlisted PNG**; `--check` exits 1 on drift.
- **`build_textures.py`: rebuild one asset with `--only <glob>`, at `--padtest 100`.** The shipped `.dds` carry the over-pad canary on purpose and the build aborts before writing if a run would pad an asset less; **`--drop-canary` is the only sanctioned way to shrink the pad.** Every config entry needs a real source PNG — a stale line aborts the whole run.
- **`check_pad_bleed.py`'s `FLOOR` and `WINDOW` are measured**: re-sweep before touching `FLOOR`, never widen `WINDOW`, and don't "simplify" the per-texel rule to a constant. Don't "fix" `build_texviewer.py` or `build_textures.py` to `fnmatchcase`.
- **Font (`tools/font/`): a `*.orig` backup must NOT be present when you build** — `--commit` creates the pair, so delete them after every commit run. Revert via git history, not the backups.
- **Cursor (`tools/cursor/`): every image is DRAWN at its native resolution, never resampled, and the bars run edge to edge**; keep `SIZES` in sync with `MousePointer`.

## Other pipelines, sims and lints

- **Benches measure what was last built**: rebuild the game (and `eahl`) after editing `PlayerShip.cs` before `tools/sim/aiwallnav` or `ai_sweep.py`, or you measure the old constants. Keep `aiwallnav` a `Reference` to the built DLL, never a `ProjectReference`.
- **`ai_sweep.py --workers` defaults to 4 — this box runs up to eight worktree agents, so do not raise it casually.** Read its `UNSTABLE` list before quoting a diff.
- **`net_jip_sync.py`: a green run prints what it declined to fail on** (`converged= transit= released= skipped= hpwire=`); read that line before trusting the exit code.
- **Run `python tools/audit_add_order.py` after adding `ComponentBin.Add` spawn sites, and `python tools/audit_unclamped_draw.py` after adding a raw draw to `SpriteBatchWrapper.cs`**; exit 0 = clean.
- Mars hills: bake the live editor's CONFIG back and re-run once before committing, so the tool reproduces the committed PNGs. BrainBoss overlays: never animate the top of the sprite. Details: [`tools/docs/art-pipelines.md`](docs/art-pipelines.md).

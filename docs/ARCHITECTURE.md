# Architecture

Repo layout and how the game connects to the outside. Game/engine architecture is in `web/EvilAliensWeb/docs/ARCHITECTURE.md`, the net layer in `web/EvilAliensWeb/Compat/Net/docs/ARCHITECTURE.md`, the asset pipelines in `tools/CLAUDE.md` and `tools/docs/`.

## Layout

| Path | What |
|---|---|
| `web/EvilAliensWeb/Game/` | the ported game code — **edit here** |
| `web/EvilAliensWeb/Compat/` | Xbox-API + XNA-3.x→4.0 shims, debug/harness scenes |
| `web/EvilAliensWeb/wwwroot/` | host page + JS glue (input, music, webcam, overlays) |
| `web/DevServer/` | the no-store dev static host (never shipped) |
| `src_decompiled/` | decompiled reference source (read-only) |
| `extracted/584E07D1/Content/` | game assets unpacked from the package |
| `tools/` | offline asset pipelines + the scripts that DERIVED `Game/` |
| `plans/` | design docs (stage 11 co-op, walls 3D, texviewer, juice, ...) |

## Dev server (`web/DevServer`)

- **Serve via `web/DevServer`, NOT `dotnet run` on the WASM client.** The DevServer stamps `Cache-Control: no-store` on every response, so nothing (index.html, wwwroot JS, `Content/**` textures/shaders/`.dat`/json) is ever served stale — the stock `blazor-devserver` leaves those with no cache header and the browser heuristically caches them (the "I keep hitting long-fixed bugs / a regenerated asset doesn't take effect" trap; `_framework/*` C# was never the culprit). It also force-loads static web assets and serves the custom `.mgfxo`/`.dds`/`.rtex`/`.dat` extensions. The `eaweb` (5280), `eaweb-fresh` (5290) and worktree (`eaweb-wtN`) launch configs in `.claude/launch.json` all run the DevServer, so `preview_start` is cache-proof by default. If you serve any other way the cache trap is back — bust with DevTools → Network → "Disable cache", or `fetch('Content/...',{cache:'reload'})` (a plain reload, even Ctrl+Shift+R, does NOT reliably refetch late-loading content). Production self-heals via ETag revalidation.

## Meridian launcher contract

- **Meridian Workspace** (`github.com/Coamithra/meridian`, private; deployed at `https://haraldmaassen.com/meridian/`) is the "boss key" decoy + multi-game launcher the main menu's Exit hands off to (`MenuScene.mainMenu_ExitSelected` → `Compat/ExitInterop.Quit()` → `eaQuit` in `index.html` → `<MERIDIAN_BASE>index.html?from=evilaliens`; `?from=` is what its "Shut Down" uses to return). Architecture is hub-and-spoke: each game is a standalone repo/site; the only coupling is that URL contract (`MERIDIAN_BASE` game-side, `CONFIG.GAME_ORIGIN` meridian-side — **same-origin and RELATIVE since the 2026-08-01 cutover**: `../meridian/` and an empty `GAME_ORIGIN`, because both now sit under the same web root). To add a game: cover art + one `games.json` entry in meridian, one `eaQuit`-style handoff in the game. **To edit the decoy/launcher, work in the meridian repo** (deploy with its `tools/deploy.py`; prefix `MSYS_NO_PATHCONV=1` in Git Bash).

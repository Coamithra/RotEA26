# CLAUDE.md — web/EvilAliensWeb/Compat/Net (the online co-op net layer)

Distributed-authority state replication (NOT lockstep): each peer owns its own ship completely (input read untouched, zero added latency); the wire carries ship STATE, never inputs; the other peer's ship is an interpolated puppet.

The session is a star: the host is the hub for up to three clients and runs the real world sim; clients mirror its enemies as frozen puppets and settle kills through claims. The game-side half lives in `Game/EvilAliens/` (`NetStatusMenu.cs`, the `Net*` members on game types), the JS half in `wwwroot/webrtc.js` and `index.html`'s `eaNet`, the signaling server in `server/signal/`. Paths below: `plans/`, `tools/` and `server/` are repo-root-relative; `Compat/`, `Game/` and `wwwroot/` are relative to `web/EvilAliensWeb/`.

## Verifying a net change

Build, serve and the general verification rules are in the root `CLAUDE.md`. On top of them:

- `python tools/headless/probes/run_probes.py --build --only "net*"` runs every net probe headlessly. `net_selftests.txt` runs every menu-runnable net self-test (the `eaNet*`-style console suites, as `eval` lines in eahl) as one exit code; its `eval` lines are the list.
- Add a new menu-runnable suite to `net_selftests.txt`, and raise its expected tally when you add checks. Suites are asserted as tallies, never `expect-not FAIL`: an absence assertion passes on a run where the `eval` never happened, and several suites SKIP legs they cannot reach, which is not a pass.
- Pure decisions are covered without a browser by `dotnet run --project tools/sim/logic_probe -- web/EvilAliensWeb/bin/Debug/net8.0` (`ProbeWireEnums`, `ProbeLobbyText` and others).
- Signaling server or `webrtc.js` signaling changes: `python test_signal.py` from `server/signal/`.
- Verify with the `[net]` metrics line and the suites, not screenshots. `pops`, `pupPops`, `buf` and `extrap` from a hidden or unfocused tab are meaningless (a backgrounded tab's rAF drops to about 1 Hz), so any two-tab run about timing or feel needs two focused Chrome windows side by side, each with a fresh `?room=`.
- Read split counters, never their totals: `snapUnk` and `dup` climb in healthy sessions; only `snapBad` and `dupBad` are faults.
- `pupPops` only counts corrections over 100 px, so puppet stutter is invisible to it; judge it against `snapTurn`, and measure smoothness with `python tools/sim/net_puppet_drive_sim.py --smoothness`.
- The JS back-pressure and the real WebRTC path never run in eahl (its `eaRtc` is a stub); a Chrome pass is the only place they run.
- Two-process eahl runs (`tools/sim/net_jip_sync.py`, `net_npeer_smoke.py`) need `eahl --nettime game`: `--nodraw` runs about 17x real time and starves the wire.

## Rules

- Protocol changes are cheap (user ruling): never contort a design to avoid wire bytes. The build-hash handshake refuses any mismatched pairing, so compatibility across builds is a non-goal; if the clean design wants a new event, state extra or spawn extra, put it on the wire.
- Bump `NetSession.ProtocolVersion` whenever a wire layout changes, and add the change to the version list in [docs/protocol.md](docs/protocol.md). The bump is bookkeeping, not compatibility: the handshake refuses any version mismatch, so there is no degradation path to design for.
- Wire indices are append-only, never reordered or reused: the `NetTypeRegistry` order is the wire `typeIdx`, `ControlDevice.Remote` keeps its enum position, every wire enum (`NetBackgroundOp`, `NetFxKind`, ...) is contiguous from 0, and retired message types stay reserved (0x11). `0x00` is the JS pagehide "bye"; C# message types start at 0x01.
- Every wire enum is validated at the decode boundary in `NetProtocol.cs`, nowhere else: never cast a raw wire byte to an enum outside that region, and do not add per-site defaults in consumers. A new wire enum needs its validator there and a row in `logic_probe`'s `ProbeWireEnums`. Policy: REJECT when the value is executed or can reach a save file, CLAMP for presentation-only fields, SENTINEL for browser listings.
- The client trusts the host (user ruling): no client-side defense against host bugs or version drift. Do not add fallback paths to receive code and do not grow malformed-input hardening; what exists stays.
- Every net clock reads real time, never game time scaled by turbo, slow motion or hit-stop: the host stamps observed velocities on real time, so a scaled client clock makes puppets fall behind and snap. The rule is no asymmetric time scaling in a session: `Juice.AddHitStop` is refused while `NetSession.Active`, and the 1up slow motion crosses the wire as `EvSlowmo`.
- The net cores (`NetSession`, `NetPuppets`, `NetImpairment`) reach the clock, dev flags, `WebRtcInterop` and `ServiceHelper` only through `NetHost.Current` (`INetHost`); the headless scenarios inject that seam.
- The stream lane drops and reorders: nothing above `INetTransport` may assume loopback reliability. Send reliable events through `SendEventToPeer` / `SendEventToSessionPeers`, which keep a per-recipient seq; one shared counter opens false `seqGap`s, and `seqGap` 0 is a health bar.
- Slot decisions key off the channel's `PrimarySlot` and `NetSession.LocalPrimarySlot`, never a `ControlDevice.Remote` scan or "the first free slot": with several remote peers the scan is ambiguous, and a ship seated in a slot the wire does not know about silently never replicates.
- Each slot's score has one writer, its owner; double credit for one kill is intended. Before adding a presentation effect, decide whose screen it belongs to: floating scores are gated on `NetSession.OwnsSlot`, which is always true offline, so single-player and couch co-op stay byte-identical.
- The host owns the world. On a client `ComponentBin.Add` swallows any replicable-type add not made by the puppet layer, so a client-side spawn does nothing; the host's copy replicates in.
- Level-script beats replicate at the side-effect primitives (message and unlock banners, `Background` ops, `PlayMusic`/`StopMusic`, the checkpoint callback), never per level: new level or boss code that uses them replicates for free, and a new kind of side effect needs its own hook. The join peer is a guest: `EvUnlock` grants nothing there.
- A receive path that mirrors a local action calls a no-send twin (`Oracle.NetSetSlowmotion` beside `SetSlowmotion`), so a peer can never echo what it received.
- Puppets are frozen for life (`Enabled = false`): anything a type's `Update` does that is neither in the base state nor in its descriptor's extras never happens on a client. Transient beats go through `EvFx` and `INetEntity.NetPlayFx`, with the per-type knowledge on the entity, never on the wire.
- Adding a replicable type: append a descriptor (contract and author rules in the `NetTypeRegistry.cs` header, worked example `Descriptors/UfoDescriptor.cs`), then audit the per-type puppet seams on `AlienDrawableGameComponent`: `NetFrameLocal` (default true; override to false when the type writes `curframe` or recomputes `fps`), `NetSpinPerMs`, `NetScaleLocal`, `NetPathAnchored`, `TryGetNetScriptedVelocity` and `NetDriveExtras`. Local simulation in `NetDriveExtras` uses a private `Random`, never `RandomHelper.Random`, which it would pull from under every other consumer.
- Menu sessions refuse a pairing when either side has `DebugFlags.Active`, so a joiner must boot flag-clean; a scenario that needs a live world boots with `?netallowdebug` beside its `?level=`.
- Without a `?net` flag no `NetSession` exists until a stranger pairs with a listed game, and a plain boot is byte-identical single-player. A single-player game's only server contact is the public listing, gated by the `AllowOnlineJoins` option (default on), no cheats or `DebugFlags.Active`, and a net-eligible level.
- STUN only, no TURN (owner ruling): never self-host coturn, because the shared VPS has no bandwidth budget for relaying game traffic. About 10-15% of NAT pairs get a clean "could not connect". If real-world failure reports land, the candidates are a free-tier managed TURN service in the ICE config, or accepting the failure rate.

## Traps

- Code comments, probes and plans cite "net CLAUDE.md" or "Compat/Net/CLAUDE.md" sections by name. Those sections now live in `docs/`; [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) maps each section name to its doc.
- The docs keep card ids and protocol version numbers in their prose; the board and git history hold the stories behind them, and descriptions there may be stale against the code. Trust the code.
- `?netsim` and every flag in the `DebugFlags.Active` expression make a menu-session joiner refuse its own pairing; on a joiner only `?noattract`, `?signal=`, `?binlog`, `?netlog`, `?netlag=` and `?netloss=` are usable.

## Environment

- Signaling server: `server/signal/` (FastAPI/uvicorn relay, room codes, listings, thumbnails) runs on the shared Hetzner VPS at `/opt/rotea`, unit `rotea`, port 8091 on localhost behind nginx `location /rotea/ws` on `notzelda.haraldmaassen.com`. Health: `https://notzelda.haraldmaassen.com/rotea/health`. It is not deployed on merge; deploy and update steps are in `server/signal/README.md`.
- Local signaling rig: `uvicorn main:app --port 8091` in `server/signal/`, then boot with `?signal=ws://localhost:8091/ws` (with `?net=host` / `?net=join`, add `?rtc` to use the real `WebRtcTransport`).
- STUN is Google's free servers.

## Docs (`docs/`, read when the work touches the topic)

- [ARCHITECTURE.md](docs/ARCHITECTURE.md): the session structure (`PeerChannel`, one ship path) and the map from every section name to its doc.
- [verification.md](docs/verification.md): the core debug flags, the `[net]` metrics line and how to read each counter, the two-tab recipe.
- [transport.md](docs/transport.md): `INetTransport` and its three implementations, the `INetHost` seam, the scenario harness, `net_selftests.txt`, artificial impairment.
- [session.md](docs/session.md): signaling, the menu lobby and handshake, level-end returns to the lobby, the N-peer session, lobby capacity, N=4 hardening, host kick and block.
- [protocol.md](docs/protocol.md): the message layouts and the protocol version list, `EvFx`, wire-enum validation policies, NetIds, decorative swarms.
- [world-authority.md](docs/world-authority.md): host world authority, Level 1's intro cinematic, puppets, world snapshots and self-heal, descriptors, level-script beats, pause and tether, known limits.
- [claims-score-hud.md](docs/claims-score-hud.md): generous claims, unattributed claims, the score, remote pickups, per-slot HUD state, presentation effects, the respawn indicator.
- [roster-slots.md](docs/roster-slots.md): host-allocated roster slots, the death/reset pair, respawn, the remote ship and its shot counter.
- [puppet-motion.md](docs/puppet-motion.md): puppet smoothness, anchored motion, scripted motion, rotation fidelity, the charge-glow aim ease.
- [puppet-fidelity.md](docs/puppet-fidelity.md): the level-3 ruler's body loops, the JunkBoss rock hitbox, level-3 walls, snapshot staleness and scale precision.
- [game-browser.md](docs/game-browser.md): the public game browser, join-in-progress, deep scenery catch-up, room thumbnails.
- [jip-suite.md](docs/jip-suite.md): the two-process join-in-progress suite, its oracle, calibration and mutation matrix.
- Design docs: `plans/stage11-online-coop.md`, `plans/4p-online-coop.md`, `plans/net-game-browser.md`, `plans/net-headless-sim.md`.

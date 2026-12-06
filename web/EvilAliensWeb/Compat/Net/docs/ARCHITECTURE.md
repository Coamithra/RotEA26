# Net layer: map

Paths: `plans/`, `tools/` and `server/` are repo-root-relative; `Compat/`, `Game/` and `wwwroot/` are relative to `web/EvilAliensWeb/`. `NetStatusMenu.cs` lives in `Game/EvilAliens/` but belongs to the net layer. Design docs: `plans/stage11-online-coop.md` (the online co-op stage), `plans/4p-online-coop.md` (the N-peer star), `plans/net-game-browser.md` (browser and join-in-progress), `plans/net-headless-sim.md` (the headless scenarios and the `INetHost` seam).

## Session structure

- **`PeerChannel` + ONE ship path:** the ~20 per-peer singletons (`PeerUp`, liveness, stall, remote pause + kick clock, the granted primary slot, identity token, script gate, event seq, the ship buffer/puppet) live on an internal `PeerChannel` keyed by transport senderId, and `ShipChannel` unifies `FriendChannel` with the primary-remote state -- the static public API is a facade over it. On the wire EVERY ship frame is the slot-keyed `MsgShipState` (34 B, leading slot byte, `ShipFlagPrimary` marks the sender's heartbeat frame); `MsgFriendState` is RETIRED (0x11 reserved). One receive path routes by the flag, one `DriveShip` drives every remote ship; the primary-vs-extra asymmetries (alive-edge vs timeout death, respawn clear vs resume-gap clear) are per-CHANNEL behaviour now. Deliberately BEHAVIOUR-NEUTRAL at 2 peers. Also folded in: `MsgHudState` carries the combo TIMER's remaining time, so the observer's combo readout fades in phase with the owner's.

## Where each section lives

Docs, code comments, probes and plans cite these sections by name, often as "net CLAUDE.md" or "Compat/Net/CLAUDE.md, <section>". Some cite the section names with the card or protocol number they carried then.

| Section | Doc |
| --- | --- |
| Core debug flags (per-feature flags live with their feature) | [verification.md](verification.md) |
| Metrics & verification | [verification.md](verification.md) |
| Transport & artificial impairment | [transport.md](transport.md) |
| Signaling, menu lobby & handshake | [session.md](session.md) |
| N-PEER SESSION | [session.md](session.md) |
| LOBBY & CAPACITY -- the 3-4 player UX | [session.md](session.md) |
| N=4 HARDENING (cited as "STAGE 11.11 HARDENING") | [session.md](session.md) |
| Host kick / block | [session.md](session.md) |
| Protocol, NetIds & the replicable set | [protocol.md](protocol.md) |
| World authority, puppets & snapshots | [world-authority.md](world-authority.md) |
| Level-script beats, reset & victory | [world-authority.md](world-authority.md) |
| Pause, tether & replication follow-ups (cited as "Pause, tether & 11.2 replication follow-ups") | [world-authority.md](world-authority.md) |
| Hardening & known limits | [world-authority.md](world-authority.md) |
| Claims, score & per-slot HUD | [claims-score-hud.md](claims-score-hud.md) |
| Roster slots, seating & the remote ship | [roster-slots.md](roster-slots.md) |
| Puppet SMOOTHNESS | [puppet-motion.md](puppet-motion.md) |
| ANCHORED MOTION -- the motion model on the wire | [puppet-motion.md](puppet-motion.md) |
| SCRIPTED MOTION -- the bosses announce their own velocity | [puppet-motion.md](puppet-motion.md) |
| ROTATION FIDELITY -- two reports, two unrelated causes | [puppet-motion.md](puppet-motion.md) |
| CHARGE-GLOW AIM -- the telegraph sweeps instead of stepping | [puppet-motion.md](puppet-motion.md) |
| BODY LOOPS, A PAUSE AND A GHOST -- the level-3 alien ruler | [puppet-fidelity.md](puppet-fidelity.md) |
| THE SAME ROCKS, A 20%-SMALL HITBOX | [puppet-fidelity.md](puppet-fidelity.md) |
| LEVEL-3 WALLS -- derived scale, and the collision/draw coincidence | [puppet-fidelity.md](puppet-fidelity.md) |
| SNAPSHOT STALENESS + SCALE PRECISION | [puppet-fidelity.md](puppet-fidelity.md) |
| Public game browser & join-in-progress | [game-browser.md](game-browser.md) |
| Room thumbnails -- the browse carousel shows the real game | [game-browser.md](game-browser.md) |
| THE AUTOMATED JOIN-IN-PROGRESS SUITE -- and what it found | [jip-suite.md](jip-suite.md) |

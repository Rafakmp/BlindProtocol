# Blind Protocol — One-Day Freebuff Development Plan

**Goal:** produce the strongest credible Windows build candidate in one focused day, using the existing project rather than rebuilding it. Primary delivery is a clean player-facing path from launch to an online room and into the existing mission.

**Authority:** this plan operationalizes `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md`. It does not authorize unrelated redesign, final-art production, or new gameplay features.

## Definition of done for this sprint

### Must-have (P0)
- The player launches into a real main menu before the lab.
- Main menu actions: **Play Online**, **How to Play**, **Settings**, **Exit Game**.
- Play Online offers **Create Room** and **Join with Code**.
- Existing Relay/Multiplayer Services/NGO room-code implementation is used; no second manager and no LAN/IP player option.
- Host is Hacker; joiners are Field Agents. Two players select Short Mission; three/four select Full Mission. Host-authoritative start rules and readiness are preserved.
- Lobby shows room code, copy feedback, roster/player count, roles, ready/connection state, mission type, and start requirements.
- Loading, cancel/back, invalid/full/expired code, offline/auth/timeout/connection errors and cleanup states are visible and actionable.
- The route from lobby to match and the leave/return route use existing ownership/lifecycle code without duplicate managers or stale state.
- Compile and run current-source EditMode tests; produce a fresh Windows x64 build if the build pipeline is available.

### Should-have (P1), after P0 works
- Escape opens a visible pause menu: Resume, How to Play/Controls, Settings, Leave Session.
- Offline pause restores world/audio state; online pause is local UI only and does not change `Time.timeScale` or pause other players.
- A skippable 2–3 minute tutorial is accessible from main menu and pause, containing only verified controls/mechanics.
- Settings expose Fullscreen and Windowed (Small Screen), persist safely, and support compact layout.

### Polish (P2), only after P0/P1
- Coherent industrial-security visual treatment: graphite/slate, cyan/teal, amber warnings, red alerts; strong contrast and visible focus/hover/pressed/disabled/loading states.
- Layout checks for 1920×1080, 1280×720 and 960×540 where possible without Play Mode.
- Update `TESTING_GUIDE.md`, `IMPLEMENTED_STATUS.md`, and `ONLINE_UX_IMPLEMENTATION_REPORT.md`.

### Explicitly defer
- Full environment, character, animation, material, sound and VFX replacement.
- New gameplay systems, voice, matchmaking browser, persistence, host migration, mobile/controller support.
- Procedural level work or broad architecture refactoring.
- Full 3/4-player manual acceptance unless enough test devices/players are available.

## One-day timebox

| Time budget | Work | Exit condition |
|---|---|---|
| 0:00–0:45 | **Gate A — protect and audit.** Check Git, project/package versions, build scene, bootstrap, all existing menu/session/settings/input systems and current build tools. | Concise verified/missing/unverified table. No changes before audit. |
| 0:45–1:30 | **Gate B — map the existing flow.** Trace current UI startup, `MultiplayerSessionController`, `MultiplayerMenuPresenter`, `Phase5SettingsOverlay`, session events, role/mode authority and cleanup. Choose exact existing extension points. | Written file/class plan; no parallel managers. |
| 1:30–4:30 | **Gate C — P0 boot menu + online lobby.** Main menu, Create/Join by Code, lobby roster/roles/readiness/mission/start, feedback, back/cancel/leave, no player-facing LAN. Reuse existing NGO/MPS/Relay. | Critical path compiles; relevant tests cover transitions/rules/errors/cleanup. |
| 4:30–6:00 | **Gate D — P1 pause and tutorial.** Integrate Escape pause with existing settings/input owner; local-only online pause. Add short tutorial from menu and pause based on actual bindings. | Compile; tests for online pause not touching global time and clean input/cursor restoration. |
| 6:00–6:45 | **Gate E — display and responsive layout.** Fullscreen/windowed-small-screen mode, persistence and safe revert. Prioritize readable controls at target resolutions. | Settings round-trip and static/layout checks where available. |
| 6:45–7:30 | **Gate F — minimal visual pass.** Style functional screens using existing uGUI/TMP and already available licensed assets. No asset-pack downloads. | Consistent, readable screens; no dead buttons or visual-only UI. |
| 7:30–9:00 | **Gate G — validate.** Compile, current-source EditMode tests, inspect diffs, build Windows x64, validate artifact/package/hash. Fix only critical regressions. | Exact command output and a fresh build candidate, or a documented concrete blocker. |
| 9:00–9:30 | **Gate H — handoff.** Update docs, known issues, launch instructions and user acceptance checklist. | Concise report with evidence and pending manual tests. |

The timeboxes are priorities, not permission to fake completion. If P0 takes longer, drop P2 first, then the display polish. Do not sacrifice session cleanup, host authority, compilation or a truthful handoff to squeeze in decoration.

## Implementation order and rules

1. **Audit, don't rewrite.** Start with the current Git tree and actual startup path. Reports may be stale.
2. **Reuse existing architecture.** Extend the existing session controller and runtime uGUI/TMP presenters. Do not replace the bootstrap or introduce a new session/network/pause/settings manager.
3. **Make launch work first.** The build must open a menu, not drop directly into a lab. Keep the existing lab bootstrap as the match entry path.
4. **Room flow:** Create Room initializes/signs in to existing online services, creates a private room and displays the code. Join accepts pasted/case-insensitive room codes. Lobby reflects server-authoritative player roles, ready state and mission variant.
5. **Preserve mission selection:** host = Hacker; joining players = Agents. 2 players total = short; 3/4 total = full. A started full mission never downgrades because a player disconnects. Host loss ends the match; explain this.
6. **Hide LAN from player UX.** Do not delete legacy transport code unless proven safe and necessary. Never use LAN as an online fallback.
7. **Pause ownership:** offline can freeze/restore world and alarm audio; online pause must be a local overlay only. Never change shared `Time.timeScale` online. Input must be blocked/restored correctly.
8. **Tutorial accuracy:** derive controls from live bindings. Explain only mechanics present in the current code.
9. **Asset policy:** use existing files and fallback visuals. No paid downloads, no bulk imports, no new asset importer. Do not replace gameplay roots/colliders/IDs with art prefabs.
10. **Stop scope creep:** do not refactor unrelated systems. Fix only critical bugs that block a complete two-player short mission or the P0/P1 path.

## Online service blocker handling

Check local project linkage, package state, authentication/session initialization and available service status before asking the user to repeat setup. If a Dashboard-only Authentication/Lobby/Relay setting or credentials are unavailable:
- Do not invent an online success or substitute LAN.
- Implement and compile the UI flow and actionable service error/retry states where possible.
- Record the exact missing prerequisite and the smallest user action needed.
- Continue the remaining offline/menu/pause/tutorial/build work.

## Validation constraints

- Do not run Unity Editor Play Mode or launch the player for manual gameplay testing. The user performs visual/runtime testing and two-laptop Relay acceptance.
- Run only tests that exist and are appropriate; distinguish compile from NUnit/EditMode test execution.
- Run current-source compile and relevant EditMode tests. Run `Tools/Build-Windows.ps1` or the repository's actual current equivalent after checking it.
- Validate fresh build output and ZIP; calculate SHA-256. Never reuse the 2026-12-04 hash as evidence for a new build.
- Mark 2-player cross-machine online, 3/4-player behavior, visuals, performance and service provisioning as pending until human evidence exists.

## End-of-day handoff

Report:
- Changed files grouped by menu/lobby, pause/tutorial/display, gameplay fixes, and assets.
- What existed and was reused; what was newly implemented.
- Exact compile/test/build commands and observed results.
- Fresh build path and SHA-256, if produced.
- Known blockers and manual tests for the user.
- Updated `TESTING_GUIDE.md`, `IMPLEMENTED_STATUS.md`, and `ONLINE_UX_IMPLEMENTATION_REPORT.md`.

## Status note, 2026-12-10 (the plan above is unchanged)

P0, P1 and P2 items are implemented. Still open: creating and joining a real Relay room by code, a two-computer short mission, and human checks of pause, tutorial and display switching. See `ONLINE_UX_IMPLEMENTATION_REPORT.md`, last section.

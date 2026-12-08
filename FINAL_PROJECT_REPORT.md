# Blind Protocol — Consolidated Project Report and Completion Plan

**Updated:** 2026-12-08  
**Overall status:** Not complete. The project has an implemented greybox mission and a Windows x64 candidate, but the requested start menu, polished player-facing flow, completed asset replacements, and human online acceptance are still open.

This file consolidates the Phase 1–5 reports, the 2026 quality audit/report, and the development-plan handoffs. It is the single project status and next-work handoff. It does not replace `GDD.md`, `PHASE_1_SPEC.md`, `ASSET_POLICY.md`, `ASSET_REPLACEMENT_LIST.md`, `ASSET_LICENSES.md`, `PHASE_5_ACCEPTANCE.md`, `TESTING_GUIDE.md`, or the machine-readable release evidence.

## Summary

Blind Protocol is an asymmetric co-op stealth game for one Hacker and one to three Field Agents. The current project includes a runtime-generated laboratory, first-person Agent controls, guards and alerts, Hacker map/camera/door/objective tools, mission systems, NGO multiplayer code, local settings, and release tooling.

The project is still a prototype. The current player-facing UI is basic and does not provide the expected launch experience. The user requires a real start menu to create or join online rooms, an in-menu tutorial, a pause menu, an exit action, and fullscreen plus compact windowed play. Remaining environment, character, material, UI, and audio replacements are not complete. Real online play has not been accepted on two laptops.

The latest available Windows build was built on 2026-12-04. Its package was refreshed with documentation on 2026-12-08, but the game itself was not rebuilt or launched during that documentation refresh. It is an interim candidate, not a finished release.

## User decisions and scope

- Target: Windows x64 co-op.
- Use online rooms joined by a Unity-generated code through the existing Multiplayer Services/Relay and NGO architecture.
- LAN/IP joining is out of scope. Do not show LAN as a game mode or spend acceptance effort on it. Legacy LAN source and LAN rows in the old release schema still exist; update or safely isolate those in later implementation work instead of treating them as accepted requirements.
- Host is Hacker. Joining players are Field Agents. Two total players use the short mission. Three or four total players use the full mission, which requires two distinct Field Agents for the biometric switch.
- Host migration is not implemented; host loss ends the match. Communicate this clearly unless a later approved change adds migration.
- User will perform game/runtime acceptance, including two-laptop testing. The assistant must not enter Editor Play Mode or launch the player for manual testing.
- Mechanics and online flow must be complete before final 3D asset replacement. UI can be visually polished after its interactions and responsive layout work.
- No paid assets, new packages, or paid cloud services without approval. Keep asset licenses with imported files.

## Verified project baseline

Prior audits report Unity **6000.5.6f1**, URP **17.5.0**, Input System **1.20.0**, NGO **2.13.3**, Multiplayer Services **2.4.1**, Unity Transport **2.7.4**, AI Navigation, uGUI, and TextMesh Pro. The build scene is `Assets/Scenes/SampleScene.unity`; `M1LabBootstrap` constructs the lab at runtime. Re-check manifests and package locks before relying on a version-specific API.

Existing systems to extend rather than duplicate:

- `MultiplayerSessionController`: online sessions, Relay/NGO integration, role and mission state, join/reconnect/leave behavior, plus legacy LAN code.
- `MultiplayerMenuPresenter`: runtime uGUI/TMP network panel with F8-era controls. This is not a verified main menu or a finished room flow.
- `Phase5SettingsOverlay`: runtime settings and pause-related behavior, currently accessed through F10/F9 controls. It is not the requested Escape-driven pause/menu experience.
- `PrototypeHudPresenter`: current Hacker/Agent gameplay presentation.
- `PrototypeGameManager`, mission/layout assets, authoritative state, and world components: preserve their mission rules, stable IDs, ownership, interaction roots, colliders, and network authority.

The working tree was already dirty before this documentation consolidation, with modified Unity settings/package files and many untracked project/assets files. Preserve them. Do not reset, clean, or overwrite unrelated changes.

## Phase history

| Phase | Work recorded in prior reports | Current status |
|---|---|---|
| 0 — Prototype stabilization | Split prototype responsibilities, added state tests, validation, IDs, and reset behavior. | Marked complete in the 2026-11-09 development plan. This is historical source evidence, not current whole-game acceptance. |
| 1 — Offline core loop | Shared lab/map layout; Agent movement, flashlight, interactions; hacking, chemistry/carry/breakage/delivery; distinct-Agent Two-Man Switch; extraction. | Implemented. Quality, physical interaction, and full playthrough acceptance were reopened and remain user-facing checks. |
| 2 — Guards and alert | Four guard roles, NavMesh patrol, vision/LOS, flashlight/noise suspicion, investigation, doors as obstacles, one-shot Red Alert and alarm/light feedback. | Implemented in greybox. Guard pace, perception, door response, lighting, and alarm mix still need human tuning. |
| 3 — Hacker and escape | uGUI/TMP tactical map, feeds, objectives, alerts, guard/door/hack/chemistry controls, camera outages, temporary door faults, and extraction feedback. | Implemented. Visual layout, live feeds, physical flow, and legibility need current manual review. |
| 4 — Multiplayer | Private code sessions, Relay/NGO, host-authoritative state and commands, role assignment, short/full mission, reconnect grace, host-loss behavior, and legacy direct LAN. | Incomplete until actual online sessions and cross-client gameplay are accepted. LAN is excluded from the current requested product scope. |
| 5 — Content/settings/release tooling | Difficulty profiles, rebinding, accessibility settings, diagnostics, build packaging, release checker, current short/full mission selection. | Source implementation exists. Current release gate is `PendingAcceptance`; gameplay, performance, online, and accessibility evidence remains incomplete. |
| 6 — Final presentation/assets | Replace greybox environment, characters, materials, UI art, sound, and effects. | Not complete. Do not claim final art or full asset replacement. |

## Quality audit: findings and remediation status

The 2026-11-10 audit identified correctness and authority risks, disconnected geometry/map/nav data, unreachable patrol destinations, weak room variety/landmarks, limited interaction feedback, unreadable Hacker panels, wasteful camera rendering, and missing production presentation.

Later reports record fixes or improvements for movement/gravity and crouch checks, input/menu ownership, shared lab/map data, door placement, guard memory and patrol arrival, per-Agent cargo ownership, server-side identity/command validation, bounded pose handling, fragmented state messages, connection cleanup, host correction acknowledgements, capture recovery, room-slot expiry, unique Agent IDs, settings/input persistence, and feedback.

These are source-level improvements, not proof of correct play on real clients. Remaining architectural and player-facing risks:

- Multiplayer authority, latency correction, reconnect, host loss, and room expiry have no current human cross-machine acceptance.
- The project has a network overlay but lacks the requested integrated launch-to-room menu flow.
- Hacker/Agent panels, HUD, pause, and settings still need a consistent visual hierarchy and actual resolution/readability checks.
- Runtime-generated room shells and most characters/props remain greybox or partially replaced. Asset file presence/build success does not prove the right assets render or fit.
- Exact visuals and sound levels are unreviewed. Real lighting, material response, camera feeds, UI scaling, and audio need user review.
- Network and objective state still live close to prototype manager code. Before major scale-up, keep authoritative state, network adaptation, presentation, and mission data separated without broad rewrites.
- Host migration, process-restart reconnect, voice, matchmaking browser, progression, and mobile/controller support are not part of this delivery unless separately authorized.

## Validation record

All counts below are historical and refer to the source and date in their original reports. Do not present them as tests of the December 2026 candidate.

| Evidence | Recorded result | Limit |
|---|---|---|
| Phase 1 Unity EditMode | 21 passed, 0 failed. | Historical deterministic/component coverage. |
| Phase 1 Unity PlayMode | 4 passed, 0 failed. | Historical; covered bootstrap, movement, interaction, role switch, and objective flow. |
| Phase 2 Unity EditMode / PlayMode | 27 / 27 and 5 / 5 passed. | Historical guard state/navigation and alert evidence. Physical pacing still needed review. |
| Phase 3 Unity EditMode / PlayMode | 30 / 30 and 6 / 6 passed. | Historical UI/escape coverage. Does not prove current visual quality or runtime feeds on the release build. |
| 2026-11 quality pass | 39/39 EditMode; focused navigation 1/1. An earlier 10-test PlayMode regression passed before subsequent fixes. | The expanded 11-test suite was not rerun on that final source. Graphical review remained manual. |
| Phase 5 historical EditMode | 67/67 passed on 2026-11-12. | Predates later LAN/asset changes and is not current-source acceptance. |
| Phase 5 C# assembly compilation | Later runtime and EditMode-test assemblies compiled with 0 warnings and 0 errors. | Compilation only; no NUnit run, Unity import, player, or network behavior proven by this check. |
| Release-checker fixtures | 11/11 synthetic checker cases passed. | Tests the gate tool's pending/pass/failure logic; not gameplay or service tests. |
| Windows x64 build | Unity Build Profiles succeeded on 2026-12-04; 0 build errors. | The player was not launched. The successful build does not prove UI, services, assets, mission behavior, or multiplayer. |

No assistant-driven Editor Play Mode or standalone gameplay test was performed for the current handoff. Do not infer runtime success from older PlayMode tests or the build receipt.

## Current build and release gate

Current candidate package:

- Folder: `Builds/BlindProtocol-Windows-20261204-160245/`
- Archive: `Builds/BlindProtocol-Windows-20261204-160245.zip`
- Executable: `BlindProtocol.exe`
- Unity: `6000.5.6f1`; target: `StandaloneWindows64`; build result: succeeded, 0 errors.
- Executable SHA-256: `E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596`
- ZIP SHA-256: `FE1F57652E6205E4ADC287D1A1B79BD9B053F2FD9FDB05404AA282E44790EF0B`
- Build receipt time: `2026-12-04T20:16:24Z`; source tree was dirty at build time. The archive's previous documentation was refreshed on 2026-12-08 before this consolidation. This new report has not been copied into the existing archive, and the executable was not rebuilt on 2026-12-08.

`Logs/final-development-current-gate.json` is dated 2026-12-04 and reports **PendingAcceptance**. Build passed. EditMode, startup/runtime, offline gameplay, accessibility, restart/difficulty, performance, soaks, and multiplayer are pending. The mission-design decision is recorded as resolved. `PHASE_5_MANUAL_RESULTS.json` still has null gameplay and multiplayer outcomes; its LAN rows belong to the old scope and must not be treated as required user testing under this plan.

Unity project linkage and package presence were observed, but current Dashboard Authentication/Lobby/Relay provisioning and a successful service session are not proven by those facts. Check current service evidence before asking the user to repeat setup or claiming online readiness.

## Remaining assets

`ASSET_REPLACEMENT_LIST.md` is the item-level tracker; `ASSET_LICENSES.md` is the source/license register. Existing CC0 archives and selected files are present. Prior audits found the currently referenced computer/console, chemistry station, extraction, camera-fixture, door-frame/panel, crosshair, menu-button, and door-audio resource paths on disk. The build confirms those files do not prevent packaging; it does not confirm Unity import, successful runtime loading, visual quality, or audio wiring.

Still open or requiring visual acceptance:

- Complete modular room/corridor/door shells, room-specific prop dressing, navigation landmarks, and environmental material consistency.
- Field Agent and guard models/rigs/animations that fit the industrial style.
- Full menu/lobby/pause/tutorial/HUD visual system, icons, readable type, responsive panel art, and status animation/feedback.
- Complete material maps, lighting/emissive tuning, and missing objective, interaction, warning, footstep, door, and ambience audio hooks.
- Verify each imported asset's scale, orientation, materials, license, visual-root placement, and fallback behavior. Keep colliders, IDs, network roots, interaction anchors, and map geometry on existing gameplay objects.

Use existing licensed assets first. Do not bulk-import unused archives or add a GLB importer solely for optional models. Asset status must distinguish `missing`, `copied`, `imported`, `wired`, and `visually accepted`.

## Next development sequence

This replaces the LAN-focused plan. Work one gate at a time, preserve all existing changes, and record the exact evidence in this file. Do not mark the game complete until the current build and user acceptance gates pass.

### 1. Re-audit the live project

Trace the startup scene and actual player launch; inspect the current UI, session/service lifecycle, input ownership, settings, mission rules, `git status`, build scripts, assets, release checker, and latest receipts. Identify what already works and extend it. Do not install packages during the audit.

### 2. Build the online start-to-room flow

The first usable build screen must be a main menu with **Play Online**, **How to Play**, **Settings**, and **Exit Game**. Play Online opens **Create Room** or **Join with Code**. Build on the existing MPS/Relay/NGO path. Include progress/cancel/error feedback, room-code copy, player roster/roles/readiness, clear start requirements, and clean leave/back paths. Host is Hacker; clients are Field Agents. Two players show the short mission; three/four show the full mission. Hide LAN/IP options in every shipped screen; do not delete legacy transport code without proving removal is safe.

### 3. Add the usable pause, tutorial, and display flow

Escape opens a visible pause menu with Resume, How to Play/Controls, Settings, and Leave Session. Offline pause restores world/audio state. Online pause is local UI only; it must not change global time scale or pause the host. Integrate with existing input/settings ownership.

The short 2–3 minute tutorial is reachable from the main menu and pause menu. It must describe verified roles, room-code joining, controls, mission variants, objectives, feedback, and host-loss behavior. Add Fullscreen and Windowed (Small Screen) modes with responsive layouts at 1920×1080, 1280×720, and 960×540. Keep text legible and controls navigable; do not add mobile scope.

### 4. Make the UI coherent and polished

Use existing uGUI/TMP conventions. Create a clear industrial-security style with readable hierarchy, restrained graphite/slate panels, cyan/teal navigation, amber warnings, red alerts, and visible focus/hover/pressed/disabled/loading states. Keep live labels/codes as text, use licensed sprites selectively, and make menu/lobby/tutorial/pause/HUD feel related. Prove function before spending time on decoration. Visual acceptance remains pending until the user views the game.

### 5. Close mechanics and online code acceptance

Review every mechanic that blocks a complete two-player short mission: movement/flashlight/interactions, Hacker map/cameras/remote doors/hack queue, PCs, chemistry, carrying/breakage, guards/alerts, and extraction. Preserve host authority and current mission rules. Verify services from available project/Editor/CLI evidence before asking the user for an external Dashboard action.

Use suitable current-source compilation and EditMode coverage without entering Editor Play Mode. The user then tests two laptops: host creates a room and shares the code; client joins; confirm Hacker/Agent roles, both clients see movement and objective state, complete the short mission, extract, open/close local pause without pausing the remote simulation, leave cleanly, and relaunch. Test separate Internet connections when possible. Three/four-player full mission acceptance remains pending until additional clients are tested.

Before this gate passes, do not replace all final environment/character art. Fix critical gameplay issues first.

### 6. Finish approved asset replacements

After mechanics are accepted, replace approved greybox environment/character/prop/material/audio/UI items from the existing CC0 sources in small batches. Keep art under visual children and retain safe fallbacks. Record each source and exact license. Check import, scale, orientation, materials, runtime path, readability, performance, and gameplay regression. Do not mark an item accepted from file presence alone.

### 7. Produce release candidate and handoff

Build a fresh Windows x64 artifact from current source. Verify the receipt, required package files, ZIP integrity, and SHA-256. Refresh `TESTING_GUIDE.md` to match the implemented start menu and online flow. Keep `PHASE_5_MANUAL_RESULTS.json` outcomes null until actually tested. The release checker and acceptance schema must be updated so LAN is not a release requirement. Report remaining 3/4-player, visual, performance, service, and manual checks plainly.

## Retained project references

- `AGENTS.md`: repository-wide agent instructions.
- `GDD.md`, `PHASE_1_SPEC.md`: design and original milestone acceptance.
- `ASSET_POLICY.md`, `ASSET_REPLACEMENT_LIST.md`, `ASSET_LICENSES.md`: asset constraints, replacement tracker, and licenses.
- `TESTING_GUIDE.md`: player-facing test instructions; update when the new UI is implemented.
- `PHASE_5_ACCEPTANCE.md`, `PHASE_5_MANUAL_RESULTS.json`, `Tools/Check-Release.ps1`: current budgets/evidence schema/checker. The multiplayer schema still has legacy LAN rows and needs online-only migration.
- `Tools/Build-Windows.ps1`: Windows player packaging. It should ship this consolidated report rather than deleted phase/quality reports.

## Removed-document coverage

This consolidation absorbs the durable findings and status from `PHASE_1_REPORT.md`, `PHASE_2_REPORT.md`, `PHASE_3_REPORT.md`, `PHASE_5_REPORT.md`, `QUALITY_AUDIT.md`, `QUALITY_REPORT.md`, `DEVELOPMENT_PLAN.md`, `FINAL_DEVELOPMENT_PLAN.md`, and `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md`. Removed obsolete prompts: `CODEX_PHASE_1_PROMPT.md`, `NEXT_MILESTONE_PROMPT.md`, and `PHASE2PROMPT.md`. Their deletion does not remove scripts, tests, assets, licenses, machine-readable results, or the player testing guide. The historical build folder and ZIP remain untouched.

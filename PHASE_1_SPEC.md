# Phase 1 — Playable Laboratory Prototype

## Goal
A playable **single-player** Unity prototype: one Field Agent explores a greyboxed industrial lab, uses flashlight/interactions, encounters four differentiated guards, and can trigger a centralized 0–100% alert system and basic Red Alert.

## Out of scope
No networking/multiplayer, Hacker interface/map/voice, PC hacking puzzles or prioritization, chemical synthesis/transport, Two-Man Switch, final escape sequence, strategic guard spawning, camera degradation, door glitches, final art, or purchased/downloaded asset packs.

## Asset policy
Use Unity primitives, ProBuilder, and simple placeholder materials. Reuse only suitable assets already in the project. Do not download, purchase, or import asset packs; create no final models, animations, textures, or audio. Keep gameplay logic separate from visual representation so placeholders can be replaced by prefabs. Document every placeholder in `ASSET_REPLACEMENT_LIST.md`.

## Architecture
Inspect first; preserve existing conventions. Prefer modular components, inspector-configurable values, clear naming, decoupled events/interfaces, and separation of perception/decision/movement and gameplay/UI. Avoid unnecessary abstractions/dependencies. Keep future networking in mind but add no networking code.

Suggested root: `Assets/_Project/{Scenes,Scripts/{Core,Player,Interaction,AI,Alert,UI},Prefabs/{Player,Environment,Guards},Materials,Settings,Tests}`. Adapt if equivalent folders exist.

## M0 — Audit (before edits)
Report Unity version, render pipeline, packages, input setup, scenes/folders/scripts, Git status, available Editor/CLI validation, and compatibility risks. Check Input System, ProBuilder, AI Navigation, TextMeshPro, Unity Test Framework. Install only missing, compatible, necessary packages; explain changes. Do not make destructive changes. After audit, proceed unless blocked by an essential decision or dependency.

## M1 — Lab, Agent, flashlight
- Navigable industrial blockout: starting area, connected corridors, ≥3 distinguishable rooms, walls/floors/ceilings, door openings, patrol space, placeholder locations for future PCs/labs/extraction.
- First-person controller: WASD, mouse look, sprint, optional crouch, gravity/collision; configurable values. Escape releases cursor.
- F toggles camera-attached flashlight; configurable range/intensity; expose state/beam data for guard perception.
- Minimal crosshair and flashlight status UI.
- Validate scene load, movement, collision, sprint, camera and flashlight.

## M2 — Interactions
- Reusable camera-raycast interaction system, configurable range, prompt, E to interact.
- Doors open/close, block movement when closed, expose state and a public control interface for future Hacker control.
- Placeholder computers open/close a simple terminal panel and expose state for future hacking. No hacking puzzle.
- Validate prompts, multiple independent objects, door collision/state, computer panel.

## M3 — Four guards and stealth
- Exactly four guards with independent patrol routes; use NavMesh/AI Navigation if compatible.
- Distinct simple profiles: Chaser (last known position), Ambusher (interception point), Flanker (alternate approach), Patrol Specialist (coverage/investigation).
- Separate perception, decision/state, and movement.
- Configurable FOV/range and line-of-sight; detect flashlight exposure and noise events; suspicion, investigate last known position, lose sight, return to patrol.
- Expose guard position/state for future Hacker-map integration.
- Validate patrol/navigation, each detection source, loss of sight, investigation and return.

## M4 — Alert and basic Red Alert
- Central alert 0–100; configurable increases from justified events (detection, flashlight exposure, noise/security incidents). Add decay only if consistent with the GDD.
- Alert-change and Red-Alert events; percentage UI with normal/warning/critical states.
- At 100%, trigger once: alarm placeholder, red lighting if feasible, notify all guards, switch passive patrol to basic pursuit.
- No final escape or advanced strategic spawning.
- Validate increments, UI, threshold, one-time activation and all four guard transitions.

## Done when
User can load the lab, move in first person, sprint/crouch if implemented, toggle flashlight, interact with doors/computers, encounter four distinct guards, be detected by sight/flashlight/noise, see alert increase, and trigger basic Red Alert with guards pursuing.

## Required docs
`FINAL_PROJECT_REPORT.md`: consolidated phase history, features, scene/run instructions, controls, scripts/prefabs/packages, tests actually performed, known issues, and incomplete work.
`ASSET_REPLACEMENT_LIST.md`: every placeholder and eventual replacement.

Never claim tests passed unless run. If Editor unavailable, distinguish code inspection/compilation from in-Editor playtesting and give exact manual test steps.

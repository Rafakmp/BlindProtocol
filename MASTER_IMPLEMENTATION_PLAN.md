# BLIND PROTOCOL — MASTER IMPLEMENTATION PLAN
## Controlled gameplay stabilization, stealth improvement and visual polish

Act as a senior Unity gameplay programmer and technical director. You are now responsible for implementing the approved improvements to the existing Blind Protocol project.

Your job is to turn the existing prototype into a reliable, visually convincing futuristic stealth-game demo while preserving its current architecture and functionality.

This is an IMPLEMENTATION task, not another redesign or audit.

---

# 1. PROJECT

Project: Blind Protocol

Path:
`C:\BP\BlindProtocol`

Unity project. Use the exact version recorded in:
`ProjectSettings/ProjectVersion.txt`

IMPORTANT:
Previous reviews disagreed about the Unity version:
- Copilot reported 6000.5.6f1.
- Solar reported 6004.5.6f1.

Verify the actual file. Do not upgrade or change Unity versions.

Known technologies:
- Universal Render Pipeline.
- Netcode for GameObjects.
- Unity Multiplayer Services.
- Unity Input System.
- uGUI.
- TextMeshPro.

Hardware:
- Intel Core i7-12700.
- 16 GB RAM.
- Intel UHD Graphics 770 integrated GPU.
- No confirmed dedicated graphics memory.

Target: stable, playable performance, aiming for 1080p/60 FPS if achievable. Never fabricate benchmark results.

---

# 2. GAME DESIGN

Blind Protocol is an asymmetric cooperative stealth/heist game.

One Hacker supports up to three Field Agents.

## Field Agent

- First-person infiltration.
- Stealth and guard avoidance.
- Terminal interactions and hacking requests.
- Chemical synthesis and cargo delivery.
- Mission objectives and extraction.

## Hacker

- Cybersecurity workstation.
- Top-down facility map.
- Agent and guard tracking.
- Hacking requests and authorization.
- Camera and door monitoring.
- Objective and alarm monitoring.
- Assistance during extraction.

The two roles must retain different mechanics and interfaces while sharing a consistent visual identity.

---

# 3. NON-NEGOTIABLE PROTECTED SYSTEMS

These systems must remain functional throughout implementation:

1. Online multiplayer and room/lobby flow.
2. Offline solo testing.
3. Offline Agent/Hacker role switching.
4. Online role restrictions.
5. Mission objectives and progression.
6. Terminal hacking and authorization.
7. Chemistry and reagent lifecycle.
8. Extraction and mission completion.
9. Existing guard AI and navigation.
10. Cameras, doors, alerts and stealth.
11. Menus, settings and input rebinding.

## Architecture preservation

The existing project already contains substantial gameplay architecture.

Important owners include:
- `M1LabBootstrap`
- `PrototypeGameManager`
- `MultiplayerSessionController`
- `AuthoritativeSessionState`
- `HackingQueueState`
- `ObjectiveState`
- `ChemicalLifecycleState`
- `EscapeState`
- `GuardAI`
- `GuardPerception`
- `GuardDecision`
- `AgentController`
- `AgentFlashlight`
- `PrototypeHudPresenter`
- `TutorialOverlay`
- `RuntimeModelVisual`

Verify exact paths before modifying anything.

Preserve existing systems and extend them when possible.

Do not introduce duplicate gameplay managers, mission managers, networking systems, extraction systems or UI frameworks.

Do not perform unrelated refactoring.

Do not upgrade packages.

Do not replace the entire scene architecture.

Do not modify networking command formats or snapshots without understanding and testing their compatibility.

---

# 4. EXECUTION RULES

IMPORTANT: WORK ON ONE TASK AT A TIME.

Do not implement the entire roadmap in one response.

Do not delegate simultaneous code modifications to multiple agents.

Read-only file discovery may be delegated when helpful, but only one implementation task may modify project files at a time.

Before every task:

1. Read the actual source code involved.
2. Verify that the reported defect still exists.
3. Identify dependencies.
4. Check existing tests.
5. Inspect Git status.

Do not:
- Reset, clean, stash, checkout or overwrite existing user changes.
- Delete assets or scenes.
- Remove working systems just to simplify implementation.
- Modify unrelated files.
- Invent classes, methods or tests.
- Claim testing that was not performed.

When a defect is already fixed, report the evidence and do not rewrite the working implementation.

If a task requires a major architectural change, stop and explain why before proceeding.

If runtime testing is unavailable, explicitly distinguish source inspection and automated tests from actual gameplay verification.

---

# 5. TASK ROADMAP

## PHASE 0 — Establish the implementation baseline

Before modifying anything:

1. Verify the Unity version from ProjectVersion.txt.
2. Check Git branch and working-tree status.
3. Identify existing uncommitted changes and preserve them.
4. Locate the actual files for the tasks below.
5. Identify the current test assemblies and available relevant tests.
6. Determine whether the Unity Editor or Unity test tools are available.
7. Report whether the current project can be safely modified.

Do not launch a full project-wide audit again.

Do not spend time rereading every script.

Inspect only the files needed for the first implementation task.

## PHASE 1 — Repair critical interaction and mission clarity

### BP-01: Fix terminal hacking request feedback

Priority: P0.

Relevant systems:
- `HackingQueueState`
- `PrototypeGameManager`
- `PrototypeWorldComponents`
- `MissionInteractionRules`
- `PrototypeHudPresenter`

Expected behavior:

When an Agent requests a terminal hack:

1. The terminal changes immediately from available to requested.
2. The Agent prompt changes from "Request hack" to a pending/queued state.
3. The Hacker receives a clear incoming request.
4. When the Hacker activates it, both roles show processing.
5. When completed, the terminal displays completion.
6. Duplicate requests are rejected visibly.
7. A completed request cannot increment the objective twice.

Use the actual existing request state and queue architecture.

Do not introduce a new hacking system.

Do not implement the Hacker puzzle in this task.

Acceptance criteria:

- One request creates one queue entry.
- Duplicate requests do not create duplicate entries.
- Agent and Hacker display consistent request state.
- Completion occurs exactly once.
- Existing online authority rules remain intact.
- Offline behavior remains functional.

Add or update focused tests.

### BP-02: Repair tutorial progression

Priority: P0.

Relevant systems:
- `TutorialOverlay`
- `MissionInteractionRules`
- `PrototypeGameManager`
- Existing interaction and objective events.

Expected behavior:

- Tutorial steps advance from actual mission events.
- The tutorial never waits indefinitely after a completed interaction.
- Steps are not repeated after completion.
- The Agent receives one clear instruction and one control hint at a time.
- Hacker-specific instructions are shown when appropriate.
- Tutorial can be skipped and restarted if compatible with the existing system.
- Tutorial does not interfere with pause menus or multiplayer role restrictions.

Do not use arbitrary timers as substitutes for actual objective completion.

Acceptance criteria:

- Tutorial progresses through its complete intended sequence.
- It does not remain stuck after a valid mission action.
- Restarting the tutorial does not corrupt mission state.
- Existing mission behavior remains intact.

### BP-03: Verify and stabilize offline Agent/Hacker switching

Priority: P0.

Relevant systems:
- `PrototypeGameManager`
- `MissionInteractionRules`
- `PrototypeHudPresenter`
- Existing input ownership logic.

Expected behavior:

- Offline pressing Tab switches between Agent and Hacker views.
- Agent movement stops while using the Hacker interface.
- Switching back restores Agent controls.
- Mission progress remains unchanged.
- Online players cannot switch to another role locally.
- Cursor locking and menu ownership remain correct.

If this feature already works, do not rewrite it. Only repair verified defects.

Acceptance criteria:

- Offline switching works repeatedly.
- Online role restrictions remain.
- No accidental mission reset.
- No cursor or movement ownership bugs.

---

## PHASE 2 — Complete the escape and failure experience

### BP-04: Add the two-minute red-alert countdown

Priority: P0.

Relevant systems:
- `EscapeState`
- `PrototypeGameManager`
- `MultiplayerSessionController`
- `AuthoritativeSessionState`
- `PrototypeHudPresenter`

Important existing behavior:

`EscapeState` already handles escape activation, completion, camera cycling and door cooldown/failure behavior.

`PrototypeGameManager` already activates escape from the red-alert path.

Extend these systems instead of replacing them.

Expected behavior:

1. Countdown starts exactly once when fully activated red alert begins.
2. Countdown duration is 120 seconds.
3. Countdown remains active during the escape phase.
4. HUD displays the remaining time.
5. Countdown expiry produces a mission failure.
6. Camera outage and door mechanics continue to operate independently.

Multiplayer requirements:

- Host/server authority determines the actual countdown and failure.
- Clients must not independently decide mission failure.
- Clients may display a synchronized remaining-time value.
- Use the existing network snapshot architecture.
- Do not introduce conflicting local timers.

Inspect the existing time source and network synchronization before choosing the implementation.

Acceptance criteria:

- Countdown begins only at full red alert.
- It begins once.
- Remaining time is accurate.
- Expiry triggers failure once.
- Online clients display consistent state.
- Existing camera and door behavior remains functional.

Add focused state tests.

### BP-05: Implement mission failure and physical extraction validation

Priority: P0.

Relevant systems:
- `EscapeState`
- `PrototypeGameManager`
- `PrototypeWorldComponents`
- `PrototypeHudPresenter`
- Existing menu/pause presentation.

Important:

There is already a `PrototypeExtraction` interactable and existing extraction routing.

Do not create a duplicate extraction manager.

First inspect whether the existing extraction interaction actually requires Agents to physically pass through an exit door.

Required behavior:

- Mandatory objectives must be complete before escape is permitted.
- The exit becomes visually available.
- Agents must physically reach and pass through the designated exit door, not merely stand near an arbitrary map marker.
- Preserve existing extraction eligibility rules, including the full-mission two-Agent requirement.
- Completion must remain network-authoritative.

Failure UI:

When the countdown expires:

- Stop mission actions.
- Show a clear Mission Failed screen.
- Show the reason for failure.
- Show objective progress.
- Provide an offline restart option.
- Provide a return-to-menu option.
- Online restart must not reset a shared match from one client's local UI.

Acceptance criteria:

- Escape cannot complete before required objectives.
- Required physical exit condition is respected.
- Countdown expiry triggers the losing state.
- Offline restart resets mission state.
- Online leave/restart follows existing session authority.

Keep the screen simple, polished and readable.

---

## PHASE 3 — Improve stealth and guard behavior

### BP-06: Add proper searching and return-to-patrol behavior

Priority: P1.

Relevant existing systems:
- `GuardAI`
- `GuardStateModel`
- `GuardDecision`
- `GuardLocomotion`
- `GuardPerception`
- `PrototypeGuard`

Important correction:

The existing perception system already includes field of view, detection distance, raycasting/occlusion and flashlight-related checks.

Do not replace it with another perception system.

Do not rewrite guard AI from scratch.

Extend the existing state model with:

- Searching.
- ReturningToPatrol.

Expected behavior:

- Patrol guards follow existing routes.
- Suspicious guards investigate evidence without automatically entering rooms.
- Investigating guards approach a relevant evidence position.
- Searching guards inspect a bounded last-known position.
- Searching is time-limited.
- Guards return to existing patrol routes after losing evidence.
- Active pursuit requires stronger evidence or existing red-alert conditions.

Important design rule:

**A guard must not enter a room merely because it became suspicious.**

Use the existing evidence and suspicion logic where possible.

Do not add arbitrary detection ranges, thresholds or multipliers without testing.

Preserve role differences, NavMesh behavior and existing red-alert logic.

Acceptance criteria:

- Existing bounded perception remains.
- Wall occlusion still works.
- Guards investigate relevant evidence.
- Guards do not enter unrelated rooms because of low suspicion.
- Searching ends.
- Guards return to patrol.
- Existing red-alert behavior remains functional.

Update tests for all affected transitions.

---

## PHASE 4 — Improve the Hacker interface and visual identity

### BP-07: Improve Hacker tactical map readability

Priority: P1.

Relevant system:
- `PrototypeHudPresenter`
- Existing tactical map and drawing code.

Do not build a second map system.

Improve the existing map to distinguish:

- Friendly Agents.
- Guard patrols.
- Suspicious/searching guards.
- Pursuing guards.
- Cameras.
- Doors.
- Incomplete terminals.
- Requested/processing/completed terminals.
- Chemistry stations.
- Objectives.
- Extraction.
- Room names.

Use shape AND color, not color alone.

Suggested palette:

- Cyan: friendly Agent.
- Amber: suspicious/utility.
- Red: danger and pursuit.
- Violet: chemistry.
- Green: completed/extraction.
- Grey: inactive/unavailable.
- White: neutral facility information.

Add a compact persistent legend.

Avoid adding unnecessary decorative UI.

Acceptance criteria:

- Markers are clearly distinguishable.
- Room names are readable.
- Terminal states are obvious.
- The Hacker can understand the current mission without reading source/debug information.
- Layout works at 1280×720 and 1920×1080.

### BP-08: Apply a restrained shared UI visual system

Priority: P1.

Relevant systems:
- `PrototypeHudPresenter`
- `MainMenuPresenter`
- `MultiplayerMenuPresenter`
- `PauseMenuPresenter`
- `Phase5SettingsOverlay`

Use a consistent futuristic medical/security workstation style.

Suggested palette:

- Background: `#071014`
- Graphite panel: `#101A20`
- Raised panel: `#18262D`
- Main text: `#E8EFF2`
- Muted text: `#91A1A8`
- Cyan: `#67D9F0`
- Success: `#73E39A`
- Amber: `#F2B84B`
- Danger: `#F04F45`
- Chemistry: `#A88BF2`

Prioritize:
- Readable text.
- Clear hierarchy.
- Consistent buttons.
- Good disabled/selected states.
- Professional notifications.
- Clear objective and alarm feedback.

Preserve all existing menu, settings and input-rebinding functionality.

---

## PHASE 5 — Environment and performance polish

### BP-09: Add modest environmental dressing

Priority: P1.

Relevant systems:
- `M1LabBootstrap`
- `LaboratoryLayout`
- `LaboratoryContent`
- `RuntimeModelVisual`
- Existing asset resources and `ASSET_LICENSES.md`

The world is primarily generated at runtime.

Use existing imported assets and already documented free licensed resources first.

Do not mass-download or import new asset packs without approval.

Improve:

- Door recognition.
- Terminal/computer appearance.
- Chemistry station appearance.
- Room signage.
- Room-specific visual identity.
- Wall and floor trim.
- Small prop clusters.
- Objective status indicators.
- Emergency lighting visuals.

Rooms should look like a sterile futuristic research facility.

Use additive visual children where possible.

CRITICAL:

Preserve:
- Gameplay root objects.
- Colliders.
- Object IDs.
- Interaction raycast targets.
- NavMesh surfaces and routes.
- Network ownership.
- Existing mission references.

Do not reconstruct the entire laboratory.

Do not physically narrow corridors in this task. First validate gameplay routes and NavMesh.

Do not use complex shaders as replacements for missing architecture.

### BP-10: Measure and tune URP performance

Priority: P1.

Relevant files:
- `PC_RPAsset.asset`
- `PC_Renderer.asset`
- `DefaultVolumeProfile.asset`

The existing PC profile has relatively expensive settings, including high-resolution shadows, multiple cascades and SSAO.

Do not blindly change every setting.

First establish a performance baseline if possible.

Then test a small number of changes:

- Lower shadow resolution.
- Reduce shadow cascades.
- Reduce real-time additional lights.
- Evaluate SSAO cost.
- Reduce unnecessary post-processing.
- Prefer baked lighting for static geometry only where the actual scene supports it.

Test separate configurations at:

- 1920×1080.
- 1600×900.
- 1280×720.

Record frame-time or FPS evidence from the actual build or Unity Profiler.

Do not claim that the Intel UHD 770 achieves 60 FPS unless measured.

If benchmarking is unavailable, provide a recommended configuration clearly marked as unverified.

---

## PHASE 6 — Hacker mini-puzzle (defer until core reliability is stable)

### BP-11: Implement the small sequence hacking puzzle

Priority: P2 for the first demo pass; P1 for later development.

Use the existing `HackingQueueState` and multiplayer authority architecture.

Recommended puzzle:

A sequence of three symbols/buttons that the Hacker must enter in the correct order.

Expected interaction:

1. Agent requests a hack.
2. Hacker sees the incoming request.
3. Hacker accepts it.
4. A short puzzle appears.
5. Hacker solves the sequence.
6. The existing authorization/completion path is invoked.
7. Agent receives confirmation.

Requirements:

- Maximum puzzle duration: 8–10 seconds.
- One active puzzle per Hacker.
- Multiple incoming requests remain queued.
- Wrong input produces clear feedback.
- Timeout has an explicit retry/failure policy.
- Prevent infinite request/requeue loops.
- Only the host/server determines online success or failure.
- Offline solo Hacker mode uses the same rules locally.
- Existing chemistry authorization must remain separate.

Do not implement until the preceding mission, extraction and multiplayer state changes are stable.

---

# 6. FUTURE FEATURES — DO NOT IMPLEMENT NOW

Defer:

- Second floor.
- Two stairwells.
- Procedural map generation.
- Advanced difficulty presets.
- Additional puzzle types.
- Full character/guard model replacement.
- Full modular laboratory reconstruction.
- Expensive volumetric lighting or reflections.

These features should not destabilize the current playable mission.

---

# 7. TESTING REQUIREMENTS

For every task:

1. Compile or run the narrowest relevant checks.
2. Run relevant existing EditMode tests.
3. Add focused tests for new state logic.
4. Run the broader EditMode suite after significant changes.
5. Use PlayMode tests when the environment permits.
6. Do not claim multiplayer runtime verification without actual multiplayer testing.
7. Do not claim performance results without actual measurements.

After the core mission tasks, verify:

## Solo
- Launch and main menu.
- Offline short mission.
- Agent/Hacker switching.
- Terminal requests.
- Duplicate request rejection.
- Tutorial progression.
- Chemistry and reagent delivery.
- Guard behavior.
- Red alert.
- Countdown.
- Physical extraction.
- Failure screen.
- Restart.

## Multiplayer
- Create and join room.
- Role assignment.
- Host-authoritative terminal requests.
- Mission state synchronization.
- Countdown synchronization.
- Extraction eligibility.
- Failure state.
- Leave/cleanup behavior.

## Presentation
- Hacker map readability.
- UI readability at 720p and 1080p.
- Door and terminal recognition.
- Environment visual quality.
- Performance measurements.

If multiplayer cannot be tested because a second player/device is unavailable, report the unverified areas explicitly and provide manual test instructions.

---

# 8. HOW TO REPORT EACH TASK

After every task, give me:

1. Task ID and outcome.
2. What was wrong.
3. What you changed.
4. Exact files modified.
5. Important methods/classes modified.
6. Tests executed.
7. Test results.
8. Tests not executed and why.
9. Any regression risks.
10. A short manual verification checklist.
11. Whether it is safe to proceed to the next task.

Keep reports concise and evidence-based.

Do not automatically start the next task.

---

# 9. WHAT TO DO RIGHT NOW

Start with PHASE 0.

Resolve the Unity version discrepancy, inspect Git status, and verify the actual implementation state of BP-01.

Then implement **BP-01 only**: terminal hacking request feedback and duplicate-request prevention.

Do not implement BP-02 or anything else yet.

When BP-01 is complete, stop and show me the report.

**The goal is a reliable, polished vertical slice—not a rushed rewrite of the entire game.**

---

## Status note, 2026-12-10 (the plan above is unchanged)

BP-01 to BP-11 are implemented in source. BP-10 was measured at one offline viewpoint. Online behaviour was checked only over loopback on one machine; the acceptance items that need two computers or a human player are still open. See `IMPLEMENTED_STATUS.md`, last section.

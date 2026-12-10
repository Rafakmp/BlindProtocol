# Blind Protocol — Agent Instructions (Updated)

## 1. Project mission

Blind Protocol is a Windows PC asymmetric stealth/heist game: one Hacker supports one to three Field Agents.

The project goal is a convincing, finishable futuristic stealth-game demo. Preserve the working game and improve the player-facing experience. Prioritize visible, functional results over reports, broad audits, speculative architecture work, or decorative changes that never appear in the running game.

### Approved visual direction

- High-end, sterile futuristic research laboratory. Clean, clinical, controlled, secure, and believable.
- References for mood and readability: GTFO, Ready or Not, Alien: Isolation, and Watch Dogs. Use them as direction, not as assets to copy.
- Field Agent: first-person tactical stealth. Keep the view restrained, readable, and immersive; show only useful status, interaction, objective, chemical, and danger information.
- Hacker: cybersecurity workstation. A denser information interface is appropriate, with a readable tactical map, request queue, camera/door/objective state, and clear alerts.
- Both roles must have distinct interfaces and mechanics but share typography, spacing, panel language, and a consistent palette.
- Avoid generic neon-cyberpunk clutter, excessive bloom, unreadable tiny text, and decorative screens with no gameplay purpose.

Suggested shared palette (adapt where the existing code makes a better choice):
- Deep background: `#071014`
- Graphite panel: `#101A20`
- Raised panel: `#18262D`
- Main text: `#E8EFF2`
- Muted text: `#91A1A8`
- Cyan/teal: `#67D9F0`
- Success: `#73E39A`
- Amber: `#F2B84B`
- Danger: `#F04F45`
- Chemistry: `#A88BF2`

Performance target: stable gameplay on an Intel UHD Graphics 770 laptop with 16 GB RAM. Prefer simple URP materials, modest lights, restrained shadows, low overdraw, and existing imported assets. Never claim 60 FPS without measured evidence.

## 2. Which project documents control what

These documents have different purposes. Do not silently replace one with another.

- `AGENTS.md` (this file): permanent engineering rules, visual direction, safety, and execution behavior.
- `DEVELOPMENT_PLAN.md`: the online player-facing UX plan—main menu, Relay room-code flow, lobby, pause, tutorial, display settings, and Windows delivery. Keep it; it contains acceptance requirements not fully covered by the gameplay/visual roadmap.
- `MASTER_IMPLEMENTATION_PLAN.md` (when present): gameplay stabilization and visual-improvement backlog, including BP-01 through BP-11. Use it as a backlog, not as an instruction to restart every phase on every task.
- `IMPLEMENTED_STATUS.md`, `ONLINE_UX_IMPLEMENTATION_REPORT.md`, and `TESTING_GUIDE.md`: historical handoff/evidence. Verify important claims against the current source before changing code.
- `GDD.md`: game-design reference. Do not treat old prototype-phase limitations as permission to block a newer explicit user request.

**Instruction priority:** the latest explicit user request > this `AGENTS.md` > the specifically selected task/sprint > the relevant plan's acceptance criteria > older reports. If two plans conflict, preserve both and explain the conflict; do not merge or overwrite them without instruction.

The uploaded master plan previously ended with “implement BP-01 only, then stop.” That instruction applied to that earlier BP-01 task. It does not restrict a later user request that explicitly selects a different task or visual sprint. Likewise, the old online UX plan's “do not redesign” rule does not cancel the user's later approved visual direction above.

## 3. Time-boxed execution — important

When the user gives a time limit or asks for one uninterrupted implementation pass:

- Execute the selected scope in one continuous run. Do not stop after each subtask to ask the user to type “continue,” “next phase,” or approve the next already-authorized step.
- Do not turn one bounded task into a multi-hour audit or a sequence of approval gates.
- Do not ask questions that can be resolved by inspecting the current project. Ask only when a genuinely blocking user decision or credential is required.
- Time-box the work. For a 60-minute sprint, target: 5 minutes project-state check, 5 minutes focused source inspection, 30 minutes implementation, 10 minutes compile/focused validation, and 10 minutes build/handoff. Adjust when Unity startup/import is slow, but stop at the user's deadline.
- If the requested scope is larger than the time limit, implement the highest-impact coherent slice and explicitly list what remains. Never claim the entire roadmap is complete.
- Do not continue into unrelated backlog items after the selected scope is done.
- One agent/process may modify project files at a time. Do not launch parallel implementation agents against the same Unity project or files.

## 4. Required quick preflight

Before editing, perform a short, targeted preflight:

1. Confirm the actual project root from the open workspace. Do not assume `C:\BP`, `D:\Universidad`, or another path from an old prompt.
2. Read `ProjectSettings/ProjectVersion.txt`; never upgrade or change Unity versions.
3. Run `git status --short` and identify the current branch and dirty/untracked files. Preserve all user work.
4. Check `Packages/manifest.json` only if a package or Unity integration change is being considered.
5. Locate the actual current owner(s) for the selected feature. Read those files and their immediate callers—not the entire codebase.
6. Check whether Unity Editor is already open and whether the existing Unity MCP/Pipeline connection is usable before attempting Unity commands.

Do not repeat a full project audit if current reports and source already answer the selected task. The GitIngested snapshot and earlier reports are context, not proof of the current checkout.

## 5. Protected architecture and gameplay

Preserve and extend existing systems. Verify exact paths and current APIs before editing. Important existing owners include:

- `M1LabBootstrap`, `LaboratoryLayout`, `LaboratoryContent`, `RuntimeModelVisual`
- `PrototypeGameManager`, `MissionInteractionRules`, `PrototypeWorldComponents`
- `MultiplayerSessionController`, `AuthoritativeSessionState`, `HackingQueueState`, `ObjectiveState`, `ChemicalLifecycleState`, `EscapeState`
- `GuardAI`, `GuardPerception`, `GuardDecision`, `AgentController`, `AgentFlashlight`
- `PrototypeHudPresenter`, `TutorialOverlay`, `MainMenuPresenter`, `MultiplayerMenuPresenter`, `PauseMenuPresenter`, `Phase5SettingsOverlay`

Do not introduce duplicate gameplay/session/network/bootstrap/extraction/pause/settings/HUD systems. Preserve:

- NGO authority, ownership, role restrictions, stable network/object IDs, and message/snapshot compatibility.
- Mission data and progression, terminal requests, chemical/reagent lifecycle, extraction, alert behavior, guard navigation/perception, and camera/door logic.
- Gameplay roots, colliders, trigger volumes, interaction/raycast targets, transforms used by gameplay, map coordinates, NavMesh surfaces/routes, and network object roots.
- Main menu, Relay room-code flow, lobby, leave/cleanup, pause ownership, settings, and input rebinding.

For visual work, add visual-only children/components beneath existing gameplay roots wherever possible. Never replace a gameplay root with an art prefab or change collider dimensions, IDs, network ownership, interaction anchors, or navigation geometry to make a visual change easier.

Do not change networking commands/snapshots or mission authority for a cosmetic task. Do not rewrite guard perception or extraction systems from scratch.

## 6. Asset and visual implementation rules

- Prefer assets already in `Assets/_Project/Art/Resources/BlindProtocol/` and the documented CC0 sources in `ASSET_LICENSES.md`.
- The current handoff lists Quaternius Modular SciFi MegaKit, Kenney Factory Kit, Kenney Sci-Fi UI, Kenney Crosshair, and Kenney Sci-Fi Sounds. Verify each needed file exists and imports before using it.
- Existing imported assets are limited; their presence does not mean the full laboratory, characters, or guard models are finished. Do not pretend the project has a complete modular environment pack.
- No paid assets, subscriptions, asset-store purchases, bulk downloads, or new UPM packages. Do not download a new pack during a one-hour sprint.
- Use Unity primitives and simple URP/Lit materials for missing trim, signage, wall/floor accents, and lighting details when that is the safest option. Keep draw calls, real-time lights, shadows, bloom, fog, and transparent layers modest.
- Any new imported asset must have a compatible license recorded in `ASSET_LICENSES.md`. Do not copy assets from the reference games.
- A visual change is not complete just because an unused asset was imported or a material was edited. It must be instantiated/referenced by the actual runtime bootstrap or active UI presenter and be visible in the playable flow.

## 7. Recommended visual-pass priorities

When the user explicitly asks for a visual redesign and no narrower order is supplied, prioritize this order:

1. **In-game role presentation:** make the Field Agent HUD clear and restrained; make the Hacker workstation/map legible and information-rich. Use one shared typography/panel/color system while retaining role differences.
2. **Runtime laboratory dressing:** improve the generated lab's material hierarchy, room identity/signage, door/terminal/chemistry/extraction recognition, trim, and selected prop clusters. Keep the existing layout and gameplay geometry intact.
3. **Lighting and atmosphere:** improve sterile/cold facility lighting and emergency/alert readability using inexpensive effects appropriate for the target integrated GPU.
4. **Menu/lobby/pause consistency:** align active player-facing screens with the same visual language after the in-game role screens work.
5. **Performance validation:** avoid expensive global changes; use actual measurements when available and label unmeasured settings as recommendations.

For a one-hour visual sprint, do not attempt full character replacement, full modular lab reconstruction, a new shader suite, new animations, audio overhaul, procedural maps, or the entire BP-01–BP-11 backlog.

## 8. Testing, Unity Editor, and build discipline

- Distinguish source inspection, `dotnet build`, Unity compilation, EditMode tests, PlayMode/runtime smoke tests, Windows build, visual inspection, and human multiplayer acceptance. They are not interchangeable.
- Run the narrowest useful check first. Do not run the entire EditMode suite after every small UI/material change.
- Never claim tests, visual inspection, multiplayer, or performance passed unless the exact check was run and its result observed.
- Check for an already-running Editor first. Prefer its existing Unity MCP connection. Do not launch a second Editor against the same project or force-close the user's Editor.
- If Unity CLI/TestRunner or Pipeline is not reachable, make at most one clean diagnostic attempt. If it remains blocked for about 2–3 minutes, stop retrying, continue with safe source-level/available checks, and report the exact blocker. Do not spend 20–40 minutes polling empty logs or stale Pipeline records.
- Do not use long polling loops, repeated `sleep` commands, or background jobs that provide no progress evidence. Do not repeatedly rerun `unity test .` after exit code 6, timeouts, missing XML, or unreachable Pipeline.
- A short Play Mode visual smoke check is allowed only when the existing Editor is healthy and the user/task permits it. Exit Play Mode cleanly afterward. Do not launch a standalone build automatically unless the user specifically asks; produce the build for the user to launch.
- If a Windows build is requested, use the repository's current build script or existing Unity MCP build function after verifying its path and arguments. Use a new unique output folder; never overwrite an existing build. Do not spend the sprint trying different build systems repeatedly.
- Include a unique visible build/version stamp in the main menu or existing build-info area when a new visual build is produced, so the user can distinguish it from an older executable. Do not create a new UI system just for the stamp.

## 9. Unity cache and project safety

- Never delete/recreate the whole project, clone over the workspace, run `git clean`, or remove `Library` as a first-line fix.
- Never delete `Library`, `Library/Bee`, `Library/ScriptAssemblies`, `Temp`, or `Obj` while Unity is open.
- A cache/import failure is an environment blocker, not permission to spend the entire task deleting/recloning folders. Inspect the exact `Logs/Editor.log` error and verify affected files first. Make only a narrowly scoped repair with explicit user authorization when destructive cache cleanup is necessary.
- Do not remove imported assets, `.meta` files, scenes, ProjectSettings, packages, or user changes to “make the project compile.”
- No `git reset`, `git clean`, `git checkout`, forced branch changes, bulk deletion, mass reformatting, or commits/pushes unless explicitly requested.

## 10. Definition of a completed implementation task

At the end of the selected task, provide one concise report containing:

1. What visibly/behaviorally changed.
2. Exact files modified.
3. Existing systems reused and protected.
4. Exact compile/test/build commands and observed results.
5. What was not verified and why.
6. Any remaining blocker or regression risk.
7. The fresh build folder and executable path, if a build was produced.
8. A short manual check for the user.

For visual tasks, name the actual runtime classes/methods that now instantiate or display the changes. State whether the result was inspected in Play Mode/Game View or only inferred from source. Do not say “redesign complete” when only one screen/material changed.

Update `IMPLEMENTED_STATUS.md`, `TESTING_GUIDE.md`, or the relevant implementation report only when the selected work materially changes their contents. Keep documentation truthful and concise; do not spend the main work budget rewriting all docs.

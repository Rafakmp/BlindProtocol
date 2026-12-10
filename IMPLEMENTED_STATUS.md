# Blind Protocol — Implementation Inventory for Freebuff

**Source basis:** the uploaded `FINAL_PROJECT_REPORT.md`, `TESTING_GUIDE.md`, `README.md`, `GDD.md`, `ASSET_REPLACEMENT_LIST.md`, and `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md`, all dated or describing state through 2026-12-08.

**Critical limitation:** this file is a documentation-based handoff. The actual Unity repository/source files were not included with these reports. Therefore, every item below marked “reported implemented” must be checked in the live project before reuse. Do not duplicate a system just because its implementation is imperfect; inspect it and repair/extend it.

## Project baseline reported by previous audits

| Item | Reported value | Required live check |
|---|---|---|
| Unity | `6000.5.6f1` | Confirm `ProjectVersion.txt` |
| Render pipeline | URP `17.5.0` | Confirm package manifest/lock |
| Input System | `1.20.0` | Confirm manifest/lock and active input setup |
| Netcode for GameObjects | `2.13.3` | Confirm manifest/lock |
| Multiplayer Services | `2.4.1` | Confirm manifest/lock and service lifecycle |
| Unity Transport | `2.7.4` | Confirm manifest/lock |
| UI | uGUI + TextMesh Pro | Confirm actual canvas/UI architecture |
| Build scene | `Assets/Scenes/SampleScene.unity` | Confirm build profile/scene list |
| Runtime bootstrap | `M1LabBootstrap` constructs the lab | Trace actual player startup |
| Windows build | `Builds/BlindProtocol-Windows-20261204-160245.zip` | Historical candidate only; do not treat as current |

## Existing systems to find and extend

| Existing class/system | Reported responsibility | Do not replace with |
|---|---|---|
| `MultiplayerSessionController` | Multiplayer Services/Relay + NGO sessions, role/mission state, join/reconnect/leave, legacy LAN | A second session/network manager |
| `MultiplayerMenuPresenter` | Runtime uGUI/TMP multiplayer panel, historically opened with F8 | A parallel network menu controller |
| `Phase5SettingsOverlay` | Settings/rebinding/accessibility and pause-related behavior, historically F10/F9 | A second settings or pause owner |
| `PrototypeHudPresenter` | Agent/Hacker gameplay HUD and tactical presentation | A second HUD/map system |
| `M1LabBootstrap` | Builds/initializes the lab at runtime | A second scene bootstrap |
| `PrototypeGameManager` and mission/layout assets | Mission/game state, layout, objective behavior | A duplicate gameplay manager or duplicated mission data |

Also preserve the current networked player roots, unique Agent IDs, authoritative state/commands, object ownership, stable objective/door/camera IDs, colliders, trigger volumes, interaction anchors, map coordinates, and NavMesh.

## Reported implemented — inspect before changing

### Core mission and Agent
- Runtime-generated industrial laboratory and shared lab/map layout.
- Agent movement, mouse look, sprint, crouch, flashlight, interactions, and interaction prompts.
- PCs/terminals, Hacker-requested terminal processing, chemistry stations, reagent sequence entry, carrying/delivery, cargo breakage/drop behavior, extraction, and mission reset logic.
- Short mission for one Hacker + one Field Agent; full mission for one Hacker + two or three Field Agents.
- Full mission uses two different Agents for the biometric switch; offline development fixtures can simulate another Agent, but normal offline play is the short mission.

### Guards and alert
- Four guard roles: Chaser, Ambusher, Flanker, Patrol Specialist.
- NavMesh patrol/investigation, vision/line of sight, flashlight/noise suspicion, guard memory and patrol arrival handling.
- Alert progression, one-shot Red Alert, alarm/red-light feedback, and pursuit behavior.
- Human tuning of speed, perception, door interaction, lighting and audio is still required.

### Hacker systems
- Runtime uGUI/TMP tactical map, Agent/guard markers, objectives/alert display, cameras/feeds, door controls, PC hack queue, chemistry authorization/sequence information, and extraction feedback.
- Camera outages and temporary door faults during escape are reported in source.
- Visual readability, actual live feed behavior, and physical gameplay flow remain unaccepted.

### Multiplayer and settings
- Private room-code path using Unity Multiplayer Services/Relay and NGO.
- Host-authoritative role/mission commands, player identity validation, bounded state/pose messaging, reconnect grace, lobby-slot handling, host-loss cleanup and connection cleanup are reported in source.
- Host is Hacker; joining players are Agents. Two total players = short mission; three/four total players = full mission.
- Host migration is not implemented; host loss ends the match.
- Difficulty presets, rebinding, accessibility settings, diagnostics, release checker and Windows build tooling are reported in source.
- Legacy direct LAN code and old LAN controls/schema still exist. Do not expose LAN/IP in the shipped UI or acceptance path.

## Not yet implemented or not proven as complete

| Feature | Handoff status | Sprint treatment |
|---|---|---|
| Real main menu before the lab | Not reported complete | P0 |
| Play Online → Create Room / Join with Code | Existing F8 panel is reported; polished start-to-room flow not complete | P0; reuse session controller |
| Lobby with code copy, roster, roles, readiness, mission variant, start gate | Existing session code may contain pieces; full player-facing flow not proven | P0 |
| Back/cancel/error/loading/success handling and clean leave | Partial/unverified | P0 |
| Hide LAN/IP controls from all player-facing screens | Not complete | P0 |
| Escape-driven visible pause menu | Not complete; current settings/pause uses F10/F9 | P1 |
| Menu-accessible 2–3 minute tutorial | Not complete | P1 |
| Fullscreen + Windowed (Small Screen), persisted safely | Not complete | P1 if time remains |
| Responsive layouts at 1920×1080, 1280×720, 960×540 | Not accepted | P1/P2 |
| Visual polish of all UI panels | Not complete | Minimum coherent pass only after behavior |
| Full environment/character/material replacement | Not complete | Defer; not required for this sprint |
| Full audio/animation/effects polish | Not complete | Defer |
| Live online service provisioning and real room test | Unverified | Must be human-tested on two machines |
| 3-player and 4-player full-mission acceptance | Unverified | Out of one-day acceptance unless players are available |

## Current candidate build and evidence

Historical Windows x64 candidate:
- Folder: `Builds/BlindProtocol-Windows-20261204-160245/`
- ZIP: `Builds/BlindProtocol-Windows-20261204-160245.zip`
- Build date: 2026-12-04; Unity `6000.5.6f1`; build reported successful with zero build errors.
- Executable SHA-256: `E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596`
- ZIP SHA-256: `FE1F57652E6205E4ADC287D1A1B79BD9B053F2FD9FDB05404AA282E44790EF0B`
- It was not launched by the assistant. The package documentation was refreshed on 2026-12-08; the game executable was not rebuilt then. This is not a finished release.

Historical tests (not current-source proof):
- Phase 1: 21/21 EditMode and 4/4 PlayMode.
- Phase 2: 27/27 EditMode and 5/5 PlayMode.
- Phase 3: 30/30 EditMode and 6/6 PlayMode.
- 2026-11 quality pass: 39/39 EditMode; focused navigation 1/1; expanded final PlayMode suite not rerun after later fixes.
- Phase 5: 67/67 EditMode on 2026-11-12.
- Later C# runtime/EditMode-test assemblies compiled with 0 warnings/errors (compilation only).
- Release checker fixtures: 11/11 synthetic cases (does not test gameplay).
- 2026-12-04 Windows build: succeeded with 0 errors (does not prove startup/runtime, UI, assets, services or networking).
- Current release gate was `PendingAcceptance`; actual offline gameplay, accessibility, performance, multiplayer and human acceptance were pending.

## Asset state

- Existing CC0 source archives are reported under `AssetSources/OriginalDownloads/`.
- Extracted candidates are reported under `Assets/_Project/Art/Resources/BlindProtocol/`.
- Some computer/console, chemistry station, extraction, camera fixture, sliding-door frame/panel, crosshair, menu-button and door-audio paths are referenced by code and found on disk.
- File presence/build success does **not** prove successful Unity import, visual quality, runtime loading or audio wiring.
- Complete room/corridor environment, character/guard models, materials, full UI skin, lighting and audio hooks remain unfinished or visually unaccepted.
- Keep `ASSET_LICENSES.md` updated for any added asset. Do not bulk-import source archives.

## Historical control reference — verify current bindings before teaching players

`TESTING_GUIDE.md` describes these defaults:
- WASD move; mouse look; Shift sprint; Ctrl or C crouch; F flashlight.
- E interact; 1/2/3 reagent inputs; G break/drop carried cargo.
- Tab switches local Agent/Hacker views offline; online roles are fixed.
- F1 briefing; F8 session panel; F10 settings; F9 closes settings; Escape releases mouse or cancels key capture.
- F10 contains gameplay rebinding; several menu/debug keys remain fixed.

The requested finished UX must not require F8/F10/F9 or undocumented keys for normal actions. Read active input bindings/scripts before building the tutorial or menus.

## Required live audit before implementation

1. `git status --short`; inspect dirty and untracked files.
2. Verify Unity version, package manifest/lock, active input mode and build profile.
3. Trace `SampleScene` → `M1LabBootstrap` → existing presenters/managers.
4. Read the full existing session create/join/ready/start/leave lifecycle.
5. Read existing settings/rebinding/pause ownership and input blocking.
6. Locate any existing main-menu/bootstrap logic before adding screens.
7. Run a baseline compile/test only if it can be done safely without Play Mode.

The first implementation action must be an audit, not a rewrite.

## Dev environment setup — Freebuff + Unity MCP (2026-12-08)

No gameplay code, scene, prefab or existing system was modified. Changes are configuration only.

| Path | Change |
|---|---|
| `Packages/manifest.json` | Added `com.coplaydev.unity-mcp` = `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0` as the first dependency. Rest of the manifest unchanged. |
| `.agents/mcp.json` (new) | Project-scoped MCP server `unityMCP`: `C:/Users/win10/AppData/Roaming/Python/Python314/Scripts/uvx.exe --from mcpforunityserver==10.3.0 mcp-for-unity --transport stdio`. |
| `.agents/skills/blind-protocol-unity-sprint/SKILL.md` (new) | Project skill "Blind Protocol Unity Sprint", content from `FREEBUFF_PROJECT_SKILL.md` plus minimal frontmatter. |

Recorded evidence:
- `com.coplaydev.unity-mcp` was absent from `manifest.json`, `packages-lock.json` and `Library/PackageCache` before the change.
- Tag `v10.3.0` exists (`git ls-remote`, commit `ba68819`); package `package.json` reports version `10.3.0` and `"unity": "2021.3"`, so it is compatible with 6000.5.6f1. It adds a transitive dependency on `com.unity.nuget.newtonsoft-json` `3.0.2`.
- `uv` 0.13.13 installed with `python -m pip install --user uv`; `uvx --from mcpforunityserver==10.3.0 mcp-for-unity --help` resolved and printed the CLI help, so the server package and Python requirement are satisfied.
- `python` is 3.14.3 (>= 3.10 requirement).

Verified after the user finished the two manual steps (2026-12-08, later in the same session):
- Unity resolved and compiled the package on its own: `Packages/packages-lock.json` has the `coplaydev` git entry, `Library/PackageCache/com.coplaydev.unity-mcp@da7b9ae4aeeb/` exists, and `Library/ScriptAssemblies/MCPForUnity.Editor.dll` plus `MCPForUnity.Runtime.dll` are built with no `error CS` in `Logs/Editor.log`.
- The stdio bridge listens: `Get-NetTCPConnection -State Listen -LocalPort 6400` returns `127.0.0.1:6400` (PID 33236). No listener on 8080, so the Editor uses stdio transport.
- Freebuff Desktop approved the server as "Unity MPC". `search_mcp_tools` finds its tools (`manage_scene`, `manage_gameobject`, `manage_components`, `find_gameobjects`, `manage_editor`, `manage_prefabs`, `manage_asset`, `manage_scriptable_object`, `manage_probuilder`, ...).
- One live read-only call succeeded: `manage_scene {action: get_active}` returned `success: true`, `isLoaded: true`, `rootCount: 2`. No Play Mode, no scene load and no gameplay change was made.

Project rules still apply to these tools: read/inspect, script edit, test and build are allowed; Play Mode, player launch, asset delete and project reset are not.

Not done (deliberately, out of scope for setup):
- `TESTING_GUIDE.md` and `ONLINE_UX_IMPLEMENTATION_REPORT.md` did not exist at setup time. Both were created later with the online UX sprint work (see the next section).

## Online UX sprint — main menu, lobby, pause, tutorial, build (2026-12-08)

Detail and manual acceptance steps are in `ONLINE_UX_IMPLEMENTATION_REPORT.md` and `TESTING_GUIDE.md`.

New files:
- `Assets/_Project/Scripts/UI/MainMenuPresenter.cs` — boot menu, Play Online view with Create Room and Join with Code.
- `Assets/_Project/Scripts/UI/PauseMenuPresenter.cs` — Escape pause, local-only when online.
- `Assets/_Project/Scripts/UI/TutorialOverlay.cs` — skippable 180-second tutorial driven by mission state.
- `Assets/_Project/Scripts/UI/MenuText.cs` — help text from live bindings.

Changed files:
- `Assets/_Project/Scripts/UI/MultiplayerMenuPresenter.cs` — player-facing lobby; LAN controls removed from the UI.
- `Assets/_Project/Scripts/UI/Phase5SettingsOverlay.cs` — public `OpenMenu`, saved fullscreen/windowed-small mode.
- `Assets/_Project/Scripts/Core/M1LabBootstrap.cs` — creates the menu, pause and tutorial presenters; adds `SuppressMainMenu`.
- `Assets/_Project/Tests/PlayMode/PrototypePlayModeSmokeTests.cs` — suppresses the boot menu for gameplay tests.

Verified this session:
- Compile clean (no `error CS` after the last compile; runtime DLL rebuilt with the new types).
- EditMode tests: 67 passed, 0 failed, 0 skipped (`BlindProtocol.EditModeTests`).
- Windows build succeeded through MCP `manage_build`: `Builds/BlindProtocol-Windows-20261208-190500/`, ZIP SHA-256 `172E70B245902D27D2813D71BBF964F9E35B0B559C54C238BC678203E4326AC4`.

Not verified: the build was not launched, no menu or lobby was seen, and no online session, two-machine test or responsive layout check was done.

Blocker: `Tools/Build-Windows.ps1` still fails because it copies the deleted `FINAL_PROJECT_REPORT.md`. The MCP build path was used instead, so the standard release-gate files are missing.

## Offline short-mission dual role and interaction states (2026-12-08, later)

New files:
- `Assets/_Project/Scripts/Core/MissionInteractionRules.cs` — pure rules: `TerminalPhase`, `TerminalStateRules` (prompt and duplicate rejection), `TutorialRules` (short-mission step evaluation), `LocalRoleRules` (offline-only role switch and labels).
- `Assets/_Project/Tests/Editor/MissionInteractionRulesTests.cs` — 9 regression tests for the three reported bugs.

Changed files:
- `Assets/_Project/Scripts/Core/PrototypeGameManager.cs` — `GetTerminalPhase`, `GetQueuePosition`, `DescribeChemicalStation`, `GetRecipeForTraining`, `SetHackerView`, `Announce`, `RestartShortMission` (F9), `MissionRestarted` event, `OfflineLocalTools`. Request/synthesis feedback for duplicates and invalid states. Tab uses `LocalRoleRules`.
- `Assets/_Project/Scripts/Core/PrototypeWorldComponents.cs` — terminal prompt and station prompt now follow live state; extraction and biometric console prompts explain locked or full-mission-only states; `AgentInteraction.CurrentTarget` added.
- `Assets/_Project/Scripts/UI/TutorialOverlay.cs` — rewritten as a state-driven step machine with RESTART and SKIP, dynamic instructions, skip of finished steps, TRAINING COMPLETE feedback, hide on the Hacker screen, restart on mission restart.
- `Assets/_Project/Scripts/UI/PrototypeHudPresenter.cs` — role banner, role switch buttons, restart button, state colours on prompts and queue rows, short-mission legend and briefing cleanup.

Root causes found:
- Terminal prompt was built from `Completed` only. A queued or processing request still showed `Request hack`. `RequestHack` also returned silently on a duplicate.
- Tutorial advanced from `CompletedPcs` plus a carrying bonus, not from the request or state events, so step 1 never completed when the request was submitted.
- Role switching existed (Tab) but the screen did not show the role or the key, and no restart control was visible.

Verified:
- Compile clean: `refresh_unity` then `Library/ScriptAssemblies/BlindProtocol.Runtime.dll` rebuilt 19:55:50, no new `error CS`.
- EditMode tests: 76 passed, 0 failed, 0 skipped (`BlindProtocol.EditModeTests`).
- Windows build: see `ONLINE_UX_IMPLEMENTATION_REPORT.md` section 9.

Not verified: the agent did not launch the player or the Editor Play Mode, so role switching, prompts and tutorial were not seen at runtime.

## Editor import errors fixed so the user can build (2026-12-09)

Changed files:
- `Assets/DefaultNetworkPrefabs.asset` — `m_Script` pointed to `{fileID: 0}`, so Unity logged `No script asset for NetworkPrefabsList`. Restored the script reference to the installed netcode 2.13.3 `NetworkPrefabsList.cs` (guid `e651dbb3fbac04af2b8f5abf007ddc23`). The file now matches the committed version.
- `Assets/InputSystem_Actions.inputactions.meta` — `ScriptedImporter.script` pointed to `{instanceID: 0}`, so the input actions asset could not import. This is the likely cause of `An infinite import loop has been detected`. Restored the `InputActionImporter` reference (guid `8404be70184654265930450def6a9037`). The file now matches the committed version.
- `Assets/_Project/Tests/PlayMode/PrototypePlayModeSmokeTests.cs` — replaced the obsolete `FindObjectsByType<EventSystem>(FindObjectsSortMode.None)` with `FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude)`. This removes the two CS0618 warnings.
- `Tools/Build-Windows.ps1` — the `FINAL_PROJECT_REPORT.md` copy is now conditional, so a user-run build does not stop on the deleted file.

Verified:
- Compile: `dotnet build BlindProtocol.Runtime.csproj` gave 0 errors (16 warnings, all inside the Unity package cache); `dotnet build BlindProtocol.PlayModeTests.csproj` gave 0 errors, 0 warnings; `dotnet build BlindProtocol.EditModeTests.csproj` gave 0 errors, 0 warnings.

Not verified: the Editor was not opened, so the two import messages were not seen to disappear. The Windows build was not run. The Burst and MCP-FOR-UNITY log lines are informational, not errors.

## Editor Library cache cleanup (2026-12-09, later)

The Editor console still showed messages. All of them came from cache files in `Library`, not from project code, and each is either fixed or harmless:
- `Library/EditorSnapSettings.asset` held only zero bytes. Deleted.
- `Library/BuildProfileContext.asset` was serialized with version 0. Deleted. There are no build profile assets in `Assets`, so this state is Editor-window data only.
- `Library/StateCache/*.json` held empty files. `Library/StateCache` deleted.
- `Library/Unused` held old version-0 assets. Deleted.
- `Library/ScriptAssemblies` held stale codegen assemblies, which produced `Unity.Collections.CodeGen.dll ... Unable to resolve reference 'Unity.Collections'`. Not deleted: the Editor is open. `Tools/Clear-LibraryCache.ps1` deletes it after the Editor closes.
- `System.BadImageFormatException` in `ApiUpdater.MovedFromOptimizer` is harmless. The API updater reads the compressed `burst-llvm-*.dll` files shipped in `com.unity.burst` and rejects them; they are correct as shipped and the updater continues.

Added `Tools/Clear-LibraryCache.ps1`. It stops when Unity runs, and otherwise deletes only the six cache items above, including the stale `Temp/UnityLockfile`.

Verified: the script parses, and it refused to run with `Unity is running (PID: 16720, 21836, 22488)` and exit code 1 while the Editor was open.

Not verified: the messages were not seen to disappear, because the Editor stayed open and no reimport was observed. No Windows build was run.

## Build blocked by a damaged Library/Bee cache (2026-12-09, later)

The user pressed Build. Unity logged `Error building Player because scripts have compile errors in the editor` after 0 ms and the build folder stayed empty. There is no `error CS` line in `Logs/Editor.log`.

Root cause, from `Logs/Editor.log` (the live Editor log is project-relative now) and from file inspection:
- `## Script Compilation Error for: MovedFromExtractor Library/Bee/artifacts/mvdfrm/<name>.ref.dll_<hash>.mvfrm` repeats for 14+ package assemblies.
- Each one fails with `System.BadImageFormatException` from `ApiUpdater.MovedFromOptimizer`.
- 13 of 88 `Library/Bee/artifacts/1900b0aEDbg.dag/*.ref.dll` files start with zero bytes, not `MZ`. Example: `Unity.VisualScripting.Flow.ref.dll`, 216064 bytes, first 8 bytes are `00`.
- 229 of 246 files in `Library/Bee/artifacts/mvdfrm` are 0 bytes.
- `Library/ScriptAssemblies` contains only codegen assemblies and no project assemblies, so the Editor compile never completed.

Changed: `Tools/Clear-LibraryCache.ps1` also deletes `Library/Bee`, which forces a full script recompile and rebuilds the reference assemblies.

Verified: `dotnet build` of `BlindProtocol.Runtime.csproj`, `BlindProtocol.PlayModeTests.csproj` and `BlindProtocol.EditModeTests.csproj` gave 0 warnings and 0 errors (last run 2026-12-09 23:59, output `Compilación correcta. 0 Advertencia(s) 0 Errores`). Disk space is not the cause: `D:` has 661 GB free.

Not verified: the cache was not cleared, because the Editor is open (PID 16720). No reimport and no Windows build were observed.

## BP-01 through BP-06 completed (2026-12-10)

Status: BP-01, BP-02 and BP-03 were already in the source and were preserved with two small gaps closed. BP-04 and BP-05 are now implemented in the existing `EscapeState` / `PrototypeGameManager` / `PrototypeHudPresenter` owners. BP-06 is implemented in the existing `GuardStateModel`.

Changed methods:
- `EscapeState`: `CountdownSeconds`, `StartedAt`, `RemainingSeconds`, `Expire`, `Failed`, `FailureReason`, `Begin`, `TryComplete`, `Reset`.
- `PrototypeGameManager`: `MissionFailed`, `FailureReason`, `EscapeRemainingSeconds`, `ExtractionRadius`, `AgentAtExtraction`, `HandleMissionFailure`, `TryCompleteEscape`, `Update`, `CaptureGameplaySnapshot`.
- `PrototypeWorldComponents`: `GuardState` enum, `PrototypeExtraction.Available/Prompt/Update`.
- `GuardAI`: `GuardStateModel` search/return states, `SearchPoint`, `GuardDecision.ChooseDestination`, `PrototypeGuard.Update`.
- `PrototypeHudPresenter`: `BuildFailurePanel`, `RefreshFailure`, countdown lines, guard colour.
- `TutorialOverlay.Update`: stops on mission failure.
- `GameplaySnapshot`: `EscapeRemaining`, `MissionFailed`, `FailureReason`.

Tests: 90 EditMode tests, 89 passed on the first run; the single failure was a wrong suspicion value in a new test, fixed, and the guard fixture then passed 8/8. PlayMode smoke fixture: 10/12; the two failures are the pre-existing synthesized-input tests.

Build: `Builds/BlindProtocol-Windows-20261210-BP06/`, Succeeded, 0 errors, 1 warning.

Not verified: the countdown, the failure screen, the extraction pad tint and guard search behaviour were not observed in a running player. No two-machine online test.

Still open at that time: BP-07 to BP-11.

## BP-07, BP-08 and BP-09 completed (2026-12-10, later)

BP-07: the Hacker map labels were rebuilt on one shared projection. New `MapProjection` in `MissionInteractionRules.cs` (`Normalize`, `Fit`, `ToMap`, `LabelRect`); `HackerMapGraphic.MapRect`; `PrototypeHudPresenter.BuildMapLabels`/`RefreshMapLabels` place a plate and no-wrap TMP name per room from the same rect the geometry uses, clamp them inside the map and re-fit them on every refresh. The `AspectRatioFitter` was removed. Legend rebuilt with 10 symbols. Three EditMode layout tests added.

BP-08: new `VisualTheme.ApplyTo(GameObject)` retints only near-neutral colours and styles buttons and text; new `VisualThemeBinder` applies it once after a screen is built. Bindings added to `MainMenuPresenter`, `MultiplayerMenuPresenter`, `PauseMenuPresenter`, `Phase5SettingsOverlay` and `TutorialOverlay`. No layout, handler, focus or session code changed.

BP-09: `M1LabBootstrap.DressRoom` now builds panelled walls, ribs, conduits, portal cladding, ceiling beams, floor inlays and lamp fixtures, and `DressRoomIdentity` furnishes each room by function. Doors are procedural at real doorway size with a state lamp (`PrototypeDoor`). Workstations, containers, cameras, extraction and biometric consoles are procedural (`PrototypeGameManager.BuildWorkstation`, `CreatePart`). Guards are humanoids built by `GuardVisual` (26 primitives); the capsule collider, root, NavMeshAgent and all AI/network fields are unchanged. Ambient and light values raised; fixtures visible; still no real-time shadows.

Validation: full EditMode suite 93/93 passed. PlayMode fixture 10/12, the same two pre-existing synthesized-input tests fail. Build `Builds/BlindProtocol-Windows-20261210-BP09/`, Succeeded, 0 errors, 1 warning.

Not verified: no visual inspection in a running player, no frame-time measurement, no two-machine online test. BP-10 and BP-11 remain open.

## Recovery pass: BP-01..BP-11, Development Plan and campaign victory (2026-12-10, BUILD 8)

The previous checkpoint (`3bdfb7d`) did not compile. It is repaired. Where earlier sections of this file disagree, this section is current.

Legend: S = in source, C = compiles, T = automated test passes, R = runtime check on this machine, M = multiplayer (loopback on one machine only), P = performance measured.

| Item | S | C | T | R | M | P | Not verified |
|---|---|---|---|---|---|---|---|
| BP-01 hack request feedback | yes | yes | yes | PlayMode | loopback | - | client-side screen |
| BP-02 tutorial | yes | yes | rules only | screenshot of step 1 | - | - | a human run of every step |
| BP-03 offline role switch | yes | yes | yes | PlayMode | - | - | |
| BP-04 countdown | yes | yes | yes | PlayMode | - | - | online countdown to failure |
| BP-05 failure and physical extraction | yes | yes | yes | PlayMode walk through the door | loopback (success) | - | online failure |
| BP-06 guard search | unchanged | yes | yes (state model) | - | - | - | watching a guard search |
| BP-07 Hacker map | yes | yes | yes | screenshots | - | - | |
| BP-08 shared UI | yes | yes | - | screenshots | - | - | hover and pressed states |
| BP-09 dressing | unchanged | yes | - | screenshots | - | - | |
| BP-10 performance | yes | yes | budget guard | built player | - | yes | Hacker view, red alert, online |
| BP-11 sequence lock | yes | yes | yes | PlayMode, screenshot | loopback | - | client-side screen |
| Campaign victory screen | yes | yes | yes | PlayMode, screenshots | loopback (host) | - | client-side screen |
| Menu, room code, lobby | yes | yes | lobby rules, loopback | menu screenshots | loopback via LAN host | - | Relay create/join, second computer |
| Pause, tutorial, display settings | yes | yes | partly | screenshots | - | - | display switching in the player by a human |

Defects fixed in this pass:

- Duplicate and half-written puzzle code (the compile failure); the placeholder puzzle replaced by the real one.
- Hosting and joining crashed with a NullReferenceException: `NetworkManager.NetworkConfig` was never created.
- The online host could never be Ready, so a match could not start. Clients never saw terminal requests. Online extraction tested the host's position. No rematch.
- No exit door existed for BP-05.
- Main menu button labels were nearly invisible; field HUD title overlapped its subtitle; event messages were shown twice and over menus; the Hacker camera feed was filled by the camera's own lens.

Campaign: the project configures one mission (`CampaignState.ConfiguredMissions`), so its successful extraction completes the campaign. No extra missions were invented.

Render settings changed for BP-10 (`PC_RPAsset`, `PC_Renderer`): shadow map 2048 to 1024, cascades 4 to 2, shadow distance 50 to 30, soft shadows high to low, additional-light shadows off, opaque texture off, SSAO half resolution.

## Sprint: multiplayer sprint, countdown banner, Spanish (2026-12-10, BUILD 10)

| Item | Source | Compiled | Automated tests | Runtime | Multiplayer |
|---|---|---|---|---|---|
| Online Agent sprint | fixed | yes | input and movement-budget tests | not hand-played | loopback: host accepts bunched sprint poses |
| Sprint noise for remote Agents | added | yes | loopback | no | loopback |
| Shared countdown and online failure | already present, now tested | yes | loopback | editor screenshots | loopback |
| Countdown banner, framed outcome cards | added | yes | - | editor screenshots | not seen on a client |
| English / Spanish selector | added | yes | translator tests | editor screenshots | not seen on a client |

Sprint root causes: (1) each snapshot (10 per second) called `AgentController.SetInputBlocked(false)`, which zeroed velocity; (2) the host judged distance per message, so jitter-bunched sprint poses were rejected.

Spanish: `UI/Localization.cs` translates at render time. Covered: main menu, play online, lobby, pause, settings, tutorial, F1 briefing, HUD, prompts, common event messages, success and failure screens. Still English: some network and LAN status lines, rare gameplay messages, key-rebinding names and messages, the two-console countdown text, map room names, camera IDs, 3D legacy signs. Anything missing from the table is shown in English.

## Guard animation and darkness pass (BUILD 12, 2026-12-10)

- Jointed procedural guard walk/search/run (`Core/GuardAnimator.cs`); state-based speeds (patrol 55%, search 70%, investigate 75%, chase 100%).
- Client-side guard smoothing from host snapshots.
- Flashlight 28 m, brighter and focused; guard detection of the beam stays at 18 m.
- Darker laboratory; stronger red-alert lamps. Details and checks in `REPORT.md`.

## Visual polish (BUILD 13, 2026-12-10)

- Purpose-based furniture and props in all six rooms, textured floors, walls and ceiling, UI chrome. Visual only; details in `REPORT.md`.

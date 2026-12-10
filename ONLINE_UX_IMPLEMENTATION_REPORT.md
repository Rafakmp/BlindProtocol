# Blind Protocol — Online UX Implementation Report

**Date:** 2026-12-08
**Unity:** 6000.5.6f1
**Scope:** player-facing main menu, room-code lobby, Escape pause, short tutorial, display mode, fresh Windows build.

## 1. Systems that already existed and were reused

| System | Reuse |
|---|---|
| `MultiplayerSessionController` | All Relay/Multiplayer Services/NGO room-code work: `Host`, `Join`, `SetReady`, `StartMatch`, `Leave`, `Reconnect`, role/mission authority, host-loss handling. No second session manager. |
| `MultiplayerMenuPresenter` | Extended into the player-facing lobby. Same class, same GameObject, same `Initialize` call from the session controller. |
| `Phase5SettingsOverlay` | Kept as the only settings/rebinding owner. Added a public open entry and the display-mode buttons. |
| `PrototypeGameManager` | Mission state, `SetMenuOpen` menu ownership, `RefreshInputOwnership`, mission variant selection. |
| `M1LabBootstrap` | Still the single match bootstrap. It now also creates the menu, pause and tutorial presenters. |
| `GameplayInput` | Control labels for all menus. No new input path. |

LAN/IP code stays in the session controller as legacy, but no player-facing screen shows it.

## 2. Changed files by feature

### Main menu and lobby (P0)
- `Assets/_Project/Scripts/UI/MainMenuPresenter.cs` (new): boot menu with PLAY ONLINE, HOW TO PLAY, TUTORIAL (2 MINUTES), SETTINGS, PLAY OFFLINE (SHORT MISSION), EXIT GAME. The Play Online view has CREATE ROOM (HOST AS HACKER), a room-code field, JOIN WITH CODE, a status line and BACK. The menu freezes the offline world and blocks Agent input while it is open.
- `Assets/_Project/Scripts/UI/MultiplayerMenuPresenter.cs` (rewritten UI): lobby with status, room code, COPY ROOM CODE with copy feedback, roster (role, connection, ready), mission size, start requirements, READY, START MATCH, RECONNECT, LEAVE SESSION, CLOSE [F8]. LAN buttons, LAN address list and the LAN mode toggle were removed from the UI. Leaving returns to the main menu when the session is cleared.
- `Assets/_Project/Scripts/Core/M1LabBootstrap.cs`: creates the session controller once, then the main menu and pause presenters; adds `SuppressMainMenu` for PlayMode tests.
- `Assets/_Project/Tests/PlayMode/PrototypePlayModeSmokeTests.cs`: sets `M1LabBootstrap.SuppressMainMenu = true` in the shared setup so existing gameplay tests keep direct Agent control.

### Pause, tutorial, display (P1)
- `Assets/_Project/Scripts/UI/PauseMenuPresenter.cs` (new): Escape pause with RESUME (ESC), CONTROLS, SETTINGS, TUTORIAL and LEAVE SESSION. Offline it saves and restores `Time.timeScale` and `AudioListener.pause`. Online it does not touch `Time.timeScale`; it blocks only local input and explains that other players continue.
- `Assets/_Project/Scripts/UI/TutorialOverlay.cs` (new): skippable 180-second tutorial panel with ordered tasks, a live timer and SKIP TUTORIAL. It advances from real mission state (`CompletedPcs`, `CompletedChemicals`, `CarryingChemical`) and hides at extraction, on skip or at timeout.
- `Assets/_Project/Scripts/UI/MenuText.cs` (new): shared how-to-play and pause help text built from the live `GameplayInput` labels.
- `Assets/_Project/Scripts/UI/Phase5SettingsOverlay.cs`: public `OpenMenu`/`IsOpen`, saved display mode (`bp.settings.displayMode`), buttons `Display: fullscreen` and `Display: windowed small (1280x720)`, applied with `Screen.SetResolution` in the built player only.

No gameplay rule, mission data, collider, ownership, network authority, scene or prefab was changed.

## 3. Behavior summary

- Launch → main menu before play. The lab is built behind the menu and frozen.
- Create Room → existing Relay session, lobby opens with the code. Join by code → lobby as Field Agent.
- Two players total = short mission, three/four = full mission, decided by `StartMatch` through the existing `ConfigureMission` path.
- Escape = local pause. F10/F9 still work. F8 still opens the lobby panel, but not while another menu owns it.
- No LAN or IP entry is visible anywhere in the UI.

## 4. Verification (exact commands and observed results)

| Check | Command | Result |
|---|---|---|
| Compile | MCP `refresh_unity` (force, all, compile) on the open editor, then `Logs/Editor.log` | No `error CS` after the last compile; `Library/ScriptAssemblies/BlindProtocol.Runtime.dll` rebuilt at 18:49 and contains `MainMenuPresenter`, `PauseMenuPresenter`, `TutorialOverlay`. |
| EditMode tests | MCP `run_tests` mode `EditMode`, assembly `BlindProtocol.EditModeTests` | **67 total, 67 passed, 0 failed, 0 skipped** (job `d3b5cc5a44f14a96b6d402fc5e8717fe`). |
| Windows build | MCP `manage_build` action `build`, target `windows64`, scene `Assets/Scenes/SampleScene.unity`, output `Builds/BlindProtocol-Windows-20261208-190500/BlindProtocol.exe` | **Succeeded**, 0 errors, 0 warnings, 165.63 MB, 15.3 s (job `build-06eb867ba1`). |
| Package validation | Temporary PowerShell packaging script: required-file check, ZIP, SHA-256 | `BlindProtocol.exe`, `BlindProtocol_Data/globalgamemanagers`, `UnityPlayer.dll`, `MonoBleedingEdge/etc/mono/config` present. |

Build artifacts:
- Folder: `Builds/BlindProtocol-Windows-20261208-190500/`
- ZIP: `Builds/BlindProtocol-Windows-20261208-190500.zip`
- ZIP SHA-256: `172E70B245902D27D2813D71BBF964F9E35B0B559C54C238BC678203E4326AC4`
- EXE SHA-256: `E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596`

The EXE hash equals the 2026-12-04 candidate because `BlindProtocol.exe` is the fixed Unity player launcher for this editor version and player settings. The ZIP hash differs, so the package is not the old build.

## 5. Not verified

- The build was **not launched**. No window, menu, click, pause or lobby was observed at runtime.
- No online room was created or joined. Relay availability, sign-in and session creation are unproven.
- No two-machine or three/four-player test was done.
- Layouts at 1920×1080, 1280×720 and 960×540 were not looked at.

## 6. Blockers and notes

- `Tools/Build-Windows.ps1` was not used: it copies `FINAL_PROJECT_REPORT.md`, which is deleted in the current working tree (pre-existing user change). The MCP build path was used instead, so the standard `BUILD_PACKAGE.json`, `RELEASE_GATE.json` and doc copies from that script are absent. `BUILD_PACKAGE.json` was written by the packaging script without the release gate.
- `TESTING_GUIDE.md` was recreated because the project rules require it and the build tooling copies it.
- The old `F8` LAN workflow is gone from the UI. The legacy LAN code in `MultiplayerSessionController` is still present and unused by the UI.

## 7. Manual acceptance steps

1. Launch `BlindProtocol.exe` and confirm the main menu appears before the lab.
2. Host on machine A, join with the code on machine B. Confirm the code, copy, roster, roles, ready state, mission size and START MATCH.
3. Start the short mission with two players and finish it.
4. Press Escape offline: world freezes and resumes. Press Escape online: the other player keeps moving.
5. Start the tutorial from the menu and from pause; check SKIP and the 180-second timer.
6. Switch to fullscreen and windowed small mode, then restart the player and confirm the saved choice.
7. Check the menu and lobby at 1280×720 and 960×540.
8. Repeat point 2 with three or four players to confirm the full mission.

## 8. Fix log

### 2026-12-08, after the first play test ("the menu does nothing")

Cause: `PauseMenuPresenter.Build()` created a full-screen `Pause Backdrop` image and never turned it off. The pause canvas has `sortingOrder` 400, above the main menu canvas (250). The backdrop covered the menu, dimmed it, and took every pointer raycast, so no button got a click.

Fixes:
1. `PauseMenuPresenter`: `backdrop` is now a field. `SetOpen` turns it on and off with the panel. `Build()` ends with the backdrop inactive.
2. `PauseMenuPresenter.SetOpen(true)` unlocks and shows the cursor.
3. `MainMenuPresenter.SetOpen(true)` unlocks and shows the cursor, and selects `PLAY ONLINE` so the keyboard can move between buttons.

Checks after the fix: `refresh_unity` compile with no new `error CS` (`BlindProtocol.Runtime.dll` 19:06), and `manage_build` job `build-54fc47f239` succeeded (165.63 MB, 41.9 s) into `Builds/BlindProtocol-Windows-20261208-191500/`. The click behavior itself was still not observed; the menu was not run.

### 2026-12-08, build identity marker

The player could not tell the fixed build from the earlier one. `MainMenuPresenter.BuildStamp` (`MENU BUILD 3 // 2026-12-08`) is now drawn at the bottom of the main menu. A different build shows a different stamp.

Evidence for the current build:
- `refresh_unity` compile at 19:20:52 with no new `error CS` in `Logs/Editor.log`.
- `manage_build` job `build-565be57e2d` succeeded: 165.63 MB, 155.5 s, log line 27789.
- Output: `Builds/BlindProtocol-Windows-20261208-1925/BlindProtocol.exe`.
- `BlindProtocol.Runtime.dll` in that folder: 19:23:47, SHA-256 `ca2fef166024177763a3872382e2df60e1cc4441f39e99b9deb63524267cf632`. It is not equal to any earlier build DLL (`8693bc31…`, `9dfea5ec…`).
- The stamp string `MENU BUILD 3` and the `Pause Backdrop` object are both present in the built DLL.

Still not observed: the menu was not launched and no button was clicked.

## 9. Offline short-mission fixes (2026-12-08, later)

Problem report: the offline short mission had no usable Hacker side, the terminal prompt still asked for a hack after the request, the tutorial never advanced after the Intake request, and the UI was unclear.

Root causes:
1. `PrototypeComputer.Prompt` used only `Completed`. A queued or processing terminal still showed `Request hack`. `RequestHack` returned silently on a duplicate.
2. `TutorialOverlay.Update` built the step from `CompletedPcs` and a carrying bonus. It did not read the request or the processing state, so step 1 stayed until a terminal was fully hacked.
3. Tab switched roles, but no on-screen element showed the role, the key, or a restart control.

Fixes:
- New `Core/MissionInteractionRules.cs` holds the shared rules: terminal phase, prompt text, duplicate rejection, tutorial step evaluation and offline-only role switching.
- `PrototypeGameManager`: `GetTerminalPhase`, `GetQueuePosition`, `DescribeChemicalStation`, `SetHackerView`, `Announce`, `RestartShortMission` (F9) and `MissionRestarted`. Requests now give explicit feedback for pending, processing, complete and invalid states.
- Terminal, station, extraction and console prompts now follow live state.
- Tutorial rewritten as a state-driven step machine with RESTART, SKIP, dynamic text, skip of finished steps, TRAINING COMPLETE feedback and restart on mission restart.
- HUD: role banner, role and restart buttons, state colours, short-mission briefing and legend.

Evidence:
- Compile: `refresh_unity` (force, scripts) then `Library/ScriptAssemblies/BlindProtocol.Runtime.dll` rebuilt 19:55:50 with no new `error CS`.
- EditMode tests: job `544226fb865b4ef0804b182bca0833f7` → 76 passed, 0 failed, 0 skipped. 9 new tests cover terminal prompts, tutorial progression and role switching.
- Build: `manage_build` job `build-9190729a21`, Windows 64, clean build → `Builds/BlindProtocol-Windows-20261208-2010/BlindProtocol.exe`, 165.64 MB, 259.3 s (log line 47862).
- Built `BlindProtocol.Runtime.dll`: 20:09, SHA-256 `0e4f7ff99ab2c2f64f5c366bd8abcaaa659466e108d6f244d41ab307e5875447`. The strings `TerminalStateRules`, `REQUEST PENDING`, `HACKER WORKING`, `RESTART TUTORIAL`, `SHORT MISSION RESTARTED` and `MENU BUILD 3` are present in it.

Not verified: the agent did not enter Play Mode and did not launch the player. Role switching, terminal prompts, tutorial steps, Hacker clicks, the F9 reset and the layouts at 1920×1080 and 1280×720 are unverified at runtime.

## Editor import errors fixed (2026-12-09)

Two assets had a lost script reference, and both are now exactly as committed:
- `Assets/DefaultNetworkPrefabs.asset`: `m_Script` was `{fileID: 0}`, which caused `No script asset for NetworkPrefabsList`. Restored guid `e651dbb3fbac04af2b8f5abf007ddc23` (netcode 2.13.3 `NetworkPrefabsList.cs`).
- `Assets/InputSystem_Actions.inputactions.meta`: `ScriptedImporter.script` was `{instanceID: 0}`, which is the likely cause of the `An infinite import loop has been detected` warning. Restored guid `8404be70184654265930450def6a9037` (`InputActionImporter`).

Also changed:
- `Assets/_Project/Tests/PlayMode/PrototypePlayModeSmokeTests.cs`: obsolete `FindObjectsSortMode` replaced with `FindObjectsInactive`, which removes the two CS0618 warnings.
- `Tools/Build-Windows.ps1`: the `FINAL_PROJECT_REPORT.md` copy is conditional, so the script no longer stops on the deleted file.

Evidence: `dotnet build` of `BlindProtocol.Runtime.csproj`, `BlindProtocol.PlayModeTests.csproj` and `BlindProtocol.EditModeTests.csproj` → 0 errors. The PlayMode project builds with 0 warnings.

Not verified: no Editor session, so the import messages were not seen to disappear. No Windows build was run.

## Editor Library cache cleanup (2026-12-09, later)

The Editor console still showed messages from damaged `Library` cache files. The project code was not the cause:
- `Library/EditorSnapSettings.asset` contained only zero bytes.
- `Library/BuildProfileContext.asset` was serialized with version 0.
- `Library/StateCache/*.json` held empty files.
- `Library/ScriptAssemblies` held stale codegen assemblies, which gave the `Unity.Collections.CodeGen` reference error.
- The `BadImageFormatException` came from the API updater reading the compressed `burst-llvm-*.dll` files in `com.unity.burst`. Those files are correct as shipped and the message is harmless.

Actions: deleted `Library/BuildProfileContext.asset`, `Library/EditorSnapSettings.asset`, `Library/StateCache` and `Library/Unused`. Added `Tools/Clear-LibraryCache.ps1`, which refuses to run while the Editor is open and also deletes `Library/ScriptAssemblies` and the stale `Temp/UnityLockfile`. `TESTING_GUIDE.md` section 9.1 lists each message and the action.

Evidence: the cleanup script parses, and it returned `Unity is running (PID: 16720, 21836, 22488)` with exit code 1 while the Editor was open. `Library/ScriptAssemblies` was not deleted, because the Editor still holds the project open.

Not verified: the messages were not seen to disappear, because the Editor is open and no reimport was observed.

## Build stopped by a damaged Library/Bee cache (2026-12-09, later)

Symptom: the user pressed Build. Unity played the error sound, showed no dialog, logged `Error building Player because scripts have compile errors in the editor` after 0 ms, and left the build folder empty.

Evidence from `Logs/Editor.log` (the live Editor log now sits in the project, not in `%LOCALAPPDATA%`):
- No `error CS` line exists in the log.
- `## Script Compilation Error for: MovedFromExtractor Library/Bee/artifacts/mvdfrm/<name>.ref.dll_<hash>.mvfrm` repeats for every package assembly, each with `System.BadImageFormatException` from `ApiUpdater.MovedFromOptimizer.Program`.
- `Library/Bee/artifacts/1900b0aEDbg.dag/Unity.VisualScripting.Flow.ref.dll` is 216064 bytes and starts with eight zero bytes instead of `MZ`. 13 of the 88 `*.ref.dll` files are zero-filled.
- 229 of the 246 files in `Library/Bee/artifacts/mvdfrm` are 0 bytes.
- `Library/ScriptAssemblies` holds only seven codegen/editor-integration assemblies, so the Editor compile never finished.

So the build stops on API-updater input damage, not on project code.

Change: `Tools/Clear-LibraryCache.ps1` also deletes `Library/Bee` and keeps `Library/ArtifactDB` and the imported assets, so the fix costs a script recompile and not a full asset reimport.

Verified: `dotnet build` for `BlindProtocol.Runtime.csproj`, `BlindProtocol.PlayModeTests.csproj` and `BlindProtocol.EditModeTests.csproj` gave 0 warnings and 0 errors (`Compilación correcta. 0 Advertencia(s) 0 Errores`, 2026-12-09 23:59). `D:` has 661 GB free, so disk space is not the cause.

Not verified: `Library/Bee` was not deleted and no build was retried, because the Editor is open (PID 16720) and holds the project. The user must close the Editor first.

## Online impact of BP-04 / BP-05 (2026-12-10)

`GameplaySnapshot` (sent as JSON through the existing NGO writer in `MultiplayerSessionController`) gained three fields: `EscapeRemaining`, `MissionFailed` and `FailureReason`. They are additive for `JsonUtility`; both peers must run the same build.

The red-alert countdown and the failure decision run only under `PrototypeGameManager.SimulationAuthority` (the host). Clients display the synchronized remaining time and the failure from the snapshot and never call `EscapeState.Expire`. The failure screen's restart button is disabled online and shows `HOST RESTARTS THE ONLINE MATCH`; the return-to-menu button uses the existing `MainMenuPresenter.ShowMenu` path. Extraction still requires the Agent on the Dispatch pad, and the existing two-Agent `/` session checks in `TryCompleteEscape` are unchanged.

Not verified online: the synchronized countdown and the host-only failure were not tested with two machines.

## Online UI styling, BP-08 (2026-12-10)

The main menu, the room create/join screen, the lobby and the pause/settings overlay now take their colours from the shared `VisualTheme` through `VisualThemeBinder`, which is added to each existing canvas. No online code, room-code parsing, Relay call, ready/start rule, role assignment or session cleanup was changed. The walker only writes colours on near-neutral elements, so status and error colours in the lobby keep their meaning. The online flow itself was not retested with two machines.

## Recovery pass (2026-12-10, BUILD 8)

- Fixed a crash that blocked every host and join: the runtime-added `NetworkManager` had no `NetworkConfig`. Earlier sections describe the online flow from source only; it could not have run.
- Host must ready up; READY is shown to the host. Lobby hides when the match starts and returns for a rematch (`ReturnToLobby`).
- Create/join can be cancelled (BACK becomes CANCEL), times out after 30 s, cleans up on failure and shows player-readable errors (`ConnectionErrorText`).
- Snapshot now carries the hack queue, sequence lock, campaign result and mission time; protocol version 3. All players need this build.
- Pause unchanged. Tutorial has no timer cut-off and teaches the lock and the exit airlock. Display changes need confirmation or revert after 10 s.
- Verified: `LoopbackMultiplayerTests` (host side, one process, 127.0.0.1) and EditMode lobby rules.
- Not verified: Unity Relay sign-in, create and join by code, two computers, three or four players, the game's own client screens.

# Blind Protocol — Testing Guide

**Source basis:** live audit of `Assets/_Project/Scripts` on 2026-12-08 (Unity 6000.5.6f1). The game now starts in a main menu. Controls below come from `GameplayInput` (live bindings), not from older documents.

## 1. Launch

1. Open the built player (`BlindProtocol.exe`) or the Unity project.
2. The main menu appears before the lab. The world is frozen behind it.

Main menu buttons: **PLAY ONLINE**, **HOW TO PLAY**, **TUTORIAL (2-3 MINUTES)**, **SETTINGS**, **PLAY OFFLINE (SHORT MISSION)**, **EXIT GAME**.

## 2. Online flow (two machines)

Host (Hacker):
1. **PLAY ONLINE** → **CREATE ROOM (HOST AS HACKER)**.
2. Wait for the status line to show the private session and a room code.
3. The lobby panel opens with the room code. Press **COPY ROOM CODE** and send it to the other player.
4. Press **READY** yourself (the host must ready up too) and wait until the Field Agent shows `ONLINE` and `READY`.

Joiner (Field Agent):
1. **PLAY ONLINE** → type the code in **ROOM CODE** → **JOIN WITH CODE**.
2. When connected, press **READY** in the lobby.

Host then presses **START MATCH** (enabled only when at least one Field Agent is connected and every connected player, the host included, is ready).

Check:
- Two players in total: short mission (2 terminals, 1 reagent, extraction).
- Three or four players: full mission with the biometric switch.
- No LAN or IP field appears anywhere.
- Wrong code, full room, expired code and lost connection show a message in the lobby status line.
- **LEAVE SESSION** returns to the main menu on both machines.
- Host loss ends the match; there is no host migration.

## 3. Offline short mission (one player, both roles)

**PLAY OFFLINE (SHORT MISSION)** closes the menu and unpauses the world.

- **Tab** switches between FIELD AGENT and HACKER at any time. The role banner at the bottom left shows the current role and the key to switch.
- The role change does not reset progress, spawn a player or stop a hack that is running.
- The Hacker screen shows the live map (Agent, guards, doors, terminals, cameras, stations, extraction), the hack queue, door controls, camera feeds and chemistry authorization.
- Online roles stay fixed. Tab does nothing in an online match.
- **F9** restarts the short mission from the start (offline only). The same action is in the Hacker header and in settings.
- Terminal prompt states: `[E] REQUEST HACK`, `REQUEST PENDING // QUEUE n`, `HACKER WORKING n%`, `HACKED // OBJECTIVE COMPLETE`. A duplicate request is refused with a message.
- Chemistry prompt states: request, pending, authorized with reagent count, ready to carry, in transit, delivered.
- Not in the short mission: Bioprocess station, the containment reagent and the two-Agent biometric switch. The UI marks them FULL MISSION ONLY.

## 4. Pause and settings

- **Escape** opens the pause menu: RESUME (ESC), CONTROLS, SETTINGS, TUTORIAL, LEAVE SESSION (online only).
- Offline: pause freezes the world and alarm audio, and resume restores them.
- Online: pause is local only. The other player keeps playing. Shared `Time.timeScale` is not changed.
- **F10** opens and closes the settings overlay. Use **Display: fullscreen** or **Display: windowed small (1280x720)**, then **KEEP THIS DISPLAY** within 10 seconds, or it reverts. Only a kept choice is saved; it applies in the built player.
- Settings still contain sensitivity, invert Y, volume, text size, high contrast, subtitles, difficulty and gameplay rebinding.

## 5. Tutorial

- Start it from the main menu (**TUTORIAL (2-3 MINUTES)**) or from the pause menu. **F9** restarts it with the mission. It does not close on a timer.
- Every step follows a real mission state change: intake request, intake completion, archive completion, synthesis, delivery, extraction.
- The task text changes with the state. For example, after the request it asks for the Hacker START, and during processing it shows the percent.
- A step that the player already finished is skipped, so the tutorial cannot become stuck.
- Buttons: **RESTART TUTORIAL** and **SKIP TUTORIAL**. The panel hides while the Hacker screen is open and returns with the Field Agent.
- On success it shows **TRAINING COMPLETE** for a few seconds.

## 6. Field Agent controls (defaults; rebindable in settings)

| Action | Key |
|---|---|
| Move | W / A / S / D |
| Sprint | Left Shift |
| Crouch | Left Ctrl or C |
| Interact | E |
| Flashlight | F |
| Reagents | 1 / 2 / 3 |
| Break or drop container | G |

Menu keys: Escape pause, F1 briefing, F8 session panel, F10 settings (again to close), F9 restarts the offline mission. Escape, Tab, F1, F8, F9 and F10 cannot be rebound.

## 7. Automated checks that were run (2026-12-08)

- Compile: Unity editor refresh and script compilation (`refresh_unity`), no `error CS` after the last compile; `Library/ScriptAssemblies/BlindProtocol.Runtime.dll` rebuilt with the new menu, pause and tutorial types.
- EditMode tests: `run_tests` mode EditMode, assembly `BlindProtocol.EditModeTests` → **76 passed, 0 failed, 0 skipped** (job `544226fb865b4ef0804b182bca0833f7`, after the terminal, tutorial and role-switch tests were added).
- Windows build: see `ONLINE_UX_IMPLEMENTATION_REPORT.md` for the exact result.

## 8. Manual checks the agent could not do

1. Launch the built Windows player and confirm the main menu appears before the lab.
2. Complete one two-laptop online short mission.
3. Check the Escape pause, online pause (other player keeps moving) and resume state.
4. Check the tutorial at 1920×1080, 1280×720 and 960×540.
5. Check fullscreen and windowed small mode, then restart the player and confirm the saved choice.
6. Close the lobby with F8 during a match and confirm the menu still works.
7. Offline: press Tab at the start, request the Intake hack, press Tab and press START on Intake, then Tab back. Confirm that the prompt changes to pending, then to progress, then to complete.
8. Watch the tutorial step advance after the Intake request. Skip, restart and let it complete once.
9. Press F9 in the middle of a mission and confirm that objectives, doors, guards, alert and carried cargo return to the start state.

## 9. Editor import warnings and how to clear them (2026-12-09)

Two project assets had lost their script reference. Both are restored, so the Editor should import clean again:

1. `Assets/DefaultNetworkPrefabs.asset` — `No script asset for NetworkPrefabsList`. The script reference pointed to `{fileID: 0}`. It now points to the netcode `NetworkPrefabsList` script.
2. `Assets/InputSystem_Actions.inputactions.meta` — `An infinite import loop has been detected`. The importer reference pointed to `{instanceID: 0}`. It now points to `InputActionImporter`.

If the message stays after the fix, close the Editor, delete `Library/ScriptAssemblies` only, and open the project again. Do not delete `Library` as a whole.

`Burst was previously disabled and is now enabled` and the `MCP-FOR-UNITY` port lines are normal messages, not errors.

### 9.1. Library cache messages (2026-12-09)

These messages come from damaged Editor cache files in `Library`, not from project code. They do not block a Windows build.

| Message | Cause | Action |
| --- | --- | --- |
| `Serialized files [version 0] ... Library/BuildProfileContext.asset` | Build-profile window state was damaged | Deleted. Unity writes a new one. |
| `Serialized files [version 0] ... Library/EditorSnapSettings.asset` | The file was all zero bytes | Deleted. Unity writes a new one. |
| `Serialized files [version 0] ... Library/Unused/...` | Old deleted-asset cache | Deleted with `Library/Unused`. |
| `Invalid file content for Library/StateCache/...json` | Empty view-state JSON files | Deleted with `Library/StateCache`. The Editor also deletes them itself. |
| `Unity.Collections.CodeGen.dll ... Unable to resolve reference 'Unity.Collections'` | Stale codegen assemblies in `Library/ScriptAssemblies` | Close the Editor, run `Tools/Clear-LibraryCache.ps1`, open again. |
| `System.BadImageFormatException` in `ApiUpdater.MovedFromOptimizer` | The API updater reads the compressed `burst-llvm-*.dll` files in `com.unity.burst` and rejects them | Ignore. The files are correct as shipped, and the updater continues without them. |

There are no build profile assets in `Assets`, so the build-profile messages belong to the Editor window only. `Tools/Build-Windows.ps1` calls `BlindProtocol.Editor.StandaloneBuild.BuildWindows` and does not use that window.

Cleanup order: close the Unity Editor, run `Tools/Clear-LibraryCache.ps1` (it stops if Unity is open), then open the project again. The script deletes only `Library` cache files and the stale `Temp/UnityLockfile`.

### 9.2. Build stops with "scripts have compile errors in the editor" (2026-12-09)

The build failed at once with 0 ms and an empty build folder. The Editor console showed only `BadImageFormatException` and the `Unity.Collections.CodeGen` reference warning. There was no `error CS` line.

Cause: the script build cache in `Library/Bee` was damaged by an earlier Editor stop.
- 13 of 88 files in `Library/Bee/artifacts/1900b0aEDbg.dag/*.ref.dll` start with zero bytes instead of `MZ`.
- 229 of 246 files in `Library/Bee/artifacts/mvdfrm` are 0 bytes.
- The API updater then fails to read each reference assembly, Unity logs `## Script Compilation Error for: MovedFromExtractor`, and the build refuses to start.

The project code is not the cause. `dotnet build` of `BlindProtocol.Runtime.csproj`, `BlindProtocol.PlayModeTests.csproj` and `BlindProtocol.EditModeTests.csproj` gave `0 Advertencia(s)` and `0 Errores` on 2026-12-09 at 23:59.

Fix:
1. Close the Unity Editor.
2. Run `Tools/Clear-LibraryCache.ps1`. It now also deletes `Library/Bee`.
3. Open the project and wait for the script compile to finish (about one minute). The Console should show no `MovedFromExtractor` line.
4. Build. Leave the Editor open or close it, but do not close it during the compile.

Do not delete `Library/ArtifactDB`, `Library/PackageCache` or `Library/Bee` by hand while the Editor runs.

## 10. BP-04 to BP-06 manual checks (2026-12-10)

Use `Builds/BlindProtocol-Windows-20261210-BP06/BlindProtocol.exe`. The main menu must show `BP-01..06 BUILD 6`.

### 10.1 Red-alert countdown (BP-04)
1. Start the short mission offline.
2. Reach Red Alert: break three containers, or complete every objective.
3. The Field objective panel and the Hacker status strip must show `ESCAPE 120s LEFT`, then count down about once per second.
4. Press Tab and return. The countdown must not restart.
5. Wait 120 s. The overlay must show `MISSION FAILED` once.

### 10.2 Failure and restart (BP-05)
1. With the failure overlay open, movement, interaction and Tab must not work.
2. Press F9 or the restart button. The overlay must close, the countdown must be gone, and objectives must be 0/2 and 0/1.
3. Complete both hacks and deliver the container, then press E at Dispatch from outside the pad. The message must ask you to stand on the pad.
4. Stand on the pad (it turns green). Press E. Extraction must complete once, and no failure may follow.

### 10.3 Guard search (BP-06)
1. Let a guard see you, then break line of sight.
2. The guard must chase for about 2 s, search four points around your last position for about 12 s, walk back to its patrol route and resume patrol.
3. Make a noise and hide. The guard must investigate the noise position, not an unrelated room, then search and return.
4. Force Red Alert. Guards must stay in Red Alert and head for extraction, and must stop after mission failure or completion.

## 11. BP-07 to BP-09 manual checks (2026-12-10)

Use `Builds/BlindProtocol-Windows-20261210-BP09/BlindProtocol.exe`; the main menu must show `BP-07..09 BUILD 7`.

### 11.1 Hacker map (BP-07)
1. Press Tab. Every room must show its name on a dark plate inside its room rectangle, above the markers.
2. The legend must list 10 symbols and match what the map draws.
3. Resize between 1280x720 and 1920x1080. The map must keep its shape and the names must stay inside it and stay readable.
4. Check that doors, terminals, containers, cameras and the extraction cross all appear and change colour with their state.

### 11.2 Shared interface (BP-08)
1. Main menu, Play Online, Settings, Pause and Tutorial must use the same graphite panels, cyan titles and button hover/disabled colours.
2. Every button must still work: create and join, ready, pause and resume, settings changes, tutorial skip.

### 11.3 Environment (BP-09)
1. Walk each room: panelled walls, ribs, conduits, ceiling beams, benches or racks or tanks by room function.
2. Open and close a door: the leaf slides, the state lamp is green when open and red when closed, and no oversized cube shows around the frame.
3. Check a terminal: desk, monitor and keyboard, and the screen colour follows the terminal state.
4. Look at a guard: humanoid with helmet and visor, and it must still patrol, chase, search and return.
5. Check that the scene is neither washed out nor too dark, and that all mission colours are still readable.

## 12. Recovery pass, final test build, BUILD 9 (2026-12-10)

Build: `Builds/BlindProtocol-Windows-Final-Test/BlindProtocol.exe`; the main menu shows `BP-01..11 BUILD 9 FINAL TEST`.

### 12.1 Automated checks (Unity 6000.5.6f1 batch mode)

- EditMode: 110 passed, 0 failed.
- PlayMode: 15 passed, 0 failed, 1 skipped (the opt-in screenshot test).
- `LoopbackMultiplayerTests` runs a whole online match: the game hosts, a bare network client in the same process joins over 127.0.0.1. It covers ready/start, the hack request, sequence lock, chemistry, extraction through the airlock and rematch. It needs a private IPv4 address on the machine.
- Screenshots on request: set `BP_CAPTURE_DIR`, then run PlayMode with `-testFilter BlindProtocol.Tests.VisualReviewCapture`.

### 12.2 Offline check (about 3 minutes)

1. PLAY OFFLINE. Press **E** at the Intake terminal, **Tab**, press **START** on Intake.
2. A sequence lock opens. Enter the three symbols shown (click, or keys 1-4) within 9 seconds. A wrong symbol resets the entry; three mistakes or a timeout fail the lock and raise the alert. After three failed locks the request is dropped and must be made again at the terminal.
3. Repeat for Archive, then do the Analysis reagent and deliver it to the Dispatch pad.
4. The EXIT door beside the pad turns green and opens. Walk through it. No key press is needed.
5. PROTOCOL COMPLETE appears. Check both REPLAY CAMPAIGN and RETURN TO MAIN MENU.

### 12.3 Online check (needs two computers)

Nobody has run this yet. Please check, in order:

1. CREATE ROOM shows a code. **This is the first thing to try**: until this pass, hosting and joining crashed before reaching the network, so the Relay path has never run.
2. JOIN WITH CODE on the second computer. Both players press READY, the Hacker presses START MATCH.
3. The Agent requests a terminal; the Hacker sees it in the queue and solves the lock.
4. Finish the mission. The Agent walks through the exit. Both screens show PROTOCOL COMPLETE.
5. The host presses REPLAY CAMPAIGN: both return to the lobby and can start again.
6. Also try a wrong code and CANCEL while connecting.

### 12.4 Frame-time measurement

`BlindProtocol.exe -bp-benchmark -bp-profile <name> -screen-width 1920 -screen-height 1080 -screen-fullscreen 1` skips the menus, removes the 60 FPS cap and turns the view. Close after about 40 s; the result is in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\BlindProtocol\Diagnostics\session-<name>-last.json`.

## 13. BUILD 10 checks (2026-12-10)

Build: `Builds/BlindProtocol-Windows-20261210-Build10/BlindProtocol.exe`; the main menu shows `BUILD 10 // MP SPRINT + ES`. Not launched after building.

Automated: EditMode 117 passed; PlayMode 16 passed, 1 skipped (screenshots).

Two-computer checks still needed (both players on BUILD 10):

1. As the Field Agent, hold Shift for several seconds. Speed must be clearly faster than walking, with no pull-back.
2. Sprint near a guard: the guard should come to investigate.
3. Raise a red alert: both screens show the same countdown; at zero both show MISSION FAILED.
4. F10, language button: switch to Español and back. Restart the game and confirm the choice is kept.

## 14. BUILD 12 checks: guards and darkness

Run `Builds/BlindProtocol-Windows-20261210-Build12/BlindProtocol.exe` (menu stamp "BUILD 12").

1. Watch a patrolling guard: legs and arms alternate, feet stay on the floor.
2. Get spotted: the guard breaks into a faster, leaning run. Break line of sight: it slows and looks around.
3. Toggle F in a corridor: objects should be clearly easier to see with the light on.
4. Walk up to a wall: the beam should dim, not turn the wall white.
5. Trigger red alert: red lamps pulse and the exit stays findable.
6. Multiplayer (needs two machines): as a Field Agent client, guards should move smoothly.

## 15. BUILD 13 checks: visuals

Run `Builds/BlindProtocol-Windows-Visual-Final/BlindProtocol.exe` (menu stamp "BUILD 13").

1. Walk all six rooms with the flashlight: furniture should match each room's purpose and leave mission objects reachable.
2. Check floor and wall textures for stretching or shimmer while moving.
3. Open the menu, settings, Hacker view and pause in English and Spanish: no clipped or overlapping text.

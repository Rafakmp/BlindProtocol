# Blind Protocol — Testing Guide

**Source basis:** live audit of `Assets/_Project/Scripts` on 2026-12-08 (Unity 6000.5.6f1). The game now starts in a main menu. Controls below come from `GameplayInput` (live bindings), not from older documents.

## 1. Launch

1. Open the built player (`BlindProtocol.exe`) or the Unity project.
2. The main menu appears before the lab. The world is frozen behind it.

Main menu buttons: **PLAY ONLINE**, **HOW TO PLAY**, **TUTORIAL (2 MINUTES)**, **SETTINGS**, **PLAY OFFLINE (SHORT MISSION)**, **EXIT GAME**.

## 2. Online flow (two machines)

Host (Hacker):
1. **PLAY ONLINE** → **CREATE ROOM (HOST AS HACKER)**.
2. Wait for the status line to show the private session and a room code.
3. The lobby panel opens with the room code. Press **COPY ROOM CODE** and send it to the other player.
4. Wait until the Field Agent shows `ONLINE` and `READY`.

Joiner (Field Agent):
1. **PLAY ONLINE** → type the code in **ROOM CODE** → **JOIN WITH CODE**.
2. When connected, press **READY** in the lobby.

Host then presses **START MATCH** (enabled only when at least one Field Agent is connected and ready).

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
- **F10** still opens the settings overlay; **F9** closes it. Use **Display: fullscreen** or **Display: windowed small (1280x720)**: the choice persists between runs and is applied in the built player only.
- Settings still contain sensitivity, invert Y, volume, text size, high contrast, subtitles, difficulty and gameplay rebinding.

## 5. Tutorial

- Start it from the main menu (**TUTORIAL (2 MINUTES)**) or from the pause menu. **F9** restarts it with the mission.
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

Menu keys: Escape pause, F1 briefing, F8 session panel, F10 settings, F9 closes settings. Escape, Tab, F1, F8, F9 and F10 cannot be rebound.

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

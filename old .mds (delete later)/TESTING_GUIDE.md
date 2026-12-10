# Blind Protocol interim build testing guide

**Build limitation:** the current 2026-12-04 candidate is unfinished. It does not yet provide the requested start menu, menu-accessible tutorial, Escape pause menu, or fullscreen/compact-window settings. It uses the existing runtime lab and F8 session panel. These steps test the current candidate only; see `FINAL_PROJECT_REPORT.md` for the target flow and remaining work.

## Launch and mission rules

Extract the entire Windows ZIP and run `Play.cmd`. Keep every DLL and the `BlindProtocol_Data`, `MonoBleedingEdge`, and `D3D12` folders beside the executable. Unity Editor is unnecessary. Close the Editor to free resources.

Offline play starts the **short mission**. Online, one Hacker plus one Field Agent also gets the short mission. One Hacker plus two or three Field Agents gets the full mission. The host selects the plan at match start and resets prior offline progress. The plan stays fixed after disconnects: a full mission never silently downgrades. Full extraction still requires at least two connected Field Agents.

The lab/navigation are generated on launch. Wait for the briefing, then click inside the window to capture the mouse. Alt+F4 exits. There are no mission saves/checkpoints.

## Default controls

- WASD move; mouse look; Shift sprint; Ctrl or C crouch; F flashlight.
- E interact; 1 Alpha / 2 Beta / 3 Gamma at an authorized station; G break/drop carried cargo.
- Tab switches local Agent/Hacker views offline. Online roles are fixed.
- F1 briefing; F8 session panel; F10 settings; F9 closes settings; Escape releases the mouse or cancels key capture.
- F10 > GAMEPLAY KEYS rebinds keyboard gameplay controls. Prompts and briefing show assigned keys. Tab, Escape, F1, F8, F9 and F10 stay fixed.

F10 pauses offline world time and alarm audio. Online settings do not pause the mission. Tab, Escape, and F8 do not pause offline guards: find cover before using Hacker tools.

## Complete the short mission

1. You spawn in **Intake**. Aim at the Intake terminal within interaction range and press E. Press Tab, select START for its request, and wait for completion. Tab returns to the Agent.
2. Use the central corridor to reach **Data Archive**, east of Intake. Repeat the terminal request and Hacker processing. The Hacker map is north-up.
3. Cross to **Analysis**, north of Intake. At its reagent station, press E to request synthesis.
4. Switch to Hacker. AUTHORIZE the Analysis request and read its reagent sequence. Return to Agent, aim at the same station with its prompt visible, and enter the sequence using 1/2/3 (or your assigned keys). Wrong input resets progress.
5. Press E to pick up the finished container. **Walk** to **Dispatch**, east of Archive. Sprinting, a hard sprint impact, or G breaks cargo. Broken cargo can be synthesized again.
6. Aim at the Dispatch extraction fixture and press E to deliver. Two terminal completions plus this delivery trigger Red Alert. Press E at Dispatch again to extract.
7. Containment terminal, Bioprocess/special reagents, and biometric consoles are inactive/not required in the short mission. There is no need to simulate a second identity.

The north row is Analysis, Bioprocess, High Containment; the south row is Intake, Data Archive, Dispatch. Service corridors and the southern observation-deck ramp provide alternate routes. Use room signs/current-area text and the Hacker map to orient yourself.

## Full online mission

Use the same build for all instances. Online service access and Dashboard provisioning have not been verified in a player. Local project linkage alone does not prove Authentication, Lobby, or Relay is enabled and reachable.

Launch separate instances with distinct cached authentication profiles and logs, for example `BlindProtocol.exe -bp-profile agent1 -logFile agent1.log`. Use `hacker`, `agent1`, `agent2`, and optionally `agent3`. Do not run two instances with the same profile.

1. Laptop 1: F8 > ONLINE BY CODE > ONLINE: HOST AS HACKER. Use the copy-code action to share the generated Relay room code. In this candidate its label may also mention a LAN address; share only the generated room code. Laptop 2: F8 > ONLINE BY CODE > enter the code > ONLINE: JOIN BY CODE.
2. Mark everyone READY. Host starts. One Agent selects short; two/three select full. Close F8 to control the Agent.
3. In a full mission, request/complete terminals at Intake, Archive, and High Containment.
4. Synthesize and deliver both Analysis and Bioprocess reagents. The Hacker communicates each sequence; Agents enter it locally.
5. Two distinct Agents activate containment consoles A/B within the displayed synchronization window. The special station unlocks; synthesize and deliver that reagent too.
6. All three terminals and three deliveries trigger Red Alert. Every connected Agent must be close to Dispatch extraction, and at least two Agents must remain connected. Interact to extract.

Full missions retain distinct-identity requirements. Offline second-Agent simulation exists only for development fixtures; the normal offline player uses the completable short mission.

## Online-only scope

Use the Relay room-code path for acceptance. Do not use the legacy LAN/IP controls in the current F8 panel; they are unverified and excluded from the requested release scope. The old release-checker schema still contains LAN rows and must be migrated to online-only before final sign-off.

## Difficulty and new missions

F10 > Next mission difficulty cycles presets. Selection saves locally and applies on offline restart or when the host starts a new match. Current mission settings stay locked; online clients display the host's difficulty.

| Preset   | Incident alert multiplier | Guard speed | Hack time | Biometric window |
| -------- | ------------------------- | ----------- | --------- | ---------------- |
| Relaxed  | 0.65                      | 3.2 m/s     | 5 s       | 12 s             |
| Standard | 1.0                       | 3.8 m/s     | 6 s       | 8 s              |
| Intense  | 1.3                       | 4.2 m/s     | 8 s       | 6 s              |

Offline, START NEW OFFLINE MISSION in F10 explicitly resets progress and reloads content using the selected preset. Online players must leave the session first. Check old cargo, alarm, door state, queue, objective progress, guards and input are reset. Presets have code/configuration validation; their balance still needs human testing.

## Settings and failure checks

- Test each sensitivity/invert-Y setting in actual movement. Set volume to zero, then restore it. Relaunch and verify saved settings.
- Test maximum text size at 1600×900, 1280×720 and a smaller resized window. Scroll to every settings/Hacker control. Check no clipping or scaling growth after repeated changes.
- Change Interact to an unused key such as R. Verify its prompt and behavior change, E stops interacting, and the override survives relaunch. Repeat for movement, crouch, sprint, flashlight, cargo and reagents.
- Reject duplicate keys such as W. Reject reserved menu keys without activating those menus. Escape cancels; ten seconds without input times out. Reset restores defaults and persists them. Keyboard activation must not capture Enter on the initiating frame.
- Open F8 then F10; close each in both orders. Input must stay blocked until both close. Clicking outside settings must not activate underlying Hacker controls.
- Check map shape cues: Agents square/facing, guards diamond/facing, terminals square, synthesis diamonds, cameras bars, extraction cross. Open doors and completed objectives have hollow centers. Read written guard states when color is ambiguous.
- Check event/alarm captions on/off without losing required instructions.
- Listen to door open/close feedback at normal play volume and verify distance attenuation. Confirm a blocked door close plays no false success sound; test volume and mute settings.
- Enter a wrong recipe and recover. Break cargo and resynthesize; three breakages trigger early Red Alert but required objectives remain finishable.
- In full missions, let synchronization expire and retry. The timer varies by preset; one identity must never satisfy both consoles.
- Use cover to break guard sight; compare standing/crouching and flashlight/noise responses. Capture should return the targeted Agent to Intake, lose only that Agent's cargo, and allow resynthesis.
- Online, check movement rejection/capture correction reaches the affected client and stale pre-correction poses cannot undo it. Check a command flood cannot stall other clients. These integration checks remain unrun.
- Disconnect/reconnect within 60 seconds; verify identity and inventory. Process-restart reconnect is not implemented. After grace expiry, carried cargo is recoverable through resynthesis. Expired lobby slots may be replaced; running-mission identities remain reserved.
- Remove the host: the match should end, not migrate authority. A full mission with fewer than two connected Agents must require reconnection or a new mission, not downgrade.
- After a host loss or failed reconnect, F8 > LEAVE SESSION must remain available. It should restore a fresh offline short mission even when the service cannot respond; close F8 to regain Agent input.

## Diagnostics, soak testing and release gate

`Play.cmd` writes `Player.log` beside the executable. Direct launches normally use `%USERPROFILE%/AppData/LocalLow/DefaultCompany/BlindProtocol/Player.log`.

Local reports are under that persistent-data folder's `Diagnostics` directory. Default report: `session-last.json`; `-bp-profile agent1` uses `session-agent1-last.json`. Each profile retains one previous report as `.previous`. A previous unclean termination is flagged on the next launch. Reports contain no raw log messages/account credentials and are not uploaded. Profiles must differ for concurrent local players.

Reports save at startup, each minute and normal exit. They include current/peak process working set, Unity allocated memory, startup/active time, error counts, and a bounded 1,800-frame p95/p99/max window. Offline pause does not count toward active soak time. Recent percentiles do not prove a whole-mission performance budget.

Start a fresh player process for each 30-minute offline/multiplayer soak in `PHASE_5_ACCEPTANCE.md`; do not combine several reset missions as one soak. Record the computer, driver, Windows version, resolution and build ID. Copy reports at minutes 5 and 30 for the memory-growth check. After a clean quit, fill actual outcomes in `PHASE_5_MANUAL_RESULTS.json`; leave unrun checks null.

From the extracted folder, run `./Check-Release.ps1 -DiagnosticsFile 'C:/path/to/session-last.json'`. It writes `RELEASE_GATE.json`. Missing evidence remains PendingAcceptance, failures remain Failed. `-RequireAccepted` returns exit 2 until every gate passes. The build receipt is generated by that build. EditMode evidence is included only when produced for the same source; old project-level XML is deliberately not copied into new builds. Neither receipt nor test XML replaces human gameplay acceptance.

For multiplayer acceptance, record separate online-by-code results for 2, 3, and 4 total players in `PHASE_5_MANUAL_RESULTS.json`. Each needs build ID, tester/date, host/client machines, topology, roles, expected/actual outcome, failures (write `none` if none), and player log paths. The current schema still has legacy LAN rows; do not fill them for this scope. Update the checker/schema to online-only before final sign-off.

## Automated checks and rebuild

The agent runs EditMode state/configuration/input tests and batch builds only. Editor PlayMode and standalone gameplay checks remain with you. The expanded PlayMode fixture includes full simulated-Agent and short mission/reset cases; it has not been rerun in this handoff.

Use Unity 6000.5.6f1 and `Tools/Build-Windows.ps1`, or the Editor menu Blind Protocol > Build Windows Test Player. Building validates content and difficulty assets before packaging. Data assets live at `Assets/_Project/Resources/BlindProtocol/Laboratory.asset` and `Mission.asset`; preserve mission IDs and rebuild/retest after edits.

For a failure, record build ID, role, room, objective state, exact action, expected/actual result and first relevant player-log error. Include the local diagnostic report. Shader compiler logs alone rarely identify gameplay failures.

# BLIND PROTOCOL — IMPLEMENTATION REPORT

## Current: BUILD 13 — visual polish (2026-12-10)

Visual only: no change to gameplay, guard AI, movement, networking or mission logic.

- **Rooms** (`LaboratoryFurnishing.FurnishRoom` / `FinishIsland`, called from `M1LabBootstrap.CreateLab`): six wall bays in each of the six rooms, furnished by purpose, finished cover islands, ceiling ducts and vents, doorway hazard stripes. Props are built from primitives, have no colliders and are static-batched.
- **Surfaces:** four CC0 ambientCG texture sets with UVs in metres (`LaboratoryFurnishing.Surface`).
- **Fix:** the floor "inlay edge" was a solid glowing slab over each room centre; it is now an outline. Glow strips are dimmer.
- **UI** (`VisualTheme`): menu backdrop grid and framed cards, accent bars on buttons, corner brackets, shorter objective panel.
- **Checks:** EditMode 121/121; PlayMode 17 passed, 1 skipped (screenshot capture, run separately); screenshots reviewed.
- **Build:** `Builds/BlindProtocol-Windows-Visual-Final/BlindProtocol.exe`, 0 errors, 1 warning (Unity services project link), launched at three resolutions with no errors or exceptions.
- **Frame time, Intel UHD 770, p95:** 12.8 ms at 1080p (was 10.5), 10.5 ms at 900p, 8.3 ms at 720p. Automated runs, not a played mission.
- **Remaining:** props are blocky primitives, not modelled assets; having no colliders, the player can walk into them; they are dim without the flashlight; doors and character models are unchanged. The Kenney Furniture Kit was not imported (no direct download link found).

## Previous: BUILD 12 — guard animation, flashlight and darkness (2026-12-10)

**Guards** (`GuardVisual.Build`, new `GuardAnimator` / `GuardGait`): the cube figure now has hip, knee, shoulder, elbow and head joints. Stride follows the guard's real ground speed, the body is lowered until a sole touches the floor, and the head scans while suspicious, investigating or searching.

**Gameplay change:** guards used one speed in every state. Chase and red alert keep the difficulty speed; patrol and return now use 55%, searching 70%, investigating 75%. Patrols are therefore easier to avoid than before.

**Multiplayer:** clients glide guards between the 10 Hz snapshots (`RemoteAgentPresentation`, which now snaps jumps over 4 m). Messages and protocol version are unchanged.

**Flashlight** (`AgentFlashlight`): range 28 m (was 18), peak intensity 160 (was 8), 62 degree cone with a 22 degree core, no shadows, dims near surfaces to avoid white-out. Guards still notice the beam at 18 m.

**Darkness** (`M1LabBootstrap`): lower ambient and reflections, the scene's directional light nearly off, room lights 11 (was 40), concourse 6 (was 28), denser fog. Emissive trims, signs and screens are unchanged. Red-alert lamps are stronger (`RedAlertFeedback`).

**Checks**
- EditMode: 121/121 passed. PlayMode: 17 passed, 0 failed, 1 skipped (opt-in screenshot capture, run separately and passed).
- Screenshots reviewed from Play Mode: light on/off, guard walking and running, exit door, red alert, Hacker camera feed.
- Build: `Builds/BlindProtocol-Windows-20261210-Build12/BlindProtocol.exe`, 0 errors, 1 warning (Unity services project link).
- Frame time on Intel UHD 770, p95: 10.5 ms at 1920x1080, 8.6 ms at 1600x900, 6.8 ms at 720p (60 FPS needs 16.7 ms). Automated run of about 40 s per resolution, not a played mission.

**Not verified:** motion and lighting judged by a person while playing; two-machine multiplayer.

## Previous: BUILD 10 sprint, 2026-12-10

Fixed online sprinting, added remote sprint noise, a countdown banner and an English/Spanish option. EditMode 117/117, PlayMode 16 passed and 1 skipped, Windows build 0 errors and 1 warning (not launched). Online checks are loopback only. Details: `IMPLEMENTED_STATUS.md`, last section.

## Earlier: recovery pass, 2026-12-10, BUILD 8

Per-stage status table and fixed defects: `IMPLEMENTED_STATUS.md`, last section. Manual checks: `TESTING_GUIDE.md`, section 12.

### Validation

| Check | Result |
|---|---|
| Unity 6000.5.6f1 batch compile | 0 errors |
| EditMode | 110/110 passed |
| PlayMode | 15 passed, 0 failed, 1 skipped (opt-in screenshots) |
| Windows x64 build | Succeeded, 0 errors, 1 warning (batch-mode build is not signed in to Unity services) |
| Build smoke launch, 20 s | main menu run: 0 errors, 0 exceptions, clean exit |

### BP-10 frame times, Intel UHD Graphics 770, uncapped, built player

| Resolution | Before p50 / p95 / p99 (ms) | After p50 / p95 / p99 (ms) |
|---|---|---|
| 1920×1080 | 12.8 / 14.8 / 15.3 | 8.1 / 9.7 / 10.1 |
| 1600×900 | not comparable (window opened at 1920×1002) | 6.3 / 7.4 / 7.6 |
| 1280×720 | 6.5 / 7.4 / 7.6 | 3.5 / 4.5 / 4.8 |

Method: `-bp-benchmark`, offline field view, view turning at the spawn point, guards patrolling, last 1800 frames of a 40 s run. One viewpoint only: the Hacker view with a live camera feed, red alert and online play were not measured.

Build folder for the measurements above: `Builds/BlindProtocol-Windows-20261210-BP11/` (not committed).

### Final test build (BUILD 9)

`Builds/BlindProtocol-Windows-Final-Test/BlindProtocol.exe` (not committed). Same code as BUILD 8 with a new menu stamp. EditMode 110/110, PlayMode 15 passed and 1 skipped. Build succeeded: 0 errors, 1 warning (Unity services project-link check in batch mode). The executable was launched twice for 30 s (main menu; offline mission via `-bp-benchmark`): 0 errors, 0 exceptions, clean exit. Not played by hand.

---

# Earlier report: BP-07 to BP-09 (historical)

**Date:** 2026-12-10
**Unity:** 6000.5.6f1
**This task:** BP-07, BP-08 and BP-09, with BP-01…BP-06 regression checks.
**Build:** `Builds/BlindProtocol-Windows-20261210-BP09/` (stamp `BP-07..09 BUILD 7 // 2026-12-10`), created once, after all three stages.

Evidence labels: **source**, **compiles**, **tested** (Unity Test Runner result read),
**build**, **unverified runtime** (not seen in a running player), **not verified online**,
**unmeasured** (no performance numbers).

---

## 1. Status table

| BP | Status | Evidence |
|---|---|---|
| BP-01 Terminal feedback | Preserved, no regression | `MissionInteractionRulesTests` pass, terminal prompt rules unchanged |
| BP-02 Tutorial | Preserved, no regression | Tutorial code untouched this task; EditMode + PlayMode pass |
| BP-03 Offline role switch | Preserved, no regression | PlayMode role/layout tests pass |
| BP-04 Countdown | Preserved, no regression | `EscapeStateTests` pass |
| BP-05 Failure / extraction | Preserved, no regression | PlayMode extraction-pad tests pass |
| BP-06 Guard search | Preserved, behaviour unchanged | `GuardStateModelTests` 8/8 |
| BP-07 Map readability | **Implemented** | New shared projection, labels rebuilt, 3 layout tests |
| BP-08 Shared visual system | **Implemented for every existing screen** | `VisualTheme.ApplyTo` + binder on 5 screens |
| BP-09 Environmental dressing | **Implemented (architecture, doors, workstations, guards, lighting)** | Source + build; runtime unverified |
| BP-10 Performance | Unmeasured, unchanged scope | One build measured only for build time |
| BP-11 Puzzle | Not implemented | Unchanged |

---

## 2. BP-07 — Hacker tactical map

### 2.1 What was wrong

The labels were created in `BuildHackerPanel` as children of the map object, positioned by
RectTransform anchors taken from `Layout.Normalize`, while the map object itself was resized by an
`AspectRatioFitter` in `FitInParent` mode. Geometry and labels therefore had two different sources of
truth for the drawing rectangle, the labels had no background or clipping protection, and there was
no single place that computed where a room is on screen. That path was never verified, so the labels
could be lost without any code error.

### 2.2 What changed

- **New `MapProjection`** (`Core/MissionInteractionRules.cs`): `Normalize`, `Fit` (largest
  aspect-correct rectangle, centred), `ToMap`, `LabelRect` (label width follows room width, clamped).
  Geometry and labels now use the same functions.
- **`HackerMapGraphic.MapRect`** returns the fitted map rect; `OnPopulateMesh` fills the panel
  background first, then draws every marker inside `MapRect` and a cyan border around it. The
  `AspectRatioFitter` was removed.
- **`BuildMapLabels` / `RefreshMapLabels`** (`PrototypeHudPresenter`): one label per room, each a dark
  plate plus a no-wrap TMP text, parented to the map object, raised with `SetAsLastSibling`, placed
  with `anchoredPosition` from `MapProjection.LabelRect`, clamped so the plate stays inside the map,
  and re-fitted every HUD refresh (10 Hz) so a resized window repositions and rescales the names.
  Font size follows the plate width (11–15 px).
- **Legend** rebuilt from one table and now lists 10 symbols: agent, patrol guard, suspicious/searching
  guard, pursuing guard, waiting terminal, queued/processing terminal, hacked terminal, chemistry,
  camera/door, extraction. Search guards use violet on the map, returning guards muted.
- Map content already covered: room shapes, block geometry, doors with open/closed colour, required
  and optional terminals with phase colours, containers, cameras with online state, extraction cross,
  agents with facing, guards with facing and state colour.

### 2.3 Tests

Three new EditMode tests: map aspect fit and centring, world-corner/centre normalisation and
`ToMap`, and label width clamping plus containment. All pass.

### 2.4 Remaining uncertainty

The map was not seen in a running player. The rendering path is now single-source and testable, but
"the names are readable on screen" is still **unverified runtime**.

---

## 3. BP-08 — Shared UI visual system

`VisualTheme` already existed but was used only by the in-game HUD. It now owns the look of every
existing screen:

- **New `VisualTheme.ApplyTo(GameObject)`**: walks a screen and retints only **near-neutral** colours
  (max−min ≤ 0.06), so accent, warning, danger and success colours keep their meaning. Opaque greys
  become the graphite panel colour, translucent ones become raised panel with their alpha kept;
  buttons get the shared hover/pressed/disabled colour block; neutral text becomes main or muted text,
  and neutral text at 22 px or larger becomes cyan as a title.
- **New `VisualThemeBinder`** component: applies the theme once, in `LateUpdate` of the first frame
  after the screen is built, so it never styles a half-built hierarchy. It is added to the canvas of
  `MainMenuPresenter`, `MultiplayerMenuPresenter`, `PauseMenuPresenter`, `Phase5SettingsOverlay` and
  `TutorialOverlay`. `PrototypeHudPresenter` already used `VisualTheme` directly.
- Covered screens: main menu, online create/join, lobby and readiness, Field HUD, Hacker workstation,
  pause, tutorial, prompts and objective panels, failure screen, settings and rebinding rows.
- No layout, handler, navigation, focus, session or input code was changed. The binder only writes
  colours.

**Preserved behaviour:** the same buttons, the same handlers, the same `SetMenuOpen` ownership, the
same cursor handling, the same online flow. PlayMode menu/lobby/pause tests still pass.

**Unverified:** the restyled screens were not viewed. Resolutions were not checked visually; all
canvases already use `CanvasScaler` with `ScaleWithScreenSize` and a 1920×1080 reference.

---

## 4. BP-09 — Environmental dressing

### 4.1 Existing assets reused

Only what is in the repository: Quaternius Modular SciFi MegaKit (`Door_Frame_Square`, `Door_Simple`,
`Prop_Barrel_Large`, `Prop_Crate3`, `Prop_Computer`, `Prop_Light_Floor`), Kenney Factory
(`machine.fbx`), and the project's own `GreyboxLit` material. All new structure is procedural
primitives with shared cached materials. No asset was downloaded, and no new package was added.

### 4.2 Architecture (`M1LabBootstrap.DressRoom`)

Per room, all collider-free and outside the gameplay geometry:

- Two rows of recessed wall panels with emissive seams on both long walls, plus four structural ribs
  per wall so the wall is no longer one flat plane.
- Conduit runs at 4.95 m with three vertical drops per wall.
- Portal-wall cladding, door-side frames and an emissive header on both ends.
- Three ceiling beams, a ceiling cove light line, and a visible lamp housing plus emissive lens under
  each room light.
- Floor inlay with an emissive edge, base trim and an upper accent band.
- New `DressRoomIdentity` gives each room equipment for its function: server racks with LED strips in
  Data Archive; benches, sample racks and reagent tanks in Analysis and Bioprocess; hazard stripes,
  containment posts and a blast shutter in High Containment; reception desk, screen and lockers in
  Intake; loading crates, a dispatch rail and a green beacon in Dispatch.

Room signs keep the existing world-space TMP object but now use a readable 1.15 font size, an 8×1.6
rect, a larger backing plate and an emissive top edge.

### 4.3 Doors

`PrototypeDoor.Awake` no longer loads `Door_Simple` onto the 3 m greybox cube. The cube renderer is
hidden, and the door is built from primitives at real doorway size: two jambs, header, threshold,
a 2.84 × 3.06 m sliding leaf with a seam, a sill light and a state lamp that turns green when open and
red when closed. The existing `Update` slide, `Toggle`, collider, `NavMeshObstacle`, sensor trigger and
audio are unchanged.

### 4.4 Workstations, containers, cameras, extraction, consoles

- `CreateComputer`/`BuildWorkstation`: desk, modesty panel, monitor with an emissive screen, keyboard,
  tower and tower light. The monitor material follows the real terminal phase
  (`PrototypeComputer.Update`): waiting cyan, requested amber, processing bright cyan, hacked green,
  not-required grey. The root collider remains the interaction target.
- `CreateStation`: hazard base, base stripe, hood and status bar around the Kenney machine, and the
  container world label from the earlier hotfix.
- `CreateCamera`: housing, hood, emissive lens and mount instead of a white cylinder.
- `CreateExtraction`: marked pad, pad edge markers, two beacons with lamps and a gantry beam.
- `CreateConsole`: console body, screen, hand plate and scanner light for the Two-Man Switch.

### 4.5 Guards (user-authorized visual exception)

`GuardVisual.Build` (in `Core/GuardAI.cs`) hides the capsule renderer and builds a 1.9 m humanoid from
26 primitives: helmet, visor, head, neck, chest plate, torso, shoulders, arms, gloves, belt and pouch,
pelvis, legs, knee pads, boots, backpack, radio, chest light and sidearm. The role colour from
`CreateGuard` drives the visor and chest light; the uniform is graphite with steel-grey armour.
Materials are cached, so the whole set uses three materials.

Preserved exactly: the guard root object, its capsule collider (still the raycast and doorway target),
`NavMeshAgent`, `GuardPerception`, `GuardDecision`, `GuardStateModel` (patrol → suspicious →
investigating → searching → returning → patrol), patrol routes, red alert, and the snapshot state
integer.

### 4.6 Lighting

Ambient raised from 0.19 to 0.26 and fog density lowered from 0.012 to 0.008 so rooms are no longer
washed flat or pitch dark; room lights raised to intensity 36 / range 40 and concourse lights to 24/28.
Fixtures are now visible. Still no real-time shadows, and no extra light count (six room lights plus
five concourse lights), which keeps the UHD 770 target in mind. No post-processing was added.

### 4.7 Performance

Shared materials only: `DecorMaterial`, `PartMaterial`, `DoorMaterial`, `GuardVisual.Material` and the
screen materials are all cached per (colour, emissive). No per-frame allocations were added except the
existing HUD string work. The new object count is roughly 60 per room plus 26 per guard.
**No frame timing was measured**; BP-10 stays open.

---

## 5. Files changed

| File | Change |
|---|---|
| `Core/MissionInteractionRules.cs` | New `MapProjection` |
| `Core/M1LabBootstrap.cs` | Lighting, lamp fixtures, panelled room architecture, `DressRoomIdentity`, sign sizing |
| `Core/PrototypeWorldComponents.cs` | Procedural door (jambs, leaf, lamp, state colours); `PrototypeComputer.Screen` + phase colour |
| `Core/PrototypeGameManager.cs` | `BuildWorkstation`, `CreatePart`, `PartMaterial`; station, extraction, camera, console visuals; `GuardVisual.Build` call |
| `Core/GuardAI.cs` | `GuardVisual` humanoid builder (AI logic unchanged) |
| `UI/PrototypeHudPresenter.cs` | `MapRect`, map labels, legend table, `VisualTheme.ApplyTo`, `VisualThemeBinder`, build stamp |
| `UI/MainMenuPresenter.cs` | Theme binder, build stamp |
| `UI/MultiplayerMenuPresenter.cs`, `UI/PauseMenuPresenter.cs`, `UI/Phase5SettingsOverlay.cs`, `UI/TutorialOverlay.cs` | Theme binder |
| `Tests/Editor/MissionInteractionRulesTests.cs` | 3 map projection/label tests |

No scene, prefab, package, collider, gameplay root, NavMesh route, network command, objective or
mission asset was changed. BP-01…BP-06 code is untouched apart from the visual layer.

---

## 6. Validation

| Check | Command | Result |
|---|---|---|
| Runtime compile | `dotnet build BlindProtocol.Runtime.csproj` | 0 errors |
| Test project compile | `dotnet build BlindProtocol.EditModeTests.csproj` | 0 errors |
| Full EditMode suite | `Unity.exe -batchmode -runTests -testPlatform EditMode` | **93 / 93 passed** (two initial failures were wrong expectations in the new label tests; fixed, then the whole suite passed) |
| PlayMode smoke fixture | `-testFilter BlindProtocol.Tests.PrototypePlayModeSmokeTests` | 10 / 12 passed |
| Windows build | `-executeMethod BlindProtocol.Editor.StandaloneBuild.BuildWindows` | Succeeded, 0 errors, 1 warning, 15.8 s |
| Visual inspection | not run | player not launched |
| Performance measurement | not run | no frame times |
| Two-machine online test | not run | none |

**The two PlayMode failures** are `CrouchingLowersEyeAndCannotStandUnderLowCeiling` and
`AgentMovementAndInteractionAreOperational`. They fail at their first synthesized keyboard-input
assertion. They failed identically in three earlier runs (before BP-07…BP-09 work and before BP-04…06
work), and the files they exercise (`AgentController`, `GameplayInput`) were not modified in this
task. The likely cause is input synthesis in batch mode, not gameplay logic, but that remains an
inference: it was not proven, and those two tests are **not** claimed to pass.

---

## 7. Build

- Folder: `Builds/BlindProtocol-Windows-20261210-BP09/` (new; the BP-06 build and all earlier builds
  are untouched).
- Executable: `Builds/BlindProtocol-Windows-20261210-BP09/BlindProtocol.exe`.
- `BUILD_RESULT.json`: `Succeeded`, 6000.5.6f1, 0 errors, 1 warning, 173,722,081 bytes,
  built 2026-12-10T07:59:05Z.
- `BlindProtocol.Runtime.dll` contains `GuardVisual`, `MapProjection` and `VisualThemeBinder`.

---

## 8. Known limitations

- Nothing from BP-07, BP-08 or BP-09 was seen on screen. The map label path and the theme walker are
  source-verified and test-covered where they are pure logic; the look itself is unverified.
- Guard visuals are static. There is no walk animation; guards glide on the NavMesh. No animation
  system was added (none exists in the project).
- Room architecture is procedural primitives, not a modular kit rebuild. It reads as panelised
  structure, but it is not a new art pass.
- Lighting is tuned by eye from source values; contrast and brightness still need a look in the player.
- BP-10 (performance) and BP-11 (puzzle) are untouched. Performance of the added geometry is
  unmeasured.
- The online countdown/failure and all online flows remain untested with two machines.

---

## 9. Manual check

1. Run `Builds\BlindProtocol-Windows-20261210-BP09\BlindProtocol.exe`; the menu must show
   `BP-07..09 BUILD 7`.
2. Main menu, Play Online, Settings and Pause must share one graphite/cyan look with visible hover and
   disabled states, and every button must still work.
3. Start the mission, press TAB, look at the Hacker map: every room must show its name on a dark plate
   inside the room rectangle, and the legend must explain the symbols.
4. Resize the window between 1280×720 and 1920×1080: the map and the names must stay inside the panel
   and remain readable.
5. Walk the lab: panelled walls, ribs, conduits, ceiling beams, benches, racks, tanks, hazard markings;
   doors slide with a green lamp when open; terminal screens change colour with their state.
6. Look at a guard: it must be a humanoid with helmet and visor, not a capsule, and must still patrol,
   chase, search and return as before.

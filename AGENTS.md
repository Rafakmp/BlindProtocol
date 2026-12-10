# Blind Protocol — Freebuff Project Rules

## Mission and scope
Blind Protocol is a Windows PC asymmetric co-op stealth game: one Hacker and one to three Field Agents. The immediate goal is a finishable player-facing build, prioritizing the main menu and online room-code flow, then pause/tutorial/display usability, then a fresh build.

Use `DEVELOPMENT_PLAN.md` as the active one-day execution plan and `IMPLEMENTED_STATUS.md` as the handoff inventory. `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md` remains the detailed acceptance specification. `GDD.md` remains the design source, but its old “Phase 1 only” implementation limit is superseded by the user's later online/final-UX plan. Do not redesign the game.

## Required reading
Before edits, read:
1. `IMPLEMENTED_STATUS.md`
2. `DEVELOPMENT_PLAN.md`
3. `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md`
4. `GDD.md`
5. `TESTING_GUIDE.md`
6. `ASSET_REPLACEMENT_LIST.md` and `ASSET_LICENSES.md` when touching assets

Inspect the live project. Reports are historical evidence, not proof that current code works.

## Non-negotiable safety rules
- First inspect `git status --short`, current branch, existing diffs/untracked files, Unity version, `Packages/manifest.json`, and `Packages/packages-lock.json`.
- Preserve all existing user work. Never run `git reset`, `git clean`, bulk deletion, mass reformatting, or overwrite unrelated files. Do not commit/push unless explicitly asked.
- Create a restore point/branch only if safe and without discarding existing dirty work. If the working tree is already dirty, record it and work around it.
- Extend existing systems. Do not create a second session/network manager, input path, pause owner, settings system, UI framework, or gameplay bootstrap.
- Preserve NGO authority, ownership, stable IDs, mission data, colliders, trigger volumes, interaction anchors, map/navigation geometry, and network roots. Put visual replacements under visual children.
- No paid services, paid assets, new general-purpose packages, or broad asset imports. The user requested a Freebuff/Unity MCP setup; the one free Unity MCP package may be added only after checking it is absent and recording the manifest/lock change. Do not add unrelated packages.
- LAN/IP joining is not a player-facing mode. Keep the existing Relay/Multiplayer Services/NGO room-code path. Do not substitute LAN if Relay is blocked.
- Host is Hacker. Joining players are Field Agents. Two total players use the short mission; three/four total players use the full mission. A started mission must not silently downgrade after disconnects. Host migration is not implemented; host loss ends the match.
- Use existing runtime uGUI/TextMesh Pro patterns. Do not introduce a new UI toolkit.
- Function before decoration. Do not spend the sprint replacing all 3D assets, characters, shaders, or audio.

## Test and validation rules
- Do not enter Unity Editor Play Mode or launch the standalone game for manual testing. The user performs visual/runtime and two-laptop acceptance.
- Allowed: source inspection, static checks, C# compilation, current-source EditMode tests, batch Windows build, build/ZIP/hash validation, and safe MCP inspection. Do not use MCP tools that enter Play Mode.
- Never report a test/build as passed unless the exact command ran and its result was observed. Distinguish source inspection, compilation, EditMode tests, build, visual inspection, and human multiplayer acceptance.
- Do not use old test counts or the 2026-12-04 build as proof for current source.
- After work, update `IMPLEMENTED_STATUS.md`, `TESTING_GUIDE.md`, and `ONLINE_UX_IMPLEMENTATION_REPORT.md` (create the latter if absent). Include exact changed files, commands/results, known blockers, and user tests still required.

## Implementation discipline
- Audit before editing. Trace startup scene → bootstrap → current UI → session lifecycle → settings/input ownership.
- Read the relevant class and its callers before changing it. Prefer small, reversible changes and compile after each coherent stage.
- Keep changes scoped to the active plan. If time is short, prioritize the online start-to-match critical path over optional polish.
- Do not invent controls or tutorial mechanics. Derive them from current input bindings and scripts; `TESTING_GUIDE.md` may be stale.
- If a service/dashboard/credential issue blocks actual online creation, implement clear actionable UI error states, document the precise blocker and evidence, and continue with independent work. Never claim an online session worked without real evidence.
- Do not ask the user questions answered by these files. Ask only for an unavoidable credential or genuinely blocking decision.

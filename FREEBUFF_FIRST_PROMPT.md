# First Freebuff Prompt — Blind Protocol One-Day Sprint

Paste this into Freebuff Desktop with the **Blind Protocol Unity project root** open, project instructions enabled, Unity open, and Freebuff in **Build** mode.

---

You are the lead Unity engineer for **Blind Protocol**. Your objective is to deliver the best credible Windows build candidate possible in one focused day. Read `AGENTS.md`, `IMPLEMENTED_STATUS.md`, `DEVELOPMENT_PLAN.md`, `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md`, `GDD.md`, and `TESTING_GUIDE.md` first. Read `ASSET_REPLACEMENT_LIST.md` and `ASSET_LICENSES.md` only if an asset change is actually necessary.

**Important:** the status file is based on previous reports, not a live source audit. Do not recreate reported systems. Inspect the current code, scene startup, package versions, Git status, existing session lifecycle, UI presenters and pause/settings/input ownership before editing.

## Execute now

1. **Audit without changing files:** report dirty/untracked Git state, Unity/package versions, startup/build scene, current bootstrap, existing UI/menu/session/settings systems, service configuration evidence, and available build/test commands. Do not reset/clean/stash or overwrite any pre-existing work.
2. **Implement P0 first:** create/repair the real main menu and player-facing online flow using the existing architecture: Play Online → Create Room / Join with Code → lobby → start existing mission. Add room-code copy, roster, player count, roles, readiness, mission variant, start requirements, loading/cancel/back, actionable failures, clean leave and return. Host is Hacker; joining clients are Field Agents. Two total players = Short Mission; three/four = Full Mission. Keep all LAN/IP options hidden from player UI. Do not create a second network/session manager.
3. **Then P1:** integrate Escape pause with the current settings/input owner; online pause must remain a local overlay and never change shared `Time.timeScale`. Add a skippable 2–3 minute tutorial reachable from main menu and pause, using only controls/mechanics confirmed from live bindings/scripts. Add fullscreen and small-window mode if time permits.
4. **Then P2:** apply minimal coherent industrial-security UI styling using existing uGUI/TMP and existing licensed resources only. Do not spend this sprint replacing the environment or characters.
5. Compile, run current-source EditMode tests that are relevant, inspect your diffs, and create a fresh Windows x64 build if the repository's build pipeline is available. Update `TESTING_GUIDE.md`, `IMPLEMENTED_STATUS.md`, and `ONLINE_UX_IMPLEMENTATION_REPORT.md` with real results and pending human checks.

## Hard boundaries

- Extend existing systems; preserve mission state, IDs, colliders, ownership, anchors, map/NavMesh, network authority and existing user changes.
- No paid assets/services, broad asset imports, unrelated package upgrades or broad rewrites. The user has separately requested Unity MCP setup; do not modify Unity packages for any other reason.
- Do not enter Unity Editor Play Mode or launch the player. Do not use MCP Play Mode tools. The user will perform manual visual/runtime and two-laptop online tests.
- Do not claim Relay works unless there is actual service/session evidence. If a Dashboard-only setup or credential blocks service access, document the exact blocker, implement actionable UI error states where possible, and continue independent work. Never fall back to LAN.
- Do not invent tutorial controls. The old `TESTING_GUIDE.md` may be stale; inspect current input bindings.
- Do not claim old tests or the 2026-12-04 build validate current code.
- Do not ask questions answered by the handoff files. Ask only for an unavoidable credential or genuinely blocking user decision.

## Time management

Prioritize in this exact order: (1) launch menu + online room-code critical path, (2) lobby/readiness/role/mission/cleanup, (3) Escape pause + input ownership, (4) tutorial, (5) display/responsive layout, (6) minimal styling, (7) build and handoff. If time is running out, drop styling/assets first, then optional display polish; do not sacrifice correct session cleanup, host authority, compilation or truthful reporting.

At the end, provide: changed files by feature, existing systems reused, exact commands and outputs, fresh build path/hash if created, blockers, and the precise manual acceptance steps I must perform. Keep progress updates short and actionable.

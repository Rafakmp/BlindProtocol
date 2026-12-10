---
name: blind-protocol-unity-sprint
description: Use when implementing or debugging Blind Protocol in Unity — main menu, online room-code flow, pause/settings, tutorial and Windows builds, inside the existing NGO/Relay/uGUI architecture.
---

# Blind Protocol Unity Sprint — Project Skill

Use this skill whenever implementing or debugging Blind Protocol in Unity.

## Objective
Finish the highest-priority player-facing UX and online room flow by extending the existing Unity project. Protect the existing mission and multiplayer architecture.

## Required context
Read `AGENTS.md`, `IMPLEMENTED_STATUS.md`, `DEVELOPMENT_PLAN.md`, `FINAL_DEVELOPMENT_PLAN_ONLINE_UX.md`, `GDD.md`, and `TESTING_GUIDE.md` before making relevant changes. The status report is documentation-based; inspect live code to verify every claimed system.

## Workflow
1. Inspect Git status and the relevant source files before editing.
2. Trace current callers, owners, input routing and lifecycle before changing a component.
3. Identify the exact existing classes/assets to extend. Explain a concise plan, then implement in small increments.
4. Compile or run the narrowest relevant current-source test after each coherent change.
5. Review the diff for unrelated edits, duplicate managers, broken references and accidental package changes.
6. Record the exact commands and observed results. State unrun checks clearly.

## Unity constraints
- Target reported baseline: Unity 6000.5.6f1, URP 17.5.0, Input System 1.20.0, NGO 2.13.3, Multiplayer Services 2.4.1, Transport 2.7.4. Verify actual package files before relying on versions.
- Use existing uGUI and TextMesh Pro conventions.
- Extend `MultiplayerSessionController`, `MultiplayerMenuPresenter`, `Phase5SettingsOverlay`, `PrototypeHudPresenter`, `M1LabBootstrap`, and current mission managers where they exist and fit.
- Never create duplicate session/network managers, pause/settings owners, input routes, bootstrap systems or UI frameworks.
- Preserve host authority, session lifecycle, unique Agent identity, mission IDs/data, ownership, colliders, trigger volumes, interaction anchors, map/NavMesh positions and network object roots.
- Keep LAN/IP out of player-facing menus. Do not substitute LAN for Relay.
- Host is Hacker. Two total players use Short Mission; three/four use Full Mission. Host loss ends the match; do not imply host migration exists.
- Online pause is local-only and must not modify shared `Time.timeScale` or remote audio/simulation.
- Derive tutorial labels/controls from live bindings; never assume the old testing guide is fully current.
- No paid assets/services, broad art imports, new packages (except the specifically approved Unity MCP setup), or unrelated refactors.

## Testing limits
Do not enter Editor Play Mode or launch the standalone player. Use source inspection, compilation, EditMode tests, static checks and batch builds. The user performs visual, runtime and two-laptop online acceptance. Never claim a behavior passed based on code presence, old test results or a successful build alone.

## Scope priority
1. Main menu and online room-code flow.
2. Lobby readiness/roles/mission selection and robust back/leave/error handling.
3. Escape pause, settings integration and short tutorial.
4. Fullscreen/windowed compact mode and responsive layout.
5. Minimal visual styling and fresh Windows build.
6. Defer final 3D art, animations, audio overhaul and optional features.

If an online service setting/credential is unavailable, document the exact blocker, build actionable failure states and continue independent work. Never fake online success.

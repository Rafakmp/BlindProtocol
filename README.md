# Blind Protocol — Freebuff Handoff Pack

This pack is designed for a one-day Freebuff sprint. Copy these files into the root of the actual Unity repository, replacing the old `AGENTS.md` only after keeping a backup.

## Files

- `AGENTS.md` — short, active project rules for Freebuff.
- `DEVELOPMENT_PLAN.md` — prioritized one-day execution plan.
- `IMPLEMENTED_STATUS.md` — reported implementation inventory; verify every item against live source before changing it.
- `FREEBUFF_SETUP.md` — Windows/Desktop, skills, Unity MCP and plugin setup.
- `FREEBUFF_PROJECT_SKILL.md` — content for one project-level skill, if the installed Freebuff version supports registering it.
- `FREEBUFF_FIRST_PROMPT.md` — first Build-mode prompt to paste into Freebuff.

## Recommended order

1. Back up current project files and inspect `git status`.
2. Copy the six handoff documents plus this README into the actual Unity project root. Preserve the other original reports and files.
3. Open the Unity project and Freebuff Desktop; enable project instructions so `AGENTS.md` is loaded.
4. Follow `FREEBUFF_SETUP.md` to register the project skill and connect Unity MCP. Do not install unrelated plugins.
5. Paste `FREEBUFF_FIRST_PROMPT.md` in Freebuff Build mode.

The pack is not the Unity project itself and does not contain scripts/assets. It is based on the seven Markdown documents supplied for this review. It does not claim to have inspected the live C# source tree.

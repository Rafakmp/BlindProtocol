# Blind Protocol

Blind Protocol is an asymmetric co-op stealth game for one Hacker and up to three Field Agents. The current project is an unfinished greybox prototype. It has a Windows x64 candidate, but still needs a proper start menu, polished online room flow, pause/tutorial/display UI, remaining asset replacements, and human multiplayer acceptance.

## Project handoff

- [FINAL_PROJECT_REPORT.md](FINAL_PROJECT_REPORT.md) — consolidated phase history, actual validation evidence, current blockers, build details, and completion plan.
- [TESTING_GUIDE.md](TESTING_GUIDE.md) — steps for testing the current interim candidate. The planned main menu and UI are not yet in that build.
- [ASSET_REPLACEMENT_LIST.md](ASSET_REPLACEMENT_LIST.md) — remaining asset tracker and import guidance.
- [ASSET_LICENSES.md](ASSET_LICENSES.md) — imported asset source and license register.
- [GDD.md](GDD.md), [PHASE_1_SPEC.md](PHASE_1_SPEC.md), [ASSET_POLICY.md](ASSET_POLICY.md) — design, milestone, and asset constraints.

## Current build

The latest candidate was built on 2026-12-04 and is packaged at `Builds/BlindProtocol-Windows-20261204-160245.zip`. The player was not launched by the assistant. Treat it as an interim test candidate, not a finished game. See the consolidated report for receipt and hashes.

The project uses Unity 6000.5.6f1. The build scene is `Assets/Scenes/SampleScene.unity`; gameplay is generated at runtime. Building does not launch the game.

## Current multiplayer decision

Use online room codes through the existing Relay/NGO path. Host is Hacker. Two total players use the short mission; three or four use the full mission. LAN/IP joining is outside current scope. Multiplayer remains unaccepted until real online tests pass.

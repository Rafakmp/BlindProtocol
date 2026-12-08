# Phase 5 acceptance and initial budgets

> Scope update (2026-12-08): multiplayer acceptance is online-by-code only. The LAN rows in the older results schema are deprecated and must not be treated as user requirements. `Tools/Check-Release.ps1` still expects legacy LAN rows; migrate that checker/schema before final sign-off.

These are proposed development targets, not measured results. Final acceptance requires recorded hardware, GPU driver, Windows version, resolution, build receipt, player count, and player logs. No run described below has been performed by the agent.

## Standalone target

Windows x64, 1600×900 windowed baseline; repeat UI checks at 1280×720 and 1920×1080. Record the actual graphics API and quality level. Hardware is not specified yet, so do not publish minimum/recommended requirements from these targets.

- Aim for 60 FPS during a complete mission; steady-state 95th-percentile frame time at most 25 ms and 99th percentile at most 50 ms. Measure after startup/navigation construction; report startup separately.
- Target startup to controllable mission within 15 seconds on the recorded test computer. Target total process working set below 1 GiB for this greybox build.
- A 30-minute offline soak should produce no exceptions, softlocks, duplicate deliveries, lost required objectives, or unexplained sustained memory growth. Compare memory at minutes 5 and 30 after equivalent routes; investigate growth over 100 MiB.
- Repeat a complete mission and 30-minute session with one Hacker plus two/three Agents. Record latency, disconnects, recovery outcomes, and host loss. Performance alone cannot pass unfinished Phase 4 authority/recovery gates.
- Also complete the two-player short mission (one Hacker + one Agent): two terminals, Analysis reagent, no biometric/special reagent requirement. Full missions require at least two connected Field Agents and never downgrade after disconnect.
- Release sign-off requires separate real Online-by-Code runs with 2/3/4 total players. Two players test the short route; three/four test the full route. Do not let one player count pass for another. Record build ID, tester/date, host/client machines, roles, expected and actual result, failures, and log paths for every run in `PHASE_5_MANUAL_RESULTS.json`.

## Input and accessibility

- Every delivered setting must affect its actual consumer and survive a clean player restart. Shared local preferences must be clearly identified.
- All settings controls must be reachable by scrolling and clickable at each baseline resolution. Check maximum preferred text size, long status strings, the Hacker queue, and all session controls.
- Map actors, objective types, open doors, and completed objectives must have shape/state cues usable without relying on hue. Verify the legend matches the rendered shapes.
- Offline settings must freeze world time/guard capture and pause alarm audio, then restore prior state. Online settings must not pause the host mission or transport.
- Opening both menus must retain input ownership until both close. Modal settings must block clicks reaching underlying gameplay controls.
- Optional captions must reflect interaction feedback and alarm state while required mission instructions remain visible when captions are disabled.
- Keyboard gameplay rebinding is implemented. Complete actual conflict/cancel/timeout/reset/relaunch and action-consumer checks before marking input acceptance complete. Menu/recovery keys remain fixed; gamepad/touch schemes are not implemented.
- Test all three presets, next-mission locking, and explicit offline restart/reset. Check multiplayer clients display the host's difficulty and mission plan.
- Test online guard capture and host movement correction, stale correction acknowledgements, command-rate isolation, expired lobby replacement, and reconnect grace.

## Release gate

Compilation/build success is necessary but insufficient. Require a current full regression result, complete mission walkthroughs, recorded accessibility/performance/soak outcomes, no open critical/high gameplay defects, and completion of Phase 4 multiplayer gates. Final art remains deferred until mechanics acceptance. Follow `TESTING_GUIDE.md` for the actual mission and settings checks.

Use `Tools/Check-Release.ps1` (or the copy beside the player) with the actual diagnostic report and `PHASE_5_MANUAL_RESULTS.json`. Unknown checks stay null/PendingAcceptance. The checker requires six separately evidenced `multiplayerRuns` records; legacy `multiplayerMissions` is now only their derived summary and cannot accept the matrix by itself. `-RequireAccepted` exits 2 until all checks pass. Included synthetic checker fixtures never count as real measurements. The diagnostic soak check uses active mission time and process peak working set; the recent 1,800-frame percentile window still needs a human whole-session review.

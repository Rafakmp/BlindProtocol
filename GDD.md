# Blind Protocol — GDD

## Pitch
Asymmetric cooperative stealth/heist for 2–4 players: 1 Hacker ("Guy in the Chair") and up to 3 Field Agents. Hacker uses a 2D tactical interface to guide Agents through a secured industrial laboratory. Agents explore in first-/third-person without a minimap and rely on communication, flashlight, and environmental awareness.

## Roles and objectives
**Hacker (future):** 2D top-down map showing Agent positions, four guards/patrol routes, cameras, hackable PCs, doors/controls, and laboratories. HUD: global alert 0–100%, at least 3 PC objectives, 2 standard chemicals, and 1 maximum-purity chemical.

**Agents:** Explore without global view. Flashlights can expose Agents and increase global alert.

**PCs (future):** Hack at least 3 computers. If multiple Agents connect simultaneously, Hacker processes one request at a time.

**Chemistry (future):** Synthesize 2 standard chemicals and 1 special maximum-purity chemical. Hacker communicates exact button/lever sequences. Transport each chemical once, slowly, to extraction. Running, collisions, or dropping/breaking the container destroys it and sharply raises alert. Three cumulative breakages immediately trigger Escape/Red Alert.

**Two-Man Switch (future):** Two different Agents simultaneously activate separate biometric consoles to release the special chemical; Hacker coordinates and controls nearby doors.

## Guards and alert
Exactly four guards with distinct Pac-Man-inspired roles: Chaser (last known position), Ambusher (intercepts route), Flanker (alternate approach), Patrol Specialist (coverage/investigation). At 0–99% alert, guards patrol and investigate flashlight exposure, noise, and security incidents. At 100%, alarms/red lighting activate and guards abandon patrol to hunt Agents. Guards are slightly slower than Agents in a straight line. During final escape, Hacker camera feeds intermittently fail and door controls temporarily glitch.

## Roadmap
1. **Playable laboratory prototype:** single-player Agent, lab blockout, movement, flashlight, interactions, four guards, stealth detection, alert and basic Red Alert.
2. **Hacker and objectives:** tactical map, cameras, doors, PC hacking/prioritization, chemical synthesis/transport, Two-Man Switch.
3. **Multiplayer:** 2–4 player sessions, role assignment, synchronized gameplay, authoritative state, optional voice.
4. **Escape and polish:** full escape behavior, strategic pursuit, camera/door glitches, final assets, animation, audio, optimization, balance, builds.

**Scope:** Only implement Phase 1 until explicitly instructed otherwise. Do not silently redesign this GDD.

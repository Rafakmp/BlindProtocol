# Blind Protocol — Asset Policy

Phase 1 is greybox-only:
- Use Unity primitives, ProBuilder, and simple placeholder materials.
- Reuse existing assets only if already present and suitable.
- Do not download, purchase, or import asset packs.
- Do not create final models, animations, textures, audio, or visual effects.
- Keep gameplay logic independent of visuals; placeholders must be replaceable by prefabs without rewriting gameplay systems.
- Use simple shapes/colors for Agent, guards, doors, computers, lab, flashlight and UI.
- Record each placeholder and planned final replacement in `ASSET_REPLACEMENT_LIST.md`.
- Avoid visual polish until Phase 4.

Functional lighting is allowed, including a simple red-light placeholder for Red Alert.

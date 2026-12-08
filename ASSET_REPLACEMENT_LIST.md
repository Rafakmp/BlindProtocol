# Blind Protocol — Final Asset Replacement Plan

This is the sourced shopping list for replacing the current greybox presentation. It favors free, commercial-use assets with clear licenses and a consistent low-poly / stylized sci-fi direction. Download only the named packs and individual files needed; do not import an entire mirror or catalog.

## Project contracts to preserve

- Runtime creates most level geometry and gameplay props. Treat downloaded models as visual children or prefab presentation, not replacements for mission logic.
- Keep `LaboratoryLayout` responsible for the six-wing layout, collision, and navigation. Preserve stable objective/door/camera IDs, map positions, interaction anchors, trigger volumes, colliders, carriers, and network ownership.
- Keep `Laboratory.asset` and `Mission.asset` as data sources. Keep current uGUI/TMP controls and text behavior, including accessibility settings, menu ownership, and offline/online pause rules.
- For interactables, keep the current functional collider and scripts on the root. Put art under a child named `Visual`; disable visual prefab colliders or place them on a non-interacting layer to avoid duplicate hits.
- Free download does not guarantee correct scale, topology, rig, fit, or game performance. Inspect every download before use. Record source, pack name, asset filename, license, and any modifications in `ASSET_LICENSES.md` when assets are added.

## Recommended source set

All prices checked for this plan: **free download; no paid pack required**. The recommended base direction is industrial sci-fi with restrained blue/teal indicators and red emergency states. Use a single environment kit as the dominant style; use the other packs only for small fill props.

| Source | Download/use | License and format | Replaces |
|---|---|---|---|
| [Quaternius Modular Sci-Fi Megakit](https://quaternius.com/packs/modularscifimegakit.html) | Main source for modular corridor, room, wall, floor, ceiling, door, column, and sci-fi prop meshes. Start with the free download on the pack page. Its grid-based pieces best fit reusable room assembly. | Pack page states CC0; FBX, OBJ, Blend, glTF. Prefer FBX. Free download covers roughly 60–70% of the pack; some extra content is paid. Do not buy or use paid extras unless separately approved. | Runtime-created room/corridor cubes, door visuals, consoles, camera housings, lab shells, and some repeated props. |
| [Kenney Factory Kit](https://kenney.nl/assets/factory-kit) | Add only conveyor, industrial machine, crate, and machinery props that match the chosen sci-fi kit. | CC0; download includes multiple 3D assets. | Chemical station dressing, storage, machinery, extraction-room clutter. |
| [Kenney City Kit (Industrial)](https://kenney.nl/assets/city-kit-industrial) | Optional industrial signs, utility details, and structural props. Avoid mixing its exterior pieces into the lab unless they fit the visual style. | CC0. | Wayfinding/industrial dressing where the sci-fi kit lacks a suitable piece. |
| [Quaternius Universal Base Characters](https://quaternius.com/packs/universalbasecharacters) | Use a rigged human for Field Agent and guards. Choose a base model, then use team-color clothing/material variants to distinguish roles. | CC0; Humanoid-rigged FBX/glTF models. Free pack page lists six base models; verify included animation files before relying on them. | Agent and guard capsules. |
| [Quaternius Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary) | Optional retargetable locomotion/idle clips for the chosen Quaternius humanoid. Download only the free portion unless paid content is approved. | Pack page states CC0 and FBX/GLB/Blend; only a portion of its 120+ clips is free. Confirm the chosen clip is in that download. | Placeholder stand/walk/turn presentation. Does not change AI or movement code. |
| [Kenney UI Pack — Sci-Fi](https://kenney.nl/assets/ui-pack-sci-fi) | Use selected panels, frames, buttons, and meters as sprites. Retain live TMP labels, selectable controls, navigation, and accessibility behavior. | CC0; 2D PNG sprites. | Greybox Hacker panels and visual style for menu/settings panels. |
| [Kenney Input Prompts](https://kenney.nl/assets/input-prompts) | Optional keyboard/controller glyphs for the tutorial and interaction prompts. | Kenney assets are CC0; use the current download and preserve prompt state logic. | Text-only keycap artwork in prompts/tutorial. |
| [Kenney Crosshair Pack](https://kenney.nl/assets/crosshair-pack) | Choose a simple, high-contrast crosshair sprite only if it remains readable at current HUD scale. | CC0; 2D sprites. | Greybox crosshair artwork. Keep dynamic interaction feedback in the existing HUD. |
| [ambientCG](https://ambientcg.com/) | Download a small selection of seamless metal, painted metal, concrete, tile, and glass-related surface materials; begin at 1K or 2K. Pick individual material pages and retain their names. | ambientCG states all downloadable assets are CC0 1.0. Usually texture-map sets, not finished Unity materials. | Flat greybox material and selected large surface treatments. |
| [Poly Haven](https://polyhaven.com/textures) | Alternative source for a few hero surfaces and one restrained lighting environment if needed. Prefer 1K/2K maps for runtime. | Poly Haven states models, textures, and HDRIs are CC0. | Greybox material, selected surface maps, optional lighting reference. |
| [Kenney Sci-fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Select small UI/electronic confirmation and warning sounds. Avoid using the most overtly space/arcade effects. | CC0; separate OGG clips. | Generated confirmation/warning tones and selected computer beeps. |
| [OpenGameArt — Alarm (CC0)](https://opengameart.org/content/alarm-1) | Optional alarm clip; audition it before use. Keep the existing Red Alert timing and trigger. | The specific page marks its OGG alarm CC0. | Procedural alarm tone. |
| [OpenGameArt — Platformer Sounds](https://opengameart.org/content/platformer-sounds-terminal-interaction-door-shots-bang-and-footsteps) | Optional individual files: terminal beep, sliding door, and footsteps. Select only clips that sound appropriate after auditioning. | The specific page marks the set CC0. | Selected interaction, door, and movement placeholder sounds. |
| [GitHub — mintdotgg/free-3d-models](https://github.com/mintdotgg/free-3d-models) | Optional one-off filler props from **Medical and science lab**, **Electronics and gadgets**, **Construction and industrial**, or **Sci-fi props** categories. Download only clearly useful individual GLBs. | Repo states its model files are CC0 1.0; GLB. Unity project currently has no glTF importer in its package manifest. Convert chosen GLBs to FBX with Blender, or request approval before adding a compatible importer package. | Lab equipment, computer accessories, utility props, and extraction-container details where the main modular kit has no match. |

License evidence: [Quaternius pack and license FAQ](https://quaternius.com/faq.html), [Kenney license terms](https://kenney.nl/support), [ambientCG license](https://docs.ambientcg.com/license/), [Poly Haven license](https://polyhaven.com/license), and each linked asset's individual page. Keep the license file shipped inside every downloaded archive; that file is the final check for the exact asset version.

### Import compatibility checked

Project uses Unity 6 with URP. `Packages/manifest.json` does not currently declare a glTF importer. Unity's [Unity 6 model format reference](https://docs.unity3d.com/6000.0/Documentation/Manual/3D-formats.html) lists FBX, DAE, DXF, and OBJ as standard model formats, so FBX is the safest download choice here. GLB-only props from the optional GitHub index should be converted with Blender before import; do not add a package just for optional props without approval.

## Asset-by-asset replacement checklist

### Environment and navigation

- [ ] Modular straight corridor, T-junction, cross-junction, corner, end cap, wall, floor, ceiling, door frame, and window/glass modules. Prefer the Quaternius modular kit. Match the current grid before replacing any visible shells.
- [ ] Room-specific visual sets: entry/security checkpoint; research lab; chemical synthesis room; server/PC room; storage/utility room; control room; extraction room. Build variation by assembling kit modules and dressing with props, not by downloading unrelated room packs.
- [ ] Observation deck, stairs/ramp, railings, bridges, and upper-level trims. Reuse kit modules if possible. Do not alter the authored gameplay routes or NavMesh dimensions to fit a decorative mesh.
- [ ] Cover islands, consoles, benches, cabinets, pipes, vents, ceiling fixtures, cable trays, and crates. Use Quaternius/Kenney factory pieces and a few selected CC0 props.
- [ ] Wayfinding: generate project-specific labels in Unity using TMP text over simple sign plates. Do not ask image generation to render words; it often produces incorrect lettering. Use consistent wing color, icon, and readable text.
- [ ] Surface maps: painted metal, brushed metal, clean/worn concrete, floor tile, hazard stripe, and glass. Download only needed 1K/2K PBR sets. For each set, retain albedo/base color, normal, roughness, and ambient occlusion when available. Do not use displacement maps on ordinary lab surfaces.

### Gameplay props and characters

- [ ] Security doors and sliding door panels. Decorative model only: keep existing movement, blocker/collider, open/closed state, and Hacker controls.
- [ ] PCs/terminals and Hacker camera housings. Make one visual prefab per type, with screen emissive material and a separate stable interaction root.
- [ ] Chemical workbench, vessels, storage racks, containers, and carried ingredient visuals. Chemical objectives remain attached to existing IDs/state scripts.
- [ ] Biometric/two-agent consoles and extraction container. Preserve separate gameplay targets/colliders, distinct-agent validation, extraction trigger, and status lights.
- [ ] Security camera model. Keep its current view transform, capture target, feed resolution, and camera ID. Replace only mesh/material presentation.
- [ ] Field Agent and guards. Use rigged humanoid FBX; choose clear silhouettes and color-coded uniforms. Keep one Agent visual suitable for first-person arms only if the existing camera supports that; otherwise use the body model for other players and retain first-person camera behavior.
- [ ] Animation clips: idle, walk, run, turn, interact, carry, captured/downed, if required by the currently implemented behavior. Retarget to the Humanoid rig and verify clip license. Animations are visual; AI state remains authoritative.
- [ ] Flashlight: use a simple prop mesh only if visible in first-person/third-person. Do not replace the actual Light component, toggle, range, or battery/feedback logic with a static model.

### UI, lighting, and audio

- [ ] Hacker UI panel backgrounds, card frames, buttons, tabs, indicators, and map markers. Use Kenney Sci-Fi sprites selectively; preserve text, state colors, map topology, screen-reader/readability size, key rebinding, contrast option, and selection logic.
- [ ] Field Agent crosshair, interaction marker, item/alert status icons, and settings icons. Keep live state labels and event captions in TMP. Import sprite art as sprites with transparency; do not bake gameplay text into an image.
- [ ] Menu/settings panels and controls. Skin existing control hierarchy. Preserve keyboard/gamepad focus, input-block ownership, offline pause and online no-pause rules.
- [ ] Emergency fixtures: ceiling/wall red beacon mesh and emissive material, optional emissive strips. Keep Red Alert's existing light trigger/state. Avoid adding many real-time point lights.
- [ ] Audio set: alarm loop, alert transition, objective confirmation, objective failure/warning, door open/close, terminal key/beep, chemical interaction, pickup/drop/break, footsteps on metal/concrete, and subdued lab ambience. Use mono WAV for spatial one-shots and compressed OGG for long loops; audition and normalize before import.

## Download and placement steps

1. In Unity, save the project and close the Editor before copying large packs. Work on a branch or make a backup first.
2. Download only these starter packs first: Quaternius Modular Sci-Fi Megakit, Quaternius Universal Base Characters, Kenney UI Pack — Sci-Fi, Kenney Sci-fi Sounds, and one small ambientCG metal/concrete set. Add Kenney Factory Kit only if the main environment pack lacks needed machinery.
3. Unzip outside `Assets` first. Read the included license. Keep a copy of the original zip and license outside the Unity `Assets` folder, such as `AssetSources/OriginalDownloads/`; do not commit huge duplicate archives unless desired.
4. Copy selected runtime files into these folders. Keep texture sets alongside or in a named subfolder under `Textures`; never separate model texture dependencies during the first import.

```text
Assets/_Project/Art/Models/Environment/Quaternius_ModularSciFi/
Assets/_Project/Art/Models/Props/Industrial/
Assets/_Project/Art/Models/Characters/Quaternius/
Assets/_Project/Art/Animations/Characters/
Assets/_Project/Art/Textures/Materials/<MaterialName>/
Assets/_Project/Art/UI/Sprites/Kenney_SciFi/
Assets/_Project/Art/Audio/UI/
Assets/_Project/Art/Audio/World/
Assets/_Project/Art/Prefabs/Environment/
Assets/_Project/Art/Prefabs/Interactables/
Assets/_Project/Art/Prefabs/Characters/
Assets/_Project/Art/Prefabs/UI/
```

5. Prefer **FBX** for models. Unity 6.0 documents standard FBX, DAE, DXF, and OBJ support; it does not list GLB as a built-in model format. If a source only offers GLB, open it in Blender and export FBX, including embedded/copied textures. Keep 1 Unity unit equal to 1 meter, use the existing lab scale as reference, and apply transforms before export. Alternatively, ask before installing a GLB importer; no importer is currently declared in `Packages/manifest.json`.
6. Let Unity import. For static meshes, disable unnecessary Read/Write, create/use appropriate mesh colliders only for simple static architecture, and prefer the existing gameplay colliders for all interactive objects. Use atlas textures where supplied. Set imported albedo maps as sRGB; normal maps as Normal Map; roughness may need conversion/inversion into URP smoothness. Do not assign maps blindly.
7. For character FBX files, select Humanoid only when the skeleton is actually compatible. Check avatar validity and animation clips. Import one animation set and test retargeting before copying many clips. Keep mesh renderers beneath the existing networked character root.
8. For UI files, import PNG with alpha as **Sprite (2D and UI)**. Keep all strings as TMP text, not baked pixels. Use nine-slicing only for panels/buttons whose borders need to scale.
9. For sound, put WAV/OGG under `Art/Audio`, keep source files, and use Unity's Audio Import settings. Use short clips for one-shots, mono for spatial sound, and compressed/streaming settings for long loops as appropriate. Never replace event/state hooks by adding sounds directly to random scene objects.
10. Reopen Unity and inspect a sample model, material, character, sprite, and audio clip before sending assets. If there are import errors, stop and report them rather than installing packages or mass-converting blindly.
11. Tell Codex which asset set you added and the folders. Codex can then create presentation prefabs and connect them to current runtime roots while preserving scripts, colliders, IDs, map geometry, and network behavior.

## Naming and handoff

- Keep source pack names in folders and prefab names descriptive: `PF_LabWall_Straight`, `PF_Door_SlidingVisual`, `PF_PC_TerminalVisual`, `PF_ChemStation_Visual`, `PF_Camera_Visual`, `PF_Guard_Visual`, `PF_FieldAgent_Visual`.
- Do not rename gameplay objects or IDs to match art filenames.
- Add `ASSET_LICENSES.md` with: source URL, pack/item name, filename, license, download date, attribution text if requested, and any conversion/editing performed.
- Start with one corridor section, one door, one PC, one chemical station, one guard, and one UI panel. Replace remaining instances only after scale, orientation, materials, colliders, and visual readability are approved.
- Audio and final character animation are optional until gameplay behavior is accepted; generated-looking content does not replace missing mechanics.

## Not included / caveats

- No paid assets, paid tiers, or subscription-only downloads are required by this plan.
- Sketchfab, CGTrader, Fab, and generic GitHub search results are not blanket-safe sources. Use an individual asset only after checking its exact license and redistribution terms. Avoid “free download” listings with missing licenses.
- The Quaternius packs use stylized assets. Do not mix in photoreal scanned props unless the whole project adopts that style. Poly Haven/ambientCG should primarily supply surface maps, not introduce mismatched realistic hero models.
- Import status (2026-12-08): selected CC0 archives are in `AssetSources/OriginalDownloads/`; extracted runtime candidates are in `Assets/_Project/Art/Resources/BlindProtocol/`. Code attempts the computer/console, chemical station, extraction, camera-fixture, sliding-door frame/panel, crosshair, multiplayer-menu button, and door audio assets, retaining fallback visuals when models/textures are absent. A source-to-file audit found all referenced model, UI, audio, mission, and material resource paths. The successful 2026-12-04 Unity Windows build confirms import/build viability; neither check confirms which runtime visuals load or how they look in-game. Remaining environment, character/guard, full UI, material, and audio-hook work is listed in `ASSET_LICENSES.md`; visual/runtime review remains pending.

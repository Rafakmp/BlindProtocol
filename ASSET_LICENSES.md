# Imported asset register

Download date: 2026-12-03. All imported assets below are CC0 1.0. Original archives and extracted license texts are preserved under `AssetSources/OriginalDownloads/` and `AssetSources/LicenseCopies/`.

| Source / pack | Imported files | Use | Changes |
|---|---|---|---|
| [Quaternius Modular SciFi MegaKit](https://quaternius.com/packs/modularscifimegakit.html) | `Prop_Computer.fbx`, `Prop_Barrel_Large.fbx`, `Prop_Crate3.fbx`, `Prop_Light_Floor.fbx`, `Door_Frame_Square.fbx`, `Door_Simple.fbx` | Computer/biometric consoles, extraction prop, door frame/panel, camera fixture candidate | Extracted from free Standard pack; original model/texture folder relationships preserved; no mesh edits |
| [Kenney Factory Kit](https://kenney.nl/assets/factory-kit) | `machine.fbx`, `conveyor-long.fbx`, `box-large.fbx`, `colormap.png` | Chemical station and future industrial dressing | Extracted; source folder structure preserved; no mesh edits |
| [Kenney UI Pack Sci-Fi](https://kenney.nl/assets/ui-pack-sci-fi) | 56 blue/default PNG UI images; `button_square_header_small_rectangle.png` selected | Nine-sliced button skin on the multiplayer mode/session menu; other images remain candidates | Texture is loaded as `Texture2D` and made into a sliced runtime Sprite; live text/button behavior is retained |
| [Kenney Crosshair Pack](https://kenney.nl/assets/crosshair-pack) | `crosshair-001.png` (Light) | Field Agent HUD crosshair | Loaded as raw texture |
| [Kenney Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | 73 OGG clips; `doorOpen_000.ogg`, `doorClose_000.ogg` selected | Door open/close feedback; other clips available for reviewed future hooks | Clips wired through the existing door toggle; subjective audio balance still needs manual listening |

Added 2026-12-10, CC0 1.0, from [ambientCG](https://ambientcg.com) (license: https://docs.ambientcg.com/license/). Only the 1K colour and OpenGL normal maps are in `Assets/_Project/Art/Textures/ambientCG/`; the original archives are not stored in the repository.

| Texture | Source | Use |
|---|---|---|
| Tiles107 | https://ambientcg.com/a/Tiles107 | Room floors |
| MetalPlates006 | https://ambientcg.com/a/MetalPlates006 | Concourse floor |
| Concrete034 | https://ambientcg.com/a/Concrete034 | Walls and ceiling |
| Metal032 | https://ambientcg.com/a/Metal032 | Cover islands and metal props |

Runtime assets live in `Assets/_Project/Art/Resources/BlindProtocol/` and load only when requested by resource path. The resource loader resolves model paths relative to `BlindProtocol/SourcePacks/...`; this was corrected during final integration. Door and interactable art stays under the existing gameplay roots; IDs, colliders, door logic, map data and network ownership remain the existing systems. No UPM dependencies were added.

## Deliberately not used

The Quaternius RPG Characters pack was downloaded and its CC0 license retained, but its fantasy character styling does not fit the industrial sci-fi lab. It is not imported into Unity runtime assets and no humanoid replacement was made. Full modular environment replacement, player/guard characters, panel skinning, and sound-event integration remain outstanding; they need visual/scale review and focused follow-up passes. Do not treat the presence of unused assets in the Resources folder as implemented behavior.

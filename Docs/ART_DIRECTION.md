# Art direction

The visual rules for Pawns of Divinity. Part 1 is the lasting direction for any map or asset. Part 2 is the current, shipping look: the **Hollow Court** pass on `Scenes/CliffsideArenaHollowCourt.tscn`. The original Art Bible v0.1, the environment style guide and the AI production workflow are in `Docs/archive/` for detail.

# Part 1 — Direction

## Vision

Stylized dark fantasy: a world shaped by the rise and collapse of divine civilizations. Weathered fortresses, sacred ruins, dense forests and scars of supernatural impact. Strong silhouettes, cohesive hand-painted-looking surfaces, muted natural colour and selective magical light — always subordinate to tactical readability.

**Avoid:** photorealistic asset packs mixed with cartoon models, glossy masonry, bright saturated terrain, darkness that hides units, overwhelming particles, clutter that hides characters, and geometry that adds nothing at the gameplay camera.

## Five pillars

1. **Stylized realism.** Recognizable, believable objects with exaggerated, deliberate shapes. Fine detail supports large forms.
2. **Ancient and weathered.** Chipped stone, moss in joints, worn timber, ruins that collapsed naturally.
3. **Sacred versus corrupted.** Sacred: order, symmetry, circles, restrained gold light. Corrupted: fractured forms, irregular growth, controlled violet light.
4. **Tactical readability.** From the default camera a player must identify units, teams, routes, blockers, objectives and effects. Gameplay information beats decoration every time.
5. **Cohesive craftsmanship.** Shared shape language, texture density, roughness, scale and saturation. A beautiful asset that doesn't belong is rejected or reworked.

## Readability rules

- Judge everything at the **default tactical view** first, then rotated and zoomed.
- Ground is quieter than characters. Strong saturation is reserved for team identity, objectives, selection/targeting and magic.
- Blue and Red must stay distinct on grass, stone and forest. Always pair team colour with shape or text for colour-blind players.
- Selected and targeted units get deliberate emphasis; effects never hide units, HP bars or the grid.
- A block of trees on a tile must still read as cover; large trees stay off the grid.
- Character materials must separate from similarly coloured terrain; dark designs get rim light.
- Portraits, stat panels, journal and command UI stay outside the world lighting pass.

## Factions

| Faction | Side | Architecture | Accent |
|---|---|---|---|
| Aether Spire | Blue | Tall, vertical, ceremonial; pale slate, narrow towers, elegant arches, gold sacred detail | Muted blue / arcane |
| Forgebound Ridge | Red | Broad, heavy, fortified; darker masonry, iron and timber, warm forge light | Muted red / crimson |

Both share an older divine civilization: heavy foundations, monumental arches, circular sacred symbols, weathered carvings, broken pillars, substantial stairs. Faction differences never change gate widths, sight blockers, capture floors or other gameplay geometry. The red side may mirror blue assets with red accents, as it does today.

## Asset standards

Every new asset passes these stages: **concept** (gameplay function, silhouette, scale, material family, references) → **model or generate** (Blender, Meshy) → **art review** against this page → **materials** (consistent UV scale and weathering) → **integration** (scale, lighting, camera-distance readability, performance) → **approval**.

- Consistent world scale and origins; feet and bases on the origin.
- Prefer modular, reusable pieces; instance repeated objects (MultiMesh for scatter).
- Collision only where gameplay needs it. Decoration has no collision or navigation.
- Budgets come from profiling on target hardware, not fixed numbers. Current reference: about 5 ms/frame on High at 1080p on a GTX 1660 Ti.
- Keep editable sources and licences in `SourceAssets/`.

**AI-assisted assets.** AI speeds up execution; it does not set the visual identity. Every generation request states the art direction, gameplay purpose, silhouette, materials and colours, wear, camera distance and Blender/Godot requirements. Paid generation needs approval. Review every output before it enters the library. A coherent set of moderately detailed assets beats a set of impressive but mismatched ones.

# Part 2 — Current look: Hollow Court

## The last light on the pass

An old observatory still measures the sun long after its roof fell. A warm break in the clouds catches the crowns of the pines and the gilt edges of the stone. The sky goes from apricot at the ridge to ink blue overhead. The opposing armies are the brightest moving silhouettes. Look at the default tactical view first. At a glance the eye should find the ten figures, the four courts and the split violet crystal. The outer world should read as a single valley.

Keep the existing low-poly silhouettes. Use broad value changes for depth, a few deliberate fine marks near focal points, and cool shadows with visible structure. Keep character silhouettes clean with restrained faction rim light. Stay with the existing GL Compatibility renderer, existing terrain paint and the single playable scene `Scenes/CliffsideArenaHollowCourt.tscn`.

## Palette

| Anchor | Hex | Use |
| --- | --- | --- |
| Midnight | #18212E | Ink, seams, deepest recesses |
| Slate | #3C4A59 | Masonry and broken walls |
| Field | #526546 | Grass before direct light |
| Fir | #294A40 | Canopy, woodland shadow |
| Antique gold | #BFA06A | Engraved stone, trim, sunlit edges |
| Crimson | #843940 | Red fabric and heraldry |
| Arcane | #537CD2 | Blue heraldry |
| Amethyst | #A38AF1 | Neutral impact crystal |
| Amber | #FFC367 | Contested control, with a faster pulse |

Treat these as anchors. Make faction rims lighter than fabric. Keep cyan, red, orange and mint tactical marks on their original materials. Preserve text labels and shape differences for players who cannot distinguish team hues. Keep portraits, statistics, the journal and command panels outside the world pass.

## Material recipes

| Asset | Authoring surface | Direction |
| --- | --- | --- |
| Units | `Assets/Shaders/Court/CourtStyle.tres` | Use three bands with thresholds 0.13 and 0.67 and transition half-width 0.135. Start with fill 0.60, faction rim 0.035 and unit glint 0.105. |
| Plate and fabric | `Assets/Shaders/Retro/ModelSurface.gdshaderinc` | Use region weights for diffuse lift and roughness. Treat unknown atlases as fabric. Preserve painted detail through a smooth highlight roll-off. |
| Silhouette | `Assets/Shaders/Court/Ink.tres` | Leave this legacy pass disconnected. Expanded backfaces cover interior pixels on the two-sided animated meshes. Check any future silhouette effect in motion and at tactical scale. |
| Stone | `Assets/Levels/CliffsideArenaHollowCourt/Court/Masonry.gdshader` and `WeatheredSurface.gdshader` | Broad slate blocks, brighter upward edges, restrained granular relief and warm gilding. |
| Center | `Assets/Levels/CliffsideArenaHollowCourt/Court/SunkenGround.tres` | Damp slate with a worn double ring, four points and fractures under the crystal. The ring is decorative. Keep the grid authoritative. |
| Trees and rocks | `Assets/Levels/CliffsideArenaHollowCourt/Zones/UpperForestLane/WoodlandFoliage.gdshader` | Group cutout values, correct back faces, retain wind. Use zero wind on stone. |
| Surroundings | `Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/KingdomSurface.tres` | Use the baked woodland, rock, road and verge masks. Reduce detail on distant rock and cool the ridges before distance fog. |
| Playable lanes | `Assets/Levels/CliffsideArenaHollowCourt/Zones/RetroTerrain/HollowCourtTerrainAssets.tres` | Keep the painted grass, trail and moss indices. Control normal depth, albedo modulation and macro variation. Keep terrain elevation and collision unchanged. |
| Magic | `WorldEffects` in the main scene | Tune neutral, blue, red, disputed, emission, pulse, float height, wind and particle density. Use the existing small lights and CPU motes. |

Scenery uses `Assets/Shaders/Court/Bands.gdshaderinc`. Characters use `CharacterLight.gdshaderinc` with the same warm directional key and continuous shadow attenuation. A cool, albedo-weighted fill replaces environment reflections and ambient light on units. Apply fill once per fragment so occlusion and light count cannot remove or multiply it. Keep local lights smooth. Leave WorldLighting and global exposure unchanged.

Edit **Characters** in CourtStyle.tres and reopen the scene to regenerate cached materials. Each profile vector sets exposure, skin fill, plate glint strength and magical emission in that order. The Colossus uses a restrained mineral finish with separate gilding and a recessed luminous core. Protect markings on the Spirit Guardian, keep the Gentle Guardian's hair distinct from her skin, retain the Assassin's red cloth and separate Nigel's beard and pelt. Validate front, back, three-quarter, face and tactical views against the imported material under identical lighting.

The existing RetroWorld autoload and editor preview still supply the material adapter. The full-screen dither pass is disconnected. Models keep albedo, UV transforms, alpha cutouts, normal, roughness, metal, AO and emission maps where supported. Generated materials share a shader per variant and are cached by source and team. Keep imported unit meshes beneath the fixture's Facing node and supply TeamId. Unshaded indicators, alpha overlays and custom effects bypass conversion. Keep vertex snap and affine mapping off. No active water surface was found in the main level. The unused creek and mine shaders are unchanged.

The center reads the same ownership state as the HUD. A disputed center flashes amber. An occupied crystal retracts visually to keep torsos legible. The existing four-crown sets retain faction ownership, with amber contention pulses. Check dynamic ownership in Play mode. Editor preview does not simulate a match.

## Landscape and lighting

Use the existing ProceduralWorld inspector. Seed 18475, cluster strength 0.78, forest density 0.69, rock density 0.39 and mountain amplitude 20.5 define this release. Keep the protected rectangle and bridge exclusions. Large trees stay away from the grid. Put saplings close to larger trees, half bury stones in groups and leave negative space along the approach. A block of trees on a tactical tile must still mean cover.

The included `Assets/Levels/CliffsideArenaHollowCourt/Landscape/HollowCourtLandscape.scn` is already baked. Change decorations with Rebuild Decorative Instances. Changing landforms requires Generate Surrounding World. Save work and back up the bake before regeneration. Reload the scene afterward. Never rebuild tactical data for an art pass.

Use WorldLighting for the warm directional key, cool fill and depth fog. High uses 2× MSAA, four shadow splits, 69 units of shadow distance and restrained glow. Medium uses two splits and no MSAA. Low drops directional shadows and MSAA. Keep exposure fixed. Compatibility uses depth fog and existing surface AO maps. Avoid extra full-screen effects, camera blur and volumetric fog on this backend.

## Reproduce the checks

Use the Godot 4.7.2 .NET console executable as `$godot` in PowerShell from the project root. Use a real rendering driver for captures and baking.

```powershell
$env:GODOT_BIN = $godot
dotnet build PawnsOfDivinity.csproj
dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj -m:1
& $godot --path . -- --beta-smoke-test
& $godot --path . -- --verify-tactical-grid
& $godot --path . res://Scenes/Tests/CharacterAnimationVerification.tscn
& $godot --path . --disable-vsync --script res://Scripts/World/ReviewBattlefield.gd -- --review-output=res://artifacts/review --review-native --review-terrain --review-valley --review-states --audit-materials
```

Use `--capture-attack`, `--capture-movement` and `--capture-objectives` as separate play runs for actual HUD feedback. The optional review states exercise the shader in isolation. Their neutral gameplay label stays unchanged by design. Keep them distinct from match captures.

## Southern bank and old road

Keep the grid and Terrain3D authoritative. SouthBank is a visual overlap in field coordinates. Its inner edge dips under the shelf and its outer edge sinks into the valley. Reuse KingdomSurface on both sides. The bake interpolates woodland, exposed stone, trail and verge weights from each landscape triangle into vertex RGBA. Ease normals near the join and inspect the slopes under both bridges at grazing angles. Group stones and briars outside the playable area.

Frame the pass with a broken beacon line, a roadside shrine and an aqueduct. Let the worn path link the southern structures. Leave openings and sightlines clear. Bury foundations in the slope and check parapets against the nearest tile during camera rotation. OuterKingdom sites use field X, Z and yaw in radians. MarchStone reads block tone from U and height from 1 - V. Reserve U above 0.89 for muted gilt. Use world-space slate, cool distance wash, low moss and shared Court light bands. Keep the bake free of collision and navigation data.

## Painted masks

Each playable model has two 1024 × 1024 UV0 masks in `Assets/Characters/<Character>/Textures/`. Use lossless RGBA, mipmaps, linear filtering, no sRGB conversion, no normal conversion and no alpha-border repair. Alpha carries independent data. Keep the albedo sampler in colour space.

| Atlas suffix | Red | Green | Blue | Alpha |
| --- | --- | --- | --- | --- |
| Body | Skin | Hair | Fabric | Leather |
| Detail | Steel or weathered stone | Gold | Fur | Magic |

Run the following from the project root after changing a character atlas or geometry. Blender rasterizes rest positions. Python uses NumPy, SciPy and Pillow to classify anatomical regions and painted colours, pad UV islands and soften edges. Inspect the results after each rebake, especially thin trim, braids and markings. The older Pigments masks are unused for characters.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/CharacterUV.py
python Tools/CharacterMasks.py
& $godot --headless --editor --path . --import
```

Runtime poses come from a skeleton-rooted AnimationPlayer and the matching Mixamo library. The editor can show the bind pose. Check Idle, Walk, Attack, HitReaction and Death in the verification scene and inspect both teams during play.

Gatehouse projects 2048 by 1024 texels across the drawbridge local XZ plane. Red carries grain, knots, plank gaps and wear. Green selects straps and side rails. Blue carries edge light and patina. Height isolates raised chains and winding gear. Preserve UV0 for underlying wear and fasteners. Keep abutments cooler and lighter than timber.

## Rebuilding the art

Run the review above first. The valley option records 24 headings, both bridges, distant sites and ten portraits at one lighting position. It also writes bank.csv with surface samples. Run from the project root with Blender and Godot paths in PowerShell variables.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/BakeCourtPigments.py
& $blender -b --factory-startup --python-exit-code 1 -P Tools/BuildCourtMarches.py -- artifacts/review/bank.csv
& $godot --headless --editor --path . --import
& $godot --path . --script res://Scripts/World/BakeLandscape.gd
```

Retain the GLBs, PNGs, import settings, shader includes and build tools with the local asset library. Git excludes many of these files. Review legacy texture path casing before a case-sensitive export.

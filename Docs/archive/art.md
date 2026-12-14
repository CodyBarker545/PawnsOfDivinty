
# PAWNS OF DIVINITY

## Art Bible — Version 0.1

**Visual Identity:** Stylized Dark Fantasy
**Project:** Pawns of Divinity
**Engine:** Godot 4.7 .NET
**Production:** Godot Terrain3D, Blender, Meshy, AI-assisted concept development
**Status:** Initial art direction — subject to in-engine validation

---

# 1. Creative Vision

### Art Direction Statement

*Pawns of Divinity* takes place in a dark-fantasy world shaped by the rise and collapse of divine civilizations.

Ancient fortresses, sacred ruins, dense forests, and abandoned mines occupy landscapes scarred by conflict and supernatural corruption.

The visual identity combines:

- Stylized, intentionally exaggerated environmental shapes.
- Handcrafted-looking surfaces supported by physically based rendering.
- Weathered medieval architecture.
- Muted natural colors and selective supernatural illumination.
- Clear battlefield geometry designed for competitive tactical play.

**Core principle:** Every environment should feel atmospheric and visually distinctive without sacrificing tactical readability.

### What the game should look like

A modern 3D tactical fantasy game with strong silhouettes, cohesive terrain materials, restrained painterly detail, and carefully controlled lighting.

**What the game should avoid**

Photorealistic asset packs mixed with cartoon-like models, randomly generated fantasy architecture, excessively bright terrain, overwhelming particle effects, and environmental clutter that obscures characters.

---

# 2. The Five Visual Pillars

### Pillar I — Stylized Realism

Objects should be recognizable and physically believable, but their shapes can be exaggerated.

Rocks have broad, deliberate faces. Trees have readable canopies. Castles use simplified but substantial masonry. Fine details support the larger forms instead of competing with them.

### Pillar II — Ancient and Weathered

Nearly every constructed surface has a visible history.

Stone blocks are chipped, cracked, and uneven. Vegetation grows along joints. Wooden structures show wear. Ruins appear to have collapsed naturally rather than being randomly scattered.

### Pillar III — Sacred Versus Corrupted

Divine architecture uses geometric order, symmetry, circular motifs, and restrained gold illumination.

Corruption uses fractured forms, distorted terrain, irregular growth, and controlled violet illumination.

These identities should remain distinguishable throughout the game.

### Pillar IV — Tactical Readability

A player must be able to identify units, accessible routes, blocking structures, objectives, and important terrain features from the normal gameplay camera.

Gameplay information takes priority over decorative detail.

### Pillar V — Cohesive Craftsmanship

All assets must share consistent conventions for shape language, texture density, roughness, scale, color saturation, and environmental wear.

An individually beautiful asset should be rejected or modified if it does not belong to the visual world.

---

# 3. Color System

These initial colors are targets for the overall look, not strict requirements for individual texture pixels.

| Role                    | Color           | Hex         |
| ----------------------- | --------------- | ----------- |
| Forest shadow           | Deep green-gray | `#313A36` |
| Vegetation              | Muted moss      | `#56624F` |
| Stone                   | Weathered gray  | `#77766F` |
| Earth                   | Dark brown      | `#594737` |
| Aged masonry highlights | Pale bone       | `#A69B84` |
| Corruption              | Muted violet    | `#76528E` |
| Sacred magic            | Antique gold    | `#C2A15D` |
| Cold ambient shadows    | Slate blue      | `#465564` |

### Color rules

- The majority of the environment should use relatively low-saturation natural colors.
- Reserve strong saturation for important gameplay information, magical phenomena, and faction identifiers.
- Ground textures should remain visually quieter than characters.
- Blue and red team identification must remain clearly visible across forest, stone, and mine environments.
- Sacred gold and corruption violet should contrast without overwhelming the scene.

---

# 4. Material Direction

### Stone

Large, readable forms with chipped edges, moderate roughness, subtle color variation, moss accumulation, and selective surface cracking.

Avoid excessive microdetail and photographic noise.

### Grass and Earth

Use broad ground-color variation with grass, soil, roots, moss, and exposed stone.

Terrain materials should blend naturally through Terrain3D without obvious repetition.

### Wood

Aged timber with broad grain definition, irregular edges, weathering, and limited surface highlights.

Mining beams should look structurally substantial.

### Metal

Darkened iron, oxidized hardware, and occasional subdued bronze or gold ornamentation.

Avoid uniformly polished metallic surfaces.

### Water

Readable surfaces with subtle movement, controlled reflections, and a clear visual distinction between shallow crossings and deeper channels.

### PBR Standards

Use base color, normal, roughness, and optional height maps where useful.

Metallic maps are required only when the material actually contains metal.

Texture detail should remain meaningful at the expected tactical camera distance.

---

# 5. Architectural Language

## Common Civilization

Both factions should share evidence of an older divine civilization while having distinct military and cultural identities.

Shared visual motifs:

- Heavy stone foundations.
- Monumental archways.
- Circular sacred symbols.
- Weathered geometric carvings.
- Broken pillars and ruined masonry.
- Substantial stairs and battlements.

## Aether Spire

Proposed identity: elevated, ancient, restrained, and ceremonial.

Architectural characteristics:

- Taller, more vertical silhouettes.
- Narrow stone towers.
- Elegant but simplified arches.
- Aged pale-gray masonry.
- Muted blue identifiers.
- Gold sacred details.

## Forgebound Ridge

Proposed identity: defensive, industrial, substantial, and battle-worn.

Architectural characteristics:

- Broader, heavier silhouettes.
- Thick battlements and reinforced stonework.
- Darker masonry.
- Iron and timber structural elements.
- Muted red identifiers.
- Restrained forge-like warm illumination.

These differences should communicate faction identity without compromising a shared world style.

---

# 6. Battlefield Environment Standards

## Upper Lane — Ancient Forest

**Mood:** Quiet, overgrown, protective, and slightly threatening.

The forest should contain:

- Clusters of evergreen and deciduous trees.
- Distinct canopy silhouettes.
- Exposed roots and broad rock formations.
- Low bushes, ferns, and ground vegetation.
- Natural pathways and small openings.
- Terrain variation extending beyond the playable boundary.

Tree clusters should have deliberate tactical placement.

Units must remain identifiable within vegetation. Traversable forest cover and blocking rocks must communicate different gameplay properties.

## Middle Lane — Ruined Sacred Battlefield

**Mood:** Monumental, ancient, and contested.

The middle battlefield should feature:

- Central sacred objective ruins.
- Broken arches and columns.
- Large open fighting spaces.
- Weathered paving.
- Scattered stone debris.
- Clear connections between elevated routes.
- Distinctive focal architecture.

The objective should remain recognizable from the gameplay camera even when characters occupy the center.

Decorative ruins must not create confusing movement boundaries.

## Lower Lane — Corrupted Gold Mine

**Mood:** Dangerous, unstable, industrial, and supernatural.

Environment features:

- A substantial mine entrance.
- Broken timber supports and scaffolding.
- Mining equipment and ore carts.
- Exposed stone and gold deposits.
- A small river or mine runoff.
- Crumbling ground near the central mine.
- Corruption emerging from fractures in the terrain.
- Stairs and elevated entrances connecting to other routes.

Corruption should be concentrated near the source and diminish as it extends outward.

The mine must remain an identifiable tactical landmark rather than becoming visually dominated by glowing effects.

---

# 7. Character and Combat Readability

Character models may differ significantly in appearance, but should share consistent material rendering and stylization.

### Standards

- Character silhouettes must remain recognizable from the gameplay camera.
- Weapons and prominent accessories should be readable without extreme close-ups.
- Team indicators must remain clear against terrain.
- Selected and targeted units receive deliberate visual emphasis.
- Character materials must be distinguishable from similarly colored terrain.
- Combat effects must not conceal essential battle information.
- Environmental lighting must preserve visibility of darker character designs.

Use attack anticipation, impact effects, hit reactions, and concise visual feedback to communicate combat actions.

Avoid excessive bloom, overlapping particle effects, and unnecessary screen-space effects.

---

# 8. Lighting and Atmosphere

**Target:** Overcast dark-fantasy daylight with restrained cinematic lighting.

Initial lighting guidelines:

- Soft directional illumination.
- Cool ambient shadows.
- Warm highlights from torches and inhabited structures.
- Limited atmospheric haze.
- Subtle environmental occlusion.
- Restrained bloom around supernatural effects.

The playable battlefield should never become so dark that players struggle to read terrain or characters.

Lighting should be assessed using the actual gameplay camera, not only editor close-ups.

---

# 9. Asset Production Standards

All environment assets should follow a consistent production process.

### Stage A — Concept

Define an asset's gameplay function, silhouette, scale, material family, and reference images.

### Stage B — Generation or Modeling

Create the initial mesh through Blender, Meshy, or another suitable asset-generation process.

### Stage C — Art-Direction Review

Check whether the asset matches the approved visual language.

Reject or revise assets with incompatible proportions, colors, surface detail, or silhouette design.

### Stage D — Materials

Use cohesive PBR materials, consistent UV scale, and appropriate weathering.

### Stage E — Integration

Import into Godot and evaluate scale, lighting response, camera-distance readability, and performance.

### Stage F — Approval

Only assets that pass the visual and technical checks become approved members of the reusable environment library.

### Technical Guidelines

- Use consistent world scale and mesh origins.
- Prefer reusable modular assets over unnecessary unique geometry.
- Use instancing for repeated objects.
- Apply LOD and vegetation batching where beneficial.
- Preserve individual editability for objects requiring manual tactical placement.
- Use collision only where gameplay or interactions require it.
- Profile shader and draw-call performance on the intended target hardware.

Texture resolutions, polygon budgets, and LOD distances will be established through performance testing rather than arbitrary universal limits.

---

# 10. AI-Assisted Production Rules

AI should accelerate artistic execution, not independently determine the game's visual identity.

Every generation request should specify:

- Stylized dark-fantasy art direction.
- Intended environment and gameplay purpose.
- Required silhouette and proportions.
- Material families and dominant colors.
- Surface wear and texture treatment.
- Intended camera viewing distance.
- Godot and Blender compatibility requirements.

Generated assets should undergo review before use.

A coherent collection of moderately detailed assets is preferable to a collection of individually impressive but stylistically incompatible ones.

---

# 11. Acceptance Checklist

Before approving a new asset or completed environment area:

- [ ] Matches the established stylized dark-fantasy identity.
- [ ] Uses appropriate shapes and proportions.
- [ ] Shares the environment's color and material conventions.
- [ ] Looks convincing from the gameplay camera.
- [ ] Preserves character and tactical readability.
- [ ] Does not introduce excessive visual noise.
- [ ] Integrates correctly with neighboring assets.
- [ ] Meets established technical and performance requirements.
- [ ] Supports the battlefield's gameplay purpose.

---

# 12. Immediate Production Priorities

**Priority 1 — Visual Benchmark**

Polish one representative part of the current battlefield in Godot, containing terrain, vegetation, rocks, ruins, and a visible objective or route.

**Priority 2 — Core Material Library**

Establish approved grass, dirt, stone, rock, moss, wood, and water materials.

**Priority 3 — Modular Asset Kits**

Develop consistent rock families, vegetation families, ruined stone components, and mine construction assets.

**Priority 4 — Battlefield-Wide Implementation**

Apply approved materials and modular assets throughout the existing playable scene without rebuilding the level unnecessarily.

**Priority 5 — Final Lighting and Atmosphere**

Unify the battlefield's lighting, environmental effects, and overall presentation.

---

## Art Direction Summary

*Pawns of Divinity* is a modern stylized dark-fantasy tactical game set among the remnants of divine civilizations.

Its world is characterized by monumental ruins, dense ancient forests, weathered stone, abandoned industrial structures, and supernatural corruption.

The presentation favors strong silhouettes, controlled colors, cohesive materials, and clear gameplay information over photorealistic complexity.

**Production rule: Consistency first. Readability always. Detail with purpose.**

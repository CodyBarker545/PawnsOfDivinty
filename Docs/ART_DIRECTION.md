# Pawns of Divinity — Hand-painted Haunted Storybook

**Current visual direction · 17 December 2026**

Aim for the feeling Cody describes as **“the scary part of a kids’ cartoon.”** Give players a moment to enjoy a familiar scene before they spot something unsettling. In the bridge painting, the view from the riverbank frames a patch of stormy sky through the arch. Look again and you can make out a pair of eyes in the clouds.

For new visual work, open the paintings below before sketching, modelling, texturing or writing shaders. Use the island for the world, the spruce trail for tactical readability and the relevant character sheet for identity. Hollow Court describes the running prototype. Its layout, earlier art guides, older concept variants and existing models carry no visual requirements into this direction.

## The island

[![Isle of Mourning painted overview](../SourceAssets/levels/Concept_Art/IsleOfMourning-02/01-Island.png)](../SourceAssets/levels/Concept_Art/IsleOfMourning-02/01-Island.png)

The **Isle of Mourning** is a working setting. Players act as gods. Mortals see a real, windswept island above a dangerous sea. Let a constellation suggest a hand and cloud folds suggest eyes. Keep the gods out of the action space. No giant chess table, figurine bases or hands picking people up.

| Open the reference | What to carry forward |
|---|---|
| [Island overview](../SourceAssets/levels/Concept_Art/IsleOfMourning-02/01-Island.png) | A high stone crossing, an open ford by the red bell tree and a low timber crossing through spruce. Connect the approaches so a player can see alternatives. |
| [Beneath the mourners](../SourceAssets/levels/Concept_Art/IsleOfMourning-02/02-Mourners.png) | Set the black hollow of a hood against the sky. Use the arch to frame the watching eyes. Paint the current in hooked strokes around rocks. |
| [Spruce trail](../SourceAssets/levels/Concept_Art/IsleOfMourning-02/03-SpruceTrail.png) | Keep the middle of the path quiet. Frame it with dark, uneven tree groups. The small bell and ribbon reward a closer look. |
| [Ruined abbey](../SourceAssets/levels/Concept_Art/IsleOfMourning-02/04-Abbey.png) | Wind blows leaves through a roofless nave. The candles stay lit. Let the player discover the hand through the broken window. |

The paintings establish mood and relative landmarks. Distances, routes and scale still need a shared blockout. Gameplay rules and grid data determine movement, cover and objectives. Keep selection and movement overlays distinct from the terrain.

## The five playable champions

Open each full sheet for poses, equipment, expressions and palette. Keep adult proportions and a distinct silhouette from above. Test each identity at play size before adding small details.

| Character sheet | Preserve at a distance | Show up close |
|---|---|---|
| [Hooded Assassin](../SourceAssets/characters/Concept_Art/HauntedStorybook-01/HoodedAssassin.png) | Low stance, bent crimson hood, leaf-torn cape, twin Vesper daggers | His smirk vanishes when he hears the bell. |
| [Gentle Guardian](../SourceAssets/characters/Concept_Art/HauntedStorybook-01/GentleGuardian.png) | Sweeping rose and cream drape, dark waves of hair, raised Sunleaf scroll | A ginger cat shelters at her ankle. Her expression changes before she steps in to protect it. |
| [Nigel](../SourceAssets/characters/Concept_Art/HauntedStorybook-01/Nigel.png) | Broad green orc, black forked beard against a grey pelt, heavy Sunder axe | The same face can roar and go cross-eyed watching a moth. |
| [Gravebound Colossus — doorless v2](../SourceAssets/characters/Concept_Art/HauntedStorybook-01/GraveboundColossus-Doorless-v2.png) | A walking cathedral. The open entrance occupies the entire head space. Keep it doorless in every view. | The candlelit stairway recedes impossibly far inside. Preserve the empty threshold, with no face, helmet or door leaves. Use the Spire lance and Chancel shield studies. |
| [Beothuk Spirit Guardian](../SourceAssets/characters/Concept_Art/HauntedStorybook-01/BeothukSpiritGuardian.png) | Windblown hair, grey mantle, ochre accents and the long curve of the Rime bow | Quiet watchfulness and a restrained smile. The ice magic is fictional. The sheet is fantasy concept art. Never present it as evidence of Beothuk beliefs, dress or practices. |

These sheets guide design. Check anatomy, equipment fit and scale against the rig before production. No new sheet has been chosen for the Time Weaver.

## Character selection — Hall of the Draw

[Open the full Hall of the Draw painting](../SourceAssets/Environment/Concept_Art/Afterlife-01/02-HallOfTheDraw.png)

Cody chose this painting as the visual reference for character selection. The champions are already dead. Two gods draw them from their resting places to fight for their amusement. The player should feel the power of choosing a champion and see what that choice costs the soul.

Frame two opposing ledges above a dark teal whirlpool. Recessed arches hold the waiting dead. Leave the chasm open between the teams. Trace fine threads up to the two high openings so the gods stay unseen. Use amber and blue light as in the painting, with team names and distinct markers for readability. Use the character sheets above for the actual champions.

Suggested interaction for a future prototype

1. **Browse.** A focused soul lifts its head in its niche. A slack thread catches the light. Show the champion’s name, role and abilities in a steady, readable panel. Moving focus away lets the soul settle again.
2. **Confirm.** Once the game accepts the pick, the thread pulls taut and draws the soul to the choosing god’s ledge. The candle in the empty niche keeps burning.
3. **Review.** Keep each visible pick recognizable by silhouette and name. Respect the draft’s visibility rules. Let players move on without waiting for a camera sweep or animation.

The painting shows a full hall. The matching figures on opposing ledges do not establish duplicate-pick rules, selection order or what opponents can see.

## How to paint the world

- Block in moss greens, violet slate shadows and deep teal water. Reserve vermilion for the bell tree and deliberate character accents. Use candlelight sparingly.
- Paint broad strokes that describe the surface. Grass bends with the wind, stone breaks into planes and foam curls around obstacles. Save the heaviest ink edges for silhouettes.
- Keep surfaces matte. Avoid glossy highlights, uniform noise, ornate trim on every object, oversized heads, anime faces and toy proportions.
- Let a single strange detail interrupt an ordinary moment. Try a ribbon stirring beside a silent bell. When the wind stops, the bell rings once.
- Check the tactical camera first. Can players distinguish both teams, a selected champion, a target and the routes behind them? Pair team colour with a shape cue. Check again in motion and at combat distance.

## Planned Godot visual test scene

**Proposed for Cody to compare and choose settings.** Build a separate scene with a short stretch of spruce trail, the ford, the bell tree and a champion from each team. Leave the match scene and gameplay data untouched.

1. Start with painted terrain and a fixed tactical camera. Offer a close combat view. Hold pose, camera and lighting constant for each comparison.
2. Give Cody independent toggles and strength sliders for outlines, stepped shading, rim light, shadows, colour grading, mist, water flow, wind and supernatural cues. Check availability in the current GL Compatibility renderer before choosing implementations.
3. Include a baseline reset, A/B views, saved presets and frame time. Compare one change at a time, then preview the chosen mix with movement and targeting visible.
4. Record Cody’s chosen settings here after review. No rendering preset or renderer change has been approved yet.

### First 20 candidates to compare

This is the suggested review order. The paintings set the artistic target. Cody chooses which techniques achieve it. Keep unused options in the catalogue so later experiments can revisit them.

| # | Candidate | What to look for in the test scene |
|---|---|---|
| 1 | Hand-painted textures | Compare the trail against the spruce painting. Brush direction should describe grass, bark and stone even at tactical zoom. |
| 2 | Ramp shading | Compare smooth shading with two and three shadow bands. Check the folds of the Guardian’s drape. |
| 3 | Selective outlines | Compare silhouette edges alone with internal lines. Keep the Assassin’s daggers visible without tracing every grass blade. |
| 4 | Colour grading | Compare the neutral image with cooler violet shadows. Preserve skin tones and team cues. |
| 5 | Vertex colour painting | Break up repeated turf and darken rock bases without creating false paths. |
| 6 | Flow maps | Steer painted currents around the ford stones. Check that foam travels downstream. |
| 7 | Stylized shoreline foam | Use broken, curling strokes to show the force of the sea below the cliffs. |
| 8 | Wind-driven vegetation | Compare still, light and gusting wind. Keep the trail readable as branches move. |
| 9 | Height fog | Pool haze below the bridge while keeping the deck and units clear. |
| 10 | Cloud shadows | Sweep a broad shadow over both teams. Check selection contrast at the darkest point. |
| 11 | Rim lighting | Separate dark armour from spruce in shadow. Watch for a bright halo in daylight. |
| 12 | Contact shadows | Ground boots and bridge supports. Keep the selected unit’s marker visible. |
| 13 | Animated sky shaders | Let eyes emerge from clouds and a hand resolve from stars. Check whether the shapes reward a second look. |
| 14 | Ground mist | Drift thin patches along the riverbank without hiding feet or cell boundaries. |
| 15 | Secondary motion | Compare the follow-through of a cloak, a braid and a heavy chain after a sudden stop. |
| 16 | Weapon trails | Compare the short sweep of a dagger with the heavier arc of Nigel’s axe. |
| 17 | Impact frames | Test a brief change in pose or contrast on contact. Check which unit took the blow. |
| 18 | Hitstop | Compare short visual pauses on a light and heavy strike. Leave simulation timing alone. |
| 19 | Environmental particles | Try leaves, spirits and embers separately. Keep attention on the active champion. |
| 20 | Dynamic lighting | Compare candlelight and spell light on the same stone. Preserve the painted shadow shapes. |

### Full technique catalogue

These options include alternatives and overlapping techniques. For example, compare painted shadows against dynamic shadows before combining them. Use toggles for effects, sliders for strength, and side-by-side versions for changes to artwork, animation or rendering methods. Review performance options against identical camera paths.

#### Lighting and shadows

- **Light and bounce** — global illumination, baked lighting, lightmaps, bounce lighting, light probes, reflection probes, dynamic lighting and emissive materials.
- **Surface lighting** — ambient occlusion (AO), screen-space ambient occlusion (SSAO), horizon-based ambient occlusion (HBAO), screen-space indirect lighting (SSIL), rim lighting and subsurface scattering.
- **Shaped light** — light cookies, volumetric lighting, god rays and light shafts.
- **Shadow methods** — contact shadows, soft shadows, cascaded shadow maps, percentage-closer filtering (PCF), contact-hardening shadows (PCSS), blob shadows, projected shadows, baked shadows, cloud shadows and animated shadows.

#### Painted surfaces and stylized rendering

- **Light and colour** — cel shading, toon shading, ramp shading, texture-based lighting, stylized specular highlights, MatCap shading, palette mapping and gradient mapping.
- **Edges and marks** — inverted hull outlines, screen-space outlines, depth-based outlines, normal-based outlines, painterly shaders, Kuwahara filtering, cross-hatching, halftone shading and brushstroke shaders.
- **Surface detail** — hand-painted textures, normal mapping, bump mapping, height mapping, parallax mapping, parallax occlusion mapping, displacement mapping and detail textures.
- **Terrain and wear** — vertex colour painting, triplanar mapping, texture blending, terrain splat mapping, procedural noise, roughness variation, edge wear, moss accumulation, wetness shaders and decals.
- **Material effects** — Fresnel effects and dissolve shaders.

#### Water, weather and atmosphere

- **Water motion** — Gerstner waves, vertex displacement, flow maps, water ripples, waterfalls, surface distortion and water trails.
- **Water appearance** — screen-space reflections, planar reflections, refraction, depth-based water colouring, shoreline foam, intersection foam, caustics and underwater fog.
- **Air and sky** — distance fog, height fog, volumetric fog, local fog volumes, ground mist, atmospheric scattering, procedural skies, volumetric clouds, animated skyboxes, animated sky shaders and parallax backgrounds.
- **Living terrain** — weather systems, wind simulation, vertex-animated vegetation, interactive grass, falling leaves, floating dust, fireflies, rain splashes, lightning and environmental particles.

#### Champions and combat

- **Movement** — inverse kinematics, foot placement, look-at tracking, secondary motion, spring bones, cloth simulation, hair physics, breathing animation, procedural leaning, animation blending and additive animation.
- **Acting** — squash and stretch, anticipation, follow-through, facial expressions and eye tracking.
- **Visibility** — silhouette highlighting, occlusion transparency and character selection shaders.
- **Attack motion** — weapon trails, mesh trails, ribbon particles, speed lines, afterimages, ghost trails, smear frames and projectile trails.
- **Hit feedback** — impact frames, hit flashes, hitstop, screen shake, camera impulses, shockwaves, radial blur, distortion fields, particle bursts, ground cracks, directional sparks, impact decals, damage overlays and dynamic impact lighting.
- **Magic** — magic circles, energy shields and disintegration effects.

#### Camera and post-processing

- **Framing** — orthographic projection, perspective projection, camera smoothing, camera damping, dynamic framing, cinematic transitions, camera shake, dolly zoom, tilt-shift, object fading, camera collision avoidance, focus transitions and parallax scrolling.
- **Exposure and colour** — bloom, glow, colour grading, colour lookup tables (LUTs), tone mapping, HDR, auto exposure, dithering and posterization.
- **Lens and finish** — vignette, film grain, chromatic aberration, lens distortion, depth of field, motion blur, lens flare and sharpening.

#### Image quality and performance

- **Sampling and resolution** — MSAA, FXAA, TAA, SMAA, anisotropic filtering, mipmapping, dynamic resolution, spatial upscaling and temporal upscaling.
- **Scene cost** — level of detail (LOD), impostors, occlusion culling, frustum culling, GPU instancing, mesh batching and texture atlases.

### Cody’s review log

Everything starts **unreviewed**. Record a row for each comparison, including options Cody leaves off. Keep tactical and close combat choices separate when they differ. Mark unsupported experiments as blocked and record the dependency. Check [Godot’s renderer comparison](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html) against the installed version before proposing renderer changes.

| Technique | View and preset | Decision (keep, off, revisit, blocked) | Settings and reason | Capture and frame time |
|---|---|---|---|---|
| — | — | — | — | — |

## Reference access

The linked PNGs live in the local, Git-ignored SourceAssets library. If missing on another checkout, restore the named files from Cody’s source library before matching the style. Keep these references outside runtime dependencies. Follow [asset handling](../Pipeline/README.md) for exports.

# Hollow Court world art pass

## Starting point

`Scenes/CliffsideArenaHollowCourt.tscn` is the project entry point. It uses the 30 × 20 authored battlefield at 1.25 world units per cell. The scene controller resolves the board, camera, grid, unit fixtures and zone nodes by path. Its visible height sampler reads `UpperForestLane/ForestTerrain`, `LowerMeadow/MeadowTerrain` and the central ground mesh. The root-level `pawns_battle_field_terrain.tscn` and `pawns_of_divinity_battle_field.tscn` are separate Terrain3D authoring scenes.

The arena already had weathered paving, drawbridges, Terrain3D forest and meadow paint, team court pillars, an imported crystal and five generated character GLBs used by ten unit fixtures. Its original WorldEnvironment used a flat colour and the camera exposed empty space at the approaches. The pre-edit scene, project configuration, changed authored resources and worktree inventory are saved under `artifacts/world-pass/checkpoint`.

## Scene and materials

- The active scene instances `WorldLighting`, `ProceduralWorld`, `WorldEffects` and `ApproachScenery`. The tactical nodes keep their original paths. The bridge abutments and exterior meshes have no collision or navigation.
- `OvercastSky.gdshader` draws a layered blue-grey sky and a clouded moon. `HollowCourtAtmosphere.tres` provides sky radiance, cool ambient fill, filmic exposure, and distance and height haze. A single cool directional key casts shadows. The crystal and ward lights have bounded ranges and no local shadow maps.
- The two existing Terrain3D 1.1.0 lane scenes use native macro variation while retaining their region files and painted surfaces. The exterior blends existing woodland and rock textures by slope, moisture, height and road masks. Its repeated pine, rock and grass meshes come from the project's Quaternius kit. The bridge supports reuse the court's weathering shader and the existing masonry texture.
- The existing Meshy crystal keeps its geometry and albedo at a larger presentation scale. `ImpactCrystal.gdshader` adds emission to blue facets and fractures. The crater material adds radial scorch and cracked-ground emission. A pulsing omni light, sparse motes and dust accompany it. Forward-court sigils and local effects follow the authoritative ward colour. Home ward lights keep the two team colours. Forest and meadow effects share the inspector's wind strength control.
- Each of the five character imports has one textured, nonmetallic material, one skin and five animation clips. Their textures, materials, scale, skeletons and animation integration are preserved. The shared retro material adapter compiles normal-map sampling for materials that use it. The new ambient and local lighting changes how the characters read in the battlefield.

## Editor workflow

Select `ProceduralWorld` in Hollow Court. Configure the seed, protected rectangle, extent, noise, mountain height, biome bias, scenery density, ruin weight, asset scenes, placement exclusions and visibility distance in the inspector. Save the scene when changing these controls. **Generate Surrounding World** writes `Scenes/Battlefields/HollowCourtLandscape.scn`. The bake contains chunked terrain and MultiMesh scenery ready for loading during a match. The generator creates landforms first, writes masks into vertex colours and then places objects on the sampled triangles. Each scenery chunk has its own seed and visibility ranges.

Use **Regenerate Selected Region** with the chunk's coordinates when landform settings are unchanged. **Rebuild Decorative Instances** reuses the baked terrain. **Preview Biome Masks** shows woodland in red, rock in green and roads in blue. **Clear Generated Scenery Only** empties the baked scene and leaves hand-placed children and gameplay scene content intact. Reload Hollow Court after saving a new bake. Keep manual additions as siblings of `BakedLandscape`.

The console baker uses the script defaults and needs a real rendering driver to serialize native MultiMesh buffers. The optional reproducibility check compares the reloaded terrain arrays and instance buffers.

```powershell
& $GodotConsole --path . --script res://Scripts/World/BakeLandscape.gd -- --verify-determinism
```

Select `WorldLighting` to change key light, ambient light, fog and the active profile. Use **Reapply Visual Environment Settings** or **Restore Default Visual Settings** in the inspector. Set crystal emission, pulse, particle density and shared wind strength on `WorldEffects`. The sky shader parameters and fog depth range are on the environment resources.

| Profile | Presentation |
| --- | --- |
| Low | Depth haze, shadows off, reduced crystal particles |
| Medium | Depth and height haze, two directional shadow splits, reduced ambient effects |
| High | Four directional shadow splits, 2× MSAA, subtle glow and full authored effects. Volumetric fog is enabled only with Forward+. |

For a standalone run, pass `-- --world-quality=low`, `-- --world-quality=medium` or `-- --world-quality=high`. High is the scene default. The project still starts in Compatibility, where depth and height fog provide the atmosphere. [Godot renderer feature matrix](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html)

## Verification and remaining work

The native review launched the actual startup scene and captured its gameplay HUD. The review includes the default view, rotated maximum zoom, both lanes, both spawn and forward courts, the crystal, a horizon view and close-ups of all five characters. The low-angle horizon and character close-ups use review-only camera poses. Captures and logs are under `artifacts/world-pass`. `Scripts/World/ReviewBattlefield.gd` recreates the captures and frame timings.

The procedural bake produced 100 terrain chunks and 198 decorative instance batches. Two bakes with the same settings yielded identical reloaded terrain arrays and instance buffers. Gameplay smoke coverage includes match initialization and reset, selection, movement, combat, objective control, castle transfer, timer, observer visibility, model targeting, and 4,800 tile picks across eight camera orientations. The separate animation verifier exercised skeletal motion and all five animation states on each original rig.

The final .NET build and test run passed all 3,329 tests. The active-scene grid verifier passed keyboard and HUD toggles, rebinding, terrain alignment, independent selection and targeting indicators, route highlights and camera input. The final Compatibility and Forward+ render logs showed no shader errors or rendering warnings.

### Desktop measurements

Godot 4.7.2 Mono, NVIDIA GTX 1660 Ti, VSync disabled, 90 warm-up frames and 120 measured frames per row. The baseline window was 1920 × 1062. Final runs were fullscreen at 1920 × 1080. The standard tactical viewport is 1280 × 438 at that output resolution. The native-width check rendered it at 1920 × 746.

| Run | Frame mean | Frame p95 | Viewport CPU | Viewport GPU | Visible draw counter | Visible primitives | Shadow primitives |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Compatibility baseline | 3.96 ms | — | 2.05 ms | 1.29 ms | 1,556 | 554,440 | 528,491 |
| Compatibility Low | 3.68 ms | 4.52 ms | 1.64 ms | 1.18 ms | 589 | 559,536 | 0 |
| Compatibility Medium | 4.10 ms | 5.02 ms | 2.22 ms | 1.52 ms | 1,356 | 559,600 | 416,165 |
| Compatibility High | 5.00 ms | 5.73 ms | 3.14 ms | 2.09 ms | 2,575 | 559,650 | 816,092 |
| Compatibility High, native width | 4.96 ms | 5.98 ms | 3.10 ms | 3.08 ms | 2,468 | 539,008 | 764,415 |
| Forward+ High | 4.07 ms | 4.87 ms | 1.06 ms | 3.41 ms | 122 | 559,650 | 816,092 |

Forward+ also reported 463 shadow draws. Compatibility did not provide a separate shadow draw count in this run. The draw counters differ by renderer, and timings cover the viewport as a whole.

### Remaining art and verification limits

The authored meadow shelf is still discernible from grazing viewpoints. The playable objective keeps its authored ground relief and footprint. The crater's impact treatment is in the material, lights and crystal silhouette. Bespoke wheel ruts, wreckage props and cloth animation remain art follow-up work. Measurements cover a single GPU and a short stationary overview, so sustained performance across other hardware or effects-heavy turns remains unmeasured.

## Terrain texture and ground cover follow-up

Hollow Court overrides both Terrain3D lanes with `HollowCourtTerrainAssets.tres`. The authored texture IDs and painted region files are preserved. Four original seamless 128px tiles provide meadow grass, woodland moss, worn trail and broken slate. The crater and exterior reuse the same tiles. Height and roughness are channel-packed, and the small-scale relief shades the existing surface. [Terrain3D texture packing](https://terrain3d.readthedocs.io/en/1.1/docs/texture_prep.html)

The exterior bake adds shallow knolls and carries the worn meadow shoulder into the landscape in an irregular band. Grass, bushes and wildflowers are placed in seeded patches. The small playable meadow tufts sample the authored Terrain3D surface and avoid the painted track. Use **Verge Cover Density** on `ProceduralWorld` to adjust coverage before rebaking. `Scripts/World/AuthorTerrainTiles.py` regenerates the packed PNGs with Pillow and NumPy.

# Hollow Court equipment and animation review

The starting battlefield has five designs mirrored across ten fixtures. The older MobaBeta and CliffsideArena scenes include Time Weaver. The preview places that fixture at Gentle Guardian’s position for screenshots only. The match roster, collision rules, activation costs and combat resolver are unchanged.

[Open all 54 captures](../artifacts/equipment/index.html) · [Compare front, side, rear and attacks](../artifacts/equipment/attack.jpg) · [Walk, hit and death samples](../artifacts/equipment/move.jpg)

## Equipment

| Character | Gameplay loadout | Visual and Blender work | Animation assessment |
|---|---|---|---|
| Hooded Assassin | Sword, paired daggers | Vesper × 2, 1,174 triangles each. Trimmed extraneous joined geometry, aligned the blade, rebuilt the wraps and pommel. | Existing strike reads as a thrust. Author an alternating off-hand sequence and tighten the fingers. |
| Gentle Guardian | MagicScroll, light magic | Sunleaf, 3,072 triangles. Shortened parchment, added a grip, gold bands and turquoise seal. | New raised-scroll cast with a free-hand gesture. Add finger articulation and effect timing polish. |
| Beothuk Spirit Guardian | Bow | Rime, 3,036 triangles. Frost tips, contrasting string, reinforced grip and angled carry. | New bow presentation. A rigid string cannot follow the draw hand. Separate the string and constrain its center to the draw hand through release. This rig has no articulated fingers. |
| Nigel | Axe | Sunder, 3,000 triangles. Widened the head and separated steel, bronze and wood by face. | Reuse the overhead swing. Give the recovery more weight. The N64 rig has no articulated fingers. |
| Gravebound Colossus | Lance with shield | Spire, 2,778 triangles, and Chancel, 3,036. Thickened shaft, grip, moss panel and gold relief. | New thrust behind a raised shield. Refine the return and test the long tip near other units. Shield adds no combat bonus. |
| Time Weaver | MagicScroll, level 1 fire | Ember, 3,072 triangles. Reused Sunleaf with a fire palette fitted to the older rig. | Original attack remains provisional. Author a dedicated fire release. |

Six Meshy preview meshes were generated. Ember is a Blender material variant. Names are visual asset labels only. The existing decorative sword-and-shield scenery did not fit the roster. No texture generation was needed for these flat-color props. Blender welded geometry, repaired boundaries, recalculated normals, triangulated and unwrapped the props. The GLBs contain normals and UVs. Court's existing RetroMaterials watcher adapts the standard materials beneath Facing to the character lighting shader.

## Sources and integration

- [Editable Blender sources](../SourceAssets/CourtEquipment/) include raw Meshy GLBs, task IDs, five main rig scenes, six legacy fits, three keyed attack scenes, measurements and generation scripts. Original source rigs and weights were preserved. The project ignores source assets, generated GLBs and screenshots in Git. Keep these local folders with the project.
- [Runtime meshes](../Assets/CourtEquipment/) are loaded by [StaticTacticalCharacter](../Scripts/Gameplay/Levels/StaticTacticalCharacter.cs) after selection bounds are established. [CourtGrips](../Scripts/Gameplay/Levels/CourtGrips.cs) contains measured offsets for 11 rigs, including 100× correction for the two centimeter-scale hands. Run catalog.py from the project root after revising the measurements.
- The session supplies the effective attack category, including disarm. A change removes the previous sockets and equips the mapped visual. Multiple items within one category do not yet have distinct cosmetic IDs. Scroll replacement exists in the domain. No inventory UI or new equipment rules were introduced.
- Primary, off-hand, back and hip bone names are supported. Dual grips and shield use independent hand attachments. Back, hip, a staff and a two-hand support target have no authored production presets. For long two-handed props, drive the object from one hand and solve the support arm to a local target. Avoid parenting both hands to one another.
- [Controller](../Scripts/Gameplay/Levels/CharacterAnimationController.cs) validates skeleton tracks, crossfades and queues presentation. An optional per-rig AnimationTree can use a matching state graph. Current playback uses AnimationPlayer. Impact drives the HUD timing only. Sound, VFX, projectile and cast markers expose cues for subscribers. No new effect, audio, projectile or damage systems were added.

## Animation readiness

All rigs have Idle, Walk, Attack, HitReaction and Death. The new [Court clips](../Assets/Animations/Court/) override the basic presentation on three main rigs. Attack_Basic and Hit_Reaction resolve legacy names. Attack_Counter, Attack_FollowUp and Attack_Critical prefer authored clips and otherwise use the basic strike. Combat_Idle and Portrait_Idle fall back to Idle, Run to Walk. Dodge, Block, Ability_Cast and Victory require clips. The scroll cast currently plays as a basic attack. No complete bespoke animation set or graph was produced.

The camera review isolates units for close-ups and restores the line-up for tactical captures. Starting zoom makes individual grips and small props difficult to distinguish. Some views overlap neighboring units. Death samples play the animation directly, while gameplay hides gear on defeat. The inherited death poses can float or intersect the ground, and the longer props can intersect the body during reactions. Samples establish attachment tracking. Continuous foot planting, string deformation, finger closure, clip-free motion and multiplayer playback were not certified.

## Verification

- Before-work checkpoint on local branch `codex/hollow-before-equipment` at `d3d4d7f9351f23bee9cd67f6e9eaf40494dc348f` covers the relevant code, scene, animation libraries and five local main models. Ignored environment assets remain outside the snapshot. The working branch and staging area were preserved.
- [Godot build](../artifacts/probe-build.log) completed with 0 errors and 87 warnings. [Animation verification](../artifacts/motion.log) passed on five rigs, including impact dispatch, action completion and transforms.
- [Hollow Court](../artifacts/final-sockets.log) passed 234 attachment samples and [legacy beta](../artifacts/legacy.log) passed 210. [ReviewEquipment.gd](../Scripts/World/ReviewEquipment.gd) checks counts, skeleton transforms, grip proximity and absence of collision bodies. Use headless mode to run the checks or graphical mode to capture poses. The optional user arguments are --legacy and --weaver.
- During regression testing, a simulated target click was intercepted by the command panel. The [picking smoke test](../Scripts/Gameplay/Levels/MobaBetaBattlefield.ModelPickingVerification.cs) now uses a clear view, checks visibility and clears stale selection before each click. [Godot verification](../artifacts/pick.log) passed at both resolutions.
- [Final automated test run](../artifacts/equipment-verified.log) passed all 3,331 tests with no failures or skips.

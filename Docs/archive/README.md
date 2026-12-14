# Documentation archive

Historical documents, moved here on 2026-12-14 when the docs were consolidated. **Do not treat these as current.** The live docs are in `Docs/`; start at `Docs/PROJECT_HANDOFF.md`.

Relative links inside these files were written for `Docs/` and may now be broken (add one `../`). The original Hollow Court `ART_DIRECTION.md` text was merged into `Docs/ART_DIRECTION.md` (Part 2); the untouched original is kept here as `ART_DIRECTION_HollowCourt_original.md`.

## Where the content went

| Archived file(s) | Now covered by |
|---|---|
| `Pawns_of_Divinity_Specification_v0.2.md` | `GAME_DESIGN.md` (consolidated). Keep this file for question-number provenance (Q221–Q249) and the full test-case list. |
| `MOBA_BETA_BATTLEFIELD.md` (Stages 6.7A–6.7B.8A) | `GAME_DESIGN.md` §2, §4, §8; `ARCHITECTURE.md`; `DEVELOPMENT_TOOLS.md` |
| `GODOT_CORE_INTEGRATION.md`, `MOVEMENT_EXECUTION.md`, `ROUND_CLEANUP.md`, `REFACTOR_VALIDATION.md` | `ARCHITECTURE.md` |
| `GAME.md`, `STARTING_LEVEL.md`, `LEVEL_EDITING.md` | Obsolete 16 × 16 prototype. Level editing → `DEVELOPMENT_TOOLS.md` |
| `VISUAL_STUDIO.md`, `VS_CODE.md`, `REPOSITORY_LAYOUT.md`, `repository-moves.json` | `DEVELOPMENT_TOOLS.md`, `ARCHITECTURE.md` |
| `art.md` (Art Bible v0.1), `Environment_Art_Style_Guide.md`, `DesignPipeline/AIProductionWorkflow.md` | `ART_DIRECTION.md` Part 1 |
| `HollowCourtWorldArtPass.md`, `HollowCourtEquipment.md` | `ART_DIRECTION.md` Part 2, `CHARACTER_ROSTER.md`, `ANIMATION_PIPELINE.md`, `PROJECT_STATUS.md` |
| `MIXAMO_ANIMATION_INTEGRATION.md`, `CHARACTER_ARM_REFINEMENT.md` | `ANIMATION_PIPELINE.md` |
| `CHARACTER_TEXTURING_AUDIT.md`, `CHARACTER_TEXTURING_DELIVERY.md` | `CHARACTER_ROSTER.md` (older MobaBeta textures) |
| `PawnsOfDivinity_Character_Production_Roadmap.txt` | `ROADMAP.md`, `CHARACTER_ROSTER.md` tracker |
| `PawnsOfDivinity_DevelopmentStudio_Roadmap.txt` | `ROADMAP.md` → After 1.0 (browser studio, simulation) |
| `Pawns_of_Divinity_Development_Roadmap_v1.0.docx` | `ROADMAP.md` |
| `PawnsOfDivinity_Environment_Production_Roadmap.md` (v3.2), `…_v1.1.md` | `ROADMAP.md` M7; environment stage history below |
| `Stage21…`–`Stage30D5…`, `CliffsideArena*`, `CliffsideForest*`, `CliffsideFort*`, `CliffsideArenaTiles.csv` | Environment build history for the Cliffside art pass |
| `BlueForwardPortal*`, `BluePortalModularReconstruction.md`, `AetherPortalSanctuaryProduction.md`, `RedMirroredEnvironment.md` | Forward-court and home-castle build history |

## Still in `Docs/` on purpose

`MOBA_BETA_MODEL_SOURCES.json` and `TEXTURED_ASSASSIN_SOURCE.json` stay in `Docs/` because `Tools/ExportMobaBetaOriginalModels.py`, `Tools/ExportTexturedAssassin.py` and `Tools/PrepareCharacterTexturingReview.py` read or write them at those paths.

Other test-side design notes remain beside the tests: `Tests/PawnsOfDivinity.Tests/Scenarios/README.md` and `Scenarios/Matchups/*.md` (unresolved-rules register, designer decisions, readiness reports).

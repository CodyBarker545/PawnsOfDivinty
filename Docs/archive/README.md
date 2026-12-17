# Documentation archive

Historical documents, moved here on 2026-12-14 when the docs were consolidated. **Do not treat these as current.** The live docs are in `Docs/`; start at `Docs/PROJECT_HANDOFF.md`.

For all visual decisions use [Hand-painted Haunted Storybook](../ART_DIRECTION.md). Superseded art guides and visual production reports were retired on 17 December 2026.

## Where the content went

| Archived file(s) | Now covered by |
|---|---|
| `Pawns_of_Divinity_Specification_v0.2.md` | `GAME_DESIGN.md` (consolidated). Keep this file for question-number provenance (Q221â€“Q249) and the full test-case list. |
| `MOBA_BETA_BATTLEFIELD.md` (Stages 6.7Aâ€“6.7B.8A) | `GAME_DESIGN.md` Â§2, Â§4, Â§8; `ARCHITECTURE.md`; `DEVELOPMENT_TOOLS.md` |
| `GODOT_CORE_INTEGRATION.md`, `MOVEMENT_EXECUTION.md`, `ROUND_CLEANUP.md`, `REFACTOR_VALIDATION.md` | `ARCHITECTURE.md` |
| `GAME.md`, `STARTING_LEVEL.md`, `LEVEL_EDITING.md` | Obsolete 16 Ã— 16 prototype. Level editing â†’ `DEVELOPMENT_TOOLS.md` |
| `VISUAL_STUDIO.md`, `VS_CODE.md`, `REPOSITORY_LAYOUT.md`, `repository-moves.json` | `DEVELOPMENT_TOOLS.md`, `ARCHITECTURE.md` |
| `MIXAMO_ANIMATION_INTEGRATION.md`, `HollowCourtEquipment.md` | `ANIMATION_PIPELINE.md` |
| `CliffsideArenaStage11.md`, `CliffsideArenaTiles.csv`, `Stage30D1TacticalGridOverlay.md` | Prototype map and grid history |

| `PawnsOfDivinity_DevelopmentStudio_Roadmap.txt` | `ROADMAP.md` â†’ After 1.0 (browser studio, simulation) |
| `Pawns_of_Divinity_Development_Roadmap_v1.0.docx` | `ROADMAP.md` |
## Still in `Docs/` on purpose

`MOBA_BETA_MODEL_SOURCES.json` and `TEXTURED_ASSASSIN_SOURCE.json` stay in `Docs/` because `Tools/ExportMobaBetaOriginalModels.py`, `Tools/ExportTexturedAssassin.py` and `Tools/PrepareCharacterTexturingReview.py` read or write them at those paths.

Other test-side design notes remain beside the tests: `Tests/PawnsOfDivinity.Tests/Scenarios/README.md` and `Scenarios/Matchups/*.md` (unresolved-rules register, designer decisions, readiness reports).

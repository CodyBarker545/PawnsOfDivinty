# CLAUDE.md — Pawns of Divinity

All project instructions live in `AGENTS.md`, shared by every agent. It is imported here so there is one source of truth:

@AGENTS.md

Claude-specific reminders:

- Read `Docs/PROJECT_HANDOFF.md` and `Docs/PROJECT_STATUS.md` before starting work.
- The **Asset rules** in `AGENTS.md` are mandatory: runtime art in `Assets/`, originals in `SourceAssets/` (never referenced by the game), moves only through `Pipeline/move_assets.py`, removal only through approved quarantine.
- Close or ask the user to close the Godot editor before moving, quarantining or re-saving assets.
- Do not commit or push unless the user asks.

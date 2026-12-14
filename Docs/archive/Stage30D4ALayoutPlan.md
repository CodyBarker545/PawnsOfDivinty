# Stage 3.0D.4A — Aether Spire measured layout

World X runs Blue→Red, Z runs forest→lower lane, Y is height. Board remains30×20 at1.25 spacing: playable bounds X−2.75…34.75,Z3.5…28.5. Blue home footprint is cells X0–3/Y7–13: world X−2.75…2.25,Z12.25…21.0. Existing transfer origin is X−0.875,Z15.375…17.875; arrivals X1.625 at the same Z values. Standing Y0 and all five deployment fixtures remain unchanged.

The concept reference is `References/CliffsideArenaConcept.png`, particularly the lower-left alternate view: broad entrance, layered pale-stone fronts, teal roofs and slender towers. Translate its warmer pale masonry into cool weathered slate/limestone with restrained teal. No lighting changes.

| Element | Planned world placement | Readability rule |
|---|---|---|
| Playable forecourt | X−2.75…2.25,Z12.25…21.0, surfaceY0.008 | Low paving/emblem only; preserve team/selection rings |
| Main gate | X−4.1,Z17.0, opening along east/west street | Arch entirely off-grid; no new authored route |
| Flanking towers | X−4.9,Z12.0/21.0, heights about6/6.5 | Roofs remain west of X−2.8 |
| Market street | X−12…−5,Z15.5…18.5 | Clear main east/west processional street into gate |
| Market stalls | North/south edges of street, aroundZ13.8/19.5 | Teal awnings, purposeful deliveries at west edge |
| Merchant buildings/gallery | X−10…−15,Z10…22 | Modest scale supporting two street fronts |
| Castle backdrop | X−13…−18,Z10…21, tallest about12 | Layering beyond market; all outside gameplay grid |
| Forecourt transition | Eastern edge X2.25 | Match existing central paving; no central mesh edits |

Only Blue placeholder meshes and Blue home floor `Surface` visibilities may change. Preserve gameplay-bearing parents/children, every other scene node and every existing environment export. One removable environment root; no collision or navigation. Preserve baseline scene/hashes under `SourceAssets/Environment/AetherSpire/Baseline`. Use bundled-CC0 Kenney and KayKit selected components plus new deterministic Blender architecture; reuse approved existing material maps. No paid generation.

Review baseline and final from identical actual tactical camera, Blue tactical framing, angled whole district, gate, market and full battlefield. Check camera obstruction using projections/rays from the actual camera before acceptance; correct the new decoration only if needed. Compare native gameplay export byte-for-byte; run build, relevant tests and complete smoke.

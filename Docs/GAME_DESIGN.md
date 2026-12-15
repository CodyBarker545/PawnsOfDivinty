# Game design

The single source of truth for how Pawns of Divinity plays. It consolidates Specification v0.2 (6 Nov 2026), the approved beta-format decisions recorded during Stage 6.7B, and the finalized ability rulings. The full original specification, with question-number provenance (Q221–Q249), is preserved at `Docs/archive/Pawns_of_Divinity_Specification_v0.2.md`.

## Decision labels

- **CONFIRMED** — chosen by the designer. Implement as written.
- **DEV** — a development stand-in so the game can be played. Lives in an inspector setting or development profile and is shown as DEV in the UI. Not a balance decision.
- **UNRESOLVED** — needs a designer decision. Code must reject or report these cases, never guess.

Later confirmed decisions override older text. A recommendation does not become confirmed by appearing here.

---

## 1. Identity

**CONFIRMED.** A competitive, dark-fantasy tactical game for two players. Each player is a god controlling mortal champions. Play rewards positioning, frontline and backline formations, flanking and counter-flanking, neutral objectives, equipment choices, counters and follow-ups. Stylized 3D three-quarter view; the camera pans, rotates and zooms. Tactical effects must be readable. Title: **Pawns of Divinity**.

Guiding principles: positioning over raw damage; flanking always has counterplay; roles stay distinct; purchases create real trade-offs; area control never becomes an indefinite lock; rules are deterministic and unit-testable; balance comes from playtests.

## 2. Match format

| Item | Current rule | Label |
|---|---|---|
| Players | 2, local hotseat today | CONFIRMED (online later) |
| Team size | **5v5**, five distinct characters per team from the roster of six | CONFIRMED for beta (supersedes the spec's 6v6) |
| Board | **30 × 20** square grid, 1.25 world units per cell, north at Y=0 | CONFIRMED for beta (supersedes the spec's 14 × 14) |
| Distance | Manhattan, orthogonal steps | CONFIRMED |
| Turn structure | Alternating unit activations within numbered rounds | CONFIRMED |
| Victory | First to **15 VP**, no round limit | CONFIRMED |
| Scoring time | At the **end of each round**, after cleanup | CONFIRMED |
| First player | Player 1 (Blue) starts; per-round initiative not decided | DEV |
| Simultaneous 15 VP | `HigherScoreThenDraw` (equal totals draw) | DEV |

### Board layout (three routes, mirrored across X = 14.5)

| Region | Blue | Red |
|---|---|---|
| Home (spawn) castle | X0–3, Y7–13 | X26–29, Y7–13 |
| Forward (capturable) castle | X6–11, Y8–14 | X18–23, Y8–14 |
| Forward capture zone | Every tile between the four pillars | Every tile between the four pillars |
| Teleport arrival tiles | Fort X8–9, Y10–11; home X3, Y9–11 | Fort X20–21, Y10–11; home X26, Y9–11 |
| Central crystal | The four tiles X14–15, Y10–11 (shared) | |

- **Centre lane** Y9–13 through both forts into the ruins (X12–17, Y8–13).
- **North jungle** Y1–7, marked path on rows 3–4.
- **South flank** Y16–18, path on row 17 with four connectors to the lane.
- **Only the 16 crystal pillars are impassable** (CONFIRMED, 14 December 2026): home castle corners X0/3/26/29 at Y7/13 and forward castle corners X6/11/18/23 at Y8/14. Units may enter every other tile, including trees and the edge of the south flank. The old fort walls, ruins, rocks and flank cliff are gone.
- **Every tile costs 1 movement** (CONFIRMED, 14 December 2026). There is no slow ground.
- Trees are walkable brush. They turn translucent around a unit; they give **no concealment** (no rule decided).
- **A unit standing on a tree is harder to hit — CONFIRMED 14 December 2026.** DEV stand-ins: 20 percentage points, 20 authored tree tiles (one under each visible tree, 10 per side), bushes and grass do not count, and it does not add to Smoke Veil (the better one applies).
- **An invisible Assassin is drawn translucent for now — CONFIRMED 14 December 2026.** Display only; who may target it is unchanged.
- Six cells are reserved for future neutral camps: (9,3)/(20,3), (9,18)/(20,18), (12,9)/(17,9). Camps are never objectives.
- **Lane goblins — CONFIRMED 14 December 2026.** Hollow Court has five neutral goblins (team 0) at (8,3), (14,4), (21,3), (13,17) and (16,17). They are weak: most units defeat one with two basic attacks. They occupy and block their tile, can be attacked by either team, never act on their own, and counter when attacked and in range. Attacking one pays engage gold; defeating one pays the normal kill gold but **no VP**. A goblin's counter-kill credits nobody. A fallen goblin returns to its own tile at full health after a few rounds, waiting while the tile is occupied. DEV values (`NeutralCampSettings`): 28 HP, STR 10, DEF 4, INT 2, RES 4, SPD 10, claws (no triangle, Power 3, accuracy 90, range 1), return 3 rounds after falling.
- Spawn → own castle costs 6 MOV, castle → ruins 5, spawn → ruins 12.

## 3. Characters and stats

**CONFIRMED** eight attributes: HP (max health; current HP tracked separately), STR (physical attack), DEF (physical defence), INT (magic attack), RES (magic defence), WIS (support/healing), SPD (follow-ups), MOV (movement).

| Character | HP | STR | DEF | INT | RES | WIS | SPD | MOV |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Hooded Assassin | 38 | 17 | 8 | 5 | 9 | 4 | 24 | 6 |
| Gentle Guardian | 44 | 7 | 11 | 12 | 15 | 18 | 14 | 4 |
| Time Weaver | 38 | 6 | 8 | 17 | 13 | 14 | 17 | 5 |
| Nigel | 52 | 20 | 11 | 3 | 8 | 4 | 13 | 4 |
| Gravebound Colossus | 64 | 15 | 22 | 3 | 9 | 5 | 7 | 3 |
| Beothuk Spirit Guardian | 40 | 16 | 9 | 6 | 12 | 13 | 18 | 5 |

Abilities and roles are in `CHARACTER_ROSTER.md`.

## 4. Activations and actions

**CONFIRMED.** Every living, not-yet-activated unit gets one activation per round. Players alternate. Per activation:

1. **One movement opportunity**, up to MOV, orthogonal, not split into segments.
2. **At most one Utility Action** (e.g. a cleanse or defensive consumable). May come before or after movement.
3. **At most one Main Action** (attack, active ability, castle transfer, heavy consumable).

Movement cannot resume after the Main Action. Completing a Main Action ends the activation automatically, after the whole combat sequence (counters, follow-ups, reactions). The player may end early; unused opportunities are forfeited.

**When time runs out — CONFIRMED (14 December 2026).** The unit carries out whatever the player has lined up, then its activation ends. A walked but unconfirmed move is kept. A chosen attack, ability or teleport target is used; with none chosen, the one under the cursor is used. With no move made, a hovered reachable tile is walked to. Anything no longer legal is skipped. The 30-second length is DEV.

**DEV movement policy (`MovementRuleAuthority.ProvisionalFixture`).** Each orthogonal step on a recognized flat tag costs 1. Every living unit blocks traversal and destinations for both teams; no ally pass-through. Defeated units do not block. Unknown tags are excluded from routes rather than assumed walkable. All playable surfaces are at the same height.

**UNRESOLVED.** Terrain and elevation costs, ally crossing, a team with no eligible units, item use while Silenced or Paralyzed, whether any action may precede movement.

## 5. Combat

### Weapons

**CONFIRMED.** Categories: Sword, Axe, Lance, Bow, magic scrolls/light magic. Triangle **Sword > Axe > Lance > Sword**: advantage +2 damage and +10 accuracy points, disadvantage −2 and −10. Bows and scrolls are neutral. Bows cannot hit or counter adjacent units and deal 150% to flyers. Scrolls are reusable equippable magic weapons with an element and level.

| Starting weapon | Category | Power | Range | Label |
|---|---|---:|---|---|
| Assassin's daggers | Sword | 5 | 1 | CONFIRMED |
| Guardian's light magic | Scroll | 3 | 1–2 | CONFIRMED |
| Time Weaver's L1 fire scroll | Scroll | 4 | 1–2 | CONFIRMED |
| Nigel's basic axe | Axe | 4 | 1 | DEV (spec: TBD) |
| Colossus's basic lance + shield | Lance | 3 | 1 | DEV (spec: TBD) |
| Spirit Guardian's basic bow | Bow | 4 | 2–3 | DEV (spec: TBD) |

All weapons use **accuracy 90** (DEV). The shield is cosmetic.

### Formulas

- Physical damage `max(1, STR + Power − target DEF)`. **CONFIRMED.**
- Magic damage `max(1, INT + Power − target RES)`. **CONFIRMED.**
- Ordinary hits are roughly 90–100% before modifiers; triangle, terrain and evasion adjust; each strike rolls separately. Exact formula and caps **UNRESOLVED**.
- **Counter:** the defender survives the opening strike, can reach the attacker with its current weapon, and countering isn't suppressed. No counters to AoE, delayed attacks or Brutal Knockback. **CONFIRMED.**
- **Follow-up:** if faster SPD ≥ 1.25 × slower SPD, the faster unit makes one reduced follow-up: 50% damage at ratio 1.25 rising to 75% at 1.75+. No counter to a follow-up. **CONFIRMED**; interpolation and rounding **UNRESOLVED** (a provisional calculator exists).
- Balance target: typical units fall in about 2–4 hits.

**Line of sight: DEV open targeting** (`DevelopmentOpenTargeting`). LOS, fog of war and height effects are **UNRESOLVED** and not enforced.

## 6. Statuses

**CONFIRMED.** Different negative statuses coexist. Re-applying the same status refreshes its duration, never its strength. Timed statuses count **global rounds**, decrementing at round start after Poison and delayed damage; they are removed at zero.

| Status | Effect | Duration |
|---|---|---|
| Frostbite | −2 MOV | 2 rounds from arrows (duration provisional) |
| Paralysis | Reduces SPD (amount UNRESOLVED) | 2 rounds |
| Burn | −3 DEF, no damage over time | 2 rounds |
| Poison | 2, 4, 6, 8… damage at the start of each later round | Until cleansed or dead |
| Silence | Blocks spell-tagged abilities (tags UNRESOLVED; unknown tags are rejected) | 1 round |
| Disarm | Weapon benefits unavailable; unarmed range-1 attack | 1 round |
| Sleep | Deferred | — |

Example: a 2-round status applied in round 2 is active in rounds 2 and 3 and expires at the start of round 4.

**Unarmed attack (DEV):** Power 0, accuracy 90, physical, range 1 (`BetaAssassinSettings`).

## 7. Round lifecycle

**CONFIRMED** order for round R:

| # | Phase | Behaviour |
|---|---|---|
| 1 | Shop | Each team in turn buys weapon tiers, stat items and buybacks (built; DEV: not before round 1 and never after victory). Shared inventory *not built.* |
| 2 | Poison | All ticks applied together from a snapshot; shields absorb first; then deaths and loot; survivors' severity +2 |
| 3 | Delayed damage | Oldest first (creation sequence); shield, HP, death after each; cancel attacks on dead targets |
| 4 | Timed statuses | Decrement and remove expired |
| 5 | Other start-of-round events | Extension point |
| 6 | Preparation | Place redeployments, cooldown readiness, reset activation flags and per-round counters |
| 7 | Activations | Alternate until no eligible units remain |
| 8 | Cleanup | End-of-round expirations (terrain, taunts, sentinels, buffs) |
| 9 | Scoring | Settle the round's VP; check victory; next round |

- **Cooldowns:** `NextAvailableRound = RoundUsed + ReuseInterval`. Used in R2 with reuse 3 → ready in R5.
- **Timed terrain** (Spirit Frost, Smoke Bomb, Wailing Rampart) lasts the casting round and the next, expiring at that next round's cleanup.
- Shields do not expire at round end; they follow their ability's rules.
- **Healing diminishing returns per round:** 100%, 75%, 50%, then 25%. Never above max HP. Counter resets in Preparation.

## 8. Objectives and scoring

### Castles — CONFIRMED

- A forward castle is captured immediately when completed movement leaves living units of exactly one team in its capture zone. Passing through, previews and hovering never capture.
- Living units of both teams in the capture zone = contested; ownership does not change.
- Ownership persists when vacated.
- Defeating the last defender lets surviving occupiers capture at once. A ranged kill from outside does not capture an empty castle.
- Home castles keep their team permanently. There are no home capture or destruction rules.

### Teleport (castle transfer) — CONFIRMED

Shown as **Teleport** in the unit menu, only while the unit stands on a paved square of an uncontested castle its team owns: its home (Y8–13 between the pillars) or a captured fort. **A unit cannot move and teleport in the same turn** (14 December 2026), so a unit that walks in and captures a fort can teleport from its next turn. One click on a highlighted arrival tile warps the unit and ends its activation.

Castle-to-castle teleport between two distinct friendly castles. The unit must stand in its origin's friendly capture zone; neither castle may be contested; it costs the Main Action and ends the activation; the player picks an unoccupied arrival tile (the inner square of a fort); distance doesn't matter; newly captured castles qualify immediately; a unit that has moved this activation cannot transfer; everything is revalidated on execution; rejected transfers cost nothing.

### Central crystal — CONFIRMED (14 December 2026)

A unit must stand on one of the four tiles around the crystal for its team to get the bonus at round end. If both teams have living units on those tiles, neither team gets it. Leaving loses it. The size of the bonus (2 VP) is still DEV.

### Victory points — DEV values (`BetaScoringSettings`)

| Award | VP | When |
|---|---:|---|
| Defeat an enemy (including by counter/follow-up) | 1 | Queued, settled at round end; goblins give none |
| Castle capture bonus | 0 | Queued, settled at round end |
| Hold each forward castle (owned, occupied, uncontested) | 1 | Round end |
| Sole control of the centre | 2 | Round end |

All round awards settle together, so both totals update simultaneously. After victory the match freezes: no further gameplay, pending delayed effects are not processed, and history remains viewable. Poison, delayed and environmental defeats grant no kill VP until credit rules are decided.

## 9. Economy, death and redeployment

Rules below are CONFIRMED. **Built:** gold income, the between-round shop (weapon tiers, permanent stat items, buyback), coin-pile loot and buyback placement (DEV economy balance v1.0, below). **Not built:** shared team inventory, consumables, armour.

- **Shared team inventory and treasury.** Weapons, scrolls and consumables are team-owned and assigned only in the Shop phase (Time Weaver's Arcane Transmutation is the exception).
- **Consumables.** Basic Cleanse removes one chosen negative status; Greater Cleanse removes all. Both are Utility Actions and leave the Main Action. Neither removes buffs, shields or pending delayed damage. Heavy healing/offensive consumables normally cost the Main Action.
- **Death.** The unit loses temporary buffs, debuffs and personal shield HP. Cooldown deadlines continue. Permanent upgrades and Time Weaver stacks persist. Terrain it created stays until expiry. Effects it placed on allies follow their own rules.
- **Loot — percentages CONFIRMED 14 December 2026 (replaces 50%/25%).** A unit that dies drops all the gold its bought weapon was worth as one pile of coins on its death tile. A living unit collects by **ending movement** on the tile (a legal teleport counts; passing through does not). Collection is free. The fallen unit's own team recovers **100%** and the enemy gets **50%** as team gold; uncollected loot pays nothing. Loot from round R expires at the end of R+1 (DEV). The collector gains gold only, never the gear; the fallen unit returns with its starting weapon.
- **Income — CONFIRMED 14 December 2026.** A team earns gold when one of its units starts a combat (hit or miss; counters do not count), when it defeats a unit, and at round end for each teleport zone (forward castle) it holds uncontested. The centre objective pays double a castle. Each home castle also pays a fixed base income at round end unless an enemy unit stands inside it. Amounts are DEV (below).
- **Shop — CONFIRMED 14 December 2026.** The shop opens at the end of each round. Each team in turn spends gold on its units: weapon tiers (Sword 1, Sword 2, Lance 1 … placeholders for stronger weapons), permanent stat items, and buyback of defeated units. Stat items stay on the unit through death and buyback. Because they are permanent, they cost more than the weapon upgrade with the same effect, and each unit may buy **at most one stat item per round** (both CONFIRMED 14 December 2026). *v1.0 note:* the v1.0 price table prices Vigor Charm and Sage's Bead at 60, the same as a Tier 1 weapon, so the code enforces the rule only where the effects really match: Might Band and Arcane Sigil (+2 STR/INT) must cost more than the weapon tier giving +2 Power. **Designer to confirm** that this narrower reading is intended. The shop screen appears only after the round's animations have finished.
- **Defeat — CONFIRMED 14 December 2026.** A defeated unit plays its death animation, then disappears from the board. It can only return through buyback (built); otherwise it stays out for the rest of the match.
- **Buyback.** Bought in the Shop. The unit returns at 100% HP with no temporary effects, keeping progression and cooldown deadlines, and can act that round. It is placed in Preparation: its original start tile if free; otherwise the nearest legal tile in its deployment zone (random among ties); otherwise the nearest legal tile anywhere (random among ties). Use injectable RNG.

**DEV economy balance v1.0 (14 December 2026; defaults in `EconomySettings`, inspector `DevelopmentEconomy` → `BetaEconomySettings`, grouped by section).** Provisional: these are development values for playtesting, not final balance.

| Group | Values |
|---|---|
| Starting Treasury | 50 gold per team, awarded once (ledger round 0). No shop before round 1 (`OpenShopBeforeFirstRound` off), so the first shop is after round 1. |
| Combat Income | Start a combat +10 (hit or miss; counters never pay). Kill +20 to the credited team. |
| Objective Income (round end) | Home castle +35 unless an enemy stands inside. Each held, uncontested forward castle +15. Centre +30 (always `CentreIncomeMultiplier` × a forward castle, default 2). |
| Weapon Prices / Power | Tier 1 +2 Power, 60 total · Tier 2 +4 Power, 150 total · Tier 3 +6 Power, 280 total. The Power bonus is the tier's total, not cumulative. Upgrading pays the difference (60 → 90 → 130). A death drops the full total value. |
| Permanent Stat Items | Vigor Charm +6 HP 60 · Sage's Bead +2 WIS 60 · Warding Veil +2 RES 70 · Iron Plate +2 DEF 80 · Might Band +2 STR 90 · Arcane Sigil +2 INT 90 · Swift Boots +3 SPD 100. Max 3 copies per item per unit; each further copy costs +50% of the base (e.g. 70/105/140). One stat item per unit per round. **No Movement upgrade.** |
| Buyback | 40 + 10 × round (round 2 = 60, round 5 = 90, round 10 = 140). Both numbers configurable. |
| Loot | Own team recovers 100%, enemy collects 50% (rounded down). Piles last through the following round. |

Optional diagnostics (`EconomyDiagnostics`, off by default; or launch with `-- --economy-diagnostics`) write a per-team, per-round CSV and a match summary to `artifacts/economy/` (editor) or `user://economy` (export). They only read the gold ledger.

**UNRESOLVED:** final prices, shared inventory and resale, consumables in the shop, armour, a board with no legal respawn tile (DEV: the unit stays out and the gold is spent).

## 10. Shields and support

**CONFIRMED 14 December 2026.** Hollow Court offers one active ability per pawn. Smoke Bomb includes teleport. Healing Light targets a living ally within 3, including the caster. Full-health casts count toward diminishing returns. Gentle Blessing gives the recipient a 6 HP shield instead of DEF/RES. Each Guardian maintains one shield. Recasting refreshes it or moves it to the new recipient. It absorbs ordinary, Poison and delayed damage before HP and survives the caster’s death. Conflicting shield sources and on-hit status interactions remain unresolved.

Spectral Wall (Wailing Rampart) blocks enemy movement. Allies and ranged shots pass through. Spirit Frost reduces an enemy’s movement budget by 2 once if the route starts on or enters ice. The penalty lasts for that move even after leaving. Terrain Frostbite clears off ice or on field expiry. Provoking Roar spends a Main Action and starts its cooldown even when it taunts nobody new. Time Weaver is deferred.

**CONFIRMED 14 December 2026.** Sanctuary of the Forgotten ends when its Colossus dies: allies lose the +3 DEF at once. Walls already placed still last their normal time.

**CONFIRMED 14 December 2026.** Winter Hunter's +3 physical damage applies against an enemy on any terrain that modifies anything, not only ice. Today that means ice, smoke, Spectral Walls, trees and slow ground, whoever placed them. DEV reading: the bonus does not add up across several effects, and castle tiles do not count.

## 11. Open decisions

Decide these before the dependent feature is built. The detailed register is `Tests/PawnsOfDivinity.Tests/Scenarios/Matchups/UnresolvedRules.md`.

| # | Decision | Blocks |
|---|---|---|
| 1 | Accuracy formula, caps, evasion | Final balance |
| 2 | Damage modifier order and rounding (triangle, flat, %, shield, follow-up, 150% flyer) | Final balance |
| 3 | Permanent Power for Axe, Lance and Bow; weapon/scroll catalogue | Shop |
| 4 | Spell tags per ability (for Silence) | Silence in play |
| 5 | Resolved in §10 | Spirit Frost |
| 6 | Paralysis SPD reduction | Paralysis sources |
| 7 | Permanent VP values; tiebreaker | Final scoring |
| 8 | Who acts first each round; uneven unit counts | Fairness |
| 9 | Line of sight, fog of war, elevation | Ranged play, map design |
| 10 | Economy numbers — DEV economy balance v1.0 set 14 December 2026; projections in `artifacts/economy/simulation-report.md`; need playtesting | Final balance |
| 11 | Defeat credit for Poison, delayed and collision deaths | Scoring |
| 12 | Brutal Knockback blocked pushes and map edges | Nigel UI |
| 13 | Resolved in §10 | Provoking Roar |
| 14 | Resolved in §2 (lane goblins, 14 December 2026); camps at the six reserved cells still undecided | Jungle route |
| 15 | Resolved in §10 | Sanctuary after death |
| 16 | May the Assassin teleport onto an enemy Spectral Wall tile? Currently yes | Smoke Bomb |
| 17 | Final tree dodge amount; whether it adds to Smoke Veil | Balance |

## 12. Superseded rules — never implement

One negative status per unit · Paralysis reduces MOV · Poison ticks at end of round · Poison bypasses shields · statuses expire per affected activation · allies get +1 MOV on Spirit Frost · per-character inventories · gear returns on death · ally 100% / enemy 50% salvage · loot expires the same round · death resets cooldowns · death clears the dead unit's terrain · 14 × 14 board · 6v6 · 16 × 16 Oathstone Crossing prototype · 4v4 format.

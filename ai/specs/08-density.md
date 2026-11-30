# Spec 08 — Density (M8 spike)

Timeboxed spike for decision D16: sand plus two liquids that settle by density. The spike answers one question: **does "a heavy liquid slides under a light one" create puzzles the current rules cannot, and do they play better?**

## Kill criterion
Stop and record the result as a decision if either holds:
1. the generator cannot produce levels where the slide-under move is required (solving with classic pours is impossible or at least 3 moves longer) at a reasonable rate (≥ 1 in 120 candidates);
2. the five spike levels, played through, do not feel different from sand-only levels (the agent judges from solver data: the share of slide-under moves in the shortest solutions; a manual playtest judges the feel).

## Materials
A unit's material follows from its colour id, so the 4-bit packing and every existing level stay as they are.

| Colour ids | Material | Density rank | Behaviour |
|---|---|---|---|
| 1–10 | sand | heaviest | stacks in the order it lands; a flip reverses it |
| 11–12 | oil | lightest liquid | floats on everything |
| 13–14 | water | heavier liquid | floats on sand, sinks under oil |

## Settling
After every change, a glass settles: **sand units at the bottom, in their order; liquids above them, heavier liquids lower; units of the same density keep their order** (stable). Consequences:
- sand poured onto liquid sinks through it to the sand below;
- water poured onto oil slides under the oil;
- after a flip the sand order reverses and the liquids float back up in density order (a flip never moves liquids).

## Pour legality
The top run (same colour on top) leaves the source; it is legal when the target has room and, **after settling, the run lands on an empty floor or on a unit of its own colour**. This keeps the classic rule for sand-only boards (landing spot = the top) and adds the slide-under move: water can join water that sits under a layer of oil.

## Flip legality
Flippable, and the settled result differs from the current glass.

## Win
Every glass is empty or full of one colour (one colour implies one material).

## Implementation plan (Core first, tests first)
1. `Materials` (Core): material and density rank per colour id; `Settle(units)`.
2. `SandBoard`: Pour and Flip settle; `CanPour` uses the landing rule; `CanFlip` compares settled results. Sand-only boards behave exactly as before (the 30 shipped levels and their stored solutions must still pass).
3. `SandSolver`: the same rules on packed codes.
4. Generator: `LiquidColors`, `RequireSlideUnder` (solve again with a "classic" rule set where a pour must land on top; reject if that is not ≥ 3 moves longer or impossible).
5. Five spike levels in a separate catalog section after L30, behind the DEV panel, not in the main progression.
6. View: liquids drawn without grain, glossy, with a surface that stays level when the glass tilts (shader: per-layer material flag in the colour alpha).

## Out of scope
Sieve neck, solutions, burner, cold (content roadmap in GDD §13).

## Result (2026-11-27)
| Lab | Colours (liquids) | Min | Classic rules | Slide-unders in the shortest solution | Candidates tried |
|---|---|---|---|---|---|
| 1 | 3 (water, oil) | 8 | impossible | 2 / 8 | 1 |
| 2 | 4 (water, oil) | 10 | impossible | 1 / 10 | 5 |
| 3 | 4 (2 waters, oil) | 10 | impossible | 2 / 10 | 1 |
| 4 | 5 (water, oil), a wet glass, 1 flip | 14 | impossible | 2 / 14 | 1 |
| 5 | 6 (2 waters, oil), a wet glass, 2 flips | 15 | impossible | 2 / 15 | 1 |

- **Kill criterion 1 is not met.** With one buffer glass, the first candidate usually needs the slide-under move: classic rules cannot solve any of the five. The first version of rows 4–5 (two buffer glasses, four liquids) found nothing valid in 1,440 candidates, but mostly because those boards were unsolvable or out of range (only 39 were solvable without the slide), so that was a too-tight row, not the mechanic.
- **The move is a minority move**, 1–2 of 8–15 moves, which is what a hook should be: it unlocks the board, the rest is familiar sorting.
- **Criterion 2 needs a player:** the lab levels are in the build behind DEV > "Lab: density levels". The agent's own check was visual only (the water grows under the oil while the oil floats up; liquids draw glossy, grain-free, and keep a level surface when tilted).
- **Recommendation:** keep the mechanic as the first content chapter after L30 if the playtest agrees; otherwise remove the lab catalog and the DEV entry (D20 keeps that cheap).

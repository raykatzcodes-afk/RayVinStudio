# Old Town lanes combined with the new physics

- **Branch:** `feature/old-town-and-onboarding`, from `main` plus `codex/old-town-heights`.
- **What changed:** the repaired lanes, the bonus roof jump and the clearer collector now sit on the Base ride. F3 goes straight to Old Town
  in the editor and in playtest builds. The guide for new teammates is included.
- **The one conflict:** `OldTownRoutes.AddBranches`. One side lifts buried street coins, the other adds the bonus jump. Both are kept.

## Automatic rides, layouts 11, 23 and 42
| Route | Before | Now |
|---|---|---|
| Street | 0 of 3 | 3 of 3, in 84 to 100 s of 130 s |
| Canal | 0 of 3 | 0 of 3 |
| Roofs | 0 of 3 | 0 of 3 |

This replaces the route results in `2026-12-31-old-town-on-physics.md`.

## Still broken
- **Side lanes:** the rider gets stuck about 6 m into many blocks and often again near the end. Likely cause, not proven: the street's own
  edge (`module.Main.Left` and `Right`) is built along the whole block, with no opening where a lane crosses it.
- **Roof gap:** 2.7 m at most now, but the rider reaches it at about 1 m/s or less after the climb and falls. It needs a gentler climb or a flat run-up.
- **`RoadIsNeverTooSteepOrTooNarrow`:** slope 0.89 against 0.73, a Glider layout, Rooftops block.
- **`EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute`:** seed 0, the roof is 0.15 m lower than expected.

## Not checked
Riding the town by hand, enemies and boosters during the route rides, the bonus roof jump, new screenshots, and upgrades, BMX or Moonboard here.

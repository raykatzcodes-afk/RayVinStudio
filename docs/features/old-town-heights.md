# Feature map: Old Town Heights

Feature: depth-two Old Town Heights district

Files:
- `GravityDebt/Assets/Scripts/World/Biomes/BiomeCatalog.cs` and `BiomeCatalog.Places.cs`
- `GravityDebt/Assets/Scripts/World/LayoutPlanner.cs` and `OldTownRoutes.cs`
- `GravityDebt/Assets/Scripts/World/DistrictGenerator.cs` and `OldTownStagecraft.cs`
- `GravityDebt/Assets/Scripts/Hazards/HazardDirector.cs` and `OldTownCollector.cs`
- `GravityDebt/Assets/Tests/World/OldTownRoutesTests.cs`
- `GravityDebt/Assets/Tests/Hazards/OldTownCollectorTests.cs`

How to reach it: start a run in Bellwater Commons and continue to depth two. The collector is populated by `HazardDirector` only for this district.

Working looks like:
- The street remains continuous from spawn to exit.
- On long blocks, a roof line and a lower canal line rise off the street and reconnect at both ends.
- Branch blocks retain at least 4 m of clear street. Roof and canal decks stay level until their full width clears the street edge; open lane ends have no parapet, and the canal drops only outside the street.
- The street gap limit derives from `min(0.58 s × 5.5 m/s, 0.96 s × 13 m/s) × 0.85`. The main roof gap is at most 2.7 m; a separate longer roof spur carries the optional coin jump.
- The district has a gate to ride through, a moving cart, a swinging bell, washing, a rocking drawbridge, and distinct warm roof and cool canal lights.
- The collector follows the rider, flashes before its locked lunge, can be avoided with a jump, and can be defeated with three grind passes.

Tests added (not executed: the single EditMode attempt timed out during Unity licensing initialization):
- `OldTownRoutesTests.OldTownAlwaysFollowsBellwaterAtDepthTwo`
- `OldTownRoutesTests.EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute`
- `OldTownRoutesTests.AllMainAndRoofGapsFitBothSkaterJumpBenchmarks`
- `OldTownRoutesTests.EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute` checks clear width, open lane starts, no in-street ramps/drops, and slope limits.
- `OldTownCollectorTests.AttackWarningLeavesTimeToChooseAnEscape`
- `OldTownCollectorTests.JumpAndGrindAreBothExplicitWaysToReadTheEncounter`
- `PassAndBoostTests.LiftAcceptsGravityAndKeepsTheCurrentDefault`

Proof requested: five moving chase-camera screenshots in `GravityDebt/Builds/heights-proof` (street, roof, canal, collector warning, collector defeated). None were captured because Unity batch mode stopped before tests or build. No Unity log is kept in this branch.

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
- The street gap limit derives from `min(0.58 s × 5.5 m/s, 0.96 s × 13 m/s) × 0.85`. The roof gap is optional and derives from the current envelope.
- The district has a gate to ride through, a moving cart, a swinging bell, washing, a rocking drawbridge, and distinct warm roof and cool canal lights.
- The collector follows the rider, flashes before its locked lunge, can be avoided with a jump, and can be defeated with three grind passes.

Tests added (not yet executed because Unity batch mode could not initialize its licensing service):
- `OldTownRoutesTests.OldTownAlwaysFollowsBellwaterAtDepthTwo`
- `OldTownRoutesTests.EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute`
- `OldTownRoutesTests.AllMainAndRoofGapsFitBothSkaterJumpBenchmarks`
- `OldTownCollectorTests.AttackWarningLeavesTimeToChooseAnEscape`
- `OldTownCollectorTests.JumpAndGrindAreBothExplicitWaysToReadTheEncounter`
- `PassAndBoostTests.LiftAcceptsGravityAndKeepsTheCurrentDefault`

Proof requested: five moving chase-camera screenshots in `GravityDebt/Builds/heights-proof` (street, roof, canal, collector warning, collector defeated). None were captured because Unity batch mode stopped before tests or build. No Unity log is kept in this branch.

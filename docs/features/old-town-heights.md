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
- The roof line has a gap derived from the two jump-time benchmarks and a higher coin line.
- The district has a gate to ride through, a moving cart, a swinging bell, washing, a rocking drawbridge, and distinct warm roof and cool canal lights.
- The collector follows the rider, flashes before its locked lunge, can be avoided with a jump, and can be defeated with three grind passes.

Tests:
- `OldTownRoutesTests.OldTownAlwaysFollowsBellwaterAtDepthTwo`
- `OldTownRoutesTests.EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute`
- `OldTownRoutesTests.AllMainAndRoofGapsFitBothSkaterJumpBenchmarks`
- `OldTownCollectorTests.AttackWarningLeavesTimeToChooseAnEscape`
- `OldTownCollectorTests.JumpAndGrindAreBothExplicitWaysToReadTheEncounter`

Proof requested: five moving chase-camera screenshots in `GravityDebt/Builds/heights-proof` (street, roof, canal, collector warning, collector defeated). None were captured: Unity batch mode stopped before tests or build because it could not initialize its licensing service. No Unity log is kept in this branch.

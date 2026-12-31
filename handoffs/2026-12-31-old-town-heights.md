# Handoff: Old Town Heights, 2026-12-31

From / to: map agent / integration and playtest worker
Branch and commit: `codex/old-town-heights`, code commit `0455903` (base `c124542`, tag `playtest-v5`). Handoff and proof artifacts are in the following local commit.

What changed, in 3 lines:
- Depth two is Old Town Heights after Bellwater Commons; at least two separate long blocks get roof/canal branches that return to the safe street at each end.
- The roof sits about 3.2 m above the street, the canal about 2.6 m below it; roof coins and a jump-sized gap add risk/reward. The town has moving and ride-through landmarks plus roof/canal accent lights.
- A separate floating debt collector chases the rider, warns before its lunge, and can be defeated with three grind passes.

Files touched:
- World: `BiomeCatalog.cs`, `BiomeCatalog.Places.cs`, `LayoutPlanner.cs`, `DistrictGenerator.cs`, `OldTownRoutes.cs`, `OldTownStagecraft.cs` and Unity metadata.
- Hazards: `HazardDirector.cs`, `OldTownCollector.cs` and Unity metadata.
- Tests: `BiomeCatalogTests.cs`, `OldTownRoutesTests.cs`, `OldTownCollectorTests.cs` and Unity metadata.
- Notes: `docs/features/old-town-heights.md` and `GravityDebt/Builds/heights-proof/REPORT.md`.

Proof (tests run, clip or screenshots):
- `git diff --check` passed.
- Requested Unity tests were started twice but did not execute. Unity batch mode could not connect to its licensing service and exited before tests. No test result XML was produced.
- No player build or playtest happened; the five requested chase-camera screenshots are missing. See the proof report.

Numbers changed (old -> new): no Board/Core feel defaults changed. The roof gap is computed as `0.72 s × 13 m/s × 0.68` (6.36 m before the module-length cap); the tests compare it and all generated gaps against both 0.96 s and 0.72 s at 13 m/s.

Not done or not checked:
- The complete EditMode/PlayMode suites, player build, actual route reachability in physics, camera framing, and encounter timing remain unverified in a running game.
- The guide's verify-feature checker PASS/FAIL/BLOCKED exercise was not run; no checker invocation was available in this worktree.
- Screenshots must be captured from the new build after Unity licensing works.

What the next agent needs to know:
- Resume on `codex/old-town-heights` in `.worktrees/maps`. No push, PR, or merge was done.
- Run `OldTownRoutesTests`, `OldTownCollectorTests`, the complete EditMode and PlayMode suites, then build and ride depth two. The game currently force-picks the city biome at depth two, so `BiomeCatalogTests.RunsNeverRepeatAPlaceOrAStyleInARow` has a specific Old Town exception.
- Confirm the city planner always produces at least one route branch for the full seed/tier matrix and that roof/canal joins are physically rideable. Adjust the branch selection if the test reveals no long gentle block.
- Capture the five requested moving chase-camera frames under `GravityDebt/Builds/heights-proof` and update the proof report.

What Ray should feel for when playing: a street that stays easy to read, then a roof ramp and lower canal peel away and return. Roof coins should make the gap feel worth the extra height. The collector's lamp should be readable before its lunge; jumping should evade it and repeated grinds should finish the encounter.

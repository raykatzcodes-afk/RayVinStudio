# Handoff: Old Town Heights, 2026-12-31

From / to: map agent / integration and playtest worker
Branch and commit: `codex/old-town-heights`, based on `playtest-v5`; follow-up implementation at `43e2ad9` (documentation update follows).

What changed, in 3 lines:
- Depth two is Old Town Heights after Bellwater Commons; at least two separate long blocks get roof/canal branches that return to the safe street at each end.
- The roof sits about 3.2 m above the street, the canal about 2.6 m below it. Ordinary street gaps target 2.71 m max; the optional roof gap derives from the current envelope.
- The collector chases at 4 m/s, warns for 1.2 s, strikes at 7 m/s, and can be defeated with three grind passes.

Files touched:
- World: `BiomeCatalog.cs`, `BiomeCatalog.Places.cs`, `LayoutPlanner.cs`, `Planner.Recipes.cs`, `DistrictGenerator.cs`, `OldTownRoutes.cs`, `OldTownStagecraft.cs` and Unity metadata.
- Hazards: `HazardDirector.cs`, `OldTownCollector.cs`, `BoosterLogic.cs` and Unity metadata.
- Tests: `BiomeCatalogTests.cs`, `OldTownRoutesTests.cs`, `OldTownCollectorTests.cs`, `PassAndBoostTests.cs` and Unity metadata.
- Notes: `docs/features/old-town-heights.md`, `docs/physics/realistic-base-impact.md`, `GravityDebt/Builds/heights-proof/REPORT.md`.

Proof (tests run, clip or screenshots):
- `git diff --check` passed.
- Unity tests have not run for this follow-up. Batch attempts failed to initialize Unity licensing before executing tests. No test result XML or player build exists.
- No ride-through or chase-camera screenshots were captured. The public branch history is scrubbed of diagnostic logs and machine-specific text.

Numbers changed (old -> new): base planning envelope 0.58 s, 0.36 m, 5.5 m/s; current envelope 0.96 s, 1.30 m, 13 m/s. Safe ordinary street gap is `min(0.58×5.5, 0.96×13)×0.85 = 2.71 m`. Optional roof gap is `0.96×13×0.68 = 8.49 m`, capped to 8% of block length. Low ledges cap at 0.27 m. Booster lift accepts gravity with 9.81 m/s² default. No Board/Core values changed.

Not done or not checked:
- The complete EditMode/PlayMode suites, player build, actual route reachability in physics, camera framing, and encounter timing remain unverified in a running game.
- The guide's verify-feature checker PASS/FAIL/BLOCKED exercise was not run; no checker invocation was available in this worktree.
- Screenshots must be captured from the new build after Unity licensing works. Do not merge the in-progress `feature/crisp-physics` branch.

What the next agent needs to know:
- Resume on `codex/old-town-heights` in `.worktrees/maps`. Commits `43e2ad9` and the handoff update are local only. No push, PR, or merge was done because the required test, build, and ride-through proof is missing.
- Run `OldTownRoutesTests`, `OldTownCollectorTests`, `PassAndBoostTests`, and the complete EditMode/PlayMode suites; then build and ride depth two. Confirm all ordinary gaps are at most 2.71 m, roof gaps remain optional, and route joins work in physics.
- `BiomeCatalogTests.RunsNeverRepeatAPlaceOrAStyleInARow` has an Old Town exception because depth two force-picks this city biome.
- Capture the five requested moving chase-camera frames under `GravityDebt/Builds/heights-proof` and update the proof report.

Other districts, rails, enemies, timers, boosters, and score goals needing later review are listed in `docs/physics/realistic-base-impact.md`; they were not changed.

When both briefs are proven, push the sanitized branch and open a PR into `main`. Do not merge or push before the tests, build, and ride-through proof are available.

What Ray should feel for when playing: a readable street, ramped roof and canal routes, an optional high gap with a coin reward, and a collector whose warning leaves time to react.

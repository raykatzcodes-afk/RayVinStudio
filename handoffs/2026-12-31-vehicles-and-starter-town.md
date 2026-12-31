# Handoff: BMX, Moonboard and Bellwater Commons, 2026-12-31

From / to: engine agent / everyone
Branch and commit: `feature/gravity-debt-prototype`, the merge of `codex/medieval-starter-town` (2b91fab)

What changed:
- Every run starts in Bellwater Commons, with its six named landmarks beside the track.
- The menu has a Rider button: Skater, BMX, Moonboard. Same controls, own look, handling and trick names.
- The separate `BmxVisual` and `MoonboardVisual` were rebuilt inside the board system, so pops, leans, falls and grinds work for them.

Files touched: `Scripts/Board` (`BoardModel.Rides`, `BoardVisual.Bike`, `RideNames` are new), `Scripts/Core`, `Scripts/Run`, `Scripts/UI`,
`Scripts/App`, `Scripts/World` (`StarterTownMap`, `BiomeCatalog`, `BiomeDresser`, `Kits`), tests.

Proof: 43 World, 324 Board/Run/Hazards and 12 play tests pass. The v5 build starts without errors. Screenshots taken while riding are in
`GravityDebt/Builds/v5-proof` (not in git). They come from the game running in the editor; `menu.png` is from the build.

Numbers changed: PopSpeed, GravityScale and FallGravity are untouched. The branch brought per-class handling with it, in `RiderController.ApplyStats`:
- BMX: top speed x1.04, pop x1.12, air control x1.12, spin x1.08, bail tolerance +4 degrees
- Moonboard: top speed x1.08, turning x1.1, air control x1.16, spin x1.12, hovers at least 0.72 m up

Measured on flat ground with one quick flick: BMX pop 1.69 m, Moonboard 1.35 m.

Not done or not checked:
- Nobody has played either vehicle by hand. Rocket, hover and glider parts on them, and snow or sand districts, were not looked at.
- The Rider choice goes back to Skater when the game restarts.
- Boosters were not measured for the new vehicles.

What the next agent needs to know:
- `TrickResult.Name` is always the skate name, because scoring and challenges read it. Print `Shown`.
- Because BMX pops higher than the skateboard, size gaps for the Skater.
- `LowQualityDrawsLess` now tests each biome on its own course style.

What Ray should feel for when playing: is the BMX jump too high, is the Moonboard too floaty, and do the landmarks stand out?

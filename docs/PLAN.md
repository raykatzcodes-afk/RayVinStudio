# The plan, in segments

**Draft of 2026-12-31. Ray decides the order and the owners.** Until a segment has an owner, no agent starts it.

## How it works
- One segment = one owner, one branch, one pull request.
- Segments marked "side by side" touch different folders, so two people can work at the same time.
- Status: Open, Building, Proving, Needs Ray, Merged.
- Only change your own row. Ray changes the order and the owners.

| # | Segment | Folders | Owner | Status | Needs first |
|---|---|---|---|---|---|
| 1 | Lock the physics | Board | Ray | Needs Ray: ride it and say "locked" | |
| 2 | Make Old Town Heights rideable | World, `OldTownCollector.cs` | Ray's agents | Building: the street works, the roof and canal routes don't | |
| 3 | Fit the other districts to the ride | World | not assigned | Open | 1, 2 |
| 4 | Fit enemies and boosters to the ride | Hazards | not assigned | Open | 1 |
| 5 | Fit score goals and trick timing | Run | not assigned | Open | 1 |
| 6 | Screens that don't feel like a phone game | UI | not assigned | Open | |
| 7 | Tune the BMX and the Moonboard | Board | not assigned | Open | 1 |

**Side by side:** 4, 5, 6 and 7 touch different folders. 2 and 3 both change World, so they go one after the other.
**Good first segment for someone new:** 6. It waits for nothing and stays in one folder.

## What done looks like
**1. Lock the physics.** Ray has ridden the test park and said so. Numbers in `GravityDebt/DESIGN.md`, "The base ride".

**2. Old Town Heights.** Street, roofs and canal can each be finished: `OldTownRideTests` and all World tests pass. What is wrong today: `handoffs/2026-12-31-old-town-combined.md`.

**3. Other districts.** A skateboard can clear every gap on the main line. A flat ollie covers about 3.2 m; aim for 2.7 m. Longer gaps are optional lines. Rails and ledges that are too high get a ramp or a lower line. Routes can be finished in time.

**4. Enemies and boosters.** Every attack can be dodged at 5.5 m/s. Near misses count at that speed (today they need 6 m/s). Booster speeds make sense next to it. Leave `OldTownCollector.cs` to segment 2.

**5. Score and timing.** A decent player reaches each district's goal in time. `BalanceTests` updated on purpose, with the old and new numbers in the handoff note.

**6. Screens.** Menus, HUD and upgrade cards look like a PC and console game. Works with gamepad, keyboard and mouse. Readable while riding. Ray approves pictures before the last pass.

**7. BMX and Moonboard.** Each feels different from the skateboard through a `RideModifier`, with a strength and a cost. The base numbers stay as they are.

Background numbers for 3, 4 and 5: `docs/physics/realistic-base-impact.md`.

# Physics base (v6)

- **From / to:** game agent / planning session, map agent, Ray
- **Branch and commit:** `feature/crisp-physics`, the commit that adds this note. Local only, not pushed.
- **What changed:**
  1. The ride is a realistic base plus modifiers. The v5 numbers are kept as Arcade.
  2. Pops come from a push of the legs, turns from leaning, and input is read right before physics.
  3. New test park and F1 tuning panel, in development builds only.
- **Files touched:** `Scripts/Board`, `Scripts/App`, `Scripts/Core` (RidePace, GameEvents), `Scripts/UI/SynthAudio.cs`, `Editor/ProjectSetup.cs`,
  `Tests/Board`, `Tests/App`, `DESIGN.md`. Nothing in `Scripts/World` or `Scripts/Hazards`.
- **Proof:** 379 logic tests and 17 play tests pass. The 43 World tests ran just before the last quarter pipe fix, which only touched
  `Scripts/Board`. `Builds/v6` starts with no errors in its log. Pictures taken while riding: `Builds/v6-proof` (not in git).

## Numbers changed
Measured by play tests in the editor on the same code as v6, not inside the built exe.

| | v5 (Arcade) | Target | v6 (Base) |
|---|---|---|---|
| Ollie height | 1.356 m | 0.36-0.38 m | 0.378 m |
| Ollie air time, from the flick | 0.959 s | 0.58-0.60 s | 0.583 s |
| Fall | 12.97 m/s2 | 10.5-11 | 10.49 |
| Pushing settles at | 12.48 m/s | about 5.5 | 5.52 m/s |
| Physics steps a second | 50 | 60 or more | 120 |
| Board tail moves after the flick, worst | 25 ms | none set | 8 ms |
| Push shows after, worst | 42 ms | none set | 25 ms |
| Brake shows after, worst | 42 ms | none set | 42 ms |
| Steering shows after, worst | 25 ms | none set | 42 ms (slower) |
| Body at half its lean after | 176 ms | none set | 67 ms |
| Ollie rise seen in the picture | 0.134 m | none set | 0.292 m |

The 0.583 s includes the 0.1 s leg push. Fall is 0.01 under the range. Braking, turning, friction, carving, landing tolerance, pumping and
camera have no published reference: those are our own choices for Ray to judge.

## What no longer fits the base
Worked out from the numbers in the code, not ridden.
- **Gaps:** districts use 1.6 to 4.5 m on a skateboard. A flat ollie at 5.5 m/s covers about 3 m, so deep districts need lips, drops or speed.
- **Rails and ledges:** 0.45 to 0.65 m high. The ollie plus rail snap reaches about 0.6 m, so the highest are out of reach.
- **Time:** routes may be as long as 55% of the time limit at 9 m/s, 594 m in district 1. That is 108 of 120 s at 5.5 m/s.
- **Score goals:** 4000 to 14000, set for 0.96 s of air. Less air fits fewer tricks. Not measured.
- **Boosters:** `BoosterLogic.cs` uses `Gravity = 9.81` and a 13 m/s floor. **Request to the map agent:** use the ride's own fall, 10.5 m/s2.
- **Enemies:** timed for faster riding. Not measured.

## Tests that changed, and why
- `RidePhysicsTests`: trick timings and height limits, because the old ones assumed a 1.36 m jump. The late trick check looks for the Shove-it
  that a left flick gives in the air.
- `RiderClassTests`: limits for the lower pops. `FeelMeasureTests`: now holds Base in range and Arcade at its old values.

## Not done or not checked
- Not ridden by hand. The panel's sliders were tested through code, not dragged with a mouse.
- Manuals and pumping have no test in the park. BMX (0.46 m pop) and Moonboard (0.37 m) work as modifiers and are untuned.
- Wheels still climb small ledges without an ollie. Sound still starts muted (M).

## What the next agent needs to know
- Add a `RideModifier`; never write to `Base`. F1's Copy values gives "name: old -> new" lines.
- Tests run in scratch copies, never in the open project.

## What Ray should feel for
Physics are locked only when Ray has ridden v6 and says so. Does the pop feel instant? Do turns have weight without feeling late?
Is 5.5 m/s fast enough? Do landings feel heavy?

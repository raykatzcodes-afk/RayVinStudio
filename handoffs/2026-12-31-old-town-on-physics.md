# Old Town Heights on the Base ride: what works and what blocks it

- **From / to:** game agent / planning session, then the map agent
- **Branch:** `test/old-town-on-physics` = `feature/crisp-physics` + `codex/old-town-heights`. Local only.
- **Verdict: not passable yet.** The street, roof and canal routes all fail. The collector works.

## Results
- Logic tests: 384 of 386 pass. The 2 failures are the ramp slopes below.
- Play tests: 19 of 28 pass. The 9 failures are the new route rides: three routes, three seeds each.
- `Builds/v7-test` builds without errors and ran 15 s without a window, with no errors in its log.

| Route | Finished? | Seeds 11, 23, 42 |
|---|---|---|
| Street | **No** | Blocked where the lanes split off and where they rejoin, in every branch block. |
| Roofs | **No** | Falls at the roof gap and runs out of lives. |
| Canal | **No** | Same places as the street. |
| Collector | **Yes** | Beaten by 3 separate grinds in 9.2 s. Gives one warning, then knocks down anyone standing still. Tested in the test park, not in the town. |

An automatic rider with a simulated gamepad follows the middle of each route at 5.5 m/s, enemies off. When stuck it notes the place and is put
6 m further on. It doesn't look for a way around walls. Skipping the blocks, the canal took 85 to 106 s of the 130 s limit, so the length looks
fine. Street times (110 s to over 170 s) include time spent pressed against walls, so they say little.

## The lane problem
`OldTownRoutes.Branch` starts both lanes at the middle of the street (centre 0 at z 0), each half as wide as the street, with 0.75 m
parapets. They need 32% of the block to move aside. Until then the roof ramp and the parapets of both lanes stand in the street. The canal
floor also dips under the street, which covers it. The same happens in mirror image where they rejoin.

Over 64 more seeds, **207 of 207 branch blocks** leave less than 3 m of open street. The narrowest point is 0.8 to 1.8 m.

z is metres from the start of the block. Entry is the block's position in the district.

| Seed | Block | Entry (x, y, z), yaw | Length | Street half width in / mid / out | Under 3 m open, first to last z | Narrowest | Roof gap |
|---|---|---|---|---|---|---|---|
| 11 | 2 Street | (0.0, -0.8, 62.3), 0 | 46.0 | 6.0 / 6.0 / 6.0 | 1.5 to 44.5 | 1.4 m at z 43.5 | 3.68 m at z 19.8 |
| 11 | 6 Rooftops | (-53.5, -5.1, 152.3), -90 | 71.6 | 6.0 / 6.0 / 6.0 | 2 to 69.5 | 1.4 m at z 4.5 | 5.73 m at z 30.8 |
| 11 | 8 Street | (-163.6, -6.8, 152.3), -90 | 44.8 | 6.0 / 6.0 / 6.0 | 1.5 to 43.5 | 1.4 m at z 42.0 | 3.59 m at z 19.3 |
| 11 | 11 RailGarden | (-214.7, -10.5, 230.0), 18 | 50.0 | 5.6 / 8.1 / 6.2 | 1.5 to 48.5 | 1.5 m at z 3.0 | 4.00 m at z 21.5 |
| 11 | 12 BridgeSpan | (-192.6, -11.9, 274.4), 15 | 69.0 | 6.2 / 3.5 / 5.5 | 2 to 67 | 0.8 m at z 65.5 | 5.52 m at z 29.7 |
| 23 | 2 RailGarden | (-4.6, -1.7, 61.1), 5 | 50.0 | 5.0 / 7.0 / 5.8 | 1.5 to 48.5 | 1.3 m at z 2.5 | 4.00 m at z 21.5 |
| 23 | 11 Rooftops | (60.9, -9.3, 332.4), 91 | 71.0 | 6.0 / 6.0 / 6.0 | 2 to 68.5 | 1.4 m at z 4.0 | 5.68 m at z 30.5 |
| 42 | 6 BridgeSpan | (13.6, -3.1, 168.0), 90 | 67.2 | 5.7 / 4.4 / 5.6 | 2 to 65 | 0.9 m at z 63.5 | 5.37 m at z 28.9 |
| 42 | 7 Rooftops | (80.8, -3.9, 168.0), 90 | 71.0 | 5.6 / 6.9 / 5.9 | 2 to 68.5 | 1.6 m at z 4.0 | 5.68 m at z 30.5 |
| 42 | 12 Battlement | (276.6, -7.6, 236.8), -1 | 62.7 | 5.1 / 3.7 / 5.5 | 1.5 to 60.5 | 0.9 m at z 3.0 | 5.01 m at z 26.9 |

The range is the first and last narrow spot; the middle of the block opens up again. Lane shape in seed 11, block 2:

| z | Roof centre / half width / height over street | Canal centre / half width / height | Widest open street |
|---|---|---|---|
| 0 | 0.0 / 3.0 / 0.00 | 0.0 / 3.0 / 0.00 | 6.0 m |
| 2 | not listed | not listed | 1.7 m |
| 4 | +1.9 / 3.3 / +0.58 | -1.9 / 3.3 / -0.48 | 3.0 m |
| 8 | +5.8 / 3.8 / +1.81 | -5.8 / 3.8 / -1.48 | 7.3 m |
| 12 | +9.3 / 4.3 / +2.91 | -9.3 / 4.3 / -2.38 | 10.4 m |
| 16 | +10.3 / 4.4 / +3.20 | -10.3 / 4.4 / -2.62 | 11.2 m |

On a 6 m street the lanes never fully leave it: at full offset the lane's inner edge is at 5.9 m, 0.1 m inside the street, and its parapet with it.

## What a passable layout needs
Measured limits are marked; the rest are my suggestions.
1. At least 3 m, better 4 m, of street with nothing on it from end to end, in a line that bends gently.
2. Lanes that leave through an opening in the street's edge. Widen the street before the split, or give the split its own wider block.
3. No parapet, ramp or drop until the lane is wholly outside the street, at the split and at the rejoin. Offset at least street half width
   + lane half width + 0.7 m of parapet; today it is 0.9 x (street half + 5.4).
4. No street floor over the canal, and no canal wall sticking up through the street.
5. Roof gap: 3.6 to 5.7 m today. A flat ollie at 5.5 m/s covers about 3.2 m (measured 0.58 s of air). For a route everyone can finish use
   2.7 m or less, the map's own street limit, or add a way around the gap and keep the long jump as a bonus.
6. Ramps: steepest parts reach 38 to 49 degrees on the Street, Rooftops, RailGarden and Battlement roofs in these seeds. The limit in
   `LayoutPlanner.MaxSlope` is 0.72, about 36 degrees. The Base ride has to climb 3.2 m from 5.5 m/s, so gentler is better.
7. The pass mark: `OldTownRideTests` for street, roofs and canal goes green with no skipped blocks, and all World tests pass.

## Fixed here, one commit each
- Added the missing scenery kit for the town.
- District 3 is now chosen knowing district 2 was Old Town, so two city districts don't follow each other. Later random draws are unchanged.
- The props and collector no longer log errors when built in edit mode.
- A collector test allows for rounding.
- **Boosters used 9.81; they now use the ride's own fall, 10.5 on the Base.** `IRider` gained `FallAcceleration`.
- One grind counted as all three passes within 3 physics steps. Now one grind is one pass.
- Street coins buried by the new lanes are lifted above them.

## Still broken
- The lanes and the roof gap, above.
- 2 World tests: `RoadIsNeverTooSteepOrTooNarrow` (slope 0.737) and `EveryStreetRoofAndCanalBranchReconnectsToTheExitRoute` (0.744), both
  against 0.73. Lowering the roof broke the map's own roof height test, so I undid that.
- The collector looks like a plain dark shape, and no warning lamp could be seen in the picture taken during its warning.
- In the canal, the drawbridge lies across the lane; the gate's pillar comes between the camera and the rider.

## Not checked
- Nobody has ridden it by hand. Enemies and boosters were off during the route rides. The collector was not tried inside the town, where it
  flies in a straight line and may pass through houses. Upgrades, BMX and Moonboard were not tried here.
- `Builds/v7-test` opens in the test park. F2 goes to the game; Old Town is district 2. Pictures and ride log: `Builds/v7-test/proof` (not in git).

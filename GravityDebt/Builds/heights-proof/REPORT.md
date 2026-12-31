# Old Town Heights proof report

Old Town’s street, roof, and canal lanes were redesigned on `codex/old-town-heights`. The required `test/old-town-on-physics` merge is pending review because that branch also imports the broad `feature/crisp-physics` engine changes.

Changed: the street keeps at least 4 m clear; lane ends are open, decks remain level while they overlap the street, and roof/canal ramps begin after the lanes clear the street edge. The main roof gap is at most 2.7 m; a separate elevated lane carries the longer coin jump. The gate pillars and drawbridge sit outside the riding lines. The collector has a distinct hooded silhouette and a bright warning beacon.

Try: ride the street to depth two, look up for the roof ramps, compare the roof gap and coin line with the canal route, then jump the collector lunge or defeat it with three grind passes.

One targeted EditMode test attempt was made on `f2bc9ba`; Unity timed out after 74.85 seconds waiting for licensing and refused the license-client channel before tests executed. No test XML, player build, or screenshots were produced. Stopped after the failed attempt as requested. Run and prove the route tests after the physics branch is available. See [the physics inventory](../../../docs/physics/realistic-base-impact.md) for other systems needing review.

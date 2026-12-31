# Old Town Heights proof report

The original Old Town Heights work and realistic physics follow-up are committed locally on `codex/old-town-heights` (`43e2ad9`, followed by the handoff/report update).

Changed: Old Town Heights follows Bellwater at depth two. Street gaps now cap at 2.71 m for the 0.58 s / 5.5 m/s base ollie; roof and canal routes use ramps, and the roof gap remains optional. The collector and booster lift were updated for the new base assumptions. The stagecraft and tests select only modules marked with the Old Town branches.

Try: ride the street to depth two, look up for the roof ramps, compare the roof gap and coin line with the canal route, then jump the collector lunge or defeat it with three grind passes.

Unity EditMode tests, a player build, and the requested ride-through remain unverified because batch attempts could not initialize Unity licensing. There is no test result XML and no screenshots. No Unity logs are included in this public branch. Run the tests, build the player, then capture street, roof, canal, collector-warning, and collector-defeated frames from the moving chase camera here. See [the physics inventory](../../../docs/physics/realistic-base-impact.md) for other systems needing review.

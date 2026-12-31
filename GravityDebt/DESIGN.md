# Gravity Debt (working title)

An original skating roguelite. You owe gravity. Each run crosses procedurally built districts of a city whose
upper floors have come loose; tricks pay the debt down, and upgrades take your board from the street into the air.

- **Loop:** ride a district, reach the score goal and the exit gate before time runs out, pick 1 of 3 upgrades, go deeper.
  Eight districts, then victory. Bails cost health; at zero the run ends. Coins buy small permanent unlocks.
- **Board tiers:** Skateboard, Rocketboard, Hoverboard, Glider. Tier-ups are guaranteed offers after depths 2, 4 and 6.
- **Controls (gamepad):** left stick steers/leans; right stick down then up pops, and the flick direction picks the flip;
  A push, B brake, triggers grab, bumpers spin, X boost (Rocketboard+), hold Y in air to glide (Glider).
  Keyboard: WASD, Space hold/release to pop, arrow keys to flick, Q/E spin, Shift boost, F glide, M sound on/off (starts off).
- **Physics:** our own model. Momentum first: carving keeps speed, pumping transitions gains it, pop height depends on
  flick timing, and landings are judged on board angle against the surface and travel direction.
- **Look:** untextured low-poly shapes, dusk colours, floating masonry. All names, levels, art and audio are our own;
  nothing is taken from another game.

## Code rules
- `Core` holds contracts. Board, World, Run and UI reference only Core, and `App` wires them together.
- Everything is built from code at runtime: no hand-made scenes or prefabs yet.
- Logic that can be pure C# is pure C#, with EditMode tests.

## Second pass
- **Controls, gamepad:** right stick is the board: down then flick up = ollie, and the angle of the flick picks the trick; up then flick
  down = nollie versions. Left stick steers on the ground and spins the body in the air. A pushes with the right foot, X with the
  left, B brakes (with steering: powerslide). LT / RT grab with the left / right hand, stick picks the grab. Slight right
  stick up or down while rolling = nose manual / manual. RB boost (dash in the air with AirDash), LB glide, Y reset to the last
  safe spot, Start pause.
- **Controls, keyboard:** A/D steer and air spin, W push, S brake, Space hold and release pops, arrows pick the flick, C/V grab,
  Shift boost, F glide, R reset, M sound, Esc pause.
- **Trick rule:** a trick entered correctly must land. Flip speed adapts to the air time left, so a flip never fails because the pop was small.
- **Biomes:** 40+ original places in broad natural and fantastic themes, chosen per district, never repeated within a run. Snow turns the
  board into a snowboard and sand into a sandboard. No names, creatures or art from other games.
- **Hazards:** enemies to dodge, near misses pay, boosters to ride through. `Hazards` references only Core and fills the Spots in LevelInfo.
- **Shop:** banked coins buy permanent upgrades and board looks from the main menu.
- **Starter world:** Bellwater Commons is the guaranteed first district, with a north road gate, college green, market, mill,
  common, and river steps placed along the first ride. The rest of the route opens into the existing biome world. See
  `STARTER_TOWN_MAP.md` for its top-down area overlay and landmark order.
- **Rider classes:** the menu cycles between Skater, BMX and Moonboard. All share the controls, physics and rider figure; `BoardModel.Rides`
  builds the bike and the Moonboard, and `BoardVisual.Bike` poses the rider on the bike. A flip whips the bike's frame and a shove-it spins
  its bars. `TrickResult.Name` is always the skate name, which scoring and challenges read; `Shown` is the class's own name for the screen.

## Art direction (replaces "Look" above)
Chunky, hand-made low-poly fantasy in our own designs, in the spirit of early-2000s 3D games in general.
- **Shading:** hard facets everywhere. No shared normals, no smooth spheres or capsules, 5 to 8 sided limbs, trunks and barrels.
  Small colour differences from facet to facet (vertex colour or a few tints), no photo textures.
- **Light:** bright by default: clear blue sky, warm sun, crisp shadows, light haze only far away. Moody biomes are the exception.
- **Shapes:** oversized hands, boots and heads; slightly crooked buildings; stone blocks, timber beams, thatch, barrels, leafy
  clumps, spiky grass tufts, little rock pyramids on the ground.
- **Camera:** optional wide skate-video lens feel (wide field of view, close and low).
- **Ours only:** no characters, armour sets, creatures, buildings, places, logos, fonts or names from RuneScape, RuneSkate or any
  other game or video. The skater is our own: a gravity debtor in a patched long coat, scarf, big boots and goggles.

## Records, challenges and board identities
- Bests are saved across runs. Base score and combo-adjusted score are always shown apart.
- Each district has two or three short challenges that name a behaviour (a new trick family, a grind into an air trick, a clean streak).
- Deck shapes ride differently, with a strength and a cost: they are choices, not upgrades. Colours and patterns stay cosmetic.
- The end screen lists the best line trick by trick.
- Later: racing a ghost of your last run.

## Graphics overhaul
- **Renderer:** URP, set up by `Assets/Editor/LookSetup.cs`. Every lit surface uses `Assets/Look/Facet.shader`, which draws stone blocks, planks,
  cobbles, grass, grain and shingles from world position (`_Pattern`, `_Scale`, `_Strength`). `CameraLook` holds lens and colour.
- **Near, middle, far:** something worth looking at within 3 m of the rider at all times, a continuous wall of scenery 3 to 15 m from the
  track, and a skyline behind it. Never more than a third of the screen as bare floor.
- **Judged while riding:** screenshots from the chase camera in motion, across many biomes, not from the start.
- **Original:** own skater, buildings, creatures, places and signs. Nothing recreated from another game or video.

## Falling, rails and ollies
- Landing help defaults to Standard. Landing sideways, holding a grab into the ground, starting a flip too late to catch or losing balance bails. Relaxed forgives most of it.
- Grinds round off the corners of a rail and carry on over joints. The board keeps the side it started on, and leaving a slide turns it back the way it came.
- An ollie reaches the same height above the slope at any speed: the extra falling gravity starts only once the board drops faster than the slope it left.

## The base ride
- `BasePhysics.Real()` ("Base") is what everything builds on: 0.38 m and 0.58 s ollies, a fall of 10.5 m/s2, pushing to 5.5 m/s, 120 physics
  steps a second. `BasePhysics.Arcade()` keeps the v5 numbers.
- Upgrades, surfaces, vehicles and worlds never edit the base. They add a `RideModifier` on top of it.
- `BasePhysicsTests` and `FeelMeasureTests` fail when the base drifts. Change the base and those ranges together, on purpose.
- Build with `-playtest` for a development build that opens in the test park. F1 is the tuning panel, F2 switches park and game.

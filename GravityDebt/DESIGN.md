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

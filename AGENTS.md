# Gravity Debt: rules for every agent

An original skating roguelite in Unity. The Unity project is the `GravityDebt/` folder. Script paths below start at `GravityDebt/Assets/`.
New here? Read `docs/HANDOFF.md` once. Before each job read `GravityDebt/DESIGN.md`, your segment in `docs/PLAN.md` and the newest files in `handoffs/`.

## Before you start
- Do one segment from `docs/PLAN.md`, and only if its owner is your person. Not assigned? Ask your person first.
- Work on your own branch, in your own worktree, from fresh `origin/main`. Never two agents in one folder.
- Say which files you will touch. Stay inside your segment's folders.

## Where things live
| Folder | What it does | May reference |
|---|---|---|
| `Scripts/Core` | Shared contracts, events, stats, settings | nothing |
| `Scripts/Board` | The ride: physics, input, tricks, camera, rider look | Core |
| `Scripts/World` | Districts, routes, biomes, scenery, sky | Core |
| `Scripts/Hazards` | Enemies and boosters | Core |
| `Scripts/Run` | Score, combos, upgrades, challenges, shop, saves | Core |
| `Scripts/UI` | HUD, menus, all sound | Core |
| `Scripts/App` | Builds the game and connects the others | all of them |
| `Editor` | Project setup and builds | App |
| `Tests/<same name>` | Tests for each folder | |

The compiler enforces this. Two modules talk through `Core/Contracts.cs` and `Core/GameEvents.cs`, never directly.

## Ask before you touch
- `Scripts/Core` and `Scripts/App`: every module depends on them.
- `Scripts/Board/BasePhysics.cs`, `BoardTuning.cs` and `Scripts/Core/BoardStats.cs`: the ride. Change how something rides with a `RideModifier`, never by editing the base.
- `ProjectSettings/`, `Packages/`, `Assets/Look/*.asset`, `Assets/*.asset`: Unity rewrites some of these by itself. Commit them only when the change is on purpose.

## Never
- Edit `Assets/Scenes/Main.unity` by hand. It holds one object; the game is built from code. `ProjectSetup.Run` makes it.
- Commit `Library/`, `Logs/`, `Builds/`, `UserSettings/`, `.csproj` or `.sln` files.
- Add, move or delete anything in `Assets/` without its `.meta` file.
- Loosen a test or a limit to make it pass. Fix the cause, or report it.
- Rename an upgrade, biome or challenge id. Saves and lookups use them.
- Copy names, art, levels, sounds, code or data from another game. Everything here is our own.
- Force-push, or push straight to `main`. Push a branch or open a pull request only when your person says so. This repo is public.

## Code style
- C#, 4 spaces, small files. Use `partial` classes when one grows (`RiderController.Air.cs`).
- Put logic in plain C# classes with EditMode tests. Keep MonoBehaviours thin.
- Metres, seconds, degrees. Same seed, same result: use the seeded random of your module, not `UnityEngine.Random`, for anything that affects play.
- Unsubscribe from `GameEvents` in `OnDisable` or `OnDestroy`.

## Before you say done
1. EditMode and PlayMode tests ran. Give the totals, and name every failure. The commands are in `docs/HANDOFF.md`.
2. You ran the game or a test that rides it. A build that compiles is not proof.
3. For anything visible: 3 screenshots taken while riding.
4. A note in `handoffs/<date>-<topic>.md` with the branch, what changed, proof, numbers changed, and what you did not check.
5. Your segment's status in `docs/PLAN.md` is updated.

If you could not run Unity, say "not tested". Never write that something works when you have not seen it work.

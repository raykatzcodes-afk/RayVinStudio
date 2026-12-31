# Welcome to Gravity Debt

This gets you from nothing to your first piece of work. Your agents follow [`AGENTS.md`](../AGENTS.md); Claude Code and Codex load it by themselves when they start in this repo.

**The game:** a skating roguelite. You owe a gravity debt and skate through 8 districts to pay it. Score tricks to open each exit, pick 1 of 3 upgrades, and grow the skateboard into a rocketboard, a hoverboard and a glider.

**Where it stands (2026-12-31):**
- `main` has the new, realistic ride. Ray still has to ride it and lock it.
- **District 2, Old Town Heights:** the street can be finished. The roof and canal side routes can't yet.
- The work is about to be split into segments: [`docs/PLAN.md`](PLAN.md). Agree with Ray which one is yours before an agent starts.

## 1. Set up the game
1. Accept the invitation to the GitHub repo, from the email or at https://github.com/raykatzcodes-afk/RayVinStudio/invitations. You need it to push branches.
2. Install Git, [Git LFS](https://git-lfs.com) and Unity Hub. Then run:
   ```powershell
   git lfs install
   git clone https://github.com/raykatzcodes-afk/RayVinStudio.git $HOME\Projects\RayVinStudio
   ```
3. In Unity Hub choose **Add project from disk** and pick the **`GravityDebt`** folder inside the clone. Use Unity **6000.7.1f1** exactly.
4. Open `Assets/Scenes/Main.unity` and press Play. The scene looks empty until then: the game builds itself from code.

In the editor, **F2** switches between the game and the test park, **F3** goes straight to Old Town, and **F1** opens the tuning panel. Sound starts off; **M** turns it on. All controls are under "Second pass" in `GravityDebt/DESIGN.md`.

## 2. How the game works
`GameApp` starts everything and passes messages. One run goes like this:

1. **World** builds a district from a seed: route, rails, coins, scenery.
2. **Hazards** puts enemies and boosters in the free spots World left.
3. **Board** moves the rider and reports tricks and bails.
4. **Run** turns tricks into score and combos, opens the exit, and offers upgrades.
5. **UI** shows it and makes all the sound.

These modules don't know each other. They meet in `Core`: `Contracts.cs` (what each offers) and `GameEvents.cs` (what just happened).

**The ride** is one set of base numbers, `BasePhysics.Real()`. Upgrades, snow, sand, the BMX and the Moonboard are each a `RideModifier` on top. Nobody edits the base to change one of them.

## 3. Where to change things
Paths start at `GravityDebt/Assets/Scripts/`.

| I want to change | Look in |
|---|---|
| How a board or vehicle rides | `Board/RideModifiers.cs` |
| Tricks and how a flick is read | `Board/Tricks.cs`, `Board/FlickRecognizer.cs` |
| How the rider and board look | `Board/RiderFigure.cs`, `Board/BoardModel.cs`, `Board/BoardVisual.cs` |
| The camera | `Board/ChaseCamera.cs`, `App/CameraLook.cs` |
| Pieces of a route | `World/Planner.Recipes.cs` (what), `World/ModuleShaper.cs` (shape) |
| Places, colours, weather | `World/Biomes/BiomeCatalog.Places.cs`, `World/Scenery/Kits.cs` |
| Old Town Heights | `World/OldTownRoutes.cs`, `World/OldTownStagecraft.cs` |
| Enemies and boosters | `Hazards/Logic/HazardCatalog.cs`, then the `*Brains.cs` files beside it |
| Upgrades | `Run/UpgradeCatalog.cs` |
| Score goals and time limits | `Run/DepthRules.cs` |
| Challenges and the shop | `Run/ChallengeCatalog.cs`, `Run/Shop.cs`, `Run/BoardLooks.cs` |
| Menus and HUD | `UI/GameUi.cs`, `UI/Hud.cs`, `UI/UiFactory.cs` |
| Sound | `UI/SynthAudio.cs`, `UI/SynthClips.cs` |

## 4. File types

| File | What it is | Agents |
|---|---|---|
| `.cs` | All game code and content | Yes, this is where the work happens |
| `.md` | Design, plan, handoffs | Yes |
| `.shader` | The one shader, `Look/Facet.shader` | Only when the segment is about the look |
| `.asmdef` | Which module may use which | Ask first |
| `.meta` | Unity's id for a file | Never edit. Commit it with its file |
| `.asset`, `.mat` | Unity settings and the material | Not by hand. Commit only on purpose |
| `.unity` | The start scene, one object | Never by hand |
| `ProjectSettings/`, `Packages/` | Unity version, input, packages | Ask first |
| `Library/`, `Logs/`, `Builds/` | Made by Unity, not in git | Never commit |

New `.cs` files get their `.meta` when Unity next opens the project or runs the tests. Commit both.

## 5. Design documents, in reading order
1. `GravityDebt/DESIGN.md`: the design. Later sections replace earlier ones, so read to the end.
2. `docs/PLAN.md`: the segments, who owns them, and what done means.
3. `handoffs/`: what each agent changed, proved and left open. Newest first.
4. `docs/physics/realistic-base-impact.md`: what the new ride breaks elsewhere, with numbers.
5. `GravityDebt/STARTER_TOWN_MAP.md` and `docs/features/old-town-heights.md`: districts 1 and 2.

## 6. Run the tests
In PowerShell, from the repo folder. Close Unity first if this folder is open in it. The first run in a new folder is slow, because Unity imports everything.

```powershell
$v = ((Get-Content GravityDebt\ProjectSettings\ProjectVersion.txt)[0] -split ' ')[1]
$unity = "C:\Program Files\Unity\Hub\Editor\$v\Editor\Unity.exe"
foreach ($mode in 'EditMode','PlayMode') {
  $a = "-batchmode -projectPath `"$PWD\GravityDebt`" -runTests -testPlatform $mode -testResults `"$PWD\GravityDebt\Logs\$mode.xml`" -logFile `"$PWD\GravityDebt\Logs\$mode.log`""
  if ($mode -eq 'EditMode') { $a += ' -nographics' }
  Start-Process $unity $a -Wait
  $r = ([xml](Get-Content "GravityDebt\Logs\$mode.xml")).'test-run'
  "$mode total $($r.total) passed $($r.passed) failed $($r.failed)"
}
```

EditMode checks the logic. PlayMode rides the real game. Both together took 19 minutes in a new folder, 14 of them PlayMode.
The run can leave a `routes.txt` and a changed `Packages/packages-lock.json` behind. Don't commit those.

**Some tests fail already**, all because of Old Town Heights: 2 of 386 EditMode tests (a steep ramp, a roof slightly too low) and 6 of 28 PlayMode tests (its roof and canal rides). Anything else that fails is new.

No results file? Read the end of the `.log` beside it. The usual causes are Unity being open on the same folder, or Unity not being signed in.

## 7. Run several agents in REKIH

### Get the version with the overseer
The installer on the Releases page (0.1.0) is older than the overseer. Use the code instead:

```powershell
git clone https://github.com/raykatzcodes-afk/REKIH.git $HOME\REKIH
cd $HOME\REKIH
npm install
npm run setup
npm start
```

Already have a clone? Run `git pull`, `npm install`, then `npm run setup -- --no-shortcut`.

### One agent, one folder
Two agents in one folder overwrite each other, and Unity opens a folder only once. Give each agent its own worktree. From the repo folder:

```powershell
git fetch
git worktree add ..\RayVinStudio-screens -b feature/screens origin/main
```

Open a REKIH terminal tab in that folder, name the tab after the segment, and start `claude` or `codex` there. Each worktree gets its own Unity `Library` folder, which takes disk space and a slow first import.

### Start the overseer
In one more REKIH tab:

```
rekih claude
```

`rekih qwen` uses a local model instead, which costs no Claude usage but needs a strong PC. Then, inside the overseer:

```
/track ~/Projects/RayVinStudio-screens
/focus RayVinStudio-screens
/goal HUD and menus ready for Ray to look at
/step rebuild the upgrade cards
```

| Command | What you get |
|---|---|
| `/next` | What to do next, and why |
| `/projects` | Branch, changes and agents for every folder you track |
| `/todo`, `/done 1` | Your list |
| `/standup` | What got done, what is stuck |
| `/look` | A fresh look now |

It rings when an agent waits for you. It only watches: it never gives an agent work or changes the project. You do that in the agent's own tab.

### Get more out of the agents
- **Two or three at once is plenty.** Every one needs your answers, and each Unity test run is heavy. Run one test run at a time.
- **Split by folder.** Screens and enemies can go side by side. Two World jobs can't.
- **One segment per conversation.** Start a fresh one for the next segment. The handoff note carries over what matters, and long conversations use more of your limit.
- **Ask for proof.** Test totals and screenshots, not "it works".
- **The overseer with Claude uses your Claude limit too.** Quit it with `/quit` when you stop watching.

### Paste this to start an agent
```
Read AGENTS.md, then GravityDebt/DESIGN.md, docs/PLAN.md and the newest notes in handoffs/.
You own segment <number>: <name>. Work only in <folders>, on this branch.
First tell me in a few lines what you will change, which files, and how you will prove it. Wait for my OK.
Then build it, run the EditMode and PlayMode tests, and write the handoff note.
Commit on this branch. Don't push or open a pull request until I say so.
```

## 8. Hand work back
1. Agent finished: read its handoff note, then play it yourself.
2. Tell it to push the branch and open a pull request into `main`.
3. Ray reviews and merges. Nobody pushes straight to `main`, and nobody force-pushes.
4. Start the next segment from fresh `origin/main`.

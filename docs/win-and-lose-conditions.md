# Win and Lose Conditions

How a round ends in the gameplay scene (`AudienceFullAgencyJoyStickControl`).
The logic is in `Assets/Scripts/GenerateLevel.cs`.

There is no timer. Nothing ends the round because time ran out.

## Win

The player wins by collecting `cubesToWin` green cubes. The default is **5**.

- At the start of a round, `GenerateLevel` places `cubesToScatter` green cubes (`CubePoints`) on
  open dungeon floor, or `cubesToWin` if that is higher. The default for both is **5**.
- Touching a scattered cube collects it. The remaining count drops by 1.
- A collected cube pops: its colliders turn off at once, it grows to 140%, then shrinks to
  nothing over `collectPopSeconds` (default **0.2**), and is removed.
- When the remaining count reaches 0, the game loads the `You Win` scene after the last cube's
  pop finishes.
- Green cubes that the dungeon places by itself (from `InteractCube.asset`) are removed as soon
  as they appear. They never score and cannot be collected.

Each green cube is drawn at the same scale as the room, like the red spheres. The HUD shows a
top-right row of green diamonds, one per cube placed. Each diamond fills in when its cube is
collected. The text does not show a count.

The cubes go only into the rooms that exist when the dungeon finishes loading (the first
`roomsToLoadAtStart` rooms), at least 6 tiles away from the boat's start point.

If the open floor is too small for all the cubes, the game logs a warning
(`Only N of M cubes fit on the open floor.`) and the win target is the number that did fit.
Extra cubes beyond `cubesToWin` do not matter; the round ends at the target.
When placing is done, the Console shows
`[GenerateLevel] Scattered N cubes, N red spheres, N rocks.`

## Lose

The player loses when their lives reach 0.

- The boat starts with `maxLives` lives. The default is **5**.
- Touching a red sphere (`SphereEnemy`) costs 1 life.
- A failed quiz vote at a quiz door costs 1 life too. See `quiz-door-voting.md`. It has no hit
  cooldown, and it plays the same flash, burst, and heart pop.
- After a hit, further hits are ignored for `enemyHitCooldown` seconds (default **1**). This stops
  one long contact from costing several lives.
- Each counted hit gives feedback: the boat flashes red for `hitFlashSeconds` (default **0.3**), a
  short red burst appears where the boat touched the sphere, the lost heart pops, and
  `enemyHitSound` plays if a clip is set. Hits ignored by the cooldown give no feedback.
- At 0 lives, the game loads the `You Lose` scene.
- Rocks (`SM_Rocks`) are harmless. They are solid obstacles only.

The HUD shows a top-left row of red hearts, one per life. A lost heart is faded. The text does
not show a count.

### Where the red spheres come from

- `GenerateLevel` places exactly `enemiesToScatter` red spheres (default **8**) on open floor, in
  the same rooms as the cubes. It uses the prefab set in `enemyPrefab` (`SphereEnemy`).
- Red spheres rest on the floor, stay in place, and are scaled by their room like the dungeon's
  own placements.
- The dungeon also places red spheres at random (`InteractCube.asset` rolls every floor tile).
  Those are removed as soon as they appear, as long as `enemyPrefab` is set. Rooms that load
  later therefore have no cubes or red spheres.
- If `enemyPrefab` is empty, `GenerateLevel` places none and the dungeon's random spheres stay.

`SphereEnemy` also has a `SceneChange` script. Its scene name is empty, so touching a sphere
does not load a scene by itself. Only the lives rule applies.

## What does not end the round

- **Falling off the map.** If the boat drops `fallResetDepth` below the dungeon, it is placed back
  at its spawn point. There is no life cost.
- **Rocks.** Hitting a rock does nothing to lives or score.
- **Vote effects.** Timed boosts and slowdowns from polls (`BoatVoteEffect`) do not change lives
  or the win count.
- **Quiz doors.** Opening a quiz door by a correct vote does not change the win count. It gives
  back 1 life, capped at `maxLives` (`GenerateLevel.QuizPassed()`). A failed vote costs 1 life.

## Which boat scripts handle hits

- `BoatControllerKB.cs` (keyboard boat, Boat2)
- `BoatController.cs`
- `BoatControlJoyStick.cs`

On a collision, each script calls `GenerateLevel.Collect()` for a green cube or
`GenerateLevel.EnemyHit()` for a red sphere. `QuizDoor` calls `GenerateLevel.QuizFailed()` or `GenerateLevel.QuizPassed()`. A boat without one of these scripts cannot collect
cubes or lose lives.

Only an **enabled** controller reports hits. Boat2 carries all three scripts but only
`BoatControllerKB` is enabled, so only it counts. Unity sends collision events to disabled
scripts as well, so each script checks `enabled` first.

## Required scene setup

`GenerateLevel` is on the `GameManager` object, together with `StreamerBotListener`,
`StreamerBotMovement`, and `ActivateAllDisplays`. `GameManager` must be active.

If it is inactive, `GenerateLevel` never runs: no cubes or red spheres are placed, lives are not
set, and `Collect()` and `EnemyHit()` ignore every hit. Chat votes and quiz doors also stop,
because `StreamerBotListener` is off.

## After the round

Both end scenes use `EndScreenUI`:

| Scene | Result | Play Again | Main Menu |
|---|---|---|---|
| `You Win` | Win | `AudienceFullAgencyJoyStickControl` | `MainMenu` |
| `You Lose` | Lose | `AudienceFullAgencyJoyStickControl` | `MainMenu` |

Both scenes are enabled in Build Settings. `You Lose` must stay enabled for losing to work.

## Tuning

Set these on the `GenerateLevel` component in the Inspector:

| Field | Default | Meaning |
|---|---|---|
| `cubesToScatter` | 5 | Green cubes placed at the start of a round (at least `cubesToWin` are placed) |
| `cubesToWin` | 5 | Green cubes to collect to win; also the number of HUD diamonds |
| `collectPopSeconds` | 0.2 | Length of the pop when a cube is collected |
| `enemyPrefab` | `SphereEnemy` | Red sphere prefab; when set, the dungeon's random red spheres are removed |
| `enemiesToScatter` | 8 | Red spheres placed at the start of a round |
| `maxLives` | 5 | Lives at the start of a round |
| `enemyHitCooldown` | 1 | Seconds before another red-sphere hit can cost a life |
| `enemyHitSound` | empty | Sound on a counted hit. Empty means silent |
| `hitBurstMaterial` | `Enemy` (red) | Material for the burst at the contact point |
| `hitFlashColor`, `hitFlashSeconds` | red, 0.3 | Boat flash colour and length |
| `loop` | 30 | Number of rocks scattered (loop + 1) |
| `heartSprite` | `Assets/UI/HUD/HeartIcon.png` | Icon for one life (top-left) |
| `diamondSprite` | `Assets/UI/HUD/CubeDiamondIcon.png` | Icon for one green cube (top-right) |
| `iconSize`, `iconSpacing`, `iconMargin` | 80, 12, 24 | Size, gap, and edge offset of the HUD icons, measured at 1080 pixels tall. The HUD scales with the screen height. |
| `faintIconAlpha` | 0.25 | Opacity of lost hearts and uncollected diamonds |
| `showExitButton` | on | Shows the Exit button in the bottom-right corner |
| `exitSceneName` | `MainMenu` | Scene to load on Exit. Empty quits the application (stops Play mode in the Editor) |
| `exitButtonSize` | 150 × 56 | Size of the Exit button, measured at 1080 pixels tall |

## Scenes without a dungeon

The other gameplay scenes (`AudienceFullAgency`, `AudienceFullAgencyWheelJoyStick`) do not use the
dungeon. They scatter rocks and cubes in an open arena. Each cube they spawn counts toward the win.
`GenerateLevel` places no red spheres there, so lives only drop if a scene contains red spheres
some other way.

## Known limits

- Cubes are matched by the name `CubePoints` and red spheres by the name `SphereEnemy`. Renaming
  those prefabs breaks the rules until the code is updated.
- Removing the dungeon's own cubes and red spheres relies on
  `DungeonGenerator.OnInteractableSpawned`, which `MeshBuilder` raises when it places an
  interactable.
- Cubes and red spheres are placed once, when the dungeon first finishes loading. Rooms that load
  later get none.
- The red sphere count is fixed by `enemiesToScatter`. It does not scale with room size, so
  larger layouts feel emptier.

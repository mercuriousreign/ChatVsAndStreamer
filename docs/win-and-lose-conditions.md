# Win and Lose Conditions

This describes how a round in the gameplay scene ends, and what does not end it.
The main logic is in `Assets/Scripts/GenerateLevel.cs`.

## Win

The player wins when every green cube in the level has been collected.

- Each green cube is a rock prefab named `CubePoints`. Spawning one increases the target
  count (`toscore`) by 1.
- A boat collects a cube by touching it. Collected cubes are destroyed and `toscore` drops by 1.
- When `toscore` reaches 0, the game loads the `You Win` scene.

The HUD shows the remaining count as `Green cubes to get is N`.

## Lose

The player loses when their lives reach 0.

- The boat starts with `maxLives` lives (default **5**).
- Touching a rock costs 1 life. A rock is any collider whose object name contains `SM_Rocks`.
- Hits are rate-limited. After a hit, further hits are ignored for `rockHitCooldown` seconds
  (default **1**). This stops one long contact from costing several lives.
- At 0 lives, the game loads the `You Lose` scene.

The HUD shows the remaining lives as `Lives: N`.

Rock hits are handled in these boat scripts:

- `BoatControllerKB.cs` (keyboard boat, Boat2)
- `BoatController.cs`
- `BoatControlJoyStick.cs`

Each one calls `GenerateLevel.RockHit()` on a rock collision and `GenerateLevel.Collect()` on a
cube collision.

## What does not end the game

- **Falling off the map.** If the boat drops `fallResetDepth` below the dungeon, it is placed
  back at its spawn point. There is no life cost.
- **Vote effects.** Timed boosts and slowdowns from polls (`BoatVoteEffect`) do not change lives
  or the win count.
- **Quiz doors.** Opening a quiz door does not change lives or the win count.

## After the round

Both end scenes use the same screen (`EndScreenUI`):

| Scene | Result | Play Again | Main Menu |
|---|---|---|---|
| `You Win` | Win | `AudienceFullAgencyJoyStickControl` | `MainMenu` |
| `You Lose` | Lose | `AudienceFullAgencyJoyStickControl` | `MainMenu` |

Both scenes are enabled in Build Settings. Losing requires `You Lose` to be enabled there.

## Tuning

These values are set on the `GenerateLevel` component in the Inspector:

| Field | Default | Meaning |
|---|---|---|
| `maxLives` | 5 | Lives at the start of a round |
| `rockHitCooldown` | 1 | Seconds before another rock hit can cost a life |
| `toscore` | (set at spawn) | Remaining green cubes; not edited by hand |

## Known limits

- Only the three boat scripts listed above handle rock and cube collisions. A boat without one
  of them will not collect cubes or lose lives.
- Rocks are matched by name (`SM_Rocks`) and cubes by name (`CubePoints`). Renaming those
  prefabs breaks the rules until the code is updated.

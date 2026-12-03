# Boat Handling

How the keyboard boat (`BoatControllerKB`, on Boat2) moves in `AudienceFullAgencyJoyStickControl`.
Chat adds to these controls. See `chat-control.md`.

## Streamer controls

| Key | Action |
|---|---|
| `W` / `S` | Drive forward and back |
| `A` / `D` | Turn, and push sideways |
| `Space` | Engine power on or off |
| `Shift` | Boost: more thrust and a higher top speed |
| `C` | Chat control on or off |

## Physics

- The boat is locked upright (`lockUpright`): X and Z rotation are frozen, so bumps cannot flip
  it.
- Thrust is applied in `FixedUpdate`, with a top speed (`maxSpeed`), a top turn rate
  (`maxTurnSpeed`), and sideways grip (`lateralGrip`) that stops drifting.
- Water drag (`waterDrag`) and turn damping (`turnDamping`) stop the boat smoothly when input is
  released.
- The hull colliders get a zero-friction material (`slipperyHull`, on by default). The boat slides
  along rocks and edges instead of catching on them.
- Physics pushes the boat out of a collider it overlaps at no more than `maxDepenetrationSpeed`,
  so a room or door that appears on top of it cannot fling it away.
- At the edge of the open water the boat slides along the edge. See `map-boundaries.md`.

## Tuning

Fields on `BoatControllerKB`:

| Field | Default | Meaning |
|---|---|---|
| `maxaccel` | 40 | Forward and back thrust |
| `maxturn` | 25 | Turning torque |
| `maxstrafe` | 30 | Sideways thrust from `A` / `D` |
| `maxSpeed` | 16 | Top horizontal speed |
| `maxTurnSpeed` | 2.2 | Top turn rate, in radians per second |
| `boostMultiplier` | 2 | Thrust multiplier while `Shift` is held |
| `boostSpeedMultiplier` | 1.6 | Top-speed multiplier while `Shift` is held |
| `slipperyHull` | on | Zero-friction hull colliders |
| `maxDepenetrationSpeed` | 5 | Top push-out speed from overlapping colliders |

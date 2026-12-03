# Map Boundaries

How the boat is kept on the generated dungeon in `AudienceFullAgencyJoyStickControl`.
The logic is in `Assets/Scripts/GenerateLevel.cs` (`FixedUpdate`, `IsOverOpenFloor`).

## Invisible fence

When `keepBoatOnMap` is on (default), every physics step checks whether the boat is over open
floor in a loaded room.

- **Open floor** means a ground tile (map value `0` or below) in a room that is generated and
  active.
- If the boat is over open floor, that position is saved as the last safe spot.
- If it is not, the boat is moved back to the last safe spot (keeping its height) and its
  sideways speed is set to 0. It feels like driving into a wall.

This blocks:

- Driving through a room exit into a room that has not loaded yet.
- Driving back into a room that was destroyed behind the boat (`destroyFarBackRooms`).
- Leaving the map anywhere else there is no ground tile.

Wall and structure tiles are not open floor, so the fence also stops the boat at them, in
addition to their colliders.

## Fall reset

If the boat still ends up `fallResetDepth` (default **30**) below the dungeon, it is placed back
at its start point with no speed. The last safe spot is reset to the start point too.

## Tuning

Set these on the `GenerateLevel` component in the Inspector:

| Field | Default | Meaning |
|---|---|---|
| `keepBoatOnMap` | on | Turns the invisible fence on or off |
| `fallResetDepth` | 30 | How far below the dungeon the boat must fall before it is reset |

## Known limits

- The check uses the boat's center, so the hull can overhang the edge slightly before the fence
  acts.
- Tiles are matched by rounding the boat's position to the nearest tile, and also to the tile
  below it. Near edges the fence can act up to about one tile early or late.
- Only the dungeon scene uses the fence. Scenes without a dungeon do not run it.

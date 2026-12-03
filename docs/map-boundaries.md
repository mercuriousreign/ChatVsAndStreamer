# Map Boundaries

How the boat is kept on the generated dungeon in `AudienceFullAgencyJoyStickControl`.
The logic is in `Assets/Scripts/GenerateLevel.cs` (`FixedUpdate`, `IsOverOpenFloor`).

## Invisible fence

When `keepBoatOnMap` is on (default), every physics step checks whether the boat is over open
floor in a loaded room.

- **Open floor** means a ground tile (map value `0` or below) in a room that is generated and
  active.
- If the boat is over open floor, that position is saved as the last safe spot.
- If it is not, the fence tries to keep only the X part of the move, then only the Z part. The
  one that stays over open floor is kept, the blocked direction loses its speed, and the boat
  slides along the edge. Holding forward at an angle into an edge slides the boat along it.
- In a corner, where neither part is open floor, the boat is moved back to the last safe spot
  (keeping its height) and its sideways speed is set to 0.

This blocks:

- Driving through a room exit into a room that has not loaded yet.
- Driving back into a room that was destroyed behind the boat (`destroyFarBackRooms`).
- Leaving the map anywhere else there is no ground tile.

Wall and structure tiles are not open floor, so the fence also stops the boat at them, in
addition to their colliders.

## Fall reset

Every `groundedSampleSeconds` (default **0.5**) the game checks for static floor just under the
boat and remembers the last few spots where it found some (about 2 seconds of history).

The boat is recovered when any of these is true:

- It drops `fallRecoverDrop` (default **6**) below the height where it last had floor under it.
- It ends up `fallResetDepth` (default **30**) below the dungeon.
- It rises `launchRecoverHeight` (default **15**) above that height, for example when physics
  throws it.
- Its position or speed is invalid (NaN).

Recovery puts the boat, with no speed, at the first of these that has static floor under it now:

1. One of the remembered spots, oldest first, so it is not put straight back at the hole.
2. The open tile nearest the boat in any loaded room.
3. The start point.

The floor is checked again at recovery time, because the room a spot was in may have been hidden
since (`hidePredecesors` hides the start room once the boat moves on). The Console logs
`Boat fell through the floor`, `Boat was thrown into the air`, or `Boat had an invalid position`
each time, with the spot it was moved to.

The camera rides on the boat, so a boat that falls or is thrown away shows only the sky color (a
plain blue screen) until it is recovered.

The shoreline tiles of the water (`Example_GroundBrush` transition tiles) have mesh colliders
(`applyMeshColliderToTransitionTiles`), so there is no gap at the water's edge to fall through.

## Tuning

Set these on the `GenerateLevel` component in the Inspector:

| Field | Default | Meaning |
|---|---|---|
| `keepBoatOnMap` | on | Turns the invisible fence on or off |
| `fallResetDepth` | 30 | How far below the dungeon the boat must fall before it is reset |
| `fallRecoverDrop` | 6 | How far below its last floor height the boat must drop before it is moved back |
| `launchRecoverHeight` | 15 | How far above its last floor height the boat must rise before it is moved back |
| `groundedSampleSeconds` | 0.5 | Seconds between floor checks under the boat |

## Width of the waterways

The water is the ground tiles the dungeon generator makes. Rooms 2 to 4 use
`Shape_Standar.asset`, which sets how open they are:

| Field | Value | Meaning |
|---|---|---|
| `minFloorValue` | 0.4 | Noise below this becomes wall. Lower means fewer walls and more water. |
| `minStructureValue` | 1 | Noise above this becomes a raised structure block. At 1 nothing is above it, so there are no blocks in the water. The generator's default is 0.75. |
| `maxHallwayRadius` | 5 | Passages between water areas get a random radius from 1 up to this value. |

The first and last rooms are round ponds from `Room_Big.asset` and are not affected. The
generator draws the one-tile connection from each room to the next at a fixed width, which these
fields do not change.

## Known limits

- The check uses the boat's center, so the hull can overhang the edge slightly before the fence
  acts.
- Tiles are matched by rounding the boat's position to the nearest tile, and also to the tile
  below it. Near edges the fence can act up to about one tile early or late.
- Only the dungeon scene uses the fence. Scenes without a dungeon do not run it.

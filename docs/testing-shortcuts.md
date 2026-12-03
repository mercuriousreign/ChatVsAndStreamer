# Testing Shortcuts

Helpers for trying the game without driving the whole map. They exist in the Unity Editor and
in development builds only. A release build does not include them.

## Jump to a quiz door

Press `T` in Play mode. `GenerateLevel` moves the boat in front of the nearest closed quiz door,
facing it, with no speed. The quiz starts as soon as the boat is near the door.

- Quiz doors appear `spawnDelaySeconds` after the dungeon loads (`QuizDoorPlacer`, default
  **25**). Before that, `T` logs `No closed quiz door yet` in the Console.
- Only rooms that are loaded have doors, and the first room exit is skipped
  (`skipFirstExits`).
- The boat is put on open floor, on the room side of the door when there is room, or the far side
  if not.

Turn it off with `testShortcuts` on the `GenerateLevel` component. `testDoorDistance` (default
**10**) sets how far from the door the boat is placed.

## Chat commands

Right-click `StreamerBotListener` in Play mode and use the `Test chat: ...` entries. See
`chat-control.md`.

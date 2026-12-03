# Play Starts at Menu (editor toggle)

## What it does

When the toggle is on, pressing **Play** in the Unity Editor starts the game from
`Assets/Scenes/MainMenu.unity`, so the menu appears first. Without it, Play starts whichever
scene is open in the editor, which is usually the gameplay scene.

Standalone builds are not affected. They already start at the first enabled scene in
Build Settings, which is `MainMenu`.

## Where it lives

- Script: `Assets/Editor/PlayFromMenuToggle.cs`
- Menu item: **Tools > Start Play at Menu** (a checkmark shows when it is on)

## Default and per-machine setting

- The toggle is **on** by default.
- The on/off value is stored in Unity's `EditorPrefs` under the key
  `ChatVsAndStreamer.PlayStartsAtMenu`. It is per machine and is not saved in the project.

## Does it ship in the game?

No. The script is in an `Editor` folder. Unity never compiles code from `Editor` folders into a
player build, so the toggle is not in the game.

## How to turn it off

Choose **Tools > Start Play at Menu** to remove the checkmark. Play then starts the scene that
is open in the editor again.

To test the gameplay scene directly:

1. Turn the toggle off.
2. Open `AudienceFullAgencyJoyStickControl.unity`.
3. Press Play.

## How it works

- On editor load and after each script reload, `Apply()` runs.
- When the toggle is on, it sets `EditorSceneManager.playModeStartScene` to `MainMenu.unity`.
- When the toggle is off, it sets `playModeStartScene` to `null`, which restores Unity's default.

## If the menu scene moves or is renamed

Update `MenuScenePath` at the top of `PlayFromMenuToggle.cs`.

## Related

- The `You Lose` scene is not in Build Settings and nothing loads it yet. This is a separate
  issue from this toggle.

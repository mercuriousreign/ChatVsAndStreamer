# Instructions Page

The instructions page is the screen between the main menu and the game. It is built in code by
`Assets/Scripts/MainMenuUI.cs` inside the `MainMenu` scene, with the same colours and helpers as
the menu (`NonVrMenuUI`).

## Flow

1. `MainMenu` shows the menu buttons.
2. **Play** hides the menu and shows the instructions page. It does not load a scene.
3. **Continue** loads the scene in `playScene` (`AudienceFullAgencyJoyStickControl`).
4. **Back** returns to the menu.

**Play Again** on the `You Win` and `You Lose` screens loads the game directly. It skips the
instructions page.

## Layout

- Title and a one-line subtitle at the top.
- Two panels side by side: **Streamer** (teal heading) and **Chat** (amber heading).
- **Back** and **Continue** buttons under the panels.
- The page scales with the screen height (1920 x 1080 reference), like the rest of the menu.

## Editing the text

Select the `MainMenuUI` object in the `MainMenu` scene. In the Inspector, under
**Instructions page**, edit:

| Field | Meaning |
|---|---|
| `streamerInstructions` | Text of the Streamer panel |
| `chatInstructions` | Text of the Chat panel |

The text supports TextMeshPro tags such as `<b>bold</b>`. Use plain ASCII characters, because the
default TextMeshPro font may not include other symbols.

## What the text says

The default text describes what the game does now:

- **Streamer:** the goal (collect 5 cubes), the keyboard controls (`W`/`S`, `A`/`D`, `Space`,
  `Shift`, `C` for chat control), the red-sphere and map-edge rules, and how quiz gates work
  (on-screen quiz, correct answer gives back 1 life up to the max, wrong costs 1).
- **Chat:** the steering commands (`!power`, `!accel`, `!turn`), the `!vote` effects, and the quiz
  vote (`!1` to `!4`, 10 seconds, live poll on screen).

Update the text when behavior changes. See `chat-control.md` and `quiz-door-voting.md` for the
rules the text summarizes.

# Quiz Door Voting

A quiz gate (`QuizDoor`) asks one question. Chat answers by voting.

## Flow

1. The boat reaches the gate. A random saved question appears (`QuizBank`). If none are saved, a
   live `!quiz` message is used.
2. The quiz opens as a full-screen modal: a dimmed backdrop and a centered panel with the
   question, one row per answer, a timer bar, and a status line. The boat is held in place and a
   10 second vote starts.
3. Chat votes with `!1`, `!2`, and so on. This is a live poll: each row has a bar that grows
   toward its share of the votes, with the vote count and percent on the right. The timer bar
   shrinks and turns amber, then red.
4. When the timer ends, the answer with the most votes is locked in. The correct row turns green
   and a result banner pops over the panel:
   - Correct and not tied: green `CORRECT!` banner, the panel pulses, the player gets 1 life back
     (never above `maxLives`), and the door opens.
   - Wrong: red `WRONG!` banner and the panel shakes. The row chat picked turns red.
   - Tied or no votes: red `TIED VOTE` or `NO VOTES` banner and the panel shakes.
   - Every fail costs 1 life, the door stays shut, and the boat is free to move.
5. The modal closes after `successMessageSeconds` or `failMessageSeconds`. After a fail, the gate
   waits `failMessageSeconds` plus `retryCooldownSeconds` before it asks again.

The modal is a screen-space overlay on display 1, so it is not tilted by the camera. Rows are
clickable for the streamer. If the boat leaves the gate area while the vote runs, the modal
closes and the vote is dropped.

## Voting rules

- Each chatter's first vote counts. Later votes from the same name are ignored.
- Votes after the timer are ignored.
- There is no early lock-in. The game cannot see how many chatters are watching, so the vote
  always runs for the full timer.
- The streamer's keys `1` to `9` or a click are one vote, under the name `streamerVoterName`.
- A failed quiz that takes the last life ends the game, like any other life loss.
- A correct answer gives back one life. Lives never go above `maxLives`. When the lives are
  already full, the banner says so and nothing is added.

## Streamer.bot setup

The vote needs the chatter's name so that each person gets one vote. Send one UDP message per
vote to port `11000` in one of these forms:

- `!2 <user>`
- `!answer 2 <user>`

Without a name, every message counts as a separate voter.

## Tuning

Fields on `QuizDoor`:

| Field | Default | Meaning |
|---|---|---|
| `voteSeconds` | `10` | Time chat has to vote. |
| `failMessageSeconds` | `2.5` | How long the fail result stays before the quiz closes. |
| `successMessageSeconds` | `2` | How long the correct result stays before the quiz closes. |
| `retryCooldownSeconds` | `3` | Extra wait before the gate asks again after a fail. |
| `streamerVoterName` | `streamer` | Name used for the streamer's own vote. |

# Quiz Door Voting

A quiz gate (`QuizDoor`) asks one question. Chat answers by voting.

## Flow

1. The boat reaches the gate. A random saved question appears (`QuizBank`). If none are saved, a
   live `!quiz` message is used.
2. The boat is held in place and a 10 second vote starts.
3. Chat votes with `!1`, `!2`, and so on. Each option on screen shows its vote count.
4. When the timer ends, the answer with the most votes is locked in:
   - Correct and not tied: the door opens.
   - Wrong, tied, or no votes: the quiz fails. The player loses 1 life, the door stays shut, and
     the boat is free to move.
5. After a fail, the gate waits `failMessageSeconds` plus `retryCooldownSeconds` before it asks
   again.

## Voting rules

- Each chatter's first vote counts. Later votes from the same name are ignored.
- Votes after the timer are ignored.
- There is no early lock-in. The game cannot see how many chatters are watching, so the vote
  always runs for the full timer.
- The streamer's keys `1` to `9` or a click are one vote, under the name `streamerVoterName`.
- A failed quiz that takes the last life ends the game, like any other life loss.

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
| `failMessageSeconds` | `2.5` | How long the fail message stays before the quiz closes. |
| `retryCooldownSeconds` | `3` | Extra wait before the gate asks again after a fail. |
| `streamerVoterName` | `streamer` | Name used for the streamer's own vote. |

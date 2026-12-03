# Chat Control

Chat steers the boat together with the streamer. Chat commands arrive from Streamer.bot over UDP
port `11000` (`StreamerBotListener`) and are parsed by `StreamerBotMovement`. On the
`AudienceFullAgencyJoyStickControl` scene they drive `BoatControllerKB`, the same boat the streamer
drives with the keyboard.

## Commands

| Command | Effect |
|---|---|
| `!power on` / `!power off` | Switches the boat's engine on or off. It is the same switch as the streamer's `Space` key. |
| `!accel <-1 to 1>` | Forward and back. `1` is full ahead, `-1` is reverse. |
| `!turn <0 to 1>` | Steering. `0.5` is straight, `0` is full left, `1` is full right. |
| `!vote <effect>` | Timed boost or prank. See below. |

`!accel` and `!turn` stay at the last value until chat sends a new one. Set
`chatInputHoldSeconds` on `BoatControllerKB` above `0` to make them fall back to zero after that
many seconds.

## How chat and streamer combine

Streamer keys and chat input are added together for each axis and capped at full speed. Both can
steer at once. The engine switch is shared: `!power off` stops the boat even if the streamer
turned it on with `Space`, and `!power on` starts it. `!accel` and `!turn` have no effect while
the engine is off. `!power` is ignored while chat control is off (`C`) or while an `enginecut`
vote is active.

Messages are cleaned before they are read, so `!Power ON`, extra spaces, and a message wrapped in
quotes all work, and the leading `!` is optional. Numbers accept `0.5` or `0,5`.

The streamer presses `C` to switch chat control on or off. The score text shows
`Chat control: ON (C)` or `OFF`. Shift boost is for the streamer only.

## `!vote` effects

`BoatVoteEffect` runs one effect at a time on the keyboard boat.

| Vote | Time | Effect |
|---|---|---|
| `fullsail` | 20 s | More thrust and a higher top speed. |
| `nimble` | 20 s | Stronger turning and sideways thrust. |
| `anchor` | 20 s | Much less thrust and top speed. |
| `ghost` | 12 s | The boat passes through rocks. |
| `magnet` | 15 s | Pulls green cubes toward the boat. |
| `drunkwheel` | 15 s | Steering is reversed, for keyboard and chat. |
| `enginecut` | 8 s | Power is forced off and cannot be turned on. |
| `crosswind` | 12 s | A steady sideways push. |
| `barrelroll` | instant | The boat spins one full turn. It does not flip, because it is locked upright. |

## Tuning

Fields on `BoatControllerKB`:

| Field | Default | Meaning |
|---|---|---|
| `chatControl` | on | Start state of chat control. The `C` key toggles it. |
| `chatInputHoldSeconds` | `0` | Seconds a chat value is held. `0` holds until the next command. |

The VR boat controllers (`BoatController`, `BoatControlJoyStick`) still receive the same commands
and are unchanged. They are switched off on the keyboard boat. The commands still move the VR
sliders, knob, joystick, and lever; a control that is not assigned is skipped, and chat still
reaches the keyboard boat.

## Testing chat without Streamer.bot

In Play mode, right-click the `StreamerBotListener` component (on `GameManager`) and pick a
`Test chat: ...` entry. Each one feeds a message through the same path as a UDP message. For
example, run `!power on`, then `!accel 1`, and the boat drives with no keys pressed.

To test the real UDP path from a terminal on the same machine:

```text
echo -n "!power on" | nc -u -w1 127.0.0.1 11000
echo -n "!accel 1" | nc -u -w1 127.0.0.1 11000
```

The Console logs each message as `[StreamerBotListener] UDP from ...`. If the port is already in
use, it logs `Could not bind port 11000`. A command that is read but not understood logs a
`[StreamerBotMovement]` warning with the message text, and a `!power` with no active keyboard
boat logs `no active BoatControllerKB found`.

# Race

Drive through the checkpoints of your own course in order. The first three stand on a podium.

## How to play

Build the course with Map Overlay, then switch the mode on under pause > Mods. The mode needs WobblyScript, WobblyScript-Utilities and Map Overlay.

Everybody gets a vehicle at a start place. After "Go!", drive through the checkpoints. A checkpoint only counts when you're in a vehicle. If you're stuck or upside down, get out: you're put into a new vehicle at the last checkpoint. Once the first racer is there, the others have 60 seconds. A race lasts 15 minutes at most.

When the race ends or the host stops it, the vehicle you sit in stays until you get out.

## Building the course

Give the markers these tags in their Change window.

| Tag | Marker | What it is |
|---|---|---|
| `start` | start place | where the racers begin, facing the first checkpoint. Number them from 1 |
| `checkpoint` | box or ring marker | across the road, numbered 1, 2, 3 and so on. Vehicles have to count for it |
| `back` | start place | optional: where a racer comes back to after the checkpoint with the same number |
| `change` | start place | optional: like `back`, and from here on they drive what its value `vehicle` says |
| `podium` | start place | optional: flat ground with about 12 m free in front and behind, facing the camera |
| `flag` | any flag | your own flags. Without any, the mode puts two at each checkpoint |

Start place number 1 has the values of the race:

| Value | Meaning | Without it |
|---|---|---|
| `vehicle` | what everybody drives first, such as `sports_car` | `sports_car` |
| `circuit` | `true`: from the last checkpoint on to the first, which is also the finish | the last checkpoint is the finish |
| `laps` | how many laps of a circuit, a whole number | 1 |

When a `vehicle` value isn't the name of a vehicle, the race doesn't start and the message names the marker and the value. The names are in [WobblyScript's list](https://github.com/Wobbly-CWAN/WobblyScript/blob/main/docs/spawn-ids.md).

## Players without mods

They see the vehicles, the flags and all messages. They don't see the markers.

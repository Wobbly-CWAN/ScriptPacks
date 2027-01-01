# Race

Drive through the checkpoints of your own course in order. The first three stand on a podium.

## What you need

Wobbly Life 1.2 (Steam or PC Game Pass) with [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) 1.2.0 or newer, [WobblyScript-Utilities](https://github.com/Wobbly-CWAN/WobblyScript-Utilities) 0.1.0 or newer and [Map Overlay](https://github.com/Wobbly-CWAN/MapOverlay) 0.4.0 or newer. Only the host needs them, and this pack: players without mods join as usual. To build a course you also need Build Mode 0.4.0 or newer.

## Install by hand

1. Install WobblyScript, WobblyScript-Utilities and Map Overlay first, with CWAN or by hand.
2. Unzip `GameMode-Race-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/race/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.

## Start it

Build a course first, as described below.

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Race and every "Allow Race" box. When everybody is there, pick "Race" as the game mode under pause > Mods. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Race on and tick every "Allow Race" box. Leave to the main menu and load the world again. Then pick "Race" as the game mode under pause > Mods.

## How to play

Everybody gets a vehicle at a start place. After "Go!", drive through the checkpoints. A checkpoint only counts when you're in a vehicle. If you're stuck or upside down, get out: you're put into a new vehicle at the last checkpoint. Once the first racer is there, the others have 60 seconds. A race lasts 15 minutes at most.

When the race ends or the host stops it, the vehicle you sit in stays until you get out.

## Building the course

Give the markers these tags in their Change window.

| Tag | Marker | What it is |
|---|---|---|
| `start` | start place | where the racers begin, facing the first checkpoint. Number them from 1 |
| `checkpoint` | box or ring marker | across the road, numbered 1, 2, 3 and so on. Vehicles have to count for it |
| `back` | start place | where a racer comes back to after the checkpoint with the same number. Without one, they come back to the middle of the checkpoint's bottom side. If that lies below the road, the vehicle appears inside the road, so place a `back` marker on the road there |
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

## What was tested

Test programs moved the players; nobody sat at the controls. The game version was 1.2. On Steam, one PC hosted and a second PC, without our mods but with BepInEx and a small test plugin, joined by IP address over the local network.

- With a joined player, on a course built with Map Overlay: every checkpoint counted, the vehicle changed between a sports car and a police car on the way, and getting out put them back into a vehicle at their last checkpoint, also with the car on its roof. They read the messages, saw the flags and stood on the podium at the end.

Not tested with a joined player: changing to a boat or a plane during a race, and more than two racers.

Joining by IP address was tested. Joining through a Steam lobby, with the Crossplay exe or from PC Game Pass wasn't.

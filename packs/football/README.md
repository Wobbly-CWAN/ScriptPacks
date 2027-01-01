# Football

Red against Blue with a big ball. The first team with five goals wins, and the game ends on a podium. It needs two players or more.

## What you need

Wobbly Life 1.2 (Steam or PC Game Pass) with [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) 1.2.0 or newer and [WobblyScript-Utilities](https://github.com/Wobbly-CWAN/WobblyScript-Utilities) 0.1.0 or newer. Only the host needs them, and this pack: players without mods join as usual.

## Install by hand

1. Install WobblyScript and WobblyScript-Utilities first, with CWAN or by hand.
2. Unzip `GameMode-Football-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/football/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.

## Start it

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Football, tick every "Allow Football" box, and leave the starting game mode on "None". Football needs two players, and others can only join once your world is loaded. When a second player is there, pick "Football" as the game mode under pause > Mods. With [Game Manager](https://github.com/Wobbly-CWAN/ScriptPacks/blob/main/packs/game-manager/README.md) you can pick "Next game" as the starting game mode instead: it waits for the second player. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Football on and tick every "Allow Football" box. Leave to the main menu and load the world again. When a second player has joined in split screen, pick "Football" as the game mode under pause > Mods.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

## How to play

Stand in the middle of a flat, open place, about 30 x 50 m, and look towards one of the goals to be. Then switch the mode on under pause > Mods. Flags mark the goals and the corners.

- The ball drops in from above, at the start and after each goal. Kicking, pushing and carrying it into the goal all count.
- A ball that leaves the field comes back to the middle, and so does one that nobody gets into a goal for 2 minutes.
- A player who joins goes to the smaller team. When the teams differ by two or more, one player changes team at the next kick-off.
- The game ends when only one player is left.

## A pitch of your own

This needs Map Overlay 0.4.0 and Build Mode 0.4.0 or newer.

Place these markers in Build Mode:

| Name | What to place | Needed |
|---|---|---|
| `Match ball` | any marker where the ball drops in, or a loose ball of your own with this name | yes |
| `Red goal`, `Blue goal` | a box marker in each goal, 3 m deep or more and 6 m high, facing the middle | yes |
| `Field` | a box marker around the whole pitch, at least 15 m high | yes |
| `Red start`, `Blue start` | where the teams kick off, one or several of each | yes |
| `Field corner` | one in each corner; each gets a flag | no |
| `Podium` | flat ground with about 12 m free in front and behind, facing the camera | no |

The ball is almost 4 m wide. It counts by its middle, which is 2 m above the ground when it lies still: a goal marker lower than that never counts. The ball is out when it leaves `Field`. The team's number board stands 5 m to the right of its goal marker, as the marker faces.

## Players without mods

Only the host needs WobblyScript. Players without mods see the ball, the flags, the number boards with each team's goals, their team colour, the podium and all messages. They don't see the markers.

## What was tested

Test programs moved the players; nobody sat at the controls. The game version was 1.2. On Steam, one PC hosted and a second PC, without our mods but with BepInEx and a small test plugin, joined by IP address over the local network.

- With a joined player, on the pitch around the host: the joined player pushed the ball into a goal and carried it in, and each goal counted once. A ball held for 2 minutes went back to the middle. A player who respawned or joined late got to their team. Changing to another game mode took the ball, the boards and the team colours away.
- With a joined player, on a pitch built with Map Overlay: five goals on the boards, a ball out of the field, the podium, and the next match.
- On PC Game Pass, on one PC with two split-screen players, with an earlier test version: a match on the pitch around the host, up to the podium.

Joining by IP address was tested. Joining through a Steam lobby, with the Crossplay exe or from PC Game Pass wasn't.

# Roleplaying

A small town. Carry a box from the yellow board to the green one and put it down there for 10 coins, buy a burger for 5 at the red one, or join the police at the blue one. The police earn a coin a minute. The coins belong to this mode and are saved with the world. A player who joins by IP address starts again when they come back.

## What you need

Wobbly Life 1.2 (Steam or PC Game Pass) with [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) 1.2.0 or newer. Only the host needs them, and this pack: players without mods join as usual.

## Install by hand

1. Install WobblyScript first, with CWAN or by hand.
2. Unzip `GameMode-Roleplaying-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/roleplaying/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.

## Start it

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Roleplaying, tick every "Allow Roleplaying" box, and pick "Roleplaying" as the starting game mode. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Roleplaying on and tick every "Allow Roleplaying" box. Leave to the main menu and load the world again. Then pick "Roleplaying" as the game mode under pause > Mods.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

## How to play

Stand on flat ground with about 30 m free ahead and switch the mode on under pause > Mods. It needs WobblyScript. Map Overlay is only needed for a town of your own.

## Your own town

This needs Map Overlay 0.4.0 and Build Mode 0.4.0 or newer.

Place markers with these names in Build Mode. A place you leave out appears in front of the host.

| Marker | What it is |
|---|---|
| `Parcel start` | where the boxes appear |
| `Parcel spot` | where they are delivered |
| `Burger counter` | where burgers are sold |
| `Police desk` | where you join or leave the police |
| `Cell lock` (box or round marker) | with `Cell door`: the door is open while an officer stands here, and while nobody is in the police |
| `Cell door` (a door) | any door Map Overlay can open, such as an Orange Gravity Door |

The board of each place stands 2.5 m to the right of its marker. A cell needs both the lock and the door.

The door shuts when no officer stands on the lock, so somebody who is still inside waits for the next one. When the last officer leaves the police or the game, the door opens.

## Players without mods

They see the boxes, the boards, the game's own doors and fences, and all messages. They don't see markers or Map Overlay's own walls.

## What was tested

Test programs moved the players; nobody sat at the controls. The game version was 1.2. On Steam, one PC hosted and a second PC, without our mods but with BepInEx and a small test plugin, joined by IP address over the local network.

- With a joined player, in a town built with Map Overlay: delivering a box for 10 coins, buying burgers, joining and leaving the police, the cell door in each state, and joining during the game. A player who joined by IP address started again without coins or role, as described above.
- On PC Game Pass, on one PC: the pack loaded. It wasn't played there.

Not tested in the game: the police's coin a minute, what happens with too few coins, whether a friend with a Steam or Epic account keeps coins and role, and playing in the town that appears in front of the host.

Joining by IP address was tested. Joining through a Steam lobby, with the Crossplay exe or from PC Game Pass wasn't.

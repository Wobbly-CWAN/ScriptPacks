# Hide and seek

One player seeks, and whoever is found seeks too. Who is never found gets the most points, and the game ends on a podium. It needs two players or more.

## What you need

Wobbly Life 1.2 (Steam or PC Game Pass) with [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) 1.2.0 or newer and [WobblyScript-Utilities](https://github.com/Wobbly-CWAN/WobblyScript-Utilities) 0.1.0 or newer. Only the host needs them, and this pack: players without mods join as usual.

## Install by hand

1. Install WobblyScript and WobblyScript-Utilities first, with CWAN or by hand.
2. Unzip `GameMode-HideAndSeek-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/hide-and-seek/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.

## Start it

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Hide and seek, tick every "Allow Hide and seek" box, and leave the starting game mode on "None". Hide and seek needs two players, and others can only join once your world is loaded. When a second player is there, pick "Hide and seek" as the game mode under pause > Mods. With [Game Manager](https://github.com/Wobbly-CWAN/ScriptPacks/blob/main/packs/game-manager/README.md) you can pick "Next game" as the starting game mode instead: it waits for the second player. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Hide and seek on and tick every "Allow Hide and seek" box. Leave to the main menu and load the world again. When a second player has joined in split screen, pick "Hide and seek" as the game mode under pause > Mods.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

## How to play

Stand in the middle of a place with things to hide behind and switch the mode on under pause > Mods. The field is a circle of 40 m around you, marked by flags.

- The hiders have 30 seconds to hide. The seeker is red and stays at the start until then.
- A seeker finds a hider by coming within 2 m.
- A hider who stays outside the field for 5 seconds is found.
- When nobody is found for 90 seconds, one of the hiders starts to seek too, as long as two or more are still hidden. That player keeps the points for the time hidden.
- A seeker who is outside the field for 5 seconds is brought back to the start.
- A round lasts 5 minutes at most. A player who joins seeks.

A hider gets 1 point for every 10 seconds hidden, and 50 more for never being found. A seeker gets 5 points for each find.

## A field of your own

This needs Map Overlay 0.4.0 and Build Mode 0.4.0 or newer.

Place these markers in Build Mode:

| Name | What to place | Needed |
|---|---|---|
| `Field` | a box or round marker, up to 100 m wide and higher than the tallest roof | yes |
| `Seeker waits` | inside the field; everybody starts there | yes |
| `Field corner` | on the edge of the field; each gets a flag | no |
| `Podium` | flat ground with about 12 m free in front and behind, facing the camera | no |

## Players without mods

Only the host needs WobblyScript. Players without mods see the flags, who is red, the podium and all messages. They don't see the markers.

## What was tested

Test programs moved the players; nobody sat at the controls. The game version was 1.2. On Steam, one PC hosted and a second PC, without our mods but with BepInEx and a small test plugin, joined by IP address over the local network.

- With a joined player, on a field built with Map Overlay: the joined player as seeker and as hider, being found, the warning outside the field, joining during a round, and the podium.
- On PC Game Pass, on one PC with two split-screen players, with an earlier test version: a round on the field around the host, up to the podium.

Not tested with a joined player: a round played to the end on the field around the host. The 90 seconds without a find and the 5 minute limit weren't tested in the game.

Joining by IP address was tested. Joining through a Steam lobby, with the Crossplay exe or from PC Game Pass wasn't.

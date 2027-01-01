# Game Manager

Keeps a game night going. When a game is over, the players choose the next one, and new players are told what is being played.

## What you need

Wobbly Life 1.2 (Steam or PC Game Pass) with [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) 1.2.0 or newer and [WobblyScript-Utilities](https://github.com/Wobbly-CWAN/WobblyScript-Utilities) 0.1.0 or newer. Only the host needs them, and this pack: players without mods join as usual.

## Install by hand

1. Install WobblyScript and WobblyScript-Utilities first, with CWAN or by hand.
2. Unzip `ServerScript-GameManager-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/game-manager/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.
3. Install the game modes you want to play in the same way.

## Start it

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Game Manager and the game modes, tick every "Allow" box that appears for them, and pick "Next game" as the starting game mode. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Game Manager and the game modes on and tick every "Allow" box that appears for them. Leave to the main menu and load the world again. Then pick "Next game" as the game mode under pause > Mods.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

## How to play

Install this script and the game modes you want to play. In the Custom Multiplayer Game window, tick Game Manager and the game modes, allow what they ask for, and pick "Next game" as the starting game mode. It needs WobblyScript and WobblyScript-Utilities.

After each game there's a short break. Then everybody is brought together, and one board appears for each game. Walk to the board of the game you want. The game with the most votes starts. The boards need flat, open ground, 28 by 20 m in front of the host.

When a game can't start, for example because there are too few players, the players are told why. It's left out until another game has been played. Untick a game you have no map for: otherwise it's offered again after each game. When none of the games can start, the manager stops and says so. It tries again when somebody joins, or when you pick "Next game".

Roleplaying has no end of its own. A game that the manager started is over after 20 minutes, and the next one is chosen. You can change that time or switch it off. A game you picked yourself goes on until it ends or you pick another.

You can pick another game mode under pause > Mods at any time. The vote comes back when that game is over. Picking "Next game" while a game runs skips that game. "None" stops the manager until you pick a game mode again. After a change of map, pick "Next game" again.

The time of day and the weather you set for the break stay on in the next game, unless that game sets its own.

The manager can't kick or ban anybody.

## Settings

| Setting | Choices | At first |
|---|---|---|
| How the next game is chosen | Players vote, In turn (by name), By chance | Players vote |
| Time to vote (seconds) | 10 to 120 | 30 |
| Seconds between games | 0 to 300 | 15 |
| Players needed | 1 to 16 | 2 |
| Longest game (minutes, 0: no limit) | 0 to 120 | 20 |
| Welcome new players | on, off | on |
| Time of day between games | Leave it, Morning, Noon, Evening, Night | Leave it |
| Weather between games | Leave it, By chance | Leave it |

## Players without mods

They see the boards and all messages, and vote like everybody else.

## What was tested

Test programs moved the players; nobody sat at the controls. The game version was 1.2. On Steam, one PC hosted and a second PC, without our mods but with BepInEx and a small test plugin, joined by IP address over the local network.

- With a joined player: the welcome, the break, votes by walking to a board, the chosen game starting, the next vote after it ended, waiting for a second player, the host picking another game or "None", and a game that can't start being left out.
- The games it started were earlier versions of Football, Hide and seek and Roleplaying.

Not tested in the game: "In turn" and "By chance", the time limit for a game, and Race. Not tested on PC Game Pass.

Joining by IP address was tested. Joining through a Steam lobby, with the Crossplay exe or from PC Game Pass wasn't.

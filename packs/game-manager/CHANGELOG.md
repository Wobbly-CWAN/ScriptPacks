# Changelog

## 1.0.0 (2027-01-01)

The first version: after each game the players vote on the next one, and new players are welcomed.

Needs WobblyScript 1.2.0 and WobblyScript-Utilities 0.1.0, on game version 1.2 (Steam or PC Game Pass). Only the host needs them and this pack.

Players without mods see the vote boards and all messages, and vote like everybody else.

### Install by hand

1. Install WobblyScript and WobblyScript-Utilities first, with CWAN or by hand.
2. Unzip `ServerScript-GameManager-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/game-manager/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.
3. Install the game modes you want to play in the same way.

### Start it

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Game Manager and the game modes, tick every "Allow" box that appears for them, and pick "Next game" as the starting game mode. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Game Manager and the game modes on and tick every "Allow" box that appears for them. Leave to the main menu and load the world again. Then pick "Next game" as the game mode under pause > Mods.

These packs will come to CWAN later. CWAN then asks whether it may replace files that you unzipped by hand.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

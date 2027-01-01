# Changelog

## 1.0.0 (2027-01-01)

The first version: one player seeks, whoever is found seeks too, and the game ends on a podium. It needs two players or more.

Needs WobblyScript 1.2.0 and WobblyScript-Utilities 0.1.0, on game version 1.2 (Steam or PC Game Pass). Only the host needs them and this pack.

Players without mods see the flags, who is red, the podium and all messages.

A field of your own is optional. It needs Map Overlay 0.4.0 and Build Mode 0.4.0 or newer.

### Install by hand

1. Install WobblyScript and WobblyScript-Utilities first, with CWAN or by hand.
2. Unzip `GameMode-HideAndSeek-1.0.0.zip` into `CWAN/scripts/` in the game folder you play with, so that you get `CWAN/scripts/hide-and-seek/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there. The same zip is for Steam and PC Game Pass.

### Start it

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick Hide and seek, tick every "Allow Hide and seek" box, and leave the starting game mode on "None". Hide and seek needs two players, and others can only join once your world is loaded. When a second player is there, pick "Hide and seek" as the game mode under pause > Mods. With [Game Manager](https://github.com/Wobbly-CWAN/ScriptPacks/blob/main/packs/game-manager/README.md) you can pick "Next game" as the starting game mode instead: it waits for the second player. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch Hide and seek on and tick every "Allow Hide and seek" box. Leave to the main menu and load the world again. When a second player has joined in split screen, pick "Hide and seek" as the game mode under pause > Mods.

These packs will come to CWAN later. CWAN then asks whether it may replace files that you unzipped by hand.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

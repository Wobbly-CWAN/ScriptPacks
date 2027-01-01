# ScriptPacks

Game modes and server scripts for Wobbly Life, written in Lua for [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript). Each one is a download of its own, so you install only the ones you want on your server.

- **`GameMode-<name>`** is a game with rules, a start and an end, for example football or a race.
- **`ServerScript-<name>`** works beside any game mode, for example a vote on which game comes next.

## What's out

| Pack | What it is | Needs |
|---|---|---|
| [GameMode-Football](packs/football/README.md) 1.0.0 | Red against Blue with a big ball, five goals win | WobblyScript, WobblyScript-Utilities |
| [GameMode-HideAndSeek](packs/hide-and-seek/README.md) 1.0.0 | Whoever is found seeks too | WobblyScript, WobblyScript-Utilities |
| [GameMode-Roleplaying](packs/roleplaying/README.md) 1.0.0 | A small town with coins, burgers and police | WobblyScript |
| [GameMode-Race](packs/race/README.md) 1.0.0 | A race through the checkpoints of a course you build | WobblyScript, WobblyScript-Utilities, [Map Overlay](https://github.com/Wobbly-CWAN/MapOverlay) 0.4.0 or newer |
| [ServerScript-GameManager](packs/game-manager/README.md) 1.0.0 | The players vote on the next game | WobblyScript, WobblyScript-Utilities |

They need Wobbly Life 1.2 (Steam or PC Game Pass), [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) 1.2.0 or newer and, where listed, [WobblyScript-Utilities](https://github.com/Wobbly-CWAN/WobblyScript-Utilities) 0.1.0 or newer. Only the host needs them and the packs: players without mods join as usual, and see what the game puts into the world and its messages. They don't see markers. Building a pitch, field or town of your own is optional. It needs Map Overlay 0.4.0 and Build Mode 0.4.0 or newer.

## Install by hand

1. Install WobblyScript, and WobblyScript-Utilities if a pack needs it, with CWAN or by hand.
2. Download a pack's zip from the [releases page](https://github.com/Wobbly-CWAN/ScriptPacks/releases).
3. Unzip it into `CWAN/scripts/` in the game folder you play with, so that you get for example `CWAN/scripts/hide-and-seek/wobblyscript.json`. Make the `CWAN` and `scripts` folders if they aren't there.

The packs will come to CWAN later. CWAN then asks whether it may replace files that you unzipped by hand.

## Start a pack

**Hosting a game for others:** on the main menu, open **Play World** and press **Custom Game**. In the "Custom Multiplayer Game" window, under "Script packs", tick the packs, tick their "Allow" boxes, and pick the starting game mode. Football and Hide and seek need two players, and others can only join once your world is loaded: start with "Next game" from Game Manager, which waits for them, or with "None" and pick the game later under pause > Mods. A game started with the game's own Host button runs no packs.

**Playing offline or in split screen:** open pause > Mods in your world, switch the pack on and tick its "Allow" boxes. Leave to the main menu and load the world again. Then pick the game mode under pause > Mods.

[The guide to Lua scripts](https://wobbly-cwan.github.io/mod-development/lua-scripts.html) explains more about script packs.

## What was tested

Test programs moved the players; nobody sat at the controls. The game version was 1.2. On Steam, one PC hosted and a second PC, without our mods but with BepInEx and a small test plugin, joined by IP address over the local network. Each pack's README says what was played that way and what wasn't.

Joining by IP address was tested. Joining through a Steam lobby, with the Crossplay exe or from PC Game Pass wasn't.

## Your own version of a pack

To change a mode for your own server, copy its folder to one with a new name and write that name as `id` in its `wobblyscript.json`. An update replaces the original folder.

## Tests

The tests run every pack without the game, on .NET 6 and on Mono. They need the source of WobblyScript and of [WobblyScript-Utilities](https://github.com/Wobbly-CWAN/WobblyScript-Utilities), each in a folder next to this one:

```sh
dotnet build Tests
dotnet Tests/bin/Debug/net6.0/ScriptPacks.Tests.dll
mono Tests/bin/Debug/net48/ScriptPacks.Tests.exe
```

For a folder somewhere else, add `-p:WobblyScriptRepo=<folder>/` or `-p:UtilitiesRepo=<folder>/` to the build. Names of cases after the program run only those.

## Packing

```sh
tools/pack.sh --check       # checks every pack
tools/pack.sh football      # makes dist/GameMode-Football-<version>.zip
```

The version comes from the pack's `wobblyscript.json`, and the first version heading of its `CHANGELOG.md` has to match. Each version of a mod gets a GitHub release of its own, with the tag `GameMode-Football-1.0.0` and that one zip. A tag is never used twice.

Licence: [LGPL-3.0](LICENSE).

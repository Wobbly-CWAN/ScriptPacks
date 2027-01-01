# ScriptPacks

Game modes and server scripts for Wobbly Life, written in Lua for [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript). Each one will be a download of its own, so you install only the ones you want on your server.

- **`GameMode-<name>`** is a game with rules, a start and an end, for example football or a race.
- **`ServerScript-<name>`** works beside any game mode, for example a vote on which game comes next.

These scripts are in development. There is nothing to install yet. They need WobblyScript 1.2.0, which isn't released yet either.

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

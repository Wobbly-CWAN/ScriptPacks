# ScriptPacks

Each game pack for [WobblyScript](https://github.com/Wobbly-CWAN/WobblyScript) now has a repository of its own. This one keeps the tests of the packs and the tools that pack them, and the 1.0.0 downloads stay on its [releases page](https://github.com/Wobbly-CWAN/ScriptPacks/releases).

## The packs

| Pack | What it is | Download |
|---|---|---|
| [ServerScript-GameManager](https://github.com/Wobbly-CWAN/ServerScript-GameManager) | The players vote on the next game | [releases](https://github.com/Wobbly-CWAN/ServerScript-GameManager/releases) |
| [GameMode-Race](https://github.com/Wobbly-CWAN/GameMode-Race) | A race through checkpoints | [releases](https://github.com/Wobbly-CWAN/GameMode-Race/releases) |
| [GameMode-Football](https://github.com/Wobbly-CWAN/GameMode-Football) | Red against Blue with a big ball | [releases](https://github.com/Wobbly-CWAN/GameMode-Football/releases) |
| [GameMode-Tag](https://github.com/Wobbly-CWAN/GameMode-Tag) | One player is "it" | [releases](https://github.com/Wobbly-CWAN/GameMode-Tag/releases) |
| [GameMode-HideAndSeek](https://github.com/Wobbly-CWAN/GameMode-HideAndSeek) | Whoever is found seeks too | [releases](https://github.com/Wobbly-CWAN/GameMode-HideAndSeek/releases) |
| [GameMode-Roleplaying](https://github.com/Wobbly-CWAN/GameMode-Roleplaying) | A small town with coins, burgers and police | [releases](https://github.com/Wobbly-CWAN/GameMode-Roleplaying/releases) |

Only the host installs a pack. Vanilla players can join. Each pack's page says how to play it and what it needs.

## Tests and packing

`Tests/` runs the packs without the game, and `tools/` makes their zips. Every pack's repository has a copy of `tools/`: change it here first.

Licence: [LGPL-3.0](LICENSE).

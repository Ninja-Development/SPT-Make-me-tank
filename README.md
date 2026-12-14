# Make Me Tank

An SPT mod that lets you set a custom max health for each body part.

**Status: in development. Not released. Not yet tried in the game.**

## What it will do

- On the character screen, each body part gets an input box next to it.
- **Save** (top right) sets max and current health of each body part to the typed value.
- **Make default** (above Save) puts the normal Tarkov values back.
- The highest value is 5000. A bigger number becomes 5000. The lowest is 1.

Normal values: Head 35, Chest 85, Stomach 70, Arms 60 each, Legs 65 each.

## Build

The plugin needs the game's own DLLs, so it only builds on a PC with SPT installed.
Build steps will be added when the plugin is finished.

The logic in `src/MakeMeTank.Core` needs no game. Test it with:

    dotnet test tests/MakeMeTank.Core.Tests

## Licence

MIT. See `LICENSE`.

# Make Me Tank

For the most part this takes some fun out of the game. But, if you are a newer player and just get insta headshot from a scav layin down, or walk over a mine. This can help.

This gives you some time to aim, or tank a mine or two, take on a tricky boss. You can tune it how you want to match your skill level.

**Status: in development. Not released. Not tried in the game yet.**

Version: <!--version-->0.0.1<!--/version-->

## What it does
- Each body part on the character screen gets an input box.
- **Save** sets max and current health of each part to the number you typed.
- **Make default** puts the normal Tarkov values back and applies them.
- The highest value is 5000. A bigger number becomes 5000. The lowest is 1.
- Your numbers are saved, so they stay after you restart the game.

Normal values: Head 35, Chest 85, Stomach 70, each Arm 60, each Leg 65.

## Install
Extract the zip into your SPT folder. It puts the mod in `BepInEx/plugins/MakeMeTank/`.
Your saved numbers are kept in `BepInEx/config/MakeMeTank/health.txt`.
Delete the plugin folder to remove the mod. Delete the config folder too if you want to forget your numbers.

## Settings
Press F12 in game. `Enabled` turns the mod on or off.

## Build
The plugin needs the game's own DLLs, so a real build only works on a PC with SPT installed.

    .\package.ps1 -SptPath "C:\path\to\SPT"

The zip is written to `dist\`.

Without the game you can still run the logic tests:

    dotnet test tests/MakeMeTank.Core.Tests

## Licence
MIT. See `LICENSE`.


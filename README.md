# Make Me Tank

For the most part this takes some fun out of the game. But, if you are a newer player and just get insta headshot from a scav layin down, or walk over a mine. This can help.

This gives you some time to aim, or tank a mine or two, take on a tricky boss. You can tune it how you want to match your skill level.

**Status: early testing. Setting a body part's health and the medkit fix (one medkit use fully
heals a custom-sized limb) are confirmed working in a raid on SPT 4.1.6. Fall damage, the BOSS
armour, and restart/death/extract behaviour are not yet confirmed.**

Version: <!--version-->1.0.0<!--/version-->

## What it does
- Each body part on the character screen gets an input box.
- **Save** sets max and current health of each part to the number you typed.
- **Make default** puts the normal Tarkov values back and applies them.
- The highest value is 5000. A bigger number becomes 5000. The lowest is 1.
- Your numbers are saved, so they stay after you restart the game.

Normal values: Head 35, Chest 85, Stomach 70, each Arm 60, each Leg 65.

## No fall damage

With the server part installed, falling does not hurt, from any height. This is always on.
It changes a setting for the whole game, so it covers bots too.

## IOTV Gen5 BOSS armour
A much stronger copy of the IOTV Gen4 (Full Protection Kit).
- Every insert and plate is class 6 and has 10 times the durability.
- It weighs 1 kg with its own inserts and plates. Normal plates add their own weight.
- It has no penalty to movement speed, turning or ergonomics, like light armour. Normal plates bring their own penalties.
- Sold by Ragman, loyalty level 1, for 10,000 roubles. No buy limit.
- It looks like the normal MultiCam IOTV. A new colour scheme is not done yet.

**Before you remove the mod:** sell or throw away the BOSS armour. A profile that still holds it may not load.

## Install
Extract the zip into your SPT folder. It puts the mod in `BepInEx/plugins/MakeMeTank/`
and the armour in `SPT_Runtime/user/mods/MakeMeTank/`.
Your saved numbers are kept in `BepInEx/config/MakeMeTank/health.txt`.
Delete both mod folders to remove the mod. Delete the config folder too if you want to forget your numbers.

## Settings
Press F12 in game. `Enabled` turns the mod on or off.

## Build
The plugin needs the game's own DLLs, so a real build only works on a PC with SPT installed.
The armour part also needs the .NET 10 SDK.

    .\package.ps1 -SptPath "C:\path\to\SPT"

The zip is written to `dist\`.

Without the game you can still run the logic tests:

    dotnet test tests/MakeMeTank.Core.Tests

## Licence
MIT. See `LICENSE`.


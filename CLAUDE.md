# CLAUDE.md: SPT client mod (BepInEx 5, C#)

Guidelines and known pitfalls for building a mod for SPT (single-player Escape From Tarkov). Copy this file into
a new mod's folder as `CLAUDE.md`. Fill in the Project section first, then follow the rest.

## Project

- **Mod name:** Make Me Tank
- **Plugin GUID:** `com.murdo.makemetank`
- **What it does:** Adds an input box next to each body part on the character screen so the player can set a custom max health per body part. Save sets max and current health to the typed value (limit 1 to 5000). Make default restores the vanilla Tarkov values. An "Apply default health" check box at the top applies vanilla values while ticked and keeps the custom ones. A server part (`src/MakeMeTank.Server`, SPT 4.1, .NET 10) adds the armour "IOTV Gen5 BOSS" to Ragman. Its values and permanent item IDs are in `src/MakeMeTank.Core/BossArmor.cs`.
- **Target:** SPT 4.1.x (tested on 4.1.6), Unity 2022.3 Mono, BepInEx 5, `netstandard2.1`
- **Repository:** _(public GitHub URL)_

## Working with the owner

- Write player-facing text (README, descriptions, in-game messages) in plain, short sentences.
- Be honest about what was tested. Code that has not run in the game is "compiled" or "untested", never "works".
- Ask before anything outward-facing: pushing to `main`, publishing a release, uploading files, posting text.
- Never put personal details (name, email, local paths) into files that will be published.

## The one big constraint: the game cannot be downloaded

The plugin compiles against the game's own DLLs (`Assembly-CSharp.dll` and others). They are not on NuGet and must
never be committed or shipped. Consequences:

- The plugin project only builds on a machine that has an SPT install, or a folder with copies of the needed DLLs
  (same layout as SPT: `EscapeFromTarkov_Data\Managed\...`, `BepInEx\core\...`, `BepInEx\plugins\spt\spt-reflection.dll`).
- **Check early whether this computer has SPT.** If not, you can write and unit-test pure logic, but you cannot
  produce a releasable build or try anything in game. Say so plainly instead of guessing.
- Keep the SPT path a build property (`-p:SptPath=...`), not a hard-coded path.
- Without the game you can still type-check plugin code against small stand-in stubs. That catches typos only,
  not differences from the real game.

## Structure that works

```
src/<Mod>.Core/      Pure C#, no game or BepInEx references. All logic lives here.
src/<Mod>.Plugin/    Thin layer: BepInEx entry point, Harmony patches, UI, game access.
tests/<Mod>.Core.Tests/   xUnit tests for Core. Runs anywhere, no game needed.
tools/<Mod>.Cli/     Optional: runs Core against exported game data, to try logic without launching the game.
package.ps1          Builds, then zips the release.
web/                 Optional download page.
```

- Put as much as possible in Core and test it. The Plugin layer cannot be unit tested, so keep it small.
- Core targets `netstandard2.1` too, so the same DLL loads in the game. Newtonsoft.Json ships with the game; don't
  bring a second copy.
- Run `dotnet test` on Core before every commit.

## Naming and versioning

- Pick the final name, GUID and folder name **before the first release**. Renaming later leaves old installs
  behind that load next to the new one (this happened once; `package.ps1` had to delete the old folder).
- Forge rules: GUID `com.username.modname`; plugin name `Username-ModName`; version is SemVer.
- The version has ONE source: `<Version>` in `Directory.Build.props`. Change it only with
  `.\tools\set-version.ps1 x.y.z`, which also updates README.md, Detail.md and CHANGELOG.md. The plugin reads it at
  build time (`BuildInfo.Version`), and `package.ps1` names the zip from it.
- `.\tools\check-version.ps1` fails if any place disagrees. `package.ps1` runs it, and GitHub runs it on every push,
  and on a `v*` tag it also checks the tag is exactly `v<version>`.
- When a download link is added to the web page, add a `<!--version-->` marker there and to `set-version.ps1`.
- SemVer: new feature = minor (1.1.0), fix = patch (1.0.1). Don't bump for unreleased work without being asked.

## Releasing (read this before any release)

Players got "download blocked by Google/Windows Defender" on an unsigned zip of DLLs hosted as a plain file on
GitHub Pages. Nothing was wrong with the mod: the files were new, unsigned and unknown. Do it this way:

0. `tools\release.ps1` does steps 1 and 3 with safety checks (clean tree, pushed, tag unused, tests pass). Run it once to build,\n   then again with `-VirusTotalUrl` to publish. It asks for confirmation. Needs `gh` logged in. Use `-DryRun` to rehearse.\n1. Build with `package.ps1` on the machine that has SPT. Test in game.
2. Scan the zip with Defender, and upload it to https://www.virustotal.com/. Keep the report link.
3. Create a **GitHub Release** with tag `v<version>` and attach `dist\<Mod>-<version>.zip` **without renaming it**.
   Put the VirusTotal link in the release notes.
4. Only then point the download page at
   `https://github.com/<owner>/<repo>/releases/download/v<version>/<Mod>-<version>.zip`.
5. Do not host zips on GitHub Pages or commit them under `web/`.

Pitfalls:

- **Order matters.** If the page is pushed before the release exists, the download button is a 404.
- The tag must match the link exactly (`v1.1.0`, not `1.1.0`) and the release must have the file attached. An empty
  or wrongly tagged release gives a 404 too.
- The zip must have forward-slash paths and extract straight into the SPT root:
  `BepInEx/plugins/<Mod>/<Mod>.dll`. `Compress-Archive` on Windows PowerShell writes backslashes; `package.ps1`
  writes entries one by one with `System.IO.Compression` instead.
- Ship only your own DLLs. Reference game assemblies with `Private="false"` so they are not copied next to the plugin.
- No obfuscation, no network calls, no changes outside the SPT folder. The Forge rejects them and antivirus
  dislikes them.
- The compiled DLL embeds its build path in the debug info (for example `E:\_code\...`). Strip it or map it
  (`<PathMap>`, or `<DebugType>none</DebugType>`) if the path contains a real name.
- Never commit game DLLs, decompiled game code, `dist/`, `bin/` or `obj/`.
- Forge needs: public source, `LICENSE` (OSI licence, MIT is fine), README with build steps, a VirusTotal link for
  **every** version, a direct download link, and a SPT version constraint of only what you tested (`~4.1.6`).
  Details: `knowledge/08-publishing.md` and `knowledge/09-rules-and-licensing.md` if those files are present.

## Owner to-do: what is left before a zip can be hosted on GitHub Releases

Status as of version 0.0.1. Tick items off here as they are done. `[x]` = done, `[ ]` = still to do.
The mod does not work in game yet: the Core logic is tested, but the plugin is not connected to the game.

### Already done
- [x] Repo exists and is pushed: https://github.com/Ninja-Development/SPT-Make-me-tank
- [x] MIT `LICENSE`, `README.md` with build steps, `Detail.md`, `CHANGELOG.md`
- [x] Plugin GUID `com.murdo.makemetank` and Forge name `Murdo-MakeMeTank` chosen (final)
- [x] One version source (`Directory.Build.props`), with `set-version.ps1` and `check-version.ps1`
- [x] `package.ps1` (zip with forward-slash paths, only our own DLLs) and `tools\release.ps1`
- [x] GitHub Actions workflow for the version check and Core tests
- [x] Images in `assets/` (owner picks one and uses it on the Forge page by hand)

### A. On a PC with SPT (needed before anything else)
- [ ] Install SPT 4.1.x (tested target is 4.1.6) in its **own** folder. Never in the live game folder, and never run both at once.
- [ ] Install dnSpyEx, open `EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll`, and answer
      `docs/game-lookup-checklist.md`. Item A1 to A5 (how health is stored, and whether the server resets it) decides the design.
- [ ] Give the answers to Claude, who then writes the real game code: `GameHealthApplier`, the character screen UI, the patches.
      If the server resets health, a small SPT server mod may be needed too. That would change this plan.
- [ ] Build on that PC: `.\package.ps1 -SptPath "C:\path\to\SPT"`. The zip must not say "Built WITHOUT the game".
- [ ] Test in game on a **throwaway profile**: fresh install, set values and Save, start a raid (values apply), second raid without a restart,
      death and extract, Make default, "Apply default health" on and off (also across a restart), restart the game (values persist), menus and hideout unaffected, F12 setting works, no FPS drop.
- [ ] Check `BepInEx\LogOutput.log` for "Make Me Tank loaded" and for errors or failed patches.
- [ ] Update `README.md` and `Detail.md`: remove "in development, not tried in the game", and describe only what really works.
- [ ] Choose the release version (for example `0.1.0`) and set it: `.\tools\set-version.ps1 0.1.0`. Write the changes under that heading in `CHANGELOG.md`. Commit and push.

- [ ] Armour: the server starts and logs "IOTV Gen5 BOSS added to Ragman", the offer shows at Ragman level 1 for 10,000 with no limit,
      the armour can be bought, worn and repaired, shows class 6, and takes hits in a raid. Also check what happens to a profile
      holding it when the mod is removed.
- [ ] Later: black, grey and orange textures (needs the game files; check the Forge rules on edited game assets first).

### B. Security scan (every version)
- [ ] Scan the zip with Windows Defender.
- [ ] Upload the zip to https://www.virustotal.com/ and keep the report link. The Forge needs a link for **every** version.

### C. On GitHub
- [ ] Make sure the repo is **public** (the Forge needs public source) and Actions is enabled. Open the Actions tab and check the last run is green.
- [ ] Install the GitHub CLI (`gh`) on the PC with SPT and run `gh auth login`.
- [ ] Publish with `.\tools\release.ps1 -SptPath "..." -VirusTotalUrl "https://www.virustotal.com/..."`. Try `-DryRun` first.
      This creates the release `v<version>` with `MakeMeTank-<version>.zip` attached. Do not rename the zip.
      (Doing it by hand instead: Releases, Draft a new release, tag `v<version>`, attach the zip, paste the VirusTotal link in the notes.)
- [ ] Open the direct link in a private browser window and check the zip downloads (not a 404):
      `https://github.com/Ninja-Development/SPT-Make-me-tank/releases/download/v<version>/MakeMeTank-<version>.zip`
- [ ] Optional: repo description and topics (spt, tarkov, bepinex), and the repo image.

### D. Later, on the Forge
- [ ] Use the direct download link from step C, the VirusTotal link, and the chosen image.
- [ ] SPT version constraint of only what was tested (`~4.1.6`).
- [ ] Description from `Detail.md`, source link to the repo, licence MIT.
- [ ] For every new version: repeat B, set the version, run the release script, then update the Forge link.

## Game code and Harmony pitfalls

- The game's code is read with dnSpyEx (open `Assembly-CSharp.dll`). Search the real names; old tutorials use
  obfuscated names (`GClass680`) that no longer exist in 4.1.
- **Patch releases can rename fields** (4.1.4 did). Reflection by string name compiles fine and fails at runtime.
  Wrap each patch's `Enable()` in its own try/catch, so one broken patch does not stop the rest, and log which failed.
- Prefer postfix patches. A prefix that returns `false` skips the original and breaks other mods.
- Private or protected members: use `AccessTools.Field/Method`, or Harmony's `___fieldName` parameter in a patch.
  Read them at the moment of use, not once at startup, because the value can change.
- UI screens are reused between visits. If you add a component or button to one, check whether it is already there,
  or you will create duplicates every visit.
- A pop-up/context menu closes on the mouse release that opened it. Open it one frame later
  (`yield return null` in a coroutine).
- The game's context menus take an `enum` type for entries. Sub-menus only work for entries in the enum, so a
  custom menu type per menu is sometimes needed.
- Game callbacks can throw into the game's own code. Wrap every click handler and patch body in try/catch and
  log the exception once; don't spam the log.
- Don't use `Camera.main` in raids without a null check; it can be null. Detect a raid with
  `Singleton<GameWorld>.Instantiated`.

## Changing the player's items or money

If a feature buys, moves or removes items, protect the player's profile:

- Do all the buying first and the changing after, so a failed purchase leaves the item untouched.
- Simulate moves before running them, and check `Failed` on every result. Never assume a transaction worked.
- After a purchase, wait for the item to appear in the stash before using it (poll briefly, with a limit).
- Stop and tell the player clearly what already happened if a step fails ("bought parts are in your stash").
- Check for stash space before moving things.
- Try it on a cheap item and a throwaway profile first. Say in the README that purchases are instant.

## Settings and saved data

- Settings use BepInEx `Config.Bind`, shown in the F12 menu.
- Player data (saved builds and similar) goes in `BepInEx/config/<Mod>/`, **not** in the plugin folder, so
  reinstalling or deleting the mod's folder does not wipe it.
- Write files atomically: write to `file.tmp`, then replace the real file. A crash can't leave half a file.
- If a data file is damaged, don't silently overwrite it: log the error and keep running without it.

## Testing

- Close the game before building; a loaded DLL cannot be replaced.
- Logs: `BepInEx\LogOutput.log`. Log one line when the plugin loads, e.g. `<Mod> loaded`.
- Never run SPT and the live game at the same time, and never install SPT into the live game folder.
- Before a release, run through `knowledge/07-testing-and-debugging.md`'s checklist if present: fresh install,
  second raid without restart, death/extract, menus and hideout not affected, F12 settings persist, no FPS drop.

## Windows tooling pitfalls

- Binary files (zip, dll): extract or copy with Git Bash or `git show <rev>:<path> > file`, not PowerShell
  redirection, which can corrupt them.
- Git may warn about LF/CRLF on Windows. It is harmless; don't "fix" line endings across the whole repo.
- PowerShell 5.1: no `&&`; don't use `2>&1` on native commands; write files with explicit `-Encoding utf8`.
- Don't let a build or script run from inside a downloaded or extracted folder.

## Keep the docs honest

- README: what it does, how to install, how to use, how to build. Plain language, for players.
- A short `Detail.md` (or Forge description) for the mod page; keep it in step with the README.
- When a feature is added or removed, update README and description in the same change.




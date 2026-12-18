# Game lookup checklist — answered

Answered 2026-12-17 on SPT 4.1.6, by decompiling the real DLLs with `ilspycmd` (an ILSpy-based
decompiler) instead of dnSpyEx by hand. Same source, faster to search. Decompiled files are not
committed (same rule as the game DLLs themselves); re-run `ilspycmd -t <TypeName> Assembly-CSharp.dll`
to see them again. Client: `EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll`. Server:
`SPT_Runtime\SPTarkov.Server.Core.dll` (SPT 4.1's server is .NET now, not Node.js).

This is still "read the decompiled source", not "watched it run in the game". Treat every answer
below as the starting design, to be confirmed once the plugin is built and tried in a raid.

## A. How health is stored (decides the whole design)

1. **Where does the profile keep each body part's health?**
   `EFT.Profile.Health` is a `Profile.HealthInfo`. It has `BodyParts: Dictionary<EBodyPart, BodyPartInfo>`,
   and each `BodyPartInfo.Health` is a `Profile.HealthInfo.ValueInfo { Current, Minimum, Maximum, ... }` —
   plain public fields, not properties. Also holds `Energy`, `Hydration`, `Temperature`, `Poison` the
   same shape. The server's mirror is `PmcData.Health.BodyParts[string].Health` (same field names,
   `BodyPartHealth` / `CurrentMinMax`), keyed by the body part's string name instead of the enum.

2. **Is it the same object the raid uses, or does the raid ask the server?**
   Same object, copied in directly. `EFT.HealthSystem.ActiveHealthController`'s constructor —
   `ActiveHealthController(Player player, Profile.HealthInfo profileHealth, InventoryController inventory, SkillManager skills)`
   — loops `profileHealth.BodyParts` and does `AddBodyState(bodyPart, new BodyPartState { Health = new HealthValue(bodyPartInfo.Health) })`
   for each part. `HealthValue`'s constructor just copies `Current/Minimum/Maximum` out of the
   `ValueInfo` once. After that the controller's own `HealthValue` objects are independent of the
   `Profile` — changing the `Profile` later does not retroactively change an already-built controller.
   `HealthValue.Maximum` has no public setter, but `HealthValue.Init(cur, min, max)` is public and
   can change it.

3. **Does the server overwrite it, or reject a changed max?**
   Checked every server-side place that touches a body part's `Health`:
   `HealthController.OffRaidHeal/OffRaidEat/HealthTreatment`, `HealthHelper.ApplyHealthChangesToProfile`
   → `ModifyProfileHealthProperties` (raid-end save), `HealthHelper.DecreaseBodyPartEffectTimes`
   (offline regen tick), `ProfileHelper`, `ProfileFixerService`, `MatchController`,
   `HealthSaveLoadRouter`. **None of them write `.Maximum`.** They only ever read it (to clamp
   `.Current`) or write `.Current`. So a changed `Maximum` is never reset or rejected by the server,
   as far as this source shows. No anti-cheat check on it either (see D13).

4. **Body part names.** `EFT.EBodyPart`: `Head, Chest, Stomach, LeftArm, RightArm, LeftLeg, RightLeg, Common`.
   The first seven match `MakeMeTank.Core.BodyPart` exactly, in the same order. `Common` is not a
   physical part (used for "any part" when healing); Core correctly has no such entry.

5. **Which approach?** Client-side, and simpler than first expected — **no server mod needed** for
   this feature (the BOSS armour server mod is separate and unaffected). Design used:
   - Patch the constructors that build a health controller for the *human* player (postfix,
     not prefix — see below) and push `HealthPanel.Effective` into the brand-new `BodyState` via
     `HealthValue.Init()`. This is correct every time regardless of where the constructor's
     `Profile.HealthInfo` argument came from, so it sidesteps the Q3 persistence question entirely.
   - Also write the same values into `Profile.Health.BodyParts[...].Health` directly, for
     consistency with anything else that reads the `Profile` (and because the server happily keeps
     whatever `Maximum` is there, per Q3).
   - Cache a delegate to the live controller so `Save` / `Make default` / the check box take effect
     at once, not just "next time a controller is built" (see C10).

## B. Character screen (the UI)

6. **Screen class.** `EFT.UI.InventoryScreen` (with nested `InventoryScreenController` /
   `RaidInventoryScreenController` / `HideoutInventoryScreenController` etc. for context). The body
   picture with per-part health is `EFT.UI.Health.InventoryScreenHealthPanel`, a child `UIElement` of
   that screen. Screens are reused between visits, as CLAUDE.md already warns — `InventoryScreen`
   swaps its inner "controller" rather than being destroyed and rebuilt.

7. **Where's the body picture; what can hold new children?**
   `InventoryScreenHealthPanel` has one `[SerializeField] BodyPartView` per part (`_head, _chest,
   _stomach, _leftArm, _rightArm, _leftLeg, _rightLeg`), each shown via
   `BodyPartView.Show(healthController, bodyPart, tooltip, damageHistory)`. Each `BodyPartView` has
   `_valueText` (shows `"current/max"`), `_healthBar`, `_image` (the limb sprite), `_button`. We don't
   have the Unity scene file, so exact on-screen pixel positions of `_head` etc. aren't knowable from
   the decompile alone — matches why `Core/Support.cs`'s `UiLayout` already uses **fractional anchors
   across the whole panel** (0–1, x from left / y from top) instead of pixel coordinates tied to one
   sprite. Plan: parent new UI to `InventoryScreenHealthPanel.transform` (or its RectTransform) and
   position with `anchorMin/anchorMax` from `UiLayout.InputFor(part)`, not as children of each
   individual `BodyPartView`. Confirm the anchors visually once in game and tune them.

8. **Existing prefabs/styles to copy.** No asset-bundle access from outside Unity's editor, so
   "copy the prefab" isn't possible from a decompile; close substitutes found instead:
   `EFT.UI.ValidationInputField` / `CustomTextMeshProInputField` (numeric-aware input fields used
   elsewhere in the UI), `EFT.UI.DefaultUIButton` (native-styled button), `EFT.UI.Settings.SettingToggle`
   (the F12 settings screen's check box). First pass will likely build plain `UnityEngine.UI`
   components in code (`InputField`, `Button`, `Toggle`, legacy `Text` with the built-in Arial font)
   rather than one of these, since they need other serialized references (sprites, TMP font assets)
   we can't wire up without the Unity editor. Can switch to a real native-style component later once
   the mod's version can be seen on screen and iterated on.

9. **Open/close hooks.** `InventoryScreenHealthPanel.Show(...)` runs every time the panel is shown
   (including revisits — it is not "open once"). There's no paired `Hide`/`Close` override on this
   class; `UIElement.HideGameObject()`/disposables (`UI.AddDisposable(...)`) handle teardown
   generically. Plan: postfix `Show`, and guard against duplicate UI by checking for a marker
   component (e.g. a tag `MonoBehaviour` type we add) as a child before building anything, per the
   existing "UI screens are reused" pitfall in this file's parent CLAUDE.md.

## C. Raid

10. **Where the health controller is built; can a postfix set health there?**
    Two constructors, not the abstract `ActiveHealthController` base directly:
    - `EFT.HealthSystem.PlayerHealthController(Profile.HealthInfo healthInfo, Player player, InventoryController inventoryController, SkillManager skillManager, bool aiHealth)`
      — used in raid, for every player **and every bot**. The `aiHealth` flag is the gate: skip the
      postfix work when `aiHealth == true`, so bots are never touched (answers D "bots heal as
      normal" too, see E17).
    - `EFT.HealthSystem.OfflineHealthController(Profile.HealthInfo profileHealth, InventoryController inventory, SkillManager skills, bool regeneration = true)`
      — used outside a raid (hideout/menu character preview). No player/AI parameter, but this
      class is never built for a bot outside a raid, so no extra filter is needed there.
    Both are concrete, non-abstract constructors — a Harmony postfix on each (`AccessTools.Constructor`)
    sees `__instance.BodyState[EBodyPart]` fully populated and can call `.Health.Init(cur, min, max)`
    per part immediately. Postfix (not prefix) per CLAUDE.md's existing rule — this only adds
    behaviour after the game finishes building the controller normally.

11. **Raid detection.** Not actually needed for this design — patching the two constructors above
    means we never have to ask "am I in a raid right now?" to decide whether to apply; whichever
    controller exists is the right one. `Singleton<GameWorld>.Instantiated` remains the right check
    if some other code needs to know.

## D. Safety

12. **Already-damaged/blacked-out parts when max changes.** Not found in this pass — needs a test:
    set a part's custom max below its current damage level and watch whether the game clamps
    `Current` to the new `Maximum` on its own (likely, since `HealthValue.Current`'s setter already
    does `Mathf.Clamp(num, Minimum, Maximum)`) or leaves it inconsistent until the next change.
    `GameHealthApplier` always sets `Current = Maximum` on Save/Make default, which sidesteps most of
    this, but mid-raid damage after a change still needs an in-game check.

13. **Anti-cheat / integrity check on changed max health.** None found in the server source for
    `Health.Maximum` specifically (see Q3 — nothing reads it for validation, only for clamping
    `.Current`). SPT has no live BSG anti-cheat; this is a question for a non-SPT/live-server context
    only, which this mod is not aimed at.

## E. Healing with meds (one use fills the limb)

14. **Method that restores a limb's HP with a medkit, in and out of raid.**
    Superseded twice below (item 14 now final): two earlier decompile-based guesses were each
    directly disproven by a live file-based trace (not the normal log, which this test machine stops
    delivering once a raid loads — see the trace mechanism note at the end of this item) before the
    real mechanism was found and confirmed working in a raid.

    First guess (wrong): `OfflineHealthController.MedEffect.Started` does the heal. A live trace
    showed `Started` never fires for a real medkit use.

    Second guess (wrong): since `Started` never fires, maybe something lower-level does —
    `OfflineHealthController.ChangeHealth`, or `HealthValue.Current`'s setter, or `HealthValue.Init`
    directly, patched globally across every entity in the raid. None of them ever touched the local
    player's own body-part `HealthValue` objects either (confirmed by matching the exact object hash
    the HUD reads against every hash touched anywhere in the trace — no overlap, across several
    raids).

    Real answer: `OfflineHealthController` **is** built first when a raid loads (and its own
    `GetBodyPartHealth` is what the HUD happens to read from at that very first moment, which is what
    misled the hash-matching check above), but the game does not keep using it. A few seconds later,
    `PlayerHealthController` (`: ActiveHealthController`, `aiHealth: false`) is constructed and is
    what stays live for the human player for the rest of the raid — confirmed by a live trace: its
    construction lines up exactly with later `HealthValue` activity that carries forward correctly
    into the next raid's starting values. `PlayerHealthController` does not override `ChangeHealth`,
    so it runs through the one `ActiveHealthController.ChangeHealth` (its nested `MedEffect.Started`
    calls this directly, same one-shot-heal shape described in the second guess above, just on the
    right class):
    ```
    float a = _medKit.HpResourceRate * _amount;                         // fixed amount for this one use
    a = Mathf.Min(a, health.Maximum - health.Current);                  // never overheal
    if (_medKit != null) a = Mathf.Min(a, _medKit.HpResource);          // never more than the kit has
    _health.ChangeHealth(BodyPart, a, DamageHelper.MedKitUse);
    if (_medKit != null) _medKit.HpResource -= a;                       // resource drains by the same amount healed
    ```
    `HpResourceRate` is a fixed, item-defined HP amount per use (not scaled to body part max). For a
    vanilla-sized limb this already covers the whole deficit in one go (the first `Mathf.Min` clamps
    to `HpResourceRate` since the deficit is usually smaller), which is why vanilla medkits read as
    "one use heals the limb". For a much bigger custom max, the deficit is far larger than
    `HpResourceRate`, so `a` clamps to the small fixed amount instead and barely dents the limb —
    exactly the bug reported ("uses up the medication and heals a little").

    Fix shipped and **confirmed working in a raid** (`MedKitFullHealPatch` in
    `HealthControllerPatches.cs`): a postfix on `ActiveHealthController.ChangeHealth` (plus the same
    on `OfflineHealthController.ChangeHealth`, kept as a harmless second target in case it ever
    matters for bots or the brief early moment before `PlayerHealthController` takes over) that runs
    after the game's own heal and resource-cost logic, and tops the body part up to its current
    `Maximum` for free — but only when that `Maximum` is above `VanillaHealth.Get(part)`, so a limb
    still at its vanilla size keeps the normal, sometimes-multi-use healing untouched.

    Trace mechanism used to find this (now removed from the code, since the bug is fixed): a plain
    file writer (`System.IO.File.AppendAllText` to `BepInEx/config/MakeMeTank/trace.log`) bypassing
    BepInEx/Unity's own log pipeline, which on the test machine stopped delivering any output —
    not just from this mod — the instant a raid finished loading.

15. **Surgery kits on a destroyed limb; where the lowered max is set.**
    Not resolved this pass. `ActiveHealthController` has a `RestoreBodyPart(EBodyPart, float healthPenalty)`
    call (seen invoked from the `Effect.Residue()` case for `EDamageEffectType.DestroyedPart`, with a
    random penalty percentage) and `BaseHealthController` has code computing
    `bodyPartState.Health = new HealthValue(1f, Mathf.Max(1f, Mathf.Ceil(bodyPartState.Health.Maximum * healthPenalty)));`
    — i.e. surgery restores a destroyed part at 1 HP out of a *reduced* max (a fraction of the
    **current** `Maximum`, so it already scales with a custom max automatically; no separate fix
    needed there). Needs a closer read of `RestoreBodyPart` itself before relying on this.

16. **Resource cost of a full heal.**
    Solved by not touching the resource side at all: `MedKitFullHealPatch` (see item 14) lets the
    game's own `Started()` heal and drain resource exactly as vanilla for one use, then separately
    sets `Health.Current = Health.Maximum` afterward — no extra `HpResource` is spent for the
    "free" part of the top-up. So a single use always costs the same as one normal vanilla use,
    regardless of how large the custom max is. Confirmed working in a raid: one medkit use now
    fully heals a custom-max limb for the normal resource cost.

17. **Telling the player apart from bots.**
    `PlayerHealthController`'s own `aiHealth: bool` constructor parameter (Q10) is simpler and more
    direct than `player.IsYourPlayer`, and is already exactly what's needed: skip our patch's work
    whenever `aiHealth == true`.

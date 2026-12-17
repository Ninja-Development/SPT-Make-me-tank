# Game lookup checklist

Do this on a PC with SPT, using dnSpyEx and `EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll`.
Search the real names. Old guides use names like `GClass680` that no longer exist in 4.1.
Write the answers into this file, then we can finish the plugin.

## A. How health is stored (decides the whole design)
1. Where does the profile keep each body part's health? (Look for `Profile`, `Health`, `BodyParts`, `Maximum`, `Current`.)
2. Is it the same object that a raid uses to build the player's health controller? Or does the raid ask the server?
3. Does the server keep its own copy and overwrite it at raid start or raid end? Does it reject a changed max health?
4. Are body part names `Head, Chest, Stomach, LeftArm, RightArm, LeftLeg, RightLeg` in the game too?
5. Which is easier and safer: change the profile on the client, or patch the raid health setup? Or is a small server mod needed?

## B. Character screen (the UI)
6. Which screen class is the character/inventory screen with the body picture? Is it reused between visits?
7. Where is the body picture, and which object can hold new child objects (inputs, buttons)?
8. Which existing button, input and check box (toggle) prefabs or styles can we copy so it looks native?
9. Which methods run when the screen opens and closes? (For adding the UI once and removing it.)

## C. Raid
10. Which method creates the health controller at raid start? Can a postfix there set max and current health?
11. Detect a raid with `Singleton<GameWorld>.Instantiated`. Confirm it is true only in a raid.

## D. Safety
12. What happens to health that is already damaged or blacked out when max changes?
13. Is there any anti-cheat or integrity check on the profile that a changed value would trip?

## E. Healing with meds (one use fills the limb)
The rule is written: `HealthPanel.HealAmount`. It only needs connecting.
14. Which method restores a limb's HP when the player uses a medkit, in a raid and outside one (stash, hideout)?
15. Which method handles surgery kits on a destroyed limb, and where is the lowered max health set?
16. How is the medkit's remaining resource reduced? A full heal should cost the same as one normal use,
    never more than the kit has left, so a big limb does not empty the kit.
17. How to tell the player apart from bots, so bots heal as normal.

using BepInEx;
using BepInEx.Configuration;
using MakeMeTank.Core;
using System;
using System.Collections.Generic;

namespace MakeMeTank.Plugin
{
    // GUID is final. The version comes from Directory.Build.props (see tools\set-version.ps1).
    [BepInPlugin("com.murdo.makemetank", "Murdo-MakeMeTank", BuildInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<bool> _enabled;
        internal static HealthPanel Panel;

        private void Awake()
        {
            try
            {
                _enabled = Config.Bind("General", "Enabled", true, "Turn Make Me Tank on or off.");
                Logger.LogInfo("Make Me Tank loaded");
                if (!_enabled.Value) { Logger.LogInfo("Make Me Tank is turned off in the settings."); return; }

                // Fully qualified: with the real game DLLs referenced too, the Roslyn version this
                // project builds with (5.9.0, .NET SDK 10.0.405) fails to resolve the unqualified
                // "Paths.ConfigPath" from "using BepInEx;" (CS0117, "Paths does not contain a
                // definition for ConfigPath") even though BepInEx.Paths plainly has that member,
                // reproduced directly, not guessed, by bisecting references with a raw csc.exe
                // invocation outside MSBuild. Qualifying it removes whatever lookup goes wrong.
                var file = ModPaths.DataFile(global::BepInEx.Paths.ConfigPath);
                Panel = new HealthPanel(file, new GameHealthApplier(), msg => Logger.LogWarning(msg));
                Panel.Load();
                // The UI no longer has an "Apply default health" check box to turn this back off, so
                // a save file from before it was removed must not get stuck silently applying vanilla.
                if (Panel.ApplyDefault) Panel.SetApplyDefault(false);

                // One entry per patch. Each is enabled on its own, so a broken one does not stop the rest.
                var patches = new List<NamedPatch>
                {
#if GAME
                    // Real game classes found; see docs/game-lookup-checklist.md. Confirmed working in a raid.
                    new NamedPatch("PlayerHealthCtor", PlayerHealthControllerPatch.Enable),
                    new NamedPatch("ClientPlayerHealthCtor", ClientPlayerHealthControllerPatch.Enable),
                    new NamedPatch("OfflineHealthCtor", OfflineHealthControllerPatch.Enable),
                    // One medkit use fills the whole limb, even with a custom max far above vanilla.
                    // Confirmed working in a raid; see HealthControllerPatches.cs for how the real
                    // controller (PlayerHealthController, not OfflineHealthController) was found.
                    new NamedPatch("MedKitFullHeal", MedKitFullHealPatch.Enable),
                    // Character-screen input boxes and Save/Make default buttons. Anchors are tuned
                    // against real screenshots (see checklist B6-B9), not just first guesses.
                    new NamedPatch("CharacterScreenUi", CharacterScreenPatch.Enable),
#endif
                };
                var failed = PatchRunner.EnableAll(patches, msg => Logger.LogError(msg));
                if (failed.Count > 0) Logger.LogError("Patches that failed: " + string.Join(", ", failed));
            }
            catch (Exception ex) { Logger.LogError("Make Me Tank failed to start: " + ex); }
        }
    }
}


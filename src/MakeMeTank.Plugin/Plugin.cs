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

                var file = ModPaths.DataFile(Paths.ConfigPath);
                Panel = new HealthPanel(file, new GameHealthApplier(), msg => Logger.LogWarning(msg));
                Panel.Load();

                // One entry per patch. Each is enabled on its own, so a broken one does not stop the rest.
                var patches = new List<NamedPatch>
                {
                    // UNTESTED / NOT WRITTEN: added once the real game class names are known.
                    // new NamedPatch("CharacterScreenUi", CharacterScreenPatch.Enable),
                    // new NamedPatch("RaidStartHealth",   RaidStartPatch.Enable),
                };
                var failed = PatchRunner.EnableAll(patches, msg => Logger.LogError(msg));
                if (failed.Count > 0) Logger.LogError("Patches that failed: " + string.Join(", ", failed));
            }
            catch (Exception ex) { Logger.LogError("Make Me Tank failed to start: " + ex); }
        }
    }
}


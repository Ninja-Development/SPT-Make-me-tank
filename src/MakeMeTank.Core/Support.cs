using System;
using System.Collections.Generic;

namespace MakeMeTank.Core
{
    /// <summary>Writes each different message only once, so a repeating error cannot spam the log.</summary>
    public sealed class LogOnce
    {
        private readonly Action<string> _write;
        private readonly HashSet<string> _seen = new HashSet<string>();
        public LogOnce(Action<string> write) { _write = write ?? (_ => { }); }
        public void Write(string message)
        {
            if (message != null && _seen.Add(message)) _write(message);
        }
    }

    public sealed class NamedPatch
    {
        public string Name { get; }
        public Action Enable { get; }
        public NamedPatch(string name, Action enable) { Name = name; Enable = enable; }
    }

    public static class PatchRunner
    {
        /// <summary>Enables every patch on its own. One failure does not stop the rest.
        /// Returns the names of the patches that failed.</summary>
        public static List<string> EnableAll(IEnumerable<NamedPatch> patches, Action<string> logError)
        {
            var failed = new List<string>();
            foreach (var p in patches)
            {
                try { p.Enable(); }
                catch (Exception ex)
                {
                    failed.Add(p.Name);
                    logError?.Invoke("Patch '" + p.Name + "' failed: " + ex.Message);
                }
            }
            return failed;
        }
    }

    public static class ModPaths
    {
        /// <summary>BepInEx/config/MakeMeTank/health.txt (not in the plugin folder, so reinstalling keeps it).</summary>
        public static string DataFile(string bepInExConfigDir) =>
            System.IO.Path.Combine(bepInExConfigDir, "MakeMeTank", "health.txt");
    }

    /// <summary>Where things go on the character screen. Numbers are 0 to 1 across the body picture
    /// (x from left, y from top). These are first guesses to tune in the game.</summary>
    public static class UiLayout
    {
        public struct Anchor { public float X, Y; public Anchor(float x, float y) { X = x; Y = y; } }

        // Inputs sit just outside the body: head/arms/legs on their own side.
        public static Anchor InputFor(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return new Anchor(0.70f, 0.08f);
                case BodyPart.Chest: return new Anchor(0.70f, 0.28f);
                case BodyPart.Stomach: return new Anchor(0.70f, 0.44f);
                case BodyPart.LeftArm: return new Anchor(0.10f, 0.32f);
                case BodyPart.RightArm: return new Anchor(0.90f, 0.32f);
                case BodyPart.LeftLeg: return new Anchor(0.25f, 0.80f);
                case BodyPart.RightLeg: return new Anchor(0.75f, 0.80f);
                default: throw new ArgumentOutOfRangeException(nameof(part));
            }
        }

        public const float InputWidthPx = 70f, InputHeightPx = 28f, ButtonWidthPx = 140f, ButtonHeightPx = 32f;
        // "Apply default health" check box: centred at the top of the character screen.
        public const float CheckBoxX = 0.5f, CheckBoxTopMarginPx = 16f, CheckBoxSizePx = 24f;
        public const string CheckBoxLabel = "Apply default health";

        public const float ButtonMarginPx = 16f, ButtonGapPx = 8f; // from the top-right corner; Make default sits above Save
    }
}

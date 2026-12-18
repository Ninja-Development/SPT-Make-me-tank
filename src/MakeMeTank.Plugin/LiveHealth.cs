using System;
using MakeMeTank.Core;

namespace MakeMeTank.Plugin
{
    /// <summary>Bridge to whichever health controller is live right now (the game's own object,
    /// built fresh for every raid and every hideout/menu load). The controller patches register
    /// here when one is built; GameHealthApplier calls through it so Save / Make default / the
    /// check box take effect at once instead of waiting for the next raid or menu load.</summary>
    internal static class LiveHealth
    {
        private static Action<HealthValues> _apply;

        public static void Register(Action<HealthValues> apply) => _apply = apply;

        /// <summary>True if a live controller took the values. False if none is built yet
        /// (for example the very first moment the plugin loads, before any screen is shown).</summary>
        public static bool TryApply(HealthValues values)
        {
            if (_apply == null || values == null) return false;
            _apply(values);
            return true;
        }
    }
}

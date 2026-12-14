using MakeMeTank.Core;

namespace MakeMeTank.Plugin
{
    /// <summary>The seam between our logic and the game. NOT WRITTEN: needs the real game classes
    /// (see docs/game-lookup-checklist.md). Until then it reports "not ready" and changes nothing.</summary>
    internal sealed class GameHealthApplier : IHealthApplier
    {
        public bool Apply(HealthValues values, out string error)
        {
            error = "Game hookup is not written yet, so the values were saved but not applied.";
            return false;
        }
    }
}

namespace MakeMeTank.Core
{
    /// <summary>Puts health values onto the character. The game-facing version lives in the Plugin.</summary>
    public interface IHealthApplier
    {
        /// <summary>True if applied. False (with a reason) if the game is not ready or the hookup failed.</summary>
        bool Apply(HealthValues values, out string error);
    }
}

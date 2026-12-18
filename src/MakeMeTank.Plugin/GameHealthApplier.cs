using MakeMeTank.Core;

namespace MakeMeTank.Plugin
{
#if GAME
    using System;
    using EFT;

    /// <summary>The seam between our logic and the game. Writes the profile's health (so the next
    /// controller build — raid start, hideout/menu load — picks it up and so the server, which never
    /// overwrites Maximum, keeps it too — see docs/game-lookup-checklist.md A3), and pushes the same
    /// values into whichever controller is live right now via LiveHealth, so changes show at once.
    /// Confirmed working in a raid.</summary>
    internal sealed class GameHealthApplier : IHealthApplier
    {
        public bool Apply(HealthValues values, out string error)
        {
            bool persisted = TryPersistToProfile(values, out string persistError);
            bool liveApplied = LiveHealth.TryApply(values);

            if (liveApplied)
            {
                error = null;
                return true;
            }
            if (persisted)
            {
                error = "Saved. Will apply at the next raid or menu load (no character screen open yet).";
                return true;
            }
            error = persistError ?? "Game is not ready yet.";
            return false;
        }

        private static bool TryPersistToProfile(HealthValues values, out string error)
        {
            try
            {
                Profile profile = BackendSessionAccess.GetProfile(out string lookupError);
                if (profile?.Health?.BodyParts == null)
                {
                    error = lookupError ?? "Profile not loaded yet.";
                    return false;
                }

                foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
                {
                    EBodyPart gamePart = BodyPartMap.ToGame(part);
                    if (!profile.Health.BodyParts.TryGetValue(gamePart, out Profile.HealthInfo.BodyPartInfo info)) continue;
                    float v = values[part];
                    info.Health.Maximum = v;
                    info.Health.Current = v;
                }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
#else
    /// <summary>Built without the game (no -p:SptPath). Reports "not ready" and changes nothing.</summary>
    internal sealed class GameHealthApplier : IHealthApplier
    {
        public bool Apply(HealthValues values, out string error)
        {
            error = "Built without the game (no SptPath), so health cannot be applied.";
            return false;
        }
    }
#endif
}

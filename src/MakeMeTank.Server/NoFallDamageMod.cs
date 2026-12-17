using System;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace MakeMeTank.Server
{
    /// <summary>Turns off fall damage in the game's global settings. NOT YET RUN IN A REAL SERVER.</summary>
    [Injectable(InjectionType.Singleton, OnLoadOrder.TraderRegistration + 1)]
    public class NoFallDamageMod(ISptLogger<NoFallDamageMod> logger, GlobalTable globals) : IOnLoad
    {
        public Task OnLoadAsync(CancellationToken cancellationToken)
        {
            try
            {
                var falling = globals.Configuration.Health.Falling;
                falling.DamagePerMeter = 0;
                falling.SafeHeight = 100000; // higher than any drop in the game
                logger.Info("[Make Me Tank] Fall damage turned off.");
            }
            catch (Exception ex) { logger.Error("[Make Me Tank] Could not turn off fall damage: " + ex.Message); }
            return Task.CompletedTask;
        }
    }
}

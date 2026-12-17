using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using MakeMeTank.Core;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace MakeMeTank.Server
{
    /// <summary>Adds the IOTV Gen5 BOSS to the game and to Ragman. NOT YET RUN IN A REAL SERVER.</summary>
    [Injectable(InjectionType.Singleton, OnLoadOrder.TraderRegistration + 1)]
    public class BossArmorMod(
        ISptLogger<BossArmorMod> logger,
        CustomItemService customItems,
        TemplateTable templates,
        TradersTable traders) : IOnLoad
    {
        public Task OnLoadAsync(CancellationToken cancellationToken)
        {
            try { AddArmor(); }
            catch (Exception ex) { logger.Error("[Make Me Tank] Could not add " + BossArmor.Name + ": " + ex.Message); }
            return Task.CompletedTask;
        }

        private void AddArmor()
        {
            var handbookParent = templates.Handbook.Items.First(x => x.Id == BossArmor.OriginalVestId).ParentId;
            var build = BossArmorBuilder.Build(templates.Items, handbookParent);
            if (!traders.TryGetValue(BossArmor.RagmanId, out var ragman))
                throw new InvalidOperationException("Ragman not found.");

            foreach (var item in build.Items)
            {
                var created = customItems.CreateItemFromClone(item, Assembly.GetExecutingAssembly());
                if (!created.Success)
                    throw new InvalidOperationException(string.Join("; ", created.Errors));
            }

            // Only sell it once every item was created.
            ragman.Assort.Items.AddRange(build.Offer);
            ragman.Assort.BarterScheme[BossArmor.OfferId] = new List<List<BarterScheme>>
            {
                new() { new BarterScheme { Count = BossArmor.PriceRoubles, Template = BossArmor.RoublesId } }
            };
            ragman.Assort.LoyalLevelItems[BossArmor.OfferId] = BossArmor.LoyaltyLevel;
            logger.Info("[Make Me Tank] " + BossArmor.Name + " added to Ragman.");
        }
    }
}

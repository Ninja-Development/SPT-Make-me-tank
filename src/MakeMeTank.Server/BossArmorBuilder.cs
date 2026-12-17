using System;
using System.Collections.Generic;
using System.Linq;
using MakeMeTank.Core;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace MakeMeTank.Server
{
    /// <summary>Works out the new items from the original armour in the database. Changes nothing itself,
    /// and throws before anything is created if the original is not what we expect.</summary>
    public static class BossArmorBuilder
    {
        public sealed class Result
        {
            public List<NewItemFromCloneDetails> Items = new();   // inserts first, vest last
            public List<Item> Offer = new();                      // vest first, then one per slot
        }

        public static Result Build(IReadOnlyDictionary<MongoId, TemplateItem> items, MongoId handbookParent)
        {
            if (!items.TryGetValue(BossArmor.OriginalVestId, out var vest))
                throw new InvalidOperationException("Original IOTV Gen4 not found in the database.");

            var result = new Result();
            var made = new HashSet<string>();
            var slots = new List<Slot>();
            result.Offer.Add(new Item
            {
                Id = BossArmor.OfferId, Template = BossArmor.VestId, ParentId = "hideout", SlotId = "hideout",
                Upd = new Upd { UnlimitedCount = true, StackObjectsCount = 9999999 } // no buy limit
            });

            foreach (var slot in vest.Properties.Slots)
            {
                var filter = slot.Properties.Filters.First();
                string original = filter.Plate?.ToString();
                if (original == null || !BossArmor.InsertIds.TryGetValue(original, out var newId)
                    || !items.TryGetValue(original, out var insert) || insert.Properties.MaxDurability == null)
                    throw new InvalidOperationException("Unexpected insert in slot " + slot.Name + ". The game data has changed.");

                if (made.Add(newId))
                {
                    double durability = BossArmor.Boost(insert.Properties.MaxDurability.Value);
                    result.Items.Add(Clone(original, newId, insert.Parent, handbookParent, BossArmor.Name + " " + slot.Name,
                        new TemplateItemProperties
                        {
                            Durability = durability, MaxDurability = durability, ArmorClass = BossArmor.ArmorClass,
                            Weight = 0,
                            SpeedPenaltyPercent = 0, MousePenalty = 0, WeaponErgonomicPenalty = 0
                        }, addToHandbook: false));
                }

                // The slot defaults to our insert. Removable plate slots still accept the normal plates too.
                var allowed = filter.Locked == true ? new HashSet<MongoId>() : new HashSet<MongoId>(filter.Filter);
                allowed.Add(newId);
                slots.Add(slot with
                {
                    Parent = BossArmor.VestId,
                    Properties = slot.Properties with { Filters = new[] { filter with { Plate = newId, Filter = allowed } } }
                });

                result.Offer.Add(new Item
                {
                    Id = BossArmor.ChildOfferId(result.Offer.Count - 1), Template = newId,
                    ParentId = BossArmor.OfferId, SlotId = slot.Name
                });
            }

            result.Items.Add(Clone(BossArmor.OriginalVestId, BossArmor.VestId, vest.Parent, handbookParent, BossArmor.Name,
                new TemplateItemProperties
                {
                    Slots = slots, Weight = BossArmor.TotalWeightKg,
                    SpeedPenaltyPercent = 0, MousePenalty = 0, WeaponErgonomicPenalty = 0
                }, addToHandbook: true));
            return result;
        }

        private static NewItemFromCloneDetails Clone(string source, string newId, MongoId parent, MongoId handbookParent,
            string name, TemplateItemProperties overrides, bool addToHandbook)
        {
            bool isVest = newId == BossArmor.VestId;
            return new NewItemFromCloneDetails
            {
                ItemTplToClone = source,
                NewId = newId,
                NewItemName = "mmt_" + newId,
                ParentId = parent,
                OverrideProperties = overrides,
                AddToHandbook = addToHandbook,
                HandbookParentId = handbookParent.ToString(),
                HandbookPriceRoubles = BossArmor.PriceRoubles,
                AddToFleaPriceDb = false,
                Locales = new Dictionary<string, LocaleDetails>
                {
                    ["en"] = new LocaleDetails
                    {
                        Name = name,
                        ShortName = isVest ? BossArmor.ShortName : "BOSS",
                        Description = BossArmor.Description
                    }
                }
            };
        }
    }
}

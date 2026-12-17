using System.Collections.Generic;

namespace MakeMeTank.Core
{
    /// <summary>Settings for the "IOTV Gen5 BOSS" armour. The server mod copies the original from the
    /// game database and applies these. Every new id is final: changing one breaks saved profiles.</summary>
    public static class BossArmor
    {
        public const string Name = "IOTV Gen5 BOSS";
        public const string ShortName = "Gen5 BOSS";
        public const string Description = "A heavily reinforced IOTV. Every insert and plate is class 6 and lasts ten times longer.";

        public const string OriginalVestId = "5b44cd8b86f774503d30cba2"; // IOTV Gen4 (Full Protection Kit, MultiCam)
        public const string VestId = "6d6d74000000000000000001";

        public const int DurabilityMultiplier = 10;
        public const int ArmorClass = 6;          // the game's highest class
        public const double TotalWeightKg = 1.0;   // the vest carries it all; its inserts weigh nothing
        public const int PriceRoubles = 10000;
        public const int LoyaltyLevel = 1;

        public const string RagmanId = "5ac3b934156ae10c4430e83c";
        public const string RoublesId = "5449016a4bdc2d6f028b456f";
        public const string OfferId = "6d6d74000000000000000100"; // child offers count up from here

        /// <summary>Original insert or plate id to the id of its stronger copy.</summary>
        public static readonly IReadOnlyDictionary<string, string> InsertIds = new Dictionary<string, string>
        {
            { "6575c2adefc786cd9101a5d9", "6d6d74000000000000000002" }, // soft front
            { "6575c2be52b7f8c76a05ee25", "6d6d74000000000000000003" }, // soft back
            { "6575c2cd52b7f8c76a05ee29", "6d6d74000000000000000004" }, // soft left
            { "6575c2d852b7f8c76a05ee2d", "6d6d74000000000000000005" }, // soft right
            { "6575c2e4efc786cd9101a5dd", "6d6d74000000000000000006" }, // collar
            { "6575c2f7efc786cd9101a5e1", "6d6d74000000000000000007" }, // left shoulder
            { "6575c30352b7f8c76a05ee31", "6d6d74000000000000000008" }, // right shoulder
            { "6575c31b52b7f8c76a05ee35", "6d6d74000000000000000009" }, // groin
            { "6575c326c6700bd6b40e8a80", "6d6d7400000000000000000a" }, // groin back
            { "656fa8d700d62bcd2e024084", "6d6d7400000000000000000b" }, // front and back plate
            { "6557458f83942d705f0c4962", "6d6d7400000000000000000c" }, // side plates
        };

        public static string ChildOfferId(int slotIndex) => "6d6d740000000000000001" + (slotIndex + 1).ToString("x2");

        public static double Boost(double originalDurability) => originalDurability * DurabilityMultiplier;
    }
}

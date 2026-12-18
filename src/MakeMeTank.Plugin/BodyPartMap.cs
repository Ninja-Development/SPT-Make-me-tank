#if GAME
using System;
using EFT;
using MakeMeTank.Core;

namespace MakeMeTank.Plugin
{
    /// <summary>MakeMeTank.Core.BodyPart has no game reference and lists only the seven real limbs;
    /// EFT.EBodyPart adds "Common" (any part, used for some healing logic). Written out explicitly
    /// instead of casting, so a future game patch that reorders the enum cannot silently miswire a limb.</summary>
    internal static class BodyPartMap
    {
        public static EBodyPart ToGame(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return EBodyPart.Head;
                case BodyPart.Chest: return EBodyPart.Chest;
                case BodyPart.Stomach: return EBodyPart.Stomach;
                case BodyPart.LeftArm: return EBodyPart.LeftArm;
                case BodyPart.RightArm: return EBodyPart.RightArm;
                case BodyPart.LeftLeg: return EBodyPart.LeftLeg;
                case BodyPart.RightLeg: return EBodyPart.RightLeg;
                default: throw new ArgumentOutOfRangeException(nameof(part));
            }
        }

        /// <summary>The reverse of ToGame. Null for EBodyPart.Common, which has no Core equivalent.</summary>
        public static BodyPart? ToCore(EBodyPart part)
        {
            switch (part)
            {
                case EBodyPart.Head: return BodyPart.Head;
                case EBodyPart.Chest: return BodyPart.Chest;
                case EBodyPart.Stomach: return BodyPart.Stomach;
                case EBodyPart.LeftArm: return BodyPart.LeftArm;
                case EBodyPart.RightArm: return BodyPart.RightArm;
                case EBodyPart.LeftLeg: return BodyPart.LeftLeg;
                case EBodyPart.RightLeg: return BodyPart.RightLeg;
                default: return null;
            }
        }
    }
}
#endif

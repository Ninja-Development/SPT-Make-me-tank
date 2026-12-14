using System;

namespace MakeMeTank.Core
{
    public static class HealthLimits
    {
        public const int Min = 1;
        public const int Max = 5000;

        public static int Clamp(int value) => value < Min ? Min : value > Max ? Max : value;

        /// <summary>Reads text typed by the player. False if it is not a whole number.
        /// Numbers above Max become Max; below Min become Min.</summary>
        public static bool TryParse(string text, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            if (long.TryParse(text, out long big))
            {
                value = Clamp(big > int.MaxValue ? Max : big < int.MinValue ? Min : (int)big);
                return true;
            }
            // Digits only but too long for a long: treat as "too large".
            bool allDigits = true;
            foreach (char ch in text) if (ch < '0' || ch > '9') { allDigits = false; break; }
            if (allDigits) { value = Max; return true; }
            return false;
        }
    }

    public static class VanillaHealth
    {
        public static int Get(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return 35;
                case BodyPart.Chest: return 85;
                case BodyPart.Stomach: return 70;
                case BodyPart.LeftArm:
                case BodyPart.RightArm: return 60;
                case BodyPart.LeftLeg:
                case BodyPart.RightLeg: return 65;
                default: throw new ArgumentOutOfRangeException(nameof(part));
            }
        }
    }
}

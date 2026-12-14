using System;

namespace MakeMeTank.Core
{
    /// <summary>Custom max health for each body part. Values are always kept within the limits.</summary>
    public sealed class HealthValues
    {
        private readonly int[] _values = new int[Enum.GetValues(typeof(BodyPart)).Length];

        public HealthValues() { ResetToVanilla(); }

        public int this[BodyPart part]
        {
            get => _values[(int)part];
            set => _values[(int)part] = HealthLimits.Clamp(value);
        }

        public void ResetToVanilla()
        {
            foreach (BodyPart p in Enum.GetValues(typeof(BodyPart))) _values[(int)p] = VanillaHealth.Get(p);
        }

        public bool IsVanilla()
        {
            foreach (BodyPart p in Enum.GetValues(typeof(BodyPart)))
                if (_values[(int)p] != VanillaHealth.Get(p)) return false;
            return true;
        }
    }
}

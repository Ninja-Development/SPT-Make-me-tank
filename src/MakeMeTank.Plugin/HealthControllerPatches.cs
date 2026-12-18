#if GAME
using System;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using MakeMeTank.Core;

namespace MakeMeTank.Plugin
{
    /// <summary>Patches PlayerHealthController's constructor. Confirmed by a live trace: this is the
    /// controller that stays live for the whole raid for the human player (aiHealth=false), even
    /// though it is NOT the first health controller built when a raid loads (OfflineHealthController
    /// is built first, moments earlier, but is not what the game keeps using). Left enabled for bots
    /// too (aiHealth=true, skipped) in case some other path uses this ctor; harmless either way.</summary>
    internal static class PlayerHealthControllerPatch
    {
        public static void Enable()
        {
            var ctor = AccessTools.Constructor(typeof(PlayerHealthController),
                new[] { typeof(Profile.HealthInfo), typeof(Player), typeof(InventoryController), typeof(SkillManager), typeof(bool) });
            if (ctor == null) throw new MissingMethodException("PlayerHealthController constructor not found (game may have changed it).");
            new Harmony("com.murdo.makemetank.playerhealthctor")
                .Patch(ctor, postfix: new HarmonyMethod(typeof(PlayerHealthControllerPatch), nameof(Postfix)));
        }

        private static void Postfix(PlayerHealthController __instance, bool aiHealth)
        {
            try
            {
                if (aiHealth) return; // bots keep vanilla health
                void ApplyNow(HealthValues v) => Apply(__instance, v);
                LiveHealth.Register(ApplyNow);
                ApplyNow(Plugin.Panel?.Effective);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("Make Me Tank: PlayerHealthController patch failed: " + ex);
            }
        }

        private static void Apply(PlayerHealthController controller, HealthValues values)
        {
            if (values == null) return;
            foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
            {
                EBodyPart gamePart = BodyPartMap.ToGame(part);
                if (!controller.BodyState.TryGetValue(gamePart, out var state)) continue;
                float v = values[part];
                state.Health.Init(v, 0f, v);
            }
        }
    }

    /// <summary>Covers ClientPlayerHealthController too (a sibling of ActiveHealthController, built
    /// from a serialized byte[] state rather than a Profile.HealthInfo), in case some other game mode
    /// or path constructs the player through this instead of PlayerHealthController. Same
    /// BodyState/HealthValue.Init plumbing underneath, so the same Apply logic works unchanged.</summary>
    internal static class ClientPlayerHealthControllerPatch
    {
        public static void Enable()
        {
            var ctor = AccessTools.Constructor(typeof(ClientPlayerHealthController),
                new[] { typeof(byte[]), typeof(ClientPlayer), typeof(InventoryController), typeof(SkillManager) });
            if (ctor == null) throw new MissingMethodException("ClientPlayerHealthController constructor not found (game may have changed it).");
            new Harmony("com.murdo.makemetank.clientplayerhealthctor")
                .Patch(ctor, postfix: new HarmonyMethod(typeof(ClientPlayerHealthControllerPatch), nameof(Postfix)));
        }

        private static void Postfix(ClientPlayerHealthController __instance)
        {
            try
            {
                void ApplyNow(HealthValues v) => Apply(__instance, v);
                LiveHealth.Register(ApplyNow);
                ApplyNow(Plugin.Panel?.Effective);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("Make Me Tank: ClientPlayerHealthController patch failed: " + ex);
            }
        }

        private static void Apply(ClientPlayerHealthController controller, HealthValues values)
        {
            if (values == null) return;
            foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
            {
                EBodyPart gamePart = BodyPartMap.ToGame(part);
                if (!controller.BodyState.TryGetValue(gamePart, out var state)) continue;
                float v = values[part];
                state.Health.Init(v, 0f, v);
            }
        }
    }

    /// <summary>The real fix for "one medkit use should fill the whole limb, not just a fraction of
    /// it". A medkit's own heal/resource-cost math (OfflineHealthController.MedEffect.Started or
    /// ActiveHealthController.MedEffect.Started) always runs its normal, vanilla-scaled heal first,
    /// then this postfix tops the body part up to its custom Maximum for free -- so one medkit use
    /// always costs the same as one normal vanilla use, regardless of how large the custom max is.
    /// Patches both OfflineHealthController.ChangeHealth and ActiveHealthController.ChangeHealth:
    /// PlayerHealthController : ActiveHealthController is confirmed (by live trace) to be the
    /// controller that stays live for the human player for the whole raid, but OfflineHealthController
    /// is kept too since it is built briefly at raid start and may still matter for bots or an early
    /// moment before PlayerHealthController takes over.</summary>
    internal static class MedKitFullHealPatch
    {
        public static void Enable()
        {
            var offlineChangeHealth = AccessTools.Method(typeof(OfflineHealthController), nameof(OfflineHealthController.ChangeHealth));
            if (offlineChangeHealth == null) throw new MissingMethodException("OfflineHealthController.ChangeHealth not found (game may have changed it).");
            new Harmony("com.murdo.makemetank.medkitfullheal.offline")
                .Patch(offlineChangeHealth, postfix: new HarmonyMethod(typeof(MedKitFullHealPatch), nameof(OfflinePostfix)));

            var activeChangeHealth = AccessTools.Method(typeof(ActiveHealthController), "ChangeHealth");
            if (activeChangeHealth == null) throw new MissingMethodException("ActiveHealthController.ChangeHealth not found (game may have changed it).");
            new Harmony("com.murdo.makemetank.medkitfullheal.active")
                .Patch(activeChangeHealth, postfix: new HarmonyMethod(typeof(MedKitFullHealPatch), nameof(ActivePostfix)));
        }

        // BodyPartState is nested under the generic BaseHealthController<TEffectType>, so the
        // OfflineHealthController and ActiveHealthController versions are different closed generic
        // types at compile time even though identical in shape -- hence two near-identical
        // postfixes below instead of one shared helper, both using "var" to sidestep naming it.
        private static void OfflinePostfix(OfflineHealthController __instance, EBodyPart bodyPart, float value, DamageInfo damageInfo)
        {
            try
            {
                if (!__instance.BodyState.TryGetValue(bodyPart, out var state)) return;
                if (damageInfo.DamageType != EDamageType.Medicine) return; // only a medkit/surgery-style heal, not regen/damage
                if (state.IsDestroyed) return;

                BodyPart? corePart = BodyPartMap.ToCore(bodyPart);
                if (corePart == null) return; // EBodyPart.Common: not a single limb, nothing to top up
                int vanilla = VanillaHealth.Get(corePart.Value);
                if (state.Health.Maximum <= vanilla + 0.5f) return; // vanilla-sized: leave as the game left it

                state.Health.Current = state.Health.Maximum;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("Make Me Tank: medkit full-heal patch (offline) failed: " + ex);
            }
        }

        private static void ActivePostfix(ActiveHealthController __instance, EBodyPart bodyPart, float value, DamageInfo damageInfo)
        {
            try
            {
                if (!__instance.BodyState.TryGetValue(bodyPart, out var state)) return;
                if (damageInfo.DamageType != EDamageType.Medicine) return; // only a medkit/surgery-style heal, not regen/damage
                if (state.IsDestroyed) return;

                BodyPart? corePart = BodyPartMap.ToCore(bodyPart);
                if (corePart == null) return; // EBodyPart.Common: not a single limb, nothing to top up
                int vanilla = VanillaHealth.Get(corePart.Value);
                if (state.Health.Maximum <= vanilla + 0.5f) return; // vanilla-sized: leave as the game left it

                state.Health.Current = state.Health.Maximum;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("Make Me Tank: medkit full-heal patch failed: " + ex);
            }
        }
    }

    internal static class OfflineHealthControllerPatch
    {
        public static void Enable()
        {
            var ctor = AccessTools.Constructor(typeof(OfflineHealthController),
                new[] { typeof(Profile.HealthInfo), typeof(InventoryController), typeof(SkillManager), typeof(bool) });
            if (ctor == null) throw new MissingMethodException("OfflineHealthController constructor not found (game may have changed it).");
            new Harmony("com.murdo.makemetank.offlinehealthctor")
                .Patch(ctor, postfix: new HarmonyMethod(typeof(OfflineHealthControllerPatch), nameof(Postfix)));
        }

        private static void Postfix(OfflineHealthController __instance)
        {
            try
            {
                void ApplyNow(HealthValues v) => Apply(__instance, v);
                LiveHealth.Register(ApplyNow);
                ApplyNow(Plugin.Panel?.Effective);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("Make Me Tank: OfflineHealthController patch failed: " + ex);
            }
        }

        private static void Apply(OfflineHealthController controller, HealthValues values)
        {
            if (values == null) return;
            foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
            {
                EBodyPart gamePart = BodyPartMap.ToGame(part);
                if (!controller.BodyState.TryGetValue(gamePart, out var state)) continue;
                float v = values[part];
                state.Health.Init(v, 0f, v);
            }
        }
    }
}
#endif

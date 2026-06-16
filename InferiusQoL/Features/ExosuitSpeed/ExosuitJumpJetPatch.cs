namespace InferiusQoL.Features.ExosuitSpeed;

using HarmonyLib;
using InferiusQoL.Config;
using UnityEngine;

[HarmonyPatch(typeof(Exosuit))]
public static class ExosuitJumpJetPatch
{
    private const float VanillaThrustConsumption = 0.09f;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(Exosuit.Update))]
    public static void UpdatePrefix(Exosuit __instance)
    {
        if (__instance == null) return;

        __instance.thrustConsumption = ExosuitJumpJetModule.IsEquipped(__instance) && __instance.jetsActive
            ? VanillaThrustConsumption * InferiusConfig.Instance.ExosuitJumpJetThrustDrainMultiplier
            : VanillaThrustConsumption;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.IsUnderwater))]
    public static void IsUnderwaterPostfix(Exosuit __instance, ref bool __result)
    {
        if (ExosuitJumpJetModule.IsEquipped(__instance))
            __result = true;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.OnUpgradeModuleChange))]
    public static void OnUpgradeModuleChangePostfix(Exosuit __instance, TechType techType)
    {
        if (__instance == null) return;
        if (techType == ExosuitJumpJetModule.TechType || techType == TechType.ExosuitJetUpgradeModule)
            __instance.jumpJetsUpgraded = ExosuitJumpJetModule.HasAnyJumpJetUpgrade(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.FixedUpdate))]
    public static void FixedUpdatePostfix(Exosuit __instance)
    {
        if (!ExosuitJumpJetModule.IsEquipped(__instance)) return;
        if (!__instance.jetsActive || __instance.thrustPower <= 0f) return;

        var rb = __instance.useRigidbody;
        if (rb == null) return;

        float desired = ExosuitJumpJetModule.GetHoverJetForce(__instance, InferiusConfig.Instance);
        float vanilla = ExosuitJumpJetModule.GetVanillaHoverForceForCurrentState(__instance);
        float extra = desired - vanilla;
        if (extra <= 0f) return;

        float thrustScale = 0.8f + __instance.thrustPower * 0.2f;
        float fallingScale = Mathf.Clamp01(Mathf.Max(0f, -rb.velocity.y) / 6f) + 1f;
        rb.AddForce(Vector3.up * extra * thrustScale * fallingScale, ForceMode.Acceleration);
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(Exosuit.ApplyJumpForce))]
    public static void ApplyJumpForcePrefix(Exosuit __instance, out bool __state)
    {
        __state = __instance != null && ExosuitJumpJetModule.IsEquipped(__instance) && __instance.timeLastJumped + 1f <= Time.time;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.ApplyJumpForce))]
    public static void ApplyJumpForcePostfix(Exosuit __instance, bool __state)
    {
        if (!__state || __instance == null) return;

        var rb = __instance.useRigidbody;
        if (rb == null) return;

        float desired = ExosuitJumpJetModule.GetJumpForce(__instance, InferiusConfig.Instance);
        float vanilla = ExosuitJumpJetModule.GetVanillaJumpForceForCurrentState(__instance);
        float extra = desired - vanilla;
        if (extra <= 0f) return;

        rb.AddForce(Vector3.up * extra, ForceMode.Impulse);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.OverrideAcceleration))]
    public static void OverrideAccelerationPostfix(Exosuit __instance, ref Vector3 acceleration)
    {
        if (!ExosuitJumpJetModule.IsEquipped(__instance) || __instance.onGround) return;

        float desired = ExosuitJumpJetModule.GetAirControl(__instance, InferiusConfig.Instance);
        float vanilla = __instance.jumpJetsUpgraded ? 0.3f : 0.22f;
        if (vanilla <= 0f) return;

        float scale = desired / vanilla;
        acceleration.x *= scale;
        acceleration.z *= scale;
    }
}

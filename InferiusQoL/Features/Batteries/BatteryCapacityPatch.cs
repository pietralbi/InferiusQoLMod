namespace InferiusQoL.Features.Batteries;

using HarmonyLib;
using InferiusQoL.Config;

[HarmonyPatch(typeof(Battery), nameof(Battery.OnAfterDeserialize))]
public static class Battery_OnAfterDeserialize_CapacityPatch
{
    [HarmonyPostfix]
    public static void Postfix(Battery __instance)
    {
        var cfg = InferiusConfig.Instance;
        if (!cfg.BatteryReworkEnabled) return;

        var pickupable = __instance.GetComponent<Pickupable>();
        var techType = pickupable != null ? pickupable.GetTechType() : TechType.None;
        BatteryItems.ApplyConfiguredCapacity(__instance, techType, cfg, fullyCharge: false);
    }
}

namespace InferiusQoL.Features.TankWelder;

using HarmonyLib;
using InferiusQoL.Config;
using UnityEngine;

internal static class MergedTankCapacity
{
    private const float CombinedDonorOxygen = 2f * 180f;

    internal static float GetCapacity(MergedTankTier tier, InferiusConfig cfg)
    {
        var multiplier = tier switch
        {
            MergedTankTier.T1 => cfg.TankWelderT1Multiplier,
            MergedTankTier.T2 => cfg.TankWelderT2Multiplier,
            MergedTankTier.T3 => cfg.TankWelderT3Multiplier,
            MergedTankTier.T4 => cfg.TankWelderT4Multiplier,
            _ => 0f,
        };
        return CombinedDonorOxygen * multiplier;
    }

    internal static MergedTankTier GetTier(TechType techType)
    {
        // Registration has not necessarily run when a vanilla Oxygen awakens.
        if (techType == TechType.None) return MergedTankTier.None;
        if (techType == TankWelderItems.MergedTankT1) return MergedTankTier.T1;
        if (techType == TankWelderItems.MergedTankT2) return MergedTankTier.T2;
        if (techType == TankWelderItems.MergedTankT3) return MergedTankTier.T3;
        if (techType == TankWelderItems.MergedTankT4) return MergedTankTier.T4;
        return MergedTankTier.None;
    }

    internal static void Apply(Oxygen oxygen, MergedTankTier tier, InferiusConfig cfg)
    {
        if (oxygen == null || oxygen.isPlayer || !cfg.TankWelderEnabled || tier == MergedTankTier.None)
            return;

        var capacity = GetCapacity(tier, cfg);
        oxygen.oxygenCapacity = capacity;
        // Oxygen serializes its remaining supply independently of prefab capacity.
        // Never refill a partially used tank or retain an old, oversized supply.
        // Preserve the negative initialization sentinel for vanilla's load handler.
        oxygen.oxygenAvailable = Mathf.Min(oxygen.oxygenAvailable, capacity);
    }

    internal static void Apply(Oxygen oxygen, InferiusConfig cfg)
    {
        if (oxygen == null || oxygen.isPlayer || !cfg.TankWelderEnabled) return;
        var pickupable = oxygen.GetComponent<Pickupable>();
        if (pickupable == null) return;
        Apply(oxygen, GetTier(pickupable.GetTechType()), cfg);
    }

    internal static void ApplyRuntime(InferiusConfig cfg)
    {
        if (!cfg.TankWelderEnabled) return;
        foreach (var oxygen in Resources.FindObjectsOfTypeAll<Oxygen>())
            Apply(oxygen, cfg);
    }
}

[HarmonyPatch(typeof(Oxygen), nameof(Oxygen.OnProtoDeserialize))]
internal static class MergedTankDeserializePatch
{
    [HarmonyPostfix]
    internal static void Postfix(Oxygen __instance)
    {
        MergedTankCapacity.Apply(__instance, InferiusConfig.Instance);
    }
}

[HarmonyPatch(typeof(Oxygen), nameof(Oxygen.OnEquip))]
internal static class MergedTankEquipPatch
{
    [HarmonyPrefix]
    internal static void Prefix(Oxygen __instance)
    {
        MergedTankCapacity.Apply(__instance, InferiusConfig.Instance);
    }
}

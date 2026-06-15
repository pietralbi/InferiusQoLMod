namespace InferiusQoL.Features.SeamothTurbo;

using HarmonyLib;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;

/// <summary>
/// Seamoth sprint boost. The highest installed tier wins; tiers do not stack.
/// </summary>
[HarmonyPatch(typeof(SeaMoth), nameof(SeaMoth.Update))]
public static class SeaMoth_Update_Patch
{
    private const float SeamothBaseDrainPerSecond = 0.15f;
    private const float MinimumEnergyToStart = 0.01f;

    private static TurboTier _loggedTier = TurboTier.None;

    [HarmonyPostfix]
    public static void Postfix(SeaMoth __instance)
    {
        if (!TryGetBoostContext(__instance, out var boost))
            return;

        if (!TryConsumeEnergy(__instance, boost))
            return;

        ApplyVelocityBoost(__instance, boost);
    }

    private static bool TryGetBoostContext(SeaMoth seamoth, out BoostContext boost)
    {
        boost = default;
        if (seamoth == null) return false;

        var cfg = InferiusConfig.Instance;
        if (!cfg.SeamothTurboEnabled) return false;

        var player = Player.main;
        if (player == null || player.GetVehicle() != seamoth) return false;

        var tier = SeamothTurboItems.GetEquippedTier(seamoth);
        if (tier == TurboTier.None) return false;
        if (!GameInput.GetButtonHeld(GameInput.Button.Sprint)) return false;
        if (!seamoth.HasEnoughEnergy(MinimumEnergyToStart)) return false;

        var (speedMult, energyMult) = SeamothTurboItems.GetTierValues(tier, cfg);
        speedMult = Mathf.Max(1f, speedMult);
        energyMult = Mathf.Max(1f, energyMult);

        float falloff = GetDepthFalloff(seamoth, cfg.SeamothTurboSurfaceFalloffMeters);
        if (falloff <= 0f) return false;

        var speedBonus = (speedMult - 1f) * falloff;
        if (speedBonus <= 0f) return false;

        var energyBonus = (energyMult - 1f) * falloff;
        var powerMult = GetPowerUpgradeMultiplier(seamoth);
        var extraDrainPerSecond = energyBonus * SeamothBaseDrainPerSecond * powerMult;

        boost = new BoostContext(tier, speedMult, energyMult, speedBonus, falloff, extraDrainPerSecond);
        return true;
    }

    private static void ApplyVelocityBoost(SeaMoth seamoth, BoostContext boost)
    {
        var rb = seamoth.useRigidbody;
        if (rb == null) return;

        Vector3 forward = seamoth.transform.forward;
        float currentForwardSpeed = Vector3.Dot(rb.velocity, forward);
        float targetMaxSpeed = seamoth.forwardForce * (1f + boost.SpeedBonus);
        if (currentForwardSpeed >= targetMaxSpeed) return;

        float deltaNeeded = targetMaxSpeed - currentForwardSpeed;
        float maxStep = seamoth.forwardForce * boost.SpeedBonus * Time.deltaTime;
        float stepForce = Mathf.Min(maxStep, deltaNeeded);

        rb.velocity += forward * stepForce;

        LogActiveTier(boost, targetMaxSpeed);
    }

    private static bool TryConsumeEnergy(SeaMoth seamoth, BoostContext boost)
    {
        var extraDrain = boost.ExtraDrainPerSecond * Time.deltaTime;
        return extraDrain <= 0f || seamoth.ConsumeEnergy(extraDrain);
    }

    private static void LogActiveTier(BoostContext boost, float targetMaxSpeed)
    {
        if (_loggedTier == boost.Tier)
            return;

        _loggedTier = boost.Tier;
        QoLLog.Info(Category.Seamoth,
            $"Turbo {boost.Tier} active: base {boost.SpeedMultiplier:0.0}x/{boost.EnergyMultiplier:0.0}x, "
            + $"falloff {boost.Falloff:P0}, extra drain {boost.ExtraDrainPerSecond:0.00}/s, target {targetMaxSpeed:0.0} m/s");
    }

    private static float GetDepthFalloff(SeaMoth seamoth, float falloffDistance)
    {
        if (falloffDistance <= 0.01f) return 1f; // falloff disabled
        float oceanLevel = Ocean.GetOceanLevel();
        float depth = oceanLevel - seamoth.transform.position.y;
        float linear = Mathf.Clamp01(depth / falloffDistance);
        return Mathf.SmoothStep(0f, 1f, linear);
    }

    private static float GetPowerUpgradeMultiplier(SeaMoth seamoth)
    {
        if (seamoth.modules == null) return 1f;
        int count = seamoth.modules.GetCount(TechType.VehiclePowerUpgradeModule);
        if (count <= 0) return 1f;
        return Mathf.Pow(0.5f, count);
    }

    private readonly struct BoostContext
    {
        public BoostContext(
            TurboTier tier,
            float speedMultiplier,
            float energyMultiplier,
            float speedBonus,
            float falloff,
            float extraDrainPerSecond)
        {
            Tier = tier;
            SpeedMultiplier = speedMultiplier;
            EnergyMultiplier = energyMultiplier;
            SpeedBonus = speedBonus;
            Falloff = falloff;
            ExtraDrainPerSecond = extraDrainPerSecond;
        }

        public TurboTier Tier { get; }
        public float SpeedMultiplier { get; }
        public float EnergyMultiplier { get; }
        public float SpeedBonus { get; }
        public float Falloff { get; }
        public float ExtraDrainPerSecond { get; }
    }
}

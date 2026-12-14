#if BELOWZERO
namespace InferiusQoL.Features.SeatruckCharging;

using HarmonyLib;
using InferiusQoL.Config;
using UnityEngine;

internal sealed class SeatruckChargingBehaviour : MonoBehaviour
{
    internal const float ThermalMaxChargePerSecond = 0.5f;
    private SeaTruckUpgrades? _upgrades;

    private void Awake() => _upgrades = GetComponent<SeaTruckUpgrades>();

    private void FixedUpdate()
    {
        var upgrades = _upgrades;
        if (upgrades == null || upgrades.modules == null || upgrades.relay == null)
            return;

        var cfg = InferiusConfig.Instance;
        var position = upgrades.transform.position;
        float rate = 0f;
        // Read equipment each tick, including after save/load and removal. Counts are
        // deliberately boolean even if another mod permits duplicate upgrades.
        if (cfg.SeatruckSolarChargingEnabled
            && SeatruckChargingModules.SolarTechType != TechType.None
            && upgrades.modules.GetCount(SeatruckChargingModules.SolarTechType) > 0
            && DayNightCycle.main != null)
        {
            rate += SolarFactor(position.y, DayNightCycle.main.GetLocalLightScalar())
                * Mathf.Clamp(cfg.SeatruckSolarChargePercent, 0, 200) / 100f;
        }

        if (cfg.SeatruckThermalChargingEnabled
            && SeatruckChargingModules.ThermalTechType != TechType.None
            && upgrades.modules.GetCount(SeatruckChargingModules.ThermalTechType) > 0
            && WaterTemperatureSimulation.main != null)
        {
            rate += ThermalRate(WaterTemperatureSimulation.main.GetTemperature(position))
                * Mathf.Clamp(cfg.SeatruckThermalChargePercent, 0, 200) / 100f;
        }

        // Scaled simulation time: independent of frame rate and stopped during pause.
        if (rate > 0f)
            PowerSystem.AddEnergy(upgrades.relay, rate * Time.fixedDeltaTime, out _);
    }

    internal static float SolarFactor(float worldY, float light) =>
        Mathf.Clamp01((200f + worldY) / 200f) * Mathf.Clamp01(light);

    // Vanilla Cyclops curve: Hermite keys (30 C, 0) and (60 C, 1), with
    // endpoint tangents taken from its serialized thermalReactorCharge asset.
    // Cyclops multiplies this curve by 1.5 energy/s. Scale by 400/1200 for
    // Seatruck's two standard cells versus Cyclops' six: max 0.5 energy/s.
    internal static float ThermalRate(float temperature)
    {
        float t = Mathf.Clamp01((temperature - 30f) / 30f);
        float t2 = t * t;
        float t3 = t2 * t;
        float curve = (t3 - 2f * t2 + t) * (30f * 0.00478468556f)
            + (-2f * t3 + 3f * t2)
            + (t3 - t2) * (30f * 0.0519480854f);
        return Mathf.Clamp01(curve) * ThermalMaxChargePerSecond;
    }
}

[HarmonyPatch(typeof(SeaTruckUpgrades), nameof(SeaTruckUpgrades.Start))]
internal static class SeatruckChargingStartPatch
{
    private static void Postfix(SeaTruckUpgrades __instance)
    {
        if (SeatruckChargingModules.SolarTechType == TechType.None
            && SeatruckChargingModules.ThermalTechType == TechType.None)
            return;
        if (__instance.GetComponent<SeatruckChargingBehaviour>() == null)
            __instance.gameObject.AddComponent<SeatruckChargingBehaviour>();
    }
}
#endif

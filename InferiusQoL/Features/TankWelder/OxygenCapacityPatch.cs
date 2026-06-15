namespace InferiusQoL.Features.TankWelder;

using HarmonyLib;
using InferiusQoL.Logging;

/// <summary>
/// Postfix patch on UnderwaterMotor.AlterMaxSpeed. Custom tank TechTypes are
/// not covered by the vanilla switch, so apply the vanilla Plasteel Tank
/// equipped penalty to merged tiers T1-T3. T4 is the lightweight variant and
/// intentionally has no tank speed penalty.
/// </summary>
[HarmonyPatch(typeof(UnderwaterMotor), nameof(UnderwaterMotor.AlterMaxSpeed))]
public static class UnderwaterMotor_AlterMaxSpeed_Patch
{
    /// <summary>Vanilla PlasteelTank equipped penalty from UnderwaterMotor.AlterMaxSpeed.</summary>
    private const float PlasteelTankEquippedSpeedPenalty = 17f / 160f;

    [HarmonyPostfix]
    public static void Postfix(UnderwaterMotor __instance, ref float __result)
    {
        var inv = Inventory.main;
        if (inv?.equipment == null) return;

        if ((TankWelderItems.MergedTankT1 != TechType.None
                && inv.equipment.GetCount(TankWelderItems.MergedTankT1) > 0)
            || (TankWelderItems.MergedTankT2 != TechType.None
                && inv.equipment.GetCount(TankWelderItems.MergedTankT2) > 0)
            || (TankWelderItems.MergedTankT3 != TechType.None
                && inv.equipment.GetCount(TankWelderItems.MergedTankT3) > 0))
        {
            __result -= 2*PlasteelTankEquippedSpeedPenalty;
        }
    }
}

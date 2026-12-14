#if BELOWZERO
namespace InferiusQoL.Features.TableCoralHarvest;

using HarmonyLib;
using InferiusQoL.Config;
using UnityEngine;

internal static class TableCoralHarvestFeature
{
    internal static bool IsHarvestTarget(GameObject? target)
    {
        if (target == null || !InferiusConfig.Instance.TableCoralHarvestEnabled)
            return false;

        // Resolve the prefab through child colliders, using the game's TechTag/ClassId map.
        var techType = CraftData.GetTechType(target);
        return techType == TechType.TwistyBridgesCoralShelf
            || techType == TechType.TwistyBridge;
    }

    internal static void Harvest(Knife knife)
    {
        if (!InferiusConfig.Instance.TableCoralHarvestEnabled || Player.main == null)
            return;

        // Match the vanilla knife's targeting, including interaction-volume fallback.
        // These decorative corals need not have a LiveMixin to yield a sample.
        GameObject? target = null;
        Vector3 position = default;
        UWE.Utils.TraceFPSTargetPosition(Player.main.gameObject, knife.attackDist,
            ref target, ref position, out _);
        if (target == null)
        {
            var volume = Player.main.GetComponent<InteractionVolumeUser>();
            if (volume != null && volume.GetMostRecent() != null)
                target = volume.GetMostRecent().gameObject;
        }

        if (IsHarvestTarget(target))
        {
            // A full inventory leaves the sample in the world instead of losing it.
            CraftData.AddToInventory(TechType.JeweledDiskPiece, 1,
                noMessage: false, spawnIfCantAdd: true);
        }
    }
}

[HarmonyPatch(typeof(Knife), nameof(Knife.OnToolUseAnim))]
internal static class Knife_OnToolUseAnim_TableCoralHarvest_Patch
{
    [HarmonyPrefix]
    private static void Prefix(Knife __instance)
    {
        TableCoralHarvestFeature.Harvest(__instance);
    }
}

[HarmonyPatch(typeof(Knife), "GiveResourceOnDamage")]
internal static class Knife_GiveResourceOnDamage_TableCoralHarvest_Patch
{
    [HarmonyPrefix]
    private static bool Prefix(GameObject target)
    {
        // Our hit already yielded exactly one sample; suppress any vanilla tube sample/bonus.
        return !TableCoralHarvestFeature.IsHarvestTarget(target);
    }
}

[HarmonyPatch(typeof(LiveMixin), nameof(LiveMixin.TakeDamage))]
internal static class LiveMixin_TakeDamage_TableCoralHarvest_Patch
{
    [HarmonyPrefix]
    private static bool Prefix(LiveMixin __instance, ref bool __result)
    {
        if (!TableCoralHarvestFeature.IsHarvestTarget(__instance.gameObject))
            return true;

        // Skip damage before OnKill, bleaching, resource exhaustion or destruction can run.
        __result = false;
        return false;
    }
}
#endif
